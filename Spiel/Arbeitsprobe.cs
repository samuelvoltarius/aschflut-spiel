using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Arbeitsprobe(){
   Bereit();ZumTitel();Bildgang();
   int nr=Clamp(int.Parse(Arg("--person","0")),0,2);
   yield return Beleg("Titel");
   Prueftaste(KeyCode.Return);Bildgang();
   Check(ort==Ort.Wahl&&bruchDemo,"Demoeintrag");
   Prueftaste((KeyCode)((int)KeyCode.Alpha1+nr));yield return Beleg("Auswahl");
   Check(kapitelWahl==2&&schwester==nr,"Demoauswahl");
   Prueftaste(KeyCode.Return);yield return Beleg("Start");
   var f=fahrt;
   Check(f!=null&&f.g.Bruch&&Frei&&Schulter,"Demo spielbereit");
   var w=schmiedewacht;
   Check(w!=null&&w.RatBereit&&w.RatRastpunkte>0,"Schmiedewacht mit Vesper");
   Check(w.SchmiedAktiv&&w.SchmiedSichtbar,"Schmied am Funkenamboss");
   Log(w.Befund);
   Check(f.k.gefahr==0&&Vector2.Distance(f.p.ort,w.RatHeim)>3.4f,"Spielerin außerhalb des Gesprächskreises");
   bool ImBild(Vector2 p,float hoch=1.05f,float rand=.09f){
      var v=cam.WorldToViewportPoint(f.g.Szene(p)+Vector3.up*hoch);
      return v.z>.2f&&v.x>rand&&v.x<1-rand&&v.y>rand&&v.y<1-rand;
   }
   string Sicht(Vector3 p){
      var v=cam.WorldToViewportPoint(p);
      return v.x.ToString("F2")+"/"+v.y.ToString("F2")+" Tiefe "+v.z.ToString("F1");
   }
   void Protokoll(string name){
      var c=cam.transform.position;var hm=w.HammerFigur.position;
      Log(name+": Kamera "+c.x.ToString("F2")+"/"+c.y.ToString("F2")+"/"+c.z.ToString("F2")
         +" · Vesper "+w.RatWelt.x.ToString("F2")+"/"+w.RatWelt.y.ToString("F2")+" im Bild "+Sicht(f.g.Szene(w.RatWelt)+Vector3.up*1.1f)
         +" · Schmied "+w.SchmiedWelt.x.ToString("F2")+"/"+w.SchmiedWelt.y.ToString("F2")+" im Bild "+Sicht(f.g.Szene(w.SchmiedWelt)+Vector3.up*1.05f)
         +" · Hammer "+hm.x.ToString("F2")+"/"+hm.y.ToString("F2")+"/"+hm.z.ToString("F2"));
   }
   void Richte(Vector2 ziel){
      float basis=Fahrt.Winkel(ziel-f.p.ort);
      foreach(float abw in new[]{.24f,.32f,-.24f,.14f,0f,.42f,-.34f}){
         f.p.winkel=basis+abw;
         StartKamera();InsBild(.04f,true);
         if(ImBild(ziel))return;
      }
      Check(false,"Ziel nicht im Bild");
   }
   void Setze(Vector2 p){
      f.Stopp();f.p.unterwegs=false;f.k.gefahr=0;f.k.heimkehr=0;f.p.ort=p;
      InsBild(.04f,true);
   }
   Protokoll("Start");
   // Vesper geht um ihren Schrein, solange die Spielerin am Altar steht.
   bool ging=false;var heim0=w.RatWelt;
   for(int i=0;i<700&&Vector2.Distance(w.RatWelt,heim0)<=.4f;i++){
      Bildgang(.05f);
      if(w.RatGeht&&!ging){
         ging=true;
         Log("Vesper geht ab "+f.k.zeit.ToString("F2")+" s · Ort "+w.RatWelt.x.ToString("F2")+" / "+w.RatWelt.y.ToString("F2"));
      }
      if(i%20==19)yield return null;
   }
   if(!ging||Vector2.Distance(w.RatWelt,heim0)<=.4f)Log("Vesper steht: "+w.Befund.Replace('\n',' '));
   Check(ging&&Vector2.Distance(w.RatWelt,heim0)>.4f,"Vesper geht um den Schrein");
   Check(Vector2.Distance(w.RatWelt,w.RatHeim)<=1.25f,"Vesper bleibt am Schrein");
   Richte(w.RatWelt);
   Check(ImBild(w.RatWelt,1.1f),"Vesper im Bild");
   yield return Beleg("Vesper");Protokoll("Vesper");
   // Am Amboss: Vesper kehrt bei Nähe zurück, Schmied arbeitet sichtbar.
   var amb=w.AmbossWelt;var hin=(f.g.altar.P-amb).normalized;
   Setze(f.g.Nahe(amb+hin*2.5f,.38f,f.Offen,f.p.ort));
   Check(Vector2.Distance(f.p.ort,w.RatHeim)<3.3f,"Spielerin nahe Vespers Schrein");
   bool heim=false;
   for(int i=0;i<140&&!heim;i++){
      Bildgang(.05f);
      heim=Vector2.Distance(w.RatWelt,w.RatHeim)<=.03f&&!w.RatGeht;
      if(i%20==19)yield return null;
   }
   Check(heim,"Vesper kehrt bei Nähe zum Schrein zurück");
   Check(w.SchmiedSichtbar,"Schmied sichtbar");
   Richte(w.AmbossWelt);
   Check(ImBild(w.AmbossWelt,.9f),"Amboss im Bild");
   yield return Beleg("Schmied");Protokoll("Schmied");
   int hits0=w.Hammerschlaege;var ham0=w.HammerFigur.position;var sm0=w.SchmiedWelt;
   float hammerWeg=0,smWeg=0;bool schlug=false,sahGeht=false,schlagBild=false,gangBild=false;
   for(int i=0;i<800;i++){
      Bildgang(.05f);
      if(w.HammerFigur)hammerWeg=Max(hammerWeg,Vector3.Distance(w.HammerFigur.position,ham0));
      smWeg=Max(smWeg,Vector2.Distance(w.SchmiedWelt,sm0));
      if(w.SchmiedGeht&&!sahGeht){
         sahGeht=true;
         Log("Schmied geht ab "+f.k.zeit.ToString("F2")+" s · "+w.SchmiedPhase+" · Ort "+w.SchmiedWelt.x.ToString("F2")+" / "+w.SchmiedWelt.y.ToString("F2"));
         if(!gangBild&&ImBild(w.SchmiedWelt)){
            gangBild=true;yield return Beleg("SchmiedGang");Protokoll("SchmiedGang");
         }
      }
      if(w.Hammerschlaege>hits0)schlug=true;
      if(w.SchmiedZustand==3&&w.Hammerschlaege>hits0&&!schlagBild){
         schlagBild=true;
         yield return Beleg("Schlag");Protokoll("Schlag");
      }
      if(schlagBild&&sahGeht&&w.Hammerschlaege>=hits0+2&&smWeg>.15f)break;
      if(i%20==19)yield return null;
   }
   Log("Schmied: "+w.SchmiedPhase+", Schläge "+hits0+" -> "+w.Hammerschlaege+", Hammerweg "+hammerWeg.ToString("F2")+" m, Weg "+smWeg.ToString("F2")+" m");
   Check(w.Hammerschlaege>=hits0+2&&schlug,"Schmied schlägt am Amboss");
   Check(hammerWeg>.12f,"Hammer bewegt sich");
   Check(sahGeht&&smWeg>.15f,"Schmied geht zwischen Feuer und Amboss");
   // Pause hält Zeit, Vesper, Schmied und Hammer an; danach läuft die Wacht weiter.
   Prueftaste(KeyCode.Escape);
   Check(fenster=="pause"&&Speichern(),"Pause und Sicherung");
   var zeitP=f.k.zeit;var ratP=w.RatWelt;var smP=w.SchmiedWelt;var hitP=w.Hammerschlaege;var zustP=w.SchmiedZustand;var hamP=w.HammerFigur.position;
   for(int i=0;i<24;i++)Bildgang(.05f);
   Check(fenster=="pause"&&f.k.zeit==zeitP&&w.RatWelt==ratP&&w.SchmiedWelt==smP&&w.Hammerschlaege==hitP&&w.SchmiedZustand==zustP&&w.HammerFigur.position==hamP,"Pause hält Zeit, Vesper, Schmied und Hammer an");
   yield return Beleg("Pause");Protokoll("Pause");
   Prueftaste(KeyCode.Escape);Check(fenster==""&&Frei,"Weiter nach Pause");
   bool laeuft=false;
   for(int i=0;i<240&&!laeuft;i++){
      Bildgang(.05f);
      laeuft=f.k.zeit>zeitP&&(w.Hammerschlaege>hitP||w.HammerFigur.position!=hamP||w.SchmiedWelt!=smP||w.SchmiedZustand!=zustP||w.RatWelt!=ratP);
      if(i%20==19)yield return null;
   }
   Check(laeuft,"Wacht läuft nach der Pause weiter");
   // Funkenamboss: E öffnet die Schmiede.
   Setze(f.g.Nahe(f.g.shrines[0].P,.37f,f.Offen,f.p.ort));
   Prueftaste(KeyCode.E);Bildgang();
   Check(fenster=="schmiede","Funkenamboss öffnet die Schmiede");
   yield return Beleg("Schmiede");
   Prueftaste(KeyCode.Escape);Check(fenster==""&&Frei,"Schmiede schließt");
   // Vesper: E gibt ihren Hinweis.
   Setze(f.g.Nahe(f.g.shrines[8].P,.37f,f.Offen,f.p.ort));
   Prueftaste(KeyCode.E);Bildgang();
   Check(fenster==""&&f.geselle.art=="point"&&!string.IsNullOrEmpty(f.geselle.text),"Vesper antwortet auf E");
   yield return Beleg("Hinweis");
   Log("Hinweis: "+f.geselle.text);
   // Vom Schrein weg: Vesper geht nach Gespräch und Pause wieder.
   Setze(f.g.Nahe(f.g.altar.P,.38f,f.Offen,f.p.ort));
   bool wieder=false;
   for(int i=0;i<600&&!wieder;i++){
      Bildgang(.05f);
      wieder=w.RatGeht&&Vector2.Distance(w.RatWelt,w.RatHeim)>.12f;
      if(i%20==19)yield return null;
   }
   if(!wieder)Log("Vesper steht: "+w.Befund.Replace('\n',' '));
   Check(wieder,"Vesper geht nach Gespräch und Pause wieder");
   Log("Vesper geht bei t="+f.k.zeit.ToString("F2")+" s wieder · "+w.RatWelt.x.ToString("F2")+" / "+w.RatWelt.y.ToString("F2"));
   Log("Arbeitsprobe OK "+nr+" · "+w.Befund.Replace('\n',' '));
   ZumTitel();Bildgang();yield return null;
   Application.Quit(0);
 }
}
}
