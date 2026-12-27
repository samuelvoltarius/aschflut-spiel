using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// O160: Der Hut sitzt um den Kopf statt darauf. Jede Hutform wird an den gemessenen Kopf samt Haar gelegt
// (Kopftafel, Hülle aus Muetzenform): Band ringsum anliegend, vorn knapp über den Brauen, im Nacken tiefer.
internal static class Hutsitz {
 public static bool Alt; // nur für den Vergleich in der Probe
 const float LUFT=.0030f;
 static float S(float a,float b,float x){x=Clamp01((x-a)/(b-a));return x*x*(3-2*x);}
 // jorin, bram: Anteile der Kopfformen am Gesicht in Prozent, der Rest ist Falk (wie die Blendformen der Tracht).
 // v im Raum des Huts, aufrecht, +Z Nase. y0,z0: Lage des Huts im Bindemaß. a,b: Halbachsen des Hutbands. hebe: um so viel steigt die Krempe vorn.
 public static void Anpassen(List<Vector3> v,float y0,float z0,float a,float b,float hebe,float jorin,float bram){
  if(Alt)return;
  var m=Muetzenform.Kopfmitte+new Vector3(0,1.749f-y0,.043f-z0);
  float Huelle(float th,float ph)=>Muetzenform.Huelle(3,th,ph)*(1-(jorin+bram)*.01f)+Muetzenform.Huelle(4,th,ph)*jorin*.01f+Muetzenform.Huelle(5,th,ph)*bram*.01f+LUFT;
  float Radius(float th,float y){float ph=0;for(int k=0;k<8;k++)ph=Asin(Clamp((y-m.y)/Huelle(th,ph),-.75f,.97f));return Huelle(th,ph)*Cos(ph);}
  for(int i=0;i<v.Count;i++){
   var p=v[i];float r=new Vector2(p.x,p.z).magnitude,rho=new Vector2(p.x/a,p.z/b).magnitude,th=r>1e-4f?Atan2(p.x,p.z):0,c=Cos(th);
   float senk=(-.0265f+.0095f*c*Min(1,rho))*(1-.65f*S(.03f,.11f,p.y)),y=p.y+senk;bool krempe=rho>1.005f&&p.y<.030f;
   float band=Radius(th,Clamp(y,-.004f+senk,.036f+senk)),er=rho>1e-4f?r/rho:0;
   float weit=krempe?band+(rho-1)*er:band*rho;
   if(krempe)y+=hebe*Max(0,c)*S(.005f,.075f,(rho-1)*er);
   // Krone nirgends im Haar: unten waagrecht hinaus (schräg rutschte der Kronenfuß unter die Krempe), oben strahlenförmig. Das Innenfutter bleibt.
   bool fuss=p.y<.045f;if(fuss&&!krempe&&rho>.97f)weit=Max(weit,Radius(th,y));
   var q=new Vector3(m.x+Sin(th)*weit,y,m.z+Cos(th)*weit);
   if(!fuss){var d=q-m;float l=d.magnitude,soll=Huelle(Atan2(d.x,d.z),Asin(Clamp(d.y/Max(l,1e-5f),-1,1)));if(l<soll)q=m+d*(soll/Max(l,1e-5f));}
   v[i]=q;
  }
 }
}
public partial class Ablauf {
 // --hutsitz [--hutalt] [--nurhut Name]: Wie sitzt der Hut? Luft zwischen Haar und Hutband, Höhe über den Brauen, Haar durch die Hutwand,
 // in Ruhe, im Gehen und beim Ziehen des Wagens, dazu die einfachen Fernfiguren.
 IEnumerator Hutsitzprobe(){
  int fehler=0,geprueft=0;var de=CultureInfo.InvariantCulture;Hutsitz.Alt=Flag("--hutalt");string nur=Arg("--nurhut","");
  void Info(string t)=>Log("HUTSITZ | "+t);
  void Soll(bool ok,string t){geprueft++;if(ok)Info("ok | "+t);else{fehler++;Log("ABWEICHUNG | HUTSITZ | "+t);}}
  string Mm(float x)=>(x*1000).ToString("F1",de);
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);f.DorfWetter=()=>new Vector4(0,16,0,1);
  var platz=f.g.Nahe(f.p.ort+new Vector2(6,5),1.2f,true,f.p.ort);var bild=new Mesh();versteckt=true;
  const int W=24,H=26;const float DY=.006f,Y0=-.06f;
  foreach(var rolle in new (string name,int beruf,string hut,float y0,float z0,string person)[]{
   ("Haendler",-1,"Hutkrempe",1.753f,.025f,Dorfpersonen.Haendler),("Nachbar",Berufstracht.Nachbar,"Filzhut",1.750f,.022f,Dorfpersonen.Nachbar),("Feldkraft",Berufstracht.Ackerbauer,"Erntehut",1.752f,.025f,Fahrt.FeldPerson),("Wegmacher",Berufstracht.Wegmacher,"Filzhut",1.752f,.025f,null),
   ("Baecker",Berufstracht.Baecker,"Backhaube",1.754f,.025f,Fahrt.BaeckerPerson),("Lagermeister",Berufstracht.Lagermeister,"Wollkappe",1.754f,.025f,Vorortkraft.Id),("Brueckenbauer",Berufstracht.Brueckenbauer,"Wollkappe",1.754f,.025f,null)}){
   if(nur!=""&&nur!=rolle.name)continue;
   var g=GastImSpiel(3);g.ort.name="Hutsitz "+rolle.name;g.Zeige(true);var tracht=rolle.beruf>=0?Berufstracht.Versuche(g,rolle.beruf):null;var handel=rolle.beruf<0?Haendlerbild.Versuche(g):null;
   var hut=g.ort.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.EndsWith(rolle.hut));
   if(!hut){Soll(false,rolle.name+" ohne "+rolle.hut);g.Zeige(false);continue;}
   var karren=handel!=null?new Handelskarren():null;karren?.Zeige(false);
   var netze=g.ort.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>r.enabled&&(r.name=="Gesicht_und_Haende"||r.name.StartsWith("Haar_Kurzschnitt")||r.name=="Brauen_Augenwinkel")).ToArray();
   var hm=hut.GetComponent<MeshFilter>().sharedMesh;var ho=hm.vertices;var tri=hm.triangles;var mitte=Muetzenform.Kopfmitte+new Vector3(0,1.749f-rolle.y0,.043f-rolle.z0);
   int Winkel(Vector3 p)=>(int)(Repeat(Atan2(p.x-mitte.x,p.z-mitte.z)/(2*PI)+.5f/W,1)*W)%W;int Lage(float y)=>FloorToInt((y-Y0)/DY);float Weit(Vector3 p)=>new Vector2(p.x-mitte.x,p.z-mitte.z).magnitude;
   // Senkrechte Hutwand innen und größte Weite außen je Höhe und Winkel.
   var innen=new float[H,W];var aussen=new float[H,W];var steil=new float[H,W];for(int h=0;h<H;h++)for(int w=0;w<W;w++)innen[h,w]=9;
   var vorn=new List<Vector3>();
   for(int i=0;i<tri.Length;i+=3){
    Vector3 A=ho[tri[i]],B=ho[tri[i+1]],C=ho[tri[i+2]];bool wand=Abs(Vector3.Cross(B-A,C-A).normalized.y)<.6f;
    for(int a=0;a<=5;a++)for(int b=0;a+b<=5;b++){var p=(A*a+B*b+C*(5-a-b))/5f;int h=Lage(p.y);if(h<0||h>=H)continue;int w=Winkel(p);float r=Weit(p);aussen[h,w]=Max(aussen[h,w],r);if(wand&&r<.17f){innen[h,w]=Min(innen[h,w],r);steil[h,w]=Max(steil[h,w],r);}if((w<=1||w>=W-1)&&r<.17f)vorn.Add(p);}
   }
   float t=0,gier=220;var ort=platz; // die Nase zeigt nach -Z
   var wer=Dorfpersonen.Von(rolle.person);Dorfmann form=null;
   void Schritt(string verb,float dt,bool zieht){
    t+=dt;var fuss=f.g.Szene(ort);g.ort.SetPositionAndRotation(fuss,Quaternion.Euler(0,gier,0));Gastwetter(g);g.Spiele(verb,t,dt);
    if(zieht){var vor=-g.ort.forward;var o=fuss-vor*1.35f;karren.Zeige(true);karren.Setze(o,Fahrt.Winkel(new Vector2(vor.x,-vor.z)),0,0,0);}
    tracht?.Nachpose(false,false);handel?.Nachpose(zieht?karren:null,zieht,false,dt);if(zieht)karren.Griffe(handel.Griff(1),handel.Griff(0));
    if(form==null&&wer!=null){form=new Dorfmann(g,tracht,wer);form.Formen();}form?.Tick(dt,zieht,false); // Kopfform und Haarschnitt der Person, wie im Dorf
   }
   foreach(var fall in new[]{("Ruhe","idle",false),("Gehen","move",false),("Ziehen","move",true)}){
    if(fall.Item3&&handel==null)continue;
    float luft=0,raus=0,braue=-9,unten=9;int lw=0,rausN=0;
    for(int i=0;i<45;i++){
     Schritt(fall.Item2,i==0&&!fall.Item3?1:.033f,fall.Item3);if(i%6==0)yield return null;if(i%22!=21)continue;
     var kopf=new float[H,W];
     foreach(var r in netze){
      r.BakeMesh(bild,true);var M=hut.worldToLocalMatrix*r.transform.localToWorldMatrix;
      foreach(var x in bild.vertices){var p=M.MultiplyPoint3x4(x);if(p.y<-.2f||p.y>.2f||Weit(p)>.2f)continue;if(r.name=="Brauen_Augenwinkel"){if(Abs(p.x)<.05f)braue=Max(braue,p.y);continue;}int h=Lage(p.y);if(h>=0&&h<H){int w=Winkel(p);kopf[h,w]=Max(kopf[h,w],Weit(p));}}
     }
     for(int w=0;w<W;w++){
      float eng=9;for(int h=0;h<H;h++){if(kopf[h,w]<=0)continue;if(innen[h,w]<9)eng=Min(eng,Abs(innen[h,w]-kopf[h,w]));// Gegen die steile Wand messen: Die Krempe auf gleicher Höhe verdeckt nichts. Die unterste Zeile ist nur halb Hut.
       if(h>0&&h<H-1&&steil[h,w]>0&&steil[h+1,w]>0&&(steil[h-1,w]>0||aussen[h-1,w]>.15f)&&kopf[h,w]>steil[h,w]+.0015f){rausN++;raus=Max(raus,kopf[h,w]-steil[h,w]);}}
      if(eng>luft){luft=eng;lw=w;}
     }
     foreach(var p in vorn){float k=0;int h=Lage(p.y);for(int q=-1;q<=1;q++)if(h+q>=0&&h+q<H)k=Max(k,kopf[h+q,Winkel(p)]);if(Weit(p)>k-.002f)unten=Min(unten,p.y);}
    }
    float ueber=unten-braue;
    float Rand(int w){for(int h=0;h<H;h++)if(innen[h,w]<9)return Y0+h*DY;return 9;}
    float hinten=Rand(W/2),vo=Rand(0);
    Soll(luft<.010f,rolle.name+" "+fall.Item1+" | Luft zwischen Haar und Hutband höchstens "+Mm(luft)+" mm (bei "+lw*360/W+" Grad)");
    Soll(ueber>.002f&&ueber<.016f,rolle.name+" "+fall.Item1+" | Hutrand über den Brauen "+Mm(ueber)+" mm");
    Soll(rausN==0,rolle.name+" "+fall.Item1+" | Haar durch die Hutwand "+rausN+" Felder, bis "+Mm(raus)+" mm");
    if(fall.Item1=="Ruhe")Soll(hinten<vo-.004f,rolle.name+" | Hutband im Nacken "+Mm(vo-hinten)+" mm tiefer als an der Stirn");
    var hp=hut.position;var bl=-gier*Deg2Rad;int s=0;foreach(float dw in new[]{0f,.5f*PI,PI,.7f}){Blick(hp+Vector3.down*.07f,.03f,bl+dw,1.15f);yield return null;Foto((Hutsitz.Alt?"alt_":"neu_")+rolle.name+"_"+fall.Item1+"_"+new[]{"vorn","seite","hinten","halb"}[s++],900,900);if(fall.Item1!="Ruhe"&&s==2)break;}
    if(fall.Item1=="Ruhe"){Blick(g.ort.position+Vector3.up*.95f,.1f,bl+.7f,9f);yield return null;Foto((Hutsitz.Alt?"alt_":"neu_")+rolle.name+"_fern",900,900);}
   }
   karren?.Dispose();form?.Dispose();tracht?.Dispose();handel?.Dispose();g.Zeige(false);yield return null;
  }
  // Einfache Fernfiguren: Hut gegen Auge und Schädel, am gebauten Netz.
  foreach(var x in new[]{("feld","Band"),("fischer","Stoff")}){
   if(nur!=""&&nur!="Fern")continue;
   var o=new GameObject("Fernhut");o.transform.position=f.g.Szene(platz);o.transform.rotation=Quaternion.Euler(0,40,0);
   var stoff=new Material(Shader.Find("Standard"));var fern=new Reisefernfigur(o.transform,new NetzFigur{id=101,art="bewohner",rolle=x.Item1,form="m",waffe="",zeug="",hp=10,maxhp=10,name="Probe"},stoff,stoff);
   var kopf=o.GetComponentsInChildren<MeshRenderer>().First(r=>r.name=="Kopf"||r.name.EndsWith("Kopf"));var m=kopf.GetComponent<MeshFilter>().sharedMesh;var p=m.vertices;
   Vector3[] Punkte(string n){var l=new List<Vector3>();for(int i=0;i<m.subMeshCount;i++)if(kopf.sharedMaterials[i].name.EndsWith(n))l.AddRange(m.GetIndices(i).Select(k=>p[k]));return l.ToArray();}
   var auge=Punkte("Dunkel");var hutP=Punkte(x.Item2);var haar=Punkte("Haar");
   if(auge.Length==0||hutP.Length==0){Soll(false,"Fernfigur "+x.Item1+" ohne Auge oder Hut: "+string.Join(", ",kopf.sharedMaterials.Select(q=>q.name)));}
   else{float ueber=hutP.Min(q=>q.y)-auge.Max(q=>q.y);Soll(ueber>.003f&&ueber<.016f,"Fernfigur "+x.Item1+" | Hutrand über dem Auge "+Mm(ueber)+" mm");Soll(haar.Length>0,"Fernfigur "+x.Item1+" | Haar unter dem Hut "+haar.Length+" Ecken");}
   int n=0;foreach(float dw in new[]{0f,.5f*PI}){Blick(o.transform.position+Vector3.up*1.6f,.05f,140*Deg2Rad+dw,1.6f);yield return null;Foto((Hutsitz.Alt?"alt_":"neu_")+"Fern_"+x.Item1+"_"+(n++==0?"vorn":"seite"),900,900);}
   fern.Dispose();Destroy(o);Destroy(stoff);
  }
  Info("Ende "+geprueft+" Prüfungen, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
