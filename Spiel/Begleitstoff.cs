using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// A travelling hem samples the same signed distances as the navigation solver.
// All anchors are in world coordinates. No correction is ever applied to the player capsule.
public sealed class Begleitstoff {
 readonly Spielerin h;
 readonly Fahrt f;
 Wanderin impulsfigur;
 readonly Pflege pf;
 readonly Gewebe g;
 readonly Vector2[][] rand=new Vector2[2][];
 Matrix4x4 welt,lokal;
 bool vorliegen,nachziehen;
 Vector2 zuletzt;
 float laden,warten,geschuetzt,anstrengung,stille;
 public int haenger,druckpunkte;
 public int kontaktTeil,geschnitten;
 public float tiefster,strecke,maxDauer;
 public Vector3 pfahl;
 public int griffNr;
 public bool bereit;
 public Begleitstoff(Spielerin h,Fahrt f){
    this.h=h;this.f=f;g=h.gewebe;pf=h.pflege;g.umfeld=this;
    f.TrefferFuehren=ReiseStoss;Trefferwechsel();
    for(int s=0;s<2;s++)rand[s]=new Vector2[g.bahnen[2-s].ny+1];
 }
 // Körper und Fahrt führen denselben kurzlebigen Stoß. Nur die Ausdauer
 // der lebenden Figur bleibt über einen Wechsel hinweg erhalten.
 internal void Trefferwechsel(){
   impulsfigur=f.p;
   h.TrefferZuruecksetzen();f.TrefferTempo=1;
   if(impulsfigur.hp>0)h.MuedeUebernehmen(f.KraftMuede);
 }
 float ReiseStoss(float dt,float kraft){
   // Zurueck und Duell ersetzen die Wanderin auch am selben Ort. Der erste
   // Takt darf vor der Ausgabe des Warp-Impulses schon wieder normal laufen.
   if(f.p.hp<=0||!ReferenceEquals(impulsfigur,f.p)){Trefferwechsel();return 1;}
   return h.StossFuehren(dt,kraft);
 }
 public void Wechsel(){
   laden=.62f;warten=.68f;geschuetzt=8;anstrengung=0;vorliegen=false;stille=0;
   pf.imFeld=false;pf.freiImFeld=false;
 }
 public void Treffer(Fahrt.Impuls a){
   if(a.id<=0||f.fx.hp<=0)return;
   var d=h.ort.InverseTransformDirection(new Vector3(a.q.x-a.p.x,0,a.p.y-a.q.y));
   float y=a.trefflage/Max(.01f,h.ort.lossyScale.y);
   var punkt=h.tritt.Treffpunkt(d,y,out bool links);
   int s=links?0:1;
   h.hautbild.Treffer(a.text,s,a.id/(float)f.fx.hp,punkt);
   float hp=a.hoehe;
   h.Getroffen(d,a.id/(float)f.fx.hp,y,hp);
   int schwere=hp<.24f?3:hp<.52f?2:hp<.8f?1:0;
   for(int i=pf.schadensstufe+1;i<=schwere;i++){
     if(i==1&&h.lagen[3]){
       if(pf.BandAb(Pflege.Typ.Arm,s,.445f))geschnitten++;
     }
     if(i==2){
       if(h.lagen[0]&&pf.BandAb(Pflege.Typ.Schulter,s,.466f))geschnitten++;
       var aermel=g.bahnen[4-s];
       if(h.lagen[3]&&!aermel.ab&&aermel.spalte<0){aermel.Riss(.42f,.51f);geschnitten++;}
     }
     if(i==3){
       var bahn=g.bahnen[2-s];
       if(h.lagen[2]&&!bahn.ab&&bahn.spalte<0){bahn.Riss(.63f,.436f);geschnitten++;}
     }
   }
   pf.schadensstufe=Max(schwere,pf.schadensstufe);
   // Zusätzlich ermüdet genau die getroffene Lage, je nach Höhe, Seite, Nässe und Frost.
   pf.Stofftreffer(d,y,s,a.id/(float)f.fx.hp*2.2f);
 }
 public void Beginn(float dt){
   var p=f.p;
   bool fluss=p.hp>0&&p.kunst<0&&p.schub<=0&&p.schmerz<=0&&p.blick<=0&&
        !p.unterwegs&&p.tempo<.05f&&f.k.gefahr<=0&&f.k.heimkehr<=0&&f.k.finale<=0&&!h.schaden.Feuer;
   float schritt=dt>.18f?0:dt;
   // Die Distanzprüfung deckt weiterhin reine Ortskorrekturen ab.
   if(p.hp<=0||!ReferenceEquals(impulsfigur,p)||(vorliegen&&(p.ort-zuletzt).sqrMagnitude>1.21f)){
     Trefferwechsel();
   }else{
     // Der Saumzähler misst den nächsten Rutsch. Die körperliche Belastung
     // kommt aus EigeneKraft über den Reisetakt.
     h.Ermuedet(p.hp/Max(1f,f.fx.hp),schritt);
   }
   stille=fluss?stille+schritt:0;
   bereit=stille>.32f;
   pf.imFeld=true;pf.freiImFeld=bereit;
   laden=Max(0,laden-schritt);geschuetzt=Max(0,geschuetzt-schritt);warten=Max(0,warten-schritt);
   if(pf.Beschaeftigt)warten=1.36f;
   bool wandert=p.unterwegs&&p.schub<=0&&p.hp>0;
   welt=h.ort.localToWorldMatrix;lokal=h.ort.worldToLocalMatrix;
   if(dt>.18f||!vorliegen||(p.ort-zuletzt).sqrMagnitude>1.21f){
     if(pf.saum!=null&&pf.saum.gefangen)pf.Abbruch();
     vorliegen=false;
   }
   nachziehen=f.g.feld.Luft(p.ort)<1.86f;
   if(!pf.automatik||pf.Beschaeftigt||laden>0||schritt<=0)return;
   // Reschedule after an interrupt, after loading a save, or after equipping an old item.
   if(bereit){
     foreach(int i in reihenfolge){
       var b=pf.baender[i];
       if(b.Sichtbar&&b.offen&&!b.knoten&&b.asche<=0&&b.brennt<=0&&stille>(i<4?.36f:2.17f)){
         if(pf.Beginne(b.typ,b.s)){griffNr++;return;}
       }
     }
     if(warten<=0)for(int s=0;s<2;s++){
       var saum=g.bahnen[2-s];
       if(h.lagen[2]&&!saum.ab&&saum.senkung>.008f&&pf.Gerafft(s)){griffNr++;return;}
       if(h.lagen[4]&&h.strick.seiten[s].gleiten>.013f&&pf.BundNachfassen(s)){griffNr++;return;}
     }
   }
   if(!wandert||!h.lagen[4]||geschuetzt>0||f.k.gefahr>0||p.kunst>=0)return;
   anstrengung+=schritt*(p.langsam?.211f:1.54f)*p.tempo*p.tempo;
   if(anstrengung>14.68f+(h.id*3+pf.erfolge)%6){
      int s=f.s.stil<2?f.s.stil:(pf.erfolge+h.id)%2;
      if(pf.Beginne(Pflege.Typ.Bund,s,.69f)){
         anstrengung=0;griffNr++;geschuetzt=14.1f;
      }
   }
 }
 public void Kollision(Gewebe.Bahn b,float[] inv){
   if(!nachziehen)return;
   var feld=f.g.feld;
   for(int i=0;i<b.p.Length;i++){
     if(inv[i]<=0)continue;
     var start=welt.MultiplyPoint3x4(b.p[i]);
     var pos=new Vector2(start.x,-start.z);
     float d=feld.Luft(pos);if(d>=.013f)continue;
     var ziel=pos;
     for(int j=0;j<4;j++){
        ziel=feld.Streife(ziel,.014f);
        if(feld.Luft(ziel)>.0125f)break;
     }
     if((ziel-pos).sqrMagnitude>.000001f){
        druckpunkte++;tiefster=Min(d,tiefster);
        var q=lokal.MultiplyPoint3x4(new Vector3(ziel.x,start.y,-ziel.y));
        // Preserve the tangential velocity, remove only the inward component.
        var n=(q-b.p[i]).normalized;
        var v=b.p[i]-b.alt[i];
        v-=n*Min(0,Vector3.Dot(v,n));
        b.p[i]=q;b.alt[i]=q-v*.898f;
     }
   }
 }
 public void Ende(float dt){
   var p=f.p;
   bool pruefen=vorliegen&&nachziehen&&!pf.Beschaeftigt&&pf.automatik&&p.hp>0&&p.unterwegs&&
           p.schub<=0&&p.kunst<0&&f.k.gefahr<=0&&dt>0&&dt<.18f&&geschuetzt<=0;
   var feld=f.g.feld;
   int seite=-1,knoten=-1;
   float klein=.024f;
   var punkt=Vector3.zero;
   for(int s=0;s<2;s++){
      var b=g.bahnen[2-s];
      if(!b.aktiv||b.ab)continue;
      for(int j=7;j<=b.ny;j++){
         int i=j*b.w+b.nx;
         var now=welt.MultiplyPoint3x4(b.p[i]);
         var a=rand[s][j];var q=new Vector2(now.x,-now.z);
         rand[s][j]=q;
         if(!pruefen||!b.Vorhanden(i)||(q-a).sqrMagnitude>1.21f||now.y<h.ort.position.y-.081f)continue;
         int n=Clamp(CeilToInt((q-a).magnitude/.033f),1,36);
         for(int k=1;k<=n;k++){
            var ort=Vector2.Lerp(a,q,k/(float)n);
            float abstand=feld.Luft(ort);
            if(abstand>klein||abstand<-.052f)continue;
            var z=feld.Streife(ort,.015f);
            punkt=new Vector3(z.x,now.y,-z.y);klein=abstand;seite=s;knoten=i;
         }
      }
   }
   vorliegen=true;zuletzt=p.ort;
   if(seite>=0&&pf.Beginne(Pflege.Typ.Schleppe,seite,.74f,punkt,knoten)){
      haenger++;kontaktTeil=seite;pfahl=punkt;
      geschuetzt=14.1f;anstrengung=0;strecke=0;maxDauer=0;
   }
   if(pf.saum!=null&&pf.saum.gefangen&&pf.saum.aussen){
      maxDauer=Max(maxDauer,pf.ablauf);
      strecke=Max(strecke,(welt.MultiplyPoint3x4(pf.saum.p[pf.saum.gehalten])-pfahl).magnitude);
   }
 }
 // Schulterbänder, darunter die Dessousträger (nur sichtbar, solange das Oberteil fehlt), dann die Ärmelbänder.
 static readonly int[] reihenfolge={0,1,2,3,4,5};
}
public sealed partial class Pflege {
 public bool imFeld,freiImFeld;
 public int schadensstufe;
 public bool BundNachfassen(int s){
    if(Beschaeftigt||!h.lagen[4])return false;
    return Beginne(Typ.Bund,s,0);
 }
 public bool Gerafft(int s){
    var b=h.gewebe.bahnen[2-s];
    float weg=b.senkung;
    if(!Beginne(Typ.Schleppe,s))return false;
    verschub=weg;saum.gefangen=false;warte=.28f;return true;
 }
}
}
