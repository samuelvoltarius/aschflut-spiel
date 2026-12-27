using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Haltungen der Gegner in Kloster, Meer und Mühle (O23): Ruhen, Fressen, Horchen, Flucht, Aufgeben und Abwehr.
// Sie liegen über der laufenden Bewegung. Die Beine behalten ihren Stand, nur Rumpf und Kopf folgen.
public sealed partial class Gestalt {
 public const int Lagen=6;
 int[] rumpf;int kopfstelle=-1;Vector3[] rohOrt;Quaternion[] rohDreh;bool gebeugt;float mild=1;readonly float[] lage=new float[Lagen];
 static bool Bein(string s)=>s!=null&&(s.StartsWith("paw")||s.StartsWith("shin")||s.StartsWith("legs")||s.StartsWith("limb"));
 void HaltungBereiten(){
  var o=daten.satz.objects;var r=new System.Collections.Generic.List<int>();
  for(int i=1;i<o.Length;i++){if(o[i].parent==0&&!Bein(o[i].label))r.Add(i);if(o[i].label=="head")kopfstelle=i;}
  // Lange, flache Körper (Rochen) neigen sich weniger, sonst taucht der Kopf in den Boden.
  float lang=0;foreach(var n in ort.GetComponentsInChildren<MeshRenderer>(true)){
   var b=n.localBounds;for(int e=0;e<8;e++){var p=b.center+Vector3.Scale(b.extents,new Vector3((e&1)*2-1,(e&2)-1,(e&4)/2-1));lang=Max(lang,-ort.InverseTransformPoint(n.transform.TransformPoint(p)).z);}
  }
  float h=daten.satz.height;mild=lang<=0?1:Clamp(h*.45f/(lang*.375f+h*.13f),0,1);mild=Max(.25f,mild*mild);
  rumpf=r.ToArray();rohOrt=new Vector3[o.Length];rohDreh=new Quaternion[o.Length];
 }
 void Merke(int i){rohOrt[i]=knoten[i].localPosition;rohDreh[i]=knoten[i].localRotation;}
 void Setze(int i){knoten[i].SetLocalPositionAndRotation(rohOrt[i],rohDreh[i]);}
 // Vor der nächsten Bewegung zurücknehmen, sonst würde das Überblenden die Haltung aufaddieren.
 void HaltungLoesen(){
  if(!gebeugt)return;gebeugt=false;foreach(int i in rumpf)Setze(i);if(kopfstelle>=0)Setze(kopfstelle);
 }
 // ziel: 0 keine, 1 Ruhen, 2 Fressen, 3 Horchen, 4 Flucht, 5 Aufgeben, 6 Abwehr.
 // Blickrichtung ist die negative Tiefenachse. Neigung gegenüber der Neutralhaltung: negativ heißt gesenkter Kopf. Nur für die Probe.
 public float Kopfneigung{get{
  if(!gebeugt||rumpf==null||rumpf.Length==0)return 0;int i=rumpf[0];var d=knoten[i].localRotation*Quaternion.Inverse(rohDreh[i]);return (d*Vector3.back).y;
 }}
 public void Haltung(int ziel,float zeit,float dt){
  if(rumpf==null)HaltungBereiten();
  float summe=0;for(int i=0;i<Lagen;i++){lage[i]=Lerp(lage[i],ziel==i+1?1:0,1-Exp(-dt*7));summe+=lage[i];}
  if(summe<.004f)return;
  gebeugt=true;foreach(int i in rumpf)Merke(i);if(kopfstelle>=0)Merke(kopfstelle);
  float hoehe=daten.satz.height,nick=8*lage[0]+17*lage[1]-9*lage[2]+13*lage[3]+22*lage[4]+7*lage[5],
   tief=hoehe*(.1f*lage[0]+.06f*lage[1]+.13f*lage[4]+.06f*lage[5]);
  bool ohneKopf=kopfstelle<0;float suchen=Sin(zeit*2.3f)*lage[2],kauen=Sin(zeit*5.2f)*lage[1];
  // Die Modelle blicken entgegen der Rechenachse: positives nick senkt den Kopf erst mit umgekehrtem Vorzeichen.
  nick*=mild;tief*=mild;var q=Quaternion.Euler(-nick-kauen*2,suchen*(ohneKopf?20:6),0);var achse=Vector3.up*hoehe*.35f;
  foreach(int i in rumpf)knoten[i].SetLocalPositionAndRotation(achse+q*(rohOrt[i]-achse)+Vector3.down*tief,q*rohDreh[i]);
  if(!ohneKopf)knoten[kopfstelle].localRotation*=Quaternion.Euler(-(16*lage[0]+22*lage[1]+kauen*5-6*lage[2]+26*lage[4]+8*lage[5]),suchen*30,9*lage[2]);
 }
}
public partial class Ablauf {
 static int Gegnerlage(Fahrt f,Wache m)=>m.hp<=0||m.starr>0||m.gesang>0||m.schlag>0?0:m.ergeben?5:m.flucht>0?4:m.abwehr>0?6:m.alarm>0?0:m.verdacht>0?3:m.bewegt?0:m.tat==Tat.Ruhen?1:m.tat==Tat.Fressen?2:0;
}
}
