using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Dauerhafte Veränderungen der Landschaft. Sie liegen in der Chronik statt im Kapitel und überstehen deshalb
// Gebietswechsel, neue Fluten und das Laden.
[Serializable] public sealed class Weltnarbe {public int gebiet,art;public Vector2 ort;public float r,winkel;}
[Serializable] public sealed class Baumbruch {
 public int gebiet;public Vector2 ort,spitze;public bool sperrt,zerlegt;public string ursache;
}
public sealed partial class Chronik {public List<Weltnarbe> weltnarben;public List<Baumbruch> baumbrueche;}
public partial class Fahrt {
 public const int NarbenGrenze=24,BaumGrenze=48;
 // Von der Bühne gesetzt: nächster stehender Baum im Umkreis (Ort, Höhe) und das Entfernen seines Bilds.
 public Func<Vector2,float,Vector3?> BaumSuchen;
 public Action<Vector2> BaumEntfernen;
 public List<Weltnarbe> Narben=>s.weltnarben??(s.weltnarben=new List<Weltnarbe>());
 public List<Baumbruch> Baumbrueche=>s.baumbrueche??(s.baumbrueche=new List<Baumbruch>());
 public bool NarbeSetzen(Vector2 ort,float r,int art,float winkel){
   foreach(var n in Narben)if(n.gebiet==g.id&&Vector2.Distance(n.ort,ort)<1.6f){n.r=Max(n.r,Min(4,r));n.art=art;geaendert=true;return false;}
   while(s.weltnarben.Count>=NarbenGrenze)s.weltnarben.RemoveAt(0);
   s.weltnarben.Add(new Weltnarbe{gebiet=g.id,ort=ort,r=Clamp(r,.4f,4),art=art,winkel=winkel});geaendert=true;return true;
 }
 // Der nächste Baum in Reichweite fällt vom Stoß weg.
 public bool BaumRammen(Vector2 ort,float weit,Vector2 von,string ursache){
   var b=BaumSuchen?.Invoke(ort,weit);if(!b.HasValue)return false;
   var fuss=new Vector2(b.Value.x,b.Value.y);var weg=fuss-von;if(weg.sqrMagnitude<.0001f)weg=Vector2.up;
   return BaumFaellt(fuss,b.Value.z,Winkel(weg),ursache);
 }
 public bool BaumFaellt(Vector2 fuss,float hoehe,float winkel,string ursache,bool hausschlag=true){
   if(!g.Bruch||Baumbrueche.Count>=BaumGrenze)return false;
   foreach(var x in s.baumbrueche)if(x.gebiet==g.id&&(x.ort-fuss).sqrMagnitude<.01f)return false;
   var b=new Baumbruch{gebiet=g.id,ort=fuss,spitze=fuss+Richtung(winkel)*Clamp(hoehe*.62f,1.6f,6.5f),ursache=ursache};
   // Über dem Fahrweg wird daraus eine Wegsperre, die jemand räumen muss.
   if(StammAusBaum(fuss,b.spitze,ursache)){BaumEntfernen?.Invoke(fuss);Anstoss("smash",Vector2.Lerp(fuss,b.spitze,.6f),0xb9ab8c,r:1.4f);Geraeusch(fuss,22);if(hausschlag)Hausstoss(fuss,b.spitze,2.6f,false,2);return true;}
   s.baumbrueche.Add(b);BaumEntfernen?.Invoke(fuss);
   StammSperre(b);Anstoss("smash",Vector2.Lerp(fuss,b.spitze,.6f),0xb9ab8c,r:1.4f);
   Geraeusch(fuss,22);geaendert=true;
   // Ein Haus im Fallweg nimmt den Stoß auf.
   if(hausschlag)Hausstoss(fuss,b.spitze,2.6f,false,2);
   return true;
 }
 // Der Stamm sperrt nur, wenn niemand darin steht und beide Seiten auf kurzem Umweg verbunden bleiben.
 void StammSperre(Baumbruch b){
   b.sperrt=false;g.baumbrueche=s.baumbrueche;
   if(StammAbstand(p.ort,b.ort,b.spitze)<.8f)return;
   foreach(var m in k.gegner)if(m.hp>0&&StammAbstand(m.ort,b.ort,b.spitze)<m.r+.3f)return;
   var quer=Vector2.Perpendicular((b.spitze-b.ort).normalized)*1.1f;var a=Vector2.Lerp(b.ort,b.spitze,.6f);
   var links=a+quer;var rechts=a-quer;bool offen=g.Frei(links,.34f,Offen)&&g.Frei(rechts,.34f,Offen);
   // Eine Straße bleibt frei: dafür ist der Wegstamm mit Räumauftrag zuständig.
   if(g.strasse!=null)for(int i=0;i<=8;i++)if(g.strasse.Fahrbahn(Vector2.Lerp(b.ort,b.spitze,i/8f),.3f))return;
   b.sperrt=true;g.suche?.Erneuern();
   if(!offen)return;
   var weg=new List<Vector2>();float lang=0;var q=links;
   if(g.suche!=null&&g.suche.Finde(links,rechts,Offen,weg)){foreach(var v in weg){lang+=Vector2.Distance(q,v);q=v;}if(lang<16)return;}
   b.sperrt=false;g.suche?.Erneuern();
 }
}
// Aufgerissene Erde, Fährten und gestürzte Stämme aus eigenen Netzen im beleuchteten Weltstoff.
public sealed class Weltnarbenbild:IDisposable {
 readonly Fahrt f;readonly Transform wurzel;readonly Material holz,erde,stein;
 readonly Dictionary<object,GameObject> bilder=new Dictionary<object,GameObject>();
 public int Anzahl=>bilder.Count;
 public Weltnarbenbild(Fahrt fahrt,Gestalt bau){
   f=fahrt;wurzel=Daten.Gruppe("Weltnarben",bau.ort).transform;
   Material balken=null,fels=null,grund=null;
   foreach(var r in bau.ort.GetComponentsInChildren<MeshRenderer>(true)){
     if(!r.sharedMaterial)continue;string n=r.sharedMaterial.name;
     if(n=="Balken")balken=r.sharedMaterial;else if(n=="Klippe")fels=r.sharedMaterial;else if(n=="Talgrund")grund=r.sharedMaterial;
   }
   // Der Talgrund selbst liefert die Erde: Alpha 1 zeigt nackten Boden, die Eckfarbe dunkelt ihn ab.
   holz=Kopie(balken,new Vector4(.46f,.35f,.255f,1));erde=new Material(grund?grund:holz){name="Weltnarbe"};stein=new Material(fels?fels:holz){name="Weltnarbe Stein"};
 }
 static Material Kopie(Material von,Vector4 farbe){
   var m=new Material(von?von.shader:Daten.Effekt("WegHolz"));if(von)m.CopyPropertiesFromMaterial(von);m.name="Weltnarbe";
   if(m.HasProperty("_Dye"))m.SetVector("_Dye",farbe);return m;
 }
 public void Tick(){
   if(f.s.weltnarben!=null)foreach(var n in f.s.weltnarben)if(n.gebiet==f.g.id&&!bilder.ContainsKey(n))
     bilder[n]=Narbe(n);
   if(f.s.baumbrueche!=null)foreach(var b in f.s.baumbrueche)if(b.gebiet==f.g.id&&!b.zerlegt&&!bilder.ContainsKey(b))bilder[b]=Bild("Gestürzter Baum",Stamm(b),holz);
   if(bilder.Count==(f.s.weltnarben?.Count??0)+(f.s.baumbrueche?.Count??0))return;
   var weg=new List<object>();
   foreach(var e in bilder)if(!(e.Key is Weltnarbe n&&f.s.weltnarben.Contains(n)||e.Key is Baumbruch b&&!b.zerlegt&&f.s.baumbrueche.Contains(b)))weg.Add(e.Key);
   foreach(var o in weg){Weg(bilder[o]);bilder.Remove(o);}
 }
 static void Weg(GameObject o){if(!o)return;foreach(var m in o.GetComponentsInChildren<MeshFilter>())Daten.Entferne(m.sharedMesh);Daten.Entferne(o);}
 GameObject Bild(string name,Mesh netz,Material stoff){
   var o=Daten.Gruppe(name,wurzel);o.layer=27;o.AddComponent<MeshFilter>().sharedMesh=netz;o.AddComponent<MeshRenderer>().sharedMaterial=stoff;return o;
 }
 sealed class Netz {
   public readonly List<Vector3> p=new List<Vector3>();public readonly List<Vector2> uv=new List<Vector2>();public readonly List<int> t=new List<int>();
   public void Viereck(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float lang=1){
     int k=p.Count;p.Add(a);p.Add(b);p.Add(c);p.Add(d);uv.Add(new Vector2(0,0));uv.Add(new Vector2(.4f,0));uv.Add(new Vector2(.4f,lang));uv.Add(new Vector2(0,lang));
     t.Add(k);t.Add(k+1);t.Add(k+2);t.Add(k);t.Add(k+2);t.Add(k+3);
   }
   public readonly List<Color32> c=new List<Color32>();
   readonly Dictionary<int,Vector3> eigen=new Dictionary<int,Vector3>();
   public void Normal(int k,Vector3 d)=>eigen[k]=d;
   public Mesh Fertig(string name){
     var m=new Mesh{name=name,indexFormat=p.Count>65000?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};m.SetVertices(p);m.SetUVs(0,uv);while(c.Count<p.Count)c.Add(new Color32(255,255,255,255));m.SetColors(c);
     m.SetTriangles(t,0);m.RecalculateNormals();if(eigen.Count>0){var no=m.normals;foreach(var e in eigen)no[e.Key]=e.Value;m.normals=no;}m.RecalculateTangents();m.RecalculateBounds();return m;
   }
 }
 // Kegelstumpf von a nach b mit runden Normalen und Rindenfurchen; die Flächen zeigen nach außen.
 static void Rohr(Netz n,Vector3 a,Vector3 b,float ra,float rb,int seiten){
   var achse=(b-a).normalized;var u=Vector3.Cross(achse,Abs(achse.y)<.9f?Vector3.up:Vector3.right).normalized;var v=Vector3.Cross(achse,u);float l=Vector3.Distance(a,b);
   Vector3 D(int i){float w=i%seiten*2*PI/seiten;return u*Cos(w)+v*Sin(w);}
   for(int i=0;i<seiten;i++){
     Vector3 d0=D(i),d1=D(i+1);float f0=1+.09f*Sin(i%seiten*2.4f),f1=1+.09f*Sin((i+1)%seiten*2.4f);int k=n.p.Count;
     n.Viereck(a+d0*ra*f0,a+d1*ra*f1,b+d1*rb*f1,b+d0*rb*f0,l);n.Normal(k,d0);n.Normal(k+1,d1);n.Normal(k+2,d1);n.Normal(k+3,d0);
     byte t=(byte)(i%2==0?255:150);while(n.c.Count<n.p.Count)n.c.Add(new Color32(t,t,t,255));
     // Schnittflächen zeigen helles Holz.
     n.Viereck(a,a+d1*ra*f1,a+d0*ra*f0,a,1);n.Viereck(b,b+d0*rb*f0,b+d1*rb*f1,b,1);while(n.c.Count<n.p.Count)n.c.Add(new Color32(255,235,205,255));
   }
 }
 public Mesh Wegbaum(Wegstamm n)=>Stamm(new Baumbruch{ort=n.a,spitze=n.b},n.krone);public Material Holz=>holz;
 Mesh Stamm(Baumbruch b,float krone=0){
   var n=new Netz();float lang=Vector2.Distance(b.ort,b.spitze),r=Lerp(.13f,.24f,InverseLerp(1.6f,6.5f,lang));var vor=(b.spitze-b.ort)/Max(.01f,lang);
   Vector3 fuss=f.g.Szene(b.ort);Rohr(n,fuss-Vector3.up*.15f,fuss+Vector3.up*.12f,r*1.7f,r*1.15f,12);Rohr(n,fuss+Vector3.up*.12f,fuss+Vector3.up*.42f,r*1.15f,r*.95f,12);
   for(int i=0;i<5;i++){float w=i*1.256f+lang;var s=new Vector3(Cos(w),0,Sin(w))*r*.55f;Rohr(n,fuss+s+Vector3.up*.4f,fuss+s*1.1f+Vector3.up*(.56f+.12f*Sin(i*2.3f)),r*.3f,.01f,4);}
   // Der Stamm folgt dem Boden in vier Stücken.
   Vector3 Punkt(float t){float x=.45f+t*(lang-.45f);return f.g.Szene(b.ort+vor*x,r*Lerp(1,.45f,t)*.8f);}
   for(int i=0;i<4;i++)Rohr(n,Punkt(i/4f),Punkt((i+1)/4f),r*Lerp(1,.45f,i/4f),r*Lerp(1,.45f,(i+1)/4f),14);
   var quer=new Vector2(vor.y,-vor.x);
   for(int i=0;i<7;i++){
     float t=.35f+i*.09f,seite=i%2==0?1:-1;var a=Punkt(t);var q=b.ort+vor*(.45f+t*(lang-.45f)+.35f)+quer*(seite*(.55f+.25f*Sin(i*1.9f+lang)));
     Rohr(n,a,f.g.Szene(q,.12f+.4f*Abs(Sin(i*2.7f+lang))),.045f,.012f,5);
   }
   // Die Krone reicht so weit, wie sie den Weg sperrt: gegabelte Äste nach beiden Seiten.
   for(int i=0;krone>.3f&&i<14;i++){
     float t=Lerp(Fahrt.KronenAnfang,1,(i%7)/6f),seite=i%2==0?1:-1,weit=krone*(.72f+.23f*Sin(i*2.1f+lang));var a=Punkt(t);var richt=(quer*seite+vor*(.35f+.3f*Sin(i*1.3f))).normalized;var grund=b.ort+vor*(.45f+t*(lang-.45f));
     Vector3 mitte=f.g.Szene(grund+richt*weit*.55f,.18f+.5f*Abs(Sin(i*1.7f+lang))),ende=f.g.Szene(grund+richt*weit,.1f+.75f*Abs(Sin(i*2.3f+lang)));Rohr(n,a,mitte,.055f,.034f,6);Rohr(n,mitte,ende,.034f,.01f,5);
     for(int j=-1;j<2;j+=2){var z=(richt+new Vector2(richt.y,-richt.x)*(j*.8f)).normalized;Rohr(n,mitte,f.g.Szene(grund+richt*weit*.55f+z*weit*.38f,.12f+.6f*Abs(Sin(i*3.1f+j))),.022f,.006f,4);}
   }
   return n.Fertig("Gestürzter Baum");
 }
 static float Rausch(float x,float y,float s)=>PerlinNoise(x*2.3f+s*17.3f+300,y*2.3f+s*7.9f+300);
 // Aufgeworfene Mulde: Rand ragt auf, die äußerste Reihe taucht unter den Boden, damit keine Kante sichtbar bleibt.
 void Mulde(Netz n,Vector2 ort,Vector2 laengs,float halbL,float halbB,float rand,float dunkel,int seiten,int ringe,float saat){
   int k=n.p.Count;var quer=new Vector2(laengs.y,-laengs.x);float pfad=f.g.Breite(ort)>=.8f?1:.2f;
   for(int j=0;j<=ringe;j++)for(int i=0;i<seiten;i++){
     float a=i*2*PI/seiten,u=j/(float)ringe*1.3f;var d=new Vector2(Cos(a),Sin(a));float w=Rausch(d.x*1.4f,d.y*1.4f,saat),zack=u*(1+.38f*(w-.5f)*Min(1,u*1.4f));
     var q=ort+laengs*(d.x*zack*halbL)+quer*(d.y*zack*halbB);float korn=Rausch(q.x*2.1f,q.y*2.1f,saat+3);
     float wall=Exp(-(u-.86f)*(u-.86f)/.03f)*(.35f+1.3f*korn),tief=u>1.12f?-.07f*(u-1.12f)/.18f:0;
     n.p.Add(f.g.Szene(q,Min(.03f,rand*.35f+.004f)+rand*wall+tief+rand*.25f*(korn-.5f)));n.uv.Add(q*.31f);
     float innen=1-SmoothStep(0,1,InverseLerp(.7f,1.25f,u));byte t=(byte)(255*Lerp(.86f,dunkel*(.8f+.45f*korn),innen));
     n.c.Add(new Color32(t,(byte)(t*.94f),(byte)(t*.88f),(byte)(255*innen*(rand<.06f?pfad:1))));
   }
   for(int j=0;j<ringe;j++)for(int i=0;i<seiten;i++){
     int a=k+j*seiten+i,b=k+j*seiten+(i+1)%seiten,c=a+seiten,d=b+seiten;
     n.t.Add(a);n.t.Add(d);n.t.Add(c);n.t.Add(a);n.t.Add(b);n.t.Add(d);
   }
 }
 // Kantiger Brocken aus einem verzogenen Zwanzigflach.
 static readonly int[] Zwanzig={0,11,5,0,5,1,0,1,7,0,7,10,0,10,11,1,5,9,5,11,4,11,10,2,10,7,6,7,1,8,3,9,4,3,4,2,3,2,6,3,6,8,3,8,9,4,9,5,2,4,11,6,2,10,8,6,7,9,8,1};
 static void Brocken(Netz n,Vector3 ort,float gr,Func<float> los,byte ton){
   float g=1.618f;var e=new[]{new Vector3(-1,g,0),new Vector3(1,g,0),new Vector3(-1,-g,0),new Vector3(1,-g,0),new Vector3(0,-1,g),new Vector3(0,1,g),new Vector3(0,-1,-g),new Vector3(0,1,-g),new Vector3(g,0,-1),new Vector3(g,0,1),new Vector3(-g,0,-1),new Vector3(-g,0,1)};
   var q=Quaternion.Euler(0,los()*360,los()*30);var mass=new Vector3(1,.45f+.3f*los(),.65f+.4f*los())*(gr*.55f);
   for(int i=0;i<12;i++)e[i]=ort+q*Vector3.Scale(mass,e[i]*(.8f+.4f*los()));
   for(int i=0;i<60;i+=3){
     int k=n.p.Count;Vector3 a=e[Zwanzig[i]],b=e[Zwanzig[i+1]],c=e[Zwanzig[i+2]];if(Vector3.Dot(Vector3.Cross(b-a,c-a),(a+b+c)/3-ort)<0){var t=b;b=c;c=t;}
     n.p.Add(a);n.p.Add(b);n.p.Add(c);for(int j=0;j<3;j++){n.uv.Add(new Vector2(n.p[k+j].x,n.p[k+j].z));n.c.Add(new Color32(ton,ton,ton,255));n.t.Add(k+j);}
   }
 }
 GameObject Narbe(Weltnarbe b){
   var n=new Netz();uint z=(uint)(Abs(b.ort.x)*131+Abs(b.ort.y)*977)+7;float L(){z=z*1664525+1013904223;return (z>>8&0xffff)/65536f;}
   var vor=Fahrt.Richtung(b.winkel);var quer=new Vector2(vor.y,-vor.x);float dunkel=b.art==0?.42f:b.art==1?.7f:.6f;
   Mulde(n,b.ort,vor,b.r,b.r*.8f,.16f,dunkel,40,11,b.ort.x);
   // Schleifspuren der Klauen laufen aus der Mulde hinaus.
   for(int i=-1;i<=1;i++)Mulde(n,b.ort-vor*(b.r*1.25f)+quer*(i*b.r*.32f),(vor+quer*(i*.08f)).normalized,b.r*(.75f+.2f*L()),.13f,.07f,dunkel*.95f,14,5,b.ort.y+i);
   var o=Bild("Bodennarbe",n.Fertig("Bodennarbe"),erde);
   var s=new Netz();int zahl=12+(int)(b.r*5);
   for(int i=0;i<zahl;i++){float a=L()*2*PI,l=b.r*(.55f+.65f*L()),gr=.06f+.2f*L()*L();var q=b.ort+vor*(Cos(a)*l)+quer*(Sin(a)*l*.8f);Brocken(s,f.g.Szene(q,.05f+gr*.12f),gr,L,(byte)(b.art==0?120:215));}
   var st=Bild("Brocken",s.Fertig("Brocken"),stein);st.transform.SetParent(o.transform,false);return o;
 }
 // Trittsiegel einer Fährte: Echse mit Ballen und drei Zehen, Vogel mit langen Zehen, Hirsch mit zwei Schalen.
 readonly Dictionary<int,GameObject> spuren=new Dictionary<int,GameObject>();
 public int Trittsiegel{get;private set;}
 public void Faehrte(int id,int art,float hoch,List<Vector2> weg){
   if(spuren.ContainsKey(id)||weg==null||weg.Count<2)return;
   var n=new Netz();float gr=Clamp(hoch*.12f,.13f,.46f),schritt=gr*3.4f,rest=0;bool rechts=false;
   for(int i=0;i+1<weg.Count;i++){
     var v=weg[i+1]-weg[i];float l=v.magnitude;if(l<.0001f)continue;v/=l;var q=new Vector2(v.y,-v.x);
     for(rest+=l;rest>=schritt;rest-=schritt){
       rechts=!rechts;var o=weg[i+1]-v*Min(l,rest-schritt)+q*((rechts?1:-1)*gr*.95f);if(!f.g.Frei(o,.1f,true))continue;Trittsiegel++;
       if(art==2)for(int h=-1;h<=1;h+=2)Mulde(n,o+q*(h*gr*.27f),(v-q*(h*.12f)).normalized,gr*.62f,gr*.24f,gr*.1f,.45f,10,4,i+h);
       else{
         Mulde(n,o,v,gr*(art==1?.3f:.52f),gr*(art==1?.26f:.5f),gr*.1f,.45f,10,4,i);
         for(int h=-1;h<=1;h++){var w=(v+q*(h*(art==1?.62f:.45f))).normalized;Mulde(n,o+w*(gr*(art==1?.78f:.82f)),w,gr*(art==1?.55f:.28f),gr*.13f,gr*.05f,.4f,8,4,i+h*3);}
       }
     }
   }
   if(n.p.Count>0)spuren[id]=Bild("Fährte",n.Fertig("Fährte"),erde);
 }
 public void Dispose(){
   foreach(var o in bilder.Values)Weg(o);bilder.Clear();foreach(var o in spuren.Values)Weg(o);spuren.Clear();if(wurzel)Daten.Entferne(wurzel.gameObject);
   Daten.Entferne(holz);Daten.Entferne(erde);Daten.Entferne(stein);
 }
}
}
