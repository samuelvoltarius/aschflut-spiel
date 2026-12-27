using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Wer sich länger niederlässt (Pause, Nachtruhe), darf keinen Durchgang verschließen. Sonst sitzt die ganze Runde
// bis zum Morgen hinter ihm fest: gemessen am Feuer bei der Schmiede, dessen Zugang nur eine Person breit ist.
public partial class Fahrt {
 internal const float DorfVorbei=.72f; // so viel Abstand braucht ein Vorbeigehender, siehe DorfZuNah
 const float DorfWahl=DorfVorbei+.16f; // bei der Platzwahl mit Reserve: wer ankommt, steht bis zu 14 cm neben dem Punkt
 readonly Dictionary<Vector3Int,Vector2> dorfEngen=new Dictionary<Vector3Int,Vector2>();
 internal bool DorfVersperrt(Vector2 q,float platz=DorfWahl){
  var feld=new Vector3Int(Mathf.RoundToInt(q.x*20),Mathf.RoundToInt(q.y*20),Mathf.RoundToInt(platz*100));
  if(dorfEngen.TryGetValue(feld,out var alt)&&k.zeit>=alt.y&&k.zeit-alt.y<60)return alt.x>0;
  bool eng=DorfSperrt(q,platz);
  if(dorfEngen.Count>400)dorfEngen.Clear();dorfEngen[feld]=new Vector2(eng?1:0,k.zeit);return eng;
 }
 // Angekommen neben einem besetzten Ziel zählt nur, wenn man dort niemandem den Weg nimmt. Unterstellen darf man sich überall.
 bool DorfRuhtFrei(DorfPerson a,Vector2 ort)=>a.zweck!=Dorfzweck.Pause&&a.zweck!=Dorfzweck.Nachtruhe||!DorfVersperrt(ort,DorfVorbei);
 // Wer sich unterwegs niederlässt, zählt die schon Ruhenden mit: Zwei Schläfer 1,1 m auseinander sperren gemeinsam,
 // was jeder allein offen lässt.
 bool DorfVersperrtMitRuhenden(string wer,Vector2 q){
  if(DorfVersperrt(q,DorfVorbei))return true;var ruhend=new List<Vector2>();
  foreach(var b in Dorf.leute)if(b.id!=wer&&b.stufe==2&&(b.zweck==Dorfzweck.Pause||b.zweck==Dorfzweck.Nachtruhe)){var o=DorfOrt(b.id);if(o.HasValue&&(o.Value-q).sqrMagnitude<9)ruhend.Add(o.Value);}
  return ruhend.Count>0&&DorfSperrt(q,DorfVorbei,ruhend);
 }
 // Zerfällt die Umgebung, sobald q besetzt ist? Eine Nische ohne Ausgang dahinter darf man belegen.
 const float DorfZelle=.2f;const int DorfWeite=12;
 bool DorfSperrt(Vector2 q,float platz,List<Vector2> ruhend=null){
  const int n=DorfWeite*2+1;var frei=new bool[n*n];var teil=new int[n*n];var stapel=new Stack<int>();
  Vector2 Ort(int i)=>new Vector2(i%n-DorfWeite,i/n-DorfWeite)*DorfZelle;
  // Rückgabe: erreicht dieses Stück den Rand des Ausschnitts?
  bool Fluten(int start,int nr,float ab){
   bool rand=false;stapel.Push(start);teil[start]=nr;
   while(stapel.Count>0){int i=stapel.Pop(),x=i%n,y=i/n;if(Ort(i).magnitude>(DorfWeite-1.5f)*DorfZelle)rand=true;
    for(int r=0;r<4;r++){int u=x+(r==0?1:r==1?-1:0),v=y+(r==2?1:r==3?-1:0);if(u<0||v<0||u>=n||v>=n)continue;int j=v*n+u;if(teil[j]==nr||!frei[j]||nr>1&&teil[j]!=1||Ort(j).sqrMagnitude<ab*ab)continue;teil[j]=nr;stapel.Push(j);}}
   return rand;
  }
  for(int i=0;i<frei.Length;i++)frei[i]=Ort(i).magnitude<=DorfWeite*DorfZelle&&BotPunkt(q+Ort(i))&&(ruhend==null||!ruhend.Exists(o=>(o-q-Ort(i)).sqrMagnitude<DorfVorbei*DorfVorbei));
  int mitte=frei.Length/2;if(!frei[mitte])return true;Fluten(mitte,1,0);
  int seiten=0;for(int i=0,nr=2;i<frei.Length;i++)if(teil[i]==1&&Ort(i).sqrMagnitude>=platz*platz&&Fluten(i,nr++,platz)&&++seiten>1)return true;
  return false;
 }
}
}
