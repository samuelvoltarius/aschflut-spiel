using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// O180 · Boden zwischen den Wegen. Weg2.json beschreibt Kreise und Streifen; was dazwischen eingeschlossen liegt, war gesperrt,
// ohne dass dort etwas stand. Hier gilt stattdessen, was der Boden hergibt: Steigung, Wasser, Freiraum zu den Netzen und Stämme.
// Offen wird nur, was von den Wegen aus erreichbar ist, damit niemand in eine Tasche ohne Ausgang gerät.
public sealed partial class Gebiet {
 const float InselZelle=.25f,InselRadius=.341f,InselSteigung=.9f,InselWasser=.5f;
 // Erster Schritt: das Dorf. Der Rand des Fensters muss außerhalb der eingeschlossenen Flächen liegen.
 static readonly Rect InselFenster=new Rect(-36,18,72,54);
 [NonSerialized]byte[] inseln;[NonSerialized]int inselX,inselZ;
 [NonSerialized]Dictionary<long,List<Vector3>> inselStaemme;
 public int InselZellen{get;private set;}
 // Stämme der gezeichneten Bäume (x, z, Radius). Ohne Szene bleiben die festen Hindernisse der Karte.
 public void InselStaemme(List<Vector3> staemme){
  inselStaemme=new Dictionary<long,List<Vector3>>();inseln=null;
  foreach(var s in staemme){if(!InselFenster.Contains(new Vector2(s.x,s.y)))continue;
   for(int x=FloorToInt((s.x-1.5f)/4);x<=FloorToInt((s.x+1.5f)/4);x++)for(int z=FloorToInt((s.y-1.5f)/4);z<=FloorToInt((s.y+1.5f)/4);z++){long k=HindernisFeld(x,z);if(!inselStaemme.TryGetValue(k,out var l))inselStaemme[k]=l=new List<Vector3>();l.Add(s);}}
 }
 bool InselStammFrei(Vector2 p,float r){
  if(inselStaemme==null||!inselStaemme.TryGetValue(HindernisFeld(FloorToInt(p.x/4),FloorToInt(p.y/4)),out var l))return true;
  foreach(var s in l){float x=p.x-s.x,y=p.y-s.y,t=r+s.z;if(x*x+y*y<t*t)return false;}return true;
 }
 // Liegt p auf offenem Boden zwischen den Wegen? Netze und feste Hindernisse prüft der Aufrufer wie bisher.
 bool InselOffen(Vector2 p,float r){
  if(!Bruch||r>.45f||!InselFenster.Contains(p))return false;if(inseln==null)InselnBauen();
  int x=FloorToInt((p.x-InselFenster.xMin)/InselZelle),z=FloorToInt((p.y-InselFenster.yMin)/InselZelle);
  return x>=0&&z>=0&&x<inselX&&z<inselZ&&inseln[z*inselX+x]==1&&InselStammFrei(p,r);
 }
 void InselnBauen(){
  inselX=RoundToInt(InselFenster.width/InselZelle);inselZ=RoundToInt(InselFenster.height/InselZelle);int n=inselX*inselZ;
  Vector2 P(int i)=>new Vector2(InselFenster.xMin+(i%inselX+.5f)*InselZelle,InselFenster.yMin+(i/inselX+.5f)*InselZelle);
  var weg=new bool[n];for(int i=0;i<n;i++)weg[i]=Breite(P(i))>=InselRadius+.135f;
  // Was vom Rand des Fensters aus ohne Weg erreichbar ist, liegt außen und bleibt zu.
  var aussen=new bool[n];var reihe=new Queue<int>();
  void Raus(int i){if(!weg[i]&&!aussen[i]){aussen[i]=true;reihe.Enqueue(i);}}
  for(int x=0;x<inselX;x++){Raus(x);Raus(n-1-x);}for(int z=0;z<inselZ;z++){Raus(z*inselX);Raus(z*inselX+inselX-1);}
  while(reihe.Count>0){int i=reihe.Dequeue(),x=i%inselX;if(x>0)Raus(i-1);if(x<inselX-1)Raus(i+1);if(i>=inselX)Raus(i-inselX);if(i<n-inselX)Raus(i+inselX);}
  bool Gut(int i){
   var p=P(i);if(feld.Luft(p)<InselRadius+.011f||Hindernis(p,InselRadius)||!InselStammFrei(p,InselRadius))return false;
   float hx=Hoehe(p+Vector2.right*.2f)-Hoehe(p-Vector2.right*.2f),hz=Hoehe(p+Vector2.up*.2f)-Hoehe(p-Vector2.up*.2f);
   return hx*hx+hz*hz<=InselSteigung*InselSteigung*.16f&&Wasserreise.Tiefe(this,p)<InselWasser;
  }
  // Von den Wegen aus fluten.
  var neu=new byte[n];var gut=new sbyte[n];int offen=0;
  void Rein(int i){if(neu[i]!=0||aussen[i]||weg[i])return;if(gut[i]==0)gut[i]=(sbyte)(Gut(i)?1:-1);if(gut[i]<0)return;neu[i]=1;offen++;reihe.Enqueue(i);}
  for(int z=1;z<inselZ-1;z++)for(int x=1;x<inselX-1;x++){int i=z*inselX+x;if(!weg[i]||feld.Luft(P(i))<InselRadius+.011f)continue;Rein(i-1);Rein(i+1);Rein(i-inselX);Rein(i+inselX);}
  while(reihe.Count>0){int i=reihe.Dequeue();Rein(i-1);Rein(i+1);Rein(i-inselX);Rein(i+inselX);}
  // Eine Zelle Übergang auf die Wege, sonst bliebe zwischen Wegrand und Insel ein Spalt.
  for(int z=1;z<inselZ-1;z++)for(int x=1;x<inselX-1;x++){int i=z*inselX+x;if(weg[i]&&(neu[i-1]==1||neu[i+1]==1||neu[i-inselX]==1||neu[i+inselX]==1||neu[i-inselX-1]==1||neu[i-inselX+1]==1||neu[i+inselX-1]==1||neu[i+inselX+1]==1))neu[i]=2;}
  for(int i=0;i<n;i++)if(neu[i]==2)neu[i]=1;
  InselZellen=offen;inseln=neu;Ablauf.Log("Gehboden · "+(offen*InselZelle*InselZelle).ToString("F0")+" m² zwischen den Wegen offen");
 }
}
public partial class Fahrt {
 // O181 · Was gezeichnet ist und eine Figur aufhält, aber weder in der Karte noch als Physikkörper steht: Ofen, Grube, Gerberei,
 // Bienenstand, Nähplatz. Die Zellen kommen aus den Netzen selbst (Festnetz.cs) und enthalten die Körperbreite schon.
 HashSet<long> festZellen,festLeute;const float FestZelle=.1f;
 public int FestAnzahl=>festZellen?.Count??0;
 public void FestSetzen(HashSet<long> zellen){
  festZellen=zellen;festLeute=new HashSet<long>(zellen);arbeitsOrte.Clear();
  // Wer am Gerät arbeitet, muss seinen Stand erreichen und dort stehen dürfen.
  void Stand(Vector2 q){arbeitsOrte.Add(q);for(int i=-4;i<=4;i++)for(int j=-4;j<=4;j++)if(i*i+j*j<=16)festLeute.Remove(FestSchluessel(q+new Vector2(i,j)*FestZelle));}
  if(Dorfkette!=null)for(int i=0;i<KettenRegel.Anzahl;i++)if(i!=4&&i!=5&&!KetteFehlt(i))Stand(dkette.Stand(i));
  foreach(var id in dorfIds){var a=WirtschaftFach(id);if(a!=null)Stand(a.Arbeitsort);}
  if(Schneider.wohnt)Stand(Schneider.person.Arbeitsort);
  karrenScheibenZahl++;KarrenRaumVergessen();
  // Steht ein Ausbilder oder ein Dienst in etwas, das jetzt gezeichnet ist, sucht er sich einen anderen Platz.
  if(lehrerGebiet==g)foreach(var q in lehrerOrt)if(FestGezeichnet(q)||AmArbeitsplatz(q)){lehrerGebiet=null;dienstGebiet=null;break;}
  if(dienstGebiet==g)foreach(var q in dienstPlatz)if(FestGezeichnet(q)||AmArbeitsplatz(q)){dienstGebiet=null;break;}
 }
 bool FestFuerLeute(Vector2 q)=>festLeute!=null&&!EngeOhne.Contains("fest")&&g.Bruch&&festLeute.Contains(FestSchluessel(q));
 // Schubkarren sind ein Körper von zwei Metern Länge vor dem, der sie schiebt.
 bool KarreVorFuss(string id,Vector2 vor,Vector2 neu){
  if(Dorfkette==null||EngeOhne.Contains("karre"))return false;for(int i=KetteZahl-1;i>=0;i--){var a=KetteMann(i);if(a==null||a.id==id||!a.karre||a.stufe!=1||a.tat!=KettenTat.Liefern&&a.tat!=KettenTat.Rueck||(a.Ort-neu).sqrMagnitude>9)continue;
   var v=KarrenBlick(a);if(v.sqrMagnitude<.04f)continue;v.Normalize();float Ab(Vector2 q){var d=q-a.Ort;return (d-v*Mathf.Clamp(Vector2.Dot(d,v),.45f,1.6f)).sqrMagnitude;}
   float n=Ab(neu);if(n<.36f&&n<Ab(vor))return true;}
  return false;
 }
 public static long FestSchluessel(Vector2 p)=>KKey(Mathf.FloorToInt(p.x/FestZelle),Mathf.FloorToInt(p.y/FestZelle));
 public bool FestGezeichnet(Vector2 q)=>festZellen!=null&&g.Bruch&&festZellen.Contains(FestSchluessel(q));
 // Der Schritt der Spielfigur gegen das Gezeichnete. Wer schon darin steht (alter Spielstand, neu gebautes Gerät), darf heraus.
 Vector2 FestSchritt(Vector2 von,Vector2 nach){
  if(festZellen==null||!FestGezeichnet(nach)||FestGezeichnet(von))return nach;
  var a=new Vector2(nach.x,von.y);var b=new Vector2(von.x,nach.y);bool x=Mathf.Abs(nach.x-von.x)>=Mathf.Abs(nach.y-von.y);
  foreach(var q in x?new[]{a,b}:new[]{b,a})if(!FestGezeichnet(q)&&g.Frei(q,.34f,Offen,true))return q;
  return von;
 }
}
}
namespace Aschflut {
public partial class Ablauf {
 // Für die Serverkarte (0,5-m-Zellen wie kern05.bin): 1 = im Spiel begehbar, 2 = gezeichnetes Gerät, ganze Zelle versperrt.
 // tools/dorf/bodenkarte.py trägt das in eine Kopie der welt.zip ein.
 void BodenkarteSchreiben(Fahrt f){
  const int n=832;var b=new byte[n*n];int neu=0,zu=0;var ecken=new[]{Vector2.zero,new Vector2(.15f,.15f),new Vector2(-.15f,.15f),new Vector2(.15f,-.15f),new Vector2(-.15f,-.15f)};
  for(int z=0;z<n;z++)for(int x=0;x<n;x++){var p=new Vector2(-208+(x+.5f)*.5f,-240+(z+.5f)*.5f);if(!f.g.ImInselFenster(p))continue;
   bool fest=true;foreach(var e in ecken)fest&=f.FestGezeichnet(p+e);
   if(fest){b[z*n+x]=2;zu++;}else if(f.g.Frei(p,.341f,true,true)){b[z*n+x]=1;neu++;}}
  System.IO.File.WriteAllBytes(System.IO.Path.Combine(report,"bodenkarte.bin"),b);Log("Bodenkarte · "+neu+" Zellen begehbar, "+zu+" durch Gerät versperrt");
 }
}
public sealed partial class Gebiet {internal bool ImInselFenster(Vector2 p)=>Bruch&&InselFenster.Contains(p);}
}
namespace Aschflut {
public sealed partial class Freiraum {
 // Neben vier Laternen am Markt standen einmal Dinge, die es nicht mehr gibt. In Abstand2.gz sind sie noch fest: unsichtbare
 // Klötze von einem halben Meter. Die Masten daneben bleiben. Der Abstand ringsum zählt danach zum nächsten echten Hindernis.
 static readonly Vector2[] Marktreste={new Vector2(-3.12f,57.62f),new Vector2(3.22f,58.12f),new Vector2(-2.87f,48),new Vector2(2.87f,48)};
 internal void MarktresteRaeumen(){
  foreach(var m in Marktreste){
   int mx=RoundToInt((m.x-x0)*dichte),mz=RoundToInt((-m.y-z0)*dichte),kern=CeilToInt(.33f*dichte),nah=CeilToInt(2.2f*dichte),fern=nah*2;if(mx-fern<0||mz-fern<0||mx+fern>=nx||mz+fern>=nz)continue;
   bool Rest(int x,int z)=>Abs(x-mx)<=kern&&Abs(z-mz)<=kern;
   var fest=new System.Collections.Generic.List<Vector3>();for(int z=mz-fern;z<=mz+fern;z++)for(int x=mx-fern;x<=mx+fern;x++){int d=distanz[z*nx+x];if(d<=0&&d*.001f>-1.6f/dichte&&!Rest(x,z))fest.Add(new Vector3(x,z,d*.001f));}
   if(fest.Count==0)continue;
   for(int z=mz-nah;z<=mz+nah;z++)for(int x=mx-nah;x<=mx+nah;x++){int i=z*nx+x;if(distanz[i]<=0&&!Rest(x,z))continue;float b=1e9f;foreach(var s in fest)b=Min(b,Sqrt((s.x-x)*(s.x-x)+(s.y-z)*(s.y-z))/dichte+s.z);distanz[i]=(short)Max(distanz[i],Min(32000,RoundToInt(b*1000)));}
  }
 }
}
}
namespace Aschflut {
public sealed partial class Gebiet {
 // O181 · Das Lagerfeuer am Markt steht mit seinem Steinring als Hindernis in der Karte. Die Sitzstämme daneben sind im
 // Abstandsfeld fest; bisher hob die Feuerregel beides wieder auf, und ein Ausbilder stand in der Glut.
 internal static readonly Vector3 Feuerring=new Vector3(5.314f,57.796f,.85f);
 // Zwischen Steinring und Sitzstamm bliebe sonst ein Fleck frei, aus dem man nicht herauskommt.
 static readonly Vector3 Feuertasche=new Vector3(4.42f,58.68f,.03f);
 void FeuerringSetzen(){int n=obstacles.Length;Array.Resize(ref obstacles,n+2);obstacles[n]=new Sperre{x=Feuerring.x,z=Feuerring.y,r=Feuerring.z};obstacles[n+1]=new Sperre{x=Feuertasche.x,z=Feuertasche.y,r=Feuertasche.z};}
 // Nur noch außerhalb des Dorfes geht man durch ein Bodenfeuer hindurch.
 public bool FeuerBegehbar(Vector2 p,float r)=>!ImInselFenster(p)&&Feuerfrei(p,r);
}
}
