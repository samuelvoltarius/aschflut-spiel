using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
namespace Aschflut {
public sealed partial class Frisur {
 // Displacements in the head frame. Keep three independent arrays. The next
 // projection may reuse the older history only AFTER the prediction is done.
 GraphicsBuffer kamm,ketten,alt,vorschlag;
 int fest,lose,anzahl,bereit,impuls,binden,fallen;
 float delta,schritt;
 int takt;
 readonly Vector3[] merk=new Vector3[4],tempo=new Vector3[4],kraft=new Vector3[4];
 static readonly Vector3 bezug=new Vector3(0,1.724f,.026f);
 static readonly int[] stuetzen={0,6,40,62,69,74,78,81,84,86,88,90,92,94,95};
 public int Knoten=>anzahl;
 public int Gefasst=>fest;
 public int Schritte=>takt;
 internal GraphicsBuffer Ausgabe=>ketten;
 void Kaemmen(){
    sim=UnityEngine.Object.Instantiate(Resources.Load<ComputeShader>("Shader/Strand"));
    bereit=sim.FindKernel("Null");impuls=sim.FindKernel("Bewegung");
    fallen=sim.FindKernel("Offen");binden=sim.FindKernel("Schlaufe");
    using(var file=new BinaryReader(File.OpenRead(Mass.Pfad("Kamm"+wahl+".bin")))){
        if(file.ReadUInt32()!=0x4d4d414b)throw new InvalidDataException("Kamm");
        fest=file.ReadInt32();lose=file.ReadInt32();int b=file.ReadInt32();
        if(fest+lose!=n||b!=96||fest<1||lose<1)throw new InvalidDataException("Kamm / Kurven "+wahl);
        foreach(var layer in schnitt.layers)if(layer.id<2)fest-=layer.n;
        if(fest!=0)throw new InvalidDataException("Bindung der Haarschichten");
        fest=n-lose;
        anzahl=fest*9+lose*17;
        var rail=new Vector4[stuetzen.Length];
        for(int i=0,j=0;i<b;i++){
            var p=new Vector4(file.ReadSingle(),file.ReadSingle(),file.ReadSingle(),file.ReadSingle());
            if(i==stuetzen[j])rail[j++]=p;
        }
        sim.SetVectorArray("_Buegel",rail);
        var map=file.ReadBytes(anzahl*4);
        if(map.Length!=anzahl*4||file.BaseStream.Position!=file.BaseStream.Length)
           throw new InvalidDataException("Unvollständige Kontaktfelder des Haars");
        var meta=new uint[anzahl];Buffer.BlockCopy(map,0,meta,0,map.Length);
        kamm=new GraphicsBuffer(GraphicsBuffer.Target.Structured,anzahl,4);kamm.SetData(meta);
    }
    GraphicsBuffer neu()=>new GraphicsBuffer(GraphicsBuffer.Target.Structured,anzahl,16);
    ketten=neu();alt=neu();vorschlag=neu();
    sim.SetInt("_Zahl",n);sim.SetInt("_Knoten",anzahl);sim.SetInt("_Gebunden",fest);
    foreach(var k in new[]{impuls,fallen,binden}){
       sim.SetBuffer(k,"_Kurven",punkte);
       sim.SetBuffer(k,"_Kamm",kamm);
       sim.SetBuffer(k,"_Probe",vorschlag);
    }
    mat.SetInt("_Gebunden",fest);
    if(Ablauf.Test)Ablauf.Log($"Kamm {wahl} · {fest} × 9 und {lose} × 17 · {anzahl} Stützpunkte");
 }
 static Vector3 Umkehr(Quaternion inv,Vector3 v){
    var a=inv*v;return new Vector3(-a.x,a.y,a.z);
 }
 // Haar, das niemand sieht, wird nicht gerechnet: ausgeblendet unter Haube oder Berufstracht, oder der Kopf liegt neben dem Bild.
 // Es wirft keinen eigenen Schatten. Beim Wiedersehen beginnt es in der Ruhelage statt mitten in einem alten Schwung.
 static int koepfe;readonly int versatz=koepfe++;float gespart;
 internal static bool alles; // nur für Messproben: wie früher immer rechnen
 bool Unsichtbar{get{
   if(alles)return false;if(pruefmaske==0)return true;
   if(gast!=null&&(!gast.haut||!gast.haut.enabled)||!Ort||!Ort.gameObject.activeInHierarchy)return true;
   if(Studio||RTX)return false; // Strahlen sehen auch, was hinter der Kamera steht
   if(!cam)return false;
   var v=cam.WorldToViewportPoint(Rig.Kopf);var d=Rig.Kopf-cam.transform.position;
   return d.sqrMagnitude>9&&(v.z<0||v.x<-.25f||v.x>1.25f||v.y<-.25f||v.y>1.25f);
 }}
 public void Tick(float dt){
   if(!Messstufen.An("haarrechnung"))return;
   if(Unsichtbar){initial=false;return;}
   var kopf=Rig.Kopf;
   bool reset=!initial||dt>.148f||(kopf-vorher).sqrMagnitude>.1521f;
   if(!reset&&dt<=.000001f)return;
   // In der Ferne genügen weniger, dafür längere Schritte: ab 6 m 60 je Sekunde, ab 14 m 30 je Sekunde und nur jedes zweite Bild,
   // versetzt von Kopf zu Kopf. Die Strähnen hängen im Kopfraum, das Haar bleibt also auch im ausgelassenen Bild am Kopf.
   float fern=alles||Studio||RTX||!cam?0:Vector3.Distance(cam.transform.position,kopf),takte=fern>14?30:fern>6?60:78;
   if(!reset&&fern>14&&((Time.frameCount+versatz)&1)!=0&&dt+gespart<.05f){gespart+=dt;return;}
   dt+=reset?0:gespart;gespart=0;
   var m=Rahmen;
   var inv=Quaternion.Inverse(Rig.KopfQ);
   float mass=Max(.05f,Ort.lossyScale.y*Massstab);
   var a=m.MultiplyPoint3x4(bezug);
   var step=Clamp(dt,.001f,.108f);
   float bias=1-Exp(-step*37.42f);
   for(int i=0;i<4;i++){
      var p=i==0?a:a+m.MultiplyVector(i==1?Vector3.left:i==2?Vector3.up:Vector3.forward);
      if(reset){kraft[i]=tempo[i]=Vector3.zero;}
      else{
         var v=(p-merk[i])/step;
         var acc=Vector3.ClampMagnitude((tempo[i]-v)*(2/(mass*(step+delta))),i==0?37f:161f);
         kraft[i]=Vector3.Lerp(kraft[i],acc,bias);tempo[i]=v;
      }
      merk[i]=p;
   }
   delta=step;vorher=kopf;initial=true;
   if(reset){
       sim.SetBuffer(bereit,"_Neu",ketten);
       sim.SetBuffer(bereit,"_Start",alt);
       sim.Dispatch(bereit,(anzahl+127)/128,1,1);
       schritt=0;
   }
   if(dt>.000001f){
     var rueck=m.inverse;
     Vector3 inMM(Vector3 v){
       Vector3 o=rueck.MultiplyPoint3x4(v)*1000;
       return new Vector3(-o.x,o.y-1700,o.z);
     }
     Vector3 Ortung(string name,Vector3 fallback){
       if(Rig.mass.nr.TryGetValue(name,out var id)&&Rig.gelenke[id])return Rig.gelenke[id].position;
       return m.MultiplyPoint3x4(fallback);
     }
     Vector3 LegeHand(string kno,string mitte){
       var weg=Vector3.up*6;
       return inMM(Vector3.Lerp(Ortung(kno,weg),Ortung(mitte,weg),.56f));
     }
     sim.SetVector("_HandL",LegeHand("hand_l","middle_01_l"));
     sim.SetVector("_HandR",LegeHand("hand_r","middle_01_r"));
     sim.SetVector("_ArmL",inMM(Ortung("upperarm_l",new Vector3(-.182f,1.479f,0))));
     sim.SetVector("_ArmR",inMM(Ortung("upperarm_r",new Vector3( .182f,1.479f,0))));
     sim.SetVector("_Nacken",inMM(Ortung("neck_01",new Vector3(0,1.553f,-.024f))));
     sim.SetVector("_Wirbel",inMM(Ortung("spine_03",new Vector3(0,1.26f,-.013f))));
     sim.SetVector("_Schub",Umkehr(inv,kraft[0])*.69f);
     sim.SetVector("_X",Umkehr(inv,kraft[1]-kraft[0])*.637f);
     sim.SetVector("_Y",Umkehr(inv,kraft[2]-kraft[0])*.637f);
     sim.SetVector("_Z",Umkehr(inv,kraft[3]-kraft[0])*.637f);
     sim.SetVector("_Schwere",Umkehr(inv,Vector3.down*9.81f)+Vector3.up*9.81f);
     Vector3 wind=Umkehr(inv,new Vector3(.94868f,0,.31623f)*Min(16,Wetter.wind)*.64f);
     sim.SetVector("_Wind",new Vector4(wind.x,wind.y,wind.z,Feuchte.eis));
     sim.SetInt("_Brille",person!=null&&person.brille&&(person.fassung==null||person.fassung.rest<.009f)?1:0);
     int nStep=Clamp(CeilToInt(step*takte-.015f),1,9);
     float h=step/nStep;
     for(int it=0;it<nStep;it++){
        stepZeit+=h;
        sim.SetVector("_Zeit",new Vector4(h,stepZeit,Feuchte.haar,schritt>0?Clamp(h/schritt,.5f,1.6f):1));
        sim.SetBuffer(impuls,"_Ketten",ketten);sim.SetBuffer(impuls,"_Alt",alt);
        sim.Dispatch(impuls,(anzahl+127)/128,1,1);
        sim.SetBuffer(binden,"_Neu",alt);
        sim.Dispatch(binden,(fest+63)/64,1,1);
        sim.SetBuffer(fallen,"_Neu",alt);
        sim.Dispatch(fallen,(lose+63)/64,1,1);
        var old=ketten;ketten=alt;alt=old;schritt=h;takt++;
     }
   }
   Geflecht(inv,dt>.000001f?step:0,reset);
   mat.SetBuffer("_Ketten",Anzeige);
 }
 void EntferneKamm(){
   kamm.Dispose();ketten.Dispose();alt.Dispose();vorschlag.Dispose();
 }
}
}
