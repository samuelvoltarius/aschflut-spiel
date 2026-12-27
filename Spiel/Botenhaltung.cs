using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Der Botengang enthält genau eine handelnde Person. Nur ihre Darstellung wird
// geprägt. Weg, Zeit, Trefferpunkte und Auftragswechsel bleiben bei der Fahrt.
internal sealed class Botenhaltung {
 Botengang laufend;
 Vector2 ort;
 float letzte,schutz,unten,wunde,seitSchritt;
 Hofstaat hof;
 public bool Geht {get;private set;}
 public float Blick {get;private set;}
 public void Ende(){
  if(hof!=null){hof.NetzGang=false;hof.Werkhaltung=null;hof=null;}
  laufend=null;schutz=unten=wunde=seitSchritt=0;Geht=false;
 }
 public void Tick(Fahrt f,float dt){
  var b=f.Bote;
  if(b==null||b.phase==3){if(laufend!=null)Ende();return;}
  bool neu=laufend!=b;
  if(neu){Ende();laufend=b;Blick=b.winkel;ort=b.ort;letzte=f.k.Bild;}
  float h=dt>0?Clamp(f.k.Bild-letzte,0,.25f):0;
  bool gefallen=b.phase==2||b.hp<=0;
  bool bedroht=!gefallen&&b.angreifer!=0;
  float ziel=bedroht?1:0,tief=gefallen?1:0,schonung=gefallen?0:Clamp01((100-b.hp)/70);
  schutz=neu?ziel:MoveTowards(schutz,ziel,h/.24f);
  unten=neu?tief:MoveTowards(unten,tief,h/(gefallen?.55f:.34f));
  wunde=neu?schonung:MoveTowards(wunde,schonung,h/.3f);
  if((b.ort-ort).sqrMagnitude>.000001f)seitSchritt=.09f;else seitSchritt=Max(0,seitSchritt-h);
  Geht=!gefallen&&!bedroht&&unten<.45f&&seitSchritt>0;
  float w=b.winkel;
  if(bedroht){
   var gegner=f.k.Wacht(b.angreifer);
   if(gegner!=null&&(gegner.ort-b.ort).sqrMagnitude>.01f)w=Fahrt.Winkel(gegner.ort-b.ort);
  }
  if(!gefallen)Blick=Fahrt.Abstand(0,Blick+Clamp(Fahrt.Abstand(Blick,w),-h*3.6f,h*3.6f));
  ort=b.ort;letzte=f.k.Bild;
 }
 public void Gast(Gestalt figur,bool reist){
  var gast=figur?.kopf?.hof;
  if(gast==null||!reist||gast==hof)return;
  if(hof!=null){hof.NetzGang=false;hof.Werkhaltung=null;}
  hof=gast;hof.NetzGang=true;hof.Werkhaltung=Gastpose;
 }
 void Gastpose(){
  if(hof==null||laufend==null||!Anpassen(hof.r))return;
  // Lampe() setzte den Anker vor der Armkorrektur. Am neu gelösten Griff halten.
  var s=hof.r;int i=s.mass.nr["hand_r"];
  hof.Laterne.localPosition=s.stelle[i]+s.drehung[i]*Hofstaat.Punkt+Vector3.up*s.hoehe;
  hof.mat.SetVector("_Laterne",hof.Laterne.TransformPoint(Vector3.down*.283f));
 }
 public void Haupt(Skelett s){if(Anpassen(s))s.Anwenden();}
 bool Anpassen(Skelett s){
  if(laufend==null||schutz+unten+wunde<=.0001f)return false;
  float boden=SmoothStep(0,1,unten),abwehr=SmoothStep(0,1,schutz)*(1-boden);
  float schonen=SmoothStep(0,1,wunde)*(1-boden)*(1-abwehr);
  var nr=s.mass.nr;var oben=Vector3.up;int rumpf=nr["spine_01"];
  s.DreheUm(rumpf,Quaternion.Euler(38*boden+10*abwehr+13*schonen,8*abwehr,7*boden+6*schonen));
  s.DreheUm(nr["neck_01"],Quaternion.Euler(15*boden-5*abwehr+3*schonen,0,0));
  if(boden+abwehr>.0001f){
   // In gefundener Notlage am Boden bleiben, bis die Hilfe in der Simulation
   // wirklich erfolgt ist. Das hintere Bein einknicken, den Vorderfuß belasten.
   float hoehe=s.stelle[nr["thigh_l"]].y-s.stelle[nr["foot_l"]].y;
   var d=new Vector3(-.037f*boden,-Max(.01f,hoehe)*(.51f*boden+.066f*abwehr),-.075f*boden);
   for(int i=1;i<s.stelle.Length;i++)s.stelle[i]+=d;
   void Bein(int a,int k,int e,float seite,float vor){
    var fuss=s.stelle[e]-d+new Vector3(.055f*seite*boden,0,vor*boden);
    var q=s.drehung[e];
    s.Kette(a,k,e,fuss,s.stelle[a]+new Vector3(.21f*seite,-.21f,.54f),1);
    s.DreheUm(e,q*Quaternion.Inverse(s.drehung[e]));
   }
   Bein(nr["thigh_l"],nr["calf_l"],nr["foot_l"],-1,.21f);
   Bein(nr["thigh_r"],nr["calf_r"],nr["foot_r"],1,-.46f);
  }
  // Unter Bedrohung den freien Unterarm vors Gesicht nehmen. Ohne Kraft
  // die linke Hand am vorderen Knie abstützen, nach Hilfe die Seite halten.
  int aL=nr["upperarm_l"],aR=nr["upperarm_r"],hL=nr["hand_l"],hR=nr["hand_r"];
  var brust=s.stelle[nr["spine_03"]];
  var links=s.stelle[hL]*(1-boden-abwehr-schonen)+
    (s.stelle[nr["calf_l"]]+new Vector3(-.035f,.055f,.015f))*boden+
    (s.stelle[nr["neck_01"]]+new Vector3(-.047f,.066f,.26f))*abwehr+
    (brust+new Vector3(.026f,-.21f,.165f))*schonen;
  var rechts=Vector3.Lerp(s.stelle[hR],brust+new Vector3(.24f,-.095f,.27f),boden+.69f*abwehr);
  float anteil=Clamp01(boden+abwehr+schonen);
  var dr=s.drehung[hR];
  s.Kette(aL,nr["lowerarm_l"],hL,links,s.stelle[aL]+new Vector3(-.45f,-.39f,.07f),anteil);
  if(boden+abwehr>.0001f){
   s.Kette(aR,nr["lowerarm_r"],hR,rechts,s.stelle[aR]+new Vector3(.49f,-.37f,-.17f),boden+abwehr);
   s.DreheUm(hR,dr*Quaternion.Inverse(s.drehung[hR]));
  }
  return true;
 }
}
}
