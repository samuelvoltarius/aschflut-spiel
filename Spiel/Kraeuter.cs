using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Spielmaterial aus dem Glockenbruch: Waldsaum, Totholz und ein Farbsud-Auftrag.
// Alle Werte kommen aus Fahrt.Biotop; Arten nur über gültige Artenbuch-IDs.
[Serializable]public sealed class KraeuterRast {public int zelle,typ;public float bis;}
[Serializable]public sealed class KraeuterBeize {public int id,farbe,fund;}
// Optionales Profilfeld Chronik.kraeuter. Fehlt es in Altständen, bleibt der leere Stand.
[Serializable]public sealed class KraeuterStand {
 public const int Stoffe=3,MaxVorrat=99,MaxBiotop=18032,MaxRast=400,MaxBeizen=16,Zellen=52*52;
 public const float Ruhe=480f;
 // Beerensaft, Blattgrün, Porling
 public static readonly int[] Bedarf={6,2,2};
 public static readonly string[] Stoff={"Beerensaft","Blattgrün","Porling"};
 public int[] vorrat=new int[Stoffe],geliefert=new int[Stoffe];
 // 0 unbekannt, 1 angenommen (Teillieferungen), 2 Farbbeize ausgegeben (einmalig).
 public int auftrag,beizeFolge=1;
 public string biotop;
 public List<KraeuterRast> rast=new List<KraeuterRast>();
 public List<KraeuterBeize> beizen=new List<KraeuterBeize>();
 static int[] Feld(int[] q,int max){
  var r=new int[Stoffe];
  if(q!=null)for(int i=0;i<Stoffe&&i<q.Length;i++)r[i]=Clamp(q[i],0,max);
  return r;
 }
 // Repariert statt abzulehnen: ein fremder oder alter Eintrag macht das Profil nie ungültig.
 public static KraeuterStand Bereinige(KraeuterStand a,float jetzt){
  if(a==null)a=new KraeuterStand();
  if(!float.IsFinite(jetzt))jetzt=0;
  a.vorrat=Feld(a.vorrat,MaxVorrat);a.geliefert=Feld(a.geliefert,MaxVorrat);
  for(int i=0;i<Stoffe;i++)a.geliefert[i]=Min(a.geliefert[i],Bedarf[i]);
  a.auftrag=Clamp(a.auftrag,0,2);
  if(a.biotop!=null&&a.biotop.Length>MaxBiotop)a.biotop=null;
  if(a.rast==null)a.rast=new List<KraeuterRast>();
  a.rast.RemoveAll(r=>r==null||r.zelle<0||r.zelle>=Zellen||(r.typ!=0&&r.typ!=3&&r.typ!=4)||!float.IsFinite(r.bis)||r.bis<=jetzt);
  foreach(var r in a.rast)r.bis=Min(r.bis,jetzt+Ruhe);
  var proZelle=new Dictionary<int,KraeuterRast>();
  foreach(var r in a.rast){if(proZelle.TryGetValue(r.zelle*5+r.typ,out var alt)){alt.bis=Max(alt.bis,r.bis);}else proZelle.Add(r.zelle*5+r.typ,r);}
  a.rast=new List<KraeuterRast>(proZelle.Values);
  if(a.rast.Count>MaxRast)a.rast.RemoveRange(0,a.rast.Count-MaxRast);
  if(a.beizen==null)a.beizen=new List<KraeuterBeize>();
  var ids=new HashSet<int>();var gewand=new HashSet<int>();
  a.beizen.RemoveAll(b=>b==null||b.id<=0||!ids.Add(b.id)||(b.fund>0&&!gewand.Add(b.fund)));
  if(a.beizen.Count>MaxBeizen)a.beizen.RemoveRange(MaxBeizen,a.beizen.Count-MaxBeizen);
  int hoechste=0;
  foreach(var b in a.beizen){b.farbe=Clamp(b.farbe,0,0xffffff);b.fund=Max(0,b.fund);hoechste=Max(hoechste,b.id);}
  a.beizeFolge=Max(Max(1,a.beizeFolge),hoechste+1);
  return a;
 }
}
// Sammelart: Kind 0 Beere, 1 Kraut, 2 Pilz am Totholz.
public sealed class KraeuterArt {
 public readonly string Id;public readonly int Kind,Stoff,Farbe;public readonly float Dauer;
 KraeuterArt(string id,int kind,int stoff,int farbe,float dauer){Id=id;Kind=kind;Stoff=stoff;Farbe=farbe;Dauer=dauer;}
 public string Name=>Artenbuch.Suche(Id,out var e)?e.Name:Id;
 // Only fern is tied to a nearby identifiable Hain instance. Other named
 // species describe a habitat hypothesis, not a confirmed visual model.
 public string Fundname=>Kind==3?Name:Id=="pflanze.dryopteris_filix_mas"?Name:Id=="pilz.trametes_versicolor"?"Pilzstelle am Totholz (mögliche Schmetterlingstramete)":Id=="pflanze.vaccinium_myrtillus"?"Beerenstelle (mögliche Heidelbeere)":"Waldkrautstelle (möglicher Sauerklee)";
 public bool Gueltig=>Artenbuch.Suche(Id,out _);
 public static readonly KraeuterArt Heidelbeere=new KraeuterArt("pflanze.vaccinium_myrtillus",0,0,0x5a4fb0,2.2f);
 public static readonly KraeuterArt Sauerklee=new KraeuterArt("pflanze.oxalis_acetosella",1,1,0x6fb04a,1.6f);
 public static readonly KraeuterArt Wurmfarn=new KraeuterArt("pflanze.dryopteris_filix_mas",1,1,0x3f8f4a,1.8f);
 public static readonly KraeuterArt Tramete=new KraeuterArt("pilz.trametes_versicolor",2,2,0xb98a5a,2.6f);
 public static readonly KraeuterArt Schilf=new KraeuterArt("pflanze.phragmites_australis",3,1,0x71964c,2f);
 public static readonly KraeuterArt Segge=new KraeuterArt("pflanze.carex",3,1,0x598b4b,1.8f);
}
public partial class Fahrt {
 sealed class KraeuterAktion {public KraeuterArt art;public Vector2 ort;public float t,puls;public Kapitel kapitel;public int zelle;}
 // Gleiche Rasterung wie Lebensraum (52 x 52 Zellen à 8 m ab -208/-240).
 const float KraeuterX=-208,KraeuterZ=-240,KraeuterD=8;
 const int KraeuterN=52;
 public Func<Vector2,string,float,bool> KraeuterArtNahe;
 public Action<Vector2> KraeuterBeruehrung;
 public Func<Vector2,string,float,bool> UferArtNahe;public Func<Vector2,bool> UferErnteSicher;public Action<Vector2,string> UferBeruehrung;
 KraeuterAktion ernte;Lebensraum kraeuterGeladen;
 float kraeuterRegen,kraeuterScanBis,farnScanBis;Vector2 kraeuterScanOrt,farnScanOrt;string kraeuterScan;bool farnScanWert;
 public KraeuterStand Kraeuter{get{if(s.kraeuter==null)s.kraeuter=new KraeuterStand();return s.kraeuter;}}
 public bool KraeuterAktiv=>ernte!=null;
 public float KraeuterFortschritt=>ernte==null?0:Clamp01(ernte.t/ernte.art.Dauer);
 static int KraeuterZelle(Vector2 q){
  if(!float.IsFinite(q.x)||!float.IsFinite(q.y))return -1;
  int x=FloorToInt((q.x-KraeuterX)/KraeuterD),z=FloorToInt((q.y-KraeuterZ)/KraeuterD);
  return x<0||x>=KraeuterN||z<0||z>=KraeuterN?-1:z*KraeuterN+x;
 }
 // Der gespeicherte Bestand wird einmal je Lebensraum-Instanz eingelesen.
 Lebensraum KraeuterBio(){
  if(g==null||!g.Bruch)return null;
  // Biotop restores itself before the first fauna, forest or harvest access.
  return Biotop;
 }
 // Hook von Spielstand.Speichere: schreibt den Bestand nur, wenn er geladen oder verändert wurde.
 public void KraeuterSichern(){
  if(g==null||!g.Bruch||kraeuterGeladen==null||!ReferenceEquals(kraeuterGeladen,Biotop))return;
  Kraeuter.biotop=kraeuterGeladen.Speichern();
 }
 // Hook von Ablauf.Bodentick: nur laufende Spielzeit, nie in Menü, Pause oder Foto.
 public void KraeuterWetter(float dt,float regen,float sonne,float temperatur,float wind){
  if(dt<=0||probe||g==null||!g.Bruch)return;
  kraeuterRegen=float.IsFinite(regen)?Clamp01(regen):0;
  KraeuterBio()?.Tick(dt,regen,sonne,temperatur,wind);
 }
 bool KraeuterRastet(int zelle,int typ=0){
  foreach(var r in Kraeuter.rast)if(r.zelle==zelle&&r.typ==typ&&r.bis>s.spielzeit)return true;
  return false;
 }
 bool FarnNahe(Vector2 punkt){
  if(KraeuterArtNahe==null)return false;
  bool eigenerOrt=(punkt-p.ort).sqrMagnitude<.0001f;
  if(eigenerOrt&&k.zeit<farnScanBis&&(punkt-farnScanOrt).sqrMagnitude<.0625f)return farnScanWert;
  bool wert=KraeuterArtNahe(punkt,KraeuterArt.Wurmfarn.Id,2.4f);
  if(eigenerOrt){farnScanOrt=punkt;farnScanBis=k.zeit+.35f;farnScanWert=wert;}
  return wert;
 }
 bool KraeuterWaehle(LebensraumWert v,int zelle,Vector2 punkt,out KraeuterArt art){
  art=null;
  if(zelle<0||v.Tritt>=.6f)return false;
  // A real, nearby waterside template is a separate renewable source.
  if(!KraeuterRastet(zelle,3)&&(UferErnteSicher==null||UferErnteSicher(punkt))&&UferArtNahe!=null&&UferArtNahe(punkt,KraeuterArt.Schilf.Id,1.6f))art=KraeuterArt.Schilf;
  else if(!KraeuterRastet(zelle,4)&&(UferErnteSicher==null||UferErnteSicher(punkt))&&UferArtNahe!=null&&UferArtNahe(punkt,KraeuterArt.Segge.Id,1.6f))art=KraeuterArt.Segge;
  else if(v.Totholz>=.15f&&v.Feuchte>=.4f&&!KraeuterRastet(zelle)&&KraeuterArt.Tramete.Gueltig)art=KraeuterArt.Tramete;
  else if(v.Beere>=.06f&&v.Licht>=.3f&&KraeuterArt.Heidelbeere.Gueltig)art=KraeuterArt.Heidelbeere;
  else if(v.Kraut>=.04f&&v.Licht<=.75f&&v.Feuchte>=.3f&&KraeuterArt.Wurmfarn.Gueltig&&FarnNahe(punkt))art=KraeuterArt.Wurmfarn;
  else if(v.Kraut>=.04f&&v.Licht<=.5f&&v.Feuchte>=.5f&&KraeuterArt.Sauerklee.Gueltig)art=KraeuterArt.Sauerklee;
  return art!=null;
 }
 void KraeuterMeldung(string text){Anstoss("info",p.ort,text:text);letzteMeldung=k.zeit;}
 string KraeuterSperre(){
  if(probe||g==null||!g.Bruch||p.hp<=0||Reitet||Wasser.Schwimmt||Sprung.Aktiv)return "";
  if(k.gefahr>0)return "Mitten im Kampf bleibt keine Ruhe zum Ernten.";
  if(p.schub>0||p.kunst>=0||p.schmerz>0||route.Count>0||k.heimkehr>0)return "Steh still, dann kannst du ernten.";
  if(kraeuterRegen>.7f)return "Der Regen ist zu stark. Warte, bis er nachlässt.";
  return null;
 }
 // E ohne nahes Leuchten oder Beutestück: an einer Sammelstelle schonend ernten, bei laufender Ernte abbrechen.
 public bool KraeuterErnte(){
  if(ernte!=null){KraeuterAbbruch("Abgebrochen. Nichts genommen, die Stelle bleibt, wie sie ist.");return true;}
  var bio=KraeuterBio();
  if(bio==null)return false;
  var v=bio.Ort(p.ort);int zelle=KraeuterZelle(p.ort);
  if(!KraeuterWaehle(v,zelle,p.ort,out var art))return false;
  string sperre=KraeuterSperre();
  if(sperre=="")return false;
  if(sperre!=null){KraeuterMeldung(sperre);return true;}
  if(Kraeuter.vorrat[art.Stoff]>=KraeuterStand.MaxVorrat){KraeuterMeldung(KraeuterStand.Stoff[art.Stoff]+" ist voll.");return true;}
  Stopp();
  ernte=new KraeuterAktion{art=art,ort=p.ort,kapitel=k,zelle=zelle,puls=0};
  KraeuterMeldung(art.Fundname+" schonend ernten. Bleib stehen, "+TasteAnsprechen+" bricht ab.");
  return true;
 }
 // Nur lesend: wuerde E hier jetzt eine Ernte beginnen, abbrechen oder begruendet verweigern? Gleiche Pruefung wie KraeuterErnte.
 public bool KraeuterVorrang(){
  if(ernte!=null)return true;
  var bio=KraeuterBio();
  if(bio==null)return false;
  return KraeuterWaehle(bio.Ort(p.ort),KraeuterZelle(p.ort),p.ort,out _)&&KraeuterSperre()!="";
 }
 void KraeuterAbbruch(string text){
  ernte=null;
  if(text!=null)KraeuterMeldung(text);
 }
 string KraeuterStoerung(KraeuterAktion a){
  if(Vector2.Distance(p.ort,a.ort)>.9f)return "Du bist weitergegangen. Nichts geerntet.";
  if(route.Count>0||p.schub>0||p.kunst>=0||Sprung.Aktiv||Wasser.Schwimmt||Reitet||k.heimkehr>0)return "Unterbrochen. Nichts geerntet.";
  if(k.gefahr>0||p.schmerz>0)return "Gefahr. Die Ernte bleibt unvollendet, nichts genommen.";
  if(a.art.Kind==3&&UferErnteSicher!=null&&!UferErnteSicher(a.ort))return "Strömung oder Hochwasser unterbricht die Uferernte. Nichts genommen.";
  if(kraeuterRegen>.7f)return "Starker Regen unterbricht die Ernte. Nichts genommen.";
  return null;
 }
 // Hook in Tick: läuft nur bei fortlaufender Spielzeit, in Pause und Menüs bleibt alles stehen.
 void KraeuterTick(float dt){
  var a=ernte;
  if(a==null)return;
  if(a.kapitel!=k||g==null||!g.Bruch){ernte=null;return;}
  string stoerung=KraeuterStoerung(a);
  if(stoerung!=null){KraeuterAbbruch(stoerung);return;}
  a.t+=dt;a.puls-=dt;
  if(a.puls<=0){a.puls=.55f;Anstoss("channel",a.ort+Richtung(p.winkel)*.55f,a.art.Farbe,r:.8f);}
  if(a.t>=a.art.Dauer)KraeuterErtrag(a);
 }
 // Einziger Ort, an dem eine Ernte etwas bucht; die Aktion ist vorher beendet.
 void KraeuterErtrag(KraeuterAktion a){
  ernte=null;
  var bio=KraeuterBio();
  if(bio==null)return;
  var vor=bio.Ort(a.ort);int n=0;string rest;
  int platz=KraeuterStand.MaxVorrat-Kraeuter.vorrat[a.art.Stoff];
  if(platz<=0){KraeuterMeldung(KraeuterStand.Stoff[a.art.Stoff]+" ist voll. Nichts genommen.");return;}
  if(a.art.Kind==0&&vor.Beere>=.06f){
   float got=bio.Entnimm(a.ort,0,Min(Min(.09f,.45f*vor.Beere),(Min(3,platz)+.49f)/28)).y;
   if(got>0)n=Clamp(RoundToInt(got*28),1,Min(3,platz));
   rest=RoundToInt(100*Clamp01(vor.Beere>0?bio.Ort(a.ort).Beere/vor.Beere:0))+" % des Strauchs bleiben";
  }else if(a.art.Kind==1&&vor.Kraut>=.04f){
   float got=bio.Entnimm(a.ort,Min(Min(.06f,.5f*vor.Kraut),(Min(2,platz)+.49f)/40),0).x;
   if(got>0)n=Clamp(RoundToInt(got*40),1,Min(2,platz));
   rest=RoundToInt(100*Clamp01(vor.Kraut>0?bio.Ort(a.ort).Kraut/vor.Kraut:0))+" % des Krauts bleiben";
  }else if(a.art.Kind==3&&(UferErnteSicher==null||UferErnteSicher(a.ort))&&UferArtNahe!=null&&UferArtNahe(a.ort,a.art.Id,1.6f)&&!KraeuterRastet(a.zelle,a.art==KraeuterArt.Segge?4:3)){
   n=1;Kraeuter.rast.Add(new KraeuterRast{zelle=a.zelle,typ=a.art==KraeuterArt.Segge?4:3,bis=s.spielzeit+KraeuterStand.Ruhe});
   UferBeruehrung?.Invoke(a.ort,a.art.Id);UferNachweis(a.art.Id);
   rest="Das Ufer ruht "+RoundToInt(KraeuterStand.Ruhe/60)+" Minuten";
  }else if(a.art.Kind==2&&vor.Totholz>=.15f&&!KraeuterRastet(a.zelle)){
   n=Min(2,platz);Kraeuter.rast.Add(new KraeuterRast{zelle=a.zelle,bis=s.spielzeit+KraeuterStand.Ruhe});
   rest="Das Totholz ruht "+RoundToInt(KraeuterStand.Ruhe/60)+" Minuten";
  }else rest="";
  if(n<=0){KraeuterMeldung("Hier war nichts mehr zu holen.");return;}
  var st=Kraeuter;
  st.vorrat[a.art.Stoff]=Min(KraeuterStand.MaxVorrat,st.vorrat[a.art.Stoff]+n);
  KraeuterMeldung("+"+n+" "+KraeuterStand.Stoff[a.art.Stoff]+"   ·   "+rest);
  if(a.art==KraeuterArt.Wurmfarn&&KraeuterArtNahe!=null&&KraeuterArtNahe(a.ort,a.art.Id,2.4f))KraeuterBeruehrung?.Invoke(a.ort);
  Anstoss("petal",a.ort,a.art.Farbe,0);geaendert=true;
 }
 static int KraeuterFarbe(int[] geliefert){
  float t=Clamp01(geliefert[1]/(float)Max(1,geliefert[0]+geliefert[1]));
  int r=RoundToInt(Lerp(0x4b,0x4f,t)),gr=RoundToInt(Lerp(0x3f,0x8a,t)),b=RoundToInt(Lerp(0x9a,0x3c,t));
  return (r<<16)|(gr<<8)|b;
 }
 // Hook in Interaktion (Vesper, Leuchten 8), nach dem bestehenden Vesper-Auftrag.
 public bool KraeuterVesper(){
  if(probe||g==null||!g.Bruch||k.gefahr>0)return false;
  var st=Kraeuter;
  if(st.auftrag==0){
   st.auftrag=1;geaendert=true;
   KraeuterMeldung("Vesper braucht Stoff für einen Farbsud: 6 Beerensaft, 2 Blattgrün, 2 Porling. Bring, was du hast. Teillieferungen genügen.");
   return true;
  }
  if(st.auftrag==1){
   int gegeben=0;
   for(int i=0;i<KraeuterStand.Stoffe;i++){
    int n=Min(st.vorrat[i],Max(0,KraeuterStand.Bedarf[i]-st.geliefert[i]));
    if(n<=0)continue;
    st.vorrat[i]-=n;st.geliefert[i]+=n;gegeben+=n;
   }
   if(gegeben==0)return false;
   geaendert=true;
   bool fertig=true;string fehlt="";
   for(int i=0;i<KraeuterStand.Stoffe;i++){
    int rest=KraeuterStand.Bedarf[i]-st.geliefert[i];
    if(rest>0){fertig=false;fehlt+=(fehlt==""?"":", ")+rest+" "+KraeuterStand.Stoff[i];}
   }
   if(!fertig){KraeuterMeldung("Vesper nimmt "+gegeben+" Stück. Es fehlen noch "+fehlt+".");return true;}
   st.auftrag=2;
   st.beizen.Add(new KraeuterBeize{id=st.beizeFolge++,farbe=KraeuterFarbe(st.geliefert),fund=0});
   KraeuterMeldung("Vesper rührt den Sud an.   +1 Farbbeize   ·   "+TasteAnsprechen+" bei ihr trägt sie auf dein Gewand auf.");
   return true;
  }
  return KraeuterBeizen();
 }
 // Trägt die erste freie Farbbeize auf das getragene Gewand auf; je Gewand höchstens eine.
 bool KraeuterBeizen(){
  KraeuterBeize frei=null;
  foreach(var b in Kraeuter.beizen)if(b.fund==0){frei=b;break;}
  if(frei==null)return false;
  var a=s.Getragen(0);
  if(a==null)return KraeuterMeldungWahr("Trag zuerst ein Gewand, dann streicht Vesper die Beize darauf.");
  foreach(var b in Kraeuter.beizen)if(b.fund==a.id)return false;
  frei.fund=a.id;geaendert=true;
  Anstoss("wear",p.ort,id:a.id);
  KraeuterMeldung("Vesper trägt die Farbbeize auf: "+a.name+".");
  return true;
 }
 bool KraeuterMeldungWahr(string text){KraeuterMeldung(text);return true;}
 // Farbe der Beize am getragenen Stück oder -1; liest nur, ändert nichts.
 public int KraeuterBeizfarbe(Fund a){
  if(a==null)return -1;
  foreach(var b in Kraeuter.beizen)if(b.fund==a.id)return b.farbe;
  return -1;
 }
 // Zeilen für die Anzeige. kopf: laufende Ernte, Sammelstelle am Standort oder nächste Stelle.
 public void KraeuterAnzeige(out string kopf,out string stoff,out string auftrag,out float fortschritt){
  kopf=stoff=auftrag=null;fortschritt=0;
  var st=Kraeuter;
  if(ernte!=null){kopf="Ernte   ·   "+ernte.art.Fundname;fortschritt=KraeuterFortschritt;}
  else{
   var bio=KraeuterBio();
   if(bio!=null){
    if(KraeuterWaehle(bio.Ort(p.ort),KraeuterZelle(p.ort),p.ort,out var art))kopf=TasteAnsprechen+"   "+art.Fundname+" schonend ernten";
    else kopf=KraeuterNaehe(bio);
   }
  }
  if(st.vorrat[0]+st.vorrat[1]+st.vorrat[2]>0)
   stoff=KraeuterStand.Stoff[0]+" "+st.vorrat[0]+"   ·   "+KraeuterStand.Stoff[1]+" "+st.vorrat[1]+"   ·   "+KraeuterStand.Stoff[2]+" "+st.vorrat[2];
  if(st.auftrag==1)
   auftrag="Vesper · Farbsud   "+st.geliefert[0]+"/"+KraeuterStand.Bedarf[0]+"  "+st.geliefert[1]+"/"+KraeuterStand.Bedarf[1]+"  "+st.geliefert[2]+"/"+KraeuterStand.Bedarf[2];
  else if(st.auftrag==2){
   foreach(var b in st.beizen)if(b.fund==0){auftrag="Farbbeize bereit   ·   "+TasteAnsprechen+" bei Vesper";break;}
  }
 }
 string KraeuterNaehe(Lebensraum bio){
  if(k.zeit<kraeuterScanBis&&(p.ort-kraeuterScanOrt).sqrMagnitude<1)return kraeuterScan;
  kraeuterScanBis=k.zeit+.6f;kraeuterScanOrt=p.ort;kraeuterScan=null;
  for(int r=4;r<=12&&kraeuterScan==null;r+=4)for(int i=0;i<12;i++){
   var q=p.ort+Richtung(i*PI/6)*r;
   if(!g.Frei(q,.3f,Offen))continue;
   if(KraeuterWaehle(bio.Ort(q),KraeuterZelle(q),q,out var art)){kraeuterScan=art.Fundname+" in etwa "+r+" m";break;}
  }
  return kraeuterScan;
 }
 // Lesender Befund für die Gegenprobe in Unity (Log oder Konsole), verändert nichts.
 public string KraeuterBefund(){
  var st=Kraeuter;var bio=KraeuterBio();
  var v=bio==null?default(LebensraumWert):bio.Ort(p.ort);
  return "Kräuter · Vorrat "+st.vorrat[0]+"/"+st.vorrat[1]+"/"+st.vorrat[2]+" · Auftrag "+st.auftrag
   +" · geliefert "+st.geliefert[0]+"/"+st.geliefert[1]+"/"+st.geliefert[2]+" · Beizen "+st.beizen.Count
   +" · Rast "+st.rast.Count+" · Beere "+v.Beere.ToString("F3")+" Kraut "+v.Kraut.ToString("F3")+" Totholz "+v.Totholz.ToString("F3")
   +" Licht "+v.Licht.ToString("F2")+" Feuchte "+v.Feuchte.ToString("F2");
 }
}
}
