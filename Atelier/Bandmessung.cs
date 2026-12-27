using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // Bandmessung: prüft die Deckung des oberen Teils der unteren Lage unter dem Bund, von der
 // schmalen Unterwäschebrücke bis zum Bund. Die alte Probe (y .78 bis .91, nur Hautpunkte
 // mit Shader-Maske) maß den falschen Bereich: dort deckt die Maske ohnehin, und Hautpunkte
 // zwischen den Schenkeln gibt es nicht. Der Streifen knapp unter dem Bund (y .94 bis .98)
 // hängt allein an der Bahn des Zwickels (Futter trägt dort den Tüll). Gemessen wird deshalb
 // die auf die Frontebene projizierte Fläche der Bahn (Ruhekoordinaten, UV1 des Zwickelnetzes),
 // nicht einzelne Eckpunkte. Nur Diagnose, ändert nichts an Maske, Haut oder Schatten.
 const float BandUnten=.90f,BandRand=.006f,BandBreite=.02f,BandZelle=.002f;
 static float BandDreieck(Vector2 p,Vector3 a,Vector3 b,Vector3 c){
   float d=(b.y-c.y)*(a.x-c.x)+(c.x-b.x)*(a.y-c.y);
   if(Abs(d)<1e-12f)return -1;
   float u=((b.y-c.y)*(p.x-c.x)+(c.x-b.x)*(p.y-c.y))/d;
   float v=((c.y-a.y)*(p.x-c.x)+(a.x-c.x)*(p.y-c.y))/d;
   return Min(u,Min(v,1-u-v));
 }
 // Gleicher Raum (Ruhekoordinaten UV1): Zwickelnetz und Haut teilen dieselbe Quelle (Futter.Ausschnitt).
 // Vordere Hautfläche je Zelle = größtes z aller Hautdreiecke über (x,y); ersetzt den festen z-Filter.
 const float BandTiefe=.005f;
 static int BandIx(float x)=>RoundToInt((x+BandBreite)/BandZelle);
 static int BandIy(float y)=>RoundToInt((y-BandUnten)/BandZelle);
 static float[,] BandHaut(List<Vector3> haut,int[] tri){
   int nx=BandIx(BandBreite)+1,ny=BandIy(1.03f)+1;
   var z=new float[nx,ny];
   for(int i=0;i<nx;i++)for(int j=0;j<ny;j++)z[i,j]=float.NegativeInfinity;
   for(int t=0;t<tri.Length;t+=3){
     Vector3 a=haut[tri[t]],b=haut[tri[t+1]],c=haut[tri[t+2]];
     if(Min(a.y,Min(b.y,c.y))>1.04f||Max(a.y,Max(b.y,c.y))<BandUnten-.01f)continue;
     if(Min(a.x,Min(b.x,c.x))>BandBreite+.01f||Max(a.x,Max(b.x,c.x))<-BandBreite-.01f)continue;
     for(int i=0;i<nx;i++)for(int j=0;j<ny;j++){
       var p=new Vector2(i*BandZelle-BandBreite,BandUnten+j*BandZelle);
       if(BandDreieck(p,a,b,c)<-1e-4f)continue;
       z[i,j]=Max(z[i,j],BandHoehe(p,a,b,c));
     }
   }
   return z;
 }
 // z der Dreiecksebene über p (Schwerpunktkoordinaten in x,y).
 static float BandHoehe(Vector2 p,Vector3 a,Vector3 b,Vector3 c){
   float d=(b.y-c.y)*(a.x-c.x)+(c.x-b.x)*(a.y-c.y);
   float u=((b.y-c.y)*(p.x-c.x)+(c.x-b.x)*(p.y-c.y))/d;
   float v=((c.y-a.y)*(p.x-c.x)+(a.x-c.x)*(p.y-c.y))/d;
   return u*a.z+v*b.z+(1-u-v)*c.z;
 }
 // Zählt leere Zellen der Frontprojektion zwischen BandUnten und Bund; liefert auch die höchste gedeckte y in der Mitte.
 // Gedeckt = Bahndreieck über der Zelle, dessen z an dieser Stelle nicht mehr als BandTiefe hinter der Hautfläche liegt.
 static int BandLeer(int cut,List<Vector3> feld,int[] tri,float[,] haut,out float oberkante,out int zellen,out int zeigeShader,out int leerOhneFilter){
   int leer=0;zellen=0;zeigeShader=0;oberkante=0;leerOhneFilter=0;
   for(float x=-BandBreite;x<=BandBreite+1e-5f;x+=BandZelle){
     float bund=LueckeBund(cut,Abs(x),.1f)-BandRand;
     for(float y=BandUnten;y<bund;y+=BandZelle){
       zellen++;
       bool gedeckt=false,roh=false;
       var p=new Vector2(x,y);
       float flaeche=haut[BandIx(x),BandIy(y)];
       for(int j=0;j<tri.Length&&!gedeckt;j+=3){
         Vector3 a=feld[tri[j]],b=feld[tri[j+1]],c=feld[tri[j+2]];
         if(BandDreieck(p,a,b,c)<-1e-4f)continue;
         roh=true;
         if(BandHoehe(p,a,b,c)<flaeche-BandTiefe)continue;
         gedeckt=true;
       }
       // Diagnose: liegt über der Zelle überhaupt ein Bahndreieck? Trennt verdeckte Bahn von echter Lücke.
       if(!gedeckt&&!roh)leerOhneFilter++;
       if(gedeckt&&Abs(x)<.003f)oberkante=Max(oberkante,y);
       if(!gedeckt){
         leer++;
         if(LueckeMuster(cut,x,y,.1f,true).solid>0)zeigeShader++;
       }
     }
   }
   return leer;
 }
 IEnumerator Bandmessung(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
   versteckt=true;
   yield return null;
   string[] zustand={"vorher","nachher"};
   float[] winkel={Zwickel.AltWinkel,Zwickel.NeuWinkel};
   using(var tafel=new Proben(480,640,2,3)){
     int kachel=0;
     foreach(int q in new[]{1,0,2}){
       if(rolle!=q)Modell(q);
       var h=held;h.schaden.reaktion=false;h.pflege.automatik=false;h.farbe=1;h.ruecken=false;
       // Unterteil frei, Oberteil aus: jeder Schnitt wird frisch angezogen und gerendert.
       h.lagen[0]=false;h.lagen[1]=false;h.tuell=.285f;
       var hautUv=new List<Vector3>();h.rig.haut.sharedMesh.GetUVs(1,hautUv);
       var hautZ=BandHaut(hautUv,h.rig.haut.sharedMesh.triangles);
       foreach(int cut in new[]{0,1,2,3,4,5,6}){
         h.schnitt=cut;h.lagen[0]=false;h.lagen[1]=false;h.Anziehen();
         for(int s=0;s<2;s++){
           h.lagen[1]=false;h.futter.mitte.Anfang(winkel[s]);h.Anziehen();
           for(int i=0;i<6;i++)Rahmen(.032f,1440,900);
           yield return null;
           var uv=new List<Vector3>();var m=h.futter.mitte.Messung;m.GetUVs(1,uv);
           var tri=m.triangles;
           // Brücke (55×11) und vordere Platte (25×13) gemeinsam prüfen, keine Auswahl einschränken.
           const int R=11,V=54,PR=13,PV=24;int bruecke=(V+1)*R;
           Check(uv.Count==bruecke+(PV+1)*PR&&tri.Length==(V*(R-1)*6+PV*(PR-1)*6)&&System.Array.Exists(tri,x=>x>=bruecke),"Bandmessung: Gitter unvollständig "+cut);
           Check(h.schnitt==cut&&!h.lagen[1]&&h.futter.unten&&h.futter.mitte.ausgabe.enabled,"Bandmessung: Schnitt nicht eingerichtet "+cut);
           int leer=BandLeer(cut,uv,tri,hautZ,out float oben,out int zellen,out int schader,out int ohneFilter);
           float bund=LueckeBund(cut,0,.1f);
           Log($"Bandmessung {zustand[s]} {Daten.Namen[h.id]} Schnitt {cut} · leer {leer}/{zellen} (Shader deckt davon {schader}, ohne jede Bahn darüber {ohneFilter}) · Bahn bis y {oben:F3}, Bund {bund:F3}");
           if(s==1)Check(leer==0,$"Bandmessung: {leer} Zellen unter dem Bund ohne Bahn, Figur {q} Schnitt {cut}");
           // Verschiebung: Bahn bewegt sich mit der Haut, Gesamthöhe der animierten Oberkante nur protokolliert.
           var anim=m.vertices;float top=float.MinValue;
           for(int a=0;a<11;a++)top=Max(top,anim[a].y);
           Log($"Bandmessung {zustand[s]} {Daten.Namen[h.id]} animierte Oberkante (Welt) {top:F3} · Ruhe-Oberkante {uv[5].y:F3}");
           PortraetBlick(h.rig.Welt("neck_01")-Vector3.up*.55f,.1f,.6f,.2f);
           yield return null;
           tafel.Bild(cam,kachel++);
         }
         h.futter.mitte.Anfang(Zwickel.NeuWinkel);
       }
       h.lagen[0]=false;h.lagen[1]=false;h.schnitt=1;h.Anziehen();
     }
     tafel.Sichern("Bandmessung");
   }
   Log("Bandmessung fertig");
   ZumTitel();Application.Quit(0);
 }
}
}
