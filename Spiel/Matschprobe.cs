using UnityEngine;
using System.IO;
using System.Collections;
namespace Aschflut {
// Mud tracks in the Glockenbruch: real rain, tracks of heroine and four
// animal kinds, then the same saved state once with continuing rain and
// once with dry weather at the same step size.
public partial class Ablauf {
 float Matschmass(Vector3 start,float laenge){
   float summe=0;
   for(float x=0;x<=laenge;x+=.1f)for(int j=-3;j<=2;j++)
      summe+=bodenfeld.Probe(start+new Vector3(x,0,j*.1f)).w;
   return summe*.01f;
 }
 // The heroine walks on while the steps are made, so her prints lie along
 // the travelled segment (plus the forward foot offset), not at the start.
 float Matschheld(Vector2 von,Vector2 bis){
   float summe=0,weg=(bis-von).magnitude;
   var dir=weg>1e-4f?(bis-von)/weg:Vector2.up;
   var quer=new Vector2(dir.y,-dir.x);
   for(float t=-.5f;t<=weg+.7f;t+=.08f)for(int j=-6;j<=6;j++)
      summe+=bodenfeld.Probe(fahrt.g.Szene(von+dir*t+quer*(j*.08f))).w;
   return summe*.01f;
 }
 IEnumerator Matschprobe(){
   Bereit();ZumTitel();Bildgang();
   int nr=Mathf.Clamp(int.Parse(Arg("--person","0")),0,2);
   var profil=Spielstand.Pfad(nr);
   string Profilbild()=>File.Exists(profil)?File.ReadAllText(profil):null;
   var vorher=Profilbild();
   Prueftaste(KeyCode.Return);Bildgang();
   Check(ort==Ort.Wahl&&bruchDemo,"Matsch Demoeintrag");
   Prueftaste((KeyCode)((int)KeyCode.Alpha1+nr));Bildgang();
   Prueftaste(KeyCode.Return);yield return Beleg("Matsch_Start");
   var f=fahrt;
   Check(f!=null&&f.g.Bruch&&Frei&&bodenfeld!=null,"Matsch Bodenwetter");

   // Real rain first: the ground soaks gradually.
   f.k.zeit=20;InsBild(.1f,true);
   Check(bodenfeld.Abdruecke==0,"Matsch trockener Anfang");
   f.k.zeit=84;InsBild(.25f,true);
   for(int i=0;i<56;i++){f.k.zeit+=.25f;InsBild(.25f);if(i%8==0)yield return null;}
   Check(bodenfeld.Feuchte>.5f,"Matsch Boden nass "+bodenfeld.Feuchte);
   f.k.zeit=100;InsBild(0,true);
   Check(bodenRegen>.8f,"Matsch Regen läuft "+bodenRegen);

   // Tracks during the rain: heroine and four animal kinds, one lane each.
   Check(Bodenstelle(w=>w.y>.5f&&w.z<.2f,out var nass),"Matsch nasse Stelle");
   Bodenort(nass);
   var heldVon=f.p.ort;
   Bodenschritte(24);
   var heldBis=f.p.ort;
   Check(bodenfeld.HeldKontakte>0,"Matsch Heldinnenkontakte "+bodenfeld.HeldKontakte);
   var held0=f.g.Szene(nass);
   int[] arten={1,2,3,4};
   var bahn=new Vector3[4];
   for(int s=0;s<4;s++)bahn[s]=held0+new Vector3(3,0,-1.2f*(s+1));
   for(int i=0;i<24;i++){
      for(int s=0;s<4;s++)Bodenspur(11+s,bahn[s]+new Vector3(i*.45f,0,0),.25f,arten[s],1);
      InsBild(.25f);
   }
   var fae=bodenfeld.Faehrten;
   for(int s=0;s<4;s++)Check(fae[arten[s]]>0,"Matsch Spur Art "+arten[s]);
   Check(fae[0]>0,"Matsch Spur Heldin");
   float[] start=new float[4];
   for(int s=0;s<4;s++){start[s]=Matschmass(bahn[s],10.8f);Check(start[s]>0f,"Matsch Abdruck sichtbar Art "+arten[s]+" "+start[s]);}
   float heldStart=Matschheld(heldVon,heldBis);
   Check(heldStart>0f,"Matsch Heldinnenabdruck "+heldStart);

   // Pause: no decay without ticks.
   var vorPause=Matschmass(bahn[0],10.8f);
   for(int i=0;i<3;i++)InsBild(0f);
   Check(Mathf.Abs(Matschmass(bahn[0],10.8f)-vorPause)<1e-5f,"Matsch Pause altert nicht");

   // Same state, two weathers, same fixed step.
   string stand=bodenfeld.Speichern();
   Check(!string.IsNullOrEmpty(stand),"Matsch Zustand gesichert");
   var ende=new float[2];var probe=new float[2];
   for(int zweig=0;zweig<2;zweig++){
      if(zweig==1){bodenfeld.Laden(stand);Check(Mathf.Abs(Matschmass(bahn[0],10.8f)-start[0])<start[0]*.1f+.01f,"Matsch gleicher Start");}
      f.k.zeit=zweig==0?100:20;InsBild(0,true);
      if(zweig==0)Check(bodenRegen>.8f,"Matsch Regen weiter");else Check(bodenRegen==0f,"Matsch trocken "+bodenRegen);
      float vor=Matschmass(bahn[0],10.8f),erste=vor,maxSprung=0;bool mono=true;
      for(int i=1;i<=160;i++){
         InsBild(.25f);
         if(i%4==0){
            float jetzt=Matschmass(bahn[0],10.8f);
            if(jetzt>vor+.02f)mono=false;
            maxSprung=Mathf.Max(maxSprung,vor-jetzt);
            vor=jetzt;
         }
         if(i%16==0)yield return null;
      }
      ende[zweig]=Matschmass(bahn[1],10.8f);probe[zweig]=vor;
      Check(mono,"Matsch Zweig "+zweig+" nur abnehmend");
      Check(maxSprung<.4f*erste+.05f,"Matsch Zweig "+zweig+" ohne Springen "+maxSprung+" / "+erste);
      Log($"Matsch Zweig {zweig} · {erste:F2} → {vor:F2} · Hund {ende[zweig]:F2}");
   }
   Check(probe[1]>probe[0]+.05f*start[0],"Matsch Regen löscht schneller als Trockenheit "+probe[0]+" / "+probe[1]);
   Check(probe[0]<start[0],"Matsch Spuren verschwinden im Regen");
   Check(Profilbild()==vorher,"Matsch Hauptprofil unverändert");
   Log("Matschprobe OK");
   Application.Quit(0);
 }
}
}
