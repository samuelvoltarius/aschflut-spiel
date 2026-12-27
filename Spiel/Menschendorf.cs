using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Drehbuch der drei Musterpersonen für den HDRP-Dorfplatz (20 s, 30 Bilder/s). Orte und Wasserstand nach Absprache mit der Session grafik.
// Die Person läuft den Weg wirklich ab, damit Schrittlänge, Stoff und Haar zum Tempo passen. Ausgegeben wird sie in den Koordinaten des Platzes, Boden = 0.
public partial class Ablauf {
 sealed class Dorfrolle {public Vector2 start,blick;public float schreck,ruf,flucht,tempo;public Vector2[] weg;public Vector3 partner;public Func<float,int> rede;public float bemerkt=99,ruf2=99;public int halt=-1;public float haltBis,gischtAb=99,gischtBis;public Vector2 haltBlick,endBlick;public Vector3 spaeter=new Vector3(9,.2f,-9);}
 static Dorfrolle MenschRolle(string wer){
  Vector2 P(float x,float z)=>new Vector2(x,z);
  // Die Heldin läuft links am Haus und an zwei Büschen (-5.9/-6.6 und -6/.8) vorbei, hält an der Ecke und ruft die anderen; Mann und Alte steigen auf die Veranda.
  if(wer=="heldin")return new Dorfrolle{start=P(-3.55f,-10.6f),blick=P(.95f,.30f),bemerkt=3.1f,schreck=5.2f,ruf=6.1f,flucht=7.7f,tempo=3.5f,partner=new Vector3(-1.05f,1.6f,-10.9f),rede=t=>t<2.3f?1:2,weg=new[]{P(-6.6f,-8.2f),P(-7.25f,-6.2f),P(-7.45f,-3.5f),P(-7.45f,2.5f),P(-7.7f,8f)},halt=1,haltBis=13.2f,haltBlick=P(1,.10f),ruf2=11.2f,endBlick=P(-.1f,1)};
  if(wer=="alte")return new Dorfrolle{start=P(-2.10f,-8.9f),blick=P(-.15f,-.99f),bemerkt=5.0f,schreck=6.5f,ruf=99,flucht=7.55f,tempo=2.05f,partner=new Vector3(-1.05f,1.6f,-10.9f),rede=t=>2,weg=new[]{P(-.2f,-7.5f),P(.25f,-6.5f),P(.25f,-5.0f),P(-.55f,-4.35f)},endBlick=P(.10f,-1),spaeter=new Vector3(1.5f,-.1f,-12)};
  return new Dorfrolle{start=P(-1.05f,-10.9f),blick=P(-.87f,.49f),bemerkt=4.4f,schreck=5.8f,ruf=6.9f,flucht=8.1f,tempo=3.2f,partner=new Vector3(-3.55f,1.6f,-10.6f),rede=t=>t<2.6f?2:1,weg=new[]{P(.9f,-8.4f),P(1.35f,-6.6f),P(1.35f,-5.0f),P(.95f,-4.35f)},gischtAb=8.2f,gischtBis=10.3f,ruf2=13.6f,endBlick=P(-.35f,-1),spaeter=new Vector3(-.5f,-.1f,-12)};
 }
 // Treppe und Dielen der Veranda, am Netz „haus“ gemessen (Meter, Weltmaß des Platzes).
 static float Hausboden(float x,float z){
  if(z>-5.22f&&z<-3.1f&&Abs(x)<4.9f)return .59f;if(x<-.35f||x>2.2f||z<=-6.45f||z>=-3)return 0;return z<-6.05f?.085f:z<-5.75f?.24f:.41f;
 }
 static readonly float[] dorfT={0,4,6,8,11,15,18,99},dorfH={-1.15f,-.35f,0,.18f,.42f,.70f,.80f,.80f};
 static float Dorfpegel(float t){int i=0;while(i<6&&t>dorfT[i+1])i++;return Lerp(dorfH[i],dorfH[i+1],(t-dorfT[i])/(dorfT[i+1]-dorfT[i]));}
 // Gelände des Dorfplatzes als Raster (x;z;y in Metern, Session grafik), Pfad über --hoehen. Ohne Datei bleibt der Hof eben.
 static Dictionary<Vector2Int,float> dorfHoehen;
 static float Dorfboden(Vector2 p){
  if(dorfHoehen==null){dorfHoehen=new Dictionary<Vector2Int,float>();string pfad=Arg("--hoehen","");if(File.Exists(pfad))foreach(var z in File.ReadAllLines(pfad)){var t=z.Split(';');if(t.Length==3&&float.TryParse(t[0],NumberStyles.Float,CultureInfo.InvariantCulture,out float x)&&float.TryParse(t[1],NumberStyles.Float,CultureInfo.InvariantCulture,out float q)&&float.TryParse(t[2],NumberStyles.Float,CultureInfo.InvariantCulture,out float y))dorfHoehen[new Vector2Int(RoundToInt(x),RoundToInt(q))]=y;}Log("MENSCH | Geländeraster "+dorfHoehen.Count+" Punkte");}
  int a=FloorToInt(p.x),b=FloorToInt(p.y);float H(int i,int k)=>dorfHoehen.TryGetValue(new Vector2Int(i,k),out float h)?h:0;return Lerp(Lerp(H(a,b),H(a+1,b),p.x-a),Lerp(H(a,b+1),H(a+1,b+1),p.x-a),p.y-b);
 }
 IEnumerator MenschDorf(Fahrt f,string wer,bool eigen,Gestalt g,Action<float,string> person,Action<Vector2,float> stelle,Skelett rig){
  var l=rig.leben;if(l==null)yield break;var de=CultureInfo.InvariantCulture;var R=MenschRolle(wer);const float takt=1/30f;
  // Möglichst ebene Strecke im Spiel suchen. Nur die Bewegung zählt, die Umgebung wird nicht ausgegeben.
  Vector2 basis=default;float best=float.MaxValue;var strecke=new List<Vector2>{R.start};strecke.AddRange(R.weg);
  for(int i=0;i<2200;i++){
   float r=4+1.6f*Sqrt(i),w=i*2.39996f;var b=f.g.altar.P+Fahrt.Richtung(w)*r;float lo=99999,hi=-99999,eng=0;
   for(int k=0;k<strecke.Count-1;k++)for(int j=0;j<6;j++){var p=Vector2.Lerp(strecke[k],strecke[k+1],j/6f);var o=b+new Vector2(p.x,-p.y);float h=f.g.Hoehe(o);lo=Min(lo,h);hi=Max(hi,h);if(!f.g.Frei(o,.4f,f.Offen))eng+=.12f;}
   float wert=hi-lo+eng+r*.002f;if(wert<best){best=wert;basis=b;}
  }
  Vector2 Ort(Vector2 p)=>basis+new Vector2(p.x,-p.y);float Kurs(Vector2 d)=>Fahrt.Winkel(new Vector2(d.x,-d.y));Vector3 Welt(Vector3 p)=>f.g.Szene(Ort(new Vector2(p.x,p.z)))+Vector3.up*p.y;
  Log($"MENSCH | {wer} | Dorfablauf | Unebenheit und Enge {best.ToString("F2",de)}");
  var ort=R.start;float kurs=Kurs(R.blick),tempo=0,dreh=0;stelle(Ort(ort),kurs);l.gefahr=null;l.flucht=l.wasser=0;l.partner=Welt(R.partner);l.rede=R.rede(0);
  if(eigen){f.p.tempo=0;f.p.langsam=true;stabInHand=true;held.pflege.automatik=false;held.schaden.reaktion=false;}
  for(int i=0;i<150;i++){person(takt,"idle");if(i>140)yield return null;if(eigen&&i%10==0)Log("MENSCH | Vorlauf "+i+" | "+(RockFehler(held,out var z)??"gut")+" | "+z);}
  // Beim Versetzen kann das ausgestellte Bein eine Schleppenbahn einklemmen, dann steht der Rock seitlich offen: neu einschwingen, bis beide außen hängen.
  if(eigen)for(int v=0;v<6;v++){
   var was=RockFehler(held,out var zahlen);bool offen=was!=null;Log("MENSCH | heldin | Rock "+zahlen+(offen?" | "+was+", neu eingeschwungen":""));
   if(!offen)break;if(v==5){Log("ABWEICHUNG | MENSCH | heldin | Rock bleibt seitlich offen");break;}held.gewebe.Reset();for(int i=0;i<75+v*17;i++){person(takt,"idle");if(i%30==0)yield return null;}
  }
  l=rig.leben;l.partner=Welt(R.partner);l.hut=false;var fels=f.g.Szene(basis);if(!eigen)l.tritt=o=>Hausboden(o.x-fels.x,o.z-fels.z);
  var alle=new List<Renderer>();var hier=rig.Kopf;foreach(var x in FindObjectsByType<Renderer>(FindObjectsSortMode.None))if(x.enabled&&x.gameObject.activeInHierarchy&&!(x.GetComponent<MeshFilter>()?.sharedMesh?.name.StartsWith("Welt")??false)&&(g!=null&&x.transform.IsChildOf(g.ort)||eigen&&x.transform.IsChildOf(held.ort)||x.bounds.size.magnitude<3.2f&&(x.bounds.center-hier).magnitude<1.6f&&!x.isPartOfStaticBatch&&!(x.sharedMaterial&&x.sharedMaterial.name.StartsWith("Welt"))))alle.Add(x); // keine Laternen aus der Umgebung
  int Marke(Mesh z){int q=17;var p=z.vertices;for(int i=0;i<p.Length;i+=7)q=unchecked(q*31+p[i].GetHashCode());return q;}Mesh Von(Renderer x)=>x is SkinnedMeshRenderer y?y.sharedMesh:x.TryGetComponent<MeshFilter>(out var z)?z.sharedMesh:null;
  var vorher=new Dictionary<Mesh,int>();foreach(var x in alle){var z=Von(x);if(z&&z.isReadable)vorher[z]=Marke(z);}for(int i=0;i<6;i++){person(takt,"idle");yield return null;}
  var frisur=eigen?held.haar:null;string ziel=Path.Combine(report,"dorf",wer);
  using(var aus=new Menschenausfuhr(ziel,g!=null?g.ort:held.ort,alle,z=>vorher.TryGetValue(z,out int q)&&q!=Marke(z),takt,frisur!=null?()=>frisur.Rahmen:(Func<Matrix4x4>)null)){
   int n=RoundToInt(float.Parse(Arg("--dauer","20"),de)/takt),punkt=0;bool erschrak=false,oben=false;var nullpunkt=f.g.Szene(basis);string spur="t;x;z;tempo;tiefe;angst;hub\n";var muskel=new Muskelspiel();var kraft=new System.Text.StringBuilder("t;"+string.Join(";",Muskelspiel.Namen)+"\n");
   for(int i=0;i<n;i++){
    float s=i*takt;if(rig.leben!=null&&rig.leben!=l){Log($"ABWEICHUNG | MENSCH | {wer} | neue Regung bei {s.ToString("F2",de)} s");l=rig.leben;l.partner=Welt(R.partner);}
    l.wasser=Max(0,Dorfpegel(s)-Dorfboden(ort)-l.Tritthub);var gefahr=Welt(new Vector3(9,.2f,-9));
    // Vor dem Schreck: ein Blick zum Wasser, zurück zu den anderen, dann bleibt der Blick dort hängen.
    if(!erschrak&&s>=R.bemerkt){
     float seit=s-R.bemerkt;bool hin=seit<.9f||seit>1.35f;var am=Welt(wer=="nachbar"?new Vector3(-2.7f,0,-10.6f):new Vector3(ort.x+(wer=="alte"?1.2f:4.5f),-.2f,ort.y-(wer=="alte"?3.5f:.6f)));l.partner=hin?am:Welt(R.partner);
     if(i==CeilToInt(R.bemerkt/takt)||i==CeilToInt((R.bemerkt+1.4f)/takt))l.Verlagern(1.4f);
    }
    if(!erschrak&&s>=R.schreck){erschrak=true;l.partner=null;l.Erschrick(gefahr,wer=="alte"?.85f:1);}
    l.rede=s<R.schreck?s>R.bemerkt?0:R.rede(s):s>R.ruf&&s<R.ruf+1.6f?3:0;bool wartet=R.halt>=0&&punkt>R.halt&&s<R.haltBis,rennt=s>R.flucht&&!wartet;if(s>R.ruf2&&s<R.ruf2+1.7f)l.rede=3;l.gischt=s>R.gischtAb&&s<R.gischtBis?1:0;
    var d=R.weg[Min(punkt,R.weg.Length-1)]-ort;while(rennt&&punkt<R.weg.Length-1&&d.magnitude<(!eigen&&punkt>0?.45f:1.3f))d=R.weg[++punkt]-ort;
    // Erst zum Feuer, dann halb zur Gefahr im Osten, dann in Laufrichtung.
    if(!oben&&rennt&&punkt==R.weg.Length-1&&d.magnitude<.35f){oben=true;l.gefahr=Welt(R.spaeter);}l.flucht=rennt&&!oben?1:0;
    float soll=oben?Kurs(R.endBlick):wartet?Kurs(R.haltBlick):s<R.schreck+.3f?Kurs(R.blick):!rennt?Kurs(R.blick.normalized*.5f+Vector2.right*.9f):Kurs(d);kurs=SmoothDampAngle(kurs*Rad2Deg,soll*Rad2Deg,ref dreh,rennt?.30f:wartet?.62f:.42f,rennt?300:wartet?130:170,takt)*Deg2Rad; // weich anlaufen, sonst reißt es den Rock auf
    float fertig=punkt==R.weg.Length-1?Clamp01((d.magnitude-.06f)/.9f):1,stufig=!eigen&&ort.y>-7.1f&&ort.y<-4.9f?(wer=="alte"?.95f:1.15f):99,v=rennt?Min(stufig,R.tempo*l.Wassertempo)*fertig:0;tempo=MoveTowards(tempo,v,takt*(v>tempo?5:wartet?2.4f:4));
    var lauf=Fahrt.Richtung(kurs);ort+=Vector2.Lerp(new Vector2(lauf.x,-lauf.y),d.normalized,oben?1:stufig<9?.75f:.35f).normalized*(tempo*takt);
    string gang=tempo>.15f||rennt&&fertig>.2f?(l.wasser<.30f&&tempo>1.7f?"run":"move"):"idle";
    if(eigen){f.p.tempo=gang=="idle"?0:Clamp(tempo/3.5f,.36f,1);f.p.langsam=gang!="run";f.p.schritt=gang=="run"?l.Laufzeit:l.Gangzeit;}
    // Der Stoff der Heldin rechnet Schwere und Strömung selbst (kleidung, a12b17e).
    if(eigen){held.gewebe.wasserHoehe=held.ort.position.y+l.wasser;held.gewebe.strom=l.wasser>.01f?new Vector3(-.85f,0,.085f):Vector3.zero;}
    stelle(Ort(ort),kurs);person(takt,gang);var boden=f.g.Szene(Ort(ort));
    aus.Bildschritt(Matrix4x4.Translate(new Vector3(-nullpunkt.x,-boden.y+l.Tritthub,-nullpunkt.z)),l.wasser,l.Angst);
    spur+=string.Format(de,"{0:F2};{1:F2};{2:F2};{3:F2};{4:F2};{5:F2};{6:F2}\n",s,ort.x,ort.y,tempo,l.wasser,l.Angst,l.Tritthub);muskel.Tick(rig,takt);kraft.Append(s.ToString("F2",de));foreach(float m in muskel.wert)kraft.Append(';').Append(m.ToString("F3",de));kraft.Append('\n');if(i%4==3)yield return null;
   }
   File.WriteAllText(Path.Combine(ziel,"spur.csv"),spur);File.WriteAllText(Path.Combine(ziel,"muskeln.csv"),kraft.ToString());
  }
  if(eigen){held.gewebe.wasserHoehe=-1000;held.gewebe.strom=Vector3.zero;}
  stabInHand=false;l.tritt=null;l.gischt=0;l.gefahr=null;l.flucht=l.wasser=0;l.rede=0;Log($"MENSCH | {wer} | Dorfablauf fertig | Ende {ort}");
 }
}
}
