using UnityEngine;
using System.Collections;
namespace Aschflut {
public partial class Ablauf {
 // Neue Stickereirichtung: sieben Schnitte, drei Heldinnen, Vorder- und
 // Dreiviertelansicht, dunkles Oberteil, Creme und eine zweite Farbe sowie
 // ein Bewegungsblatt. Die deckende Unterlage bleibt in jedem Bild an.
 IEnumerator Ornamentprobe(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);versteckt=true;
   var schnitte=new[]{0,1,2,3,4,5,6};
   int bilder=0;
   for(int q=0;q<3;q++){
     if(rolle!=q)Modell(q);
     var h=held;h.schaden.reaktion=false;h.pflege.automatik=false;
     h.ruecken=false;h.tuell=.285f;h.farbe=q;
     h.lagen[0]=false;h.lagen[1]=true;h.lagen[2]=false;
     h.lagen[3]=false;h.lagen[4]=false;h.lagen[5]=false;
     h.Anziehen();boden=Sohlen();Ausschnitt(1,true);
     for(int i=0;i<3;i++)Rahmen(.032f,1440,900);
     yield return null;
     void Ornamentblick(float gier,float y=1.353f,float r=.238f,float z=.084f){
        PortraetBlick(h.ort.TransformPoint(new Vector3(0,y,z)),.033f,gier,r);
     }
     float gier=q==1?-.79f:.023f;
     using(var b=new Proben(480,560,4,2)){
       foreach(int k in schnitte){
         h.schnitt=k;h.Anziehen();h.futter.Tick();
         PruefeOrnament(h,k,q);
         Ornamentblick(gier);
         for(int i=0;i<3;i++)Rahmen(.032f,1440,900);
         yield return null;
         Ornamentblick(gier);
         b.Bild(cam,k);bilder++;
       }
       h.schnitt=1;h.lagen[0]=true;h.Anziehen();h.futter.Tick();
       PruefeOberteil(h,q);
       Ornamentblick(q==1?.023f:-.79f);
       for(int i=0;i<3;i++)Rahmen(.032f,1440,900);
       yield return null;
       Ornamentblick(q==1?.023f:-.79f);
       b.Bild(cam,7);bilder++;
       b.Sichern("Ornament"+q);
       int d1=b.Abweichung(1),d2=b.Abweichung(2);
       Log($"Ornamentvergleich {Daten.Namen[h.id]} · Schnitt 5 gegen 4 {d1} px · Schnitt 6 gegen 4 {d2} px");
       Check(d1>60&&d2>60,"Schnitte nicht unterscheidbar "+q);
       h.lagen[0]=false;h.Anziehen();
     }
     h.schnitt=6;h.lagen[0]=true;h.Anziehen();h.futter.Tick();
     Ornamentblick(q==1?.023f:-.79f);
     for(int i=0;i<3;i++)Rahmen(.032f,1440,900);
     yield return null;
     Foto("Ornament"+q+"_Dreiviertel",480,560);
     bilder++;
     h.lagen[0]=false;h.Anziehen();
   }
   string zug=null;
   using(var m=new Proben(240,280,7,3)){
     for(int q=0;q<3;q++){
       if(rolle!=q)Modell(q);
       var h=held;h.schaden.reaktion=false;h.pflege.automatik=false;
       h.ruecken=false;h.tuell=.285f;h.farbe=q;
       h.lagen[0]=false;h.lagen[1]=true;h.lagen[2]=false;
       h.lagen[3]=false;h.lagen[4]=false;h.lagen[5]=false;
       h.Anziehen();boden=Sohlen();Ausschnitt(1,true);
       if(zug==null)zug=OrnamentGang(h);
       for(int k=0;k<7;k++){
         h.schnitt=k;h.Anziehen();
         h.Pose(zug,.37f+.013f*k,.01666f,false,0);
         h.futter.Tick();
         for(int i=0;i<2;i++)Rahmen(.032f,1440,900);
         yield return null;
         PortraetBlick(h.ort.TransformPoint(new Vector3(0,1.353f,.084f)),.033f,.11f,.252f);
         m.Bild(cam,q*7+k);bilder++;
       }
     }
     m.Sichern("Ornament_Bewegung");
   }
   ZumTitel();Log($"Ornamentprobe · {bilder} Ansichten · sieben Schnitte mal drei Heldinnen");Application.Quit(0);
 }
 void PruefeOrnament(Spielerin h,int k,int farbe){
   Check(h.futter.oben==!h.lagen[0]&&h.futter.unten==!h.lagen[1]&&h.futter.netz.enabled==(h.futter.oben||h.futter.unten),"Unterwäsche folgt dem Kleid · Schnitt "+k);
   Check(!h.lagen[1]||!h.futter.mitte.ausgabe.enabled,"Steg unter Schärpe · Schnitt "+k);
   Check(h.stoff["lining"].GetFloat("_ZWrite")>.99f,"Unterlage nicht deckend · Schnitt "+k);
   var l=h.stoff["skin"].GetVector("_Lagen");
   Check(l.y==(h.lagen[1]?0:1)&&l.z==k,"Schnittbindung am Futter · "+k+" / "+l.z);
   Check(h.typ["Satinbahn.l"].enabled==h.lagen[0]&&h.typ["Satinbahn.r"].enabled==h.lagen[0],"Oberteilbindung · "+k);
   Check(h.typ["Gürtel"].enabled==h.lagen[1]&&h.typ["Innenfutter"].enabled==h.lagen[1],"Gürtelbindung · "+k);
   Check(h.pflege.baender[2].Sichtbar==(k!=4)&&h.pflege.baender[3].Sichtbar==(k!=4),"Schulterband am Schnitt "+k);
   Log($"Ornament · {Daten.Namen[h.id]} · Schnitt {k} · Farbe {farbe} · Lagen {l.x}/{l.y}/{l.z}");
 }
 void PruefeOberteil(Spielerin h,int farbe){
   Check(h.futter.oben==!h.lagen[0]&&h.futter.unten==!h.lagen[1]&&h.futter.netz.enabled==(h.futter.oben||h.futter.unten),"Keine Unterwäsche unter dunklem Oberteil");
   Check(h.typ["Satinbahn.l"].enabled&&h.typ["Satinbahn.r"].enabled,"Dunkles Oberteil nicht gebunden");
   bool deckend=h.stoff["lining"].GetFloat("_ZWrite")>.99f;
   Log($"Dunkles Oberteil · {Daten.Namen[h.id]} · Farbe {farbe} · deckend {deckend}");
 }
 string OrnamentGang(Spielerin h){
   var cs=h.rig.mass.clips;
   foreach(var c in cs){
     var n=c.name.ToLowerInvariant();
     if(n.Contains("geh")||n.Contains("lauf")||n.Contains("walk"))return c.name;
   }
   return cs.Length>0?cs[0].name:"ruhe";
 }
}
}
