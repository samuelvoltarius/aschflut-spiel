using System.Collections;
using UnityEngine;
namespace Aschflut {
// Regressionstest der Tierwelt im Glockenbruch: Besatz über alle 32 Zonen,
// Bewegung, Scheu vor Spielerin und Gegner sowie Tierfährten im Bodenwetter.
// Läuft auf einer eigenen Fahrt und schreibt nicht in Spielstände.
public partial class Ablauf {
 IEnumerator Tierspurprobe(){
   var f=new Fahrt(0,0,2);
   var g=f.g;
   Check(g.Bruch&&g.zones.Length>=Gebietswechsel.ZonenNeu,"Tierspurprobe braucht den erweiterten Glockenbruch");
   var tal=new TalfaunaTal(f,(a,b,r)=>false);
   yield return null;

   // 1. Bestand: alle drei Arten, verteilt über alte und neue Zonen.
   int[] proZone=new int[g.zones.Length];bool[] artDa=new bool[3];
   foreach(var t in tal.tiere){
      int z=g.Bezirk(t.heim);
      if(z>=0&&z<proZone.Length)proZone[z]++;
      if(t.art>=0&&t.art<3)artDa[t.art]=true;
   }
   int bewohnt=0;foreach(int n in proZone)if(n>0)bewohnt++;
   int neue=0;for(int z=Gebietswechsel.ZonenAlt;z<proZone.Length;z++)if(proZone[z]>0)neue++;
   Check(artDa[0]&&artDa[1]&&artDa[2],"Vögel, Hasen oder Falter fehlen");
   Check(tal.tiere.Count>=90,"Tierbestand zu klein: "+tal.tiere.Count);
   Check(bewohnt>=Gebietswechsel.ZonenNeu-4,"Bewohnte Zonen "+bewohnt+"/"+g.zones.Length);
   Check(neue>=Gebietswechsel.ZonenNeu-Gebietswechsel.ZonenAlt-2,"Neue Zonen besiedelt "+neue);
   Log($"Tierspurprobe · {tal.tiere.Count} Tiere in {bewohnt}/{g.zones.Length} Zonen");

   // 2. Bewegung: innerhalb von 24 Sekunden verlassen viele Tiere ihren Platz.
   int anzahl=tal.tiere.Count;
   var start=new Vector2[anzahl];
   for(int i=0;i<anzahl;i++)start[i]=tal.tiere[i].ort;
   for(int s=0;s<480;s++)tal.Schritt(f,.05f);
   int bewegt=0;float weit=0;
   for(int i=0;i<anzahl;i++){
      float d=(tal.tiere[i].ort-start[i]).magnitude;
      if(d>.35f)bewegt++;
      if(d>weit)weit=d;
   }
   Check(bewegt>=anzahl/3,"Kaum Bewegung: "+bewegt+"/"+anzahl);
   Log($"Tierspurprobe · bewegt {bewegt}/{anzahl} · weiteste {weit:F1} m");
   yield return null;

   // 3. Scheu: Annäherung lässt Vögel auffliegen und Hasen fliehen.
   int fluege=0,fluchten=0;
   foreach(var t in tal.tiere){
      if(t.art<0||t.art>1||t.unterwegs)continue;
      bool vogel=t.art==0;
      if(vogel&&fluege>=2)continue;
      if(!vogel&&fluchten>=2)continue;
      var alt=f.p.ort;
      f.p.ort=t.ort+Fahrt.Richtung(t.winkel+.37f)*.41f;
      bool ausgeloest=false;
      for(int s=0;s<90;s++){
         tal.Schritt(f,.05f);
         if(t.unterwegs&&t.flieht&&(vogel?t.fliegt:true)){ausgeloest=true;break;}
      }
      f.p.ort=alt;
      if(ausgeloest){if(vogel)fluege++;else fluchten++;}
      if(fluege>=2&&fluchten>=2)break;
   }
   Check(fluege>=1,"Kein Vogel fliegt bei Annäherung auf");
   Check(fluchten>=1,"Kein Hase flieht bei Annäherung");
   Log($"Tierspurprobe · Aufflüge {fluege} · Fluchten {fluchten}");

   // 4. Ein Gegner in der Nähe scheucht Vögel ebenso auf.
   Wache feind=null;
   foreach(var m in f.k.gegner)if(m.hp>0&&m.Boss<0){feind=m;break;}
   Check(feind!=null,"Kein Gegner für die Reizprobe");
   int reagiert=0;
   foreach(var t in tal.tiere){
      if(t.art!=0||t.unterwegs)continue;
      var altOrt=f.p.ort;var altFeind=feind.ort;float altRitt=feind.ritt;bool altBewegt=feind.bewegt;
      f.p.ort=t.heim+new Vector2(80,80);
      feind.ort=t.ort+Fahrt.Richtung(t.winkel+2.1f)*.55f;feind.ritt=0;feind.bewegt=false;
      bool wich=false;
      for(int s=0;s<90;s++){
         tal.Schritt(f,.05f);
         if(t.aufmerksam>0||t.unterwegs&&t.flieht){wich=true;break;}
      }
      f.p.ort=altOrt;feind.ort=altFeind;feind.ritt=altRitt;feind.bewegt=altBewegt;
      if(wich)reagiert++;
      if(reagiert>=2)break;
   }
   Check(reagiert>=1,"Tiere reagieren nicht auf Gegner");
   Log($"Tierspurprobe · Gegnerreiz {reagiert}");

   // 5. Tierfährten: Vogelfuß (Art 3) und Hasenspur (Art 4) landen im Boden.
   using(var boden=new Bodenwetter(f,null,null)){
      int vogelNr=-1,haseNr=-1;
      for(int i=0;i<anzahl;i++){
         if(tal.tiere[i].art==0&&vogelNr<0)vogelNr=i;
         if(tal.tiere[i].art==1&&haseNr<0)haseNr=i;
      }
      Check(vogelNr>=0&&haseNr>=0,"Vogel oder Hase für die Fährte fehlt");
      // Frischer Schnee im Kältefall: ohne nassen oder verschneiten Boden gibt es keine Abdrücke.
      // Schneedecke ist nur der dickste Fleck; die Fährtenfläche braucht (Nasse.x>.35) breit liegenden Schnee.
      for(int s=0;s<240&&boden.Schneedecke<=1f;s++){
         boden.Tick(f,null,.25f,0,1,-6,0,0);
         if(s%4==3)yield return null;
      }
      Check(boden.Schneedecke>.3f,"Tierspurprobe: kein Schnee im Bodenwetter "+boden.Schneedecke.ToString("F2"));
      // Gehspur nur auf verschneiter Fläche innerhalb der Wetterkarte (Ost -208..208, Nord -176..240 = Spielkoordinate y -240..176).
      bool SchneeSpur(TalfaunaTier t,out Vector2 anfang,out Vector2 richtung){
         anfang=t.heim;richtung=Vector2.right;float best=float.MaxValue;bool da=false;
         for(float x=Mathf.Max(g.min.x,-200);x<Mathf.Min(g.max.x,200);x+=3)
            for(float z=Mathf.Max(g.min.y,-232);z<Mathf.Min(g.max.y,168);z+=3){
               var p=new Vector2(x,z);float d=(p-t.heim).sqrMagnitude;
               if(d>=best)continue;
               bool ok=true;
               for(int s=0;s<=40&&ok;s+=8){
                  var q=p+Vector2.right*(s*.12f);
                  ok=g.Frei(q,.2f,f.Offen)&&boden.Nasse(g.Szene(q)).x>.35f;
               }
               if(ok){best=d;anfang=p;da=true;}
            }
         return da;
      }
      foreach(int nr in new[]{vogelNr,haseNr}){
         var t=tal.tiere[nr];int art=t.art==0?3:4;
         Check(SchneeSpur(t,out var a0,out var r0),"Tierspurprobe: keine verschneite Fläche für "+(art==3?"Vogel":"Hase"));
         for(int s=0;s<=40;s++)boden.Spur(5000+nr,g.Szene(a0+r0*(s*.12f),0),.1f,art,t.mass);
      }
      Check(boden.Faehrten.Length>4&&boden.Faehrten[3]>0&&boden.Faehrten[4]>0,
            "Tierfährten fehlen: Vogel "+boden.Faehrten[3]+" · Hase "+boden.Faehrten[4]);
      Log($"Tierspurprobe · Fährten Vogel {boden.Faehrten[3]} · Hase {boden.Faehrten[4]}");
   }
   Log("Tierspurprobe OK");
   Application.Quit(0);
   yield break;
 }
}
}
