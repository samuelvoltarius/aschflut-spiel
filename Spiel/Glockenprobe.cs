using UnityEngine;
using System.IO;
using System.Collections;
using System.Collections.Generic;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Glockenprobe(){
   Bereit();ZumTitel();Bildgang();
   int nr=Mathf.Clamp(int.Parse(Arg("--person","0")),0,2);
   var profil=Spielstand.Pfad(nr);
   string Profilbild()=>File.Exists(profil)?File.ReadAllText(profil):null;
   var vorher=Profilbild();
   yield return Beleg("Titel");
   Prueftaste(KeyCode.Return);Bildgang();
   Check(ort==Ort.Wahl&&bruchDemo,"Demoeintrag");
   Prueftaste((KeyCode)((int)KeyCode.Alpha1+nr));yield return Beleg("Auswahl");
   Check(kapitelWahl==2&&schwester==nr,"Demoauswahl");
   Prueftaste(KeyCode.Return);yield return Beleg("Start");
   var f=fahrt;
   Check(f!=null&&f.g.Bruch&&Frei&&Schulter,"Demo spielbereit");
   Check(f.k.gegner.Count>3&&f.g.bosses.Length==3,"Gegner geladen");
   var weg=new List<Vector2>();int anzahl=0;
   bool Ziel(Vector2 p,bool offen,float r)=>f.g.suche.Finde(f.p.ort,p,offen,weg)&&weg.Count>0&&Vector2.Distance(p,weg[weg.Count-1])<r;
   foreach(var a in f.g.shrines){if(Ziel(a.P,true,2.1f))anzahl++;else Log("Kein Pfad zu "+a.id+" "+a.name);}
   foreach(var a in f.g.bosses){
      bool frei=Ziel(f.g.zones[a.zone].P,false,1);
      Check(frei==(a.id!=2)&&Ziel(f.g.zones[a.zone].P,true,1),"Zugänge "+a.name);
   }
   Log("Zugänge geprüft, Punkte "+anzahl+"/"+f.g.shrines.Length);
   Prueftaste(KeyCode.M);yield return Beleg("Karte");
   Check(fenster=="karte"&&gefunden,"Karte");
   Prueftaste(KeyCode.Return);
   for(int i=0;i<80&&f.k.beute.Count<2;i++)Bildgang(.034f);
   Check(f.k.offen[5]&&f.k.beute.Count==2,"Jägertasche");
   for(int i=0;i<2;i++)Prueftaste(KeyCode.E);
   Check(f.s.Tasche==2,"Beute aufgenommen");
   Prueftaste(KeyCode.I);yield return Beleg("Tasche");
   Check(fenster=="sack","Inventar");
   Prueftaste(KeyCode.Escape);Prueftaste(KeyCode.V);Bildgang();
   Check(!Schulter,"Übersicht");Prueftaste(KeyCode.V);Bildgang();Check(Schulter,"Schulter");
   Prueftaste(KeyCode.Escape);yield return Beleg("Pause");
   Check(fenster=="pause"&&Speichern(),"Pause und Sicherung");
   Heimseite();Bildgang();yield return null;Bildgang();
   Check(ort==Ort.Titel,"Titel");
   Prueftaste(KeyCode.Return);Bildgang();Prueftaste((KeyCode)((int)KeyCode.Alpha1+nr));Bildgang();
   Prueftaste(KeyCode.Return);yield return Beleg("Fortsetzen");f=fahrt;
   Check(f!=null&&f.g.Bruch&&f.s.Tasche==2&&f.k.offen[5],"Profil geladen");
   Log("Start, Karte, Beute, Kamera, Pause und Fortsetzen OK");
   var start=f.p.ort;
   for(int i=0;i<54;i++)f.Tick(Fahrt.Takt,Vector2.down);
   Check(Vector2.Distance(f.p.ort,start)>1.1f,"Bewegen");
   Wache tier=null;
   foreach(var a in f.k.gegner)if(a.Boss<0&&!a.elite&&(tier==null||(a.ort-f.p.ort).sqrMagnitude<(tier.ort-f.p.ort).sqrMagnitude))tier=a;
   Check(tier!=null,"Ziel fehlt");
   f.p.ort=f.g.Nahe(tier.ort+new Vector2(0,3.8f),.39f,false,start);
   f.p.winkel=Fahrt.Winkel(tier.ort-f.p.ort);
   StartKamera();InsBild(.22f,true);
   var alt=tier.hp;
   for(int i=0;i<138&&tier.hp==alt;i++){
      f.Tick(Fahrt.Takt,default,false,true,false,tier.ort,tier.id);
      foreach(var v in f.ausgabe)Folgeimpuls(v);f.ausgabe.Clear();
      InsBild(Fahrt.Takt);Effekte(Fahrt.Takt);if(i%6==0)yield return null;
   }
   Check(tier.hp<alt,"Angriff auf "+tier.name);
   yield return Beleg("Kampf");
   Log("Angriff "+tier.name+" "+alt+" -> "+tier.hp);
   foreach(int boss in new[]{0,1,2}){
      var m=f.k.gegner.Find(a=>a.Boss==boss);
      Check(m!=null&&(boss<2||f.Offen),"Jagdfortschritt");
      f.Treffer(m,100000,0xffd385);
      var l=f.k.beute.Find(a=>a.teil.schmuck==boss*4+1);
      Check(l!=null&&f.k.tot[boss],"Bossbeute "+boss);
      f.p.ort=l.ort;
      Check(f.Nehme(l)&&f.Trage(l.teil),"Anlegen "+boss);
   }
   Check(f.k.gewonnen&&Speichern()&&Spielstand.Lade(nr,out _,true)?.Reise(2).gewonnen==true,"Abschluss laden");
   Check(vorher==Profilbild(),"Hauptprofil unverändert");
   Log("Glockenprobe OK "+nr);Application.Quit(0);
 }
}
}
