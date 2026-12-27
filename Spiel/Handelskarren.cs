using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Der Wagen zeigt die wirkliche Fracht der laufenden Reise und besitzt selbst keine Ware.
// Maße: Kasten 1,34 × 1,78 m, Spur 1,56 m, Raddurchmesser 0,84 m. Vorn ist lokal -z.
public sealed class Handelskarren:IDisposable {
 const float Halbmesser=.42f,HalbeSpur=.78f;
 const int Dunkel=0,Hell=1,Eisen=2,Leinen=3,Leder=4,Ware=5;
 readonly GameObject wurzel,ladung,plane,rolle;
 readonly Transform links,rechts;readonly Transform[] deichsel=new Transform[2];
 readonly Material[] stoffe=new Material[6];
 readonly List<Mesh> netze=new List<Mesh>();readonly Mesh ladungNetz;int ladungMenge=-1,ladungArt=-1;
 readonly float[] radWinkel=new float[2];readonly Vector3[] radOrt=new Vector3[2];readonly float[] rollweg=new float[2];bool radBekannt;
 // Abgerollter Weg je Rad in m, 0 = links (lokal -x). Liest Wagenklang.cs.
 public float Rollweg(int i)=>rollweg[i];
 readonly Mesh handSchaft;readonly Mesh[] gabel=new Mesh[2];bool angespannt;
 Vector2 schwung,schwungTempo;float federWeg,federTempo,tempoAlt;
 public int SichtbareFracht{get;private set;} public int SichtbareArt{get;private set;}
 static Material Stoff(string name,Color farbe,float art=0){var m=new Material(Daten.Effekt("WegHolz")){name=name};m.SetVector("_Dye",QualitySettings.activeColorSpace==ColorSpace.Linear?farbe.linear:farbe);if(m.HasProperty("_Art"))m.SetFloat("_Art",art);return m;}
 // Ein Zeichenaufruf je benutztem Stoff: leere Stoffe werden weggelassen.
 GameObject Baugruppe(string name,Transform eltern,Karrennetz n,bool behalten=true){
   var go=new GameObject(name);go.layer=28;go.transform.SetParent(eltern,false);var m=n.Fertig("Karren · "+name);if(behalten)netze.Add(m);
   go.AddComponent<MeshFilter>().sharedMesh=m;go.AddComponent<MeshRenderer>();Stoffe(go,m);return go;
 }
 void Stoffe(GameObject go,Mesh m){
   var liste=new List<Material>();var teile=new List<int[]>();for(int i=0;i<m.subMeshCount;i++){var t=m.GetTriangles(i);if(t.Length>0){teile.Add(t);liste.Add(stoffe[i]);}}
   m.subMeshCount=teile.Count;for(int i=0;i<teile.Count;i++)m.SetTriangles(teile[i],i,false);m.RecalculateBounds();go.GetComponent<MeshRenderer>().sharedMaterials=liste.ToArray();
 }
 static Karrennetz Kasten(){
   var n=new Karrennetz(6,1210);
   // Fahrgestell: Langbäume, Querhölzer und Achsbock
   foreach(float x in new[]{-.42f,.42f})n.Bohle(new Vector3(x,.615f,-.88f),new Vector3(x,.615f,.88f),Vector3.right,.075f,.085f,Dunkel,.009f);
   foreach(float z in new[]{-.62f,.62f})n.Bohle(new Vector3(-.655f,.622f,z),new Vector3(.655f,.622f,z),Vector3.forward,.07f,.07f,Dunkel,.008f);
   n.Bohle(new Vector3(-.60f,.505f,0),new Vector3(.60f,.505f,0),Vector3.forward,.12f,.15f,Dunkel,.014f);
   n.Dreh(new Vector3(-.80f,.42f,0),Quaternion.Euler(0,0,-90),new[]{new Vector2(0,0),new Vector2(.024f,0),new Vector2(.024f,1.60f),new Vector2(0,1.60f)},12,Eisen);
   foreach(float x in new[]{-.42f,.42f}){n.Linie(new Vector3(x,.585f,.066f),new Vector3(x,.40f,.066f),Vector3.right,.045f,.006f,Eisen);n.Linie(new Vector3(x,.585f,-.066f),new Vector3(x,.40f,-.066f),Vector3.right,.045f,.006f,Eisen);n.Linie(new Vector3(x,.395f,-.066f),new Vector3(x,.395f,.066f),Vector3.right,.045f,.006f,Eisen);}
   // Boden aus fünf ungleichen Bohlen
   for(int i=0;i<5;i++){float x=-.52f+i*.26f,ende=n.Los(-.012f,.012f);n.Bohle(new Vector3(x,.682f,-.868f+ende),new Vector3(x,.682f,.868f+ende),Vector3.right,.252f,.036f,i%2==0?Dunkel:Hell,.005f,1,Dunkel);foreach(float z in new[]{-.62f,.62f})foreach(float s in new[]{-.07f,.07f})n.Nagel(new Vector3(x+s,.70f,z),Vector3.up,Eisen,.008f);}
   // Bordwände mit Rungen außen, Handlauf und Eisenbändern
   foreach(float s in new[]{-1f,1f}){
     for(int i=0;i<3;i++){float y=.785f+i*.158f+n.Los(-.004f,.004f),e=n.Los(-.012f,.012f);n.Bohle(new Vector3(s*.608f,y,-.822f+e),new Vector3(s*.608f,y,.822f+e),Vector3.up,.150f,.030f,(i+(s>0?1:0))%2==0?Hell:Dunkel,.006f,1.6f,Hell);}
     foreach(float z in new[]{-.70f,0f,.70f}){
       n.Bohle(new Vector3(s*.646f,.57f,z),new Vector3(s*.640f,1.215f,z),Vector3.forward,.068f,.042f,Dunkel,.008f,.6f);
       for(int i=0;i<3;i++)foreach(float q in new[]{-.017f,.017f})n.Nagel(new Vector3(s*.664f,.785f+i*.158f+q*1.6f,z+q),new Vector3(s,0,0),Eisen);
     }
     n.Bohle(new Vector3(s*.628f,1.222f,-.885f),new Vector3(s*.628f,1.222f,.885f),Vector3.right,.078f,.034f,Hell,.010f,1.2f);
     foreach(float z in new[]{-.36f,.36f}){n.Linie(new Vector3(s*.627f,.70f,z),new Vector3(s*.627f,1.20f,z),Vector3.forward,.030f,.004f,Eisen);for(int i=0;i<3;i++)n.Nagel(new Vector3(s*.629f,.785f+i*.158f,z),new Vector3(s,0,0),Eisen,.008f);}
     // Eckbeschlag: ein Band um jede Ecke, oben und unten
     foreach(float e in new[]{-1f,1f})foreach(float y in new[]{.785f,1.101f}){
       n.Linie(new Vector3(s*.6275f,y,e*.70f),new Vector3(s*.6275f,y,e*.893f),Vector3.up,.036f,.005f,Eisen);n.Linie(new Vector3(s*.63f,y,e*.892f),new Vector3(s*.44f,y,e*.892f),Vector3.up,.036f,.005f,Eisen);
       n.Nagel(new Vector3(s*.47f,y,e*.895f),new Vector3(0,0,e),Eisen);n.Nagel(new Vector3(s*.56f,y,e*.895f),new Vector3(0,0,e),Eisen);n.Nagel(new Vector3(s*.63f,y,e*.80f),new Vector3(s,0,0),Eisen);
     }
     // Zurrhaken innen, an denen die Seile über der Ladung enden
     foreach(float z in new[]{-.585f,-.195f,.195f,.585f})n.Reif(new Vector3(s*.588f,1.02f,z),new Vector3(0,0,1),.016f,.007f,Eisen,10);
   }
   foreach(float e in new[]{-1f,1f}){
     for(int i=0;i<3;i++){float y=.785f+i*.158f+n.Los(-.003f,.003f);n.Bohle(new Vector3(-.622f,y,e*.866f),new Vector3(.622f,y,e*.866f),Vector3.up,.150f,.046f,i==1?Dunkel:Hell,.007f,1.3f,Hell);}
     n.Bohle(new Vector3(-.60f,1.216f,e*.866f),new Vector3(.60f,1.216f,e*.866f),Vector3.forward,.060f,.030f,Hell,.009f);
     foreach(float x in new[]{-.12f,.12f}){n.Bohle(new Vector3(x,.60f,e*.842f),new Vector3(x,1.20f,e*.842f),Vector3.right,.055f,.028f,Dunkel,.006f,.5f);}
   }
   // Schuhe der Deichseln auf der Stirnwand
   foreach(float x in new[]{-.35f,.35f}){n.Linie(new Vector3(x,.88f,-.892f),new Vector3(x,1.04f,-.892f),Vector3.right,.15f,.007f,Eisen,.003f);foreach(float a in new[]{-.055f,.055f})foreach(float b in new[]{-.062f,.062f})n.Nagel(new Vector3(x+a,.96f+b,-.895f),Vector3.back,Eisen,.011f);}
   // Drei Spriegel aus gebogener Esche
   foreach(float z in new[]{-.70f,0f,.70f}){
     var p=new Vector3[21];p[0]=new Vector3(-.582f,.86f,z);p[20]=new Vector3(.582f,.86f,z);for(int i=1;i<20;i++)p[i]=Bogen((i-1)/18f,z,0);
     n.Zug(p,Vector3.forward,t=>new Vector2(.036f,.015f),.004f,Hell);
     foreach(float s in new[]{-1f,1f})foreach(float y in new[]{.94f,1.10f})n.Linie(new Vector3(s*.573f,y,z-.03f),new Vector3(s*.573f,y,z+.03f),Vector3.up,.022f,.005f,Eisen);
   }
   // Firstlatte, Schmiereimer am Heck und ein aufgerolltes Reserveseil
   n.Bohle(new Vector3(0,1.768f,-.76f),new Vector3(0,1.768f,.76f),Vector3.right,.034f,.018f,Hell,.004f,.8f);
   n.Fass(new Vector3(.16f,.335f,.60f),.075f,.15f,Dunkel,Eisen,Leder);n.Zug(new[]{new Vector3(.095f,.47f,.60f),new Vector3(.12f,.545f,.60f),new Vector3(.16f,.585f,.60f),new Vector3(.20f,.545f,.60f),new Vector3(.225f,.47f,.60f)},Vector3.forward,t=>new Vector2(.007f,.007f),-1,Eisen);
   var seil=new Vector3[73];for(int i=0;i<seil.Length;i++){float a=i*Mathf.PI*2/18,r=.088f+.004f*Mathf.Sin(i*1.7f);seil[i]=new Vector3(-.30f+Mathf.Cos(a)*r,.985f+Mathf.Sin(a)*r*1.15f,.902f+.006f*Mathf.Sin(i*.9f)+.004f*(i/18));}n.Zug(seil,Vector3.forward,t=>new Vector2(.015f,.015f),-1,Leder);n.Linie(new Vector3(-.30f,1.112f,.888f),new Vector3(-.30f,1.112f,.925f),Vector3.right,.012f,.012f,Eisen);
   return n;
 }
 // Lage auf dem Spriegel: t von Bord zu Bord, ab hebt das Tuch vom Holz ab.
 static Vector3 Bogen(float t,float z,float ab){float a=Mathf.PI*(1-t);return new Vector3(Mathf.Cos(a)*(.582f+ab),1.20f+Mathf.Sin(a)*(.545f+ab),z);}
 // Plane über dem hinteren Spriegelpaar, nach vorn in Falten zurückgeschlagen: die Fracht bleibt zu sehen.
 static Karrennetz Tuch(){
   var n=new Karrennetz(6,77);const int a=29,b=27;var p=new Vector3[a,b];
   for(int i=0;i<a;i++)for(int j=0;j<b;j++){
     float t=i/(a-1f),q=j/(b-1f),z=q<.38f?Mathf.Lerp(.05f,.20f,q/.38f):Mathf.Lerp(.20f,.86f,(q-.38f)/.62f),seite=Mathf.Abs(2*t-1);
     float falte=q<.38f?.022f*(1+Mathf.Sin(q/.38f*Mathf.PI*7+.6f*Mathf.Sin(t*9)))*(1-.45f*q/.38f):0;
     float hang=-.030f*Mathf.Pow(Mathf.Sin(Mathf.Clamp01((z-.20f)/.50f)*Mathf.PI),2)*(1-.5f*seite)+.006f*Mathf.Sin(z*31+t*13)*Mathf.Pow(seite,2);
     var s=Bogen(Mathf.Lerp(.10f,.90f,t),z,.014f+falte+hang);
     if(seite>.86f)s.x+=Mathf.Sign(s.x)*.012f*Mathf.Sin(z*23+i);p[i,j]=s;
   }
   n.Gitter(p,Leinen,(i,j)=>new Vector3(p[i,j].x,p[i,j].y-1.1f,0),1.1f,.6f);
   // Saum mit Ösen und Schnüre zur Bordwand
   foreach(int i in new[]{0,a-1}){var saum=new Vector3[b];for(int j=0;j<b;j++)saum[j]=p[i,j];n.Zug(saum,Vector3.up,t=>new Vector2(.018f,.012f),-1,Leinen);foreach(int j in new[]{4,14,20,25}){float s=Mathf.Sign(p[i,j].x);n.Zug(new[]{p[i,j],Vector3.Lerp(p[i,j],new Vector3(s*.655f,1.232f,p[i,j].z),.5f)+new Vector3(s*.004f,0,0),new Vector3(s*.655f,1.232f,p[i,j].z+.01f),new Vector3(s*.672f,1.20f,p[i,j].z+.012f)},Vector3.forward,t=>new Vector2(.008f,.008f),-1,Leder);}}
   var heck=new Vector3[a];for(int i=0;i<a;i++)heck[i]=p[i,b-1];n.Zug(heck,Vector3.forward,t=>new Vector2(.018f,.012f),-1,Leinen);
   return n;
 }
 // Leer gefahren liegt die Plane gerollt und verschnürt auf dem Heckbord.
 static Karrennetz Tuchrolle(){
   var n=new Karrennetz(6,78);const int u=20,l=25;var p=new Vector3[u+1,l];
   for(int i=0;i<=u;i++)for(int j=0;j<l;j++){float a=(i%u)*2*Mathf.PI/u,x=-.52f+1.04f*j/(l-1f),bund=Mathf.Min(Mathf.Abs(Mathf.Abs(x)-.30f),Mathf.Abs(x)),r=.072f-.016f*Mathf.Exp(-bund*bund*900)+.005f*Mathf.Sin(3*a+x*17);p[i,j]=new Vector3(x,1.292f+Mathf.Sin(a)*r*.92f,.80f+Mathf.Cos(a)*r);}
   n.Gitter(p,Leinen,(i,j)=>new Vector3(0,p[i,j].y-1.292f,p[i,j].z-.80f),.4f,1);
   foreach(float s in new[]{-1f,1f})n.Dreh(new Vector3(s*.52f,1.292f,.80f),Quaternion.Euler(0,0,-90*s),new[]{new Vector2(.072f,0),new Vector2(.05f,.008f),new Vector2(.045f,.002f),new Vector2(.022f,.009f),new Vector2(0,.003f)},16,Leinen);
   foreach(float x in new[]{-.30f,0f,.30f})n.Reif(new Vector3(x,1.292f,.80f),Vector3.right,.060f,.012f,Leder,16);return n;
 }
 // Speichenrad: gedrechselte Nabe, zehn verjüngte Speichen, sechs Felgenstücke und ein warm aufgezogener, genieteter Reifen.
 static Karrennetz Radnetz(int saat){
   var n=new Karrennetz(6,saat);var q=Quaternion.Euler(0,0,-90); // Drehachse der Teile auf lokal +x
   n.Dreh(Vector3.zero,q,new[]{new Vector2(0,-.115f),new Vector2(.052f,-.115f),new Vector2(.060f,-.108f),new Vector2(.066f,-.078f),new Vector2(.062f,-.070f),new Vector2(.080f,-.050f),new Vector2(.090f,-.034f),new Vector2(.093f,0),new Vector2(.090f,.034f),new Vector2(.080f,.050f),new Vector2(.062f,.068f),new Vector2(.068f,.078f),new Vector2(.060f,.112f),new Vector2(.052f,.120f),new Vector2(0,.120f)},24,Hell);
   foreach(float x in new[]{-.098f,-.044f,.044f,.098f}){float r=Mathf.Abs(x)>.08f?.064f:.0865f;n.Dreh(new Vector3(x,0,0),q,new[]{new Vector2(r-.004f,-.009f),new Vector2(r+.002f,-.009f),new Vector2(r+.002f,.009f),new Vector2(r-.004f,.009f)},24,Eisen,false,true);}
   n.Dreh(new Vector3(.12f,0,0),q,new[]{new Vector2(.040f,0),new Vector2(.038f,.026f),new Vector2(.028f,.034f),new Vector2(0,.035f)},16,Eisen,true);
   n.Linie(new Vector3(.140f,-.052f,0),new Vector3(.140f,.052f,0),Vector3.right,.008f,.010f,Eisen);
   for(int i=0;i<10;i++){float a=i*Mathf.PI/5;var d=new Vector3(0,Mathf.Cos(a),Mathf.Sin(a));
     n.Zug(new[]{d*.080f,d*.13f,d*.21f,d*.30f,d*.352f},Vector3.right,t=>t<.2f?new Vector2(.050f,.040f):new Vector2(Mathf.Lerp(.044f,.030f,t),Mathf.Lerp(.034f,.024f,t)),.009f,i==3?Dunkel:Hell);}
   for(int i=0;i<6;i++){
     var p=new Vector3[9];for(int k=0;k<9;k++){float a=(i+.5f+(k/8f)*.988f)*Mathf.PI/3;p[k]=new Vector3(0,Mathf.Cos(a),Mathf.Sin(a))*.3765f;}
     n.Zug(p,Vector3.right,t=>new Vector2(.060f,.064f),.007f,i%3==1?Dunkel:Hell);
     float b=(i+.5f)*Mathf.PI/3;foreach(float s in new[]{-1f,1f}){var c=new Vector3(s*.0315f,Mathf.Cos(b)*.374f,Mathf.Sin(b)*.374f);var t=new Vector3(0,-Mathf.Sin(b),Mathf.Cos(b));n.Linie(c-t*.045f,c+t*.045f,Vector3.Cross(t,Vector3.right),.022f,.004f,Eisen);n.Nagel(c-t*.03f+Vector3.right*s*.002f,Vector3.right*s,Eisen,.008f);n.Nagel(c+t*.03f+Vector3.right*s*.002f,Vector3.right*s,Eisen,.008f);}
   }
   n.Dreh(Vector3.zero,q,new[]{new Vector2(.407f,-.034f),new Vector2(.417f,-.034f),new Vector2(Halbmesser,-.029f),new Vector2(Halbmesser,.029f),new Vector2(.417f,.034f),new Vector2(.407f,.034f),new Vector2(.407f,-.034f)},48,Eisen,false,true);
   for(int i=0;i<12;i++){float a=(i+.25f)*Mathf.PI/6;var d=new Vector3(0,Mathf.Cos(a),Mathf.Sin(a));n.Nagel(d*(Halbmesser-.0035f)+Vector3.right*.012f*(i%2*2-1),d,Eisen,.009f);}
   return n;
 }
 Transform Rad(string name,Transform t,float x){
   var go=Baugruppe(name,t,Radnetz(x<0?31:32));go.transform.localPosition=new Vector3(x,Halbmesser,0);
   if(x<0){var m=go.GetComponent<MeshFilter>().sharedMesh;var v=m.vertices;var nn=m.normals;for(int i=0;i<v.Length;i++){v[i].x=-v[i].x;nn[i].x=-nn[i].x;}m.vertices=v;m.normals=nn;for(int s=0;s<m.subMeshCount;s++){var d=m.GetTriangles(s);for(int i=0;i<d.Length;i+=3)(d[i],d[i+1])=(d[i+1],d[i]);m.SetTriangles(d,s);}m.RecalculateBounds();}
   return go.transform;
 }
 // Zwölf Stellplätze, die vorderen zuerst. Jede Frachtart hat ihr eigenes Gebinde.
 Karrennetz Fracht(int menge,int art){
   var n=new Karrennetz(6,500+art);int zahl=Mathf.Min(12,menge);
   for(int i=0;i<zahl;i++){
     var p=new Vector3((i%3-1)*.355f+n.Los(-.008f,.008f),.702f,(i/3-1.5f)*.385f+n.Los(-.008f,.008f));float w=n.Los(-4f,4f),hoch=n.Los(.94f,1.04f);
     switch(art){
      case 6:case 7:n.Sack(p,w*6,.34f,.36f,(art==6?.56f:.52f)*hoch,Ware,Leder);break;
      case 8:n.Kiste(p,w,new Vector3(.325f,.30f,.35f),Hell,Dunkel,Eisen,true);for(int j=0;j<6;j++)Laib(n,p+new Vector3((j%3-1)*.095f,.245f+n.Los(0,.02f),(j/3-.5f)*.155f),new Vector3(.050f,.050f,.078f));break;
      case 9:n.Fass(p,.150f,.50f*hoch,Ware,Eisen,Hell);n.Dreh(p+new Vector3(0,.50f*hoch-.02f,0),Quaternion.identity,new[]{new Vector2(.03f,0),new Vector2(.026f,.035f),new Vector2(0,.035f)},10,Dunkel);break;
      case 1:n.Fass(p,.150f,.40f*hoch,Hell,Eisen,Ware);break;
      case 2:case 3:n.Korb(p,.158f,.29f*hoch,Hell,Dunkel);for(int j=0;j<(art==2?9:14);j++){float a=j*2.4f,r=.036f*Mathf.Sqrt(j);var o=p+new Vector3(Mathf.Cos(a)*r,.265f+.03f*(1-r/.14f),Mathf.Sin(a)*r);
        if(art==3)Laib(n,o,Vector3.one*.030f);else{var d=new Vector3(Mathf.Cos(a*1.3f)*.05f,.11f,Mathf.Sin(a*1.3f)*.05f);n.Zug(new[]{o,o+d*.5f,o+d+new Vector3(d.z,.03f,-d.x)*.4f},Vector3.Cross(d,Vector3.up).normalized,t=>new Vector2(.042f*Mathf.Sin(.3f+t*2.7f)+.004f,.005f),0,Ware);}}break;
      case 4:n.Sack(p,w*6,.33f,.34f,.36f*hoch,Leinen,Leder);for(int j=0;j<3;j++){var h=new Vector3[7];for(int k=0;k<7;k++){float a=k*.22f;h[k]=p+Quaternion.Euler(0,j*120+w*9,0)*new Vector3(.02f+.16f*(1-Mathf.Cos(a)),.27f+.20f*Mathf.Sin(a),0);}n.Zug(h,Vector3.forward,t=>Vector2.one*Mathf.Lerp(.042f,.006f,t),-1,Ware);}break;
      default:n.Kiste(p,w,new Vector3(.325f,.30f,.35f)*hoch,Hell,Dunkel,Eisen,true);for(int j=0;j<8;j++){var o=p+new Vector3((j%4-1.5f)*.066f,.235f,(j/4-.5f)*.14f);n.Dreh(o,Quaternion.Euler(n.Los(-30,30),n.Los(0,360),n.Los(-30,30)),art==0?new[]{new Vector2(.055f,0),new Vector2(.050f,.012f),new Vector2(.025f,.03f),new Vector2(0,.034f)}:new[]{new Vector2(.030f,0),new Vector2(.036f,.03f),new Vector2(0,.12f)},art==0?10:5,Ware);}break;
     }
   }
   // Zurrseile über jede volle Reihe, von Haken zu Haken
   float ueber=.702f+(art==6?.47f:art==7?.43f:art==9||art==4?.51f:art==1?.41f:art==2||art==3?.33f:.335f);
   for(int z=0;z<4;z++)if(zahl>=z*3+3&&art!=2&&art!=4){float t=(z-1.5f)*.39f;var s=new List<Vector3>();
     void Eck(float x,float y)=>s.Add(new Vector3(x,y,t+.006f*Mathf.Sin(s.Count)));Eck(-.586f,1.03f);Eck(-.545f,Mathf.Lerp(1.03f,ueber,.6f));Eck(-.50f,ueber+.004f);for(int k=-3;k<=3;k++)Eck(k*.14f,ueber+.012f+.006f*Mathf.Cos(k*2.1f));Eck(.50f,ueber+.004f);Eck(.545f,Mathf.Lerp(1.03f,ueber,.6f));Eck(.586f,1.03f);n.Zug(s.ToArray(),Vector3.forward,q=>new Vector2(.013f,.013f),-1,Leder);}
   return n;
 }
 static void Laib(Karrennetz n,Vector3 m,Vector3 r){var p=new Vector2[7];for(int i=0;i<7;i++){float a=(i/6f-.5f)*Mathf.PI;p[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));}n.Dreh(m,Quaternion.identity,p,10,Ware,true,false,q=>Vector3.Scale(q,r));}
 // Geschlossener Schaft aus Eiche. Die 85 mm breite Vierkantaufnahme
 // geht vor der Hand in eine lederne, 22,5 mm starke Fassung über.
 // Z = .5 ist die Griffmitte. Der gerundete Abschluss reicht darüber hinaus.
 static Mesh Deichselnetz(){
   const int n=16;
   var v=new System.Collections.Generic.List<Vector3>();
   var uv=new System.Collections.Generic.List<Vector2>();
   var ix=new[]{new System.Collections.Generic.List<int>(),new System.Collections.Generic.List<int>(),new System.Collections.Generic.List<int>()};
   void Ring(float z,float radius,float eckig,int art){
     int k=v.Count;var t=ix[art];
     for(int i=0;i<n;i++){
       float a=2*Mathf.PI*i/n;float x=Mathf.Cos(a),y=Mathf.Sin(a);
       float r=radius/.085f*Mathf.Lerp(1f,1f/Mathf.Max(Mathf.Abs(x),Mathf.Abs(y)),eckig);
       // Der Schaft schwingt nach unten und außen aus und läuft vor dem Griff wieder gerade.
       float s=Mathf.Clamp01((z+.44f)/.84f),bug=16*s*s*(1-s)*(1-s);
       v.Add(new Vector3(x*r,y*r-.62f*bug,z));uv.Add(new Vector2((z+.5f)*.55f,i*.022f));
       if(k==0)continue;
       int p=k+i-n,q=k+(i+1)%n-n;
       t.Add(p);t.Add(q);t.Add(p+n);t.Add(p+n);t.Add(q);t.Add(q+n);
     }
   }
   Ring(-.50f,.0425f,.90f,0);Ring(-.30f,.0425f,.90f,0);Ring(-.286f,.0425f,.90f,2);
   Ring(-.27f,.039f,.80f,0);for(int i=1;i<12;i++){float t=i/12f;Ring(Mathf.Lerp(-.27f,.26f,t),Mathf.Lerp(.039f,.029f,t),Mathf.Lerp(.80f,.55f,t),0);}Ring(.26f,.029f,.55f,0);Ring(.34f,.023f,.36f,0);
   Ring(.405f,.017f,0,0);Ring(.412f,.018f,0,2);Ring(.420f,.018f,0,2);
   Ring(.426f,.01125f,0,1);Ring(.561f,.01125f,0,1);Ring(.565f,.01110f,0,1);
   Ring(.572f,.01075f,0,2);Ring(.576f,.0095f,0,2);Ring(.579f,.006f,0,0);
   int f=v.Count;
   v.Add(new Vector3(0,0,-.50f));uv.Add(Vector2.zero);
   v.Add(new Vector3(0,0,.58f));uv.Add(Vector2.one);
   for(int i=0;i<n;i++){
     int j=(i+1)%n;
     ix[0].Add(f);ix[0].Add(j);ix[0].Add(i);
     ix[0].Add(f+1);ix[0].Add(f-n+i);ix[0].Add(f-n+j);
   }
   var m=new Mesh{name="Deichsel · Schaft, Ledergriff und Beschlag"};
   m.SetVertices(v);m.SetUVs(0,uv);m.subMeshCount=3;
   for(int j=0;j<3;j++)m.SetTriangles(ix[j],j,false);
   m.RecalculateNormals();m.RecalculateBounds();return m;
 }
 static readonly Color[] Farben={new Color(.72f,.31f,.15f),new Color(.59f,.24f,.13f),new Color(.55f,.61f,.48f),new Color(.48f,.65f,.67f),new Color(.65f,.52f,.31f),new Color(.78f,.71f,.49f),new Color(.48f,.34f,.19f),new Color(.74f,.68f,.53f),new Color(.45f,.22f,.075f),new Color(.36f,.20f,.09f)};
 public Handelskarren(){
   stoffe[Dunkel]=Stoff("Karren Eiche dunkel",new Color(.32f,.16f,.065f));stoffe[Hell]=Stoff("Karren Eiche hell",new Color(.43f,.24f,.105f));
   stoffe[Eisen]=Stoff("Karren Eisen",new Color(.19f,.17f,.15f),1);stoffe[Leinen]=Stoff("Warenplane",new Color(.52f,.45f,.31f),2);stoffe[Leder]=Stoff("Lederzüge",new Color(.23f,.105f,.04f),2);stoffe[Ware]=Stoff("Fracht",Farben[0],2);
   wurzel=new GameObject("Handelskarren");wurzel.layer=28;var t=wurzel.transform;
   Baugruppe("Wagenkasten",t,Kasten());
   var schaft=handSchaft=Deichselnetz();netze.Add(schaft);for(int i=0;i<2;i++)netze.Add(gabel[i]=Gabelnetz(i==0?1:-1));
   for(int i=0;i<2;i++){
     var go=Daten.Gruppe("Deichsel",t);go.layer=28;
     deichsel[i]=go.transform;
     deichsel[i].localPosition=new Vector3(i==0?-.35f:.35f,.57f,-1.55f);
     deichsel[i].localScale=new Vector3(.085f,.085f,1.5f);
     go.AddComponent<MeshFilter>().sharedMesh=schaft;
     go.AddComponent<MeshRenderer>().sharedMaterials=new[]{stoffe[Dunkel],stoffe[Leder],stoffe[Eisen]};
   }
   links=Rad("Rad links",t,-HalbeSpur);rechts=Rad("Rad rechts",t,HalbeSpur);
   ladung=new GameObject("Waren");ladung.layer=28;ladung.transform.SetParent(t,false);ladungNetz=new Mesh();netze.Add(ladungNetz);ladung.AddComponent<MeshFilter>().sharedMesh=ladungNetz;ladung.AddComponent<MeshRenderer>();
   plane=Baugruppe("Plane",t,Tuch());rolle=Baugruppe("Gerollte Plane",t,Tuchrolle());
 }
 public void Zeige(bool sichtbar){if(!sichtbar)radBekannt=false;wurzel.SetActive(sichtbar);}
 // Jedes Rad rollt genau den Weg ab, den seine eigene Nabe in Fahrtrichtung zurücklegt: in der Kurve außen mehr,
 // rückwärts andersherum, im Stand gar nicht. Ein Sprung (neuer Ort, wieder in Sicht) dreht nichts.
 // Ein gebrochenes Rad knickt nach außen weg, der Kasten sackt um genau diese Höhe auf die Seite.
 const float BruchKnick=32;public bool RadBruch;
 void Rollen(){
   var vor=-wurzel.transform.forward;
   for(int i=0;i<2;i++){
     var rad=i==0?links:rechts;var ort=rad.position;var d=ort-radOrt[i];
     if(radBekannt&&d.sqrMagnitude<1.44f){float weg=Vector3.Dot(d,vor);rollweg[i]+=weg;radWinkel[i]=Mathf.Repeat(radWinkel[i]+weg/Halbmesser,2*Mathf.PI);}
     radOrt[i]=ort;rad.localRotation=Quaternion.Euler(0,0,RadBruch&&i==1?-BruchKnick:0)*Quaternion.Euler(-radWinkel[i]*Mathf.Rad2Deg,0,0);
   }
   radBekannt=true;
 }
 // nickt: Steigung in Fahrtrichtung. Der Kasten sitzt auf der starren Achse und liegt daher immer auf beiden Rädern auf.
 public void Setze(Vector3 pos,float winkel,int menge,float bodenLinks,float bodenRechts,float kippen=0,float frachtVersatz=0,int art=0,bool umgekippt=false,float nickt=0,float tempo=0,float dt=0){
   float rollen=umgekippt?-kippen:Mathf.Atan2(bodenRechts-bodenLinks,2*HalbeSpur);
   if(!umgekippt)pos.y+=(bodenLinks+bodenRechts)*.5f;
   if(RadBruch&&!umgekippt){float sack=Halbmesser*(1-Mathf.Cos(BruchKnick*Mathf.Deg2Rad));rollen-=sack/(2*HalbeSpur);pos.y-=sack*.5f;}
   wurzel.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,-winkel*Mathf.Rad2Deg,0)*Quaternion.Euler(Mathf.Clamp(nickt,-.45f,.45f)*Mathf.Rad2Deg,0,0)*Quaternion.Euler(0,0,rollen*Mathf.Rad2Deg));
   Rollen();Schwinge(tempo,rollen,kippen,dt);
   SichtbareFracht=Mathf.Max(0,menge);SichtbareArt=Mathf.Clamp(art,0,9);bool voll=SichtbareFracht>0;
   ladung.SetActive(voll);plane.SetActive(voll);rolle.SetActive(!voll);
   if(voll){
     int sicht=Mathf.Min(12,SichtbareFracht);
     if(sicht!=ladungMenge||SichtbareArt!=ladungArt){
       ladungMenge=sicht;ladungArt=SichtbareArt;Fracht(sicht,SichtbareArt).Fertig("Karren · Fracht",ladungNetz);Stoffe(ladung,ladungNetz);
       var f=Farben[SichtbareArt];stoffe[Ware].SetVector("_Dye",QualitySettings.activeColorSpace==ColorSpace.Linear?f.linear:f);if(stoffe[Ware].HasProperty("_Art"))stoffe[Ware].SetFloat("_Art",SichtbareArt==9?0:SichtbareArt==3||SichtbareArt==5?3:2);
     }
     // Die Bordwand hält die Fracht: mehr als vier Zentimeter kann sie im Kasten nicht rutschen.
     ladung.transform.localPosition=new Vector3(Mathf.Clamp(frachtVersatz,-.48f,.48f)*.085f,Mathf.Max(0,federWeg),0);
     ladung.transform.localRotation=Quaternion.Euler(schwung.x*Mathf.Rad2Deg,0,schwung.y*Mathf.Rad2Deg);
   }
   plane.transform.localPosition=new Vector3(schwung.y*.35f,-Mathf.Abs(federWeg)*.5f,schwung.x*.3f);
 }
 // Fracht und Plane federn gedämpft nach: beim Anfahren, Bremsen und wenn ein Rad über eine Unebenheit geht.
 void Schwinge(float tempo,float rollen,float kippen,float dt){
   if(dt<=0)return;dt=Mathf.Min(dt,.1f);float schub=Mathf.Clamp((tempo-tempoAlt)/dt,-4,4);tempoAlt=tempo;
   float weg=radWinkel[0]*Halbmesser,stoss=Mathf.Clamp01(tempo/1.5f)*(Mathf.Sin(weg*9.3f)+.6f*Mathf.Sin(radWinkel[1]*7+1.3f));
   var ziel=new Vector2(-schub*.006f,(kippen+rollen)*.03f+stoss*.0035f);
   for(float rest=dt;rest>1e-5f;rest-=.02f){float h=Mathf.Min(.02f,rest);
     schwungTempo+=((ziel-schwung)*160-schwungTempo*7)*h;schwung+=schwungTempo*h;federTempo+=((stoss*.0025f-federWeg)*220-federTempo*9)*h;federWeg+=federTempo*h;}
   schwung=Vector2.ClampMagnitude(schwung,.02f);federWeg=Mathf.Clamp(federWeg,-.008f,.008f);
 }
 // Fahrtrichtung ist lokal -z (Euler(0,-Winkel) dreht +z nach hinten): Deichseln und Griffe liegen vorn.
 // Index 0 ist die Seite lokal -x, also die rechte Hand der vorausgehenden Person.
 // Die mittlere Stirnplanke trägt beide Deichseln. 9,5 mm Einlasstiefe
 // erlauben eine flache Zuglinie und aufrechte Handgelenke am Griffende.
 internal Vector3 Ansatz(int i)=>wurzel.transform.TransformPoint(new Vector3(i==0?-.35f:.35f,.96f,-.878f));
 public Vector3 Griffhalt(int i)=>wurzel.transform.TransformPoint(new Vector3(i==0?-.40f:.40f,.98f,-1.72f));
 // Mit Zugtier: zwei nach außen gebogene Bäume, die an den Schenkeln vorbei bis zum Bauchgurt reichen.
 static Mesh Gabelnetz(float aussen){
   var n=new Karrennetz(3,aussen>0?41:42);var p=new Vector3[15];for(int i=0;i<15;i++){float t=i/14f,b=Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*Mathf.Pow(t,.8f))),1.3f);p[i]=new Vector3(aussen*.30f*b,-.03f*b,t-.5f);}
   n.Zug(p,Vector3.right,t=>Vector2.one*Mathf.Lerp(.074f,.050f,t),.012f,0);
   foreach(int i in new[]{0,4,12})n.Zug(new[]{Vector3.Lerp(p[i],p[i+1],.25f),Vector3.Lerp(p[i],p[i+1],.55f)},Vector3.right,t=>Vector2.one*Mathf.Lerp(.082f,.060f,i/13f),.012f,2);
   n.Zug(new[]{p[13],p[14]},Vector3.right,t=>Vector2.one*.062f,.014f,1);return n.Fertig("Karren · Gabeldeichsel");
 }
 public void Anspannen(bool tier){if(tier==angespannt)return;angespannt=tier;for(int i=0;i<2;i++)deichsel[i].GetComponent<MeshFilter>().sharedMesh=tier?gabel[i]:handSchaft;}
 public void Griffe(Vector3 handLinks,Vector3 handRechts){
   for(int i=0;i<2;i++){
     Vector3 a=Ansatz(i);Vector3 b=i==0?handLinks:handRechts;Vector3 d=b-a;
     if(d.sqrMagnitude<.0001f)continue;deichsel[i].position=(a+b)*.5f;deichsel[i].rotation=Quaternion.LookRotation(d);deichsel[i].localScale=angespannt?new Vector3(1,1,d.magnitude):new Vector3(.085f,.085f,d.magnitude);
   }
 }
 public bool Sichtbar=>wurzel!=null&&wurzel.activeInHierarchy;
 // Oberkante der hinteren Bordwand, für Mitreisende mit Blick nach hinten.
 public Vector3 Sitz=>wurzel.transform.TransformPoint(new Vector3(0,1.235f,.875f));public Vector3 Ladeboden=>wurzel.transform.TransformPoint(new Vector3(0,SichtbareFracht>0?1.05f:.705f,.6f));public Quaternion SitzRichtung=>wurzel.transform.rotation;
 public Vector3 RadLinks=>links.position;public Vector3 RadRechts=>rechts.position;
 public float RadKontaktLinks=>links.position.y-Halbmesser;public float RadKontaktRechts=>rechts.position.y-Halbmesser;
 public Vector3 GriffLinks=>deichsel[0].TransformPoint(Vector3.forward*.5f);public Vector3 GriffRechts=>deichsel[1].TransformPoint(Vector3.forward*.5f);
 public void Dispose(){UnityEngine.Object.Destroy(wurzel);foreach(var m in netze)if(m)UnityEngine.Object.Destroy(m);foreach(var m in stoffe)if(m)UnityEngine.Object.Destroy(m);}
}
}
