using System;
using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Kleiderprobe(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(0);versteckt=true;
   int pruefungen=0;
   for(int q=0;q<3;q++){
     if(rolle!=q)Modell(q);
     var h=held;
     foreach(int z in new[]{-1,0,1,2,3}){
       Array.Fill(h.kombination,z);
       for(int a=0;a<64;a++){
         for(int k=0;k<6;k++)h.lagen[k]=(a&(1<<k))!=0;
         h.ruecken=true;h.Anziehen();
         bool mantel=h.lagen[0],gurt=h.lagen[1],strumpf=h.lagen[4],schuh=h.lagen[5];
         bool doppelt=gurt&&mantel;
         bool B(string n)=>h.typ[n].enabled;
         bool Strick(string n)=>h.strick.stoff[(SkinnedMeshRenderer)h.typ[n]].ausgabe.enabled;
         foreach(var seite in new[]{".l",".r"}){
            Check(B("Sandale"+seite)==schuh&&B("Schuhriemen"+seite)==schuh,"Schuh und Riemen "+a);
            Check(B("Taillenband"+seite)==doppelt&&B("Taillenkette"+seite)==doppelt,"Taillensatz "+a);
            Check(B("Seitenkette"+seite)==doppelt,"Seitenschmuck "+a);
            Check(B("Satinbahn"+seite)==mantel&&B("Brustgurt"+seite)==mantel,"Oberteil "+a);
            Check(Strick("Strumpf"+seite)==strumpf&&Strick("Spitzenband"+seite)==strumpf,"Strümpfe "+a);
            Check(Strick("Vorderer Halter"+seite)==(gurt&&strumpf)&&Strick("Seitlicher Halter"+seite)==(gurt&&strumpf),"Halter "+a);
            Check(B("Oberer Riemen"+seite)==(gurt&&strumpf)&&B("Unterer Riemen"+seite)==(gurt&&strumpf),"Schenkelriemen "+a);
         }
         Check(B("Gürtelschnalle")==gurt&&B("Gürtel")==gurt&&B("Innenfutter")==gurt,"Grundschnitt "+a);
         // Unter getragenem Kleid liegt keine Unterwäsche: oben folgt dem Oberteil, unten der Schärpe.
         Check(h.futter.oben==!mantel&&h.futter.unten==!gurt&&h.futter.netz.enabled==(!mantel||!gurt),"Grundlage "+a);
         Check(!gurt||!h.futter.mitte.ausgabe.enabled,"Steg unter Schärpe "+a);
         foreach(var seite in new[]{".l",".r"})Check(B("Seitenriemen"+seite)==doppelt,"Seitenriemen "+a);
         foreach(var m in new[]{h.futter.netz.sharedMaterial,h.stoff["skin"],h.stoff["lining"],h.stoff["legs"]}){
            // Das Netzmaterial wird bei ausgeblendetem Futter nicht mehr beschrieben.
            if(m==h.futter.netz.sharedMaterial&&!h.futter.netz.enabled)continue;
            var lagen=m.GetVector("_Lagen");
            Check(lagen.x==(mantel?0:1)&&lagen.y==(gurt?0:1)&&lagen.z==h.schnitt,"Lagenvektor "+m.name+" "+a);
         }
         Check(h.stoff["lining"].GetFloat("_ZWrite")>.99f,"Deckende Grundlage "+a);
         Vector4 spur=h.pflege==null?Vector4.zero:h.pflege.sitz.spur;
         if(h.licht==Vector4.zero&&Max(spur.z,spur.w)<=0)for(int j=0;j<2;j++)Check(h.abdeckung.Schadhaft(j)==!mantel,"Schleier am intakten Kleid "+a);
         Check(h.abdeckung.innen.enabled,"Innenteil fehlt "+a);
         Check(!h.futter.mitte.ausgabe.enabled||h.futter.unten,"Steg ohne Unterlage "+a);
         Check(h.rig.haut.enabled,"Figur fehlt");
         foreach(var b in h.gewebe.bahnen)Check(b.ausgabe.enabled==h.lagen[b.lage],"Bahn "+b.name);
         pruefungen++;
       }
     }
     Array.Fill(h.kombination,-1);Array.Fill(h.lagen,true);h.ruecken=false;
     h.lagen[1]=h.lagen[2]=h.lagen[3]=false;
     using(var b=new Proben(365,412,4,1)){
      for(int k=0;k<4;k++){
        h.lagen[4]=(k&1)==1;h.lagen[5]=k>1;h.Anziehen();
        Ausschnitt(4,true);visier=zielWinkel=.71f;glatt=false;boden=Sohlen();
        for(int j=0;j<3;j++)Rahmen(.032f,1440,900);
        yield return null;
        Check(h.strick.seiten[0].strumpf.ausgabe.enabled==h.lagen[4]&&h.typ["Schuhriemen.l"].enabled==h.lagen[5],"Textil nach Update");
        b.Bild(cam,k);
      }
      b.Sichern("Schuhe"+q);
     }
     using(var b=new Proben(313,422,4,1)){
      for(int k=0;k<4;k++){
        h.lagen[0]=(k&1)==0;h.lagen[1]=(k&2)==0;h.ruecken=false;h.Anziehen();
        Ausschnitt(2,true);
        for(int j=0;j<5;j++)Rahmen(.033f,1440,900);
        PortraetBlick(h.ort.TransformPoint(new Vector3(0,1.173f,0)),.023f,.057f,.684f);
        yield return null;
        Check(h.futter.oben==!h.lagen[0]&&h.futter.unten==!h.lagen[1]&&h.futter.netz.enabled==(h.futter.oben||h.futter.unten),"Unterteil nach Update "+k);
        Check(h.futter.unten||!h.futter.mitte.ausgabe.enabled,"Steg ohne Unterlage nach Update "+k);
        Check(h.stoff["skin"].GetVector("_Lagen").x==(h.lagen[0]?0:1)&&h.stoff["skin"].GetVector("_Lagen").y==(h.lagen[1]?0:1),"Lagen nach Update "+k);
        Check(h.typ["Seitenriemen.l"].enabled==(h.lagen[0]&&h.lagen[1]),"Seitenriemen nach Update "+k);
        b.Bild(cam,k);
      }
      b.Sichern("Taillen"+q);
     }
   }
   ZumTitel();Log($"Anprobe · {pruefungen} Gruppen OK");Application.Quit(0);
 }
}
}
