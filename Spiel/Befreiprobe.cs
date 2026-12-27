using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // O26: Fenster mit echten Klicks, Sperren, Abbruch, Einsatz aus einem Hindernis, Pause, Fracht, Reittier, Speicherstand.
 IEnumerator Befreiprobe(){
   Bereit();ZumTitel();Bildgang();
   Check(Path.GetFullPath(Spielstand.Ordner).StartsWith(Path.GetFullPath(report),StringComparison.OrdinalIgnoreCase),"Prüfordner");
   Prueftaste(KeyCode.Return);Bildgang();Check(ort==Ort.Wahl&&bruchDemo,"Demoeintrag");
   Prueftaste(KeyCode.Alpha1);Bildgang();Prueftaste(KeyCode.Return);Bildgang();
   var f=fahrt;var g=f.g;var s=f.s;s.einweisung=Einweisung.Entschieden;
   void Ruhe(){f.k.gefahr=0;f.Heile(f.fx.hp);foreach(var m in f.k.gegner){m.alarm=0;m.reiz=false;}}
   IEnumerator Gehe(int n){for(int i=0;i<n;i++){Bildgang(.022f);Ruhe();if(i%12==11)yield return null;}}
   yield return Gehe(60);
   int Stellen()=>s.haengestellen.Count;
   Check(Stellen()==0&&f.BefreienSperre()==null,"Bereit "+f.BefreienSperre());

   // 1) Pausemenü und Fenster, bedient wie vom Spieler.
   Prueftaste(KeyCode.Escape);Check(fenster=="pause","Pause offen");yield return Beleg("Befreien_Pause");
   float px=(u.w-446)/2+33,py=(u.h-578)/2+122;
   Klicke(px+194+93,py+280+23);Bildgang();Check(fenster=="befreien","Schaltfläche öffnet Fenster statt "+fenster);yield return Beleg("Befreien_Fenster");
   Prueftaste(KeyCode.Escape);Check(fenster=="pause","Zurück zur Pause");
   Klicke(px+194+93,py+280+23);Bildgang();
   float bx=(u.w-566)/2+34,by=(u.h-486)/2+128;
   Klicke(bx+200,by+90+46+20);Klicke(bx+120,by+272+23);Bildgang();
   Check(fenster==""&&f.BefreienRest>9,"Befreien startet "+fenster+" "+f.BefreienRest);yield return Gehe(60);yield return Beleg("Befreien_Warten");

   // 2) Bewegung und Kampf brechen ab, ohne etwas zu merken.
   f.p.ort+=Vector2.right*.5f;Bildgang();Check(f.BefreienRest==0&&Stellen()==0,"Bewegung bricht ab");
   f.p.ort-=Vector2.right*.5f;Check(f.BefreienStart(0),"Neuer Start");f.k.gefahr=3;Bildgang();
   Check(f.BefreienRest==0&&Stellen()==0,"Kampf bricht ab");f.k.gefahr=3;Check(f.BefreienSperre()=="Nicht im Kampf."&&!f.BefreienStart(0),"Kampf sperrt");
   Ruhe();f.probe=true;Check(f.BefreienSperre()!=null&&!f.BefreienStart(0),"Duell sperrt");f.probe=false;

   // 3) Mitten in einem Hindernis festgesetzt.
   IEnumerator Einsatz(string name,Vector2 falle){
      f.p.ort=falle;f.Stopp();Ruhe();int vor=Stellen(),muenzen=f.Markt.muenzen,beute=s.Tasche;float hp=f.p.hp;
      Check(f.BefreienStart(1),"Start "+name+" "+f.BefreienSperre());float rest=f.BefreienRest;var uhr=System.Diagnostics.Stopwatch.StartNew();
      int n=0;for(;n<600&&f.BefreienRest>0;n++){Bildgang(.022f);Ruhe();if(n%12==11)yield return null;}
      Check(Stellen()==vor+1,"Stelle vermerkt "+name+" "+Stellen());var q=s.haengestellen[vor];
      Log("Befreien "+name+" · Schritte "+n+" · "+falle+" nach "+f.p.ort+" · "+Vector2.Distance(falle,f.p.ort).ToString("F1")+" m · "+q.lage+" · "+q.grund);
      Check(n*.022f>9.5f&&n*.022f<11,"Wartezeit "+name+" "+n*.022f);
      Check(g.Frei(f.p.ort,.45f,f.Offen)&&Vector2.Distance(falle,f.p.ort)<=Fahrt.BefreienWeite+1,"Ziel frei und nah "+name);
      Check(g.suche.Finde(f.p.ort,g.altar.P,f.Offen,kartenWeg)&&kartenWeg.Count>0&&Vector2.Distance(kartenWeg[kartenWeg.Count-1],g.altar.P)<2,"Zuflucht erreichbar "+name);
      Check(f.Markt.muenzen==muenzen&&s.Tasche==beute&&f.p.hp>=hp,"Nichts verloren "+name);
      Check(q.grund.Length>5&&q.angabe==Fahrt.BefreienAngaben[1]&&!q.gemeldet&&Vector2.Distance(new Vector2(q.x,q.z),falle)<.5f&&q.gebiet==g.id,"Angaben "+name);
   }
   // Nächster wirklich gesperrter Punkt um die Zuflucht, mit Abstand zum freien Rand.
   Vector2 stein=default;bool gesperrt=false;
   for(float d=4;d<40&&!gesperrt;d+=.5f)for(int i=0;i<24&&!gesperrt;i++){stein=g.altar.P+Fahrt.Richtung(i*PI/12)*d;gesperrt=!g.Frei(stein,.1f,f.Offen);}
   Check(gesperrt,"Hindernis gefunden");Log("Befreien Falle · "+stein+" · "+g.SperreAm(stein,.341f,f.Offen));
   yield return Einsatz("Hindernis",stein);yield return Beleg("Befreien_Danach");

   // 4) Zehn Minuten Pause; danach wieder möglich.
   Check(f.BefreienWarten>590&&f.BefreienSperre().StartsWith("Wieder möglich in 10 min")&&!f.BefreienStart(0),"Pause "+f.BefreienWarten);
   Prueftaste(KeyCode.Escape);Fenster("befreien");Bildgang();yield return Beleg("Befreien_Gesperrt");Fortfahren();
   s.spielzeit+=Fahrt.BefreienPause;Check(f.BefreienSperre()==null,"Pause vorbei");

   // 5) Mit Fracht nie näher ans Ziel und höchstens acht Meter weit.
   var markt=s.markt;Check(markt!=null&&markt.routen!=null,"Markt");
   bool eigen=markt.routen.Count==0;if(eigen)markt.routen.Add(new Handelsroute{Start=0,Ziel=1});
   var r=markt.routen[0];int status=r.GeleitStatus;r.GeleitStatus=1;int gefunden=0;
   var ende=f.MarktPosition(r.Ziel);var daheim=f.p.ort;
   for(int i=0;i<12;i++){
      f.p.ort=g.Nahe(g.altar.P+Fahrt.Richtung(i*PI/6)*(6+i),.44f,f.Offen,g.altar.P);
      if(!f.BefreienZiel(out var ziel))continue;gefunden++;float weit=Vector2.Distance(ziel,f.p.ort),naeher=Vector2.Distance(f.p.ort,ende)-Vector2.Distance(ziel,ende);
      Check(weit<=Fahrt.BefreienFrachtWeite+.01f&&naeher<=.51f,"Fracht kürzt ab "+weit+" / "+naeher);
   }
   r.GeleitStatus=status;if(eigen)markt.routen.Clear();f.p.ort=daheim;
   Log("Befreien Fracht · "+gefunden+" von 12 Zielen");Check(gefunden>0,"Fracht findet Ziel");

   // 6) Reittier kommt mit.
   if(f.k.reittierBekannt){
      f.k.reittierOrt=g.Nahe(g.altar.P+new Vector2(4,3),1.1f,f.Offen,g.altar.P);f.p.ort=f.k.reittierOrt+Vector2.right*1.4f;Ruhe();
      f.ReitInteraktion();if(f.Reitet){yield return Gehe(50);yield return Einsatz("Reittier",f.p.ort);
        Check(!f.Reitet&&Vector2.Distance(f.k.reittierOrt,f.p.ort)<3,"Reittier steht daneben "+Vector2.Distance(f.k.reittierOrt,f.p.ort));}
      else Log("Befreien Reittier OFFEN · nicht aufgesessen");
   }else Log("Befreien Reittier OFFEN · keins bekannt");

   // 7) Speichern, Laden, Obergrenze, kaputte und fehlende Einträge.
   var kopie=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(s));Spielstand.Teste(kopie,s.hero);
   Check(kopie.haengestellen.Count==Stellen()&&kopie.haengestellen[0].grund==s.haengestellen[0].grund&&Abs(kopie.befreitBei-s.befreitBei)<.01f,"Speicherstand");
   int gut=Stellen();kopie.haengestellen.Add(null);kopie.haengestellen.Add(new Haengestelle{x=float.NaN});kopie.befreitBei=float.NaN;Spielstand.Teste(kopie,s.hero);
   Check(kopie.haengestellen.Count==gut&&kopie.befreitBei==kopie.spielzeit,"Kaputte Einträge verworfen");
   for(int i=0;i<30;i++)kopie.haengestellen.Add(new Haengestelle{x=i,z=1});Spielstand.Teste(kopie,s.hero);Check(kopie.haengestellen.Count==Fahrt.HaengestellenMax,"Obergrenze");
   kopie.haengestellen=null;Spielstand.Teste(kopie,s.hero);Check(kopie.haengestellen!=null&&kopie.haengestellen.Count==0,"Altstand ohne Liste");
   Log("Befreiprobe OK");Application.Quit(0);
 }
}
}
