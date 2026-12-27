using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Per-closure slip. Coordinates stored in metres along the garment, measured
// from the band. Integrate changes of support with the same clock as the pose.
public sealed class Sitz:IDisposable {
 [Serializable]public struct Stand{
    public float weg,ruhe,speed,licht;
    public bool lose;
 }
 public readonly Stand[] seite=new Stand[2];
 readonly Spielerin h;
 readonly Pflege pf;
 public float griff,phase;
 public int versuche,erfolge;
 bool anheben;
 float warten;
 readonly float[] start=new float[2];
 public float abstand;
 public float versatz=>Max(seite[0].weg,seite[1].weg);
 public bool aktiv=>versatz>.00005f||seite[0].lose||seite[1].lose;
 public bool beide=>seite[0].lose&&seite[1].lose;
 public bool richtet=>anheben;
 public int lage=>h.lagen[0]?0:2;
 public string Status=>anheben?(phase<.524f?"Bund fassen":phase<1.516f?"Hochziehen":"Lösen"):(versatz>.143f?"Abgerutscht":versatz>.006f?"Verrutscht":"");
 public Sitz(Pflege pf){this.pf=pf;h=pf.h;}
 // Slot zero is the dress. The seven inner cuts keep their own two sides.
 readonly Stand[] inventar=new Stand[16];
 int platz=-1;
 int Aktiv=>h.lagen[0]?0:2*(1+h.schnitt);
 void Merke(){if(platz>=0)Array.Copy(seite,0,inventar,platz,2);}
 public Stand[] Lager{
    get{Wechsel();Merke();return (Stand[])inventar.Clone();}
    set{
       Leeren();
       if(value!=null&&value.Length==inventar.Length)Array.Copy(value,inventar,inventar.Length);
       platz=-1;Wechsel();
    }
 }
 public void Wechsel(){
    int neu=Aktiv;
    if(platz==neu)return;
    Merke();platz=neu;
    Laden(inventar[platz],inventar[platz+1]);
 }
 public void Leeren(){Array.Clear(inventar,0,inventar.Length);platz=Aktiv;Neu();}
 public void Neu(){
    if(!frisch)Setze(false);Array.Clear(seite,0,2);Abbrechen();warten=0;frisch=true;versuche=erfolge=0;
 }
 void Abbrechen(){griff=phase=0;anheben=false;abstand=0;}
 public void Laden(Stand a,Stand b){
    Neu();seite[0]=a;seite[1]=b;warten=.434f;
 }
 static float S(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
 bool Frei=>!pf.Beschaeftigt&&!h.schaden.Feuer&&(pf.imFeld?pf.freiImFeld:h.rig.name=="atelier"||h.rig.name=="ruhe");
 bool RichtenMoeglich=>beide&&h.schaden.teile[lage].Grad<.28f&&h.schaden.teile[lage+1].Grad<.28f;
 public bool Richten(){
    if(!RichtenMoeglich||anheben)return false;
    if(!Frei){pf.hinweis="Zum Richten beide Hände freigeben";return false;}
    phase=0;anheben=true;versuche++;
    for(int s=0;s<2;s++)start[s]=seite[s].weg;
    return true;
 }
 public void Tick(float dt){
    int basis=lage;var l=h.lastpfad;
    var material=basis==2?h.wetter.Futter:h.wetter.Kleid;
    float last=Max(0,l.verhaeltnis-1);
    bool neu=false;
    for(int s=0;s<2;s++){
       var b=pf.baender[basis+s];
       bool offen=b.Sichtbar&&((b.offen&&!b.knoten)||b.Abgehaengt||b.asche>.001f);
       neu|=offen&&!seite[s].lose;
       seite[s].lose=offen;
    }
    if(dt>0){
      if(anheben&&(!RichtenMoeglich||!Frei)){
         for(int s=0;s<2;s++)seite[s].ruhe=Max(.018f,seite[s].weg);
         Abbrechen();warten=.671f;
      }
      if(neu)warten=.491f;
      if(!anheben&&Frei)warten=Max(0,warten-dt);
      if(!anheben&&pf.automatik&&warten<=0&&RichtenMoeglich&&Frei&&versatz>.041f)Richten();
      if(anheben){
         phase+=Min(.097f,dt)/(1+.477f*(basis==2?h.klima.futter:h.klima.stoff));
         griff=S(.0f,.568f,phase)*(1-S(1.71f,2.37f,phase));
         if(phase>=2.38f){Abbrechen();erfolge++;warten=1.97f;pf.hinweis="Gerichtet · Bänder weiter offen";}
      }
    }
    int z=Clamp(CeilToInt(dt*120),1,24);float ds=Min(.2f,dt)/z;
    for(int j=0;j<z;j++)for(int s=0;s<2;s++){
       ref Stand q=ref seite[s];var b=pf.baender[basis+s];
       float feucht=b.nass;
       float masse=Clamp(material.dicke,.4f,1.76f)*(1+.54f*feucht);
       float haft=Clamp(material.reibung,.25f,2.4f)*(1+feucht*.78f+b.eis*4);
       float k=Clamp(material.spannung,.28f,2.3f);
       float bewegung=h.klima.aufwand;
       bool frei=q.lose&&!b.arbeitet;
       if(frei){
          // First release takes up elastic slack. Dry friction keeps the
          // resulting offset. Repeated motion can overcome grip again.
          if(neu&&j==0)q.ruhe=Max(q.ruhe,beide?.058f:.012f);
          if(beide){
             float stoss=l.sprung?Max(.0f,last-.68f):Min(1.8f,Max(0,last-.54f))*.34f;
             float gleit=Max(0,bewegung-.16f)*.013f+stoss*.217f;
             q.ruhe+=ds*gleit*masse/(haft*k);
             q.ruhe=Clamp(q.ruhe,.013f,.219f);
          }else q.ruhe=Min(q.ruhe,.021f);
       }else q.ruhe=MoveTowards(q.ruhe,0,ds*.242f);
       float ziel=q.ruhe;
       if(anheben){
          if(phase<.603f)start[s]=q.weg;
          ziel=Lerp(start[s],.003f+.0017f*s,S(.603f+.075f*s,1.514f+.057f*s,phase));
          if(phase>1.515f){q.ruhe=.014f+.0013f*s;ziel=Lerp(ziel,q.ruhe,S(1.63f,2.09f,phase));}
       }
       float eigen=(anheben?39f:frei?12.4f:23f)*Sqrt(k/masse);
       float gegen=beide?.225f:.112f;
       float feder=(ziel-q.weg+(seite[1-s].weg-q.weg)*gegen)*eigen*eigen;
       float schub=frei&&!anheben&&!l.frei?Min(last,l.sprung?4.6f:.9f)*(beide?.97f:.107f)/haft:0;
       q.speed=Clamp((q.speed+ds*(feder+schub))/(1+ds*eigen*(1.44f+.19f*haft)),-.57f,.889f);
       q.weg=Clamp(q.weg+ds*q.speed,0,.228f);
       if(!frei&&!anheben&&q.weg<.00015f&&Abs(q.speed)<.002f){q.speed=0;q.weg=0;}
       float schutz=S(.046f,.079f,q.weg);
       q.licht=MoveTowards(q.licht,schutz,ds*(schutz>q.licht?1.18f:1.75f));
    }
 }
 // The fast path remains a fitted mesh. With missing support each control
 // point of the front panel follows neighbouring weft and warp springs.
 const int X=41,Y=23;
 const float Breite=.19f,Unten=1.20f,Oben=1.46f;
 readonly Vector3[] bahn=new Vector3[X*Y],speed=new Vector3[X*Y],kraft=new Vector3[X*Y];
 readonly Color[] pixel=new Color[X*Y];
 Texture2D feld;
 bool frisch=true;
 public void Bewegung(float dt){
    if(!aktiv){
       if(!frisch){Setze(false);frisch=true;}
       return;
    }
    if(!feld)feld=new Texture2D(X,Y,TextureFormat.RGBAFloat,false,true){name="Fadenspannung",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
    var mat=lage==2?h.wetter.Futter:h.wetter.Kleid;
    float naesse=lage==2?h.klima.futter:h.klima.stoff;
    float spannung=Clamp(mat.spannung,.31f,2.43f);
    float wind=h.wetter.wind/(1+naesse);
    float eis=.5f*(pf.baender[lage].eis+pf.baender[lage+1].eis);
    int n=Clamp(CeilToInt(dt*120),1,18);float ds=Min(dt,.15f)/n;
    for(int j=0;j<Y;j++)for(int i=0;i<X;i++){
       int z=j*X+i;
       float u=i*2f/(X-1)-1f,v=j/(Y-1f),x=Abs(u);
       float t=S(-.38f,.38f,u);
       float weg=Lerp(seite[1].weg,seite[0].weg,t);
       float lose=S(0,.026f,weg);
       float last=Min(1,weg/.181f);
       float saum=(1-S(.57f,.987f,x))*S(.05f,.83f,v);
       float kante=S(.482f,.838f,v)*(1-S(.834f,1,v));
       float phase=u*18.72f+v*5.61f+1.37f*Sin(v*6.2f+.62f*u)+.25f*Sin(h.zeit*4.43f+u*5.72f);
       float falte=Sin(phase)+.44f*Sin(2.07f*phase+u*3.1f);
       var b=pf.baender[lage+(u>0?0:1)];
       float p=(!b.LoseNaht||b.arbeitet)?0:1;
       float leicht=1/(1+naesse*1.52f+eis*2.7f);
       float luft=ClampedWind(wind)*.0019f*Sin(h.zeit*5.1f+u*4+v*7.3f);
       float stauch=lose*(.0017f+.0033f*last)*(1-.83f*eis)/(1+.24f*spannung);
       float fassen=griff*Exp(-34f*(x-.627f)*(x-.627f))*kante;
       float druck=p*saum*kante*(.0038f+.0029f*falte)+.0065f*fassen;
       var q=new Vector3(stauch*saum*Sin(phase*.55f),-weg*(.89f+.11f*saum)+stauch*saum*falte,
          Max(0,leicht*((.0041f+.0096f*last)*saum+luft*saum+druck)+stauch*falte*saum));
       if(frisch){bahn[z]=q;speed[z]=Vector3.zero;}
       pixel[z]=new Color(q.x,q.y,q.z,0);
    }
    float inv=1/(mat.dicke*(1+.58f*naesse));
    float feder=518*spannung*inv;
    for(int k=0;k<n&&ds>0;k++){
      for(int j=0;j<Y;j++)for(int i=0;i<X;i++){
         int z=j*X+i;
         var a=bahn[z];var ziel=new Vector3(pixel[z].r,pixel[z].g,pixel[z].b);
         var nachbar=bahn[j>0?z-X:z]+bahn[j<Y-1?z+X:z]-a*2;
         nachbar+=.48f*(bahn[i>0?z-1:z]+bahn[i<X-1?z+1:z]-a*2);
         kraft[z]=(ziel-a)*feder+nachbar*((184+244*eis)*spannung*inv);
      }
      for(int z=0;z<bahn.Length;z++){
         speed[z]=(speed[z]+kraft[z]*ds)/(1+ds*(21+16*naesse+11*eis)*Sqrt(spannung*inv));
         bahn[z]+=Vector3.ClampMagnitude(speed[z],1.22f)*ds;
      }
    }
    for(int z=0;z<pixel.Length;z++)pixel[z]=new Color(bahn[z].x,bahn[z].y,bahn[z].z,1);
    feld.SetPixels(pixel);feld.Apply(false,false);
    Setze(true);frisch=false;
 }
 static float ClampedWind(float v)=>Clamp(v,-5,5);
 public Vector4 spur{get;private set;}
 void Setze(bool an){
    spur=an?new Vector4(seite[0].weg,seite[1].weg,seite[0].licht,seite[1].licht):Vector4.zero;
    foreach(var m in h.stoff.Values){
       if(m.name!="nachtaster"&&m.name!="satin"&&m.name!="selvedge"&&m.name!="skin"&&m.name!="lining")continue;
       m.SetVector("_Rutsch",spur);
       if(!an||m.name=="skin"||m.name=="lining")continue;
       m.SetTexture("_Fallnetz",feld);
       pf.kontur.Setze(m);
    }
 }
 Vector3 Feld(Vector3 bind){
    float u=Clamp01(.5f+bind.x/(2*Breite))*(X-1),v=InverseLerp(Unten,Oben,bind.y)*(Y-1);
    int i=Min(X-2,(int)u),j=Min(Y-2,(int)v),z=i+j*X;
    return Vector3.Lerp(Vector3.Lerp(bahn[z],bahn[z+1],u-i),Vector3.Lerp(bahn[z+X],bahn[z+X+1],u-i),v-j);
 }
 public Vector3 Naht(Vector3 ort,Vector3 muster,bool innen=false){
    // Same gate as StoffSitz: the shader only sees a slip once _Rutsch carries one.
    if(!aktiv||!pf.kontur.bereit||Max(spur.x,spur.y)<.00001f)return ort;
    return pf.kontur.Anlegen(ort,Feld(muster),muster,innen);
 }
 readonly Stoffanker.Heft[] faden=new Stoffanker.Heft[2];
 int musterAlt=-1;
 public readonly float[] griffseite=new float[2];
 public readonly Vector3[] handort=new Vector3[2];
 public void Finger(){
    if(!anheben||griff<=0||!pf.kontur.bereit)return;
    var rig=h.rig;
    if(musterAlt!=lage*10+h.schnitt){
       musterAlt=lage*10+h.schnitt;
       for(int s=0;s<2;s++){
          var band=pf.baender[lage+s];
          if(lage==0)band.Quelle.Lese();
          faden[s]=band.Quelle.Suche((s==0?1:-1)*(lage==0?.09f:.119f),lage==0?1.39f:1.393f,.172f);
       }
    }
    abstand=0;
    for(int s=0;s<2;s++){
       var b=pf.baender[lage+s];
       string se=s==0?"_l":"_r";float sign=s==0?-1:1;
       float w=griffseite[s]=S(.054f*s,.563f+.068f*s,phase)*(1-S(1.62f+.114f*s,2.29f+.074f*s,phase));
       if(lage==0)b.Quelle.Lese();
       var ort=b.Quelle.Ort(faden[s])+b.reaktion*.648f;
       var q=Naht(ort,b.Quelle.Vorlage(faden[s]));
       pf.kontur.Stuetze(ref q,.0098f);
       handort[s]=q;
       float bogen=Sin(w*PI);
       Vector3 richtung=new Vector3(-sign*.51f,.872f,.034f).normalized;
       Vector3 normal=new Vector3(.28f*sign,.14f,1).normalized;
       Vector3 pol=rig.Lokal("upperarm"+se)+new Vector3(sign*.301f,-.412f,.024f);
       pf.Flaeche(s,q+normal*(.003f+.101f*bogen),normal,richtung,pol,w);
       if(w>.957f)abstand=Max(abstand,Vector3.Distance(pf.Ballen(s),q));
    }
    rig.Anwenden();
 }
 public void Dispose(){if(feld)Daten.Entferne(feld);pf.kontur.Dispose();}
}
}
