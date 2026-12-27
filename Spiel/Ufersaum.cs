using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Dieselbe lokale Messung an jedem See und Fluss. Ost und Süd bleiben
// Kartenkoordinaten, erst der Netzaufbau spiegelt die zweite Achse.
public sealed partial class Hain {
 internal struct Uferart {
    public int slot,typ;
    public float breite,hoch,r;
 }
 internal void Ufern(List<Uferart> liste){
    for(int k=0;k<arten.Length;k++){
       var a=arten[k];
       if(a.typ!=5&&a.typ!=2&&a.typ!=3)continue;
       liste.Add(new Uferart{slot=k,typ=a.typ,r=a.r,breite=a.breite,hoch=a.hoch});
    }
 }
 internal void AmWasser(int slot,Matrix4x4[] m,int n,Camera kamera,float distanz){
   if(n==0||kamera==null||!Messstufen.An("ufer"))return;
   Art art=arten[slot];
   var auge=kamera.transform.position;float fov=Clamp(Tan(.5f*Deg2Rad*kamera.fieldOfView)/.447f,.69f,1.22f);
   float d=distanz*fov;
   int nah=d<art.nah?0:d<art.mittel?1:2;
   for(int lod=0;lod<3;lod++){
     bool sichtbar=lod==0?d<=art.nah+art.band0+9:lod==1?d>=art.nah-art.band0-9&&d<=art.mittel+art.band1+10:d>=art.mittel-art.band1-10;
     if(!sichtbar&&lod!=nah||d>art.ende+11)continue;
     var bp=art.block[lod];bp.SetVector(LodAuge,new Vector4(auge.x,auge.y,auge.z,0));bp.SetFloat(LodFov,fov);
     foreach(var g in art.zeichen[lod]){
        if(!g.weich&&lod!=nah)continue;
        var rp=new RenderParams(g.stoff){camera=kamera,layer=27,shadowCastingMode=lod==0?UnityEngine.Rendering.ShadowCastingMode.TwoSided:UnityEngine.Rendering.ShadowCastingMode.Off,receiveShadows=true,
          lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off,reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off};
        if(g.weich)rp.matProps=bp;
        for(int i=0;i<n;i+=448)Graphics.RenderMeshInstanced(rp,g.mesh,0,m,Min(n-i,448),i);
     }
   }
 }
}
public sealed partial class Weltmodell { public int StandortSaat=>seed; }
public sealed class Ufersaum:IDisposable {
 readonly Hain hain;
 readonly List<Hain.Uferart> arten=new List<Hain.Uferart>();
 readonly List<Hain.Uferart> bogen=new List<Hain.Uferart>();
 readonly List<Hain.Uferart> felsarten=new List<Hain.Uferart>();
 readonly List<Hain.Uferart> bush=new List<Hain.Uferart>();
 readonly Plane[] ebenen=new Plane[6];
 static readonly int Maske=Shader.PropertyToID("_SaumFeuchte"),Mitte=Shader.PropertyToID("_SaumOrt");
 const int Seite=144;
 readonly Color32[] daten=new Color32[Seite*Seite];
 readonly Texture2D feuchte;
 bool neu;
 sealed class Reihe {
    public int anzahl;public Matrix4x4[] matrizen=new Matrix4x4[16];
    public void Dazu(Matrix4x4 m){if(anzahl==matrizen.Length)Array.Resize(ref matrizen,anzahl*2);matrizen[anzahl++]=m;}
 }
 void Instance(Kachel b,int typ,Vector3 p,float h,Vector3 normal,float breite=1,float tiefe=1){
    var liste=typ==2?bush:typ==3?bogen:felsarten;if(liste.Count==0)return;
    var a=liste[Min((int)(W()*liste.Count),liste.Count-1)];
    float sk=h/Max(.16f,a.hoch);
    if(typ==5)sk=Min(sk,h*1.72f/Max(.15f,a.breite));
    Vector3 mass=new Vector3(sk*breite,sk,sk*tiefe);
    var dreh=Quaternion.FromToRotation(O,normal)*Quaternion.Euler(0f,typ==5?W(-14,14)+31f:W(0,360),0f);
    var m=Matrix4x4.TRS(p,dreh,mass);
    if(!b.typen.TryGetValue(a.slot,out var reihe)){reihe=new Reihe();b.typen.Add(a.slot,reihe);}
    reihe.Dazu(m);
 }
 void Zeigen(Camera cam){
   if(cam==null||hain==null)return;
   GeometryUtility.CalculateFrustumPlanes(cam,ebenen);Vector3 auge=cam.transform.position;
   foreach(var kv in aktiv){
      var b=kv.Value;
      if(b.typen.Count==0)continue;
      var to=b.ort-auge;to.y=0;float d=to.magnitude;
      if(d>33)continue;
      var box=new Bounds(new Vector3(b.ort.x,b.ort.y,b.ort.z),new Vector3(K+4,18,K+4));
      if(!GeometryUtility.TestPlanesAABB(ebenen,box))continue;
      foreach(var paar in b.typen)hain.AmWasser(paar.Key,paar.Value.matrizen,paar.Value.anzahl,cam,d);
   }
 }
 void Legen(){
    if(!neu)return;neu=false;Array.Clear(daten,0,daten.Length);
    int x0=(ax-4)*K,y0=(ay-4)*K;
    foreach(var item in aktiv){
       if(item.Value.werte==null)continue;
       int sx=((int)(item.Key>>32)-ax+4)*B,sy=(unchecked((int)(uint)item.Key)-ay+4)*B;
       if(sx<0||sy<0||sx+B>Seite||sy+B>Seite)continue;
       for(int j=0;j<B;j++)Array.Copy(item.Value.werte,j*B,daten,sx+(j+sy)*Seite,B);
    }
    feuchte.SetPixels32(daten);feuchte.Apply(false,false);
    Shader.SetGlobalTexture(Maske,feuchte);
    Shader.SetGlobalVector(Mitte,new Vector4(x0,y0,2f/Seite,1f));
 }
 readonly Fahrt f;
 readonly Transform parent;
 readonly Material mat;
 const int K=8, B=16, Elf=6, N=B+1+2*Elf;
 readonly Dictionary<long,Kachel> aktiv=new Dictionary<long,Kachel>();
 readonly List<long> alt=new List<long>();
 static long Kennung(int x,int y)=>((long)x<<32)|(uint)y;
 public int Teile=>aktiv.Count;
 public int Bueschel,Farn,Blumen,Steine,Schlamm,Algen,Unterwasser,Dreiecke;
 public float Aufbauzeit;
 static readonly int Kontakt=Shader.PropertyToID("_Uferkontakt");
 sealed class Kachel {
    public GameObject go; public Mesh m;public Vector3 ort;public Color32[] werte;
    public readonly Dictionary<int,Reihe> typen=new Dictionary<int,Reihe>();
    public int gras,farn,blume,stein,erde,alge,aquatisch,dreiecke;
 }
 readonly struct Punkt {
   public readonly float h,w;public readonly bool wasser;
   public Punkt(float h,float w,bool wasser){this.h=h;this.w=w;this.wasser=wasser;}
 }
 readonly Punkt[] gitter=new Punkt[N*N];
 readonly List<Vector3> pos=new List<Vector3>(12288);
 readonly List<Vector2> uv=new List<Vector2>(12288);
 readonly List<Color32> farbe=new List<Color32>(12288);
 readonly List<int> index=new List<int>(36864);
 readonly int saat;
 uint z;
 float W(){unchecked{z^=z<<13;z^=z>>17;z^=z<<5;}return (z&0xFFFFFFu)/16777216f;}
 float W(float a,float b)=>a+(b-a)*W();
 Vector3 Dir(float w)=>new Vector3(Cos(w),0,Sin(w));
 uint Los(int x,int y){unchecked{
    uint s=(uint)x*0x85ebca6bu^(uint)y*0xc2b2ae35u^(uint)saat;
    s=(s^(s>>16))*0x7feb352du;s=(s^(s>>15))*0x846ca68bu;return (s^(s>>16))|1u;}}
 static readonly Vector3 O=Vector3.up;
 static Color C(int rgb,float wert=1f)=>new Color(((rgb>>16)&255)*wert/255f,((rgb>>8)&255)*wert/255f,(rgb&255)*wert/255f,1);
 int V(Vector3 p,int art,Color c,float b=0,float ao=1){
    int i=pos.Count;c.a=ao;pos.Add(p);farbe.Add(c);uv.Add(new Vector2(art,b));return i;}
 void D(int a,int b,int c){index.Add(a);index.Add(b);index.Add(c);}
 void Q(int a,int b,int c,int d){D(a,b,c);D(c,b,d);}
 static bool Innen(float x,float y)=>x>=-208&&x<=208&&y>=-240&&y<=176;
 Punkt Wert(float x,float y){
    if(Innen(x,y)){
       float h=f.g.GrundHoehe(new Vector2(x,y));
       return new Punkt(h,Wasserreise.Pegel,x>=-204&&x<=207&&y>=-239&&y<=175&&h<Wasserreise.Pegel);
    }
    if(f.g.weltmodell==null)return new Punkt(9999,0,false);
    var a=f.g.weltmodell.Ort(x,y);
    return new Punkt((float)a.Hoehe,(float)a.Wasserstand,a.Gueltig&&a.Wasser&&a.Wassertiefe>.002);
 }
 public Ufersaum(Fahrt f,Transform parent,Hain hain){
    this.hain=hain;
    if(hain!=null){
      hain.Ufern(arten);
      foreach(var a in arten){
        if(a.typ==3)bogen.Add(a);else if(a.typ==2)bush.Add(a);else if(a.typ==5&&a.r>.8f)felsarten.Add(a);
      }
    }
    feuchte=new Texture2D(Seite,Seite,TextureFormat.RGBA32,false,true){name="Uferzone der geladenen Welt",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
    this.f=f;this.parent=parent;saat=f.g.weltmodell!=null?f.g.weltmodell.StandortSaat:63533777;
    var shader=Resources.Load<Shader>("Shader/Ufergrund")??Shader.Find("Aschflut/Ufergrund");
    if(shader==null||!shader.isSupported)throw new InvalidOperationException("Ufergrund fehlt");
    mat=new Material(shader){name="Ufersaum · nasse Erde, Fels, Blätter"};
 }
 void Anzahl(Kachel b,int s){
    Bueschel+=s*b.gras;Farn+=s*b.farn;Blumen+=s*b.blume;Steine+=s*b.stein;
    Schlamm+=s*b.erde;Algen+=s*b.alge;Unterwasser+=s*b.aquatisch;Dreiecke+=s*b.dreiecke;
 }
 void Weg(Kachel b){
    Anzahl(b,-1);
    if(b.go!=null){b.go.SetActive(false);Daten.Entferne(b.go);}
    if(b.m!=null)Daten.Entferne(b.m);
 }
 bool fertig=false;
 int ax=int.MinValue,ay=int.MinValue;
 public void Tick(float dt,Camera cam){
    if(mat==null||!f.g.Bruch)return;
    var p=f.p.ort;int x=FloorToInt(p.x/K),y=FloorToInt(p.y/K);
    Shader.SetGlobalVector(Kontakt,new Vector4(p.x,-p.y,f.g.Hoehe(p),1));
    if(x!=ax||y!=ay){
      fertig=false;neu=true;ax=x;ay=y;alt.Clear();
      foreach(var kv in aktiv)if(Abs((int)(kv.Key>>32)-x)>4||Abs(unchecked((int)(uint)kv.Key)-y)>4)alt.Add(kv.Key);
      foreach(long k in alt){Weg(aktiv[k]);aktiv.Remove(k);}
    }
    if(fertig){Zeigen(cam);return;}
    int n=0;
    float start=Time.realtimeSinceStartup;
    for(int r=0;r<=3;r++)for(int dz=-r;dz<=r;dz++)for(int dx=-r;dx<=r;dx++){
       if(Max(Abs(dx),Abs(dz))!=r)continue;
       long k=Kennung(x+dx,y+dz);if(aktiv.ContainsKey(k))continue;
       var b=new Kachel();aktiv.Add(k,b);Bauen((x+dx)*K,(y+dz)*K,b);Anzahl(b,1);if(b.werte!=null)neu=true;
       float ms=(Time.realtimeSinceStartup-start)*1000;
       if(++n>=5||ms>1.6f){Aufbauzeit+=ms;Legen();Zeigen(cam);return;}
    }
    Aufbauzeit+=(Time.realtimeSinceStartup-start)*1000;fertig=true;Legen();Zeigen(cam);
 }
 public void Dispose(){
    foreach(var kv in aktiv)Weg(kv.Value);aktiv.Clear();
    Shader.SetGlobalVector(Kontakt,Vector4.zero);Daten.Entferne(mat);Shader.SetGlobalVector(Mitte,Vector4.zero);Daten.Entferne(feuchte);
 }
 // Interpolation exakt über der jeweiligen Geländediagonale.
 float H(int i,float u,float v){
    if(u+v<=1)return gitter[i].h*(1-u-v)+gitter[i+1].h*u+gitter[i+N].h*v;
    return gitter[i+N+1].h*(u+v-1)+gitter[i+N].h*(1-u)+gitter[i+1].h*(1-v);
 }
 float PegelBei(int i){
    if(gitter[i].wasser)return gitter[i].w;
    int best=Elf*Elf+1;float w=-9999;
    for(int ry=-Elf;ry<=Elf;ry++)for(int rx=-Elf;rx<=Elf;rx++){
       int d=ry*ry+rx*rx;if(d>=best)continue;
       var n=gitter[i+rx+ry*N];if(n.wasser){w=n.w;best=d;}
    }
    return w;
 }
 void Boden(Kachel b,int i,float w,float felswert,int xx,int yy,float gruppe){
    if(b.werte==null)b.werte=new Color32[B*B];
    float e=gitter[i].h-w;
    float breit=1f-Clamp01((Abs(e)-.99f)*1.6f);
    b.werte[xx+yy*B]=new Color(Clamp01(.60f-.79f*e),breit,Clamp01(felswert),gruppe);
    if(felswert>.66f)b.alge++;else b.erde++;
 }
 // Sanft gebogenes Blatt oder Halm mit breiterem Bauch und auslaufender Spitze.
 void Blatt(Vector3 p,Vector3 hoch,Vector3 bogen,Vector3 breite,int art,Color c,float f=1){
    int s=pos.Count;
    V(p-breite*.45f,art,c*.62f,0,.47f);V(p+breite*.45f,art,c*.62f,0,.47f);
    Vector3 m=p+hoch*.49f+bogen*.21f,v=p+hoch*.8f+bogen*.63f;
    V(m-breite,art,c*.90f,.43f*f,.87f);V(m+breite,art,c*.98f,.43f*f,.87f);
    V(v-breite*.62f,art,c*1.11f,.78f*f);V(v+breite*.62f,art,c*1.19f,.78f*f);
    V(p+hoch+bogen,art,c*1.18f,f);Q(s,s+1,s+2,s+3);Q(s+2,s+3,s+4,s+5);D(s+4,s+5,s+6);
 }
 void Halm(Vector3 p,Vector3 ende,float r,int art,Color c,float b1,float b2){
    int s=pos.Count;
    Vector3 x=(ende-p).normalized,seit=Vector3.Cross(x,Abs(x.y)>.86f?Vector3.right:O).normalized;
    Vector3 quer=Vector3.Cross(seit,x);
    for(int j=0;j<3;j++){
       float a=2.0943951f*j;
       var q=r*(Cos(a)*seit+Sin(a)*quer);
       V(p+q,art,c*.77f,b1,.76f);V(ende+q*.76f,art,c,b2);
    }
    Q(s,s+1,s+2,s+3);Q(s+2,s+3,s+4,s+5);Q(s+4,s+5,s,s+1);D(s+1,s+5,s+3);
 }
 void Rosette(Vector3 p,float h,int n,Vector3 weg,int grund,bool stock,bool tief=false){
    float a=W(0,6.28f);
    for(int j=0;j<n;j++){
        var d=Dir(a+j*2.39f+W(-.27f,.27f));var b=new Vector3(-d.z,0,d.x);
        var farbe=C(grund,W(.68f,1.24f));
        if(!tief&&j%6==0)farbe=Color.Lerp(farbe,C(0xb9944f),W(.22f,.84f));
        float laenge=h*W(.43f,1.22f);
        var st=p+d*W(.005f,.091f)*h;
        float fall=W(.02f,.72f);
        var oben=O*laenge;
        var krumm=(d*fall+weg*.27f-O*(fall*fall*.65f))*laenge;
        float r=W(.009f,.023f)*(stock?.8f:1f)*Clamp(h+.18f,.49f,1.1f);
        Blatt(st,oben,krumm,b*r,tief?8:4,farbe,Min(1,h*1.27f));
        if(stock&&j%8==1){
           var sp=st+(O*1.14f+d*.17f)*laenge;
           Halm(st,sp,.006f,4,C(0x969650),0,1);
           Halm(sp-O*.10f,sp+O*.04f,.019f,4,C(0x8e532b),.92f,1);
        }
    }
 }
 void Farnwedel(Vector3 p,Vector3 weg,float laenge){
    var d=Dir(W(0,6.28f));
    float a=Atan2(weg.z,weg.x);
    for(int j=0;j<6;j++){
       float w=a+W(-1.64f,1.64f);
       d=Dir(w);
       Vector3 seit=new Vector3(-d.z,0,d.x);
       float l=laenge*W(.62f,1.08f);
       var bogen=d*W(.49f,1.0f)*l-O*l*W(.43f,1.13f);
       var oben=(d*.29f+O)*l;
       var c=Color.Lerp(C(0x51752e),C(0x92a448),W());
       Blatt(p,oben,bogen,seit*.015f,4,c,.58f);
       for(int t=1;t<=8;t++){
           float u=.10f+.101f*t;
           var m=p+oben*u+bogen*(u*u);
           float br=l*(.028f+.154f*Sin(3.14159f*u));
           var q=(oben+bogen*2f*u).normalized;
           for(int sd=-1;sd<=1;sd+=2){
              var aus=(seit*sd+q*.55f)*br;
              int s=pos.Count;
              V(m-q*.014f,4,c*.78f,.52f*u);V(m+q*.021f,4,c,.52f*u);
              V(m+aus*.49f-q*.018f+O*.01f,4,c,.52f*u);V(m+aus*.53f+q*.015f+O*.01f,4,c*1.16f,.52f*u);
              V(m+aus,4,c*1.11f,.52f*u);Q(s,s+1,s+2,s+3);D(s+2,s+3,s+4);
           }
       }
    }
 }
 void Bluete(Vector3 p,float h,bool rosa){
    int zahl=rosa?3:5;
    for(int i=0;i<zahl;i++){
       var d=Dir(W(0,6.28f));
       float l=h*W(.55f,1.02f);
       var ziel=p+O*l+d*W(.065f,.21f);
       var stamm=C(0x738a39);
       Halm(p,ziel,.005f,4,stamm,0,l);
       for(int j=0;j<3;j++){
          var richt=Dir(j*2.4f+i*1.4f);
          Blatt(Vector3.Lerp(p,ziel,.27f+j*.14f),richt*.066f+O*.067f,richt*.039f-O*.033f,Vector3.Cross(O,richt)*.019f,4,stamm,l*.56f);
       }
       int n=rosa?10:1;
       var basis=rosa?C(0xd34f89):C(0xfaa819);
       for(int j=0;j<n;j++){
          var m=ziel-O*(.017f*j)+Dir(j*2.4f)*.011f;
          var blattfarbe=Color.Lerp(basis,rosa?C(0xffafbf):C(0xffdd46),W(.07f,.73f));
          float r=rosa?.022f:.039f;
          for(int k=0;k<5;k++){
             var v=Dir(k*1.257f+j*1.4f);
             var seit=Vector3.Cross(v,O)*r*.48f;
             int s=pos.Count;var mitte=m+v*(r*.69f)+O*(r*.31f);
             V(m-O*.004f,5,basis,l);V(mitte-seit,5,blattfarbe,l);
             V(mitte+seit,5,blattfarbe*1.07f,l);V(m+v*r+O*W(.002f,.029f),5,blattfarbe*1.13f,l);
             Q(s,s+1,s+2,s+3);
          }
          if(!rosa)Halm(m-O*.005f,m+O*.016f,.013f,5,C(0xffb620),l,l);
       }
    }
 }
 void Bauen(int bx,int by,Kachel b){
    // Grobe Suche vor dem dichten Gitter. Es werden nur Randkacheln vernetzt.
    bool nass=false,oben=false;
    for(int j=0;j<N;j+=2)for(int i=0;i<N;i+=2){
       var a=Wert(bx+(i-Elf)*.5f,by+(j-Elf)*.5f);
       gitter[i+N*j]=a;nass|=a.wasser;oben|=!a.wasser||a.w-a.h<1.53f;
    }
    if(!nass||!oben)return;
    for(int j=0;j<N;j++)for(int i=0;i<N;i++){
       if(((i|j)&1)==0)continue;
       gitter[i+N*j]=Wert(bx+(i-Elf)*.5f,by+(j-Elf)*.5f);
    }
    b.ort=new Vector3(bx+4,gitter[Elf+(B/2)+N*(Elf+B/2)].h,-by-4);
    pos.Clear();index.Clear();farbe.Clear();uv.Clear();
    for(int yy=0;yy<B;yy++)for(int xx=0;xx<B;xx++){
       int i=xx+Elf+N*(yy+Elf);
       float w=PegelBei(i);if(w< -9000)continue;
       float x=bx+xx*.5f,y=by+yy*.5f;
       z=Los(bx*2+xx,by*2+yy);
       float u=W(.105f,.895f),v=W(.105f,.895f),h=H(i,u,v);
       float e=h-w;
       if(e< -1.60f||e>4.18f)continue;
       float dx=gitter[i+1].h+gitter[i+N+1].h-gitter[i].h-gitter[i+N].h;
       float dy=gitter[i+N].h+gitter[i+N+1].h-gitter[i].h-gitter[i+1].h;
       float steil=Sqrt(dx*dx+dy*dy);
       var weg=steil>.005f?new Vector3(-dx,0,dy)/steil:Dir(W(0,6.28f));
       var seit=new Vector3(-weg.z,0,weg.x);
       var p=new Vector3(x+u*.5f,h,-y-v*.5f);
       var feld=f.g.weltmodell!=null?f.g.weltmodell.Ort(p.x,-p.z):default(WeltOrt);
       float sonne=feld.Gueltig?feld.Licht:.65f;
       float strom=feld.Gueltig?(float)Sqrt((float)(feld.StroemungX*feld.StroemungX+feld.StroemungZ*feld.StroemungZ)):0;
       float gruppe=PerlinNoise(p.x*.56f+17.9f,-p.z*.57f+43.1f);
       float gruppe2=PerlinNoise(p.x*.27f+91.9f,-p.z*.39f+39.1f);
       float felswert=Clamp01(.60f*steil+.42f*feld.SubstratFels+.21f*(gruppe-.5f));
       bool fels=steil>.88f||felswert>.67f||feld.SubstratFels>.81f;
       bool kaltesUfer=feld.Hoehenlage>.9f&&h>540;
       float keim=Clamp01(.15f+1.55f*(gruppe-.21f)+.67f*(gruppe2-.53f)-feld.Stoerung*.62f);
       Boden(b,i,w,felswert,xx,yy,gruppe2);
       var fuss=p-O*.029f;
       if(fels){
          // Feuchte Wand mit flach aus der Wand ragenden, geschichteten
          // Blöcken. Wurzeln ragen in Richtung des freien Halbraums.
          Vector3 norm=(O+steil*weg).normalized;
          float ablage=PerlinNoise(.22f*p.x+.17f*p.z+8.41f,h*.77f+p.z*.212f+32.95f);
          if(W()<(.035f+Clamp01((ablage-.49f)*6f)*.38f)&&e>-.82f){
             float l=W(.17f,.52f);
             if(W()<.21f&&e>.2f)l*=1.37f;
             Instance(b,5,p-norm*(l*.30f),l,norm,W(1.83f,3.54f),W(1.38f,2.38f));b.stein++;
          }
          if(e<=.17f&&e>-.57f&&W()<.67f){
             Rosette(fuss,W(.26f,.58f),13,weg,0x799638,false,true);b.alge++;
          }
          if(e>-.08f&&e<3.96f){
             float k=keim*(kaltesUfer?.44f:1.6f)*Clamp01(1.42f-e*.21f);
             if(ablage<.52f&&W()<.36f*k&&e>-.02f){
                Instance(b,2,fuss-weg*.031f,W(.37f,1.01f),Vector3.Slerp(O,norm,.19f));b.gras++;
             }
             if(W()<k*.44f+.09f){
                Instance(b,3,fuss-weg*.02f,W(.23f,.68f),Vector3.Slerp(O,norm,.26f),W(.80f,1.43f),W(.89f,1.30f));b.farn++;
             }
             if(W()<k*.25f){Farnwedel(fuss,weg,W(.33f,.67f));b.farn++;}
             if(W()<k+.19f){
                Rosette(fuss,W(.28f,.61f),16,weg,gruppe2>.45f?0x75943a:0x9ca244,false);b.gras++;
             }
             if(W()<k*.30f&&steil<2.42f&&e>.12f&&sonne>.24f&&!kaltesUfer){
                Bluete(fuss,W(.30f,.58f),gruppe2>.49f);b.blume++;
             }
             if(W()<k*.56f&&steil>.74f){
                for(int r=0;r<6;r++){
                   var dir=seit*W(-.15f,.15f);
                   Blatt(fuss,weg*.064f+dir+O*.051f,weg*.064f-O*W(.14f,.57f),seit*.021f,2,C(0x648231,W(.63f,1.11f)),.42f);
                }
             }
          }
       }else{
          if(W()<.28f&&e>-.75f&&e<1.1f){
             float l=W(.045f,.147f);
             Instance(b,5,p-O*.024f,l,O,W(1f,1.7f),1.1f);b.stein++;
          }
          if(e<=-.30f){
             if(e> -1.42f&&W()<keim*(strom>.8f?.17f:.49f)){
                 Rosette(fuss,W(.16f,Min(.57f,-e*.78f)),10,weg,0x517735,false,true);b.aquatisch++;
             }
          }else if(e<2.4f){
             float k=keim*(kaltesUfer?.31f:1.32f)*Clamp01(1.22f-.43f*e);
             if(W()<k){
                bool rohr=e<.30f&&gruppe2>.42f&&strom<.74f;
                Rosette(fuss,rohr?W(.67f,1.26f):W(.24f,.62f),rohr?19:15,weg,rohr?0x79932f:0x8e9b33,rohr);b.gras++;
             }
             if(e>-.04f&&e<.93f&&W()<k*.29f&&sonne>.31f&&!kaltesUfer){
                 bool rosa=gruppe>.58f;Bluete(fuss,rosa?W(.53f,.76f):W(.28f,.45f),rosa);b.blume++;
             }
             if(e>.16f&&sonne<.54f&&W()<k*.12f){Farnwedel(fuss,weg,W(.28f,.57f));b.farn++;}
          }
       }
    }
    if(index.Count==0)return;
    var m=b.m=new Mesh{name="Ufervegetation "+bx+" / "+by};
    if(pos.Count>65534)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
    m.SetVertices(pos);m.SetUVs(0,uv);m.SetColors(farbe);m.SetTriangles(index,0);
    m.RecalculateNormals();m.RecalculateBounds();var gr=m.bounds;gr.Expand(.55f);m.bounds=gr;
    b.dreiecke=index.Count/3;
    b.go=new GameObject(m.name);b.go.layer=28;b.go.transform.SetParent(parent,false);
    b.go.AddComponent<MeshFilter>().sharedMesh=m;
    var mr=b.go.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;
    mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
 }
}
}
