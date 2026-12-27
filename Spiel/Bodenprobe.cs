using UnityEngine;
using System;
using System.IO;
using System.Collections;
namespace Aschflut {
// Ground weather of the Glockenbruch on the isolated demo profile of the
// test report folder. The main profile file must stay byte-identical.
public partial class Ablauf {
 bool Bodenstelle(Func<Vector4,bool> passt,out Vector2 stelle){
   var f=fahrt;var g=f.g;stelle=default;float best=float.MaxValue;
   for(float x=g.min.x;x<g.max.x;x+=2)for(float z=g.min.y;z<g.max.y;z+=2){
      var p=new Vector2(x,z);
      float d=(p-f.p.ort).sqrMagnitude;
      if(d>=best||!passt(bodenfeld.Nasse(g.Szene(p))))continue;
      if(!g.Frei(p,.35f,f.Offen)||auflage.Offen(g.Szene(p,1.894f*groesse),.139f*groesse)<.99f)continue;
      best=d;stelle=p;
   }
   return best<float.MaxValue;
 }
 void Bodenort(Vector2 p){
   var f=fahrt;f.p.ort=p;
   held.ort.position=f.g.Szene(p,-Auftritt.Grund*groesse);held.gewebe.Versetzen();
   InsBild(.1f,true);
 }
 void Bodenschritte(int n){
   var f=fahrt;
   for(int i=0;i<n;i++){
      for(int k=0;k<6;k++)f.Tick(Fahrt.Takt,Vector2.down);
      f.ausgabe.Clear();InsBild(6*Fahrt.Takt);
   }
 }
 IEnumerator Bodenprobe(){
   Bereit();ZumTitel();Bildgang();
   int nr=Mathf.Clamp(int.Parse(Arg("--person","0")),0,2);
   var profil=Spielstand.Pfad(nr);
   string Profilbild()=>File.Exists(profil)?File.ReadAllText(profil):null;
   var vorher=Profilbild();
   yield return Beleg("Titel");
   Prueftaste(KeyCode.Return);Bildgang();
   Check(ort==Ort.Wahl&&bruchDemo,"Demoeintrag");
   Prueftaste((KeyCode)((int)KeyCode.Alpha1+nr));yield return Beleg("Auswahl");
   Prueftaste(KeyCode.Return);yield return Beleg("Start");
   var f=fahrt;
   Check(f!=null&&f.g.Bruch&&Frei&&bodenfeld!=null,"Bodenwetter im Glockenbruch");
   Log("Kaskade "+(kaskade!=null?"aktiv":"ohne Daten"));
   Check(kaskade!=null||Resources.Load<TextAsset>("Shader/KaskadeFluss")==null,"Kaskade trotz Daten");

   // Sunny first start: nothing is wet before the first shower.
   f.k.zeit=20;InsBild(.1f,true);
   Check(draussen.regen==0&&bodenSchnee==0&&bodenfeld.Feuchte==0&&bodenfeld.Schneedecke==0&&bodenfeld.Abdruecke==0,"Trockener Anfang");
   f.k.zeit=100;InsBild(0,true);
   Check(draussen.regen>.8f&&bodenRegen>.8f&&draussen.temperatur>10,"Regen bei t=100");

   // Rain builds up gradually and never tints the world at once.
   f.k.zeit=84;InsBild(.25f,true);
   for(int i=0;i<56;i++){
      f.k.zeit+=.25f;InsBild(.25f);
      if(i==3)Check(bodenfeld.Feuchte<.2f,"Kein plötzlicher Nassfleck");
      if(i%8==0)yield return null;
   }
   Check(bodenfeld.Feuchte>.5f&&bodenfeld.Wasser>.02f&&bodenfeld.EintragLiter>1000,"Nasser Boden");
   Log($"Regen · Feuchte {bodenfeld.Feuchte:F2} · Pfütze {bodenfeld.Wasser:F2} · {bodenfeld.EintragLiter:F0} l");

   // Contacts in mud: heroine on foot and an external track via the hook.
   Check(Bodenstelle(w=>w.y>.5f&&w.z<.2f,out var nass),"Nasse Stelle zum Gehen");
   Bodenort(nass);
   Bodenschritte(24);
   Check(bodenfeld.Abdruecke>0&&bodenfeld.Spurtiefe>.05f&&bodenfeld.Faehrten[0]>0,"Spuren im Matsch");
   var weg=f.g.Szene(nass)+new Vector3(3,0,0);
   for(int i=0;i<24;i++){
      Bodenspur(7,weg+new Vector3(i*.45f,0,0),.25f,1,1);
      InsBild(.25f);
   }
   Check(bodenfeld.Faehrten[1]>0,"Spur von außen");
   Log($"Matsch · Abdrücke {bodenfeld.Abdruecke} · Tiefe {bodenfeld.Spurtiefe:F2} · Hirsch {bodenfeld.Faehrten[1]}");

   // The cold front: snow settles gradually and takes tracks.
   f.k.zeit=150;InsBild(.25f,true);
   for(int i=0;i<84;i++){
      f.k.zeit+=.25f;InsBild(.25f);
      if(i==3)Check(bodenfeld.Schneedecke<.3f,"Kein plötzlicher Schneefall");
      if(i%8==0)yield return null;
   }
   Check(draussen.temperatur<-.67f&&bodenSchnee>.3f&&bodenRegen==0,"Schneefall");
   Check(bodenfeld.Schneedecke>.3f,"Schneedecke wächst");
   Log($"Schnee · Decke {bodenfeld.Schneedecke:F2} · Wetter {draussen.temperatur:F1} °C");
   Check(Bodenstelle(w=>w.x>.3f,out var weiss),"Schneefläche");
   Bodenort(weiss);
   Bodenschritte(24);
   Check(bodenfeld.Abdruecke>0&&bodenfeld.Spurtiefe>.1f&&bodenfeld.Faehrten[0]>0,"Spuren im Schnee");

   // Jumps leave no contacts in the air and one landing afterwards.
   Bodensprung(true);
   Bodenschritte(10);
   // Only the heroine's own contacts count; NPCs and wildlife may keep printing.
   int luft=bodenfeld.HeldKontakte;
   Bodenschritte(10);
   Check(bodenfeld.HeldKontakte==luft,"Keine Spur in der Luft "+luft+" / "+bodenfeld.HeldKontakte);
   Bodensprung(false);
   Bodenschritte(1);
   Check(bodenfeld.HeldKontakte>luft,"Landeabdruck");

   // A paused game keeps its ground weather.
   f.k.zeit=170;InsBild(0,true);
   Prueftaste(KeyCode.Escape);
   Check(fenster=="pause","Pause");
   double eintrag=bodenfeld.EintragLiter,vorrat=bodenfeld.VorratLiter;float start=f.k.zeit;
   for(int i=0;i<10;i++){Bildgang(.12f);if(i%4==0)yield return null;}
   Check(f.k.zeit==start&&bodenfeld.EintragLiter==eintrag&&bodenfeld.VorratLiter==vorrat,"Boden steht in der Pause");
   Prueftaste(KeyCode.Escape);
   Check(fenster=="","Pause beendet");
   for(int i=0;i<40;i++){Bildgang(.12f);if(i%8==0)yield return null;}
   Check(f.k.zeit>start&&bodenfeld.EintragLiter>eintrag,"Boden läuft nach der Pause");

   // Save, leave, load: snow, moisture and tracks survive.
   float decke=bodenfeld.Schneedecke;int abdruecke=bodenfeld.Abdruecke;vorrat=bodenfeld.VorratLiter;
   Prueftaste(KeyCode.Escape);
   Check(fenster=="pause"&&Speichern(),"Pause und Sicherung");
   Check(!string.IsNullOrEmpty(f.k.bodenwetter)&&f.k.bodenwetter.Length<=BodenwetterSpeicher.Grenze,"Stand im Profil");
   Log("Stand "+f.k.bodenwetter.Length+" Zeichen");
   Heimseite();Bildgang();yield return null;Bildgang();
   Check(ort==Ort.Titel&&bodenfeld==null&&kaskade==null,"Aufgeräumt nach dem Titel");
   Check(Shader.GetGlobalVector("_BruchBodenKarte")==Vector4.zero,"Karte abgeräumt");
   Prueftaste(KeyCode.Return);Bildgang();Prueftaste((KeyCode)((int)KeyCode.Alpha1+nr));Bildgang();
   Prueftaste(KeyCode.Return);yield return Beleg("Fortsetzen");f=fahrt;
   Check(f!=null&&f.g.Bruch&&bodenfeld!=null,"Profil geladen");
   Check(bodenfeld.Schneedecke>.5f*decke&&bodenfeld.Abdruecke>0&&bodenfeld.Abdruecke<=abdruecke+8,"Boden geladen");
   Check(Mathf.Abs((float)(bodenfeld.VorratLiter-vorrat))<=.08*vorrat+1,"Menge geladen");
   Log($"Geladen · Decke {bodenfeld.Schneedecke:F2}/{decke:F2} · Abdrücke {bodenfeld.Abdruecke}/{abdruecke} · {bodenfeld.VorratLiter:F0}/{vorrat:F0} l");

   // Damaged records never replace the live state.
   float stand=bodenfeld.Schneedecke;
   bodenfeld.Laden("@@@");bodenfeld.Laden(new string('A',BodenwetterSpeicher.Grenze+1));
   Check(bodenfeld.Schneedecke==stand,"Defekter Stand ignoriert");

   // No ground weather in the duel.
   var duell=new Fahrt(nr,0,1,duell:true);Einschiffen(duell);
   Check(bodenfeld==null&&kaskade==null,"Duell ohne Bodenwetter");
   Check(vorher==Profilbild(),"Hauptprofil unverändert");
   Log("Bodenprobe OK "+nr);Application.Quit(0);
 }
}
}
