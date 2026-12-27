using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// G3: Bestand der Wildnis, Fangen aller fünf Arten über den echten Ablauf, Scheitern, Pflege, Begleiter,
// Freilassen, Speichern, alte und beschädigte Stände. Danach Bilder. Start: --tierfangprobe.
public partial class Ablauf {
 IEnumerator Tierfangprobe(){
  int fehler=0,geprueft=0;void Info(string t)=>Log("TIERE | "+t);void Soll(bool ok,string t){geprueft++;if(ok)Info("ok | "+t);else{fehler++;Log("ABWEICHUNG | TIERE | "+t);}}
  Bereit();ton.stumm=true;TalfaunaTal tal=null;
  Fahrt Neu(Chronik stand=null){var x=new Fahrt(0,0,2,6088227,stand);x.k.gegner.Clear();x.k.gefahr=0;x.k.zeit=0;tal=new TalfaunaTal(x,(a,b,r)=>false);Futter(x);x.Tick(Fahrt.Takt);return x;}
  void Futter(Fahrt x){
   for(int i=0;i<x.Kraeuter.vorrat.Length;i++)x.Kraeuter.vorrat[i]=20;
   x.FischBereitstellen();var b=x.s.fischdienst?.buch;if(b==null){Info("kein Fischdienst");return;}var a=b.Akt(Fahrt.FischSpieler);if(a==null)return;var p=a.Lager.Find(q=>q.Ware=="fisch");if(p==null){p=new OwPosten{Ware="fisch",Herkunft="probe",Tag=b.Tag};a.Lager.Add(p);}p.Menge+=20;
   var z=b.Waagebuch.Find(q=>q.Ware=="fisch");if(z==null){z=new OwBilanzzeile{Ware="fisch"};b.Waagebuch.Add(z);}z.Zugang+=20;
  }
  // Ein Takt mit Schrittweite: die Figur geht höchstens "tempo" schnell zum Ziel.
  void Takt(Fahrt x,Vector2? ziel=null,float tempo=1.6f){
   if(ziel.HasValue){var d=ziel.Value-x.p.ort;float l=Min(d.magnitude,tempo*Fahrt.Takt);if(l>.0005f)x.p.ort=x.g.Gehe(x.p.ort,d.normalized*l,.34f,true);}
   x.k.gegner.Clear();x.k.gefahr=0;x.k.zeit=0;x.Tick(Fahrt.Takt);x.ausgabe.Clear();tal.Schritt(x,Fahrt.Takt);
  }
  Vector2 Stand(Fahrt x,Vector2 q,float weit){for(int j=0;j<4;j++)for(int i=0;i<24;i++){var o=q+Fahrt.Richtung(i*PI/12)*(weit+j*.5f);if(x.g.Frei(o,.4f,true)&&x.g.Direkt(o,q,.34f,true)&&Wasserreise.Tiefe(x.g,o)<.05f)return o;}return q+Vector2.up*weit;}
  Vector2? Finde(Fahrt x,Tierart art,out string kennung){
   kennung=null;if(Tierarten.Von(art).Gross){foreach(var t in x.Grosswild)if(t.art==art&&!x.TierFort(t.kennung)&&!x.FuehrtJunge(t.kennung)){kennung=t.kennung;return t.ort;}return null;}
   foreach(var t in tal.tiere)if(t.art==(art==Tierart.Rabe?0:1)&&!t.fort&&!t.unterwegs&&!x.FuehrtJunge(tal.Kennung(t))){kennung=tal.Kennung(t);return t.ort;}return null;
  }
  // Fängt wie eine geduldige Person. sauber=falsch: greift zu, während das Tier schaut.
  bool Fange(Fahrt x,Tierart art,bool sauber,out string verlauf){
   verlauf="";var w=Tierarten.Von(art);int vorher=x.Tierliste.Count;
   for(int versuch=0;versuch<4;versuch++){
    var o=Finde(x,art,out string kenn);if(o==null){verlauf+="kein freies Tier; ";return false;}
    x.p.ort=Stand(x,o.Value,Max(w.scheu+1.5f,w.Gross?11:6));x.p.hp=x.fx.hp;Takt(x);float t=0;int phase=-1;
    for(;t<240;t+=Fahrt.Takt){
     var v=x.Versuch;int ph=v?.phase??-1;if(ph!=phase){if(ph<=0&&phase>0){verlauf+="("+x.TierText;if(!w.Gross)foreach(var q in tal.tiere)if(tal.Kennung(q)==kenn)verlauf+=" Schreck "+(q.schreck-x.p.ort).magnitude.ToString("F1")+" m neben der Figur, Begleitung "+(x.k.frau==null?"keine":(x.k.frau.ort-q.schreck).magnitude.ToString("F1")+" m");verlauf+=") ";}verlauf+=(ph<0?"-":ph.ToString())+"@"+t.ToString("F0")+" ";phase=ph;}
     if(v!=null&&v.phase>0&&v.Kennung!=kenn)kenn=v.Kennung;
     Vector2? ziel=null;
     if(v==null||v.phase==0){
      if(v!=null&&v.Kennung!=kenn&&!w.Gross&&v.Art==art)kenn=v.Kennung;
      if(v!=null&&v.Art!=art){Vector2? da=Finde(x,art,out _);if(da!=null&&(da.Value-x.p.ort).magnitude>3.6f)ziel=da;}
      else if(v!=null&&v.beobachtet>=w.beobachten&&(v.Ort-x.p.ort).magnitude<14){if(!x.TierAktion()||x.Versuch==null||x.Versuch.phase==0){verlauf+="Futter abgelehnt: "+x.TierText+"; ";break;}}
      else if(v!=null&&(v.Ort-x.p.ort).magnitude>w.sicht*.75f)ziel=v.Ort;
      if(t>45&&ph<0)break;
     }else if(v.phase==Fangversuch.Futter){var weg=x.p.ort-v.koeder;if(weg.magnitude<w.abstand+.3f)ziel=x.p.ort+(weg.sqrMagnitude<.01f?(x.p.ort-v.Ort):weg).normalized;}
     else if(v.phase==Fangversuch.Beruhigen){if(x.HandBereit(v))x.TierAktion(true);else if((v.Ort-x.p.ort).magnitude>w.greifen-.3f)ziel=v.Ort;}
     else if(sauber?v.frisst&&!v.genutzt:!v.frisst&&v.blickSeit>.4f)x.TierAktion(true);
     Takt(x,ziel,v!=null&&v.phase>1?1.3f:1.7f);
     if(x.Tierliste.Count>vorher){verlauf+="gefangen@"+t.ToString("F0");return true;}
     if(!sauber&&phase==Fangversuch.Probe&&x.Versuch==null){verlauf+="gescheitert@"+t.ToString("F0");return false;}
    }
    verlauf+="["+x.TierText+"] | ";
   }
   return false;
  }

  // 1. Bestand
  var f=Neu();foreach(var w in Tierarten.Alle)Info(w.name+": "+f.WildBestand(w.art)+" frei");Info("Ausgeschlossen: Lager, Schrein, Gegner, Markt, gesperrt, Wasser, Weg, Hang = "+string.Join(" ",f.WildplatzGrund));
  Soll(f.WildBestand(Tierart.Wolf)==4&&f.WildBestand(Tierart.Baer)==2&&f.WildBestand(Tierart.Hirsch)==3,"Wölfe, Bären und Hirsche in der Welt");
  var ort=new List<string>();bool abseits=true;foreach(var t in f.Grosswild){ort.Add(t.kennung+" "+t.heim.ToString("F0")+" Zone "+f.g.Bezirk(t.heim));abseits&=(t.heim-f.g.altar.P).magnitude>24&&f.g.Frei(t.heim,.4f,true);}Soll(abseits,"Plätze abseits: "+string.Join(", ",ort));
  bool jung=false,frei=false;f.k.zeit=0;foreach(var t in f.Grosswild){if(f.FuehrtJunge(t.kennung))jung=true;else frei=true;}Info("Jahreszeit "+Weltzeit.Zeit(0)+", Tiere mit Jungen "+jung+", ohne "+frei);
  yield return null;

  // 2. Leben ohne Figur, dann Störung
  f.p.ort=f.g.altar.P;var taten=new HashSet<Wildtat>();float weit=0;for(int i=0;i<9000;i++){Takt(f);foreach(var t in f.Grosswild){taten.Add(t.tat);weit=Max(weit,(t.ort-t.heim).magnitude);}}
  Soll(taten.Contains(Wildtat.Ruht)&&taten.Contains(Wildtat.Zieht)&&taten.Contains(Wildtat.Frisst),"Tageslauf ungesehen: "+string.Join(" ",taten)+", weiteste Entfernung "+weit.ToString("F0")+" m");
  Grosstier Tier(Tierart a){foreach(var t in f.Grosswild)if(t.art==a)return t;return null;}
  var wolf=Tier(Tierart.Wolf);f.p.ort=Stand(f,wolf.ort,16);float leben=f.p.hp=f.fx.hp;float nah=99;for(int i=0;i<900;i++){Takt(f,wolf.ort,4.2f);nah=Min(nah,(wolf.ort-f.p.ort).magnitude);}Soll(f.p.hp>=leben&&(wolf.ort-f.p.ort).magnitude>4,"Wolf weicht der laufenden Figur, nächster Abstand "+nah.ToString("F1"));
  var baer=Tier(Tierart.Baer);f.p.ort=Stand(f,baer.ort,12);bool droht=false,greift=false;leben=f.p.hp=f.fx.hp;for(int i=0;i<1500&&!(greift&&baer.tat==Wildtat.Flieht);i++){Takt(f,baer.ort,1.7f);droht|=baer.tat==Wildtat.Droht;if(!droht&&baer.tat==Wildtat.Greift)Soll(false,"Bär greift ohne Warnung an");greift|=baer.tat==Wildtat.Greift;}
  Soll(droht&&greift&&f.p.hp<leben&&f.p.hp>0,"Bär warnt, greift dann an und lässt die Figur leben: "+leben.ToString("F0")+" → "+f.p.hp.ToString("F0"));
  yield return null;

  // 3. Fangen aller Arten, jede mit frischem Stand
  Fahrt mitWolf=null;
  foreach(var w in Tierarten.Alle){
   var x=Neu();int wild=x.WildBestand(w.art);bool ok=Fange(x,w.art,true,out string text);Soll(ok,w.name+" gefangen: "+text);yield return null;if(!ok)continue;
   var t=x.Tierliste[0];Soll(x.WildBestand(w.art)==wild-1&&x.TierFort(t.kennung),w.name+" fehlt in der Wildnis: "+wild+" → "+x.WildBestand(w.art));
   Soll(w.art==Tierart.Hirsch?x.Begleittier==null:x.Begleittier==t&&x.BegleiterKoerper!=null,w.name+(w.art==Tierart.Hirsch?" ist Reittier":" begleitet"));Soll(!x.BegleiterKampfbereit,"Kein Kampf ohne Wildhüter");if(w.art==Tierart.Wolf)mitWolf=x;
  }
  // 4. Scheitern
  foreach(var a in new[]{Tierart.Baer,Tierart.Hase}){var x=Neu();bool ok=Fange(x,a,false,out string text);string sperre=null;foreach(var t in x.Grosswild)if(x.FangSperre(a,t.kennung)?.Contains("verschreckt")==true)sperre="verschreckt";foreach(var t in tal.tiere)if(x.FangSperre(a,tal.Kennung(t))?.Contains("verschreckt")==true)sperre="verschreckt";Soll(!ok&&x.Tierliste.Count==0&&sperre!=null,"Falsches Zugreifen scheitert beim "+Tierarten.Von(a).name+": "+text);yield return null;}

  // 5. Pflege, Begleiter, Freilassen
  if(mitWolf!=null){
   f=mitWolf;tal=f.Kleintiere;var t=f.Tierliste[0];string g2=null;Soll(!f.TierNennen(t.id,"x",out string g1)&&f.TierNennen(t.id,"Grauohr",out g2)&&t.name=="Grauohr","Name: "+g1+" / "+g2);
   t.satt=.3f;Soll(f.TierFuettern(t.id,out g1)&&t.satt>.7f,g1);t.satt=1;Soll(!f.TierFuettern(t.id,out g1),g1);
   var ziel=f.p.ort;float fern=0;for(int i=0;i<1800;i++){if(i%300==0)ziel=Stand(f,f.p.ort+Fahrt.Richtung(i)*9,1);Takt(f,ziel,4.4f);fern=Max(fern,(f.BegleiterKoerper.ort-f.p.ort).magnitude);}Soll((f.BegleiterKoerper.ort-f.p.ort).magnitude<6,"Wolf folgt, größter Abstand "+fern.ToString("F1")+" m");
   Soll(f.BegleiterVerletzen(1e6f)&&t.ohnmacht>0&&f.Tierliste.Count==1,"Bewusstlos statt gelöscht");for(int i=0;i<70*60;i++)Takt(f);Soll(t.ohnmacht<=0&&t.leben>.3f,"Erholt sich: "+t.leben.ToString("P0"));
   f.WildhueterKaempft=_=>true;t.satt=t.ruhe=1;Soll(f.BegleiterKampfbereit&&f.BegleiterRolle==Tierrolle.Schaden,"Schnittstelle Wildhüter: Rolle "+f.BegleiterRolle);f.WildhueterKaempft=null;
   t.satt=0;for(int i=0;i<5;i++)Takt(f);Soll(f.Begleittier==null&&f.Tierliste.Count==1,"Hungriges Tier geht ins Lager");f.p.ort=Stand(f,f.g.altar.P,5);for(int i=0;i<200;i++)Takt(f);Soll(f.LagerPlatzzahl>=Tierbestand.Hoechstens,"Liegeplätze für alle Tiere: "+f.LagerPlatzzahl);Soll(f.LagerTiere.Count==1&&f.TierErreichbar(t),"Tier liegt am Lager"+(f.LagerTiere.Count==1?" bei "+(f.LagerTiere[0].ort-f.g.altar.P).magnitude.ToString("F0")+" m":"")+", Plätze "+f.LagerPlatzzahl+", ausgeschlossen gesperrt, Tor, Weg, Schrein = "+string.Join(" ",f.LagerGrund));
   Soll(!f.TierMitnehmen(t.id,out g1),g1);t.satt=t.ruhe=1;Soll(f.TierMitnehmen(t.id,out g1)&&f.Begleittier==t,g1);
   // 6. Speichern, alte und kaputte Stände
   Soll(Spielstand.Speichere(f,out string fehlt),"Gesichert "+fehlt);var c=Spielstand.Lade(0,out fehlt,true);Soll(c!=null,"Geladen "+fehlt);
   if(c!=null){
    var h=new Fahrt(0,0,2,stand:c);h.Tick(Fahrt.Takt);Soll(h.Tierliste.Count==1&&h.Tierliste[0].name=="Grauohr"&&h.Begleittier!=null&&h.BegleiterKoerper!=null&&h.TierFort(h.Tierliste[0].kennung)&&h.Tierliste[0].saat==t.saat,"Tier, Name und Lücke nach dem Laden");
    c.tierbestand="{x";h=new Fahrt(0,0,2,stand:c);h.Tick(Fahrt.Takt);h.TiereSichern();Soll(!h.TiereSpeicherOk&&h.s.tierbestand=="{x"&&h.FangSperre(Tierart.Wolf,"g0-9")!=null,"Unlesbarer Bestand bleibt unberührt");
    c.tierbestand=null;h=new Fahrt(0,0,2,stand:c);h.Tick(Fahrt.Takt);Soll(h.TiereSpeicherOk&&h.Tierliste.Count==0&&Spielstand.Speichere(h,out fehlt),"Alter Stand ohne Tiere lädt "+fehlt);
   }
   int wild=f.WildBestand(Tierart.Wolf);Soll(f.TierFreilassen(t.id,out g1)&&f.Tierliste.Count==0&&f.WildBestand(Tierart.Wolf)==wild+1,g1);
  }
  // 7. Nachwuchs füllt die Lücke mit einem anderen Tier
  {var x=Neu();var z=x.Grosswild[0];int saat=z.saat;x.LueckeSetzen(z.kennung,z.art,x.s.spielzeit+3,1);for(int i=0;i<60;i++)Takt(x);bool weg=x.TierFort(z.kennung);for(int i=0;i<600;i++)Takt(x);Soll(weg&&!x.TierFort(z.kennung)&&z.saat!=saat,"Neues Tier am alten Platz");
   x.LueckeSetzen("g0-0",Tierart.Wolf,1e6f,0);x.LueckeSetzen("g0-1",Tierart.Wolf,1e6f,0);Soll(x.FangSperre(Tierart.Wolf,"g0-3")!=null,"Mindestbestand: "+x.FangSperre(Tierart.Wolf,"g0-3"));}
  yield return null;yield return TierBilder(Info);
  Info("Ergebnis | "+(geprueft-fehler)+"/"+geprueft);ZumTitel();Application.Quit(fehler==0?0:2);
 }
 IEnumerator TierBilder(Action<string> info){
  var f=new Fahrt(0,0,2,6088227);f.k.gegner.Clear();Einschiffen(f);Bildgang(Fahrt.Takt);yield return null;
  void Schau(Grosstier t,float weit,float hoch,float a){var q=f.g.Szene(t.ort)+Vector3.up*.6f;var r=Quaternion.Euler(0,a,0)*Vector3.forward;cam.transform.position=q+r*weit+Vector3.up*hoch;cam.transform.LookAt(q);cam.fieldOfView=34;Effekte(.0001f);}
  int nr=0;
  foreach(var art in new[]{Tierart.Wolf,Tierart.Baer,Tierart.Hirsch}){
   Grosstier t=null;foreach(var x in f.Grosswild)if(x.art==art){t=x;break;}if(t==null)continue;
   for(int o=0;o<24;o++){var q=t.ort+Fahrt.Richtung(o*PI/12)*24;if(f.g.Frei(q,.4f,true)){f.p.ort=q;break;}}
   foreach(var tat in new[]{Wildtat.Schaut,Wildtat.Frisst,Wildtat.Ruht,Wildtat.Droht,Wildtat.Zieht,Wildtat.Flieht}){
    versteckt=true;t.ziel=t.ort+Fahrt.Richtung(t.winkel)*12;for(int i=0;i<(tat==Wildtat.Ruht?170:70);i++){f.k.zeit=30;f.k.gegner.Clear();t.pruef=9;t.bedraengt=0;t.tat=tat;t.tatzeit=5;Bildgang(Fahrt.Takt);if(i%10==0)yield return null;}
    foreach(var weit in tat==Wildtat.Schaut?new[]{4f,14f,45f}:new[]{4.2f}){Schau(t,weit,weit*.22f,-t.winkel*Rad2Deg+(nr%2==0?115:65));yield return null;Schau(t,weit,weit*.22f,-t.winkel*Rad2Deg+(nr%2==0?115:65));Foto("Tier_"+art+"_"+tat+"_"+weit.ToString("F0"),bQA,hQA);}
   }
   // Kampfbewegungen des Gefährten, in der Bewegung angehalten: Ausholen, Treffer, Ruf, Humpeln
   if(art!=Tierart.Hirsch)for(int h=0;h<4;h++){
    versteckt=true;string[] name={"Ausholen","Treffer","Ruf","Humpeln"};
    for(int i=0;i<40;i++){f.k.zeit=30;f.k.gegner.Clear();t.pruef=9;t.bedraengt=0;t.tat=h==3?Wildtat.Zieht:Wildtat.Droht;t.tatzeit=5;t.ziel=t.ort+Fahrt.Richtung(t.winkel)*12;t.hiebe=0;t.bissDauer=t.rufDauer=1;t.bissZeit=h==0?.79f:h==1?.55f:0;t.rufZeit=h==2?.5f:0;t.hinken=h==3?1:0;Bildgang(Fahrt.Takt);if(i%10==0)yield return null;}
    float blick=75;foreach(float bw in new[]{75f,-75f,50f,-50f,105f,-105f,20f,-20f}){var von=f.g.Szene(t.ort)+Vector3.up*.9f;var hin=Quaternion.Euler(0,-t.winkel*Rad2Deg+bw,0)*Vector3.forward;if(!Physics.Raycast(von,hin,4.4f)&&f.g.Hoehe(t.ort+new Vector2(hin.x,-hin.z)*3.6f)<f.g.Hoehe(t.ort)+.7f){blick=bw;break;}}
    for(int j=0;j<2;j++){Schau(t,3.6f,.6f,-t.winkel*Rad2Deg+blick);if(j==0)yield return null;}Foto("Tier_"+art+"_"+name[h],bQA,hQA);t.bissZeit=t.rufZeit=t.hinken=0;
   }nr++;
  }
  // Hinweis beim Beobachten und das Tierfenster
  versteckt=false;Grosstier w=null;foreach(var x in f.Grosswild)if(x.art==Tierart.Baer)w=x;
  if(w!=null){for(int o=0;o<24;o++){var q=w.ort+Fahrt.Richtung(o*PI/12)*10;if(f.g.Frei(q,.4f,true)&&f.g.Direkt(q,w.ort,.34f,true)){f.p.ort=q;break;}}for(int i=0;i<240;i++){f.k.gegner.Clear();f.k.gefahr=0;w.tat=Wildtat.Frisst;w.tatzeit=5;w.pruef=9;Bildgang(Fahrt.Takt);if(i%10==0)yield return null;}yield return Beleg("Tier_Hinweis");}
  var arten=new[]{Tierart.Wolf,Tierart.Baer,Tierart.Hase,Tierart.Hirsch};string[] namen={"Grauohr","Brumm","Feldhase","Aschlauf"};
  for(int i=0;i<4;i++)f.Bestand.tiere.Add(new Tierling{id=f.Bestand.folge++,art=(int)arten[i],saat=77+i,name=namen[i],kennung="bild"+i,satt=.15f+.25f*i,ruhe=.9f-.2f*i,vertrauen=.4f+.15f*i,leben=1-.1f*i});
  f.Bestand.begleiter=f.Bestand.tiere[0].id;TierOeffnen(f.Bestand.begleiter);yield return Beleg("Tier_Fenster");
  f.Bestand.tiere.Clear();f.Bestand.begleiter=0;Fenster("tiere");yield return Beleg("Tier_Fenster_leer");Fenster("");
  info("Bilder fertig");
 }
}
}
