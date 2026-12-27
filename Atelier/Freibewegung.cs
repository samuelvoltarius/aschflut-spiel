using System.IO;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// O162: Freie Bewegungen (CC0, Mesh2Motion), mit tools/menschen/uebertragen.py auf unser Skelett gelegt: Kleider/Frei0.json und Frei0.bin.
public sealed partial class Mass {
 void FreiLaden(int id){
  if(!File.Exists(Pfad("Frei"+id+".json"))||!File.Exists(Pfad("Frei"+id+".bin")))return;
  var a=JsonUtility.FromJson<Ablaufdaten>(File.ReadAllText(Pfad("Frei"+id+".json")));var b=Roh("Frei"+id);int vor=daten.Length;
  foreach(var c in a.clips){if(c.length!=787||c.count<2||c.offset<0||c.offset+c.count*c.length>b.Length)throw new InvalidDataException(c.name);c.offset+=vor;}
  System.Array.Resize(ref daten,vor+b.Length);System.Array.Copy(b,0,daten,vor,b.Length);clips=clips.Concat(a.clips).ToArray();
 }
}
public sealed partial class Skelett {
 internal string freiGang,freiGanz,freiOben; // statt des Gangs, statt der ganzen Pose, nur Arme und Rumpf über unserem Stand
 internal string freiOhne; // Arm, der seine bisherige Haltung behält („_r“)
 internal readonly Vector3[] freiHand=new Vector3[2];internal Quaternion freiHandR; // Hände links und rechts vor der freien Bewegung
 internal float freiZeit;internal System.Action freiNach;
 public bool Frei(string n)=>mass.nachName.ContainsKey(n);
 Mass.Clip FreiClip(string key){string n=freiGanz??(key=="gehen"?freiGang:null);return n!=null&&mass.nachName.TryGetValue(n,out var c)?c:null;}
 int[] oben;bool[] links;Vector3[] fLage;Quaternion[] fDreh;bool[] fNeu;
 // Nach allen Haltungsschichten, vor Anwenden(). Winkel stehen je Gelenk zum Elternteil, die Knochen behalten ihre Länge.
 internal void FreiNach(){
  if(freiOben!=null&&mass.nachName.ContainsKey(freiOben)){
   freiHand[0]=stelle[mass.nr["hand_l"]];freiHand[1]=stelle[mass.nr["hand_r"]];freiHandR=drehung[mass.nr["hand_r"]];
   FreiMische(freiOben,freiZeit,freiOhne=="_l"?0:1,freiOhne=="_r"?0:1);
  }
  freiNach?.Invoke();
 }
 // Die ganze Pose genau wie im Clip, ohne die Schichten darüber (Hände am Werkzeug und am Amboss).
 internal void FreiSetzen(string name,float zeit){
  var c=mass.nachName[name];float u=Repeat(zeit,c.duration)/c.duration*(c.count-1);int b=Min((int)u,c.count-2);float f=u-b;var d=mass.daten;
  for(int i=0;i<stelle.Length;i++){int a=c.offset+c.length*b+7*i;stelle[i]=Vector3.Lerp(Daten.V(d,a),Daten.V(d,a+c.length),f);drehung[i]=Quaternion.Slerp(Daten.Q(d,a+3),Daten.Q(d,a+c.length+3),f);}
 }
 // Arme (je Seite ein Gewicht) und ein Drittel der Rumpfbewegung einer freien Bewegung über die jetzige Haltung legen.
 internal void FreiMische(string name,float zeit,float l,float re){
  if(l<=0&&re<=0||!mass.nachName.TryGetValue(name,out var c))return;int n=stelle.Length;
  if(oben==null){fLage=new Vector3[n];fDreh=new Quaternion[n];fNeu=new bool[n];links=mass.names.Select(x=>x.EndsWith("_l")).ToArray();
   oben=mass.folge.Where(i=>{string x=mass.names[i];if(x=="spine_02"||x=="spine_03")return true;for(int k=i;k>=0;k=mass.parent[k])if(mass.names[k].StartsWith("clavicle"))return true;return false;}).ToArray();}
  System.Array.Clear(fNeu,0,n);
  foreach(int i in mass.folge){int p=mass.parent[i];if(p<0)continue;var q=Quaternion.Inverse(drehung[p]);fLage[i]=q*(stelle[i]-stelle[p]);fDreh[i]=q*drehung[i];}
  float u=Repeat(zeit,c.duration)/c.duration*(c.count-1);int b=Min((int)u,c.count-2);float f=u-b;var d=mass.daten;int s=mass.nr["spine_02"],s3=mass.nr["spine_03"];
  foreach(int i in oben){float w=i==s||i==s3?.35f*Max(l,re):links[i]?l:re;if(w<=0)continue;int a=c.offset+c.length*b+7*i+3;fDreh[i]=Quaternion.Slerp(fDreh[i],Quaternion.Slerp(Daten.Q(d,a),Daten.Q(d,a+c.length),f),w);}
  foreach(int i in mass.folge){int p=mass.parent[i];if(p<0||i!=s&&!fNeu[p])continue;fNeu[i]=true;stelle[i]=stelle[p]+drehung[p]*fLage[i];drehung[i]=drehung[p]*fDreh[i];}
 }
}
}
