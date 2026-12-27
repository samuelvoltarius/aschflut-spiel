using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Wegsuche für das ganze Gespann: Räder, Kasten, Ziehender oder Zugtier.
// Geprüft wird gegen die sichtbaren Körper am Boden (KarrenKoerper kommt aus der
// Darstellung), mit Wendekreis, Steigung und Bewuchs als Kosten. Ohne Darstellung
// (reine Rechenprobe) bleibt die bisherige Breitensuche zuständig.
public partial class Fahrt {
 const float KFein=.15f,KarrenLang=1.35f;
 const int KKachel=64;
 public struct KarrenScheibe {public Vector2 p;public float r;public bool laub,fuss,nurFuss;}
 // Liefert true, wenn in einer Säule um den Punkt (halbe Breite) zwischen 0,2 und 1,4 m etwas Festes steht.
 public Func<Vector2,float,bool> KarrenKoerper;
 // Sichtbarer Ort einer Person, wo er vom gespeicherten Arbeitsort abweicht (Schmied am Feuer, Vesper).
 public Func<string,Vector2?> PersonSicht;
 // Der gezeichnete Schmied zählt nur, wenn er dort steht, wo er wirklich ist. Ohne neues Bild (Schnelllauf) stünde er sonst als Geist im Weg.
 public bool SchmiedBildStimmt(Vector2 bild){var o=DorfOrt(SchmiedPerson.Id);return !o.HasValue||(o.Value-bild).sqrMagnitude<2.25f;}
 sealed class KarrenKachel {public readonly byte[] fest=new byte[KKachel*KKachel],frei=new byte[KKachel*KKachel],grob=new byte[64];public readonly float[] luft=new float[KKachel*KKachel],busch=new float[KKachel*KKachel];}
 readonly Dictionary<long,KarrenKachel> karrenKacheln=new Dictionary<long,KarrenKachel>();
 readonly Dictionary<long,List<KarrenScheibe>> karrenScheiben=new Dictionary<long,List<KarrenScheibe>>();
 KarrenKachel karrenLetzte;long karrenLetzteKey=long.MinValue;int karrenStand;float karrenFreiZeit=-999;
 static Vector2Int[] karrenRing;static float[] karrenRingWeite;
 public int KarrenZustaende{get;private set;}public int KarrenStufe{get;private set;}public string KarrenBericht{get;private set;}
 Vector2 karrenFerneNah;
 static long KKey(int x,int z)=>((long)x<<32)|(uint)z;
 public void KarrenScheibenLeeren(){karrenScheibenZahl=0;karrenScheiben.Clear();fussZellen.Clear();KarrenRaumVergessen();}
 public void KarrenRaumVergessen(){karrenKacheln.Clear();karrenLetzte=null;karrenLetzteKey=long.MinValue;}
 int karrenScheibenZahl; // Teil von karrenStand: Auch später gebaute Geräte (Dorfketten) verwerfen laufende und gemerkte Wege.
 public void KarrenScheibeDazu(Vector2 p,float r,bool laub,bool fuss=false)=>KarrenScheibeDazu(p,r,laub,fuss,false);
 public void KarrenScheibeDazu(Vector2 p,float r,bool laub,bool fuss,bool nurFuss){
  karrenScheibenZahl++;
  int x0=Mathf.FloorToInt((p.x-r-1.5f)/4),x1=Mathf.FloorToInt((p.x+r+1.5f)/4),z0=Mathf.FloorToInt((p.y-r-1.5f)/4),z1=Mathf.FloorToInt((p.y+r+1.5f)/4);
  for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++){if(!karrenScheiben.TryGetValue(KKey(x,z),out var l))karrenScheiben[KKey(x,z)]=l=new List<KarrenScheibe>();l.Add(new KarrenScheibe{p=p,r=r,laub=laub,fuss=fuss,nurFuss=nurFuss});}
 }
 // Physikkörper der festen Szene (Stämme am Feuer, Bänke) auf Kniehöhe, je 10-cm-Zelle gemerkt.
 public Func<Vector2,bool?> FussKoerper;readonly Dictionary<long,bool> fussZellen=new Dictionary<long,bool>();
 bool FussSperre(Vector2 q){
  if(FussKoerper==null)return false;long i=KKey(Mathf.RoundToInt(q.x*10),Mathf.RoundToInt(q.y*10));if(fussZellen.TryGetValue(i,out var b))return b;
  var x=FussKoerper(new Vector2(Mathf.Round(q.x*10)/10,Mathf.Round(q.y*10)/10));if(!x.HasValue){dorfNetz.ungewiss=true;return false;}if(fussZellen.Count>60000)fussZellen.Clear();return fussZellen[i]=x.Value;
 }
 // Hindernis auch für Menschen: Mühle, Ofen, Totholz und Steine, über die man nicht einfach steigt.
 bool FussFest(Vector2 q){
  if(karrenScheiben.TryGetValue(KKey(Mathf.FloorToInt(q.x/4),Mathf.FloorToInt(q.y/4)),out var l))foreach(var s in l)if(s.fuss&&(s.p-q).sqrMagnitude<(s.r-.06f)*(s.r-.06f))return true;return false;
 }
 KarrenKachel KKachelBei(int ix,int iz,out int j){
  int kx=ix>>6,kz=iz>>6;long key=KKey(kx,kz);j=(iz&63)*KKachel+(ix&63);
  if(key==karrenLetzteKey)return karrenLetzte;
  if(!karrenKacheln.TryGetValue(key,out var k)){karrenKacheln[key]=k=new KarrenKachel();karrenArbeit+=600;} // hier kann Gelände nachgeladen werden
  karrenLetzteKey=key;return karrenLetzte=k;
 }
 static Vector2 KPunkt(int ix,int iz)=>new Vector2((ix+.5f)*KFein,(iz+.5f)*KFein);
 static int KIx(float x)=>Mathf.FloorToInt(x/KFein);
 bool KarrenFest(int ix,int iz){
  var k=KKachelBei(ix,iz,out int j);if(k.fest[j]!=0)return k.fest[j]==2;
  int b=((iz&63)>>3)*8+((ix&63)>>3);var q=KPunkt(ix,iz);
  karrenArbeit+=3;if(k.grob[b]==0)k.grob[b]=(byte)(KarrenKoerper(new Vector2(((ix>>3)*8+4)*KFein,((iz>>3)*8+4)*KFein),.62f)?2:1);
  bool fest=k.grob[b]==2&&KarrenKoerper(q,.085f);
  if(!fest&&karrenScheiben.TryGetValue(KKey(Mathf.FloorToInt(q.x/4),Mathf.FloorToInt(q.y/4)),out var l))foreach(var s in l)if(!s.laub&&!s.nurFuss&&(s.p-q).sqrMagnitude<s.r*s.r){fest=true;break;}
  k.fest[j]=(byte)(fest?2:1);return fest;
 }
 // Freier Abstand zum nächsten festen Körper, höchstens 1,45 m.
 float KarrenLuft(Vector2 p){
  float x=p.x/KFein-.5f,z=p.y/KFein-.5f;int ix=Mathf.FloorToInt(x),iz=Mathf.FloorToInt(z);x-=ix;z-=iz;
  return Mathf.Lerp(Mathf.Lerp(KarrenLuftZelle(ix,iz),KarrenLuftZelle(ix+1,iz),x),Mathf.Lerp(KarrenLuftZelle(ix,iz+1),KarrenLuftZelle(ix+1,iz+1),x),z);
 }
 float KarrenLuftZelle(int ix,int iz){
  var k=KKachelBei(ix,iz,out int j);if(k.luft[j]!=0)return k.luft[j]-10;
  if(karrenRing==null){var l=new List<Vector2Int>();for(int x=-10;x<=10;x++)for(int z=-10;z<=10;z++)if(x*x+z*z<=100)l.Add(new Vector2Int(x,z));l.Sort((a,b)=>a.sqrMagnitude.CompareTo(b.sqrMagnitude));karrenRing=l.ToArray();karrenRingWeite=new float[l.Count];for(int i=0;i<l.Count;i++)karrenRingWeite[i]=karrenRing[i].magnitude*KFein;}
  float luft=1.45f;for(int i=0;i<karrenRing.Length;i++)if(KarrenFest(ix+karrenRing[i].x,iz+karrenRing[i].y)){luft=Mathf.Max(0,karrenRingWeite[i]-.09f);break;}
  karrenArbeit+=4;k.luft[j]=luft+10;return luft;
 }
 float KarrenBusch(Vector2 p){
  int ix=KIx(p.x),iz=KIx(p.y);var k=KKachelBei(ix,iz,out int j);if(k.busch[j]!=0)return k.busch[j]-1;float b=0;
  if(karrenScheiben.TryGetValue(KKey(Mathf.FloorToInt(p.x/4),Mathf.FloorToInt(p.y/4)),out var l))foreach(var s in l)if(s.laub){float t=s.r+.95f-(s.p-p).magnitude;if(t>0)b=Mathf.Min(2.2f,b+.5f+t);}
  k.busch[j]=b+1;return b;
 }
 bool KarrenFrei(Vector2 p){
  int ix=KIx(p.x),iz=KIx(p.y);var k=KKachelBei(ix,iz,out int j);if(k.frei[j]==0)k.frei[j]=(byte)(WagenFreierPunkt(KPunkt(ix,iz))?1:2);return k.frei[j]==1;
 }
 // Bauten, Tore und umgestürzte Stämme ändern die Karte; alles andere steht fest.
 void KarrenRaumPruefen(){
  int h=(Offen?17:3)*31+karrenScheibenZahl;var sied=Siedlungen.FuerGebiet(s,g.id);if(sied?.bauten!=null)foreach(var b in sied.bauten)if(b!=null)h=h*31+b.id*7+b.art*3+b.stufe;
  if(s.wegstaemme!=null)foreach(var x in s.wegstaemme)if(x!=null&&x.aktiv)h=h*31+Mathf.RoundToInt(x.a.x*3)+Mathf.RoundToInt(x.b.y*5);
  if(h!=karrenStand){karrenStand=h;KarrenRaumVergessen();}
  if(Mathf.Abs(k.zeit-karrenFreiZeit)>45){karrenFreiZeit=k.zeit;foreach(var x in karrenKacheln.Values)Array.Clear(x.frei,0,x.frei.Length);}
 }
 // Menschen, die an festen Plätzen arbeiten oder rasten, werden weiträumig umfahren.
 // Pfosten der Wegtafeln werden versetzt, wenn sich das Wegenetz ändert; darum zählen sie erst bei der Fahrt.
 public Action<Action<Vector2>> KarrenPfosten;bool karrenNetzplan;readonly Dictionary<int,(int stand,List<Vector2> weg)> karrenNetz=new Dictionary<int,(int,List<Vector2>)>();
 readonly List<KarrenScheibe> karrenLeute=new List<KarrenScheibe>();
 void KarrenLeuteSammeln(Vector2? sperre){
  karrenLeute.Clear();void Dazu(Vector2 p,float r)=>karrenLeute.Add(new KarrenScheibe{p=p,r=r});
  if(g.shrines!=null&&g.shrines.Length>8)Dazu(g.shrines[8].P,1.42f);
  foreach(var id in new[]{MuellerPerson,BaeckerPerson}){var f=WirtschaftFach(id);if(f!=null)Dazu(f.Arbeitsort,.32f);}
  if(Schmied!=null)Dazu(Schmied.Arbeitsort,.9f);if(Wirt!=null&&Wirt.gebiet==g.id)Dazu(Wirt.Arbeitsort,.32f);
  if(VorortPerson!=null)Dazu(VorortPerson.Ort,.32f);if(!karrenNetzplan&&BedarfBewohnerVorhanden())Dazu(BedarfBewohnerOrt(),.40f);
  if(sperre.HasValue)Dazu(sperre.Value,.40f);
  if(!karrenNetzplan)KarrenPfosten?.Invoke(q=>Dazu(q,.13f));
 }
 float KarrenLeuteLuft(Vector2 p){float l=9;foreach(var s in karrenLeute)l=Mathf.Min(l,(s.p-p).magnitude-s.r);return l;}
 // Lage des ganzen Gespanns: wie viele Meter samt Reserve fehlen. Bis .10 ist nur die Reserve verbraucht.
 float KarrenLage(Vector2 pos,Vector2 achse,bool tier){
  var d=pos-achse;float l=d.magnitude;d=l>.05f?d/l:Vector2.up;
  float fehl=1.03f-KarrenLuft(achse);
  fehl=Mathf.Max(fehl,.91f-Mathf.Min(KarrenLuft(achse+d*.45f),KarrenLuft(achse-d*.45f)));
  fehl=Mathf.Max(fehl,.36f-Mathf.Min(KarrenLuft(pos),KarrenLuft(pos+d*.45f)));
  // Das Tier folgt derselben Spur: Beine 0,8 m zu jeder Seite.
  if(tier)fehl=Mathf.Max(fehl,.84f-KarrenLuft(pos));
  if(karrenLeute.Count>0)fehl=Mathf.Max(fehl,Mathf.Max(1.06f-KarrenLeuteLuft(achse),.55f-KarrenLeuteLuft(pos+d*.45f)));
  return fehl;
 }
 // Wo Wagen und Tier hintereinander stehen (Wende, Halt), zählt die ganze gerade Länge bis zur Schnauze.
 float KarrenStand(Vector2 pos,Vector2 achse,bool tier){
  float fehl=KarrenLage(pos,achse,tier);if(!tier)return fehl;var d=(pos-achse).normalized;
  foreach(float x in new[]{.8f,1.3f,1.9f})fehl=Mathf.Max(fehl,Mathf.Max(.84f-KarrenLuft(pos+d*x),karrenLeute.Count>0?.84f-KarrenLeuteLuft(pos+d*x):-1));
  return Mathf.Max(fehl,Mathf.Max(.45f-KarrenLuft(pos+d*2.6f),karrenLeute.Count>0?.45f-KarrenLeuteLuft(pos+d*2.6f):-1));
 }
 sealed class KarrenHaufen {
  int[] wer=new int[1024];float[] was=new float[1024];public int n;
  public void Ein(int i,float f){if(n==wer.Length){Array.Resize(ref wer,n*2);Array.Resize(ref was,n*2);}int k=n++;while(k>0){int p=(k-1)>>1;if(was[p]<=f)break;wer[k]=wer[p];was[k]=was[p];k=p;}wer[k]=i;was[k]=f;}
  public int Aus(out float f){int r=wer[0];f=was[0];int l=wer[--n];float w=was[n];int k=0;while(true){int c=k*2+1;if(c>=n)break;if(c+1<n&&was[c+1]<was[c])c++;if(was[c]>=w)break;wer[k]=wer[c];was[k]=was[c];k=c;}if(n>0){wer[k]=l;was[k]=w;}return r;}
 }
 struct KarrenKnoten {public Vector2 p;public float g;public int vor,winkel;public bool zu;}
 internal static bool KarrenBuschMessen;const int KRichtungen=48;const float KSchritt=.6f,KRaster=.3f,KBusch=4f; // KBusch: Umweg, den das Gespann für unberührte Büsche fährt
 static float KarrenHangkosten(float hang)=>hang>.09f?26*(hang-.09f):hang<-.22f?6*(-hang-.22f):0;
 // Kosten bis zum Ziel auf dem Raster, rückwärts vom Ziel gesucht.
 IEnumerable<int> KarrenFerne(KarrenAuftrag auftrag){
  Vector2 start=auftrag.hinten,ziel=auftrag.ziel;
  var kosten=new Dictionary<long,float>(8192);var fertig=new HashSet<long>();var haufen=new KarrenHaufen();var orte=new List<Vector2Int>();karrenFerneNah=ziel;
  var hoehen=new Dictionary<long,float>(8192);float Hoch(long key,Vector2 q){if(hoehen.TryGetValue(key,out float h))return h;karrenArbeit+=KarrenDraussen(q)?20:KarrenAmRand(q)?5:1;return hoehen[key]=g.Hoehe(q);}
  Vector2 P(Vector2Int c)=>new Vector2((c.x+.5f)*KRaster,(c.y+.5f)*KRaster);
  var sc=new Vector2Int(Mathf.FloorToInt(start.x/KRaster),Mathf.FloorToInt(start.y/KRaster));var zc=new Vector2Int(Mathf.FloorToInt(ziel.x/KRaster),Mathf.FloorToInt(ziel.y/KRaster));
  kosten[KKey(zc.x,zc.y)]=0;orte.Add(zc);haufen.Ein(0,0);float grenze=float.PositiveInfinity;int n=0;
  int feld=auftrag.ankunft.HasValue?16000:220000;while(haufen.n>0&&n++<feld){
   karrenArbeit+=4;if(KarrenVoll)yield return n;int i=haufen.Aus(out float f);if(f>grenze)break;var c=orte[i];long key=KKey(c.x,c.y);if(!fertig.Add(key))continue;float d=kosten[key];var p=P(c);if(KarrenKachelFehlt(p,2.5f,out _))foreach(int x in KarrenGelaende(p,2.5f))yield return x;if((p-start).sqrMagnitude<(karrenFerneNah-start).sqrMagnitude)karrenFerneNah=p;
   if((p-start).sqrMagnitude<2.2f&&float.IsInfinity(grenze))grenze=f+(auftrag.tier?45:12); // mit Tier auch der Bogen, der erst vom Ziel weg führt
   float h=Hoch(key,p);
   for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
    if(x==0&&z==0)continue;if(KarrenVoll)yield return n;var v=new Vector2Int(c.x+x,c.y+z);long vk=KKey(v.x,v.y);if(fertig.Contains(vk))continue;var q=P(v);bool nah=(q-start).sqrMagnitude<9;
    if(!KarrenFrei(q))continue;float luft=KarrenLuft(q);if(!nah&&luft<.80f)continue;float leute=KarrenLeuteLuft(q);if(!nah&&leute<.6f)continue;
    float l=x!=0&&z!=0?KRaster*1.41421f:KRaster;
    float w=1+KarrenHangkosten((h-Hoch(vk,q))/l)+KarrenBusch(q)*KBusch+(luft<1.3f?(1.3f-luft)*1.5f+(luft<1.03f?3.3f+(1.03f-luft)*67:0):0)+(leute<1.4f?(1.4f-leute)*2+(leute<.98f?3.3f+(.98f-leute)*67:0):0);
    float neu=d+l*w;if(kosten.TryGetValue(vk,out float alt)&&alt<=neu)continue;kosten[vk]=neu;orte.Add(v);haufen.Ein(orte.Count-1,neu+(q-start).magnitude);
   }
  }
  auftrag.ferne=float.IsInfinity(grenze)?null:kosten;
 }
 bool KarrenWegGrob(Vector2 a,Vector2 b,List<Vector2> teil){
  if(!karrenGeteilt)return g.suche.FindeBreit(a,b,Offen,WagenRadius,teil,WagenFreierPunkt);
  teil.Clear();grobListe.RemoveAll(x=>x.stand!=karrenStand||Mathf.Abs(k.zeit-x.zeit)>60);
  var q=grobListe.Find(x=>(x.a-a).sqrMagnitude<.0004f&&(x.b-b).sqrMagnitude<.0004f);
  if(q==null){q=new GrobAuftrag{a=a,b=b,stand=karrenStand,zeit=k.zeit};q.lauf=GrobSuche(q).GetEnumerator();grobListe.Add(q);}
  if(!q.fertig){q.zeit=k.zeit;grobLauf=q;karrenWartet=true;return false;}
  teil.AddRange(q.weg);return q.gut;
 }
 IEnumerable<int> GrobSuche(GrobAuftrag q){
  var suche=q.suche=new Wege(g);foreach(int x in suche.FindeBreitTeile(q.a,q.b,Offen,WagenRadius,q.weg,WagenFreierPunkt))yield return x;q.gut=suche.gefunden;
 }
 // weg enthält danach hinten, vorn und den gefahrenen Bogen bis zum Ziel. Ist eine Wende auf der
 // Stelle günstiger, liegt vorn neu und karrenWende nennt den Winkel, der noch zu drehen ist.
 float karrenWende;
 // Eine Suche, die über mehrere Schritte rechnet. leute ist die Aufstellung der Menschen beim Beginn.
 class KarrenLauf {public bool fertig;public List<KarrenScheibe> leute;public IEnumerator<int> lauf;public Wege suche;}
 sealed class KarrenAuftrag:KarrenLauf {
  public Vector2 hinten,vorn,ziel;public Vector2? ankunft;public bool tier,gut;public int stand,stufe;public float wende,zeit,ende;public List<Vector2> weg=new List<Vector2>();
  public Dictionary<long,float> ferne;
 }
 sealed class PlatzAuftrag:KarrenLauf {public Vector2 markt,von,platz;public int ringe,stand;public bool tier,netz;public float zeit;}
 sealed class GrobAuftrag:KarrenLauf {public Vector2 a,b;public int stand;public bool gut;public float zeit;public List<Vector2> weg=new List<Vector2>();}
 readonly List<PlatzAuftrag> platzListe=new List<PlatzAuftrag>();readonly List<GrobAuftrag> grobListe=new List<GrobAuftrag>();PlatzAuftrag platzLauf;GrobAuftrag grobLauf;
 static bool KarrenOffen(KarrenLauf a)=>a!=null&&!a.fertig;
 // Lange Strecken kosten einige Sekunden Rechenzeit. Der Handel lässt sie in kleinen Stücken rechnen,
 // während der Wagen noch am Markt steht; karrenWartet meldet, dass das Ergebnis noch aussteht.
 KarrenAuftrag karrenAuftrag;bool karrenGeteilt,karrenWartet;
 // Der Bogen um einen Menschen probiert mehrere Ziele. Jedes ist ein eigener Auftrag und rechnet ebenfalls in Stücken;
 // am Stück stand das Spiel bei einem unmöglichen Bogen bis zu 22 Sekunden still.
 readonly List<KarrenAuftrag> bogenListe=new List<KarrenAuftrag>();KarrenAuftrag bogenLauf;Vector2? bogenOrt;
 void BogenEnde(){bogenListe.Clear();bogenLauf=null;bogenOrt=null;}
 bool BogenRechnen(Handelsroute r,float dt){
  karrenGeteilt=true;karrenWartet=false;bool gut;try{gut=WagenUmweg(r,bogenOrt);}finally{karrenGeteilt=false;}
  if(karrenWartet){if(KarrenOffen(platzLauf)||!KarrenOffen(bogenLauf))KarrenWeiter(dt);else KarrenRechne(bogenLauf,KarrenMenge(dt));return false;}
  BogenEnde();return gut;
 }
 bool KarrenWeg(Vector2 hinten,Vector2 vorn,Vector2 ziel,List<Vector2> weg,Vector2? sperre=null,Vector2? ankunft=null){
  weg.Clear();KarrenStufe=3;KarrenBericht="";karrenWende=0;
  if(KarrenKoerper!=null&&(vorn-hinten).sqrMagnitude>.25f){
   KarrenRaumPruefen();var a=karrenAuftrag;bool gleich=!sperre.HasValue&&!ankunft.HasValue&&a!=null&&a.hinten==hinten&&a.vorn==vorn&&a.ziel==ziel&&a.tier==Markt.zugtier&&a.stand==karrenStand&&(a.fertig&&!a.gut?Mathf.Abs(k.zeit-a.ende)<60:Mathf.Abs(k.zeit-a.zeit)<240);
   bool bogen=karrenGeteilt&&sperre.HasValue;if(bogen){a=bogenListe.Find(x=>(x.hinten-hinten).sqrMagnitude<.0004f&&(x.vorn-vorn).sqrMagnitude<.0004f&&(x.ziel-ziel).sqrMagnitude<.0004f&&x.ankunft.HasValue==ankunft.HasValue&&x.stand==karrenStand&&x.tier==Markt.zugtier);gleich=a!=null;}
   if(!gleich){KarrenLeuteSammeln(sperre);a=new KarrenAuftrag{hinten=hinten,vorn=vorn,ziel=ziel,ankunft=ankunft,tier=Markt.zugtier,stand=karrenStand,zeit=k.zeit,leute=new List<KarrenScheibe>(karrenLeute)};a.lauf=KarrenSuche(a).GetEnumerator();}
   if(bogen){if(!gleich)bogenListe.Add(a);if(!a.fertig){bogenLauf=a;karrenWartet=true;return false;}}
   if(karrenGeteilt&&!a.fertig){karrenAuftrag=a;karrenWartet=true;return false;}
   KarrenRechne(a,long.MaxValue);
   // Ein Fehlschlag bleibt kurz gemerkt, damit die Suche nicht neu beginnt, solange der grobe Ersatzweg rechnet.
   if(ReferenceEquals(a,karrenAuftrag)&&(a.gut||!karrenGeteilt))karrenAuftrag=null;
   if(a.gut){weg.AddRange(a.weg);karrenWende=a.wende;KarrenStufe=a.stufe;return true;}
  }
  if(sperre.HasValue)return false;
  karrenWende=0;var teil=new List<Vector2>();if(!KarrenWegGrob(vorn,ziel,teil))return false;
  weg.Clear();weg.Add(hinten);weg.Add(vorn);weg.AddRange(teil);return true;
 }
 // O57: Das Maß zählt geprüfte Punkte und keine Millisekunden. Sonst käme der Weg je nach Rechner früher oder später,
 // und nach einigen Tagen stünde das ganze Dorf anders da. Die Suchen geben ab, sobald karrenArbeit karrenGrenze erreicht.
 const float KarrenJeSekunde=120000; // bei 60 Schritten je Sekunde 2000 je Schritt
 long karrenArbeit,karrenGrenze=long.MaxValue;bool KarrenVoll=>karrenArbeit>=karrenGrenze;
 public long KarrenArbeitGesamt{get;private set;}
 static long KarrenMenge(float dt)=>(long)(KarrenJeSekunde*Mathf.Clamp(dt,.0125f,.16f));
 void KarrenRechne(KarrenLauf a,long menge){
  if(a.fertig)return;if(a.leute!=null){karrenLeute.Clear();karrenLeute.AddRange(a.leute);}
  karrenArbeit=0;karrenGrenze=menge;Zeitmarke.M("Wagen davor");
  try{while(!KarrenVoll){int vor=a.suche?.kosten??0;bool weiter=a.lauf.MoveNext();karrenArbeit+=4+(a.suche?.kosten??0)-vor;if(!weiter){a.fertig=true;if(a is KarrenAuftrag w)w.ende=k.zeit;break;}}}
  finally{karrenGrenze=long.MaxValue;KarrenArbeitGesamt+=karrenArbeit;if(Zeitmarke.An)Zeitmarke.M(a.GetType().Name+(menge==long.MaxValue?" am Stück ":" ")+karrenArbeit/1000+"k");}
 }
 // O07: Außerhalb der festen Karte entsteht das Gelände erst, wenn jemand hinkommt. Die Suche wartet dafür immer
 // gleich viel Rechenmaß ab, auch wenn die Kachel schon steht: Sonst hinge der Aufbruch davon ab, was gerade geladen ist.
 public Func<Vector2,long> KarrenKachel32;public Action<Vector2,bool> KarrenKachelTeil;readonly Dictionary<long,float> karrenGelaende=new Dictionary<long,float>();
 bool KarrenAmZug=>KarrenOffen(bodenLauf)||KarrenOffen(platzLauf)||KarrenOffen(stauAuftrag)||KarrenOffen(karrenAuftrag)||KarrenOffen(grobLauf);
 public bool KarrenSucht=>KarrenAmZug||KarrenOffen(bogenLauf);
 // Höhe und Freiraum kommen draußen aus dem Weltmodell und kosten dort ein Vielfaches.
 bool KarrenDraussen(Vector2 p)=>KarrenKachel32!=null&&KarrenKachel32(p)!=long.MinValue;
 // Jenseits der gezeichneten Karte (Grenzen wie in Gebiet und Wasserreise) antwortet das Weltmodell, auch wo die Kacheln fest sind.
 static bool KarrenAmRand(Vector2 p)=>p.x>208||p.x< -208||p.y>176||p.y< -240;
 bool KarrenKachelFehlt(Vector2 p,float weit,out Vector2 ort){
  ort=p;if(karrenGrenze==long.MaxValue||KarrenKachel32==null)return false;
  for(int i=0;i<4;i++){ort=p+new Vector2((i&1)==0?-weit:weit,(i&2)==0?-weit:weit);long key=KarrenKachel32(ort);if(key!=long.MinValue&&(!karrenGelaende.TryGetValue(key,out float zeit)||Mathf.Abs(k.zeit-zeit)>60))return true;}
  return false;
 }
 IEnumerable<int> KarrenGelaende(Vector2 p,float weit){
  while(KarrenKachelFehlt(p,weit,out var ort)){
   for(int n=1;n<=WeltStream.KachelTeile;n++){karrenArbeit+=700;KarrenKachelTeil?.Invoke(ort,n==WeltStream.KachelTeile);if(KarrenVoll)yield return n;}
   karrenGelaende[KarrenKachel32(ort)]=k.zeit;
  }
 }
 // Gelände um beide Märkte, bevor der Aufbruch dort Halteplätze prüft.
 KarrenLauf bodenLauf;
 bool KarrenBodenBereit(Vector2 a,Vector2 b){
  if(!karrenGeteilt||KarrenKachel32==null)return true;
  if(KarrenOffen(bodenLauf)){karrenWartet=true;return false;}
  long grenze=karrenGrenze;karrenGrenze=0;bool fehlt=KarrenKachelFehlt(a,9,out _)||KarrenKachelFehlt(b,9,out _);karrenGrenze=grenze;if(!fehlt)return true;
  IEnumerable<int> Beide(){foreach(int x in KarrenGelaende(a,9))yield return x;foreach(int x in KarrenGelaende(b,9))yield return x;}
  bodenLauf=new KarrenLauf{lauf=Beide().GetEnumerator()};karrenWartet=true;return false;
 }
 // Wie WagenDirekt, gibt aber mitten in einer langen Strecke ab. Das Ergebnis steht danach in karrenStreckeFrei.
 bool karrenStreckeFrei;
 IEnumerable<int> WagenDirektTeile(Vector2 a,Vector2 b){
  int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/.15f));
  for(int i=0;i<=n;i++){var q=Vector2.Lerp(a,b,i/(float)n);if(KarrenKachelFehlt(q,2,out _))foreach(int x in KarrenGelaende(q,2))yield return x;if(!WagenFreierPunkt(q)){karrenStreckeFrei=false;yield break;}if(KarrenVoll)yield return i;}
  karrenStreckeFrei=true;
 }
 // Ein Stück der laufenden Suche.
 int karrenWarteAuf; // wer auf die Suche wartet: Aufbruch 1+Markt*8+Ziel, Umweg 100+Reisenummer
 bool KarrenRechnetNoch(int wer)=>karrenWarteAuf==wer&&KarrenAmZug;
 bool karrenGerechnet;
 void KarrenWeiter(float dt){
  if(karrenGerechnet)return;
  var a=KarrenOffen(bodenLauf)?bodenLauf:KarrenOffen(platzLauf)?platzLauf:KarrenOffen(stauAuftrag)?stauAuftrag:KarrenOffen(karrenAuftrag)?karrenAuftrag:(KarrenLauf)grobLauf;
  if(a!=null)KarrenRechne(a,KarrenMenge(dt));
 }
 // Steht jemand am Markt 1 und kann bestellen, liegt der Weg dorthin schon bereit, bevor der Knopf gedrückt wird.
 float karrenVorab;
 void KarrenVorabPlanen(float dt){
  if(KarrenKoerper==null||Wirtschaft?.buch?.Akt(AgrarKunde)==null||!MarktOrt(0)||!MarktOrt(1)||(p.ort-MarktPosition(1)).sqrMagnitude>100)return;
  var a=karrenAuftrag;if(a!=null&&a.fertig&&a.stand==karrenStand&&a.tier==Markt.zugtier&&Mathf.Abs(k.zeit-a.zeit)<200||(karrenVorab-=dt)>0)return;
  if(KarrenAmZug){KarrenWeiter(dt);return;}
  karrenGeteilt=true;karrenWartet=false;try{HandelsrouteVorbereiten(new Handelsroute{Start=0,Ziel=1,Menge=1});}finally{karrenGeteilt=false;}
  if(karrenWartet)KarrenWeiter(dt);else karrenVorab=20;
 }
 // Findet sich kein sauberer Weg, darf das Gespann die ersten Meter enger fahren, zuletzt überall.
 IEnumerable<int> KarrenSuche(KarrenAuftrag auftrag){for(int stufe=0;stufe<4&&!auftrag.gut;stufe++){auftrag.weg.Clear();foreach(int x in KarrenSuche(auftrag,stufe))yield return x;if(auftrag.ferne==null)yield break;}}
 readonly Dictionary<Vector2Int,Vector2> karrenHalt=new Dictionary<Vector2Int,Vector2>();
 IEnumerable<int> KarrenSuche(KarrenAuftrag auftrag,int stufe){
  Vector2 hinten=auftrag.hinten,vorn=auftrag.vorn,ziel=auftrag.ziel;var weg=auftrag.weg;
  // In der letzten Stufe darf das Tier am Anfang streifen, wo es sonst gar nicht loskäme; der Wagen nie.
  bool tier=auftrag.tier,tierNah=tier&&stufe<2;float reserve=stufe<3?.16f:.26f,nahWeit=stufe==0?9:64;auftrag.stufe=Mathf.Min(2,stufe);float eile=stufe==0?1.35f:2.5f;
  var uhr=System.Diagnostics.Stopwatch.StartNew();if(auftrag.ferne==null)foreach(int x in KarrenFerne(auftrag))yield return x;var ferne=auftrag.ferne;long msRaster=uhr.ElapsedMilliseconds;if(ferne==null){KarrenBericht=" | kein Raster, nah "+karrenFerneNah.ToString("F1");yield break;}
  float Rest(Vector2 p)=>ferne.TryGetValue(KKey(Mathf.FloorToInt(p.x/KRaster),Mathf.FloorToInt(p.y/KRaster)),out float r)?r:float.PositiveInfinity;
  var kn=new List<KarrenKnoten>(16384);var best=new Dictionary<long,int>(16384);var haufen=new KarrenHaufen();
  float w0=Winkel(vorn-hinten);const float teilung=2*Mathf.PI/KRichtungen;float W(int i)=>i*teilung+w0;
  int M(int i)=>((i%KRichtungen)+KRichtungen)%KRichtungen;
  long S(Vector2 p,int w)=>(((long)Mathf.FloorToInt(p.x*5)&0xFFFFF)<<28)|(((long)Mathf.FloorToInt(p.y*5)&0xFFFFF)<<8)|(uint)M(w);
  int wurzeln=0;var drehung=new List<int>();
  void Wurzel(Vector2 p,int w,float kosten){float r=Rest(p);if(float.IsInfinity(r))r=w==0?Vector2.Distance(p,ziel):-1;if(r<0||best.ContainsKey(S(p,w)))return;kn.Add(new KarrenKnoten{p=p,winkel=M(w),vor=-1,g=kosten});drehung.Add(w);best[S(p,w)]=kn.Count-1;haufen.Ein(kn.Count-1,kosten+r*eile);wurzeln++;}
  Wurzel(vorn,0,0);
  // Der zweirädrige Wagen dreht um die eigene Achse, solange Kasten, Zieher und Tier dabei nirgends anstoßen.
  float anfang=KarrenStand(vorn,hinten,tier),nahMax=Mathf.Max(KarrenStand(vorn,hinten,tierNah)+.02f,stufe==0?.30f:stufe<3?.45f:.65f);
  // Die hinteren Ecken des Kastens schwenken 1,15 m um die Achse.
  float ecke=1.15f-Mathf.Min(KarrenLuft(hinten),karrenLeute.Count>0?KarrenLeuteLuft(hinten):9);
  foreach(int seite in new[]{1,-1})for(int n=1;n<=KRichtungen/2;n++){
   if(KarrenVoll)yield return n;var p=hinten+Richtung(W(seite*n))*KarrenLang;float fehl=KarrenStand(p,hinten,tierNah);if(fehl>reserve&&fehl>anfang||ecke>(stufe<2?.03f:stufe<3?.2f:.45f))break;
   if(n>2&&WagenFreierPunkt(p))Wurzel(p,seite*n,1.5f+n*teilung*1.1f+Mathf.Max(0,fehl)*20);
  }
  Vector2 Achse(int i,Vector2 p){float rest=KarrenLang;var q=p;while(i>=0){var a=kn[i].p;float l=(q-a).magnitude;if(l>=rest)return Vector2.Lerp(q,a,rest/l);rest-=l;q=a;i=kn[i].vor;}var d=hinten-q;return d.sqrMagnitude>.0001f?q+d.normalized*rest:hinten;}
  bool Halt(int i){
   var k=kn[i];float weit=(k.p-ziel).sqrMagnitude;if(!tier||auftrag.ankunft.HasValue)return weit<.2f&&(!auftrag.ankunft.HasValue||Vector2.Dot(Richtung(W(k.winkel)),auftrag.ankunft.Value)>.96f);
   return weit<1.2f; // ob das Gespann hier wieder hinauskommt, klärt die Suche nach dem Rückweg unten
  }
  int Zurueck(int i,float weit){float l=0;while(kn[i].vor>=0&&l<weit){l+=(kn[i].p-kn[kn[i].vor].p).magnitude;i=kn[i].vor;}return i;}
  string ausweich="";int[] dreh=tier?new[]{0,1,-1,2,-2}:new[]{0,1,-1,2,-2,4,-4};int ende=-1;int schritte=0;float naechst=1e9f;Vector2 nahOrt=vorn;
  int hoechstens=auftrag.ankunft.HasValue?6000:20000;while(haufen.n>0&&schritte++<hoechstens){
   karrenArbeit+=4;if(KarrenVoll)yield return schritte;
   int i=haufen.Aus(out _);var k=kn[i];if(k.zu||best[S(k.p,k.winkel)]!=i)continue;k.zu=true;kn[i]=k;
   if(Halt(i)){ende=i;break;}
   if(KarrenKachelFehlt(k.p,4.5f,out _))foreach(int x in KarrenGelaende(k.p,4.5f))yield return x;
   float h=g.Hoehe(k.p);bool draussen=KarrenDraussen(k.p);
   foreach(int dr in dreh){
    if(KarrenVoll)yield return schritte;float a=W(k.winkel),b=W(k.winkel+dr),m=(a+b)*.5f;var q=k.p+Richtung(m)*(KSchritt*(Mathf.Abs(dr)==4?.99f:1));
    float rest=Rest(q);if(float.IsInfinity(rest))continue;int nw=M(k.winkel+dr);long key=S(q,nw);
    karrenArbeit+=draussen?20:KarrenAmRand(q)?5:0;float hang=(g.Hoehe(q)-h)/KSchritt,luft=KarrenLuft(q);var achse=Achse(i,q);
    // Räder und Kasten laufen hinter dem Händler: in Kurven zählt ihr Abstand zum Busch, nicht seiner.
    float neu=k.g+KSchritt*(1+KarrenHangkosten(hang)+Mathf.Max(KarrenBusch(q),.5f*KarrenBusch(achse))*KBusch+(luft<1.3f?(1.3f-luft)*1.5f:0)+Mathf.Abs(dr)*.05f+(Mathf.Abs(dr)==4?.5f:0));
    if(best.TryGetValue(key,out int da)&&kn[da].g<=neu+.0001f)continue;
    var mitte=k.p+Richtung((a+m)*.5f)*(KSchritt*.5f);if(!WagenFreierPunkt(q)||!WagenFreierPunkt(mitte))continue;
    float fehl=KarrenLage(q,achse,tier&&(tierNah||(q-hinten).sqrMagnitude>64));
    if(fehl>0){if(fehl>reserve&&(fehl>nahMax||(q-hinten).sqrMagnitude>nahWeit))continue;neu+=2+fehl*40;}
    if(!WagenDirekt(k.p,q))continue;
    kn.Add(new KarrenKnoten{p=q,winkel=nw,vor=i,g=neu});best[key]=kn.Count-1;haufen.Ein(kn.Count-1,neu+rest*eile);if(rest<naechst){naechst=rest;nahOrt=q;}
   }
  }
  // Kommt das Gespann vom Halt nicht vorwärts auf alle Straßen, die vom Markt wegführen, hält es am nächsten Platz, wo das geht.
  // Untersucht werden alle Stellungen, die es von der Anfahrt aus in höchstens 20 m Umkreis erreicht.
  if(tier&&ende>=0&&!auftrag.ankunft.HasValue){
   int vorher=Zurueck(ende,27);var tore=KarrenTore(ziel,kn[vorher].p,-Richtung(W(kn[vorher].winkel)));
   int offene=0;IEnumerable<int> Offene(Vector2 p,Vector2 achse){
    int n=0;foreach(var t in tore){foreach(int x in KarrenAusfahrtTeile(p,achse,t.p,t.d))yield return x;if(karrenAusfahrtGut)n++;}offene=n;
   }
   // Leute zählen beim Hinausfahren nicht mit, siehe KarrenAusfahrt.
   var alleLeute=auftrag.leute;auftrag.leute=new List<KarrenScheibe>();karrenLeute.Clear();
   foreach(int x in Offene(kn[ende].p,Achse(kn[ende].vor,kn[ende].p)))yield return x;int offen=offene;
   auftrag.leute=alleLeute;karrenLeute.Clear();karrenLeute.AddRange(alleLeute);
   if(offen<tore.Count){
    // Wer hier gerade geht, ist bei der Ankunft woanders; vor Menschen hält der fahrende Wagen ohnehin.
    int leuteZahl=karrenLeute.Count;auftrag.leute=new List<KarrenScheibe>();karrenLeute.Clear();
    int start=Zurueck(ende,23),erstes=kn.Count;var war=new HashSet<long>();var probe=new List<int>();var probiert=new HashSet<long>();
    long T(Vector2 p,int w,float fein,int grob)=>(((long)Mathf.FloorToInt(p.x*fein)&0xFFFFF)<<28)|(((long)Mathf.FloorToInt(p.y*fein)&0xFFFFF)<<8)|(uint)(w/grob);
    for(int i=start;i<kn.Count&&kn.Count-erstes<40000;i=i==start?erstes:i+1){
     var k=kn[i];
     for(int dr=-2;dr<=2;dr++){
      if(KarrenVoll)yield return i;
      var q=k.p+Richtung(W(k.winkel)+dr*.5f*teilung)*KSchritt;int w=M(k.winkel+dr);if((q-ziel).sqrMagnitude>529||war.Contains(T(q,w,5,1))||!WagenFreierPunkt(q)||KarrenLage(q,Achse(i,q),true)>reserve||!WagenDirekt(k.p,q))continue;
      war.Add(T(q,w,5,1));kn.Add(new KarrenKnoten{p=q,winkel=w,vor=i});
      if((q-ziel).sqrMagnitude<400&&KarrenLuft(q)>1.05f&&KarrenLeuteLuft(q)>1.2f&&probiert.Add(T(q,w,2,3)))probe.Add(kn.Count-1);
     }
    }
    int geprueft=0,erster=0;var merk=new Vector2Int(Mathf.RoundToInt(ziel.x/3),Mathf.RoundToInt(ziel.y/3));bool bekannt=karrenHalt.TryGetValue(merk,out var halt);
    // Den zuletzt gefundenen Halt dieses Marktes zuerst prüfen, das spart fast die ganze Suche.
    float Rang(int i){float d=(kn[i].p-ziel).magnitude;if(bekannt&&(kn[i].p-halt).sqrMagnitude<.5f)d=(kn[i].p-halt).magnitude-9;return d;}
    probe.Sort((a,b)=>Rang(a).CompareTo(Rang(b)));
    foreach(int i in probe){
     var q=kn[i].p;bool laden=false;if(g.shrines!=null)foreach(var o in g.shrines)if(o!=null&&(o.P-q).sqrMagnitude<2.9f)laden=true;if(laden)continue;
     geprueft++;if(geprueft>(offen>0?erster+200:2000))break;
     foreach(int x in Offene(q,Achse(kn[i].vor,q)))yield return x;int n=offene;if(n<=offen)continue;offen=n;ende=i;karrenHalt[merk]=q;if(erster==0)erster=geprueft;if(n==tore.Count)break;
    }
    ausweich=" | Rückweg "+(ende>=erstes?"ab "+kn[ende].p.ToString("F1"):"keiner")+" zu "+offen+" von "+tore.Count+" Straßen ("+string.Join(" ",tore.ConvertAll(t=>t.p.ToString("F1")))+"), "+leuteZahl+" Leute, "+geprueft+" von "+probe.Count+" geprüft";
   }
  }
  KarrenZustaende=schritte;KarrenBericht=ausweich+" | Raster "+ferne.Count+" in "+msRaster+" ms, Suche "+(uhr.ElapsedMilliseconds-msRaster)+" ms";if(ende<0){KarrenBericht=" | Zustände "+schritte+" Rest "+naechst.ToString("F1")+" bei "+nahOrt.ToString("F1");yield break;}
  var roh=new List<Vector2>();int erste=ende;for(int i=ende;i>=0;i=kn[i].vor){roh.Add(kn[i].p);erste=i;}auftrag.wende=-drehung[erste]*teilung;roh.Add(hinten);roh.Reverse();
  // Kleine Knicke des Richtungsrasters ausgleichen, ohne Freiraum aufzugeben.
  var glatt=new List<Vector2>(roh);
  Vector2 GAchse(List<Vector2> l,int i){float rest=KarrenLang;for(int j=i;j>0;j--){float d=(l[j]-l[j-1]).magnitude;if(d>=rest)return Vector2.Lerp(l[j],l[j-1],rest/d);rest-=d;}return l[0];}
  for(int n=0;n<8;n++)for(int i=3;i<glatt.Count-1;i++){
   if(KarrenVoll)yield return i;
   var alt=glatt[i];var neu=Vector2.Lerp(alt,(glatt[i-1]+glatt[i+1])*.5f,.5f);if((neu-alt).sqrMagnitude<.00001f)continue;
   glatt[i]=neu;if(!WagenFreierPunkt(neu)||KarrenBusch(neu)>KarrenBusch(alt)+.02f||KarrenLage(neu,GAchse(glatt,i),tier)>0)glatt[i]=alt;
  }
  bool gut=true;for(int i=2;i<glatt.Count&&gut;i++){gut=WagenDirekt(glatt[i-1],glatt[i]);if(KarrenVoll)yield return i;}
  if(!gut){glatt=roh;for(int i=2;i<glatt.Count;i++){if(!WagenDirekt(glatt[i-1],glatt[i]))yield break;if(KarrenVoll)yield return i;}}
  // Zwischenpunkte auf einer Kurve durch die Stützpunkte; gerade Stücke bleiben ein Stück.
  weg.Add(glatt[0]);weg.Add(glatt[1]);
  for(int i=2;i<glatt.Count;i++){
   if(KarrenVoll)yield return i;
   var p1=glatt[i-1];var p2=glatt[i];var p0=glatt[i-2];if(i==2)p0=p1+(p0-p1).normalized*(p2-p1).magnitude;var p3=i+1<glatt.Count?glatt[i+1]:p2+(p2-p1);
   var c=(p1+p2)*.5f+((p1-p0)-(p3-p2))*.0625f;if((c-(p1+p2)*.5f).sqrMagnitude>.000004f&&WagenDirekt(p1,c)&&WagenDirekt(c,p2))weg.Add(c);weg.Add(p2);
  }
  if(KarrenBuschMessen){float bm=0;var bo="";for(int i=2;i<weg.Count;i++){float bb=KarrenBusch(weg[i]);if(bb>0){bm+=(weg[i]-weg[i-1]).magnitude;if(bb>.8f)bo+=" "+weg[i].ToString("F1")+"="+bb.ToString("F1")+"/"+KarrenLuft(weg[i]).ToString("F1");}}KarrenBericht+=" | Busch "+bm.ToString("F1")+" m"+bo;}
  for(int i=weg.Count-2;i>=2;i--){var a=(weg[i]-weg[i-1]).normalized;var b=(weg[i+1]-weg[i]).normalized;if(Vector2.Dot(a,b)>.999995f&&(weg[i+1]-weg[i-1]).magnitude<6)weg.RemoveAt(i);}
  auftrag.gut=weg.Count<=2048;
 }
 // Ein Halteplatz, an dem das Gespann stehen und wieder wenden kann.
 // Am Stück kostet er bis zu einer Viertelsekunde. Rechnet der Aufrufer in Stücken und steht karrenWartet danach, ist der Ort nur ein Platzhalter.
 bool KarrenHaelt=>karrenGeteilt&&karrenWartet;
 Vector2 KarrenPlatz(Vector2 markt,Vector2 von,int ringe=22){
  if(KarrenKoerper==null)return WagenNahe(markt,von);
  KarrenRaumPruefen();platzListe.RemoveAll(x=>x.stand!=karrenStand||Mathf.Abs(k.zeit-x.zeit)>240);
  var q=karrenGeteilt?platzListe.Find(x=>x.markt==markt&&(x.von-von).sqrMagnitude<.0004f&&x.ringe==ringe&&x.tier==Markt.zugtier&&x.netz==karrenNetzplan):null;
  if(q==null){KarrenLeuteSammeln(null);q=new PlatzAuftrag{markt=markt,von=von,ringe=ringe,stand=karrenStand,tier=Markt.zugtier,netz=karrenNetzplan,zeit=k.zeit,leute=new List<KarrenScheibe>(karrenLeute)};q.lauf=PlatzSuche(q).GetEnumerator();if(karrenGeteilt)platzListe.Add(q);}
  if(karrenGeteilt&&!q.fertig){platzLauf=q;karrenWartet=true;return markt;}
  KarrenRechne(q,long.MaxValue);return q.platz;
 }
 IEnumerable<int> PlatzSuche(PlatzAuftrag auftrag){
  Vector2 markt=auftrag.markt,von=auftrag.von;int ringe=auftrag.ringe;bool tier=auftrag.tier;foreach(int x in KarrenGelaende(markt,ringe*.27f+4.5f))yield return x;float a=Mathf.Atan2(von.x-markt.x,von.y-markt.y),bester=float.PositiveInfinity;Vector2 platz=default;
  for(int i=0;i<=ringe;i++)for(int j=0;j<(i==0?1:20);j++){
   if(KarrenVoll)yield return i;float w=a+j*.3141593f,weite=.27f*i;var q=markt+new Vector2(Mathf.Sin(w),Mathf.Cos(w))*weite;if(weite*.35f>=bester)continue;
   float luft=KarrenLuft(q),leute=KarrenLeuteLuft(q);if(luft<1.05f||leute<1.2f||!WagenFreierPunkt(q))continue;
   // Auch Laden, Truhen und Aufträge am Markt bleiben zugänglich.
   float stelle=9;if(g.shrines!=null)foreach(var o in g.shrines)if(o!=null)stelle=Mathf.Min(stelle,(o.P-q).magnitude);if(stelle<1.7f)continue;
   float hang=Mathf.Max(Mathf.Abs(g.Hoehe(q+Vector2.right*.9f)-g.Hoehe(q-Vector2.right*.9f)),Mathf.Abs(g.Hoehe(q+Vector2.up*.9f)-g.Hoehe(q-Vector2.up*.9f)))/1.8f;
   int rund=0;for(int n=0;n<8;n++)if(KarrenLuft(q+Richtung(n*Mathf.PI/4)*1.35f)>=1.02f&&WagenFreierPunkt(q+Richtung(n*Mathf.PI/4)*1.35f))rund++;if(rund<2)continue;
   // Mit Zugtier zählt der Schwenk der ganzen Länge um die Achse: q ist dann der Ort der Achse beim Wenden.
   Vector2 richt=default;if(tier){int dreh=0;Vector2 beste=default;for(int n=0;n<16;n++){if(KarrenVoll)yield return n;var d=Richtung(n*Mathf.PI/8);if(KarrenStand(q,q-d*KarrenLang,true)<=.10f&&KarrenStand(q+d*.05f,q-d*KarrenLang,true)<=.16f){int frei=0;for(int j2=-3;j2<=3;j2++)if(KarrenStand(q-d*KarrenLang+Richtung((n+j2)*Mathf.PI/8)*KarrenLang,q-d*KarrenLang,true)<=.16f)frei++;if(frei>dreh){dreh=frei;beste=d;}}}if(dreh<3)continue;rund+=dreh-7;richt=beste;}
   float wert=weite*.35f+(1.45f-luft)*2+hang*6+KarrenBusch(q)*2f+(8-rund)*.2f;if(wert<bester&&tier){
    var alle=auftrag.leute;auftrag.leute=new List<KarrenScheibe>();karrenLeute.Clear();
    foreach(int x in KarrenAusfahrtTeile(q,q-richt*KarrenLang,null,default))yield return x;bool hinaus=karrenAusfahrtGut;
    if(!hinaus){foreach(int x in KarrenAusfahrtTeile(q,q+richt*KarrenLang,null,default))yield return x;hinaus=karrenAusfahrtGut;}
    auftrag.leute=alle;karrenLeute.Clear();karrenLeute.AddRange(alle);if(!hinaus)wert+=2.5f;
   }
   if(wert<bester){bester=wert;platz=q;}
  }
  auftrag.platz=float.IsInfinity(bester)?WagenNahe(markt,von):platz;
 }
 // Wo es vom Markt weggeht: die eigene Anfahrt und die Wege des Handelsnetzes, jeweils rund 27 m vor dem Markt.
 List<(Vector2 p,Vector2 d)> KarrenTore(Vector2 markt,Vector2 anfahrt,Vector2 hinaus){
  var l=new List<(Vector2 p,Vector2 d)>{(anfahrt,hinaus)};
  foreach(var e in karrenNetz.Values){
   var w=e.weg;if(w==null||w.Count<3)continue;bool vorne=(w[1]-markt).sqrMagnitude<64;if(!vorne&&(w[w.Count-1]-markt).sqrMagnitude>64)continue;
   for(int n=1;n<w.Count;n++){
    var a=w[vorne?n-1:w.Count-n];var b=w[vorne?n:w.Count-1-n];if((b-markt).sqrMagnitude<729)continue;
    float da=(a-markt).magnitude,db=(b-markt).magnitude;var q=db-da>.01f&&da<27?Vector2.Lerp(a,b,(27-da)/(db-da)):b;var d=(b-a).normalized;
    if(d.sqrMagnitude>.5f&&!l.Exists(t=>(t.p-q).sqrMagnitude<49))l.Add((q,d));break;
   }
  }
  return l;
 }
 // Kommt das Gespann von diesem Stand mindestens 12 m weit weg (oder zu ort, in Fahrtrichtung richt),
 // ohne rückwärts zu fahren und ohne anzustoßen? Leute zählen nicht mit: Bis zur Abfahrt stehen sie woanders.
 // Erlaubt sind dieselben Bögen wie bei der Fahrt und das Drehen auf der Stelle, soweit es dort frei ist.
 bool KarrenAusfahrt(Vector2 vorn,Vector2 hinten,Vector2? ort=null,Vector2 richt=default){
  if(karrenLeute.Count==0)return KarrenAusfahrtFrei(vorn,hinten,ort,richt);
  var leute=karrenLeute.ToArray();karrenLeute.Clear();try{return KarrenAusfahrtFrei(vorn,hinten,ort,richt);}finally{karrenLeute.AddRange(leute);}
 }
 bool KarrenAusfahrtFrei(Vector2 vorn,Vector2 hinten,Vector2? ort,Vector2 richt){foreach(int _ in KarrenAusfahrtTeile(vorn,hinten,ort,richt)){}return karrenAusfahrtGut;}
 bool karrenAusfahrtGut; // Ergebnis der letzten Ausfahrtsuche, gilt nach ihrem letzten Stück
 IEnumerable<int> KarrenAusfahrtTeile(Vector2 vorn,Vector2 hinten,Vector2? ort,Vector2 richt){
  karrenAusfahrtGut=false;const float teilung=2*Mathf.PI/KRichtungen,reserve=.16f;if(KarrenStand(vorn,hinten,true)>reserve)yield break;
  float w0=Winkel(vorn-hinten);var kn=new List<KarrenKnoten>(256);var war=new HashSet<long>();var haufen=new KarrenHaufen();int M(int i)=>((i%KRichtungen)+KRichtungen)%KRichtungen;
  void Ein(Vector2 p,int w,int vor,float weg){w=M(w);long s=(((long)Mathf.FloorToInt(p.x*3)&0xFFFFF)<<28)|(((long)Mathf.FloorToInt(p.y*3)&0xFFFFF)<<8)|(uint)w;if(!war.Add(s))return;kn.Add(new KarrenKnoten{p=p,winkel=w,vor=vor,g=weg});haufen.Ein(kn.Count-1,weg*.4f+(ort.HasValue?(p-ort.Value).magnitude:-(p-vorn).magnitude));}
  Ein(vorn,0,-1,0);
  if(1.12f<=KarrenLuft(hinten))foreach(int seite in new[]{1,-1})for(int n=1;n<=KRichtungen/2;n++){if(KarrenVoll)yield return n;var p=hinten+Richtung(w0+seite*n*teilung)*KarrenLang;if(KarrenStand(p,hinten,true)>reserve)break;if(n%3==0)Ein(p,seite*n,-1,n*teilung);}
  Vector2 Achse(int i,Vector2 p){float rest=KarrenLang;var q=p;while(i>=0){var a=kn[i].p;float l=(q-a).magnitude;if(l>=rest)return Vector2.Lerp(q,a,rest/l);rest-=l;q=a;i=kn[i].vor;}var d=hinten-q;return d.sqrMagnitude>.0001f?q+d.normalized*rest:hinten;}
  for(int n=0;haufen.n>0&&n<(ort.HasValue?900:500);n++){
   int i=haufen.Aus(out _);var k=kn[i];if(ort.HasValue?(k.p-ort.Value).sqrMagnitude<4&&Vector2.Dot(Richtung(w0+k.winkel*teilung),richt)>.5f:(k.p-vorn).sqrMagnitude>144){karrenAusfahrtGut=true;yield break;}
   karrenArbeit+=4;for(int dr=-2;dr<=2;dr++){if(KarrenVoll)yield return n;var q=k.p+Richtung(w0+(k.winkel+dr*.5f)*teilung)*KSchritt;if(!KarrenFrei(q)||KarrenLage(q,Achse(i,q),true)>reserve)continue;Ein(q,k.winkel+dr,i,k.g+KSchritt);}
  }
 }
 // Achse hinter dem Haltepunkt: nahe der gewünschten Richtung, aber frei.
 Vector2 KarrenHinten(Vector2 vorn,Vector2 richtung){
  if(richtung.sqrMagnitude<.001f)richtung=Vector2.up;var wunsch=vorn-richtung.normalized*KarrenLang;if(KarrenKoerper==null)return wunsch;
  KarrenRaumPruefen();KarrenLeuteSammeln(null);float a=Winkel(richtung);
  for(int i=0;i<24;i++){var h=vorn-Richtung(a+(i%2==0?1:-1)*((i+1)/2)*Mathf.PI/12)*KarrenLang;if(WagenFreierPunkt(h)&&WagenDirekt(h,vorn)&&KarrenLage(vorn,h,false)<=0)return h;}
  return wunsch;
 }
 // Alte Spielstände: steht der Wagen in einem Gegenstand, bekommt er beim Laden einen freien Platz oder Weg.
 public void KarrenNachLaden(){
  if(!g.Bruch||KarrenKoerper==null||probe)return;var m=Markt;KarrenRaumPruefen();KarrenLeuteSammeln(null);
  if(m.routen.Count==0){
   if(m.ortGesetzt&&KarrenLage(m.letzterOrt,m.wagenGesetzt?m.letzterWagen:KarrenHinten(m.letzterOrt,Vector2.up),false)>.10f){m.ortGesetzt=m.wagenGesetzt=false;HaendlerStandort();HaendlerWagenStandort();}
  }else if(m.routen[0].KarrenBergung<=0&&m.routen[0].UeberfallPhase!=2)WagenUmweg(m.routen[0]);
 }

 // ------------------------------------------------ Weglänge und Ort in einem Griff
 List<Vector2> karrenMassWeg;int karrenMassZahl;Vector2 karrenMassA,karrenMassB;float[] karrenMass=new float[0];
 void KarrenMessen(List<Vector2> w){
  if(ReferenceEquals(w,karrenMassWeg)&&w.Count==karrenMassZahl&&w[0]==karrenMassA&&w[w.Count-1]==karrenMassB)return;
  if(karrenMass.Length<w.Count)karrenMass=new float[Mathf.Max(256,w.Count*2)];karrenMass[0]=0;for(int i=1;i<w.Count;i++)karrenMass[i]=karrenMass[i-1]+Vector2.Distance(w[i-1],w[i]);
  karrenMassWeg=w;karrenMassZahl=w.Count;karrenMassA=w[0];karrenMassB=w[w.Count-1];
 }
 Vector2 KarrenBei(List<Vector2> w,float fortschritt){
  KarrenMessen(w);float d=Mathf.Clamp01(fortschritt)*Mathf.Max(.001f,karrenMass[w.Count-1]);int lo=1,hi=w.Count-1;
  while(lo<hi){int m=(lo+hi)>>1;if(karrenMass[m]>=d)hi=m;else lo=m+1;}
  return Vector2.Lerp(w[lo-1],w[lo],(d-karrenMass[lo-1])/Mathf.Max(.001f,karrenMass[lo]-karrenMass[lo-1]));
 }

 // ------------------------------------------------ Begegnungen
 // Umriss des fahrenden oder stehenden Gespanns für alle, die zu Fuß unterwegs sind.
 bool KarrenUmriss(out Vector2 achse,out Vector2 vor,out float vorn,out Vector2 zieher){
  achse=vor=zieher=default;vorn=0;if(!g.Bruch||s.markt==null)return false;var m=s.markt;var r=m.routen.Count>0?m.routen[0]:null;Vector2 pos;
  if(r!=null&&r.Weg!=null&&r.Weg.Count>1)KarrenStellung(r,out achse,out pos);
  else if(m.ortGesetzt&&m.wagenGesetzt){pos=m.letzterOrt;achse=m.letzterWagen;}else return false;
  vor=(pos-achse).normalized;if(vor.sqrMagnitude<.5f)return false;vorn=r!=null&&m.zugtier?4.1f:2.05f;zieher=pos+vor*.45f;return true;
 }
 // Achse und Deichselpunkt, wie sie zu sehen sind: auch mitten in einer Wende auf der Stelle.
 public void KarrenStellung(Handelsroute r,out Vector2 achse,out Vector2 pos){
  pos=Handelsposition(r);achse=HandelspositionBei(r,Mathf.Max(0,r.Fortschritt-KarrenLang/HandelswegLaenge(r)));
  if(r.Wende!=0){var d=pos-achse;pos=achse+Richtung(Winkel(d)+r.Wende)*d.magnitude;}
 }
 // Dreht den stehenden Wagen um seine Achse. Ein Mensch im Drehkreis hält die Wende auf.
 bool KarrenWendet(Handelsroute r,float dt){
  if(r.Wende==0)return false;r.Tempo=Mathf.Max(0,r.Tempo-3*dt);if(r.Angehalten)return true;
  float neu=Mathf.MoveTowards(r.Wende,0,.5f*dt);var a=HandelspositionBei(r,0);float w=Winkel(Handelsposition(r)-a)+neu-Mathf.Sign(r.Wende)*.25f;float lang=(Markt.zugtier?4.1f:2.05f);bool frei=true;
  void Pruefe(Vector2 q){for(float x=.5f;x<=lang&&frei;x+=.35f)if((a+Richtung(w)*x-q).sqrMagnitude<.36f)frei=false;}
  if(!probe&&!Reitet&&!FaehrtMit&&p.hp>0)Pruefe(p.ort);foreach(var x in dorfIds)if(x!=VesperPerson&&frei){var o=PersonSicht?.Invoke(x)??DorfOrt(x);if(o.HasValue)Pruefe(o.Value);if(!frei)KarrenHaltGrund="Wende "+x;}
  for(int i=0;i<KettenRegel.Anzahl&&frei;i++)if(KetteSteht(i,out var kette,out var ort)){Pruefe(ort);if(!frei)KarrenHaltGrund="Wende "+kette;}
  r.PersonHalt=frei?0:r.PersonHalt+dt;if(frei||r.PersonHalt>20)r.Wende=neu;geaendert=true;return true;
 }
 // Sichtbare Arbeiter der Dorfketten; Nummer 4 führt schon das Dorf (siehe KetteImWeg).
 bool KetteSteht(int i,out string id,out Vector2 ort){
  id=null;ort=default;if(Dorfkette==null||i==4||KetteFehlt(i))return false;var a=dkette.leute[i];if(KetteDrinnen(a))return false;id=a.id;ort=a.Ort;return true;
 }
 // Tiefe eines Menschen (Radius) im Umriss; positiv heißt Überschneidung.
 internal float KarrenTiefe(Vector2 q,float radius){
  if(!KarrenUmriss(out var a,out var v,out float vorn,out _))return -9;var d=q-a;float y=Vector2.Dot(d,v),x=Mathf.Abs(d.x*v.y-d.y*v.x);
  float breit=y>.95f?(vorn>3?.80f:.62f):.96f;float dx=x-breit,dy=y>0?y-vorn:-.95f-y;
  float tief=radius-(dx>0||dy>0?new Vector2(Mathf.Max(0,dx),Mathf.Max(0,dy)).magnitude:Mathf.Max(dx,dy));
  // Mit Zugtier geht der Händler rechts neben der Deichsel.
  if(s.markt.routen.Count>0&&s.markt.zugtier){var mann=KarrenBegleiter(a,v);tief=Mathf.Max(tief,.25f+radius-(q-mann).magnitude);}
  return tief;
 }
 // Mit Zugtier geht der Händler rechts neben dem Kopf des Wagens. Wo dort kein Platz ist, lässt er sich
 // rechtzeitig hinter den Wagen zurückfallen und kommt danach wieder nach vorn. 0: vorn, 1: dahinter.
 readonly List<Vector2> pfostenNah=new List<Vector2>();float karrenBegleit;Handelsroute karrenBegleitet;
 public Vector2 KarrenBegleiter(Vector2 achse,Vector2 vor){
  var rechts=new Vector2(vor.y,-vor.x);float s=karrenBegleit*4.35f;return s<3.1f?achse+vor*(KarrenLang-s)+rechts*1.2f:achse+vor*(KarrenLang-3.1f)+rechts*(1.2f-(s-3.1f)*.96f);
 }
 public void KarrenBegleiten(Handelsroute r,float dt){
  float lang=HandelswegLaenge(r);bool Frei(float von,float bis){for(float d=von;d<=bis;d+=.4f){
    var a=HandelspositionBei(r,Mathf.Clamp01(r.Fortschritt+(d-.3f)/lang));var b=HandelspositionBei(r,Mathf.Clamp01(r.Fortschritt+(d+.3f)/lang));var t=(b-a).normalized;var q=(a+b)*.5f+new Vector2(t.y,-t.x)*1.2f;
    if(KarrenKoerper!=null&&KarrenLuft(q)<.30f||!g.Frei(q,.30f,Offen))return false;foreach(var x in pfostenNah)if((x-q).sqrMagnitude<.25f)return false;}return true;}
  pfostenNah.Clear();KarrenPfosten?.Invoke(q=>{if((q-Handelsposition(r)).sqrMagnitude<144)pfostenNah.Add(q);});
  bool erst=!ReferenceEquals(r,karrenBegleitet);karrenBegleitet=r;float vorn=1.5f+r.Tempo*3.3f;
  float ziel=karrenBegleit>.02f?(Frei(-2.9f,vorn+2)?0:1):Frei(-.3f,vorn)?0:1;
  karrenBegleit=erst?(Frei(-.3f,.6f)?0:1):Mathf.MoveTowards(karrenBegleit,ziel,dt*.36f);
 }
 // true: der Schritt führt in den Wagen hinein. Herausgehen bleibt immer erlaubt.
 public bool KarrenVorFuss(Vector2 von,Vector2 nach,float radius=.30f){float neu=KarrenTiefe(nach,radius);return neu>0&&neu>KarrenTiefe(von,radius);}
 // Steht jemand auf den nächsten Metern der Spur? Neben dem Wagen Stehende zählen nicht.
 bool KarrenJemandVoraus(Handelsroute r,out string wer,out Vector2 ort){
  wer=null;ort=default;if(r.Weg==null||r.Weg.Count<2)return false;float lang=HandelswegLaenge(r);float vorn=(Markt.zugtier?2.8f:.75f),weit=vorn+.55f+r.Tempo*.55f;string id=null;Vector2 o=default;
  bool Trifft(Vector2 q,float radius){
   if((q-Handelsposition(r)).sqrMagnitude>25)return false;
   if(KarrenTiefe(q,radius)>.02f&&KarrenHinterAchse(r,q))return false;
   for(float d=0;d<=weit;d+=.25f){var a=HandelspositionBei(r,Mathf.Min(1,r.Fortschritt+(d-.1f)/lang));float grenze=(d<.3f?.55f:.99f)+radius;if((q-a).sqrMagnitude<grenze*grenze&&Vector2.Dot(q-Handelsposition(r),HandelspositionBei(r,Mathf.Min(1,r.Fortschritt+.6f/lang))-Handelsposition(r))>0)return true;}
   return false;
  }
  if(!probe&&!Reitet&&!FaehrtMit&&p.hp>0&&Trifft(p.ort,.33f)){wer="spieler";ort=p.ort;return true;}
  foreach(var x in dorfIds){if(x==VesperPerson)continue;var q=PersonSicht?.Invoke(x)??DorfOrt(x);if(q.HasValue&&Trifft(q.Value,.28f)){id=x;o=q.Value;break;}}
  for(int i=0;i<KettenRegel.Anzahl&&id==null;i++)if(KetteSteht(i,out var kette,out var q)&&Trifft(q,.28f)){id=kette;o=q;}
  if(id==null&&BedarfBewohnerVorhanden()&&Trifft(BedarfBewohnerOrt(),.28f)){id="nachbar";o=BedarfBewohnerOrt();}
  if(id==null&&BoteSichtbar&&Trifft(Bote.ort,.28f)){id="bote";o=Bote.ort;}
  wer=id;ort=o;return id!=null;
 }
 bool KarrenHinterAchse(Handelsroute r,Vector2 q){var pos=Handelsposition(r);var a=HandelspositionBei(r,Mathf.Max(0,r.Fortschritt-KarrenLang/HandelswegLaenge(r)));return Vector2.Dot(q-a,pos-a)<.95f*KarrenLang;}
 // Setzt die Talfauna, solange ein kleines Tier vor den Rädern sitzt; der Wagen wartet kurz, bis es fort ist.
 public bool KarrenTierImWeg;float karrenTierZeit;
 float karrenRuf;public string KarrenHaltGrund{get;private set;}
 // Anhalten, rufen, dann außen herum. Niemand wird durchfahren.
 bool KarrenBegegnung(Handelsroute r,float dt){
  if(!r.Angehalten&&KarrenTierImWeg&&karrenTierZeit<5){karrenTierZeit+=dt;KarrenHaltGrund="Tier";return true;}
  if(!KarrenTierImWeg)karrenTierZeit=Mathf.Max(0,karrenTierZeit-dt);
  if(r.Angehalten||!KarrenJemandVoraus(r,out var wer,out var ort)){if(bogenOrt.HasValue)BogenEnde();r.PersonHalt=Mathf.Max(0,r.PersonHalt-dt*2);return false;}
  r.PersonHalt+=dt;karrenRuf-=dt;KarrenHaltGrund=wer+" "+ort.ToString("F1");
  if(r.PersonHalt>.8f&&karrenRuf<=0){karrenRuf=1.5f;DorfRufen("haendler","platz");dorfRechnet=false;dorfTaktLetzt=null;KarrenPlatzMachen(r,wer,ort);dorfRechnet=false;}
  // Nach 6 s und dann alle 5 s einen Bogen suchen. Bewohner, die nach 40 s noch immer nicht weg können, halten die Lieferung nicht auf.
  if(r.PersonHalt>=6&&r.Tempo<.05f&&(int)((r.PersonHalt-dt-6)/5)!=(int)((r.PersonHalt-6)/5)&&!bogenOrt.HasValue){BogenEnde();bogenOrt=ort;}
  if(bogenOrt.HasValue){if((bogenOrt.Value-ort).sqrMagnitude>.36f)BogenEnde();else{float h=r.PersonHalt;if(BogenRechnen(r,dt))h=Mathf.Max(2,h-4);r.PersonHalt=h;}}
  return wer=="spieler"||r.PersonHalt<40;
 }
 void KarrenPlatzMachen(Handelsroute r,string wer,Vector2 ort){
  if(wer=="spieler"||wer=="bote"||wer=="nachbar"||Dorf==null)return;DorfPerson a=null;foreach(var x in Dorf.leute)if(x.id==wer)a=x;if(a==null||a.stufe==1&&a.stillstand<1.5f)return;
  float lang=HandelswegLaenge(r);var t=HandelspositionBei(r,Mathf.Min(1,r.Fortschritt+2/lang))-Handelsposition(r);if(t.sqrMagnitude<.01f)return;t.Normalize();var quer=new Vector2(t.y,-t.x);if(Vector2.Dot(ort-Handelsposition(r),quer)<0)quer=-quer;
  for(int i=0;i<8;i++){var q=ort+quer*((i%2==0?1:-1)*(1.5f+.4f*(i/2)));if(!BotPunkt(q)||DorfBesetzt(q,.6f,wer))continue;bool frei=true;for(float d=-1.5f;d<5&&frei;d+=.4f)if((HandelspositionBei(r,Mathf.Clamp01(r.Fortschritt+d/lang))-q).sqrMagnitude<1.7f)frei=false;if(!frei)continue;
   if(DorfGehe(a,ort,q,Dorfzweck.Ausweichen,"","Macht dem Wagen Platz"))return;}
 }
}
}
