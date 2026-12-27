using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// A startle, a look towards the source and a sequence of short,
// unsynchronised attempts. Sparks and hand targets share the live contour.
public sealed partial class Schaden {
 public float Reaktion=>armMischung;
 public int versuche,beruehrt,erfolge;
 public float hautabstand=1;
 public Vector3 kontakt;
 public float Reaktionszeit=>seit;
 int alarm=-1,hand,phase;
 float seit,armMischung,ausklang,stoss,abkling,leistung;
 bool versuch;
 Vector3 richtung,normal,pol,altPunkt;
 readonly List<Vector3> punkte=new List<Vector3>();
 readonly int[][] griffindex=new int[2][];
 Mesh hautprobe;
 static float S(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
 partial void Weg(){
    versuche=beruehrt=erfolge=0;Ende();
 }
 void Ende(){
    armMischung=ausklang=seit=abkling=stoss=leistung=0;alarm=-1;versuch=false;altPunkt=Vector3.zero;
 }
 public void AlarmAus(){Ende();if(hautprobe)Daten.Entferne(hautprobe);}
 int Seite(int i){
    if(i<4||i>=6&&i<10)return i%2;
    if(i==11||i==13)return 1;
    if(i==12||i==14)return 0;
    if(i>=Band&&i<Besatz)return (i-Band)%2;
    return teile[i].ort.x<0?1:0;
 }
 bool Aermel=>alarm==13||alarm==14||alarm==19||alarm==20;
 static bool FreiePose(string n)=>n=="atelier"||n=="ruhe"||n=="gehen"||n=="laufen"||n=="mond"||n=="tango"||
    n=="stab"||n=="bogen"||n=="klinge"||n=="hand";
 public void Schreck(float dt){
    var r=h.rig;var pf=h.pflege;
    // Im Abenteuer läuft die Figur in einer der Waffenstellungen; ein aktiver
    // Pflegegriff darf den Löschversuch nicht dauerhaft unterdrücken.
    bool frei=h.studio?h.stil<0&&FreiePose(r.name):FreiePose(r.name);
    if(!reaktion||!frei){if(alarm>=0)Ende();return;}
    versuch=false;
    if(dt>0){
       float ds=Min(dt,.16f);abkling=Max(0,abkling-ds);
       if(alarm<0&&staerke>.125f&&ziel>=0&&abkling<=0){
          if(pf.Beschaeftigt)pf.Abbruch();
          alarm=ziel;hand=Seite(alarm)^(Aermel?1:0);
          phase=0;geeicht=false;seit=ausklang=leistung=0;altPunkt=Vector3.zero;
          pf.hinweis="Erschrocken";
       }
       if(alarm>=0){
          float s0=seit;seit+=ds;
          bool brennt=teile[alarm].Glimmt&&Getragen(alarm)&&teile[alarm].Grad<1;
          if(!brennt||seit>1.92f)ausklang+=ds;
          if(ausklang>.41f){
             if(brennt)pf.hinweis="Glut bleibt";
             Ende();abkling=brennt?.69f:.094f;return;
          }
          armMischung=S(.015f,.526f,seit)*(1-S(.06f,.405f,ausklang));
          stoss=0;
          for(int i=0;i<3;i++){
             float t=i==0?.685f:i==1?1.066f:1.518f;
             float impuls=S(t-.193f,t-.01f,seit)*(1-S(t+.037f,t+.202f,seit));
             if(s0<t&&seit>=t&&brennt&&ausklang<=0){phase=i;versuch=true;impuls=1;}
             stoss=Max(stoss,impuls);
          }
       }
    }
    if(alarm<0)return;
    float se=Seite(alarm)==0?-1:1;
    float schreck=S(0,.122f,seit)*(1-S(.164f,.497f,seit));
    float ein=S(.077f,.375f,seit)*(1-S(0,.394f,ausklang));
    float tief=Clamp01((1.441f-teile[alarm].ort.y)*1.32f);
    void Drehe(string kn,float x,float y,float z)=>r.DreheUm(r.mass.nr[kn],Quaternion.Euler(x,y,z));
    Drehe("spine_01",(-4.3f*schreck+(2.6f+tief*10)*ein),se*3*ein,-se*2.7f*ein);
    Drehe("spine_03",-2*schreck+(1.78f+6*tief+2.7f*stoss)*ein,-se*6*ein,se*3f*schreck);
    Drehe("neck_01",(.88f+6.6f*tief)*ein+2.8f*schreck,se*6*ein,-se*2*ein);
    Drehe("head",(alarm==8||alarm==9?-3:10.8f+4.9f*tief)*ein-4.3f*schreck,se*(Aermel?13:7.6f)*ein,-se*2.32f*ein);
    Drehe("clavicle_l",0,3.8f*ein,-6*schreck);
    Drehe("clavicle_r",0,-3.8f*ein,5.2f*schreck);
    r.werte[3]=Lerp(r.werte[3],se*.00121f,ein);
    r.werte[4]=Lerp(r.werte[4],-.00241f,ein);
    float angst=Max(ein,schreck);
    foreach(int m in freude)r.formen[m]*=1-.93f*angst;
    r.formen[4]=Lerp(r.formen[4],.68f,angst);r.formen[8]=Max(r.formen[8],.31f*ein);
    r.formen[7]=Lerp(r.formen[7],.184f+.244f*schreck+.063f*Sin(16*seit),angst);
    float blinzeln=S(.043f,.111f,seit)*(1-S(.127f,.228f,seit));
    r.formen[0]=Max(r.formen[0],blinzeln);r.formen[6]=Max(r.formen[6],blinzeln*.96f);
 }
 static readonly int[] freude={1,2,11,12};
 Vector3 handKorrektur,versatz;
 bool geeicht;
 float Freiraum(Vector3 nahe){
    var r=h.rig;var sk=r.haut;
    if(griffindex[hand]==null){
       var ind=new List<int>();var bones=sk.bones;
       string suffix=hand==0?"_l":"_r";
       var mark=Array.ConvertAll(bones,t=>t!=null&&t.name.EndsWith(suffix)&&(t.name.StartsWith("hand")||t.name.StartsWith("index")||t.name.StartsWith("pinky")||t.name.StartsWith("middle")||t.name.StartsWith("ring")||t.name.StartsWith("thumb")));
       var gew=sk.sharedMesh.boneWeights;
       for(int j=0;j<gew.Length;j++)if(mark[gew[j].boneIndex0])ind.Add(j);
       griffindex[hand]=ind.ToArray();
    }
    if(!hautprobe){hautprobe=new Mesh();hautprobe.MarkDynamic();}
    sk.BakeMesh(hautprobe,true);hautprobe.GetVertices(punkte);
    var mat=h.ort.worldToLocalMatrix*sk.transform.localToWorldMatrix;
    float d=100;
    foreach(int j in griffindex[hand]){
       Vector3 p=mat.MultiplyPoint3x4(punkte[j]);
       if(d>(p-nahe).sqrMagnitude){d=(p-nahe).sqrMagnitude;handKorrektur=nahe-p;}
    }
    return Sqrt(d);
 }
 public void Ausklopfen(float dt){
    if(alarm<0||armMischung<=0)return;
    var pf=h.pflege;var r=h.rig;
    if(alarm>=2&&alarm<=5||alarm>=Besatz){h.futter.Kopie();pf.innenhaut.Lese();}
    int n=Saum(alarm);
    float sign=hand==0?-1:1;string e=hand==0?"_l":"_r";
    var a=r.Lokal("upperarm"+e)+Vector3.up*r.hoehe;
    float preis=1e6f;
    var q=altPunkt;
    for(int j=0;j<n;j++){
       var kandidat=funke[j];
       float kosten=(kandidat-a).sqrMagnitude*.36f+(altPunkt==Vector3.zero?0:(kandidat-altPunkt).sqrMagnitude*2.47f);
       if(kosten<preis){q=kandidat;preis=kosten;}
    }
    if(q==Vector3.zero)q=r.Lokal("spine_03")+Vector3.up*r.hoehe+new Vector3(sign*.09f,.116f,.19f);
    bool haar=alarm==8||alarm==9;
    if(altPunkt==Vector3.zero)altPunkt=q;
    if(dt>0)altPunkt=Vector3.MoveTowards(altPunkt,q,1.8f*dt);
    normal=haar?new Vector3(sign,.226f,-.19f).normalized:new Vector3(sign*.265f,.157f,1).normalized;
    richtung=haar?new Vector3(-sign*.12f,.882f,-.42f):
             Aermel?new Vector3(-sign,.104f,.01f):new Vector3(-sign*.69f,.733f,.01f);
    if(q.y<a.y-.29f)richtung=new Vector3(-sign*.16f,-.97f,.04f);
    pol=a-Vector3.up*r.hoehe+new Vector3(sign*(Aermel?.16f:.293f),haar?-.122f:-.367f,.095f);
    float w=armMischung;
    var zielOrt=altPunkt+normal*(.0028f+.121f*(1-stoss)+.142f*Sin(PI*w));
    zielOrt.x+=sign*.074f*Sin(PI*w);
    // Wrist and skin do not coincide. Sample once in the last part of
    // the approach, cache in the posed hand frame and ease the correction
    // in before contact. Re-measure on the actual impact frame below.
    if(stoss>.07f&&w>.97f&&n>0){
       if(!geeicht){
          pf.Flaeche(hand,zielOrt,normal,richtung,pol,w);r.Anwenden();
          float radius=Freiraum(zielOrt-normal*.0028f);
          if(radius<.032f){
             versatz=Quaternion.Inverse(r.drehung[r.mass.nr["hand"+e]])*
                     Vector3.ClampMagnitude(handKorrektur+normal*.0019f,.026f);
             geeicht=true;
          }
       }
       if(geeicht){
          pf.Flaeche(hand,zielOrt,normal,richtung,pol,w);
          var qhand=r.drehung[r.mass.nr["hand"+e]];
          zielOrt+=qhand*versatz*S(.07f,.86f,stoss);
       }
    }
    pf.Flaeche(hand,zielOrt,normal,richtung,pol,w);
    r.Anwenden();
    if(!versuch||dt<=0)return;
    versuch=false;versuche++;
    hautabstand=n>0?Freiraum(q):1;
    kontakt=q;
    ref var f=ref teile[alarm];
    bool getroffen=n>0&&hautabstand<.009f&&Vector3.Distance(pf.Ballen(hand),q)<.036f;
    if(getroffen){
       beruehrt++;
       leistung+=(.86f+.36f*naesse[alarm])*(1-.38f*Clamp01(hautabstand/.034f));
       float last=1.023f+3.1f*Max(0,f.eintrag-1)+f.Grad*.96f+Min(1,h.wetter.hitze);
       if(leistung>=last&&f.treiber<.083f){
          f.Aus(1.37f);erfolge++;pf.hinweis="Ausgeklopft · Schaden bleibt";Uebertrage();
       }else{
          f.temperatur=Max(.628f,f.temperatur-.27f);f.glut*=.58f;
          pf.hinweis="Glut bleibt · weiterer Versuch";
       }
    }else pf.hinweis="Stelle nicht erreicht";
    if(Ablauf.Test)Ablauf.Log($"Ausklopfen {h.id} · Ort {alarm} · Versuch {phase+1} · Rand {n} · Hand {hand} · Ballen {(q-pf.Ballen(hand)).magnitude*1000:F1} mm · Oberfläche {hautabstand*1000:F1} mm · Korrektur {(handKorrektur*1000):F1} · {pf.hinweis}");
 }
 float hitzeMischung;
 public float Hitzereaktion=>hitzeMischung;
 public bool HitzeBemerkt=>hitzeMischung>.03f;
 // Sichtbarer Hitzeschutz unabhängig vom Kleiderbrand: Die Figur bemerkt
 // die Wärmequelle, zieht Kopf und Schultern ein und hält die zugewandte
 // Hand vor das Gesicht. Gespeichert wird nur der Reizverlauf, keine Position.
 public void Hitzeschutz(float dt){
    var w=h.wetter;
    float reiz=0f;
    if(reaktion&&w.hitze>.001f&&w.abstand>0f){
       float nah=Clamp01((2.18f-w.abstand)/1.48f);
       reiz=Clamp01(w.hitze*nah*nah);
    }
    if(dt>0f){
       float tempo=reiz>hitzeMischung?12f:2.3f;
       hitzeMischung=Lerp(hitzeMischung,reiz,1-Exp(-dt*tempo));
       if(hitzeMischung<.0015f)hitzeMischung=0f;
    }
    if(hitzeMischung<=0f||alarm>=0)return;
    float schutz=SmoothStep(0,1,InverseLerp(.12f,.72f,hitzeMischung));
    float starr=SmoothStep(0,1,InverseLerp(.55f,1f,hitzeMischung));
    float zuck=.5f+.5f*Sin(h.zeit*10.7f+h.id*.73f);
    float ruck=schutz*(.68f+.32f*zuck*starr);
    var r=h.rig;
    void Dreh(string kn,float x,float y,float z){
       if(r.mass.nr.TryGetValue(kn,out int j))r.DreheUm(j,Quaternion.Euler(x,y,z));
    }
    Dreh("spine_01",2.6f*ruck,0,-1.4f*ruck);
    Dreh("spine_03",1.7f*ruck+.6f*zuck*starr*schutz,0,-1.1f*ruck);
    Dreh("neck_01",-1.6f*ruck,0,.8f*ruck);
    Dreh("head",-2.4f*ruck-1.1f*zuck*starr*schutz,0,0);
    Dreh("clavicle_l",0,2.2f*ruck,-4.6f*ruck);
    Dreh("clavicle_r",0,-2.2f*ruck,4.1f*ruck);
    int hand=w.winkel>=0f?1:0;
    float seite=hand==0?-1f:1f;
    string e=hand==0?"_l":"_r";
    float arm=SmoothStep(0,1,InverseLerp(.2f,.78f,hitzeMischung));
    if(h.pflege!=null&&!h.pflege.Beschaeftigt){
       var a=r.Lokal("upperarm"+e)+Vector3.up*r.hoehe;
       var ziel=new Vector3(seite*.118f,1.49f-.06f*ruck,.185f);
       var normal=new Vector3(seite*.24f,.2f,.95f).normalized;
       var richtung=new Vector3(-seite*.5f,.84f,.05f).normalized;
       var pol=a-Vector3.up*r.hoehe+new Vector3(seite*.31f,-.24f,.12f);
       h.pflege.Flaeche(hand,ziel,normal,richtung,pol,arm);
    }
    r.formen[0]=Max(r.formen[0],.42f*schutz);
    r.formen[6]=Max(r.formen[6],.4f*schutz);
    r.formen[4]=Lerp(r.formen[4],.7f,schutz);
    r.formen[7]=Lerp(r.formen[7],Max(r.formen[7],.19f),schutz*.7f);
 }
}
}
