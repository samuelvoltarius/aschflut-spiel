using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Bewachsene Felsstufen am Weiher Wasserreise.Becken (76,64), Radius 13.5.
// Gruppierte Geröllfelder folgen lokalen Sockeln und Falllinien; ihre
// Steine werden an die lokale Bodenfläche angeschmiegt und mit einer
// Fußabdruckprobe aus 37 Punkten bündig versenkt. Farne und Büsche stehen
// nur in feuchten, schattigen Mulden und auf humosen Terrassen. Alte Steine
// im Uferumfeld werden neu verankert oder aus unzulässigen Lagen gerückt.
public sealed partial class Hain {
 const float WeiherUmfeld=26f;
 const float WeiherAussen=22f;
 static float WeiherZufall(int a,int b){
  unchecked{
   uint v=(uint)a*73856093u^(uint)b*19349663u^0x9E3779B9u;
   v^=v>>16;v*=0x7feb352du;v^=v>>15;v*=0x846ca68bu;v^=v>>16;
   return (v&0xFFFFFFu)/16777216f;
  }
 }
 static float WeiherGrenze(int stufe,float fuss){
  if(stufe<=0)return .05f+.12f*fuss;
  if(stufe==1)return .09f+.22f*fuss;
  return .16f+.40f*fuss;
 }
 // Lokales Gefälle in Kartenkoordinaten (x nach Osten, y nach Süden).
 float WeiherGradient(Vector2 p,out float gx,out float gz){
  const float d=.35f;
  gx=(f.g.Hoehe(p+Vector2.right*d)-f.g.Hoehe(p-Vector2.right*d))/(2f*d);
  gz=(f.g.Hoehe(p+Vector2.up*d)-f.g.Hoehe(p-Vector2.up*d))/(2f*d);
  return Sqrt(gx*gx+gz*gz);
 }
 // Fallrichtung (bergab) aus dem lokalen Höhenfeld.
 Vector2 WeiherGefaelle(Vector2 p){
  float gx,gz;WeiherGradient(p,out gx,out gz);
  return new Vector2(-gx,-gz);
 }
 // Mittlere, tiefste und höchste Bodenhöhe unter dem Wurzel-Fußabdruck:
 // Zentrum sowie drei Ringe mit je zwölf Punkten bis zum vollen Radius.
 float WeiherBoden(Vector2 p,float fuss,out float tief,out float hoch){
  float h=f.g.Hoehe(p);tief=h;hoch=h;float summe=h;int anzahl=1;
  for(int ring=0;ring<3;ring++){
   float r=ring==0?fuss*.38f:ring==1?fuss*.72f:fuss;
   if(r<.025f)continue;
   for(int i=0;i<12;i++){
    float winkel=i*(2f*PI/12f)+ring*.17f;
    float y=f.g.Hoehe(p+new Vector2(Cos(winkel),Sin(winkel))*r);
    if(y<tief)tief=y;if(y>hoch)hoch=y;summe+=y;anzahl++;
   }
  }
  return summe/anzahl;
 }
 // Steinprobe relativ zur lokalen Tangentialebene: 37 Punkte bis zum
 // vollen Fußabdruckradius. Die Werte sind Höhen über der Tangentialebene.
 void WeiherSteinBoden(Vector2 p,float fuss,float gx,float gz,out float tief,out float hoch){
  float h=f.g.Hoehe(p);tief=h;hoch=h;
  for(int ring=0;ring<3;ring++){
   float r=ring==0?fuss*.38f:ring==1?fuss*.72f:fuss;
   if(r<.025f)continue;
   for(int i=0;i<12;i++){
    float winkel=i*(2f*PI/12f)+ring*.17f;
    float ox=Cos(winkel)*r,oz=Sin(winkel)*r;
    float y=f.g.Hoehe(p+new Vector2(ox,oz))-(gx*ox+gz*oz);
    if(y<tief)tief=y;if(y>hoch)hoch=y;
   }
  }
 }
 bool WeiherImAusstieg(Vector2 p,float fuss,List<Vector2> ausstiege){
  Vector2 d=p-Wasserreise.Becken;
  for(int i=0;i<ausstiege.Count;i++){
   Vector2 r=ausstiege[i];
   float laengs=Vector2.Dot(d,r);
   if(laengs<Wasserreise.AusstiegsRadius-1.6f||laengs>Wasserreise.AusstiegsRadius+6.6f)continue;
   float quer=Vector2.Dot(d,new Vector2(-r.y,r.x));
   if(Abs(quer)<1.08f+fuss)return true;
  }
  return false;
 }
 float WeiherBesetzung(Baum b){
  if(b==null||b.art==null||b.faktor<=0f||!float.IsFinite(b.faktor))return 0f;
  Art a=b.art;float s=b.faktor;
  if(a.typ==0||a.typ==1||a.typ==6)return Max(.55f,a.r*s*2.1f);
  if(a.typ==7)return Max(.65f,a.breite*s*.42f);
  if(a.typ==5)return Max(.14f,a.breite*s*.36f);
  return Max(.16f,a.breite*s*.42f);
 }
 bool WeiherFrei(Vector2 p,float fuss,float platz,List<Vector2> ausstiege,List<Baum> bestand,Baum auslassen){
  Vector2 d=p-Wasserreise.Becken;
  float dist=d.magnitude;
  if(dist<13.5f+.26f+fuss||dist>WeiherAussen+2f+fuss)return false;
  float h=f.g.Hoehe(p);
  if(h<Wasserreise.Pegel+.045f||h>Wasserreise.Pegel+7.5f)return false;
  if(Wasserreise.Rand(p)>-fuss-.24f)return false;
  if(Wasserreise.Tiefe(f.g,p)>.02f)return false;
  if(WeiherImAusstieg(p,fuss,ausstiege))return false;
  if(f.g.roads!=null)foreach(var weg in f.g.roads)if(weg.Breite(p)>-(.82f+fuss))return false;
  if(f.g.shrines!=null)foreach(var stelle in f.g.shrines)if((stelle.P-p).sqrMagnitude<(5.1f+fuss)*(5.1f+fuss))return false;
  if(f.g.spawn!=null)foreach(var gegner in f.g.spawn)if((gegner.P-p).sqrMagnitude<(4.6f+fuss)*(4.6f+fuss))return false;
  if(f.g.altar!=null){Vector2 aP=f.g.altar.P;if((aP-p).sqrMagnitude<(6.5f+fuss)*(6.5f+fuss))return false;}
  if(f.g.obstacles!=null)foreach(var s in f.g.obstacles){float dx=p.x-s.x,dz=p.y-s.z,t=s.r+.72f+fuss;if(dx*dx+dz*dz<t*t)return false;}
  if(bestand!=null)for(int i=0;i<bestand.Count;i++){
   var b=bestand[i];if(b==null||b.art==null||ReferenceEquals(b,auslassen))continue;
   float dx=b.p.x-p.x,dz=-b.p.z-p.y;float rr=WeiherBesetzung(b)+platz+.08f;
   if(dx*dx+dz*dz<rr*rr)return false;
  }
  return true;
 }
 bool WeiherSockel(Vector2 mitte,int j,float fuss,float platz,float grenze,List<Vector2> ausstiege,List<Baum> bestand,out Vector2 fund,out float tief,out float hoch){
  fund=mitte;tief=hoch=0f;float beste=float.MaxValue;bool ok=false;
  for(int k=0;k<72;k++){
   float w=WeiherZufall(j*131+7,k*29+3)*(2f*PI);
   float rr=.25f+1.85f*Sqrt(WeiherZufall(j*197+11,k*17+9));
   Vector2 p=mitte+new Vector2(Cos(w),Sin(w))*rr;
   if(!WeiherFrei(p,fuss,platz,ausstiege,bestand,null))continue;
   float gx,gz;float neigung=WeiherGradient(p,out gx,out gz);
   if(neigung>1.2f)continue;
   float t,h;WeiherSteinBoden(p,fuss,gx,gz,out t,out h);
   float spanne=h-t;
   if(spanne>grenze)continue;
   if(spanne<beste-1e-4f){beste=spanne;fund=p;tief=t;hoch=h;ok=true;}
  }
  return ok;
 }
 Baum WeiherNeu(Art a,Vector2 p,float sk,float y,Quaternion rotation,List<Baum> bestand,Dictionary<int,Feld> gitter){
  Vector3 pos=new Vector3(p.x,y,-p.y);
  Matrix4x4 m=Matrix4x4.TRS(pos,rotation,Vector3.one*sk);
  var b=new Baum{p=pos,art=a,faktor=sk,m=m,mmitte=m.MultiplyPoint3x4(Vector3.up*(a.hoch*.47f)),
    reichweite=sk*Sqrt(a.breite*a.breite+.33f*a.hoch*a.hoch)+.44f};
  int hash=FloorToInt(pos.x/10f)*1024+FloorToInt(pos.z/10f);
  if(!gitter.TryGetValue(hash,out var feld))gitter.Add(hash,feld=new Feld{grenzen=new Bounds(pos,Vector3.zero)});
  feld.gruppe.Add(b);feld.reichweite=Max(feld.reichweite,(a.ende+.02f)*MaxWeite);
  feld.grenzen.Encapsulate(new Bounds(b.mmitte,new Vector3(a.breite*2f*sk+1f,a.hoch*1.35f*sk+1f,a.breite*2f*sk+1f)));
  bestand.Add(b);Gesamt++;
  return b;
 }
 // Alte Steine aus dem Hainbestand im Uferumfeld: Lage prüfen, bei
 // unzulässiger Lage im nahen Umfeld versetzen und stets mit voller
 // Fußabdruckprobe bündig in den tiefsten Untergrundpunkt einsenken.
 void WeiherAltsteine(Dictionary<int,Feld> gitter,List<Vector2> ausstiege,List<Baum> bestand,ref int korrigiert,ref int verschoben,ref int entfernt){
  var liste=new List<KeyValuePair<Feld,Baum>>();
  foreach(var feld in gitter.Values){
   if(feld==null||feld.gruppe==null||feld.gruppe.Count==0)continue;
   for(int i=0;i<feld.gruppe.Count;i++){
    var b=feld.gruppe[i];
    if(b==null||b.art==null||b.art.typ!=5)continue;
    Vector2 p=new Vector2(b.p.x,-b.p.z);
    if((p-Wasserreise.Becken).sqrMagnitude>WeiherUmfeld*WeiherUmfeld)continue;
    liste.Add(new KeyValuePair<Feld,Baum>(feld,b));
   }
  }
  for(int li=0;li<liste.Count;li++){
   var feld=liste[li].Key;var b=liste[li].Value;var a=b.art;float sk=b.faktor;
   if(sk<=0f||!float.IsFinite(sk)||!float.IsFinite(b.p.x)||!float.IsFinite(b.p.z))continue;
   Vector2 p=new Vector2(b.p.x,-b.p.z);
   float fuss=Max(.10f,a.breite*sk);
   float platz=Max(.14f,a.breite*sk*.36f);
   float gx,gz;WeiherGradient(p,out gx,out gz);
   float tiefA,hochA;WeiherSteinBoden(p,fuss,gx,gz,out tiefA,out hochA);
   bool lageOk=WeiherFrei(p,fuss,platz,ausstiege,bestand,b)&&hochA-tiefA<=WeiherGrenze(2,fuss);
   bool verschobenJetzt=false;
   Feld zielFeld=feld;
   if(!lageOk){
    bool gefunden=false;Vector2 ziel=p;
    for(int ring=0;ring<8&&!gefunden;ring++){
     float rad=.62f+.55f*ring;
     for(int k=0;k<12;k++){
      float winkel=k*(2f*PI/12f)+WeiherZufall(li*37+3,ring*12+k)*.52f;
      Vector2 q=p+new Vector2(Cos(winkel),Sin(winkel))*rad;
      if(!WeiherFrei(q,fuss,platz,ausstiege,bestand,b))continue;
      float qgx,qgz;float neigung=WeiherGradient(q,out qgx,out qgz);
      if(neigung>1.2f)continue;
      float t,h;WeiherSteinBoden(q,fuss,qgx,qgz,out t,out h);
      if(h-t>WeiherGrenze(2,fuss))continue;
      ziel=q;gefunden=true;break;
     }
    }
    if(!gefunden){
     feld.gruppe.Remove(b);bestand.Remove(b);Gesamt--;entfernt++;continue;
    }
    p=ziel;verschobenJetzt=true;verschoben++;
    int neuerHash=FloorToInt(p.x/10f)*1024+FloorToInt(-p.y/10f);
    if(!gitter.TryGetValue(neuerHash,out var feldNeu))gitter.Add(neuerHash,feldNeu=new Feld{grenzen=new Bounds(b.p,Vector3.zero)});
    if(!ReferenceEquals(feldNeu,feld)){feld.gruppe.Remove(b);feldNeu.gruppe.Add(b);}
    feldNeu.reichweite=Max(feldNeu.reichweite,(a.ende+.02f)*MaxWeite);
    zielFeld=feldNeu;
   }
   gx=gz=0f;WeiherGradient(p,out gx,out gz);
   float tief,hoch;WeiherSteinBoden(p,fuss,gx,gz,out tief,out hoch);
   float basis=a.r<.8f ? .057f*sk : .2308f*a.hoch*sk;
   float senk=a.r<.8f?Max(.014f*sk+.004f,.010f):Max(.19f*a.hoch*sk+.015f,.06f);
   float laenge=Sqrt(1f+gx*gx+gz*gz);
   float neuY=tief-senk+laenge*basis;
   if(verschobenJetzt||Abs(neuY-b.p.y)>.004f)korrigiert++;
   float yaw=Atan2(b.m.m02,b.m.m22);
   Vector3 normal=new Vector3(-gx,1f,gz).normalized;
   Quaternion rotation=Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler(0f,yaw*Rad2Deg,0f);
   Vector3 pos=new Vector3(p.x,neuY,-p.y);
   b.p=pos;b.m=Matrix4x4.TRS(pos,rotation,Vector3.one*sk);
   b.mmitte=b.m.MultiplyPoint3x4(Vector3.up*(a.hoch*.47f));
   zielFeld.grenzen.Encapsulate(new Bounds(b.mmitte,new Vector3(a.breite*2f*sk+1f,a.hoch*1.35f*sk+1f,a.breite*2f*sk+1f)));
  }
 }
 void WeiherBericht(List<Baum> neu,List<Vector2> ausstiege,int gruppen){
  int steine=0,farne=0,buesche=0,ortsFehler=0;float kontaktFehler=0f,randMin=float.MaxValue,abstandMin=float.MaxValue;
  for(int i=0;i<neu.Count;i++){
   var b=neu[i];var a=b.art;float sk=b.faktor;
   Vector2 p=new Vector2(b.p.x,-b.p.z);
   float fuss=a.breite*sk;
   if(a.typ==5)steine++;else if(a.typ==3)farne++;else if(a.typ==2)buesche++;
   float tief,hoch;
   if(a.typ==5){
    float gx,gz;WeiherGradient(p,out gx,out gz);
    WeiherSteinBoden(p,fuss,gx,gz,out tief,out hoch);
    float basis=a.r<.8f ? .057f*sk : .2308f*a.hoch*sk;
    float laenge=Sqrt(1f+gx*gx+gz*gz);
    float fehler=(b.p.y-laenge*basis)-tief;
    if(fehler>kontaktFehler)kontaktFehler=fehler;
    randMin=Min(randMin,(p-Wasserreise.Becken).magnitude-13.5f-fuss);
   }else{
    float fussP=Max(.12f,a.breite*sk*.30f);
    WeiherBoden(p,fussP,out tief,out hoch);
    float fehler=b.p.y-tief;
    if(fehler>kontaktFehler)kontaktFehler=fehler;
    float platz=a.typ==2?Max(.20f,a.breite*sk*.45f):Max(.16f,a.breite*sk*.42f);
    randMin=Min(randMin,(p-Wasserreise.Becken).magnitude-13.5f-platz);
   }
   if(Wasserreise.Rand(p)>-.24f||Wasserreise.Tiefe(f.g,p)>.001f)ortsFehler++;
   else if(WeiherImAusstieg(p,a.typ==5?fuss:Max(.20f,a.breite*sk*.42f),ausstiege))ortsFehler++;
   else{
    bool verboten=false;
    if(f.g.roads!=null)foreach(var weg in f.g.roads)if(weg.Breite(p)>-.80f){verboten=true;break;}
    if(!verboten&&f.g.shrines!=null)foreach(var stelle in f.g.shrines)if((stelle.P-p).sqrMagnitude<5.0f*5.0f){verboten=true;break;}
    if(!verboten&&f.g.spawn!=null)foreach(var gegner in f.g.spawn)if((gegner.P-p).sqrMagnitude<4.5f*4.5f){verboten=true;break;}
    if(!verboten&&f.g.obstacles!=null)foreach(var s in f.g.obstacles){float dx=p.x-s.x,dz=p.y-s.z,t=s.r+.70f;if(dx*dx+dz*dz<t*t){verboten=true;break;}}
    if(verboten)ortsFehler++;
   }
   for(int k=0;k<i;k++){
    var c=neu[k];float dx=b.p.x-c.p.x,dz=b.p.z-c.p.z;float d=Sqrt(dx*dx+dz*dz);
    if(d<abstandMin)abstandMin=d;
   }
  }
  if(neu.Count<2)abstandMin=0f;
  if(randMin==float.MaxValue)randMin=0f;
  uint summe=2166136261u;
  unchecked{
   for(int i=0;i<neu.Count;i++){
    var b=neu[i];
    summe=(summe^(uint)RoundToInt((b.p.x+208f)*1000f))*16777619u;
    summe=(summe^(uint)RoundToInt((b.p.z+240f)*1000f))*16777619u;
    summe=(summe^(uint)RoundToInt((b.p.y+20f)*1000f))*16777619u;
    summe=(summe^(uint)RoundToInt(b.faktor*1000f))*16777619u;
    summe=(summe^((uint)(b.art.typ+1)*2654435761u))*16777619u;
   }
  }
  Ablauf.Log($"Weiherhang · Prüfbericht · Gruppen {gruppen} · Stein {steine} · Farn {farne} · Busch {buesche} · Kontaktfehler {Max(0f,kontaktFehler):F4} m · Ortsfehler {ortsFehler} · Ufersaum min {randMin:F2} m · Paarabstand min {abstandMin:F2} m · Prüfsumme {summe:X8}");
 }
 void Weiherhaenge(Dictionary<int,Feld> gitter){
  if(!f.g.Bruch||f.g.zones.Length<32)return;
  var busch=new List<Art>();var farn=new List<Art>();var kies=new List<Art>();
  foreach(var a in arten){
   if(a.zeichen[0].Length==0)continue;
   if(a.typ==2)busch.Add(a);
   else if(a.typ==3)farn.Add(a);
   else if(a.typ==5&&a.r<.8f)kies.Add(a);
  }
  var ausstiege=new List<Vector2>();
  const int Ausstiegsproben=360;
  for(int i=0;i<Ausstiegsproben;i++){
   float winkel=i*(2f*PI/Ausstiegsproben);
   Vector2 dir=new Vector2(Cos(winkel),Sin(winkel));
   Vector2 q=Wasserreise.Becken+dir*Wasserreise.AusstiegsRadius;
   if(Wasserreise.Tiefe(f.g,q)>.78f)continue;
   if(!f.g.Frei(q,.36f,true,true))continue;
   Vector2 aussen=Wasserreise.Becken+dir*(Wasserreise.AusstiegsRadius+.85f);
   if(!f.g.Frei(aussen,.36f,true,true))continue;
   ausstiege.Add(dir);
  }
  var bestand=new List<Baum>();
  float mitteX=Wasserreise.Becken.x,mitteZ=-Wasserreise.Becken.y;
  float randWeite=WeiherUmfeld+8f;
  foreach(var feld in gitter.Values){
   if(feld==null||feld.gruppe==null||feld.gruppe.Count==0)continue;
   if(feld.grenzen.max.x<mitteX-randWeite||feld.grenzen.min.x>mitteX+randWeite||feld.grenzen.max.z<mitteZ-randWeite||feld.grenzen.min.z>mitteZ+randWeite)continue;
   for(int i=0;i<feld.gruppe.Count;i++){
    var b=feld.gruppe[i];if(b==null||b.art==null)continue;
    Vector2 p=new Vector2(b.p.x,-b.p.z);
    if((p-Wasserreise.Becken).sqrMagnitude<=WeiherUmfeld*WeiherUmfeld)bestand.Add(b);
   }
  }
  int altKorrigiert=0,altVerschoben=0,altEntfernt=0;
  WeiherAltsteine(gitter,ausstiege,bestand,ref altKorrigiert,ref altVerschoben,ref altEntfernt);
  if(kies.Count==0){Ablauf.Log($"Weiherhang · keine Kiesvorlage · alt korrigiert {altKorrigiert} · alt verschoben {altVerschoben} · alt entfernt {altEntfernt}");return;}
  var neu=new List<Baum>();
  int steineGesamt=0,farneGesamt=0,buescheGesamt=0,gruppenMit=0;
  float kontaktMax=0f;
  float[] winkelListe={6f,28f,52f,77f,101f,126f,151f,174f,200f,224f,249f,273f,298f,324f,347f};
  float[] radiusListe={15.8f,16.9f,15.2f,16.4f,15.4f,17f,15.1f,16.2f,15.6f,16.8f,15.3f,16.1f,15f,16.6f,15.4f};
  for(int j=0;j<winkelListe.Length;j++){
   float phi=winkelListe[j]*Deg2Rad;
   Vector2 mitte=Wasserreise.Becken+new Vector2(Cos(phi),Sin(phi))*radiusListe[j];
   float fussK=Max(.34f,kies[0].breite*.62f);
   float platzK=Max(.14f,fussK*.60f);
   Vector2 anker=mitte;float aT=0f,aH=0f;bool hat=false;int stufe=0;
   for(int st=0;st<3&&!hat;st++){
    hat=WeiherSockel(mitte,j,fussK,platzK,WeiherGrenze(st,fussK),ausstiege,bestand,out anker,out aT,out aH);
    if(hat)stufe=st;
   }
   int cStein=0,cFarn=0,cBusch=0;float cKontakt=0f,cHoehe=0f,cSteig=0f;
   if(hat){
    Vector2 gef=WeiherGefaelle(anker);
    if(gef.sqrMagnitude<.0016f)gef=Wasserreise.Becken-anker;
    if(gef.sqrMagnitude<1e-6f)gef=Vector2.up;
    gef=gef.normalized;
    Vector2 quer=new Vector2(-gef.y,gef.x);
    int bahnen=1+(int)(WeiherZufall(j*53+7,19)*3f);
    if(bahnen>3)bahnen=3;
    for(int bahn=0;bahn<bahnen;bahn++){
     float seite=(bahn-(bahnen-1)*.5f)*(.46f+.24f*WeiherZufall(j*41+bahn,5));
     Vector2 pos=anker+quer*seite-gef*(.12f+.28f*WeiherZufall(j*61+bahn,7));
     int schritte=2+(int)(WeiherZufall(j*67+bahn,11)*4f);
     if(schritte>5)schritte=5;
     float drift=0f;
     for(int t=0;t<schritte;t++){
      float sk=.62f+.05f*(t%3)+.24f*WeiherZufall(j*71+bahn*5+t,23);
      if(sk>1.02f)sk=1.02f;
      Art a=kies[(j*5+bahn*3+t)%kies.Count];
      Vector2 gef2=WeiherGefaelle(pos);
      if(gef2.sqrMagnitude>.0025f){gef=gef2.normalized;quer=new Vector2(-gef.y,gef.x);}
      Vector2 p=pos+quer*drift;
      drift+=(WeiherZufall(j*79+bahn*7+t,29)-.5f)*.18f;
      float fussA=a.breite*sk;
      float platz=Max(.14f,fussA*.36f);
      if(WeiherFrei(p,fussA,platz,ausstiege,bestand,null)){
       float gx,gz;float neigung=WeiherGradient(p,out gx,out gz);
       if(neigung<=1.2f){
        float tief,hoch;WeiherSteinBoden(p,fussA,gx,gz,out tief,out hoch);
        if(hoch-tief<=WeiherGrenze(stufe,fussA)){
         float basis=.057f*sk;
         float senk=Max(.014f*sk+.004f,.010f);
         float laenge=Sqrt(1f+gx*gx+gz*gz);
         float y=tief-senk+laenge*basis;
         Vector3 normal=new Vector3(-gx,1f,gz).normalized;
         Quaternion rotation=Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler(0f,WeiherZufall(j*89+bahn*13+t,37)*360f,0f);
         var b=WeiherNeu(a,p,sk,y,rotation,bestand,gitter);
         neu.Add(b);cStein++;steineGesamt++;
         float fehler=(y-laenge*basis)-tief;if(fehler>cKontakt)cKontakt=fehler;if(fehler>kontaktMax)kontaktMax=fehler;
         cHoehe+=f.g.Hoehe(p);cSteig+=neigung;
        }
       }
      }
      pos+=gef*(.44f+.24f*WeiherZufall(j*83+bahn*11+t,31));
     }
    }
    if(cStein==0){
     for(int k=0;k<28&&cStein<1;k++){
      float w=WeiherZufall(j*97+3,k*7+1)*2f*PI;
      float rr=.25f+1.65f*Sqrt(WeiherZufall(j*101+9,k*11+5));
      Vector2 p=anker+new Vector2(Cos(w),Sin(w))*rr;
      float sk=.62f+.18f*WeiherZufall(j*103+k,13);
      Art a=kies[(j+k)%kies.Count];float fussA=a.breite*sk;float platz=Max(.14f,fussA*.36f);
      if(!WeiherFrei(p,fussA,platz,ausstiege,bestand,null))continue;
      float gx,gz;float neigung=WeiherGradient(p,out gx,out gz);
      if(neigung>1.2f)continue;
      float tief,hoch;WeiherSteinBoden(p,fussA,gx,gz,out tief,out hoch);
      if(hoch-tief>WeiherGrenze(2,fussA))continue;
      float basis=.057f*sk;
      float senk=Max(.014f*sk+.004f,.010f);
      float laenge=Sqrt(1f+gx*gx+gz*gz);
      float y=tief-senk+laenge*basis;
      Vector3 normal=new Vector3(-gx,1f,gz).normalized;
      Quaternion rotation=Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler(0f,WeiherZufall(j*107+k,17)*360f,0f);
      var b=WeiherNeu(a,p,sk,y,rotation,bestand,gitter);
      neu.Add(b);cStein++;steineGesamt++;
      float fehler=(y-laenge*basis)-tief;if(fehler>cKontakt)cKontakt=fehler;if(fehler>kontaktMax)kontaktMax=fehler;
      cHoehe+=f.g.Hoehe(p);cSteig+=neigung;
     }
    }
    if(farneGesamt<8||buescheGesamt<6){
     for(int k=0;k<16;k++){
      if(cFarn+cBusch>=1)break;
      if(farneGesamt>=8&&buescheGesamt>=6)break;
      float w=WeiherZufall(j*109+k,41)*2f*PI;
      float rr=.35f+1.25f*WeiherZufall(j*113+k,43);
      Vector2 p=anker+new Vector2(Cos(w),Sin(w))*rr;
      float h=f.g.Hoehe(p);
      float umgebung=(f.g.Hoehe(p+Vector2.right*1.4f)+f.g.Hoehe(p-Vector2.right*1.4f)+f.g.Hoehe(p+Vector2.up*1.4f)+f.g.Hoehe(p-Vector2.up*1.4f))*.25f;
      bool mulde=umgebung-h>.025f;
      var habitat=f.Biotop.Ort(p);
      bool willFarn=farneGesamt<8&&habitat.Feuchte>=.22f&&habitat.Licht<=.90f&&(mulde||habitat.Feuchte>=.34f)&&(WeiherZufall(j*127+k,47)<.58f||farneGesamt<buescheGesamt);
      if(willFarn&&farn.Count>0){
       var a=farn[(j+k)%farn.Count];
       float sk=.50f+.07f*WeiherZufall(j*131+k,53);
       float fussP=Max(.12f,a.breite*sk*.30f);
       float fuss=a.breite*sk;
       float platz=Max(.16f,a.breite*sk*.42f);
       if(!WeiherFrei(p,fuss,platz,ausstiege,bestand,null))continue;
       float tief,hoch;WeiherBoden(p,fussP,out tief,out hoch);
       if(hoch-tief>.10f+.36f*fussP)continue;
       float wurzel=Clamp(sk*.045f,.015f,.045f);
       Quaternion rotation=Quaternion.Euler(0f,WeiherZufall(j*137+k,59)*360f,0f);
       var b=WeiherNeu(a,p,sk,tief-wurzel,rotation,bestand,gitter);
       neu.Add(b);cFarn++;farneGesamt++;cHoehe+=h;cSteig+=WeiherGefaelle(p).magnitude;break;
      }
      bool willBusch=buescheGesamt<6&&habitat.Feuchte>=.16f&&habitat.Licht>=.15f&&(mulde||h>=Wasserreise.Pegel+.25f);
      if(willBusch&&busch.Count>0){
       int idx=busch.Count>4?(habitat.Licht<.35f?4:1):((j+k)%busch.Count);
       var a=busch[idx];
       float sk=.36f+.06f*WeiherZufall(j*139+k,61);
       float fussP=Max(.14f,a.breite*sk*.26f);
       float fuss=a.breite*sk;
       float platz=Max(.20f,a.breite*sk*.45f);
       if(!WeiherFrei(p,fuss,platz,ausstiege,bestand,null))continue;
       float tief,hoch;WeiherBoden(p,fussP,out tief,out hoch);
       if(hoch-tief>.10f+.38f*fussP)continue;
       float wurzel=Clamp(sk*.045f,.015f,.045f);
       Quaternion rotation=Quaternion.Euler(0f,WeiherZufall(j*149+k,67)*360f,0f);
       var b=WeiherNeu(a,p,sk,tief-wurzel,rotation,bestand,gitter);
       neu.Add(b);cBusch++;buescheGesamt++;cHoehe+=h;cSteig+=WeiherGefaelle(p).magnitude;break;
      }
     }
    }
   }
   int cGesamt=cStein+cFarn+cBusch;
   if(cGesamt>0)gruppenMit++;
   Ablauf.Log($"Weiherhang · {j} · {mitte.x:F1}, {mitte.y:F1} · {cGesamt} · Stein {cStein} · Farn {cFarn} · Busch {cBusch} · Kontakt max {Max(0f,cKontakt):F3} m · Höhe {(cGesamt>0?cHoehe/cGesamt:0):F1} m · Steigung {(cGesamt>0?cSteig/cGesamt:0):F2}");
  }
  var zuwachs=new Dictionary<Art,int>();
  for(int i=0;i<neu.Count;i++){
   var a=neu[i].art;
   if(!zuwachs.TryGetValue(a,out int zahl))zahl=0;
   zuwachs[a]=zahl+1;
  }
  foreach(var paar in zuwachs)for(int i=0;i<3;i++){
   Array.Resize(ref paar.Key.stapel[i],paar.Key.stapel[i].Length+paar.Value);
   Array.Resize(ref paar.Key.fest[i],paar.Key.fest[i].Length+paar.Value);
  }
  Ablauf.Log($"Weiherhang · gesamt · {neu.Count} · Stein {steineGesamt} · Farn {farneGesamt} · Busch {buescheGesamt} · Gruppen {gruppenMit}/{winkelListe.Length} · alt korrigiert {altKorrigiert} · alt verschoben {altVerschoben} · alt entfernt {altEntfernt} · Kontakt max {Max(0f,kontaktMax):F3} m");
  WeiherBericht(neu,ausstiege,gruppenMit);
 }
}
}
