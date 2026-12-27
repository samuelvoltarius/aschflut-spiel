using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
namespace Aschflut {
// C36: begehbarer Karstzugang im Glockenbruch. Ein bestehender Hoehlengang wird an einem steilen Hang nahe dem Start
// als Portal mit Anmarsch eingebunden; es gibt keine zweite Karte. Innerhalb des Gangs (Hohlraum plus 2 m Fels) liefert
// der Gang Boden und Kollision, ausserhalb gilt unveraendert das Gelaende. Der Anmarsch ist ein begehbarer Streifen
// vom naechsten begehbaren Punkt zum Mund. Regen kommt aus dem Wetter (Raffer: 1 s Spielzeit = 1 min Wasserlauf).
// Test-Vertrag: Stelle(nr) liefert Ort, Spielwinkel (Blick) und Hoehe; Hinweg()/Rueckweg() sind Weglisten in Kartenkoordinaten;
// Gehprobe() laeuft beides mit Gebiet.Gehe ab und nennt eine Engstelle mit Ort.
public struct KarstStelle{public string Name;public Vector2 Ort;public float Winkel,Hoehe;}
public sealed class Karstzugang{
 public const string Kennung="karst-c36-tal";
 public const int Saat=3617,Grenze=20000;
 public const float Rand=2f,Deckung=.8f,Portal=8f,Weite=3.2f,Raffer=60f,RegenMax=45f,Koerper=.34f;
 struct Fund{public Vector2 Mund,Anfang;public float Hoehe,Ferne;public HoehlenTyp Typ;}
 static bool gesucht,gefunden;
 static int gesuchtSaat,gesuchtBauten;
 static Fund merk;
 // Kennzahl der Siedlungsbauten: aendern sie sich, gilt der Suchcache nicht mehr
 static int Bauten(Gebiet g){
   int h=17;
   if(g.siedlungsbauten!=null)foreach(var b in g.siedlungsbauten)unchecked{h=h*31+Mathf.RoundToInt(b.x*10);h=h*31+Mathf.RoundToInt(b.z*10);h=h*31+b.art;}
   return h;
 }
 public static string Grund="";
 public readonly Gebiet G;
 public readonly Hoehlengang Gang;
 public readonly Vector2 Mund,Anfang,Anlauf;
 public readonly Vector2 Tiefe,Abzweig;
 public readonly Vector2[] Enden;
 readonly Vector2[] pfad;
 Hoehlenwasser wasser;
 public Hoehlenwasser Wasser{get{return wasser??(wasser=new Hoehlenwasser(Gang));}}
 public HoehlenTyp Typ{get{return Gang.Typ;}}

 Karstzugang(Gebiet g,Vector2 mund,float hoehe,HoehlenTyp typ,Vector2 anfang){
   G=g;Mund=mund;Anfang=anfang;Anlauf=mund+new Vector2(0,-4);
   Gang=new Hoehlengang(Kennung,typ,Saat,hoehe,mund);
   pfad=new[]{anfang,Anlauf,mund};
   int n=Gang.Knotenzahl;var grad=new int[n];
   for(int e=0;e<Gang.Kantenzahl;e++){Gang.KanteVonBis(e,out int a,out int b);grad[a]++;grad[b]++;}
   float tief=float.MaxValue,abz=float.MaxValue;var enden=new List<Vector2>();
   Tiefe=mund;Abzweig=mund;
   for(int i=1;i<n;i++){
     var q=Gang.Knotenpunkt(i);float b=Gang.Boden(q);
     if(b<tief){tief=b;Tiefe=q;}
     if(grad[i]==1)enden.Add(q);
     if(Gang.Abfrage(q).Seitengang&&q.y<abz){abz=q.y;Abzweig=q;}
   }
   Enden=enden.ToArray();
 }

 // ---- Einbindung ins Gebiet ----
 // Sucht (einmal je Weltsaat) einen Hang und haengt den Zugang an das Gebiet; ohne passenden Hang bleibt g.karst leer, Grund sagt warum.
 public static void Anbinden(Gebiet g,int saat){
   if(g==null)return;
   g.karst=null;
   if(!g.Bruch||g.weltmodell==null||g.suche==null)return;
   int sig=Bauten(g);
   if(gesucht&&gefunden&&gesuchtSaat==saat&&gesuchtBauten==sig){
     // Treffer aus dem Cache: Passierbarkeit gegen die jetzigen Siedlungsbauten neu pruefen, sonst neu suchen
     var f=merk;if(Pruefe(g,ref f))merk=f;else gesucht=false;
   }
   if(!gesucht||gesuchtSaat!=saat||gesuchtBauten!=sig){gesuchtSaat=saat;gesuchtBauten=sig;gesucht=true;gefunden=Suche(g,out merk);}
   if(!gefunden)return;
   g.karst=new Karstzugang(g,merk.Mund,merk.Hoehe,merk.Typ,merk.Anfang);
   g.suche.Erneuern();
 }
 // Hang: steigt nach Sueden (+y) steil an, davor flach, seitlich ohne Quergefaelle
 static bool Hangpunkt(Gebiet g,Vector2 m,out float h){
   h=g.HoeheRoh(m);
   float s6=(g.HoeheRoh(m+new Vector2(0,6))-h)/6,s12=(g.HoeheRoh(m+new Vector2(0,12))-h)/12,v6=(h-g.HoeheRoh(m+new Vector2(0,-6)))/6;
   if(s6<.5f||s6>1.4f||s12<.4f||v6>.6f||v6<-.6f)return false;
   return Mathf.Abs(g.HoeheRoh(m+new Vector2(3,0))-h)<=1.2f&&Mathf.Abs(g.HoeheRoh(m+new Vector2(-3,0))-h)<=1.2f;
 }
 static bool Suche(Gebiet g,out Fund fund){
   fund=default(Fund);Grund="";
   var start=g.altar.P;var liste=new List<Fund>();
   var fels=start+new Vector2(131,-53);
   if(Hangpunkt(g,fels,out float wh)){
     bool anstieg=true;
     for(int s=-2;s<=2&&anstieg;s++)for(int k=1;k<=10;k++)
       if(g.feld.Luft(fels+new Vector2(.3f*s,-.4f*k))<.351f){anstieg=false;break;}
     var pruef=new Fund{Mund=fels,Hoehe=wh,Ferne=Vector2.Distance(fels,start),Typ=HoehlenTyp.Block};
     if(anstieg&&Pruefe(g,ref pruef)){
       fund=pruef;Grund="Wehrhang "+fels.ToString("0.0");
       return true;
     }
   }
   for(int j=-148;j<=148;j++)for(int i=-148;i<=148;i++){
     var d=new Vector2(i,j);if(d.magnitude>150)continue;
     var m=start+d;
     if(m.x<-190||m.x>190||m.y<-220||m.y>160)continue;
     if(!Hangpunkt(g,m,out float h))continue;
     bool frei=true;
     for(float jx=-.60f;jx<=.62f&&frei;jx+=.30f)for(int jy=1;jy<=10;jy++){
       if(g.feld.Luft(m+new Vector2(jx,-.4f*jy))<.351f){frei=false;break;}
     }
     if(!frei) continue;
     liste.Add(new Fund{Mund=m,Hoehe=h,Ferne=d.magnitude});
   }
   liste.Sort((a,b)=>a.Ferne.CompareTo(b.Ferne));
   Fund tief=default(Fund),block=default(Fund);bool hatTief=false,hatBlock=false;int versuche=0;
   foreach(var c in liste){
     if(versuche>=3800||(hatTief&&hatBlock)||(hatTief&&c.Ferne>tief.Ferne+60))break;
     if(!hatTief){
       versuche++;var f=c;f.Typ=HoehlenTyp.Tief;
       if(Pruefe(g,ref f)){tief=f;hatTief=true;continue;}
     }
     if(!hatBlock){
       versuche++;var f=c;f.Typ=HoehlenTyp.Block;
       if(Pruefe(g,ref f)){block=f;hatBlock=true;}
     }
   }
   if(hatTief&&(!hatBlock||tief.Ferne<=block.Ferne+60))fund=tief;
   else if(hatBlock)fund=block;
   else{Grund="Kein steiler Suedhang mit Platz fuer den Gang nahe dem Start ("+liste.Count+" Hangpunkte, "+versuche+" Pruefungen)";return false;}
   Grund="Mund "+fund.Mund.ToString("0.0")+" Typ "+fund.Typ+" Ferne "+fund.Ferne.ToString("0")+" m";
   return true;
 }
 // alle Hoehen: Mund = Gelaende, Gangdecke unter dem Gelaende (ab Portalzone), Boden nie ueber dem Gelaende;
 // im Fels kein begehbares Land, kein Becken, keine Station; Anmarsch vorhanden, Rueckweg steigt
 static bool Pruefe(Gebiet g,ref Fund f){
   var gang=new Hoehlengang(Kennung,f.Typ,Saat,f.Hoehe,f.Mund);
   var r=gang.Grenze;var mund=f.Mund;
   if(mund.x+r.xMin<-195||mund.x+r.xMax>195||mund.y-6<-225||mund.y+r.yMax>165)return false;
   for(float y=0;y<r.yMax;y+=1f)for(float x=r.xMin;x<r.xMax;x+=1.5f){
     var q=mund+new Vector2(x,y);
     var o=gang.Abfrage(q);
     if(o.Wandabstand<=-Rand)continue;
     if(g.Frei(q,Koerper,true,true))return false;
     if(Wasserreise.Tiefe(g,q)>0||Wasserreise.Rand(q)>-4)return false;
     if(!o.Innen)continue;
     float roh=g.HoeheRoh(q);
     if(o.Boden>roh+.3f)return false;
     if(!DeckeOk(y,roh,o.Decke,o.Boden))return false;
   }
   bool Fels(Vector2 fp)=>fp.y>=mund.y&&gang.Abfrage(fp).Wandabstand>-Rand-1;
   foreach(var s in g.shrines)if(Fels(s.P))return false;
   foreach(var s in g.spawn)if(Fels(s.P))return false;
   foreach(var z in g.zones)if(Fels(z.P))return false;
   if(Fels(g.altar.P))return false;
   var route=new List<Vector2>();
   // Prüfe die gesamte Zuführung, auch wenn der erste Wegpunkt selbst erreichbar ist.
   // Das bereits berechnete Gangnetz und die Abstiegskante bleiben unverändert.
   for(float rad=6;rad<=43;rad+=2)for(int t=0;t<=28;t++){
     float a=(t%2==0?1:-1)*((t+1)/2)*5*Mathf.Deg2Rad;
     var p=mund+new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*rad;
     if(!g.Frei(p,.45f,true,true)||Wasserreise.Tiefe(g,p)>0)continue;
     
     var k=new Karstzugang(g,mund,f.Hoehe,f.Typ,p);
     g.karst=k;
     bool frei;
     try {frei=k.AnmarschFrei();} finally {g.karst=null;}
     if(!frei)continue;
     if(!k.RueckwegSteigt())return false;
     route.Clear();if(!g.suche.Finde(g.altar.P,p,true,route))continue;
     float len=0;for(int i=1;i<route.Count;i++)len+=(route[i]-route[i-1]).magnitude;
     if(len>260)continue;
     f.Anfang=p;
     return true;
   }
   return false;
 }
 // Deckung ab dem Mund lueckenlos, bezogen auf den Gangboden: am Mund (y=0) muss das Gelaende den Gangboden erreichen
 // (Gelaende=Boden, Toleranz Nachlass), danach steigt der Bedarf linear auf Decke+Deckung bei Portal (8 m) und bleibt dort.
 // y<0 (vor dem Mund) hat keine Decke.
 public static float Deckenbedarf(float y,float decke,float boden,float nachlass=0){
   float t=Mathf.Clamp01(y/Portal);
   return Mathf.Lerp(boden-.3f,decke+Deckung,t)+nachlass*t;
 }
 public static bool DeckeOk(float y,float roh,float decke,float boden,float nachlass=0){
   return y<0||roh>=Deckenbedarf(y,decke,boden,nachlass);
 }
 // numerische Faelle: Mund bei Gangboden frei auch bei Decke-Boden 4,6 bis 5,2 m, Gelaende unter Gangboden abgelehnt,
 // lueckenlos bei 7,5, 8, 8,5, 9 m; der Bedarf faellt nirgends
 public static string Portalfaelle(){
   foreach(float hoehe in new[]{4.6f,4.9f,5.2f}){
     const float b=1f;float d=b+hoehe;
     if(!DeckeOk(0,b,d,b))return "Portal: Mund bei Gangboden muss frei sein ("+hoehe+")";
     if(!DeckeOk(0,b+.7f,d,b))return "Portal: Gitterpunkt am Mund mit Gelaende ueber Boden abgelehnt";
     if(DeckeOk(0,b-.4f,d,b))return "Portal: Gelaende unter Gangboden nicht zulaessig";
     if(DeckeOk(Portal,d+Deckung-.05f,d,b))return "Portal: bei 8 m fehlt Deckung";
     if(!DeckeOk(Portal,d+Deckung,d,b))return "Portal: bei 8 m volle Deckung abgelehnt";
     if(DeckeOk(7.5f,d-.1f,d,b))return "Portal: Luecke bei 7,5 m";
     if(DeckeOk(8.5f,d,d,b)||DeckeOk(9f,d+Deckung-.05f,d,b))return "Portal: Luecke bei 8,5/9 m";
     float vor=Deckenbedarf(0,d,b);
     for(float y=.5f;y<=Portal+2;y+=.5f){float v=Deckenbedarf(y,d,b);if(v<vor-.0001f)return "Portal: Bedarf faellt bei "+y;vor=v;}
   }
   return "";
 }
 // Anmarsch: Mitte und je 1,2 m seitlich begehbar, Hang nicht steiler als 1,3
 bool AnmarschFrei(){
   Vector2 prev=pfad[0];float alt=G.HoeheSpieler(prev);
   for(int i=1;i<pfad.Length;i++){
     var a=pfad[i-1];var b=pfad[i];int n=Mathf.Max(1,Mathf.CeilToInt((b-a).magnitude/.4f));
     var seit=(b-a).normalized;var quer=new Vector2(-seit.y,seit.x);
     for(int j=0;j<=n;j++){
       var q=Vector2.Lerp(a,b,(float)j/n);
       for(int l=-1;l<=1;l++)if(!G.Frei(q+quer*(0.60f*l),Koerper,true,true))return false;
       float h=G.HoeheSpieler(q);
       if(!(i==1&&j==0)&&Mathf.Abs(h-alt)>1.3f*(q-prev).magnitude+.02f)return false;
       alt=h;prev=q;
     }
   }
   return true;
 }
 // der Weg aus der Tiefe zum Mund faellt nirgends um mehr als 0,35 m je Meter ab
 bool RueckwegSteigt(){
   var w=Gang.Weg(Tiefe,Mund);float vor=Gang.Boden(w[0]);
   for(int i=1;i<w.Count;i++){
     var a=w[i-1];var b=w[i];int n=Mathf.Max(1,Mathf.CeilToInt((b-a).magnitude));
     for(int j=1;j<=n;j++){
       float h=Gang.Boden(Vector2.Lerp(a,b,(float)j/n));
       if(h<vor-.35f)return false;
       vor=h;
     }
   }
   return true;
 }

 // ---- Haken fuer Gebiet ----
 // Hohlraum plus 2 m Fels, nur ab dem Mund nach innen; davor gilt der Anmarsch im Gelaende
 public bool Drin(Vector2 p){
   var l=p-Mund;
   if(l.y<0||!Gang.Grenze.Contains(l))return false;
   return Gang.Abfrage(p).Wandabstand>-Rand;
 }
 public bool Boden(Vector2 p,out float h){
   if(!Drin(p)){h=0;return false;}
   h=Gang.Boden(p);return true;
 }
 public bool Frei(Vector2 p,float r){return Gang.Begehbar(p,r);}
 public float Breite(Vector2 p){
   if(p.y>Mund.y+.5f)return -1000;
   float best=-1000;
   for(int i=1;i<pfad.Length;i++){
     var a=pfad[i-1];var d=pfad[i]-a;
     float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude);
     best=Mathf.Max(best,Weite-(p-(a+d*t)).magnitude);
   }
   return best;
 }
 public Vector2 Gehe(Gebiet g,Vector2 p,Vector2 schritt,float r,bool offen,bool wasser){
   float d=schritt.magnitude;if(d<.000005f)return p;
   int n=Mathf.CeilToInt(d/.154f);schritt/=n;
   for(int i=0;i<n;i++){
     var q=p+schritt;
     if(g.Frei(q,r,offen,wasser))p=q;
     else if(g.Frei(new Vector2(q.x,p.y),r,offen,wasser))p.x=q.x;
     else if(g.Frei(new Vector2(p.x,q.y),r,offen,wasser))p.y=q.y;
   }
   return p;
 }
 // Kamera: im Gang nur im Hohlraum, unter Decke und Gelaende (am Portal nie tiefer als knapp ueber der Brust)
 public float KameraLaenge(Vector3 von,Vector3 dir,float len){
   for(float a=.12f;a<len+.1499f;a+=.15f){
     float d=Mathf.Min(a,len);var v=von+dir*d;var q=new Vector2(v.x,-v.z);
     if(Drin(q)){
       var o=Gang.Abfrage(q);
       float grenze=Mathf.Max(Mathf.Min(o.Decke,G.HoeheRoh(q))-.12f,von.y+.25f);
       if(!o.Innen||v.y<o.Boden+.15f||v.y>grenze){len=Mathf.Max(.14f,d-.16f);break;}
     }
     if(a>=len)break;
   }
   return len;
 }
 // Regen erreicht Figur und Tropfen nicht, solange der Kopf im Gang unter Fels steht (nicht im Portal)
 public bool UnterDach(Vector3 kopf){
   var q=new Vector2(kopf.x,-kopf.z);if(!Drin(q))return false;
   var o=Gang.Abfrage(q);
   return o.Innen&&q.y-Mund.y>=3f&&kopf.y<o.Decke+.3f;
 }

 // ---- Wasser: Spielzeit-Sekunden, Regen 0..1 aus dem Wetter ----
 public void Voran(float dt,float regen){
   if(!(dt>0)||float.IsInfinity(dt))return;
   Wasser.Voran(dt*Raffer,Mathf.Clamp01(float.IsNaN(regen)?0:regen)*RegenMax);
 }
 public string Speichern(){return Wasser.Speichern();}
 public bool Laden(string s){return !string.IsNullOrEmpty(s)&&s.Length<=Grenze&&Wasser.Laden(s);}

 // ---- Test-API: Position, Blick, Rueckweg ----
 public static float Spielwinkel(Vector2 richtung){return Fahrt.Winkel(richtung)+Mathf.PI;}
 Vector2 Vorher(Vector2 ziel){
   var w=Gang.Weg(Mund,ziel);
   for(int i=w.Count-1;i>=0;i--)if((w[i]-ziel).magnitude>.5f)return w[i];
   return Mund;
 }
 public int Stellen{get{return 6;}}
 public KarstStelle Stelle(int nr){
   string name;Vector2 ort,blick;
   switch(nr){
     case 0:name="Anmarsch";ort=Anfang;blick=Anlauf-Anfang;break;
     case 1:name="Mund";ort=Mund+new Vector2(0,-1.5f);blick=new Vector2(0,1);break;
     case 2:name="Abzweig";ort=Abzweig;blick=Abzweig-Vorher(Abzweig);break;
     case 3:name="Tiefe";ort=Tiefe;blick=Tiefe-Vorher(Tiefe);break;
     case 4:name="Rueckweg";ort=Tiefe;blick=Vorher(Tiefe)-Tiefe;break;
     default:name="Ausgang";ort=Mund;blick=Anlauf-Mund;break;
   }
   if(blick.sqrMagnitude<1e-6f)blick=new Vector2(0,1);
   return new KarstStelle{Name=name,Ort=ort,Winkel=Spielwinkel(blick),Hoehe=G.HoeheSpieler(ort)};
 }
 public List<Vector2> Hinweg(Vector2 ziel){
   var r=new List<Vector2>{Anfang,Anlauf};
   r.AddRange(Gang.Weg(Mund,ziel));
   return r;
 }
 public List<Vector2> Hinweg(){return Hinweg(Tiefe);}
 public List<Vector2> Rueckweg(Vector2 von){
   var w=Gang.Weg(von,Mund);w.Add(Anlauf);w.Add(Anfang);
   return w;
 }
 public List<Vector2> Rueckweg(){return Rueckweg(Tiefe);}

 static string Fmt(Vector2 v){return v.x.ToString("0.0",CultureInfo.InvariantCulture)+"/"+v.y.ToString("0.0",CultureInfo.InvariantCulture);}
 string Befund(Vector2 q){
   var o=Gang.Abfrage(q);
   return "Wandabstand "+o.Wandabstand.ToString("0.00",CultureInfo.InvariantCulture)+" Lichtraum "+o.Lichtraum.ToString("0.00",CultureInfo.InvariantCulture)+
     " innen "+Drin(q)+" Frei "+G.Frei(q,Koerper,true,true);
 }
 bool Laufe(List<Vector2> weg,ref Vector2 p,string name,out string fehler){
   fehler=null;int stall=0;
   for(int i=0;i<weg.Count;i++){
     var w=weg[i];int n=0;
     while((w-p).magnitude>.25f){
       if(++n>6000){fehler=name+": Ziel "+Fmt(w)+" nicht erreicht, Stand "+Fmt(p);return false;}
       var d=w-p;float s=Mathf.Min(.12f,d.magnitude);
       var q=G.Gehe(p,d.normalized*s,Koerper,true,true);
       if((q-p).magnitude<s*.3f){
         if(++stall>10){fehler=name+": Engstelle bei "+Fmt(p)+" vor "+Fmt(w)+" · "+Befund(p+d.normalized*.3f);return false;}
       }else stall=0;
       float dh=Mathf.Abs(G.HoeheSpieler(q)-G.HoeheSpieler(p));
       if(dh>.5f){fehler=name+": Hoehensprung "+dh.ToString("0.00",CultureInfo.InvariantCulture)+" m bei "+Fmt(q);return false;}
       if(Drin(q)){
         var o=Gang.Abfrage(q);
         if(o.Lichtraum<Hoehlengang.Kamera){fehler=name+": Lichtraum "+o.Lichtraum.ToString("0.00",CultureInfo.InvariantCulture)+" bei "+Fmt(q);return false;}
         if(!DeckeOk(q.y-Mund.y,G.HoeheRoh(q),o.Decke,o.Boden,.3f-Deckung)){fehler=name+": Decke ueber Gelaende bei "+Fmt(q);return false;}
       }
       p=q;
     }
   }
   return true;
 }
 public string Bericht(){
   return Typ+" · Mund "+Fmt(Mund)+" · Anmarsch ab "+Fmt(Anfang)+" · Tiefe "+Fmt(Tiefe)+" ("+Gang.MaxTiefe.ToString("0.0",CultureInfo.InvariantCulture)+" m) · Enden "+Enden.Length+" · Ringe "+Gang.Ringe;
 }
 // Native Gehprobe: Anmarsch, Gang, jedes Ende und zurueck mit Gebiet.Gehe; Regen, Bilanz, Speicherung. Leer = bestanden.
 public string Gehprobe(){
   var p=Anfang;string fehler;
   var ziele=new List<Vector2>{Tiefe};
   foreach(var e in Enden)if((e-Tiefe).magnitude>1f)ziele.Add(e);
   foreach(var z in ziele){
     if(!Laufe(Hinweg(z),ref p,"Hinweg "+Fmt(z),out fehler))return fehler;
     if(!Laufe(Rueckweg(z),ref p,"Rueckweg "+Fmt(z),out fehler))return fehler;
     if((p-Anfang).magnitude>.6f)return "Rueckweg endet bei "+Fmt(p)+" statt "+Fmt(Anfang);
   }
   var w=new Hoehlenwasser(Gang);
   foreach(var q in Rueckweg())if(w.Tauchtiefe(q)>.01f)return "Rueckweg trocken erwartet, nass bei "+Fmt(q);
   for(int i=0;i<30;i++)w.Voran(30f,RegenMax);
   var b=w.Bilanz();
   if(!b.Ok||!(b.Regen>0)||!w.Endlich())return "Wasserbilanz nach Regen unstimmig, Fehler "+b.Fehler;
   foreach(var q in Rueckweg())if((q-Mund).magnitude<15&&w.Tauchtiefe(q)>=Hoehlengang.Figur)return "Rueckweg nahe Mund unter Wasser bei "+Fmt(q);
   string st=w.Speichern();var w2=new Hoehlenwasser(Gang);
   if(st.Length>Grenze||!w2.Laden(st)||w2.Speichern()!=st)return "Wasserstand nicht verlustfrei gespeichert";
   return "";
 }
}
public partial class Ablauf {
 Karstbild karstbild;
 float karstUhr;
 // Bild und gespeicherter Wasserstand fuer die Fahrt; ohne Karstbild bleibt Kollision und Wasser trotzdem echt
 void KarstAufbauen(Fahrt f){
   karstbild?.Dispose();karstbild=null;karstUhr=0;
   var k=f.g.karst;if(k==null||f.probe)return;
   if(!string.IsNullOrEmpty(f.k.karst)&&!k.Laden(f.k.karst))Log("Karst · gespeicherter Wasserstand verworfen");
   try{karstbild=new Karstbild(bau.ort,k.Gang,k.Wasser);}
   catch(Exception e){karstbild=null;Log("Karst ohne Bild · "+e.Message);}
 }
 // Spielzeit-Takt wie das Bodenwetter: Pause, Fenster, Hilfe und Standbild halten das Wasser an
 void KarstTick(float dt){
   var k=fahrt?.g?.karst;
   if(k==null||!(dt>0)||fenster!=""||hilfe||standbild)return;
   k.Voran(dt,bodenRegen);
   karstUhr+=dt;
   if(karstbild!=null&&karstUhr>=.25f){karstUhr=0;karstbild.Aktualisieren();}
 }
 // Test-Vertrag (nur im Pruefmodus): setzt Position und Blick auf Stelle nr (0 Anmarsch, 1 Mund, 2 Abzweig, 3 Tiefe, 4 Rueckweg, 5 Ausgang)
 internal bool KarstTestStelle(int nr){
   var k=fahrt?.g?.karst;
   if(!Test||k==null||nr<0||nr>=k.Stellen)return false;
   var s=k.Stelle(nr);
   fahrt.p.ort=s.Ort;fahrt.Stopp();spielWinkel=s.Winkel;
   return true;
 }
 // Numerische Schulterprobe (nur im Pruefmodus, leer = bestanden): Schulterkamera folgt dem Spieler an jeder Stelle im Gang,
 // und das Klickziel trifft von aussen den Hang, von innen den Gangboden.
 internal string KarstSchulterProbe(){
   var k=fahrt?.g?.karst;var f=fahrt;
   if(!Test||k==null)return "keine Karstfahrt im Pruefmodus";
   for(int nr=0;nr<k.Stellen;nr++){
     if(!KarstTestStelle(nr))return "Stelle "+nr+" nicht setzbar";
     Jagdblick(0,true);
     var pos=cam.transform.position;var q=new Vector2(pos.x,-pos.z);
     float boden=f.g.HoeheSpieler(f.p.ort);
     if(pos.y>boden+6f||pos.y<boden-.1f)return "Schulterkamera Stelle "+nr+" Hoehe "+pos.y.ToString("0.00")+" Spieler "+boden.ToString("0.00");
     if(Vector2.Distance(q,f.p.ort)>12f)return "Schulterkamera Stelle "+nr+" zu weit vom Spieler";
     if(k.Drin(q)){
       var o=k.Gang.Abfrage(q);
       if(!o.Innen||pos.y<o.Boden||pos.y>o.Decke)return "Schulterkamera Stelle "+nr+" ausserhalb des Gangs bei "+q.ToString("0.0");
     }
   }
   var ziel=f.g.SzeneSpieler(k.Tiefe);var rd=new Vector3(0,-1,.6f).normalized;
   var strahl=new Ray(ziel-rd*40f,rd);
   var aussen=f.g.Boden(strahl,k.Anfang);
   var vp=strahl.GetPoint((strahl.origin.y-f.g.HoeheRoh(aussen))/-rd.y);
   if(Mathf.Abs(vp.y-f.g.HoeheRoh(aussen))>1f||(aussen-k.Tiefe).magnitude<1f)return "Klickziel von aussen trifft nicht den Hang bei "+aussen.ToString("0.0");
   var innen=f.g.Boden(new Ray(ziel+Vector3.up*1.2f,rd),k.Tiefe);
   if(!k.Drin(innen))return "Klickziel im Gang verlaesst den Gang bei "+innen.ToString("0.0");
   return "";
 }
 IEnumerator Karstprobe(){
   Check(Test,"Nur Prüfbau");Bereit();ZumTitel();yield return null;
   var f=new Fahrt(0,0,2,6088227);f.s.modus=0;f.s.stil=0;
   Einschiffen(f);
   yield return null;
   var k=f.g.karst;
   Check(k!=null,"Karstzugang: "+Karstzugang.Grund);
   Check(Karstzugang.Portalfaelle().Length==0,"Karstzugang: "+Karstzugang.Portalfaelle());
   string fehler=k.Gehprobe();
   Check(fehler.Length==0,"Karstzugang: "+fehler);
   Check(Mathf.Abs(f.g.HoeheSpieler(k.Mund)-f.g.HoeheRoh(k.Mund))<.5f,"Karstzugang: Mundhoehe");
   Check(Karstzugang.Portalfaelle().Length==0&&f.g.Hoehe(k.Tiefe)==f.g.HoeheRoh(k.Tiefe),"Karstzugang: Oberflaechenhoehe unveraendert");
   for(int nr=0;nr<k.Stellen;nr++){
     Check(KarstTestStelle(nr),"Karstzugang: Stelle "+nr);
     Check(f.g.Frei(f.p.ort,Karstzugang.Koerper,f.Offen,true),"Karstzugang: Stelle "+nr+" nicht begehbar bei "+f.p.ort);
   }
   string kamera=KarstSchulterProbe();
   Check(kamera.Length==0,"Karstzugang: "+kamera);
   Log("Karstprobe OK · "+k.Bericht());
   Application.Quit(0);
 }
}
}
