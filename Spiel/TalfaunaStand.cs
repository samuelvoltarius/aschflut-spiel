using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// Kompakter Tierstand der Talfauna (Z51.5). Je Tier eine Zeile mit stabiler Kennung statt Listenplatz:
// Ort, Aufenthaltsziel, Lage, gewählter Standort und, wenn das Tier gerade läuft, der laufende Weg
// (Start, Ziel, Restphase). Gespeichert wird im Kapitel (Fahrt.Kapitel.talfauna); ein Profil ohne diesen
// Text verhält sich wie zuvor, Fassung v1 (10 Felder) bleibt lesbar. Zufallszustand, Wegtiere und Falter
// bleiben unberührt: die Population wird immer gleich erzeugt, der Stand überschreibt nur Ort und Ziel passender Kennungen.
sealed partial class TalfaunaTal {
 public const int SpeicherGrenze=24000;
 const int StandVersion=2;
 const int FelderV1=10,FelderV2=17;
 const float StandHeimMax=60f;
 static string Zahl(float v)=>RoundToInt(v*100).ToString(CultureInfo.InvariantCulture);
 static bool Lies(string s,out float v){
    bool ok=int.TryParse(s,NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out int i);
    v=i/100f;return ok;
 }
 // Nur im Glockenbruch dieses Gebiets: nach einem Gebietswechsel zeigt f.k schon auf ein anderes Kapitel.
 public void Sichern(Fahrt f){
    if(f==null||f.k==null||f.g!=g)return;
    f.k.talfauna=Speichern();
 }
 // Für Tests: der Stand als Text. Ohne Tiere leer.
 public string Speichern(){
    var sb=new StringBuilder("v").Append(StandVersion);
    foreach(var t in tiere){
       if(t.art==2||t.fort)continue;
       // Eine Zeile ist ungültig, wenn die Kennung doppelt vorkommt (dann bleibt der Neustart).
       sb.Append('|').Append(Kennung(t))
         .Append(';').Append(Zahl(t.ort.x)).Append(';').Append(Zahl(t.ort.y))
         .Append(';').Append(Zahl(t.heim.x)).Append(';').Append(Zahl(t.heim.y))
         .Append(';').Append(t.lage)
         .Append(';').Append(t.hatPlatz?Zahl(t.platz.x):"-").Append(';').Append(t.hatPlatz?Zahl(t.platz.y):"-")
         .Append(';').Append(t.standortKey).Append(';').Append(t.wetterstufe);
       // Laufender Weg: t.heim ist das längere Ziel, t.ziel das Ziel des Laufs.
       if(t.unterwegs)
          sb.Append(";1;").Append(Zahl(t.start.x)).Append(';').Append(Zahl(t.start.y))
            .Append(';').Append(Zahl(t.ziel.x)).Append(';').Append(Zahl(t.ziel.y))
            .Append(';').Append(Zahl(t.planzeit)).Append(';').Append(t.flieht?1:0);
       else sb.Append(";0;0;0;0;0;0;0");
    }
    return sb.Length>SpeicherGrenze?"":sb.ToString();
 }
 // Tragfähiger Platz nahe um (mit Körperradius rh): der Wunschplatz selbst, sonst der nächste Ringpunkt
 // im Bezirk des Futterplatzes und in Sichtweite. Ohne Zufall, ändert weder Kennung noch Futterplatz.
 bool Ersatzplatz(TalfaunaTier t,Vector2 um,float rh,out Vector2 ziel){
    int bezirk=g.Bezirk(t.futter);
    bool Gut(Vector2 p)=>(p-t.futter).magnitude<=StandHeimMax&&g.Bezirk(p)==bezirk&&g.Frei(p,rh,true)&&Tragbar(p)&&g.Direkt(t.futter,p,rh,true);
    ziel=um;
    if(Gut(um))return true;
    for(int ring=1;ring<=4;ring++)for(int i=0;i<8;i++){
       var p=um+Dir(i*.7854f+ring*.3f)*(ring*.8f);
       if(Gut(p)){ziel=p;return true;}
    }
    return false;
 }
 // Prüfmaße beim Laden: nie strenger als die Wahl im Spiel. Der Stand ist auf Zentimeter gerundet (höchstens 7 mm Versatz),
 // und ein Platz am Rand seines Freiraums muss danach noch gelten. Strengere Maße verwarfen gültige Plätze.
 const float StandRundung=.011f;
 bool ZielGilt(TalfaunaTier t,Vector2 p){
    // Der vertraute Futterplatz wird bei jedem Eintritt gleich erzeugt und gilt immer.
    if((p-t.futter).sqrMagnitude<StandRundung*StandRundung)return true;
    float r=(t.art==0?.7f:PlatzRadius(1))-StandRundung;
    return (p-t.futter).magnitude<=StandHeimMax&&g.Bezirk(p)==g.Bezirk(t.futter)&&g.Frei(p,r,true)&&Tragbar(p,.19f);
 }
 // Ort eines ruhenden Tiers: der Körper ist frei und der Boden nicht zu steil. Es kann auf einem Weg angehalten haben.
 bool OrtGilt(TalfaunaTier t,Vector2 p)=>
    p.x>g.min.x-1&&p.x<g.max.x+1&&p.y>g.min.y-1&&p.y<g.max.y+1&&
    ((p-t.futter).sqrMagnitude<StandRundung*StandRundung||g.Frei(p,Koerper(t),true)&&Tragbar(p,.23f));
 // Wendet einen gespeicherten Stand an und liefert die Zahl der übernommenen Tiere.
 // Ungültige Zeilen, unbekannte Kennungen und nicht mehr begehbare Orte werden übersprungen;
 // das Tier behält dann seinen frisch erzeugten Platz. Nach dem Laden steht keines in der Luft.
 public int Lade(string text,Fahrt f){
    if(string.IsNullOrEmpty(text)||f==null)return 0;
    var teile=text.Split('|');
    int version=teile[0]=="v1"?1:teile[0]=="v2"?2:0;
    if(version==0)return 0;
    int felder=version==1?FelderV1:FelderV2;
    var nach=new Dictionary<string,TalfaunaTier>();
    var mehrdeutig=new HashSet<string>();
    foreach(var t in tiere){
       if(t.art==2)continue;
       string k=Kennung(t);
       if(nach.ContainsKey(k))mehrdeutig.Add(k);else nach[k]=t;
    }
    int n=0;
    for(int i=1;i<teile.Length;i++){
       var z=teile[i].Split(';');
       if(z.Length!=felder||!nach.TryGetValue(z[0],out var t)||mehrdeutig.Contains(z[0]))continue;
       nach.Remove(z[0]);
       if(!Lies(z[1],out float ox)||!Lies(z[2],out float oy)||!Lies(z[3],out float hx)||!Lies(z[4],out float hy))continue;
       if(!int.TryParse(z[5],NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out int lage)||lage<0||lage>3)continue;
       var ort=new Vector2(ox,oy);var heim=new Vector2(hx,hy);
       // Aufenthaltsziel: nur im eigenen Bezirk des Futterplatzes und frei, sonst eine tragfähige Alternative
       // in Reichweite, zuletzt der vertraute Platz. Die Lage bleibt, solange ein gültiges Ziel gefunden wird.
       float rh=t.art==0?.7f:.6f;
       bool heimGut=ZielGilt(t,heim);
       if(!heimGut&&(heim-t.futter).magnitude<=StandHeimMax&&Ersatzplatz(t,heim,rh,out var ersatz)){heim=ersatz;heimGut=true;}
       if(!heimGut)heim=t.futter;
       t.heim=heim;
       t.lage=heimGut?lage:0;
       t.unterwegs=false;t.flieht=false;t.fliegt=false;t.hoch=0;
       // Ein gültiger Weg trägt den Ort mit (im Flug auch über steilem Boden). Sonst muss das Tier dort stehen können.
       if((version!=2||z[10]!="1"||!LadeWeg(t,z,ort))&&OrtGilt(t,ort))t.ort=t.start=t.ziel=ort;
       if(heimGut&&z[6]!="-"&&Lies(z[6],out float px)&&Lies(z[7],out float py)&&
          int.TryParse(z[8],NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out int key)&&
          int.TryParse(z[9],NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out int stufe)&&
          key>=0&&key<9&&stufe>=0&&stufe<3){
          var platz=new Vector2(px,py);
          if(ZielGilt(t,platz)){
             t.platz=platz;t.hatPlatz=true;t.standortKey=key;t.wetterstufe=stufe;
          }
       }
       n++;
    }
    return n;
 }
 // Setzt einen laufenden Weg samt Restphase fort, wenn Start und Ziel noch gelten und das Tier auf der Strecke steht.
 // Sonst bleibt es am geprüften Ort stehen und wählt später selbst neu (heim ist bereits geprüft).
 bool LadeWeg(TalfaunaTier t,string[] z,Vector2 ort){
    if(!Lies(z[11],out float sx)||!Lies(z[12],out float sy)||!Lies(z[13],out float zx)||!Lies(z[14],out float zy)||!Lies(z[15],out float plan))return false;
    if(!int.TryParse(z[16],NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out int fl)||fl<0||fl>1)return false;
    var start=new Vector2(sx,sy);var ziel=new Vector2(zx,zy);
    float strecke=(ziel-start).magnitude;
    bool vogel=t.art==0;
    float frei=(vogel?.855f*t.mass:.549f*t.mass)-StandRundung;
    if(strecke<.05f||strecke>12f||plan<0||plan>8f)return false;
    // Die Strecke gilt nur, wenn das Tier darauf steht und das Ziel noch frei und tragfähig ist.
    // Kein Gebietszwang: eine Flucht darf über die Bezirksgrenze führen, danach geht das Tier heim.
    if((ort-start).magnitude+(ort-ziel).magnitude-strecke>.1f)return false;
    if(!g.Frei(ziel,frei,true)||!Tragbar(ziel,.19f)||!g.Direkt(start,ziel,frei,true))return false;
    bool flucht=fl==1;
    t.ort=ort;t.start=start;t.ziel=ziel;t.weg=ziel-start;t.strecke=strecke;
    t.peilung=t.winkel=t.davor=Winkel(t.weg);
    t.fliegt=vogel&&strecke>1.44f;
    t.spruenge=Max(1,RoundToInt(strecke/(flucht?1.27f:.663f)));
    t.dauer=t.fliegt?Clamp(strecke/5.68f,1.02f,2.26f):t.spruenge*(flucht?.319f:vogel?.347f:.464f);
    t.planzeit=plan;t.flieht=flucht;t.unterwegs=true;
    t.flucht=0;t.aufmerksam=0;t.picke=0;t.aufsetzen=0;
    return true;
 }
}
}
