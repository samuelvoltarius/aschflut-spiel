using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Foot placement is solved in actor space against one fixed floor. The
// height of a swinging shoe is the authored clearance above that floor.
public sealed partial class Auftritt:IDisposable {
 public const float Grund=(.00616f-.103f)/1.326f;
 static readonly float[] rand={-0.1437244f,0.1879327f,-0.1444504f,0.1872024f,-0.1447126f,0.1867684f,-0.1450373f,0.1862274f,-0.1454725f,0.1854727f,-0.1459674f,0.1845083f,-0.1464136f,0.1833382f,-0.1484347f,0.1206978f,-0.148446f,0.1569447f,-0.148437f,0.1602581f,-0.1483874f,0.1634076f,-0.1483051f,0.166379f,-0.1481998f,0.1691668f,-0.1480801f,0.1717668f,-0.1479519f,0.1741855f,-0.1477575f,0.176428f,-0.1474742f,0.1784731f,-0.1471386f,0.1802991f,-0.1467809f,0.1819051f,-0.1437764f,0.1879005f,-0.1354244f,0.1879327f,-0.148146f,-0.030064f,-0.1477499f,-0.0325103f};
 readonly Spielerin h;
 readonly Skelett r;
 public readonly Fussbett[] bett;
 readonly Bein[] beine=new Bein[2];
 readonly Mesh last=new Mesh{name="Auflageprobe"};
 readonly List<Vector3> punkte=new List<Vector3>(),ruhelage=new List<Vector3>();
 readonly Vector3[] roh;
 readonly Quaternion[] winkel;
 bool berechnet;
 float vorY;
 public bool messen=true;
 // Optional visual support from the actually worn travelling boots.
 public Func<int,float?> stiefelBoden;
 // Gelände unter einem Punkt der Figur (Riglage), gemessen gegen den Boden unter der Wurzel; NaN = dort nicht anwenden.
 public Func<Vector3,float> gelaende;
 public const float GelaendeMax=.25f,FussKippMax=22;
 float gelaendeGewicht;
 public class Bein {
   public readonly int a,b,c,d;
   public readonly SkinnedMeshRenderer schuh;
   public float frei,tief,aufstand,gelaende,grund;
   public Quaternion neigung=Quaternion.identity;
   public Vector3 ziel;
   public Quaternion rot;
   public Bein(Spielerin h,string ende){
     var m=h.rig.mass.nr;
     a=m["thigh_"+ende];b=m["calf_"+ende];c=m["foot_"+ende];d=m["ball_"+ende];
     schuh=(SkinnedMeshRenderer)h.typ["Sandale."+ende];
   }
 }
 public Auftritt(Spielerin h){
   this.h=h;r=h.rig;
   beine[0]=new Bein(h,"l");beine[1]=new Bein(h,"r");
   bett=new[]{new Fussbett(h,0),new Fussbett(h,1)};
   roh=new Vector3[r.stelle.Length];winkel=new Quaternion[roh.Length];
   r.beine.sharedMesh.GetUVs(4,ruhelage);last.MarkDynamic();
 }
 public void Loesen(){
   if(!berechnet)return;
   Array.Copy(roh,r.stelle,roh.Length);Array.Copy(winkel,r.drehung,winkel.Length);
   r.hoehe=vorY;berechnet=false;
 }
 void Form(SkinnedMeshRenderer t,int kat){
   t.BakeMesh(last,true);last.GetVertices(punkte);
   var m=h.ort.worldToLocalMatrix*t.transform.localToWorldMatrix;
   for(int j=0;j<punkte.Count;j++){
      int seite=kat;
      if(kat<0){
         Vector3 p=ruhelage[j];if(p.y>.182f)continue;
         seite=p.x>0?0:1;
      }
      var f=beine[seite];
      var gap=m.m10*punkte[j].x+m.m11*punkte[j].y+m.m12*punkte[j].z+m.m13-Grund;
      if(gap<f.tief)f.tief=gap;
   }
 }
 static float S(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 public float Spielraum(int seite)=>beine[seite].frei;
 public void Stand(string pose,float dt){
    if(!messen)return;
    bool flach=!h.lagen[5];
    berechnet=true;
    Array.Copy(r.stelle,roh,roh.Length);Array.Copy(r.drehung,winkel,winkel.Length);
    vorY=r.hoehe;
    bool sprung=pose=="sprung"&&h.lastpfad.aktiv;
    float hocke=0;
    if(sprung){
       // The root channel was sampled across lift-off and touch-down. A
       // linear interpolation of these two broken tangents lifts the feet.
       float t=r.Ablaufzeit;
       if(t>=Lastpfad.Ab-.032f&&t<=Lastpfad.Ab||t>=Lastpfad.Kontakt&&t<Lastpfad.Kontakt+.064f)r.hoehe=0;
       hocke=S(Lastpfad.Kontakt,1.73f,t)*(1-S(2.093f,2.351f,t));
    }
    bool ruhig=pose=="atelier"||pose=="ruhe"||pose=="reden"||pose=="lachen"||pose=="brille"||pose=="faust";
    foreach(var f in beine){
      var q=winkel[f.c];
      float dy=(q*Vector3.up).y,dz=(q*Vector3.forward).y;
      float gap=100;
      for(int k=0;k<rand.Length;k+=2)gap=Min(gap,dy*rand[k]+dz*rand[k+1]);
      gap+=r.stelle[f.c].y+r.hoehe-Grund;
      float flight=Max(0,gap);
      f.frei=flight*SmoothStep(0,1,InverseLerp(.002f,.011f,flight));
      if(ruhig)f.frei*=SmoothStep(0,1,InverseLerp(.007f,.019f,flight));
      if(sprung){
        if(r.Ablaufzeit>=.39f&&r.Ablaufzeit<=Lastpfad.Ab||r.Ablaufzeit>=Lastpfad.Kontakt&&r.Ablaufzeit<2.31f)f.frei=0;
        if(r.Ablaufzeit>2.56f&&r.Ablaufzeit<2.71f)f.frei*=f==beine[0]?S(2.64f,2.688f,r.Ablaufzeit):1-S(2.589f,2.64f,r.Ablaufzeit);
      }
      f.tief=10;
      if(flach){
        float pitch=Fussform.Winkel;
        // With the knee down the rear foot is on the flexed toes. The
        // missing heel on a bare foot cannot lower the entire character.
        if(f==beine[1])pitch*=1-hocke;
        if(ruhig)pitch+=Asin(Clamp(-dz,-.116f,.116f))*.89f;
        f.rot=q*Quaternion.AngleAxis(-pitch*Rad2Deg,Vector3.right);
        r.DreheUm(f.c,f.rot*Quaternion.Inverse(q));
        var target=winkel[f.d]*Quaternion.AngleAxis((Fussform.Winkel-pitch)*Rad2Deg,Vector3.right);
        r.DreheUm(f.d,target*Quaternion.Inverse(r.drehung[f.d]));
      }else{
        // Ease the heel onto the floor while standing. Never clamp the
        // toe-off of an authored step or a high kick to this rest pose.
        if(ruhig){
          var around=Quaternion.AngleAxis(Asin(Clamp(dz,-.091f,.091f))*.964f*Rad2Deg,Vector3.right);
          var side=Quaternion.AngleAxis(-Asin(Clamp((q*Vector3.right).y,-.04f,.04f))*.924f*Rad2Deg,Vector3.forward);
          q=q*around*side;
          r.DreheUm(f.c,q*Quaternion.Inverse(r.drehung[f.c]));
        }
        f.rot=q;
      }
    }
    if(flach)r.hoehe-=.06965f*(1-hocke);
    r.Anwenden();h.fussform.Setzen();
    float senk=sprung||pose=="sprung"?GelaendeAus():Gelaende(dt);
    if(flach)Form(r.beine,-1);
    else for(int i=0;i<2;i++){
       Form(beine[i].schuh,i);
       // Preserve the original shoe path for jumps and whenever no validated
       // travelling-boot ground contact is provided.
       if(!sprung&&pose!="sprung"&&stiefelBoden!=null){float? d=stiefelBoden(i)+beine[i].gelaende;if(d.HasValue&&!float.IsNaN(d.Value)&&!float.IsInfinity(d.Value)){
          // Blend out while the authored foot is in swing; retain its lift.
          float bodennah=1-SmoothStep(0,1,InverseLerp(.010f,.040f,beine[i].frei));
          float sicher=Clamp(d.Value,beine[i].tief-.04f,beine[i].tief+.04f);
          beine[i].tief=Lerp(beine[i].tief,sicher,bodennah);
       }}
    }
    r.hoehe-=senk;
    float sink=0;
    foreach(var f in beine){
      var ziel=r.stelle[f.c];
      ziel.y+=f.frei-f.tief+(flach?.00011f:.00008f)+f.gelaende+senk;
      if(flach)ziel-=.033f*Vector3.ProjectOnPlane(winkel[f.c]*Vector3.forward,Vector3.up).normalized;
      if(flach&&hocke>0&&f==beine[1]){
         var knie=r.stelle[f.b];
         var bein=r.stelle[f.c]-knie;
         float y=ziel.y-knie.y;
         var fuss=knie+Vector3.up*y+Vector3.ProjectOnPlane(bein,Vector3.up).normalized*Sqrt(Max(0,bein.sqrMagnitude-y*y));
         ziel=Vector3.Lerp(ziel,fuss,hocke);
      }
      var diff=ziel-r.stelle[f.a];
      float length=Vector3.Distance(r.stelle[f.a],r.stelle[f.b])+Vector3.Distance(r.stelle[f.b],r.stelle[f.c])-.000083f;
      float tiefe=Sqrt(Max(0,length*length-diff.x*diff.x-diff.z*diff.z));
      if(f.frei<.014f)sink=Max(sink,-diff.y-tiefe);
      f.ziel=ziel;
    }
    sink=Min(.081f,sink);r.hoehe-=sink;
    foreach(var f in beine){
      f.ziel.y+=sink;
      var pol=r.stelle[f.b]+(flach?Lerp(.024f,.00021f,hocke):.00021f)*(winkel[f.c]*Vector3.forward);
      r.Kette(f.a,f.b,f.c,f.ziel,pol,1);
      f.rot=f.neigung*f.rot;
      r.DreheUm(f.c,f.rot*Quaternion.Inverse(r.drehung[f.c]));
      f.aufstand=1-SmoothStep(0,1,InverseLerp(.0007f,.015f,f.frei));
    }
    Aufstuetzen();
 }
 float GelaendeAus(){gelaendeGewicht=0;foreach(var f in beine){f.gelaende=0;f.neigung=Quaternion.identity;}return 0;}
 // A04.31/32/39: Jeder Fuß folgt der Bodenhöhe unter seinem Knöchel und kippt mit der Fläche. Das Becken sinkt zum
 // tieferen Fuß, damit das talseitige Bein reicht. Rückgabe: Absenkung des Beckens. Alles stetig über den Schritt.
 float Gelaende(float dt){
    if(gelaende==null)return GelaendeAus();
    float tief=0;bool gilt=true;
    foreach(var f in beine){
       var p=r.stelle[f.c];float m=gelaende(p);
       float vor=gelaende(p+Vector3.forward*.09f),rueck=gelaende(p-Vector3.forward*.09f),
             re=gelaende(p+Vector3.right*.06f),li=gelaende(p-Vector3.right*.06f);
       if(float.IsNaN(m+vor+rueck+re+li)){gilt=false;break;}
       // Stufe oder Kante unter dem Fuß: nicht kippen, sondern über der höheren Trittfläche bleiben.
       if(Fahrt.TrittBau){
       bool kante=Abs(vor-rueck)>.115f||Abs(re-li)>.08f;
       if(kante){m=Max(m,Max(vor,rueck));vor=rueck=re=li=0;}
       // Die Trittfläche wechselt mit begrenztem Tempo, damit der Fuß die Stufe hinaufgeht statt zu springen.
       float welt=h.ort.position.y+m*h.ort.lossyScale.y;
       if(gelaendeGewicht>0&&dt<.1f)welt=MoveTowards(f.grund,welt,Max(0,dt)*4.5f);
       f.grund=welt;m=(welt-h.ort.position.y)/h.ort.lossyScale.y;
       }
       f.gelaende=Clamp(m,-GelaendeMax,GelaendeMax);
       var normal=new Vector3(-(re-li)/.12f,1,-(vor-rueck)/.18f);
       f.neigung=Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(Vector3.up,normal),FussKippMax);
    }
    if(!gilt)return GelaendeAus();
    gelaendeGewicht=MoveTowards(gelaendeGewicht,1,Max(0,dt)*5);
    foreach(var f in beine){
       f.gelaende*=gelaendeGewicht;tief=Min(tief,f.gelaende);
       // In der Luft bleibt nur ein Teil der Kippung, damit der Fuß nicht an der Fläche klebt.
       f.neigung=Quaternion.Slerp(Quaternion.identity,f.neigung,gelaendeGewicht*Lerp(1,.35f,SmoothStep(0,1,InverseLerp(.02f,.10f,f.frei))));
    }
    return -tief*.7f;
 }
 public void Vorspannung(Lastpfad last,float ziel,float hinten){
    float delta=0;
    for(int j=0;j<6;j++){
       float dy=Clamp((ziel-last.Zentrum().y)*1.13f,-.176f,.015f);
       if(Abs(dy)<.000003f&&j>0)break;
       if(j==0)for(int i=0;i<r.stelle.Length;i++)r.stelle[i].z+=hinten;
       delta+=dy;r.hoehe+=dy;
       foreach(var f in beine){
          var soll=f.ziel-Vector3.up*delta-Vector3.forward*hinten;
          var pol=roh[f.b]+new Vector3(f==beine[0]?-.04f:.04f,.04f,.28f);
          var k=Clamp01((-delta+Abs(hinten))/.050f);
          pol=Vector3.Lerp(roh[f.b]+winkel[f.c]*Vector3.forward*.001f,pol,k);
          r.Kette(f.a,f.b,f.c,soll,pol,1);
          r.DreheUm(f.c,f.rot*Quaternion.Inverse(r.drehung[f.c]));
       }
    }
 }
 readonly Matrix4x4[] einlageForm=new Matrix4x4[2];readonly Vector3[][] einlagePunkte=new Vector3[2][];float einlageDt;Action<int> einlage;
 public void Einlagen(float dt){
   foreach(var f in bett)f.Sicht();
   if(!h.lagen[5]||h.verborgen)return;
   float x0=r.stelle[beine[0].c].x,x1=r.stelle[beine[1].c].x;
   float links=Abs(x0-x1)<.011f?.5f:InverseLerp(x1,x0,r.stelle[r.becken].x);
   float l=links*beine[0].aufstand,rr=(1-links)*beine[1].aufstand;
   float trag=Max(l+rr,.1f);
   if(h.lastpfad.aktiv&&h.lastpfad.sprung){
      bett[0].Anfang(h.lastpfad.druckL);bett[1].Anfang(h.lastpfad.druckR);
   }else{bett[0].Anfang(l/trag);bett[1].Anfang(rr/trag);}
   if(!h.lagen[4]){
     r.beine.BakeMesh(last,true);last.GetVertices(punkte);
     var a=bett[0].LokaleForm(r.beine.transform);var b=bett[1].LokaleForm(r.beine.transform);
     for(int i=0;i<punkte.Count;i++){
       var p=ruhelage[i];if(p.y>.124f)continue;
       if(p.x>0)bett[0].Erfasse(a.MultiplyPoint3x4(punkte[i]));
       else bett[1].Erfasse(b.MultiplyPoint3x4(punkte[i]));
     }
   }else{
     if(StoffKern.an){
       for(int s=0;s<2;s++){var band=h.strick.seiten[s].strumpf;einlageForm[s]=bett[s].LokaleForm(band.ausgabe.transform);einlagePunkte[s]=band.Kontaktpunkte;}
       einlageDt=dt;Mehrkern.Jeder(2,einlage??=s=>{bett[s].Erfasse(einlagePunkte[s],einlageForm[s]);bett[s].Rechne(einlageDt);});
       foreach(var f in bett)f.Zeige();
       return;
     }
     for(int s=0;s<2;s++){
       var band=h.strick.seiten[s].strumpf;
       var mat=bett[s].LokaleForm(band.ausgabe.transform);
       band.form.GetVertices(punkte);
       for(int i=0;i<punkte.Count;i++)bett[s].Erfasse(mat.MultiplyPoint3x4(punkte[i]));
     }
   }
   foreach(var f in bett)f.Kontakt(dt);
 }
 public void Dispose(){foreach(var f in bett)f.Dispose();Daten.Entferne(last);}
}
}

