using UnityEngine;
using System.Collections;
using System.IO;
using static UnityEngine.Mathf;
namespace Aschflut {
// Z55: Namensregeln, Verlauf, Zufall mit Sperren, Entwurf, Abbruch, Übernehmen, Spielstand, Altstand,
// doppelter Name, Umbenennen einer laufenden Reise. Die sechs Bestandsfiguren bleiben ohne Eingabe gleich.
public partial class Ablauf {
 IEnumerator Figurprobe(){
   Bereit();ZumTitel();
   foreach(var n in new[]{"Mia","Änne","O'Hara","Anna-Lena","Eva 2","Zoë",new string('a',23)})Check(Eigenfigur.NameFehler(n)==null,"Gültig "+n+" "+Eigenfigur.NameFehler(n));
   foreach(var n in new[]{"","A","  B ","1Mia","-Mia","Mia-","Mi--a","Mi- a","Mi_a","Mi\ta","<b>x","Seraphine","FALK"," lyra ","Admin",new string('a',24),"Mi\ud800a"})Check(Eigenfigur.NameFehler(n)!=null,"Ungültig "+n);
   Check(Eigenfigur.Ordne(" A\u0308nne ")=="Änne"&&Eigenfigur.Schluessel("ÄNNE")==Eigenfigur.Schluessel("A\u0308nne"),"Umlaut normalisiert");
   // Verlauf, Sperren, Grenzen.
   var r=new System.Random(7);var g=new Eigenfigur{version=1,haut=2,haar=3};var v=new FigurVerlauf(g);var fest=new[]{true,true,false,false,false,true};
   for(int i=0;i<300;i++){g.Zufall(r,fest);Check(g.haut==2&&g.haar==3&&g.groesse==0&&g.Fehler()==null,"Zufall mit Sperre");v.Merke(g);}
   var ende=v.Jetzt;int zur=0;while(v.Zurueck){v.Schritt(-1);zur++;}Check(zur>20&&zur<64,"Verlaufslänge "+zur);while(v.Vor)v.Schritt(1);Check(v.Jetzt.Gleich(ende),"Wiederholen");
   v.Schritt(-3);v.Merke(new Eigenfigur{version=1,haut=5});Check(!v.Vor&&v.Jetzt.haut==5,"Neuer Zweig");
   foreach(var b in new[]{new Eigenfigur{version=Eigenfigur.Version+1},new Eigenfigur{version=3,zeichen=99},new Eigenfigur{version=3,merkmal=Merkmale.JeVolk},new Eigenfigur{version=3,ohr=-1},new Eigenfigur{version=3,haltung=99},new Eigenfigur{version=2,volk=3},new Eigenfigur{version=2,form=new[]{2f}},new Eigenfigur{version=1,haut=99},new Eigenfigur{version=1,groesse=2},new Eigenfigur{version=1,sprossen=float.NaN},new Eigenfigur{version=1,name="Falk"}})Check(b.Fehler()!=null,"Ungültiger Stand angenommen");
   // Reisewahl: ohne Eingabe bleibt jede Vorlage.
   Taufe(false,true);Rahmen(1/30f,1440,900);
   for(int i=0;i<6;i++)Check(PlatzName(i)==NetzTitelFiguren[i],"Vorlagenname "+i);
   for(int nr=0;nr<3;nr++){
     Waehle(nr);Rahmen(1/30f,1440,900);Rahmen(1/30f,1440,900);if(nr==0)Foto("Reisewahl",1440,900);
     GestaltOeffnen(nr);Check(ort==Ort.Atelier&&gestaltOffen&&held.id==nr&&held.gestalt!=null,"Gestaltung offen");
     var alt=held.Haarton;for(int i=0;i<6;i++)Rahmen(1/30f,1440,900);yield return null;
     var tragen=new System.Collections.Generic.Dictionary<string,bool>();foreach(var kv in held.typ)tragen[kv.Key]=kv.Value.enabled;
     Foto("Vorlage"+nr,1440,900);
     gestaltEntwurf=new Eigenfigur{version=1,name="Änne "+(nr+1),haut=nr==0?4:nr==1?3:5,haar=nr==0?1:nr==1?3:6,auge=nr+2,frisur=(nr+1)%3+1,sprossen=nr==1?.9f:0,groesse=nr-1};GestaltGeaendert();
     Check(held.Haarton!=alt&&held.frisur==(nr+1)%3&&Abs(held.ort.localScale.x-(1+.045f*(nr-1)))<1e-5f,"Aussehen wirkt nicht");
     // Nichts davon rührt an Kleidung oder Abdeckung.
     foreach(var kv in held.typ)Check(kv.Value.enabled==tragen[kv.Key],"Kleidung verändert "+kv.Key);Check(held.abdeckung.innen.enabled,"Innenteil fehlt");
     for(int i=0;i<6;i++)Rahmen(1/30f,1440,900);yield return null;Foto("Eigen"+nr,1440,900);Ausschnitt(2,true);for(int i=0;i<4;i++)Rahmen(1/30f,1440,900);Foto("EigenGanz"+nr,1440,900);
     gestaltVergleich=true;GestaltZeigen();Check(held.gestalt==null&&held.Haarton==Spielerin.HaarFarbe(nr)&&held.ort.localScale.x==1,"Vergleich zeigt Vorlage nicht");
     GestaltSchritt(-1);Check(string.IsNullOrEmpty(gestaltEntwurf.name),"Rückgängig");GestaltSchritt(1);Check(gestaltEntwurf.name=="Änne "+(nr+1),"Wiederholen");
     // Abbruch behält den Entwurf, ändert aber keinen Platz.
     GestaltSchliessen();Check(ort==Ort.Wahl&&!gestaltOffen&&AktuellesProfil==nr&&PlatzName(nr)==NetzTitelFiguren[nr],"Abbruch");
     GestaltOeffnen(nr);Check(gestaltEntwurf.name=="Änne "+(nr+1)&&gestaltEntwurf.haar!=0,"Entwurf verloren");
     if(nr>0){string gut=gestaltEntwurf.name;gestaltEntwurf.name="mARA A";Check(!GestaltUebernehmen()&&gestaltInfo.Contains("Platz 1"),"Doppelter Name");gestaltEntwurf.name="Lyra";Check(!GestaltUebernehmen(),"Reservierter Name");gestaltEntwurf.name=gut;}
     Check(GestaltUebernehmen()&&PlatzName(nr)=="Änne "+(nr+1),"Übernehmen "+gestaltInfo);yield return null;
     Rahmen(1/30f,1440,900);if(nr==1)Foto("Reisewahl-eigen",1440,900);
     artwahl=0;volkwahl=0;stilwahl=0;Starte(false);Check(ort==Ort.Reise&&fahrt.FigurenName=="Änne "+(nr+1)&&held.gestalt!=null&&held.Haarton!=Spielerin.HaarFarbe(nr),"Reise mit eigener Figur");
     Check(!File.Exists(EntwurfPfad(nr)),"Entwurf bleibt nach Reisebeginn");
     for(int i=0;i<8;i++)Bildgang();yield return null;Check(Speichern(),"Speichern");ZumTitel();yield return null;
     var s=Spielstand.Lade(nr,out string fehler,true);Check(s?.gestalt!=null&&s.gestalt.name=="Änne "+(nr+1)&&s.level==1,"Laden "+fehler);
     // Umbenennen ohne die Reise zu betreten: nur Name und Aussehen ändern sich.
     string vor=JsonUtility.ToJson(s.besitz.Count)+s.seed+s.spielzeit+s.reisen.Count;var neu=s.gestalt.Kopie();neu.name="Mara "+(char)('a'+nr);
     Check(Spielstand.Umgestalten(nr,neu,true,out fehler),fehler);s=Spielstand.Lade(nr,out fehler,true);Check(s.gestalt.name==neu.name&&vor==JsonUtility.ToJson(s.besitz.Count)+s.seed+s.spielzeit+s.reisen.Count,"Umbenennen");
     neu.name="1";Check(!Spielstand.Umgestalten(nr,neu,true,out fehler)&&Spielstand.Lade(nr,out _,true).gestalt.name=="Mara "+(char)('a'+nr),"Ungültiger Name gespeichert");
     // Altstand ohne Feld.
     s.gestalt=null;var a=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(s));Spielstand.Teste(a,nr);Check(a.gestalt==null,"Altstand");
     Taufe(false,true);Rahmen(1/30f,1440,900);Check(PlatzName(nr)=="Mara "+(char)('a'+nr),"Wiederanmeldung");
     Log($"Figur {nr} · Entwurf, Abbruch, Übernahme, Reise, Speichern, Umbenennen, Altstand geprüft");yield return null;
   }
   Log("Figurprobe OK · Verlauf "+zur+" Schritte");Application.Quit(0);
 }
}
}
