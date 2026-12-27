using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Versunkene Mühle (Z66), Gebiet 3. Grundriss, Netze, Freiraum und Dachhöhen entstehen hier aus einem einzigen Raumplan;
// es gibt keine Dateien Weg3, Welt3, Abstand3 oder Auflage3. Wer einen Raum ändert, ändert damit Bild, Kollision und Karte.
// Kartenpunkt (x,z), Norden ist negatives z; Netze liegen in Unity bei (x, Höhe, -z).
public static class Muehlenwelt {
 public const int Id=3;
 struct Raumteil {public int x0,x1,z0,z1;public float hoch;public Raumteil(int a,int b,int c,int d,float h){x0=a;x1=b;z0=c;z1=d;hoch=h;}}
 static readonly Raumteil[] plan={
  new Raumteil(-6,6,22,33,4.6f),new Raumteil(-2,2,13,22,3.3f),new Raumteil(-12,12,-4,13,5.4f),
  new Raumteil(-19,-14,22,30,3.9f),new Raumteil(-14,-6,25,28,3.1f),new Raumteil(-18,-15,5,22,3.1f),new Raumteil(-15,-12,5,9,3.1f),
  new Raumteil(-2,2,-11,-4,3.3f),new Raumteil(-14,14,-30,-11,6.6f),new Raumteil(-2,2,-40,-30,3.5f),new Raumteil(-15,15,-66,-40,8.4f)};
 const int X0=-24,Z0=-70,NX=48,NZ=108;
 static readonly float[,] offen=Karte();
 static float[,] Karte(){var a=new float[NX,NZ];foreach(var r in plan)for(int x=r.x0;x<r.x1;x++)for(int z=r.z0;z<r.z1;z++)a[x-X0,z-Z0]=Max(a[x-X0,z-Z0],r.hoch);return a;}
 static float Hoch(int i,int j)=>i<0||j<0||i>=NX||j>=NZ?0:offen[i,j];
 public static bool Innen(Vector2 p)=>Hoch(FloorToInt(p.x)-X0,FloorToInt(p.y)-Z0)>0;

 // ---- Karte ----
 public static readonly Vector2 Wehrrad=new Vector2(-7.5f,-20),Stauhebel=new Vector2(11.5f,-53),Horn=new Vector2(9.4f,.5f),Keilkiste=new Vector2(-4.2f,-14.2f),Truhe=new Vector2(-6,-63.4f);
 internal static readonly Vector2[] pfeiler={new Vector2(-8,-47),new Vector2(8,-47),new Vector2(-8,-59),new Vector2(8,-59)},stuetzen={new Vector2(-6,4.5f),new Vector2(6,4.5f)};
 internal static readonly Vector2[] kisten={new Vector2(-11.4f,-3.4f),new Vector2(-10.2f,-3.4f),new Vector2(11.4f,12.4f),new Vector2(13.4f,-11.6f),new Vector2(13.4f,-12.8f),new Vector2(-14.6f,29.4f)};
 static Gebiet Weg(){
  var g=new Gebiet{altar=new Gebiet.Punkt{x=0,z=27.6f},elites=new[]{"Hornbläserin Quell","Radwächter Molk","Tiefenwacht"}};
  Gebiet.Ort Z(int id,string n,string text,float x,float z,float rx,float rz,float r,float h)=>new Gebiet.Ort{id=id,name=n,detail=text,x=x,z=z,rx=rx,rz=rz,r=r,h=h,c=0x5fb7b0};
  g.zones=new[]{
   Z(0,"Stollenmund","Trockener Fels, eine Quelle und der Rückweg ins Tal",0,27.5f,4,3.5f,2,0),
   Z(1,"Vorposten","Hier horcht das Wasser mit",0,4.5f,10,6.5f,2,-.6f),
   Z(2,"Radkammer","Einer hält das Rad, die anderen halten ihn",0,-20.5f,12,7.5f,2,-1.4f),
   Z(3,"Seitenstollen","Gesicherter Umweg bei Hochwasser",-16.5f,17.5f,.5f,10.5f,2,0),
   Z(4,"Unterer Gang","Hinter dem Wehrtor",0,-35,0,3,2,-2.2f),
   Z(5,"Mahlsaal","Der Wächter steigt mit dem Wasser",0,-53,13,11,2,-3)};
  Gebiet.Weg W(int a,int b,float r)=>new Gebiet.Weg{from=a,to=b,r=r};
  g.roads=new[]{W(0,1,2),W(0,3,1.5f),W(3,1,1.5f),W(1,2,2),W(2,4,2),W(4,5,2)};
  var hart=new List<Gebiet.Sperre>();void H(Vector2 p,float r)=>hart.Add(new Gebiet.Sperre{x=p.x,z=p.y,r=r});
  foreach(var p in pfeiler)H(p,.95f);foreach(var p in stuetzen)H(p,.55f);foreach(var p in kisten)H(p,.6f);
  H(Wehrrad,.45f);H(Stauhebel,.45f);H(Horn,.35f);H(Truhe,.7f);H(Keilkiste,.5f);H(new Vector2(-4.6f,30.6f),.85f);H(new Vector2(4.6f,24.4f),.35f);for(int i=0;i<4;i++)H(new Vector2(-12.7f,-22.4f+i*1.6f),1);
  for(int i=0;i<3;i++)H(new Vector2(-1.4f+i*1.4f,-64.6f),1.1f);
  g.obstacles=hart.ToArray();
  // Die Nummern 8 bis 14 braucht das übrige Spiel als Plätze; sie liegen fernab und gelten als erledigt.
  g.shrines=new Gebiet.Stelle[15];for(int i=0;i<15;i++)g.shrines[i]=new Gebiet.Stelle{id=i,name="",action="",x=600+i,z=600};
  void S(int i,string name,string tat,Vector2 p)=>g.shrines[i]=new Gebiet.Stelle{id=i,name=name,action=tat,x=p.x,z=p.y};
  S(0,"Tafel der Müllergilde","Lesen",new Vector2(4.6f,24.4f));S(1,"Klarquell","Vorräte auffüllen",new Vector2(-4.6f,30.6f));S(2,"Wehrtor","Ansehen",new Vector2(0,-28.8f));
  S(3,"Mühlentruhe","Öffnen",Truhe);S(4,"Wehrrad","Festhalten",Wehrrad);S(5,"Stauhebel","Herunterdrücken",Stauhebel);S(6,"Keilkiste","Keil setzen",Keilkiste);S(7,"Stollenausgang","Zum Glockenbruch",new Vector2(0,32));
  g.bosses=new[]{
   new Gebiet.Boss{id=0,zone=1,name="Vorposten",title="Hornbläserin Quell",lore="Bläst sie ihr Horn zu Ende, kommen drei weitere. Unterbrich sie.",c=0x82a8ff},
   new Gebiet.Boss{id=1,zone=2,name="Radkammer",title="Radwächter Molk",lore="Das Wehrrad muss 20 Sekunden gehalten werden. Ein Keil hält es allein.",c=0x74a0bf},
   new Gebiet.Boss{id=2,zone=5,name="Der Mühlwächter",title="Was das Wasser behalten hat",lore="Steht das Wasser hoch, prallt fast jeder Schlag ab. Der Stauhebel senkt es.",c=0x72fdd4}};
  Gebiet.Gegner M(int k,string n,float hp,float dmg,float speed,float r,float top,int c)=>new Gebiet.Gegner{k=k,name=n,hp=hp,damage=dmg,speed=speed,radius=r,top=top,c=c};
  g.monsters=new[]{
   M(0,"Schlammkrabbe",51,10,3.98f,.389f,1.02f,16750133),M(1,"Stollenlicht",66,13,2.1f,.42f,1.83f,16750666),M(2,"Wehrbrecher",149,18,2.32f,.66f,2.19f,16740673),
   M(3,"Strömling",60,11,4.23f,.47f,1.05f,8060921),M(4,"Hornbläserin",76,14,2.35f,.43f,1.97f,8562943),M(5,"Radwächter",161,19,1.83f,.65f,2.13f,7642623),
   M(6,"Splitterfink",79,13,4.46f,.375f,1.33f,7471049),M(7,"Tiefenauge",108,15,2.28f,.439f,1.84f,7188223),M(8,"Schleusenwächter",191,23,2.71f,.69f,2.53f,4913127),
   M(9,"Alte Schere",1499,22,2.64f,1.19f,2.05f,16752448),M(10,"Wehrsängerin",1352,24,2.53f,.92f,4.13f,4771583),M(11,"Der Mühlwächter",2710,29,2.71f,1.24f,5.08f,7536596)};
  Gebiet.Start A(int k,float x,float z,int zone,bool elite=false)=>new Gebiet.Start{k=k,x=x,z=z,zone=zone,elite=elite};
  g.spawn=new[]{A(1,7.6f,.2f,1,true),A(2,-3,1.5f,1),A(0,3,2.5f,1),A(3,-16.5f,12,3),A(5,0,-24.5f,2,true),A(1,7,-25,2),A(11,0,-56,5)};
  return g;
 }
 static Geschichten Buch(){
  Geschichten.Eintrag E(int id,string n)=>new Geschichten.Eintrag{id=id,name=n,lead="",place="",chapter="Versunkene Mühle",effect="",line="",hue="#72c9bd"};
  return new Geschichten{records=new[]{E(9,"Vorposten"),E(10,"Radkammer"),E(11,"Mahlsaal")},lines=new Geschichten.Zeile[0]};
 }
 // ---- Einspeisung an die Stelle der Dateien ----
 static readonly Dictionary<string,byte[]> bytes=new Dictionary<string,byte[]>();
 static readonly Dictionary<string,Satz> saetze=new Dictionary<string,Satz>();
 public static bool Lies(string k,out object x){
  x=k=="Weg3"?Weg():k=="Anbau3"?new Gebiet():k=="Geschichten3"?Buch():k=="Welt3"||k=="Muehltor"?Bau(k):(object)null;return x!=null;
 }
 // Gerechnete Rohdaten nach dem Verlassen hergeben; beim nächsten Betreten entstehen sie neu.
 public static void Freigeben(){bytes.Clear();saetze.Clear();}
 public static int Rohdaten{get{int n=0;foreach(var b in bytes.Values)n+=b.Length;return n;}}
 public static Stream Strom(string datei){
  if(datei=="Welt3.bin"||datei=="Welt3.hit"||datei=="Muehltor.bin")Bau(datei.Substring(0,datei.Length-4));
  else if(datei=="Abstand3.gz"){if(!bytes.ContainsKey(datei))bytes[datei]=Abstand();}
  else if(datei=="Auflage3.gz"){if(!bytes.ContainsKey(datei))bytes[datei]=Auflage();}
  return bytes.TryGetValue(datei,out var b)?new MemoryStream(b,false):null;
 }
 static byte[] Gepackt(Action<BinaryWriter> schreiben){
  var m=new MemoryStream();using(var z=new GZipStream(m,System.IO.Compression.CompressionLevel.Fastest,true))using(var b=new BinaryWriter(z))schreiben(b);return m.ToArray();
 }
 static byte[] Abstand(){
  const int n=8;int w=NX*n+1,h=NZ*n+1;
  return Gepackt(b=>{
   b.Write(0x31474557);b.Write(w);b.Write(h);b.Write(n);b.Write((float)X0);b.Write((float)-(Z0+NZ));
   for(int v=0;v<h;v++)for(int u=0;u<w;u++){
    float x=u/(float)n,z=NZ-v/(float)n;int i=Min(NX-1,(int)x),j=Min(NZ-1,(int)z);bool frei=Hoch(i,j)>0;float best=3;
    for(int a=-3;a<=3;a++)for(int c=-3;c<=3;c++)if(Hoch(i+a,j+c)>0!=frei){
     float dx=Max(0,Max(i+a-x,x-i-a-1)),dz=Max(0,Max(j+c-z,z-j-c-1));best=Min(best,Sqrt(dx*dx+dz*dz));}
    b.Write((short)RoundToInt((frei?best:-best)*1000));
   }
  });
 }
 static byte[] Auflage(){
  const int n=4;int w=NX*n+1,h=NZ*n+1;var g=Boden;
  return Gepackt(b=>{
   b.Write(0x31444f42);b.Write(w);b.Write(h);b.Write(n);b.Write((float)X0);b.Write((float)-(Z0+NZ));
   for(int v=0;v<h;v++)for(int u=0;u<w;u++){
    // Oben liegt überall Fels: im Berg regnet es nicht.
    b.Write((short)14000);b.Write((short)RoundToInt(g.GrundHoehe(new Vector2(X0+u/(float)n,Z0+NZ-v/(float)n))*1000));
   }
  });
 }
 static Gebiet boden;static Gebiet Boden{get{if(boden==null){boden=Weg();boden.id=Id;}return boden;}}

 // ---- Netze ----
 sealed class Netz {
  public readonly List<Vector3> p=new List<Vector3>(),n=new List<Vector3>();public readonly List<Color32> c=new List<Color32>();public readonly List<Vector2> uv=new List<Vector2>();public readonly List<int> ix=new List<int>();
  public float kachel=.4f;
  public void Dreieck(Vector3 a,Vector3 b,Vector3 d,Vector3 aus,Color32 f){
   var q=Vector3.Cross(b-a,d-a);if(q.sqrMagnitude<1e-10f)return;if(Vector3.Dot(q,aus)<0){var t=b;b=d;d=t;q=-q;}
   q.Normalize();foreach(var v in new[]{a,b,d}){
    ix.Add(p.Count);p.Add(v);n.Add(q);c.Add(f);
    uv.Add((Abs(q.y)>.6f?new Vector2(v.x,v.z):Abs(q.x)>Abs(q.z)?new Vector2(v.z,v.y):new Vector2(v.x,v.y))*kachel);}
  }
  public void Vier(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Vector3 aus,Color32 f){Dreieck(a,b,d,aus,f);Dreieck(a,d,e,aus,f);}
  // Viereck mit eigener Farbe je Ecke.
  public void Streifen(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Vector3 aus,Color32 fa,Color32 fb,Color32 fd,Color32 fe){
   void D(Vector3 u,Vector3 v,Vector3 w,Color32 fu,Color32 fv,Color32 fw){int n=p.Count;Dreieck(u,v,w,aus,fu);if(p.Count==n)return;for(int i=n;i<n+3;i++)c[i]=p[i]==u?fu:p[i]==v?fv:fw;}
   D(a,b,d,fa,fb,fd);D(a,d,e,fa,fd,fe);}
  // Kasten um eine Mitte, um die Hochachse gedreht.
  public void Kasten(Vector3 m,Vector3 halb,Quaternion q,Color32 f){
   Vector3 V(int x,int y,int z)=>m+q*new Vector3(x*halb.x,y*halb.y,z*halb.z);
   for(int s=-1;s<=1;s+=2){
    Vier(V(s,-1,-1),V(s,1,-1),V(s,1,1),V(s,-1,1),q*Vector3.right*s,f);Vier(V(-1,s,-1),V(1,s,-1),V(1,s,1),V(-1,s,1),q*Vector3.up*s,f);Vier(V(-1,-1,s),V(1,-1,s),V(1,1,s),V(-1,1,s),q*Vector3.forward*s,f);}
  }
  public void Balken(Vector3 a,Vector3 b,float dick,Color32 f){var d=b-a;Kasten((a+b)/2,new Vector3(dick,dick,d.magnitude/2),Quaternion.LookRotation(d,Abs(d.normalized.y)>.9f?Vector3.right:Vector3.up),f);}
  public void Saeule(Vector3 unten,Vector3 oben,float r0,float r1,int ecken,Color32 f,bool deckel=true){
   var d=(oben-unten).normalized;var s=Vector3.Cross(d,Abs(d.y)>.9f?Vector3.right:Vector3.up).normalized;var t=Vector3.Cross(d,s);
   for(int i=0;i<ecken;i++){
    float a=i*2*PI/ecken,b=(i+1)*2*PI/ecken;var u=s*Cos(a)+t*Sin(a);var v=s*Cos(b)+t*Sin(b);
    Vier(unten+u*r0,unten+v*r0,oben+v*r1,oben+u*r1,u+v,f);if(deckel){Dreieck(oben,oben+u*r1,oben+v*r1,d,f);Dreieck(unten,unten+u*r0,unten+v*r0,-d,f);}}
  }
  // Fels wird weich schattiert: gleiche Punkte teilen sich eine Normale.
  public void Glaetten(){
   var sum=new Dictionary<Vector3Int,Vector3>();Vector3Int K(Vector3 v)=>Vector3Int.RoundToInt(v*500);
   for(int i=0;i<p.Count;i++){sum.TryGetValue(K(p[i]),out var q);sum[K(p[i])]=q+n[i];}
   for(int i=0;i<p.Count;i++){var q=sum[K(p[i])];if(q.sqrMagnitude>.01f)n[i]=q.normalized;}
  }
 }
 sealed class Baukasten {
  public readonly List<Satz.Knoten> knoten=new List<Satz.Knoten>{new Satz.Knoten{label="Wurzel",parent=-1,mesh=-1,mat=-1,v=Lage(Vector3.zero)}};
  public readonly List<Netz> netze=new List<Netz>();public readonly List<int> stoff=new List<int>();
  public readonly List<Satz.Feuer> licht=new List<Satz.Feuer>(),feuer=new List<Satz.Feuer>();
  // Feste Bauteile nach Räumen trennen, damit verdeckte Räume nicht gezeichnet werden (Muehlensicht.cs). Name: "Felswand#2".
  public void Teile(){
   int n0=knoten.Count;for(int i=1;i<n0;i++){
    var o=knoten[i];var alt=netze[o.mesh];if(o.kind!=0||stoff[o.mesh]==Wasser||o.v[0]!=0||o.v[1]!=0||o.v[2]!=0||o.label=="Decke Kappe"||o.label=="Ausgang")continue;
    var neu=new Netz[Muehlensicht.Raeume];var nr=new Dictionary<int,int>[Muehlensicht.Raeume];
    for(int t=0;t<alt.ix.Count;t+=3){
     int raum=Muehlensicht.Raum(-(alt.p[alt.ix[t]].z+alt.p[alt.ix[t+1]].z+alt.p[alt.ix[t+2]].z)/3);var z=neu[raum]??=new Netz{kachel=alt.kachel};var m=nr[raum]??=new Dictionary<int,int>();
     for(int j=0;j<3;j++){int v=alt.ix[t+j];if(!m.TryGetValue(v,out int w)){w=z.p.Count;m.Add(v,w);z.p.Add(alt.p[v]);z.n.Add(alt.n[v]);z.c.Add(alt.c[v]);z.uv.Add(alt.uv[v]);}z.ix.Add(w);}
    }
    string name=o.label;bool erstes=true;
    for(int raum=0;raum<neu.Length;raum++){
     if(neu[raum]==null)continue;
     if(erstes){erstes=false;netze[o.mesh]=neu[raum];o.label=name+"#"+raum;continue;}
     knoten.Add(new Satz.Knoten{label=name+"#"+raum,parent=0,mesh=netze.Count,mat=o.mat,v=Lage(Vector3.zero),casts=o.casts});netze.Add(neu[raum]);stoff.Add(o.mat);
    }
   }
  }
  public static float[] Lage(Vector3 p)=>new[]{p.x,p.y,p.z,0,0,0,1,1,1,1};
  public Netz Neu(string name,int mat,bool schatten,Vector3 ort=default,int kind=0){
   var n=new Netz();knoten.Add(new Satz.Knoten{label=name,parent=0,mesh=netze.Count,mat=mat,kind=kind,v=Lage(ort),casts=schatten});netze.Add(n);stoff.Add(mat);return n;}
 }
 const int Fels=0,Mauer=1,Platten=2,Holz=3,Eisen=4,Glut=5,Wasser=6,Stein=7,Bruchstein=8,Putz=9;
 static Satz.Stoff[] Stoffe(){
  Satz.Stoff S(string name,int tag,float r,float g,float b,float metall,float rau,string bild,float ns=1)=>new Satz.Stoff{name=name,tag=tag,c=new[]{r,g,b},e=new float[3],metal=metall,rough=rau,opacity=1,ns=ns,tiling=new float[]{1,1,0,0},
   map=bild==""?"":bild+"_diff_1k.jpg",normal=bild==""?"":bild+"_nor_gl_1k.jpg",mask=bild==""?"":bild+"_arm_1k.jpg"};
  var l=new[]{S("Bauwerk",5,.46f,.45f,.44f,.05f,.9f,"rocky_terrain",1.15f),S("Bauwerk",5,.5f,.46f,.4f,.05f,.9f,"muehle_quader"),S("Mauer",4,.42f,.44f,.44f,.06f,.72f,"slate_floor_04",.8f),
   S("Bauwerk",5,.62f,.5f,.38f,.03f,.8f,"wood_planks"),S("Metall",2,.12f,.115f,.11f,.7f,.5f,""),S("Glut",3,1,.36f,.08f,.1f,.6f,""),S("Wasser",7,.02f,.17f,.17f,.215f,.188f,""),S("Stein",0,.34f,.33f,.31f,.05f,.85f,""),
   S("Bauwerk",5,.62f,.58f,.53f,.05f,.86f,"muehle_bruchstein"),S("Bauwerk",5,.44f,.41f,.37f,.03f,.92f,"muehle_putzmauer")};
  l[Glut].e=new[]{2.4f,.75f,.13f};return l;
 }
 // Marke der höchsten Flut über dem Boden, passend zum Wasserrand der Wandständer (0,45 m bei 4,55 m Höhe).
 internal static float Flutlinie(float hoch)=>hoch>8?.72f:hoch>6?.56f:.46f;
 static int Mauerzahl(int n){n=(n<<13)^n;return (n*(n*n*15731+789221)+1376312589)&0x7fffffff;}
 // Felder zwischen den Wandständern: an den Längswänden nach den Deckenbalken, an den Stirnwänden alle fünf Meter.
 static int Mauerfeld(float x,float z,bool laengs){
  int raum=Muehlensicht.Raum(z);if(!laengs)return Abs(FloorToInt((x+2.5f)/5)+raum+(z<-45||z>-25&&z<-15?1:0))%3;
  float f=raum==1?(z+1.5f)/4:raum==2?(z+27.3f)/4.6f:(z+63)/5;return Abs(FloorToInt(f)*2+raum+(x>0?1:0))%3;}
 static Color32 Schlammton(float a)=>new Color32(Ton(.74f*a),Ton(.68f*a),Ton(.55f*a),255);
 // Abstand zur Flutmarke: Schlamm, dunkle Kante, Kalkrand, trockener Stein; die letzte Stufe reicht bis zum Ende der Mauerlage.
 static readonly (float d,int art)[] schlammstufen={(-.14f,0),(-.02f,1),(.03f,2),(.09f,2),(.17f,3),(0,4)};
 static Color32 Schlamm(float d,float ton){
  if(d<-.10f)return Schlammton(.52f);if(d<.005f)return Schlammton(.40f);
  return d<.13f?new Color32(Ton(ton*1.62f),Ton(ton*1.54f),Ton(ton*1.32f),255):Grauton(ton);}
 static float Rausch(Vector3 p)=>.5f+.25f*(Sin(p.x*1.31f+1.7f*Sin(p.z*.83f+p.y*.6f))+Sin(p.z*1.17f+p.y*1.9f-1.3f*Sin(p.x*.71f+p.y)));
 static byte Ton(float a)=>(byte)Clamp(RoundToInt(a*255),0,255);
 static Color32 Grauton(float a,float warm=0)=>new Color32(Ton(a+warm),Ton(a),Ton(a-warm),255);
 static Satz Bau(string k){
  if(saetze.TryGetValue(k,out var fertig))return fertig;
  var b=new Baukasten();if(k=="Welt3"){Halle(b);b.Teile();}else Tor(b);
  var satz=new Satz{objects=b.knoten.ToArray(),materials=Stoffe(),clips=new Satz.Folge[0],lights=b.licht.ToArray(),fires=b.feuer.ToArray(),geos=new Satz.Flaeche[b.netze.Count],center=new float[3]};
  var m=new MemoryStream();var aus=new BinaryWriter(m);var hm=new MemoryStream();var hit=new BinaryWriter(hm);
  for(int i=0;i<b.netze.Count;i++){
   var n=b.netze[i];satz.geos[i]=new Satz.Flaeche{offset=(int)m.Position,count=n.p.Count,indices=n.ix.Count};var st=satz.materials[b.stoff[i]];
   for(int j=0;j<n.p.Count;j++){
    var p=n.p[j];var q=n.n[j];var c=n.c[j];aus.Write(p.x);aus.Write(p.y);aus.Write(p.z);aus.Write(q.x);aus.Write(q.y);aus.Write(q.z);aus.Write(c.r);aus.Write(c.g);aus.Write(c.b);aus.Write(c.a);aus.Write(n.uv[j].x);aus.Write(n.uv[j].y);}
   foreach(int x in n.ix)aus.Write(x);
   // Strahlentabelle: Farbe als Wurzelwert, Glut als Kennbit, darüber die Stoffart; danach die Normale.
   for(int j=0;j<n.ix.Count;j+=3){
    var c=n.c[n.ix[j]];var q=n.n[n.ix[j]];float hell=st.map==""?1:.62f;uint F(float linear,byte v)=>Ton(Sqrt(linear*hell)*v/255f);uint N(float v)=>Ton(v*.5f+.5f);
    hit.Write(F(st.c[0],c.r)|F(st.c[1],c.g)<<8|F(st.c[2],c.b)<<16|(st.tag==3?1u<<24:0)|(uint)st.tag<<25);hit.Write(N(q.x)|N(q.y)<<8|N(q.z)<<16);}
  }
  bytes[k+".bin"]=m.ToArray();bytes[k+".hit"]=hm.ToArray();return saetze[k]=satz;
 }
 static void Halle(Baukasten b){
  var g=Boden;float H(float x,float z)=>g.GrundHoehe(new Vector2(x,z));Vector3 U(float x,float z,float h=0)=>new Vector3(x,H(x,z)+h,-z);
  Netz fels=b.Neu("Felswand",Fels,true),mauer=b.Neu("Mauerwerk",Mauer,true),decke=b.Neu("Decke",Fels,true),platten=b.Neu("Bodenplatten",Platten,false),sohle=b.Neu("Stollensohle",Fels,false),holz=b.Neu("Zimmerung",Holz,true),deckbalken=b.Neu("Decke Balken",Holz,false),
   eisen=b.Neu("Beschläge",Eisen,true),glut=b.Neu("Glut",Glut,false),stein=b.Neu("Quelle",Stein,true);
  // Drei Mauerarten, je Feld zwischen zwei Wandständern eine. Die Teile "Altgerät" zeichnet Buehne/Muehlengeraet.cs durch Modelle neu; ohne Modelle bleiben sie stehen.
  Netz bruch=b.Neu("Bruchsteinmauer",Bruchstein,true),putz=b.Neu("Putzmauer",Putz,true),altholz=b.Neu("Altgerät Holz",Holz,true),alteisen=b.Neu("Altgerät Eisen",Eisen,true),altstein=b.Neu("Altgerät Stein",Stein,true);
  bruch.kachel=.36f;putz.kachel=.40f;altholz.kachel=.55f;var art=new[]{mauer,bruch,putz};
  fels.kachel=decke.kachel=sohle.kachel=.3f;platten.kachel=.42f;mauer.kachel=.42f;holz.kachel=deckbalken.kachel=.55f;
  bool Saal(int i,int j)=>Hoch(i,j)>4;
  // Eckpunkte des Rasters weichen in den Fels zurück, nie in den Raum: der Freiraum bleibt gültig.
  Vector3 Rueck(float x,float y,float z){
   var d=Vector2.zero;int i=FloorToInt(x-.01f)-X0,j=FloorToInt(z-.01f)-Z0,i2=FloorToInt(x+.01f)-X0,j2=FloorToInt(z+.01f)-Z0;
   void V(int a,int c){if(Hoch(a,c)<=0)d+=new Vector2(X0+a+.5f-x,Z0+c+.5f-z);}
   V(i,j);V(i2,j);V(i,j2);V(i2,j2);var p=new Vector3(x,y,-z);if(d.sqrMagnitude<.001f)return p;d.Normalize();float t=.55f*Rausch(p);return p+new Vector3(d.x*t,0,-d.y*t);
  }
  for(int i=0;i<NX;i++)for(int j=0;j<NZ;j++){
   float x=X0+i,z=Z0+j,hoch=Hoch(i,j);
   bool rand=false;for(int a=-1;a<=1&&!rand;a++)for(int c=-1;c<=1;c++)if(Hoch(i+a,j+c)>0){rand=true;break;}if(!rand)continue;
   bool saal=Saal(i,j);for(int a=-1;a<=1&&hoch<=0&&!saal;a++)for(int c=-1;c<=1;c++)if(Saal(i+a,j+c))saal=true;
   for(int a=0;a<2;a++)for(int c=0;c<2;c++){
    float u=x+a*.5f,v=z+c*.5f;var f=Grauton(.8f+.14f*Rausch(new Vector3(u,0,v)));
    (saal?platten:sohle).Vier(U(u,v),U(u+.5f,v),U(u+.5f,v+.5f),U(u,v+.5f),Vector3.up,f);}
   float top=hoch;if(hoch<=0)for(int a=-1;a<=1;a++)for(int c=-1;c<=1;c++)top=Max(top,Hoch(i+a,j+c));
   Vector3 D(float u,float v)=>U(u,v,top-.35f*Rausch(new Vector3(u,3,v)));
   decke.Vier(D(x,z),D(x+1,z),D(x+1,z+1),D(x,z+1),Vector3.down,Grauton(.62f));
   if(hoch<=0)continue;
   for(int s=0;s<4;s++){
    int a=s==0?1:s==1?-1:0,c=s==2?1:s==3?-1:0;float nach=Hoch(i+a,j+c);if(nach>=hoch)continue;
    var p=new Vector2(x+.5f+a*.5f,z+.5f+c*.5f);var q=new Vector2(Abs(c),Abs(a))*.5f;var ein=new Vector3(-a,0,c);bool sockel=saal&&nach<=0;
    for(int l=0;l<2;l++){
     var p0=p+q*(l-1);var p1=p0+q;int stufen=nach>0?2:6;float ab=nach>0?nach-.4f:-.1f;int feld=Mauerfeld(x+.5f,z+.5f,a!=0),mauerhoch=2+Abs(Mauerzahl(RoundToInt(p0.x*2)*7+RoundToInt(p0.y*2)))%2+(l+feld)%2;var wand=art[feld%3];
     for(int e=0;e<stufen;e++){
      float t0=Lerp(ab,hoch,e/(float)stufen),t1=Lerp(ab,hoch,(e+1f)/stufen);bool gemauert=sockel&&e<mauerhoch;
      Vector3 R(Vector2 o,float t)=>Rueck(o.x,H(o.x,o.y)+t,o.y);
      float Ton1(float h)=>Lerp(.55f,.95f,Clamp01(h/2))*(1-.25f*Clamp01(h/8));Vector3 a0=R(p0,t0),a1=R(p1,t0),b0=R(p0,t1),b1=R(p1,t1);
      if(!sockel||e>1){(gemauert?wand:fels).Streifen(a0,a1,b1,b0,ein,Grauton(Ton1(t0)),Grauton(Ton1(t0)),Grauton(Ton1(t1)),Grauton(Ton1(t1)));continue;}
      // Wasserlinie: dieselbe Fläche, feiner geteilt, damit Schlamm und Kalkrand auf Fluthöhe liegen.
      float flut=Flutlinie(hoch)+.05f*Sin(p0.x*2.3f+p0.y*1.7f),flut1=Flutlinie(hoch)+.05f*Sin(p1.x*2.3f+p1.y*1.7f);float alt0=t0,alt1=t0;
      foreach(var (d,art1) in schlammstufen){float h0=art1==4?t1:Clamp(flut+d,t0,t1),h1=art1==4?t1:Clamp(flut1+d,t0,t1);if(h0<=alt0&&h1<=alt1)continue;
       Vector3 A(float h)=>Vector3.Lerp(a0,b0,(h-t0)/(t1-t0));Vector3 B(float h)=>Vector3.Lerp(a1,b1,(h-t0)/(t1-t0));
       wand.Streifen(A(alt0),B(alt1),B(h1),A(h0),ein,Schlamm(alt0-flut,Ton1(alt0)),Schlamm(alt1-flut1,Ton1(alt1)),Schlamm(h1-flut1,Ton1(h1)),Schlamm(h0-flut,Ton1(h0)));alt0=h0;alt1=h1;}}
    }
   }
  }
  // Kappe über allem: hält das Außenlicht von den Nähten zwischen Wand und Decke fern.
  b.Neu("Decke Kappe",Fels,true).Kasten(new Vector3(0,11,16),new Vector3(50,.2f,80),Quaternion.identity,Grauton(.3f));
  fels.Glaetten();mauer.Glaetten();bruch.Glaetten();putz.Glaetten();decke.Glaetten();sohle.Glaetten();platten.Glaetten();
  var hell=Grauton(.9f,.03f);var dunkel=Grauton(.62f,.03f);
  // Türstöcke in den Stollen
  void Stock(float x,float z,bool laengs,float halb,float hoch){
   Vector3 L(float s,float h)=>laengs?U(x+s,z,h):U(x,z+s,h);float w=halb-.02f;holz.Balken(L(-w,-.1f),L(-w,hoch),.13f,hell);holz.Balken(L(w,-.1f),L(w,hoch),.13f,hell);deckbalken.Balken(L(-w-.2f,hoch),L(w+.2f,hoch),.16f,dunkel);}
  foreach(float z in new[]{21.4f,17.6f,14f,-5f,-10.4f,-31.2f,-35,-39})Stock(0,z,true,2,2.95f);
  foreach(float z in new[]{20.5f,16.5f,12.5f})Stock(-16.5f,z,true,1.5f,2.75f);foreach(float x in new[]{-7f,-10,-13})Stock(x,26.5f,false,1.5f,2.75f);
  for(int i=0;i<4;i++)deckbalken.Balken(U(-12.2f,-1.5f+i*4,4.7f),U(12.2f,-1.5f+i*4,4.7f),.17f,dunkel);
  for(int i=0;i<4;i++)deckbalken.Balken(U(-14.2f,-13.5f-i*4.6f,5.8f),U(14.2f,-13.5f-i*4.6f,5.8f),.2f,dunkel);
  for(int i=0;i<5;i++)deckbalken.Balken(U(-15.2f,-43-i*5,7.4f),U(15.2f,-43-i*5,7.4f),.24f,dunkel);
  foreach(var p in stuetzen){holz.Balken(U(p.x,p.y,-.1f),U(p.x,p.y,4.8f),.24f,hell);eisen.Saeule(U(p.x,p.y,.5f),U(p.x,p.y,.62f),.38f,.38f,8,hell);}
  foreach(var p in pfeiler){bruch.Saeule(U(p.x,p.y,-.1f),U(p.x,p.y,.55f),.9f,.85f,8,Schlammton(.62f));bruch.Saeule(U(p.x,p.y,.5f),U(p.x,p.y,.74f),.66f,.658f,8,Schlammton(.8f),false);bruch.Saeule(U(p.x,p.y,.74f),U(p.x,p.y,7.6f),.658f,.6f,8,hell);bruch.Saeule(U(p.x,p.y,7),U(p.x,p.y,8.2f),.6f,1.1f,8,dunkel);}
  for(int i=0;i<kisten.Length;i++){var p=kisten[i];var q=Quaternion.Euler(0,i*37,0);altholz.Kasten(U(p.x,p.y,.45f),new Vector3(.42f,.45f,.42f),q,hell);foreach(float y in new[]{.12f,.78f})alteisen.Kasten(U(p.x,p.y,y),new Vector3(.435f,.03f,.435f),q,hell);}
  // Mühlrad an der Westwand der Radkammer; dreht sich, wenn das Wehr offen ist.
  float achse=2.35f;var rad=b.Neu("Mühlrad",Holz,true,U(-12.7f,-20,achse));rad.kachel=.55f;
  for(int i=0;i<12;i++){
   var a=Quaternion.Euler(i*30,0,0);var d=a*Vector3.up;var n=Quaternion.Euler(i*30+30,0,0)*Vector3.up;
   foreach(float s in new[]{-.7f,.7f}){rad.Balken(new Vector3(s,0,0),d*2.05f+Vector3.right*s,.07f,hell);rad.Balken(d*2.05f+Vector3.right*s,n*2.05f+Vector3.right*s,.1f,dunkel);}
   rad.Kasten(d*2.1f,new Vector3(.78f,.26f,.04f),a,hell);}
  rad.Saeule(new Vector3(-1.1f,0,0),new Vector3(1.2f,0,0),.2f,.2f,10,dunkel);altholz.Balken(U(-11.35f,-20,-.1f),U(-11.35f,-20,achse+.2f),.16f,dunkel);
  void Drehkreuz(string name,Vector2 o){
   var r=b.Neu(name,Holz,true,U(o.x,o.y,1.05f));altholz.Saeule(U(o.x,o.y,-.1f),U(o.x,o.y,1),.3f,.22f,10,dunkel);alteisen.Saeule(U(o.x,o.y,.9f),U(o.x,o.y,1.02f),.27f,.27f,10,hell);
   r.Saeule(new Vector3(0,-.08f,0),new Vector3(0,.16f,0),.2f,.2f,10,hell);for(int i=0;i<4;i++){var d=Quaternion.Euler(0,i*90,0)*Vector3.forward;r.Balken(d*.1f+Vector3.up*.04f,d*.95f+Vector3.up*.04f,.05f,hell);}}
  Drehkreuz("Wehrrad",Wehrrad);Drehkreuz("Stauhebel",Stauhebel);
  // Wehrtor
  var tor=b.Neu("Wehrtor",Eisen,true,U(0,-30.5f),2);for(int i=0;i<9;i++)tor.Balken(new Vector3(-2+i*.5f,-.1f,0),new Vector3(-2+i*.5f,3.4f,0),.05f,hell);foreach(float y in new[]{.4f,1.5f,2.6f})tor.Kasten(new Vector3(0,y,0),new Vector3(2.15f,.06f,.07f),Quaternion.identity,hell);
  // Horn des Vorpostens
  holz.Balken(U(Horn.x,Horn.y,-.1f),U(Horn.x,Horn.y,1.5f),.1f,dunkel);eisen.Saeule(U(Horn.x+.7f,Horn.y,1.62f),U(Horn.x-.75f,Horn.y,1.78f),.05f,.26f,12,Grauton(1,.05f),false);
  // Mahlwerk am Kopf des Saals und die Truhe daneben
  for(int i=0;i<3;i++){float x=-1.4f+i*1.4f;altstein.Saeule(U(x,-64.6f,-.05f),U(x,-64.6f,.5f),.9f,.9f,18,hell);altstein.Saeule(U(x,-64.6f,.54f),U(x,-64.6f,.9f),.86f,.86f,18,dunkel);altholz.Balken(U(x,-64.6f,.8f),U(x,-64.6f,4),.09f,hell);}
  holz.Balken(U(-3,-64.6f,4),U(3,-64.6f,4),.16f,dunkel);
  altholz.Kasten(U(Truhe.x,Truhe.y,.32f),new Vector3(.62f,.32f,.4f),Quaternion.identity,hell);foreach(float x in new[]{-.45f,.45f})alteisen.Kasten(U(Truhe.x+x,Truhe.y,.33f),new Vector3(.05f,.345f,.42f),Quaternion.identity,hell);
  var deckel=b.Neu("Truhe",Holz,true,U(Truhe.x,Truhe.y,.64f)+Vector3.back*-.4f,3);b.knoten[b.knoten.Count-1].key=3;deckel.kachel=.55f;deckel.Kasten(new Vector3(0,.09f,-.4f),new Vector3(.64f,.09f,.42f),Quaternion.identity,dunkel);
  altholz.Kasten(U(Keilkiste.x,Keilkiste.y,.25f),new Vector3(.5f,.25f,.32f),Quaternion.Euler(0,20,0),hell);for(int i=0;i<4;i++)holz.Kasten(U(Keilkiste.x-.3f+i*.2f,Keilkiste.y,.55f),new Vector3(.07f,.1f,.24f),Quaternion.Euler(12,20+i*7,0),Grauton(1,.04f));
  // Tafel und Quelle am Stollenmund
  Tafel(holz,U(4.6f,24.4f),180,hell);stein.Saeule(U(-4.6f,30.6f,-.1f),U(-4.6f,30.6f,.62f),.7f,.85f,14,hell);b.Neu("Quellspiegel",Wasser,false).Saeule(U(-4.6f,30.6f,.5f),U(-4.6f,30.6f,.63f),.7f,.7f,14,hell);
  // Tageslicht am Ausgang, dazu der Türstock aus schweren Balken (Buehne/Muehlenausgang.cs)
  foreach(float x in new[]{-1.42f,1.42f})holz.Balken(U(x,32.94f,-.12f),U(x,32.94f,2.62f),.17f,hell);deckbalken.Balken(U(-1.85f,32.92f,2.76f),U(1.85f,32.92f,2.76f),.2f,dunkel);
  Netz tag=b.Neu("Ausgang",Glut,false);tag.Vier(U(-1.3f,33.05f,-.1f),U(1.3f,33.05f,-.1f),U(1.3f,33.05f,2.6f),U(-1.3f,33.05f,2.6f),Vector3.forward,new Color32(118,150,170,255));
  b.licht.Add(new Satz.Feuer{x=0,y=2,z=31.6f,radius=9,power=5,wave=0,c=new[]{.62f,.8f,1}});
  // Wassertafeln: Lage kommt aus dem Zustand der Mühle (Muehlenbild)
  void Teich(string name,float x0,float x1,float z0,float z1){var t=b.Neu(name,Wasser,false);for(float x=x0;x<x1;x+=2)for(float z=z0;z<z1;z+=2)t.Vier(new Vector3(x,0,-z),new Vector3(Min(x1,x+2),0,-z),new Vector3(Min(x1,x+2),0,-Min(z1,z+2)),new Vector3(x,0,-Min(z1,z+2)),Vector3.up,Grauton(.9f));}
  Teich("Wasser Stollen",-2.6f,2.6f,12.6f,21.6f);Teich("Wasser Radkammer",-14.6f,14.6f,-30.4f,-10.6f);Teich("Wasser Saal",-15.6f,15.6f,-66.6f,-39.6f);
  var sperre=b.Neu("Hochwassersperre",Holz,true,U(0,21.4f));for(int i=0;i<4;i++)sperre.Kasten(new Vector3(0,.35f+i*.62f,0),new Vector3(2.1f,.13f,.05f),Quaternion.Euler(0,0,(i%2*2-1)*4),hell);
  // Kanten auf Wasserhöhe für Schaum und Ringe (Buehne/Kellerwasser.cs)
  var schnitt=new List<(List<Vector3>,List<int>,Vector3,bool)>();foreach(var o in b.knoten)if(o.mesh>=0&&b.stoff[o.mesh]!=Wasser&&!o.label.StartsWith("Decke")&&o.label!="Mühlrad"&&o.label!="Hochwassersperre")
   schnitt.Add((b.netze[o.mesh].p,b.netze[o.mesh].ix,new Vector3(o.v[0],o.v[1],o.v[2]),b.netze[o.mesh]!=fels&&b.netze[o.mesh]!=mauer&&b.netze[o.mesh]!=bruch&&b.netze[o.mesh]!=putz));
  Kellerwasser.Schneiden(schnitt,H(0,20)+.12f,H(0,-20)+.15f,H(0,-53)+.3f);
  // Fackeln
  void Fackel(float x,float z,float nx,float nz,float kraft=6){
   var w=U(x,z,2.15f);var v=new Vector3(nx,0,-nz);eisen.Balken(w-v*.25f,w+v*.16f,.03f,hell);eisen.Saeule(w+v*.18f+Vector3.down*.18f,w+v*.18f+Vector3.up*.06f,.05f,.12f,8,hell);glut.Saeule(w+v*.18f+Vector3.up*.05f,w+v*.18f+Vector3.up*.1f,.1f,.08f,8,hell);
   var o=w+v*.18f;var c=new[]{1,.47f,.13f};b.feuer.Add(new Satz.Feuer{x=o.x,y=o.y+.12f,z=-o.z,size=.46f,c=c});b.licht.Add(new Satz.Feuer{x=o.x+v.x*.3f,y=o.y+.45f,z=-(o.z+v.z*.3f),radius=8.5f,power=kraft,wave=.07f,c=c});}
  Fackel(-5.9f,24,1,0);Fackel(5.9f,29,-1,0);Fackel(-1.95f,17.5f,1,0,3.5f);
  Fackel(-11.9f,1,1,0);Fackel(11.9f,6,-1,0);Fackel(-6,12.9f,0,-1);Fackel(6,12.9f,0,-1);Fackel(5,-3.9f,0,1);Fackel(-5,-3.9f,0,1);
  Fackel(-18.9f,26,1,0);Fackel(-17.9f,16,1,0,4);Fackel(-17.9f,9,1,0,4);Fackel(-9.5f,27.9f,0,-1,3.5f);
  Fackel(1.95f,-7.5f,-1,0,3.5f);Fackel(-8,-11.1f,0,-1);Fackel(8,-11.1f,0,-1);Fackel(13.9f,-20,-1,0);Fackel(-6,-29.9f,0,1);Fackel(6,-29.9f,0,1);Fackel(-1.95f,-35,1,0,3.5f);
  foreach(float z in new[]{-44f,-53,-62}){Fackel(-14.9f,z,1,0,7);Fackel(14.9f,z,-1,0,7);}Fackel(-7,-40.1f,0,-1,7);Fackel(7,-40.1f,0,-1,7);Fackel(-9,-65.9f,0,1,7);Fackel(9,-65.9f,0,1,7);
  // Rad und Saal waren zu dunkel: Fackeln am Achspfosten des Mühlrads, an der Westwand daneben und innen an den Pfeilern.
  Fackel(-11.2f,-20,1,0,7);Fackel(-13.9f,-14.5f,1,0);Fackel(-13.9f,-26.5f,1,0);
  // Widerschein der Fackeln ohne eigene Flamme, damit auch Boden, Räder und Wände in der Raummitte zu erkennen sind.
  foreach(var p in new[]{new Vector2(-9,-20),new Vector2(6,-20),new Vector2(0,-46),new Vector2(0,-60)})b.licht.Add(new Satz.Feuer{x=p.x,y=H(p.x,p.y)+3.4f,z=p.y,radius=17,power=15,wave=0,c=new[]{1,.74f,.5f}});
  foreach(var p in pfeiler)Fackel(p.x-Sign(p.x)*.66f,p.y,-Sign(p.x),0,7);
  foreach(var p in new[]{new Vector2(0,-53),new Vector2(0,-20),new Vector2(0,4)})b.licht.Add(new Satz.Feuer{x=p.x,y=H(p.x,p.y)+4.2f,z=p.y,radius=15,power=5.5f,wave=0,c=new[]{.3f,.72f,.8f}});
 }
 static void Tafel(Netz holz,Vector3 fuss,float dreh,Color32 f){
  var q=Quaternion.Euler(0,dreh,0);foreach(float s in new[]{-.62f,.62f})holz.Balken(fuss+q*new Vector3(s,-.2f,0),fuss+q*new Vector3(s,1.95f,0),.07f,f);
  holz.Kasten(fuss+q*new Vector3(0,1.35f,0),new Vector3(.74f,.42f,.035f),q,Grauton(1,.05f));holz.Kasten(fuss+q*new Vector3(0,1.98f,0),new Vector3(.86f,.05f,.18f),q,f);
 }
 // Eingang im Glockenbruch: gezimmertes Portal im Hang mit Tafel. Ursprung am Fuß der Schwelle, Blick nach vorn ist +z.
 static void Tor(Baukasten b){
  Netz mauer=b.Neu("Portal",Mauer,true),holz=b.Neu("Zimmerung",Holz,true),fels=b.Neu("Schüttung",Fels,true),dunkel=b.Neu("Stollen",Stein,false),eisen=b.Neu("Beschläge",Eisen,true),glut=b.Neu("Glut",Glut,false);
  mauer.kachel=.42f;holz.kachel=.55f;fels.kachel=.3f;var hell=Grauton(.92f,.03f);var i=Quaternion.identity;
  foreach(float s in new[]{-1.75f,1.75f})mauer.Kasten(new Vector3(s,1.1f,-.5f),new Vector3(.5f,1.9f,.9f),i,hell);mauer.Kasten(new Vector3(0,3.25f,-.5f),new Vector3(2.35f,.4f,.95f),i,hell);
  // Zweiflügeliges Tor vor dem Felsen; der Spalt zeigt das Dunkel dahinter.
  dunkel.Kasten(new Vector3(0,.9f,.06f),new Vector3(1.3f,1.9f,.03f),i,new Color32(16,17,18,255));
  foreach(float s in new[]{-1f,1f}){for(int j=0;j<4;j++)holz.Kasten(new Vector3(s*(.17f+j*.27f),.95f,.2f),new Vector3(.125f,1.62f+.03f*(j%2),.045f),i,Grauton(.7f+.07f*((j*5+(s>0?2:0))%4),.03f));
   foreach(float y in new[]{.35f,1.95f})eisen.Kasten(new Vector3(s*.58f,y,.26f),new Vector3(.52f,.045f,.02f),i,hell);eisen.Saeule(new Vector3(s*.2f,1.12f,.25f),new Vector3(s*.2f,1.12f,.31f),.07f,.07f,10,hell);}
  foreach(float s in new[]{-1.15f,1.15f})holz.Balken(new Vector3(s,-.8f,.42f),new Vector3(s,2.6f,.42f),.12f,hell);holz.Balken(new Vector3(-1.45f,2.66f,.42f),new Vector3(1.45f,2.66f,.42f),.14f,hell);
  // Fels und Erde schließen das Portal an den Hang an.
  Vector3 K(float a,float h){float w=a*PI;var p=new Vector3(-Cos(w)*(3.6f-h*.42f),h==0?-3:-1.1f+h*1.35f,-.7f-Sin(w)*(3.9f-h*.5f));return p+new Vector3(Rausch(p)-.5f,.5f*Rausch(p*1.7f),Rausch(p*1.3f)-.5f)*.7f;}
  for(int a=0;a<12;a++)for(int h=0;h<4;h++)fels.Vier(K(a/12f,h),K((a+1)/12f,h),K((a+1)/12f,h+1),K(a/12f,h+1),new Vector3(-Cos((a+.5f)/12*PI),.5f,-Sin((a+.5f)/12*PI)),Grauton(.8f));
  var spitze=new Vector3(0,4.5f,-2);for(int a=0;a<12;a++)fels.Dreieck(K(a/12f,4),K((a+1)/12f,4),spitze,Vector3.up,Grauton(.8f));fels.Glaetten();
  Tafel(holz,new Vector3(3.1f,0,1.1f),0,hell);
  eisen.Saeule(new Vector3(-1.75f,2.2f,.5f),new Vector3(-1.75f,2.45f,.5f),.12f,.15f,8,hell);glut.Saeule(new Vector3(-1.75f,2.45f,.5f),new Vector3(-1.75f,2.62f,.5f),.1f,.05f,8,hell);
 }
}
}
