using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Bühne der Charaktererstellung: die echte Spielwelt mit der echten Figur, ohne Gegner, ohne Uhr, ohne Spielstand.
// Die Fahrt läuft als Probe; Spielstand.Speichere schreibt Proben nie.
public partial class Ablauf {
 float erWinkel,erNeig,erWeite,erWinkelZiel,erNeigZiel,erWeiteZiel,erDrehung,erUhr,erVersatz;
 Vector3 erBlick;bool erSpringt=true;
 string erPose="ruhe";float erPoseZeit;
 void ErWelt(int gebietNr,int profil,Eigenfigur g){
   var f=new Fahrt(profil<3?profil:1,0,gebietNr,6088227){probe=true}; // probe erst danach: der Übungsweg des Konstruktors führt immer in den Hafen
   f.s.figurenId=Reisegesicht.Id(profil);f.s.gestalt=g?.Kopie();
   Einschiffen(f);f.k.gegner.Clear();f.k.gefahr=0;ort=Ort.Erstellung;
 }
 // Lichtstimmung über die gemeinsame Weltuhr; die Uhr selbst steht, nur Flammen und Laub laufen weiter.
 void ErTick(float dt,float weltzeit,Vector2 platz,float gesicht){
   var f=fahrt;erUhr+=dt;f.k.zeit=weltzeit+.5f*Sin(erUhr*.2f);zeit=f.k.zeit;
   f.p.ort=platz;f.p.winkel=gesicht;f.p.tempo=0;
   weltstream?.Tick(platz);siedlungsansicht?.Aktualisieren();VorDemSchritt();held.wetter.wind=Min(held.wetter.wind,.25f);held.wetter.regen=0;
   held.ort.SetPositionAndRotation(f.g.SzeneSpieler(platz,-Auftritt.Grund*held.ort.localScale.y),Quaternion.Euler(0,180-gesicht*Rad2Deg+erDrehung,0));
   erPoseZeit+=dt;held.Pose(erPose,erPoseZeit,dt);
   jagdruestung?.Tick(erUhr);falkBild?.Tick();falkSatz?.Tick();
   ErKamera(dt);spielMitte=held.ort.position+Vector3.up*.9f;
   bau.Sicht(spielMitte,cam.transform.position,f.g.Meer,Truhe,f.Offen,dt,erUhr,f.e.ringe,f.k.gewonnen,true);
   licht.Tick(f.k.zeit,spielMitte);ErNebel(dt);Shader.SetGlobalFloat("_Clock",erUhr);Wetterfeld(dt);
   hain?.Tick(dt,draussen.wind,bodenRegen,cam);brandstoff?.Tick(0,draussen.wind,0,draussen.feuchte,f.k.zeit);
   uferleben?.Tick(dt,cam);uferinsekten?.Tick(dt,cam);umwuchs?.Tick(dt,cam);
   if(!Test)hain?.Sicht(cam);weltpflanzen?.Sicht(cam);spiegel.Tick();
 }
 void ErKamera(float dt){
   float k=erSpringt?1:1-Exp(-dt*5.5f);
   erWinkel+=DeltaAngle(erWinkel*Rad2Deg,erWinkelZiel*Rad2Deg)*Deg2Rad*k;erNeig=Lerp(erNeig,erNeigZiel,k);erWeite=Lerp(erWeite,erWeiteZiel,k);erSpringt=false;
   float fov=Lerp(14f,29,InverseLerp(.3f,1.2f,erWeite));
   var rechts=new Vector3(Cos(erWinkel),0,Sin(erWinkel));
   PortraetBlick(erBlick+rechts*(erVersatz*erWeite*held.ort.localScale.y),erNeig,erWinkel,erWeite*held.ort.localScale.y,fov);
 }
}
}
