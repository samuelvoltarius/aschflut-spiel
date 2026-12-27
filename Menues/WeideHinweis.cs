using UnityEngine;using static Aschflut.Druck;
namespace Aschflut {public partial class Ablauf {
 bool weideSucheAktiv, weideTierMenue, weideTierNpc, weideWasserSuche; float weideTierKlick;
 void WeideTierKnopf(Fahrt f,bool npc,int art,bool verkauf){if(Time.unscaledTime<weideTierKlick)return;weideTierKlick=Time.unscaledTime+.4f;if(f.WeideTierHandel(npc,art,verkauf,out string grund))Speichern();Melde(grund);}
 System.Collections.IEnumerator WeideEinrichtenSuchen(Fahrt f){weideSucheAktiv=true;bool ergebnis=false;string meldung="";var d=f.Wirtschaft;var suche=f.WeideEinrichtenGestuft((ok,text)=>{ergebnis=ok;meldung=text;});while(fahrt==f&&f.Wirtschaft==d&&d.weide==null&&f.p.hp>0&&f.k.gefahr<=0&&(f.p.ort-f.MarktPosition(0)).sqrMagnitude<=64&&suche.MoveNext())yield return null;weideSucheAktiv=false;if(fahrt==f){if(ergebnis)Speichern();if(!string.IsNullOrEmpty(meldung))Melde(meldung);}}
 System.Collections.IEnumerator WeideWasserNpcSuchen(Fahrt f){weideWasserSuche=true;bool ergebnis=false;string meldung="";var d=f.Wirtschaft;var suche=f.WeideWasserHolenGestuft((ok,text)=>{ergebnis=ok;meldung=text;});while(fahrt==f&&f.Wirtschaft==d&&suche.MoveNext())yield return null;weideWasserSuche=false;if(fahrt==f){if(ergebnis)Speichern();if(!string.IsNullOrEmpty(meldung))Melde(meldung);}}
 System.Collections.IEnumerator SiedlungsWasserNpcSuchen(Fahrt f,int id){weideWasserSuche=true;bool ergebnis=false;string meldung="";var d=f.Wirtschaft;var suche=f.SiedlungsWasserNpcGestuft(id,(ok,text)=>{ergebnis=ok;meldung=text;});while(fahrt==f&&f.Wirtschaft==d&&suche.MoveNext())yield return null;weideWasserSuche=false;if(fahrt==f){if(ergebnis)Speichern();if(!string.IsNullOrEmpty(meldung))Melde(meldung);}}
 void WeideHinweis(){var f=fahrt;var d=f?.Wirtschaft;if(d?.buch==null||!f.g.Bruch||f.k.gefahr>0)return;
  float x,y;var w=d.weide;
  var wasserNot=f.WasserVorfall;if(wasserNot!=null&&(f.p.ort-d.NpcOrt).sqrMagnitude<=16){
   if(wasserNot.status==1){Lage("Feldkraft: Wasserweg blockiert");if(Handlung("Eimer übernehmen und helfen",true,true)){if(f.WeideWasserHilfeAnnehmen(out string grund))Speichern();Melde(grund);}return;}
   if(wasserNot.status==3&&!wasserNot.bezahlt){Lage("Wasser geliefert · Hoflohn offen");if(Handlung("Helferlohn abholen · 5 M",true,true)){if(f.WeideWasserHilfeLohn(out string grund))Speichern();Melde(grund);}return;}
  }
  if(w==null){var arbeit=f.AktuelleBerufsaktion;if(arbeit!=null&&arbeit.aktion=="wasserholen"&&arbeit.akteur=="spieler"&&arbeit.phase==2&&!arbeit.gebucht&&Handlung("Wasserschöpfen fortsetzen")){if(f.BerufsaktionFortsetzen())Speichern();else Melde("Brunnen, Werkzeug oder ursprünglicher Arbeitsplatz fehlen.");}if(f.MarktOrt(0)&&(f.p.ort-f.MarktPosition(0)).sqrMagnitude<=64&&Handlung(weideSucheAktiv?"Weideplatz wird gesucht …":"Hofweide · 2 Holz + 10 M",!weideSucheAktiv)){StartCoroutine(WeideEinrichtenSuchen(f));}if(Siedlungen.NaheBau(f,1)!=null&&Handlung(f.WeideEimer("spieler")>0?"Eimer ausleeren":"Am Brunnen Eimer füllen · 8 s")){bool ok=f.WeideEimer("spieler")>0?f.WeideEimerLeeren(false,out string grund):f.WeideWasserHolen(false,out grund);if(ok)Speichern();Melde(grund);}var sied=Siedlungen.FuerGebiet(f.s,f.g.id);if(sied!=null&&(f.p.ort-d.NpcOrt).sqrMagnitude<=16&&!f.PersonenGangAktiv){if(f.WeideEimer("dorf.feldkraft")==0&&Handlung("Feldkraft holt Wasser · 5 M",!weideWasserSuche))StartCoroutine(WeideWasserNpcSuchen(f));else if(f.WeideEimer("dorf.feldkraft")>0&&Handlung("Feldkraft zum Speicher · 5 M",!weideWasserSuche))StartCoroutine(SiedlungsWasserNpcSuchen(f,sied.id));}return;}
  if((f.p.ort-new Vector2(w.X,w.Z)).sqrMagnitude>64){
    if(Siedlungen.NaheBau(f,1)!=null&&Handlung(f.WeideEimer("spieler")>0?"Eimer ausleeren":"Am Brunnen Eimer füllen · 8 s")){bool ok=f.WeideEimer("spieler")>0?f.WeideEimerLeeren(false,out string grund):f.WeideWasserHolen(false,out grund);if(ok)Speichern();Melde(grund);}
    if((f.p.ort-d.NpcOrt).sqrMagnitude<=16&&!f.PersonenGangAktiv){
     if(weideTierNpc){Ortstafel(320,186,out x,out y,"Feldkraft · Konto "+d.buch.Geld("dorf.feldkraft")+" M",false);y-=12;u.Wort("Weidegeld: Kuh 2 / Schaf 1 M je Tag",x+10,y+29,13,Text,0,0,0,1,300);if(u.Knopf("Kuh kaufen · 24 M",x+10,y+50,145,38))WeideTierKnopf(f,true,1,false);if(u.Knopf("Schaf kaufen · 12 M",x+160,y+50,145,38))WeideTierKnopf(f,true,0,false);if(u.Knopf("Kuh verkaufen · 12 M",x+10,y+94,145,38))WeideTierKnopf(f,true,1,true);if(u.Knopf("Schaf verkaufen · 6 M",x+160,y+94,145,38))WeideTierKnopf(f,true,0,true);if(u.Knopf("Zurück",x+10,y+148,295,38))weideTierNpc=false;return;}
     if(Handlung("Feldkraft melkt · 5 M")){if(f.WeideMelkenStart(true,out string grund))Speichern();Melde(grund);}
     if(Handlung("Feldkraft mäht Heu · 5 M")){if(f.WeideArbeitStart(true,WdAktion.Maehen,out string grund))Speichern();Melde(grund);}
     if(Handlung("Feldkraft · Tierhandel"))weideTierNpc=true;
     if(Handlung("Feldkraft verkauft eigene Milch")){if(f.WeideNpcMilchVerkaufen(out string grund))Speichern();Melde(grund);}
     if(Handlung(weideWasserSuche?"Brunnenweg wird gesucht …":"Feldkraft holt Brunnenwasser · 5 M",!weideWasserSuche))StartCoroutine(WeideWasserNpcSuchen(f));
     if(Handlung("Feldkraft tränkt · 5 M")){if(f.WeideArbeitStart(true,WdAktion.Traenken,out string grund))Speichern();Melde(grund);}
     if(f.WeideEimer("dorf.feldkraft")>0&&Handlung("Feldkraft leert Eimer")){if(f.WeideEimerLeeren(true,out string grund))Speichern();Melde(grund);}
     var sied=Siedlungen.FuerGebiet(f.s,f.g.id);if(sied!=null&&f.WeideEimer("dorf.feldkraft")>0&&Handlung("Feldkraft zum Speicher · 5 M",!weideWasserSuche))StartCoroutine(SiedlungsWasserNpcSuchen(f,sied.id));
    }return;
  }weideTierNpc=false;var v=f.AktuelleBerufsaktion;
  if(weideTierMenue){Ortstafel(320,290,out x,out y,"Tierhandel · dein Bestand",false);y-=12;u.Wort("Kühe "+f.WeideTierAnzahl("spieler",1)+" · Schafe "+f.WeideTierAnzahl("spieler",0)+" · Milch "+d.buch.Frei("weide.lager.spieler","milch"),x+10,y+30,13,Text,0,0,0,1,300);u.Wort("Weidegeld: Kuh 2 / Schaf 1 M je Tag",x+10,y+50,13,Text,0,0,0,1,300);
   if(u.Knopf("Kuh kaufen · 24 M",x+10,y+72,145,38))WeideTierKnopf(f,false,1,false);if(u.Knopf("Schaf kaufen · 12 M",x+160,y+72,145,38))WeideTierKnopf(f,false,0,false);if(u.Knopf("Kuh verkaufen · 12 M",x+10,y+116,145,38))WeideTierKnopf(f,false,1,true);if(u.Knopf("Schaf verkaufen · 6 M",x+160,y+116,145,38))WeideTierKnopf(f,false,0,true);
   if(u.Knopf("Eigene Milch abholen",x+10,y+160,295,38)){if(f.WeideMilchAbholen(out string grund))Speichern();Melde(grund);}int offen=f.WeideOffenesTier();if(u.Knopf("Offenes Weidegeld bezahlen",x+10,y+204,295,38,false,offen>0)){if(f.WeideUnterhaltZahlen(offen,out string grund))Speichern();Melde(grund);}if(u.Knopf("Zurück",x+10,y+250,295,38))weideTierMenue=false;return;}

  if(v!=null&&v.phase==1)return;
  Ortstafel(320,Siedlungen.NaheBau(f,1)!=null||f.WeideEimer("spieler")>0?300:256,out x,out y,"Ortsweide · "+w.Tiere.Count+" Tiere",false);y-=14;u.Wort("Euter "+w.MilchImEuter()+" · Milch "+d.buch.Frei("dorf.hof","milch")+" · Heu "+d.buch.Frei("dorf.hof","heu")+" · Wasser "+(w.WasserNah?"Quelle":"Brunnen")+" · Eimer "+f.WeideEimer("spieler"),x+10,y+30,13,Text,0,0,0,1,300);
  if(v!=null&&v.phase==2&&(v.aktion=="melken"||v.aktion=="fuettern"||v.aktion=="traenken"||v.aktion=="maehen"||v.aktion=="wasserholen")&&!v.gebucht){if(u.Knopf("Fortsetzen",x+10,y+52,140,38)){if(f.BerufsaktionFortsetzen())Speichern();else Melde("Person, Werkzeug oder ursprüngliches Tier fehlen.");}if(v.akteur=="spieler"&&v.aktion=="melken"&&u.Knopf("Neu beginnen",x+160,y+52,145,38)){if(f.WeideMelkenStart(false,out string grund))Speichern();Melde(grund);}}
  else if(u.Knopf("Selbst melken",x+10,y+52,295,38)){if(f.WeideMelkenStart(false,out string grund))Speichern();Melde(grund);}
  if(u.Knopf("Feldkraft melkt · 5 M",x+10,y+97,295,38)){if(f.WeideMelkenStart(true,out string grund))Speichern();Melde(grund);}
  if(u.Knopf("Tränken · Eimer",x+10,y+142,140,38)){if(f.WeideArbeitStart(false,WdAktion.Traenken,out string grund))Speichern();Melde(grund);}
  if(u.Knopf("Heu füttern",x+160,y+142,145,38)){if(f.WeideArbeitStart(false,WdAktion.Fuettern,out string grund))Speichern();Melde(grund);}
  if(u.Knopf("Gras zu Heu mähen",x+10,y+187,295,38)){if(f.WeideArbeitStart(false,WdAktion.Maehen,out string grund))Speichern();Melde(grund);}
  if(u.Knopf("Tierhandel und eigenes Lager",x+10,y+230,295,38))weideTierMenue=true;
  if(f.WeideEimer("spieler")>0&&u.Knopf("Eimer ausleeren",x+10,y+274,295,38)){if(f.WeideEimerLeeren(false,out string grund))Speichern();Melde(grund);}
  else if(Siedlungen.NaheBau(f,1)!=null&&u.Knopf("Am Brunnen Eimer füllen · 8 s",x+10,y+274,295,38)){if(f.WeideWasserHolen(false,out string grund))Speichern();Melde(grund);}
 }
}}
