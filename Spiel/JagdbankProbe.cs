using UnityEngine;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
namespace Aschflut {
public partial class Ablauf {
 // Jagdbank im Demo-Spiel: Werkstoffe aus echten Kämpfen, Fehlkäufe, volle Tasche, Sicherung, Anlegen und Bedienung.
 IEnumerator JagdbankProbe(){
   Bereit();ZumTitel();Bildgang();
   int nr=Mathf.Clamp(int.Parse(Arg("--person","0")),0,2);
   Check(Test,"Nur im Prüfordner");
   string demo=Spielstand.Pfad(nr,true),haupt=Spielstand.Pfad(nr);
   string wurzel=Path.GetFullPath(report)+Path.DirectorySeparatorChar;
   Check(Path.GetFullPath(demo).StartsWith(wurzel,StringComparison.OrdinalIgnoreCase),"Testprofil im Prüfordner");
   string vorher=File.Exists(haupt)?File.ReadAllText(haupt):null;
   yield return Beleg("JagdTitel");
   Prueftaste(KeyCode.Return);Bildgang();
   Check(ort==Ort.Wahl&&bruchDemo,"Demoeintrag");
   Prueftaste((KeyCode)((int)KeyCode.Alpha1+nr));
   Check(kapitelWahl==2&&schwester==nr,"Demoauswahl");
   Prueftaste(KeyCode.Return);yield return Beleg("JagdStart");
   var f=fahrt;
   Check(f!=null&&f.g.Bruch&&f.g.bosses.Length==3&&Frei,"Demo spielbereit");
   Chronik s=f.s;
   var gebaut=new Fund[9];
   var fuell=new List<Fund>();

   int[] Beutel()=>(int[])s.vorrat.Clone();
   bool Gleich(int[] a,int[] b){
     if(a.Length!=b.Length)return false;
     for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
     return true;
   }
   void ZumAltar(){f.p.ort=f.g.altar.P;f.k.gefahr=0;f.k.heimkehr=0;}
   Wache Stell(int art,bool elite=false,bool ruf=false)=>f.Stelle(art,f.g.zones[0].P,0,elite,ruf);
   void Toete(Wache m){
     Check(f.Treffer(m,100000,0xffd385)==1&&m.hp<=0,"Treffer auf "+m.name);
     f.ausgabe.Clear();
   }
   void Farme(int r){
     int serie=Fahrt.JagdSerie(r);
     for(int n=0;n<40&&!f.JagdHat(r);n++){
       bool elite=s.vorrat[2*serie+1]<Fahrt.JagdStoff(r,2*serie+1);
       Toete(Stell(3*serie+n%3,elite));
     }
     Check(f.JagdHat(r),"Werkstoffe für Rezept "+r);
   }
   void Fuelle(){while(s.Tasche<Fahrt.Platz){var a=f.Wuerfle();s.besitz.Add(a);fuell.Add(a);}}
   void Leere(){s.besitz.RemoveAll(a=>fuell.Contains(a));fuell.Clear();}
   void Unveraendert(int[] vb,int saat,int folge,int anz,string was)=>
     Check(Gleich(vb,s.vorrat)&&s.seed==saat&&s.folge==folge&&s.besitz.Count==anz,was);
   void Gefertigt(int r,Fund neu,int[] vb,int tasche){
     Check(neu!=null&&s.Finde(neu.id)==neu,"Rezept "+r+" gefertigt");
     for(int i=0;i<6;i++)Check(vb[i]-s.vorrat[i]==Fahrt.JagdStoff(r,i),"Rezept "+r+" Abbuchung Stoff "+i);
     Check(s.Tasche==tasche+1,"Rezept "+r+" Taschenplatz");
     Check(neu.schmuck==r+1&&neu.slot==r%3&&neu.rank==4&&neu.set==Fahrt.JagdSet(r/3)&&neu.name==f.g.bosses[r/3].name+" · "+Fahrt.JagdSlots[r%3],"Rezept "+r+" Eigenschaften "+neu.name);
     Check(s.wunsch==r,"Rezept "+r+" gemerkt");
   }

   // Tabelle: jedes Teil verlangt nur Stoffe der eigenen Art
   for(int r=0;r<9;r++){
     int serie=r/3;
     for(int i=0;i<6;i++)Check((i/2==serie)==(f.Jagdbedarf(r,i)>0),"Bedarf "+r+"/"+i);
     Check(f.JagdQuelle(2*serie).Length>5&&f.JagdQuelle(2*serie+1).Length>5,"Quelle "+serie);
   }
   Check(f.JagdKosten(8).Contains("4 × Sichelhorn")&&f.JagdKosten(8).Contains("2 × Kronensplitter"),"Kostentext "+f.JagdKosten(8));
   Check(s.vorrat.Length==6&&Array.TrueForAll(s.vorrat,v=>v==0),"Leerer Beutel");

   // Echter Kampf mit einem Tier der Szene
   ZumAltar();
   Wache tier=null;
   foreach(var a in f.k.gegner)if(a.Boss<0&&!a.elite&&!a.ruf&&a.hp>0&&(tier==null||(a.ort-f.p.ort).sqrMagnitude<(tier.ort-f.p.ort).sqrMagnitude))tier=a;
   Check(tier!=null,"Echter Gegner fehlt");
   var start=f.p.ort;int art0=2*(tier.k/3);
   f.p.ort=f.g.Nahe(tier.ort+new Vector2(0,3.8f),.39f,false,start);
   f.p.winkel=Fahrt.Winkel(tier.ort-f.p.ort);
   StartKamera();InsBild(.22f,true);
   tier.hp=1;var vor=Beutel();
   for(int i=0;i<400&&tier.hp>0;i++){
     f.p.hueter=5;f.p.hp=f.fx.hp;
     f.Tick(Fahrt.Takt,default,false,true,false,tier.ort,tier.id);
     foreach(var v in f.ausgabe)Folgeimpuls(v);f.ausgabe.Clear();
     InsBild(Fahrt.Takt);Effekte(Fahrt.Takt);if(i%6==0)yield return null;
   }
   Check(tier.hp<=0&&s.vorrat[art0]>=vor[art0]+1,"Kampf bucht Artstoff "+tier.name);
   Log("Echter Kampf "+tier.name+" -> "+Fahrt.Jagdstoffe[art0]+" "+s.vorrat[art0]);
   s.vorrat=new int[6];ZumAltar();f.p.hueter=0;

   // Fehlkäufe ohne Werkstoffe
   {
     var vb=Beutel();int saat=s.seed,folge=s.folge,anz=s.besitz.Count;
     Check(!f.JagdHat(8)&&!f.JagdKann(8)&&f.Jagdschmiede(8)==null,"Ohne Stoffe");
     Check(f.Jagdschmiede(-1)==null&&f.Jagdschmiede(9)==null&&f.Jagdzeigen(9)==null&&f.Jagdzeigen(-1)==null,"Ungültiges Rezept");
     Check(f.Jagdzeigen(8)!=null&&f.Jagdzeigen(8).name==f.JagdName(8),"Vorschau ohne Stoffe");
     Unveraendert(vb,saat,folge,anz,"Fehlkauf ohne Stoffe verändert Zustand");
   }

   // Artstoffe nach Gegnerart: normal, Elite, Ruf, doppelter Tod
   for(int k0=0;k0<9;k0++){
     int a0=2*(k0/3);
     var v0=Beutel();var m=Stell(k0);Toete(m);var v1=Beutel();
     for(int i=0;i<6;i++)Check(v1[i]-v0[i]==(i==a0?1:0),"Gegner "+m.name+" Stoff "+i);
     v0=v1;m=Stell(k0,true);Toete(m);v1=Beutel();
     for(int i=0;i<6;i++)Check(v1[i]-v0[i]==(i==a0||i==a0+1?1:0),"Elite "+m.name+" Stoff "+i);
     v0=v1;m=Stell(k0,false,true);Toete(m);
     Check(Gleich(v0,s.vorrat),"Ruf "+m.name+" bucht nichts");
     Check(f.Treffer(m,100000,0xffd385)==0&&Gleich(v0,s.vorrat),"Doppelter Tod "+m.name);
   }

   // Bedingungen: weit weg, Gefahr, volle Tasche, letzter freier Platz
   Farme(0);ZumAltar();
   {
     var vb=Beutel();int saat=s.seed,folge=s.folge,anz=s.besitz.Count;
     f.p.ort=f.g.altar.P+new Vector2(30,0);
     Check(!f.Daheim&&!f.JagdKann(0)&&f.Jagdschmiede(0)==null,"Nicht daheim");
     ZumAltar();f.k.gefahr=1;
     Check(!f.JagdKann(0)&&f.Jagdschmiede(0)==null,"Im Kampf");
     f.k.gefahr=0;
     Fuelle();anz=s.besitz.Count;folge=s.folge;saat=s.seed;
     Check(s.Tasche==Fahrt.Platz&&f.JagdHat(0)&&!f.JagdKann(0)&&f.Jagdschmiede(0)==null,"Volle Tasche");
     Unveraendert(vb,saat,folge,anz,"Volle Tasche bucht Stoffe oder Würfe");
     s.besitz.Remove(fuell[0]);fuell.RemoveAt(0);
     var pre=f.Jagdzeigen(0);
     Check(s.seed==saat&&s.folge==folge,"Vorschau verbraucht Zufall");
     int tasche=s.Tasche;var neu=f.Jagdschmiede(0);
     Gefertigt(0,neu,vb,tasche);
     Check(pre.id==neu.id&&pre.Guete==neu.Guete&&pre.name==neu.name&&string.Join(",",pre.arten)==string.Join(",",neu.arten)&&string.Join(",",pre.basis)==string.Join(",",neu.basis),"Vorschau gleich Ergebnis");
     Farme(0);ZumAltar();vb=Beutel();saat=s.seed;folge=s.folge;anz=s.besitz.Count;
     Check(s.Tasche==Fahrt.Platz&&f.Jagdschmiede(0)==null,"Wieder voll");
     Unveraendert(vb,saat,folge,anz,"Zweiter Versuch bei voller Tasche");
     Leere();
   }
   s.vorrat=new int[6];

   // Alle neun Teile
   for(int r=0;r<9;r++){
     Farme(r);ZumAltar();
     var vb=Beutel();int tasche=s.Tasche;
     gebaut[r]=f.Jagdschmiede(r);Gefertigt(r,gebaut[r],vb,tasche);
     int[] nach=Beutel();
     if(!f.JagdHat(r)){
       int saat=s.seed,folge=s.folge,anz=s.besitz.Count;
       Check(f.Jagdschmiede(r)==null,"Keine Gratisumwandlung "+r);Unveraendert(nach,saat,folge,anz,"Gratisumwandlung "+r);
     }
   }
   Spielstand.Teste(s,s.hero);
   {
     var sicher=Beutel();bool abgelehnt=false;
     s.vorrat=null;Spielstand.Teste(s,s.hero);
     Check(s.vorrat.Length==6&&Array.TrueForAll(s.vorrat,v=>v==0),"Altstand ohne Beutel");
     s.vorrat[3]=-1;
     try{Spielstand.Teste(s,s.hero);}catch(InvalidDataException){abgelehnt=true;}
     Check(abgelehnt,"Negativer Werkstoff muss abgelehnt werden");
     s.vorrat=sicher;Spielstand.Teste(s,s.hero);
   }

   // Bedienung in der Schmiede
   s.vorrat=new int[6];Farme(4);ZumAltar();
   Fenster("schmiede");Bildgang();
   Check(fenster=="schmiede"&&!JagdbankOffen,"Schmiede offen");
   yield return Beleg("JagdSchmiede");
   KlickAuf("Jagdbank");
   Check(JagdbankOffen,"Jagdbank-Knopf");
   KlickAuf(f.JagdKosten(4));
   Check(s.wunsch==4,"Rezept wählen");
   yield return Beleg("JagdBank");
   {
     var vb=Beutel();int tasche=s.Tasche,anz=s.besitz.Count;
     KlickAuf("Schmieden");
     Check(JagdMeldung!=null&&JagdMeldung.Contains(f.JagdName(4)),"Rückmeldung nach dem Schmieden");
     var neu=s.besitz[s.besitz.Count-1];
     Gefertigt(4,neu,vb,tasche);
     Check(Spielstand.Lade(nr,out string lf,true)?.Finde(neu.id)?.schmuck==5,"Sofort gesichert "+lf);
     yield return Beleg("JagdGeschmiedet");
     s.vorrat=new int[6];vb=Beutel();anz=s.besitz.Count;int saat=s.seed,folge=s.folge;
     KlickAuf("Schmieden");
     Unveraendert(vb,saat,folge,anz,"Knopf ohne Stoffe wirkt");
     Farme(4);ZumAltar();Fuelle();vb=Beutel();anz=s.besitz.Count;saat=s.seed;folge=s.folge;
     KlickAuf("Schmieden");
     Unveraendert(vb,saat,folge,anz,"Knopf bei voller Tasche wirkt");
     yield return Beleg("JagdVoll");
     Leere();
     KlickAuf("Zurück zur Schmiede");
     Check(!JagdbankOffen&&JagdMeldung==null,"Zurück zur Schmiede");
   }
   Fenster("");s.vorrat=new int[6];

   // Anlegen, Speichern, Neustart über den Titel (mit gefülltem Beutel)
   foreach(int r in new[]{0,4,8})Check(f.Trage(gebaut[r])&&s.aktiv[r%3]==gebaut[r].id,"Anlegen Rezept "+r);
   Farme(1);
   var stand=Beutel();Check(!Array.TrueForAll(stand,v=>v==0),"Beutel gefüllt vor dem Speichern");int wunsch=s.wunsch,tasche0=s.Tasche;var aktiv=(int[])s.aktiv.Clone();
   ZumAltar();Prueftaste(KeyCode.Escape);
   Check(fenster=="pause"&&Speichern(),"Pause und Sicherung");
   Heimseite();Bildgang();yield return null;Bildgang();
   Check(ort==Ort.Titel,"Titel");
   Prueftaste(KeyCode.Return);Bildgang();Prueftaste((KeyCode)((int)KeyCode.Alpha1+nr));Bildgang();
   Prueftaste(KeyCode.Return);yield return Beleg("JagdFortsetzen");
   f=fahrt;Check(f!=null&&f.g.Bruch,"Profil geladen");s=f.s;
   Check(Gleich(stand,s.vorrat)&&s.wunsch==wunsch&&s.Tasche==tasche0&&Gleich(aktiv,s.aktiv),"Beutel, Auswahl und Ausrüstung bleiben");
   foreach(int r in new[]{0,4,8}){
     var g=s.Finde(gebaut[r].id);
     Check(g!=null&&g.schmuck==r+1&&g.slot==r%3&&g.rank==4&&s.aktiv[r%3]==g.id,"Teil nach Laden "+r);
   }
   ZumAltar();Check(f.JagdHat(1),"Geladene Stoffe reichen für Rezept 1");
   var vn=Beutel();int tn=s.Tasche;
   var nach1=f.Jagdschmiede(1);Gefertigt(1,nach1,vn,tn);
   s.vorrat=new int[6];

   // Bossbeute: Teil und Stoffe, kein Doppelbuchen
   for(int b=0;b<3;b++){
     var m=f.k.gegner.Find(a=>a.Boss==b&&a.hp>0);
     Check(m!=null&&(b<2||f.Offen),"Boss "+b);
     var v0=Beutel();
     Check(f.Treffer(m,100000,0xffd385)==1&&f.k.tot[b],"Bossfall "+b);f.ausgabe.Clear();
     var v1=Beutel();
     for(int i=0;i<6;i++)Check(v1[i]-v0[i]==(i==2*b?2:i==2*b+1?3:0),"Bossstoff "+b+"/"+i);
     var l=f.k.beute.Find(a=>a.teil.schmuck==4*b+1);
     Check(l!=null&&l.teil.slot==b&&l.teil.rank==4,"Bossteil bleibt "+b);
     Check(f.Treffer(m,100000,0xffd385)==0&&Gleich(v1,s.vorrat),"Doppelter Bosstod "+b);
     f.p.ort=l.ort;
     Check(f.Nehme(l)&&f.Trage(l.teil)&&s.aktiv[b]==l.teil.id,"Bossteil anlegen "+b);
   }
   Check(f.k.gewonnen&&Speichern(),"Abschluss sichern");
   var geladen=Spielstand.Lade(nr,out string fehler,true);
   Check(geladen!=null&&Gleich(geladen.vorrat,s.vorrat)&&geladen.besitz.Count==s.besitz.Count&&Gleich(geladen.aktiv,s.aktiv),"Abschluss laden "+fehler);
   Check(vorher==(File.Exists(haupt)?File.ReadAllText(haupt):null),"Hauptprofil unverändert");
   Log("JagdbankProbe OK "+nr);Application.Quit(0);
 }
}
}
