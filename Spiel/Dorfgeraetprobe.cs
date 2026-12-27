using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
// --dorfgeraetprobe: Jägertasche, Löschbottich und Vespers Fässer, alt und neu im selben Bau. Es wird nichts gespeichert.
public partial class Ablauf {
 IEnumerator Dorfgeraetprobe(){
   Bereit();ZumTitel();Rahmen(.01f,1440,900);yield return null;int fehler=0;
   void Soll(bool gut,string was){if(!gut)fehler++;Log((gut?"OK ":"FEHLER ")+was);}
   Dinge.sofort=true;
   for(int neu=0;neu<2;neu++){
     Dinge.aus=neu==0;string vor=neu==0?"alt-":"neu-";gebiet=-1; // Welt neu stellen, damit die Umstellung greift
     var f=new Fahrt(0,0,2,6088227);f.s.modus=0;f.s.stil=2;Einschiffen(f);versteckt=true;yield return null;
     WetterZuruecksetzen();wetterModus=1;f.k.gegner.Clear();f.k.gefahr=0;var w=schmiedewacht;var an=f.g.shrines[5];
     f.p.ort=f.g.Nahe(an.P+new Vector2(3f,3f),.38f,f.Offen,f.p.ort);f.Stopp();
     void Blick(Vector3 von,Vector3 nach,float fov){cam.transform.position=von;cam.transform.LookAt(nach);cam.fieldOfView=fov;Effekte(.0001f);Dinge.Tick(cam);u.Anfang(1440,900,true);}
     for(int i=0;i<40;i++){Bildgang(.05f);if(i%10==9)yield return null;}
     var p=f.g.Szene(an.P);var hin=f.g.Szene(f.g.shrines[0].P)-p;hin.y=0;hin.Normalize();var quer=Vector3.Cross(Vector3.up,hin);
     foreach(float m in new[]{2.2f,10f}){Blick(p+hin*m+quer*(m*.22f)+Vector3.up*(m<3?1.35f:1.7f),p+Vector3.up*.62f,m<3?42:40);Foto(vor+"tasche-"+(int)m+"m",1440,900);}
     Soll(w!=null&&w.SchmiedAktiv,vor+"Schmied aktiv");
     // Nach dem Nehmen ist die Tasche weg, Klotz und Pfosten bleiben.
     f.p.ort=f.g.Nahe(an.P,.38f,f.Offen,f.p.ort);Soll(f.Interaktion(5)&&f.k.offen[5],vor+"Tasche genommen");
     for(int i=0;i<10;i++)Bildgang(.05f);yield return null;f.p.ort=f.g.Nahe(an.P+new Vector2(3f,3f),.38f,f.Offen,f.p.ort);f.Stopp();Bildgang(.01f);
     Blick(p+hin*2.2f+quer*.5f+Vector3.up*1.35f,p+Vector3.up*.62f,42);Foto(vor+"tasche-leer",1440,900);
     if(neu==1){
       var klotz=bau.wurzel.Find("Ding hackklotz");var tasche=bau.knoten[2546].Find("Ding jaegertasche");
       Soll(klotz&&klotz.gameObject.activeInHierarchy,"Klotz steht nach dem Nehmen");Soll(tasche&&!tasche.gameObject.activeInHierarchy,"Tasche ist nach dem Nehmen weg");
       Soll(GameObject.Find("Löschkübel/Ding loeschbottich"),"Löschbottich steht");
       Soll(GameObject.Find("Sortierkiste/Ding fass")||GameObject.Find("Sortierkiste/Ding fass_alt"),"Vespers Fässer stehen");
       Soll(GameObject.Find("Sortierkiste/Ding kiste_gross"),"Vespers Kisten stehen");
     }
     // Schmied beim Abschrecken, gleiche Stelle im Ablauf
     // Fehlen die neuen Modelle im Bau, wird wenigstens die Bewegung geprüft.
     if(neu==1){Log($"Tauchhub {w.Tauchhub:F3}");w.Tauchhub=.150f;}
     int k0=w.Kuehlungen;var spur=new System.Text.StringBuilder("Eisenspur mm (Spitze Abstand/Höhe/Rand):");float rand=float.PositiveInfinity,weit=rand;void Rand(){if(w.SchmiedZustand==5){rand=Min(rand,w.EisenUeberRand(.189f,.212f));weit=Min(weit,w.EisenUeberRand(.212f,.29f));var sp=w.EisenSpitze();spur.Append($" {sp.x*1000:F0}/{sp.y*1000:F0}/{w.EisenUeberRand(.189f,.212f)*1000:F0}");}}
     for(int i=0;i<8000&&!(w.SchmiedZustand==5&&w.Kuehlungen>k0);i++){Bildgang(w.SchmiedZustand==5?.01f:.05f);Rand();if(i%20==19)yield return null;}
     Soll(w.Kuehlungen>k0,vor+"Schmied löscht ab");for(int i=0;i<40;i++){Bildgang(.01f);Rand();}
     var kue=GameObject.Find("Löschkübel");if(kue){var q=kue.transform.position;var s=f.g.Szene(w.SchmiedWelt);var weg=q-s;weg.y=0;weg.Normalize();var seit=Vector3.Cross(Vector3.up,weg);
       Blick(q+weg*1.3f+seit*1.2f+Vector3.up*1.2f,q+Vector3.up*.35f,46);Foto(vor+"bottich",1440,900);Blick(q+weg*2.4f+seit*1.6f+Vector3.up*1.3f,s+Vector3.up*.9f,46);Foto(vor+"schmied",1440,900);}
     for(int i=0;i<400&&w.SchmiedZustand==5;i++){Bildgang(.01f);Rand();}Log(spur.ToString());Log($"Eisen über der Wasserlinie: am Rand {rand:F3} m, bis 0,29 m {weit:F3} m");if(neu==1)Soll(rand>.023f,"Eisen bleibt über dem 2 cm hohen Rand");
     var kiste=GameObject.Find("Ablagekiste");if(kiste){var q=kiste.transform.position;var h=f.g.Szene(w.RatHeim);var weg=q-h;weg.y=0;weg.Normalize();var seit=Vector3.Cross(Vector3.up,weg);
       Blick(h+weg*.5f+seit*2.6f+Vector3.up*1.35f,h+weg*.4f+Vector3.up*.85f,44);Foto(vor+"ablage",1440,900);}
     Log("Bestand "+Dinge.Bericht());ZumTitel();yield return null;yield return null;
   }
   Dinge.aus=Dinge.sofort=false;Log(fehler==0?"Dorfgerätprobe OK":"Dorfgerätprobe "+fehler+" Fehler");Application.Quit(fehler==0?0:1);
 }
}
}
