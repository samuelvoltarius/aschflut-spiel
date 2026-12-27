using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Aschflut {
// Alle Punkte im selben Binderaum wie Hof3. Keine geänderte Ruhepose,
// keine hinzugefügten Knochen. Hände und Finger stammen aus dem Export.
internal sealed partial class Schmiedin {
 internal const int Haut=0,Hemd=1,Hose=2,Leder=3,Kante=4,Haar=5,Eisen=6;
 internal sealed class Schnitt {
  internal readonly List<V> p=new List<V>(36000),n=new List<V>(36000);
  internal readonly List<Vector2> uv=new List<Vector2>(36000),art=new List<Vector2>(36000);
  internal readonly List<BoneWeight> w=new List<BoneWeight>(36000);
  internal readonly List<int>[] index=new List<int>[7];
  readonly V[] ruhe;
  readonly Dictionary<string,int> nr;
  readonly int becken,brust,kopf;
  int latz=Leder; // Stoff der Schürze
  internal bool Tuch(int f)=>f==Hemd||f==Hose||f==Kante||f==Haar&&latz==Haar;
  internal Schnitt(V[] bind,Dictionary<string,int> ids){
   ruhe=bind;nr=ids;
   becken=nr["pelvis"];brust=nr["spine_03"];kopf=nr["head"];
   for(int i=0;i<index.Length;i++)index[i]=new List<int>(12000);
  }
  static BoneWeight An(int i)=>new BoneWeight{boneIndex0=i,weight0=1f};
  static BoneWeight VonBis(int a,int b,float t){
   if(t<=0||a==b)return An(a);
   if(t>=1)return An(b);
   if(t>.5f)return new BoneWeight{boneIndex0=b,boneIndex1=a,weight0=t,weight1=1f-t};
   return new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=1f-t,weight1=t};
  }
  BoneWeight Rumpf(float y){
   int a=nr["spine_01"],b=nr["spine_02"];
   if(y<1.135f)return VonBis(becken,a,InverseLerp(1.09f,1.135f,y));
   if(y<1.205f)return VonBis(a,b,InverseLerp(1.135f,1.205f,y));
   if(y<1.295f)return VonBis(b,brust,InverseLerp(1.205f,1.295f,y));
   return An(brust);
  }
  int Punkt(V ort,BoneWeight b){
   int i=p.Count;p.Add(ort);n.Add(V.zero);w.Add(b);
   // Kleine Leder- und Haarteile. Hemd und Ärmel bekommen unten
   // zusammenhängende Stoffbahnen mit eigener Webrichtung.
   uv.Add(new Vector2(3.51f*(ort.x+.64f*ort.z),3.51f*(ort.y+.24f*ort.z)));
   art.Add(Vector2.zero);
   return i;
  }
  void Tri(int f,int a,int b,int c){
   var normal=V.Cross(p[b]-p[a],p[c]-p[a]);
   if(normal.sqrMagnitude<1e-16f)return;
   index[f].Add(a);index[f].Add(b);index[f].Add(c);
   n[a]+=normal;n[b]+=normal;n[c]+=normal;
  }
  void Feld(int f,int a,int b,int c,int d){Tri(f,a,b,c);Tri(f,c,b,d);}
  // Schnittkanten bekommen eigene Normalen. Eine dünne Stirnseite soll
  // die Beleuchtung der großen Vorder- und Rückflächen nicht beeinflussen.
  void Rand(int f,int a,int b,int c,int d){
   int Kopie(int j)=>Punkt(p[j],w[j]);
   Feld(f,Kopie(a),Kopie(b),Kopie(c),Kopie(d));
  }
  internal void Haende(V[] ort,V[] normal,Vector2[] web,Vector2[] code,BoneWeight[] bw,int[] ix){
   var alt=new int[ort.Length];Array.Fill(alt,-1);
   for(int i=0;i<ort.Length;i++){
    if(RoundToInt(code[i].x)!=6)continue;
    int j=alt[i]=Punkt(ort[i],bw[i]);n[j]=normal[i];uv[j]=web[i];art[j]=code[i];
   }
   for(int i=0;i<ix.Length;i+=3){
    int a=alt[ix[i]],b=alt[ix[i+1]],c=alt[ix[i+2]];
    if(a<0||b<0||c<0)continue;
    index[Haut].Add(a);index[Haut].Add(b);index[Haut].Add(c);
   }
   if(index[Haut].Count==0)throw new InvalidOperationException("Schmiedin · Handflächen fehlen");
  }
  // Im Uhrzeigersinn um +Y, von der Sohle zum Kopf. Geschlossen
  // einschließlich der beiden Stirnflächen. Harte Profilkanten teilen Ringe.
  sealed class Bahn {
   readonly Schnitt form;
   readonly int zahl;
   int alt=-1;
   internal Bahn(Schnitt s,int n=24){form=s;zahl=n;}
   internal int Letzter=>alt;
   internal bool Armloch;
   internal void Ring(int f,BoneWeight b,Func<float,V> punkt){
    int j=form.p.Count;
    for(int i=0;i<zahl;i++)form.Punkt(punkt(i*2f*PI/zahl),b);
    if(alt>=0)for(int i=0;i<zahl;i++){
     if(Armloch&&(i%20<4||i%20>=16))continue;
     int k=(i+1)%zahl;
     form.Feld(f,alt+i,j+i,alt+k,j+k);
    }
    alt=j;
   }
   internal void Oval(int f,BoneWeight b,V m,float x,float z,float falte=0){
    Ring(f,b,t=>{
     float r=1+falte*(.7f*Sin(t*12f+11*m.y)+.3f*Sin(t*18f-9*m.y));
     return m+new V(x*r*Cos(t),0,z*r*Sin(t));
    });
   }
  }
  void Knopf(int f,BoneWeight b,V m,float x,float y,float z,int k=10){
   var o=new Bahn(this,k);
   for(int i=0;i<=6;i++){
    float a=PI*(i/6f-.5f);
    o.Oval(f,b,m+V.up*(y*Sin(a)),x*Cos(a),z*Cos(a));
   }
  }
  // Die Bänder haben vier Flächen und eine eigene Materialkante.
  void Band(int f,V[] mitte,V quer,V aussen,float dicke,Func<V,BoneWeight> an){
   int vorher=-1;
   for(int i=0;i<mitte.Length;i++){
    var m=mitte[i];var a=an(m);int j=p.Count;
    var tangent=mitte[Min(i+1,mitte.Length-1)]-mitte[Max(0,i-1)];
    var norm=V.Cross(quer,tangent).normalized;
    if(norm.sqrMagnitude<.9f)norm=aussen;
    Punkt(m-quer,a);Punkt(m+quer,a);
    Punkt(m-quer+norm*dicke,a);Punkt(m+quer+norm*dicke,a);
    if(vorher>=0){
     Feld(f,vorher+2,vorher+3,j+2,j+3);
     Feld(f,vorher+1,vorher,j+1,j);
     Feld(f,vorher,vorher+2,j,j+2);
     Feld(f,vorher+3,vorher+1,j+3,j+1);
    }else Rand(f,j,j+1,j+2,j+3);
    vorher=j;
   }
   Rand(f,vorher+2,vorher+3,vorher,vorher+1);
  }
  // Zwei Schnittteile je Schlauch. Die Seitennaht liegt exakt auf
  // einer Ringkante. Jeder Streifen läuft gleichmäßig um den Umfang,
  // die Längskoordinate folgt der Strecke zwischen den Querschnitten.
  // Auf diese Weise kippt die Webrichtung am Rücken nicht nach vorn.
  void Webrichtung(int start,int ende,int zahl,float radius){
   float laenge=0;
   for(int a=start;a<ende;a+=zahl){
    if(a>start){
     float d=0;
     for(int i=0;i<zahl;i++)d+=(p[a+i]-p[a+i-zahl]).magnitude;
     laenge+=d/zahl;
    }
    for(int i=0;i<zahl;i++){
     float bogen=(Min(i,zahl-i)/(float)zahl-.25f)*PI*2f;
     uv[a+i]=new Vector2(4.05f*radius*bogen,4.05f*laenge);
    }
   }
  }
  int armloch;
  void Leib(){
   var l=new Bahn(this,40);
   void O(float y,float rx,float rz,float z,int f=Hemd,float falte=.021f){
    l.Oval(f,Rumpf(y),new V(0,y,z),rx,rz,falte);
   }
   // Lockerer Arbeitsanzug. Die Querfalten beginnen erst über dem
   // Gürtel. Der Brustkorb verjüngt sich zu den echten Schulteransätzen.
   O(.91f,0,0,0,Hose);O(.937f,.143f,.09f,-.004f,Hose);
   O(.978f,.187f,.125f,-.004f,Hose);O(1.026f,.189f,.137f,-.003f,Hose);
   O(1.082f,.184f,.135f,0,Hose);O(1.107f,.176f,.134f,.003f,Hose);
   int stoff=l.Letzter;
   O(1.12f,.171f,.13f,.005f);
   O(1.14f,.177f,.138f,.006f,Hemd,.027f);
   O(1.156f,.18f,.134f,.007f,Hemd,.037f);
   O(1.169f,.17f,.13f,.006f,Hemd,.025f);
   O(1.181f,.172f,.136f,.007f,Hemd,.028f);
   O(1.20f,.172f,.133f,.009f);O(1.237f,.173f,.139f,.008f);
   O(1.295f,.182f,.149f,.011f);O(1.345f,.192f,.157f,.013f);
   O(1.367f,.194f,.157f,.014f);
   armloch=l.Letzter;l.Armloch=true;
   O(1.402f,.194f,.148f,.014f);
   O(1.449f,.193f,.125f,.010f);O(1.488f,.192f,.103f,.001f);
   O(1.515f,.165f,.089f,-.006f);l.Armloch=false;O(1.532f,.119f,.077f,-.011f);
   // Der schräg auslaufende Hemdkragen überlappt den Hals der Maske.
   // Das Vorderteil ist flacher als der Nacken, ohne harten Ring.
   void Kragen(float y,float rx,float rz,float ab,float bind){
    l.Ring(Hemd,VonBis(brust,kopf,bind),t=>{
     float v=Sin(t),x=Cos(t),naht=.0014f*Sin(11*t+.24f);
     // Der Gastkopf ist unten aus dem Ursprungsnetz ausgeschnitten.
     // Seitlich und zum Nacken deckt ein höherer Kragenumschlag
     // dessen beiden Enden ab. Die Kehlseite bleibt flach.
     float seitlich=SmoothStep(0f,1f,InverseLerp(.48f,-.21f,v))*(1f-.76f*SmoothStep(0f,1f,InverseLerp(.74f,1f,-v)));
     float falte=.017f*seitlich*SmoothStep(0,1,InverseLerp(1.54f,1.570f,y));
     return new V((rx+naht)*x,y+falte-ab*Max(0,v)+.0013f*Sin(3*t),-.011f+(rz+naht)*v);
    });
   }
   Kragen(1.542f,.10f,.077f,.007f,.25f);
   Kragen(1.558f,.087f,.076f,.014f,.54f);
   Kragen(1.566f,.080f,.074f,.012f,.83f);
   Kragen(1.572f,.076f,.071f,.012f,.96f);
   Kragen(1.570f,.063f,.059f,.011f,1f);
   Kragen(1.557f,.047f,.046f,.005f,1f);
   l.Oval(Hemd,An(kopf),new V(0,1.552f,-.011f),0,0);
   Webrichtung(stoff,p.Count,40,.165f);
   var g=new Bahn(this,40);
   foreach(float y in new[]{1.06f,1.064f,1.072f,1.102f,1.112f,1.115f}){
    float u=InverseLerp(1.06f,1.115f,y);
    float r=y==1.06f||y==1.115f?-.012f:0;
    g.Oval(y==1.072f||y==1.112f?Kante:Leder,Rumpf(y),new V(0,y,.003f),
       .195f-.011f*u+r,.146f-.004f*u+r);
   }
  }
  void Arm(int seite){
   string s=seite<0?"_l":"_r";
   int o=nr["upperarm"+s],u=nr["lowerarm"+s],h=nr["hand"+s];
   V schulter=ruhe[o],ellen=ruhe[u],hand=ruhe[h];
   V a=(ellen-hand).normalized,b=(schulter-ellen).normalized;
   int zug=p.Count;
   var l=new Bahn(this);
   void R(int stoff,V m,float rad,float k,BoneWeight w,float falten=.025f){
    var achse=V.Lerp(a,b,k).normalized;
    var z=V.ProjectOnPlane(V.forward,achse).normalized;
    var x=V.Cross(achse,z).normalized;
    l.Ring(stoff,w,t=>{
     float r=rad*(1+falten*Sin(9*t+14*m.y)+.012f*Cos(13*t+7*m.x));
     float druck=stoff==Hemd?.0034f*Sin(t*2.7f+m.y*31)*Sin(t*.5f):0;
     return m+r*(x*Cos(t)+z*Sin(t))+achse*druck;
    });
   }
   void U(float t,float r,int stoff){
    R(stoff,V.LerpUnclamped(hand,ellen,t),r,InverseLerp(.80f,1.20f,t),
      t<.29f?VonBis(h,u,.4f+.6f*SmoothStep(0,1,(t+.02f)/.31f)):
       VonBis(u,o,InverseLerp(.79f,1.21f,t)));
   }
   void O(float t,float r,int stoff){
    R(stoff,V.LerpUnclamped(ellen,schulter,t),r,InverseLerp(-.2f,.2f,t),
      t<.24f?VonBis(u,o,InverseLerp(-.21f,.21f,t)):VonBis(o,brust,InverseLerp(.74f,1.24f,t)));
   }
   // Lange Lederstulpen reichen unter den aufgeschlagenen Hemdsärmel.
   U(-.067f,0,Leder);U(-.055f,.040f,Leder);U(-.036f,.044f,Leder);
   U(-.014f,.047f,Leder);U(.005f,.0485f,Leder);U(.021f,.046f,Leder);
   U(.044f,.047f,Leder);U(.068f,.048f,Leder);U(.087f,.046f,Leder);
   U(.113f,.045f,Leder);U(.154f,.046f,Leder);U(.205f,.049f,Leder);
   U(.238f,.052f,Leder);U(.336f,.056f,Leder);U(.492f,.061f,Leder);
   U(.51f,.065f,Leder);U(.54f,.065f,Kante);U(.58f,.059f,Leder);
   U(.608f,.062f,Hemd);U(.63f,.066f,Hemd);U(.676f,.066f,Hemd);
   U(.702f,.064f,Hemd);U(.72f,.068f,Hemd);U(.765f,.067f,Hemd);
   U(.787f,.062f,Hemd);U(.81f,.061f,Hemd);U(.86f,.066f,Hemd);
   U(.883f,.062f,Hemd);U(.91f,.064f,Hemd);U(.946f,.068f,Hemd);
   U(.978f,.067f,Hemd);U(1f,.067f,Hemd);
   O(.042f,.067f,Hemd);O(.10f,.07f,Hemd);O(.155f,.068f,Hemd);
   O(.181f,.071f,Hemd);O(.243f,.07f,Hemd);O(.33f,.068f,Hemd);
   O(.44f,.073f,Hemd);O(.53f,.074f,Hemd);
   // Je acht Kanten oben und unten und vier an beiden Flanken
   // bilden dieselbe 24er Kontur wie der Ärmel. Beide Netze teilen
   // diese Kanten und Normalen. Keine zweite Kappe unter der Achsel.
   int Naht(int i){
    int k=(i+(seite<0?12:0))%24;
    int x=k<4?k:k<=8?4:k<=16?12-k:k<=20?-4:k-24;
    int y=k<4?4:k<=8?8-k:k<=16?0:k<=20?k-16:4;
    int j=seite<0?20+x:(x+40)%40;
    return armloch+40*y+j;
   }
   int anfang=l.Letzter,alt=anfang;
   const int schritte=7;
   for(int j=1;j<=schritte;j++){
    float q=j/(float)schritte,m=1-q;
    var an=VonBis(o,brust,SmoothStep(0,1,q));
    int start=p.Count;
    if(j<schritte)for(int i=0;i<24;i++){
     var von=p[anfang+i];var nach=p[Naht(i)];
     float d=(nach-von).magnitude,t=i*2f*PI/24f,ob=seite*Cos(t);
     V c=von+b*(d*.43f);
     // Beim Rudern steht der Arm weit vorn: Unter der Achsel darf der Stoff dann nicht als Absatz vom Rücken abstehen.
     float weg=latz==Haar?Lerp(.05f,.41f,SmoothStep(0,1,InverseLerp(-.5f,.5f,ob))):.41f;
     V e=nach+new V(weg*seite,.083f*ob,.057f*Sin(t))*d;
     var v=m*m*m*von+3*m*m*q*c+3*m*q*q*e+q*q*q*nach;
     Punkt(v,an);
    }
    if(j==schritte)for(int i=0;i<24;i++){
     // Zweite Stoffrichtung auf exakt derselben Naht. Punkte
     // und Gewichte stimmen überein, die Normalen werden geteilt.
     int m0=Naht(i);Punkt(p[m0],w[m0]);
    }
    for(int i=0;i<24;i++){
     int k=(i+1)%24;
     Feld(Hemd,alt+i,start+i,alt+k,start+k);
    }
    alt=start;
   }
   for(int i=0;i<24;i++){
    int j=Naht(i);
    n[j]=n[alt+i]=n[j]+n[alt+i];
   }
   Webrichtung(zug,p.Count,24,.065f);
  }
  void Bein(int seite){
   string s=seite<0?"_l":"_r";
   int o=nr["thigh"+s],u=nr["calf"+s],h=nr["foot"+s];
   V a=ruhe[o],b=ruhe[u],c=ruhe[h];
   var l=new Bahn(this);
   void U(float t,float rx,float rz,int f){
    l.Oval(f,VonBis(u,o,InverseLerp(.89f,1.11f,t)),V.LerpUnclamped(c,b,t),rx,rz,f==Hose?.032f:.008f);
   }
   void O(float t,float rx,float rz){
    var w=t<.21f?VonBis(u,o,InverseLerp(-.11f,.11f,t)):VonBis(o,becken,InverseLerp(.81f,1.09f,t));
    l.Oval(Hose,w,V.LerpUnclamped(b,a,t),rx,rz,.024f);
   }
   U(-.025f,0,0,Leder);U(-.016f,.05f,.046f,Leder);U(.06f,.055f,.06f,Leder);
   U(.105f,.059f,.066f,Leder);U(.14f,.055f,.062f,Leder);
   U(.24f,.06f,.068f,Leder);U(.46f,.077f,.083f,Leder);
   U(.526f,.077f,.085f,Leder);U(.54f,.084f,.09f,Hose);
   U(.598f,.084f,.09f,Leder);U(.61f,.076f,.084f,Leder);
   U(.622f,.067f,.077f,Hose);U(.649f,.078f,.084f,Hose);
   U(.685f,.074f,.078f,Hose);U(.714f,.079f,.082f,Hose);
   U(.742f,.073f,.078f,Hose);U(.79f,.075f,.08f,Hose);
   U(.851f,.068f,.076f,Hose);U(.898f,.065f,.071f,Hose);
   U(.949f,.067f,.074f,Hose);U(.975f,.068f,.076f,Hose);U(1,.069f,.077f,Hose);
   O(.075f,.072f,.079f);O(.128f,.071f,.078f);O(.174f,.075f,.083f);
   O(.193f,.073f,.080f);O(.281f,.078f,.084f);O(.33f,.079f,.086f);
   O(.54f,.089f,.091f);O(.67f,.093f,.094f);O(.89f,.098f,.098f);
   O(1.018f,.087f,.084f);O(1.063f,0,0);
   // Die Ruhepose hat den Knöchel 75 mm über dem Modellursprung.
   // Hofstaat setzt die Figur 13 mm tiefer als ihren Standplatz.
   var schuh=new Bahn(this,28);
   void S(float y,float vor,float x,float z,int f){
    schuh.Ring(f,An(h),t=>{
     float a=Sin(t),breit=.93f+.13f*SmoothStep(0,1,(a+.18f)*2);
     return new V(c.x+x*Cos(t)*breit,y+.007f*Max(0,(a-.73f)/.27f),c.z+vor+z*a);
    });
   }
   S(.0103f,.059f,0,0,Hose);S(.0103f,.059f,.062f,.135f,Hose);
   S(.024f,.059f,.063f,.136f,Hose);S(.03f,.059f,.062f,.134f,Leder);
   S(.035f,.059f,.062f,.133f,Leder);S(.058f,.055f,.061f,.131f,Leder);
   S(.074f,.051f,.059f,.125f,Leder);S(.089f,.035f,.056f,.105f,Leder);
   S(.119f,.009f,.056f,.074f,Leder);S(.15f,.001f,.05f,.053f,Leder);
   S(.155f,.001f,0,0,Leder);
  }
  // Die Schürze teilt sich erst unterhalb der Taille. Jede Bahn folgt
  // ihrem Oberschenkel. So kommt der Saum auch in der Hocke mit dem Knie vor.
  // Die Fischerin sitzt im Boot: Die Schürze liegt auf dem Hosenbein und knickt genau dort, wo die Hose knickt.
  int[] hosenpunkte;
  BoneWeight AufHose(ref V m,int seite,BoneWeight an,float f){
   if(hosenpunkte==null){var h=new HashSet<int>(index[Hose]);hosenpunkte=new int[h.Count];h.CopyTo(hosenpunkte);}
   int b=-1;float d=9;foreach(int i in hosenpunkte)if(p[i].x*seite>-.005f&&n[i].z>0){float e=(p[i]-m).sqrMagnitude;if(e<d){d=e;b=i;}}
   if(b<0)return an;
   var k=n[b].normalized;float t=V.Dot(m-p[b],k);if(t<.016f)m+=k*(.016f-t)*f;
   return Misch(an,w[b],f);
  }
  // Hemd um die Achseln: Gewichte über die Nachbarn verteilen, damit der vorgestreckte Arm den Rücken mitzieht statt eine Lasche zu reißen.
  void Achseln(){
   var ort=new Dictionary<Vector3Int,int>();var glied=new List<List<int>>();var k=new Dictionary<int,int>();var nb=new List<HashSet<int>>();
   int K(int i){if(k.TryGetValue(i,out int j))return j;var z=Vector3Int.RoundToInt(p[i]*20000);if(!ort.TryGetValue(z,out j)){j=glied.Count;ort.Add(z,j);glied.Add(new List<int>());nb.Add(new HashSet<int>());}glied[j].Add(i);k.Add(i,j);return j;}
   var f=index[Hemd];for(int i=0;i<f.Count;i+=3){int a=K(f[i]),b=K(f[i+1]),c=K(f[i+2]);nb[a].Add(b);nb[a].Add(c);nb[b].Add(a);nb[b].Add(c);nb[c].Add(a);nb[c].Add(b);}
   var g=new BoneWeight[glied.Count];for(int j=0;j<g.Length;j++)g[j]=w[glied[j][0]];
   for(int r=0;r<40;r++){var neu=(BoneWeight[])g.Clone();
    for(int j=0;j<g.Length;j++){var v=p[glied[j][0]];if(Abs(v.x)<.135f||Abs(v.x)>.30f||v.y<1.22f||v.y>1.50f)continue;
     var s=new Dictionary<int,float>();Dazu(s,g[j],.4f);foreach(int o in nb[j])Dazu(s,g[o],.6f/nb[j].Count);neu[j]=Packen(s);}
    g=neu;}
   for(int j=0;j<g.Length;j++)foreach(int i in glied[j])w[i]=g[j];
  }
  void Schuerze(int seite){
   int bein=nr[seite<0?"thigh_l":"thigh_r"];
   var riemen=new List<V>();var naht=new List<V>();
   int alt=-1;
   void Zeile(float y,float breite,float mitte,float rand,float spalt=0){
    int i=p.Count;
    var an=y>=1.09f?Rumpf(y):VonBis(becken,bein,InverseLerp(1.026f,.836f,y));
    const int N=14;
    for(int j=0;j<=N;j++){
     float u=(float)j/N;
     float x=Lerp(spalt,breite,u);
     float falt=SmoothStep(0,1,(1.08f-y)*6f)*.0035f*Sin(13*u+5*y+seite);
     float z=Lerp(mitte,rand,u*u)+falt;
     float saum=y<=.702f?.018f*(u-.5f)*(u-.5f):0;
     V m=new V(x*seite,y+saum,z);
     var halt=an;if(latz==Haar&&y<1.03f)halt=AufHose(ref m,seite,an,SmoothStep(0,1,InverseLerp(1.03f,.97f,y)));
     Punkt(m,halt);Punkt(m-V.forward*.006f,halt);
     if(j==N-1&&y>=1.115f)naht.Add(m+V.forward*.001f);
     if(j==N-2&&y>=1.411f)riemen.Add(m+V.forward*.005f);
    }
    if(y==.714f||y==1.10f||y==1.431f)
     Knopf(Eisen,w[i+2*(N-1)],p[i+2*(N-1)]+V.forward*.002f,.0062f,.0062f,.0038f);
    void Q(int f,int a,int b,int c,int d){if(seite>0)Feld(f,a,b,c,d);else Feld(f,a,c,b,d);}
    void Ende(int a,int b,int c,int d){if(seite>0)Rand(latz,a,b,c,d);else Rand(latz,a,c,b,d);}
    for(int j=0;j<N;j++){
     int a=i+2*j;
     if(alt<0)Ende(a+1,a+3,a,a+2);
     else{
      int b=alt+2*j;
      int f=j==N-1||y==.704f||y==1.445f?Kante:latz;
      Q(f,b,b+2,a,a+2);Q(latz,b+3,b+1,a+3,a+1);
     }
     if(y==1.445f)Ende(a,a+2,a+1,a+3);
    }
    if(alt>=0){
     int r=N*2;Q(latz,alt+1,alt,i+1,i);
     Q(latz,alt+r,alt+r+1,i+r,i+r+1);
    }
    alt=i;
   }
   Zeile(.691f,.182f,.155f,.112f,.013f);
   Zeile(.704f,.181f,.154f,.111f,.013f);
   Zeile(.714f,.181f,.154f,.112f,.012f);
   Zeile(.799f,.181f,.15f,.111f,.007f);
   Zeile(.866f,.178f,.154f,.106f,.003f);
   Zeile(.925f,.174f,.157f,.11f);
   Zeile(.988f,.174f,.17f,.118f);Zeile(1.026f,.17f,.169f,.111f);
   Zeile(1.065f,.165f,.166f,.11f);Zeile(1.10f,.157f,.165f,.108f);
   Zeile(1.115f,.148f,.164f,.106f);Zeile(1.154f,.14f,.173f,.116f);
   Zeile(1.193f,.128f,.169f,.119f);Zeile(1.237f,.12f,.171f,.128f);
   Zeile(1.295f,.119f,.185f,.148f);Zeile(1.365f,.117f,.197f,.166f);
   Zeile(1.411f,.112f,.189f,.161f);Zeile(1.431f,.111f,.18f,.15f);
   Zeile(1.445f,.11f,.17f,.141f);
   Band(Kante,naht.ToArray(),V.right*.0016f,V.forward,.0018f,m=>Rumpf(m.y));
   // Eng am Querschnitt geführte Träger statt starrer Geraden über
   // den Schultern. Die Kreuzung liegt flach über der hinteren Hemdbahn.
   foreach(var yz in new[]{new V(.102f,1.464f,.122f),new V(.104f,1.483f,.102f),
           new V(.109f,1.502f,.09f),new V(.111f,1.52f,.074f),new V(.11f,1.532f,.053f),
           new V(.107f,1.541f,.025f),new V(.106f,1.544f,-.006f),new V(.106f,1.541f,-.04f),
           new V(.108f,1.525f,-.072f),new V(.111f,1.501f,-.09f),new V(.111f,1.475f,-.096f),
           new V(.106f,1.449f,-.104f),new V(.10f,1.402f,-.126f),new V(.093f,1.367f,-.135f),
           new V(.072f,1.295f,-.14f),new V(.033f,1.237f,-.137f),new V(-.008f,1.19f,-.134f),
           new V(-.047f,1.154f,-.13f),new V(-.084f,1.107f,-.12f)})
    riemen.Add(new V(yz.x*seite,yz.y,yz.z));
   Band(Leder,riemen.ToArray(),V.right*.017f,V.forward,.004f,m=>Rumpf(m.y));
   Knopf(Eisen,Rumpf(1.427f),new V(.095f*seite,1.427f,.168f),.006f,.006f,.005f);
   // Aufgenähte verstärkte Werkzeugschlaufe seitlich über der Schürze.
   V M(float y,float z)=>new V(.123f*seite,y,z);
   Band(Leder,new[]{M(.959f,.147f),M(.972f,.17f),M(.986f,.174f),M(1.03f,.174f),M(1.05f,.148f)},
        V.right*.013f,V.forward,.005f,m=>VonBis(becken,bein,InverseLerp(1.026f,.836f,m.y)));
   Knopf(Eisen,An(becken),M(1.049f,.157f),.005f,.005f,.003f);
  }
  // Kontur aus dem realen Kopf. Die Haargrenze steigt an der Schläfe
  // über die Ohren, am Hinterkopf reicht das Haar in den Nacken.
  void Frisur(V[] haut){
   const int N=80,H=18;
   var m=new V(0,1.696f,-.002f);
   var a=An(kopf);var rad=new float[N,H+1];
   float Grenze(float t){
    float f=Sin(t);
    return .035f+.476f*Max(0,f)-.927f*Max(0,-f)+.039f*Sin(3*t-.26f)+.011f*Sin(13*t);
   }
   foreach(var q in haut){
    var d=q-m;float r=d.magnitude;
    if(r<.058f||r>.159f||q.y<1.589f)continue;
    float t=Atan2(d.z,d.x);
    float phi=Asin(Clamp(d.y/r,-1,1)),unten=Grenze(t);
    if(phi<unten-.09f)continue;
    int j=RoundToInt(H*InverseLerp(unten,.5f*PI,phi)),i=(RoundToInt(N*t/(2*PI))+N)%N;
    // Drei benachbarte Scheitel vermeiden Löcher zwischen Gesichtsdreiecken.
    for(int b=Max(0,j-1);b<=Min(H,j+1);b++)
     for(int versatz=-2;versatz<=2;versatz++){
      int k=(i+versatz+N)%N;rad[k,b]=Max(rad[k,b],r-.0005f*Abs(versatz));
     }
   }
   V Chignon(float t,float v,float zug){
    float r=Grenze(t),phi=Lerp(r,.5f*PI,v);
    int i=RoundToInt(N*t/(2f*PI))%N,k=Min(H-1,FloorToInt(v*H));
    var u=new V(Cos(phi)*Cos(t),Sin(phi),Cos(phi)*Sin(t));
    float basis=1f/Sqrt(u.x*u.x/.007056f+u.y*u.y/.0144f+u.z*u.z/.01f);
    float roh=Lerp(rad[i,k],rad[i,k+1],v*H-k);
    // Am Hinterkopf darf sich die Unterkante nicht vom Nacken abheben.
    float hinten=Max(0,-Sin(t));
    float einzug=hinten*hinten*(1f-SmoothStep(0,1,v/.34f));
    float dicke=Max(roh,basis)+.0034f-.010f*einzug;
    float kamm=(.00117f*Sin(25*t+5f*v)+.00085f*Cos(39*t-4*v))*Cos(phi);
    float haube=Lerp(dicke,.122f,SmoothStep(0,1,(v-.69f)/.31f));
    var q=m+u*(haube+kamm+zug);
    // Am Nacken dreht sich die untere Haarpartie zum Körper hin.
    // Die Wicklung darunter hat dieselben Bogenradien.
    float saum=hinten*hinten*(1f-SmoothStep(0f,1f,v/.172f));
    return q+V.forward*(.018f*saum)+V.up*(.0028f*saum);
   }
   var l=new Bahn(this,N);
   l.Ring(Haar,a,t=>Chignon(t,0,-.032f));
   for(int j=0;j<=H;j++)l.Ring(Haar,a,t=>Chignon(t,j/(float)H,0));
   // Kurze, am Nacken eingebundene Haarpartien unter dem Tuch.
   for(int k=-5;k<=5;k++){
    float theta=1.5f*PI+.126f*k;
    var start=Chignon(theta,0,-.002f);
    var ende=start+new V(-start.x*.134f,-.004f-.002f*Cos(3f*k),.016f);
    var locke=new Bahn(this,8);
    for(int j=0;j<=5;j++){
     float u=j*.2f,radius=.0059f*Sin(u*PI)*(.74f+.54f*u);
     var v=V.Lerp(ende,start+V.up*.005f,u)-V.forward*(.005f*Sin(u*PI));
     locke.Oval(Haar,a,v,radius,radius*.66f);
    }
   }
   // Zwei schmale Säume am gewickelten Leinentuch.
   var tuch=new Bahn(this,N);
   foreach(float v in new[]{.056f,.066f,.081f,.103f,.137f,.15f,.161f}){
    float z=v==.056f||v==.161f?-.002f:.0025f;
    tuch.Ring(v==.066f||v==.161f?Leder:Kante,a,t=>Chignon(t,v,z+.0015f*Sin(7*t+v*13)));
   }
   // Hochgesteckter, in sich gedrehter Knoten über dem Nacken.
   var bund=new Bahn(this,40);
   for(int j=0;j<=24;j++){
    float q=PI*(j/24f-.5f);
    bund.Ring(Haar,a,t=>{
     float r=.053f*Cos(q)*(1+.037f*Sin(12*t-7*q)+.027f*Cos(8*q+3*t));
     return new V(-.008f+r*Cos(t),1.772f+.057f*Sin(q),-.092f+.86f*r*Sin(t)+.012f*Sin(q));
    });
   }
   var band=new Bahn(this,44);
   // Der Faden sitzt entlang desselben Duttquerschnitts. Der Saum
   // verschwindet unter der Wicklung, ohne zackig durch sie zu ragen.
   foreach(float q in new[]{-.94f,-.89f,-.85f,-.77f,-.72f,-.68f}){
    float r=.053f*Cos(q)+(q<-.91f||q>-.70f?-.005f:.006f);
    band.Ring(Kante,a,t=>new V(-.008f+r*Cos(t),1.772f+.057f*Sin(q),-.092f+r*.86f*Sin(t)+.012f*Sin(q)));
   }
  }
  // Breitere Hüfte und Bauch. Nur nach dem Ort, damit Hose, Hemd und Schürze gleich ausweichen. Arme bleiben.
  void Rundlich(){
   var arm=new HashSet<int>();foreach(var s in new[]{"_l","_r"})foreach(var b in new[]{"upperarm","lowerarm","hand"})arm.Add(nr[b+s]);
   for(int i=0;i<p.Count;i++){
    var g=w[i];if(art[i].x==6)continue;
    float frei=1-(arm.Contains(g.boneIndex0)?g.weight0:0)-(g.weight1>0&&arm.Contains(g.boneIndex1)?g.weight1:0);
    float d=(p[i].y-1.07f)/.19f,m=frei*Exp(-d*d);var v=p[i];p[i]=new V(v.x*(1+.12f*m),v.y,v.z*(1+(v.z>0?.24f:.17f)*m));
   }
  }
  // Legt den Schulterkragen (ab Punkt von0, breit Punkte je Reihe) über Hemd und Träger: abwechselnd glattziehen und
  // aus dem Körper schieben. So liegt er glatt auf und geht mit der Schulter. Seine Falten kommen erst danach dazu.
  void Auflegen(V[] q,List<BoneWeight> g,List<int> t,int von0,int breit,Dictionary<int,(int a,int b)> kante){
   const float Luft=.017f,Reich=.05f;int m=q.Length;
   var netz=new Dictionary<Vector3Int,List<int>>();Vector3Int Z(V v)=>Vector3Int.FloorToInt(v/Reich);
   for(int i=0;i<p.Count;i++)if(p[i].y>1.26f&&p[i].y<1.56f&&art[i].x!=6&&V.Dot(n[i],p[i]-new V(0,1.40f,0))>0){var z=Z(p[i]);if(!netz.TryGetValue(z,out var l))netz.Add(z,l=new List<int>());l.Add(i);}
   // Gemittelte Unterlage in Reichweite, damit Nähte und Riemenkanten nicht durchdrücken.
   int Unterlage(V v,out V ort,out V auf,out float d){
    int b=-1;d=Reich*Reich;ort=auf=V.zero;float sum=0;var z=Z(v);
    for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int k=-1;k<=1;k++)if(netz.TryGetValue(z+new Vector3Int(x,y,k),out var l))foreach(int i in l){float e=(p[i]-v).sqrMagnitude;if(e<Reich*Reich){float w0=Exp(-e*2200);sum+=w0;ort+=w0*p[i];auf+=w0*n[i];}if(e<d){d=e;b=i;}}
    d=Sqrt(d);if(b>=0){ort/=sum;auf=auf.normalized;}return b;}
   var nachbar=new HashSet<int>[m];for(int i=0;i<m;i++)nachbar[i]=new HashSet<int>();
   for(int i=0;i<t.Count;i++){int a=t[i],b=t[i/3*3+(i+1)%3];nachbar[a].Add(b);nachbar[b].Add(a);}
   int saum=m-breit,offen=0;var hoch=new V[m];
   for(int runde=0;runde<48;runde++){
    var neu=(V[])q.Clone();offen=0;
    // Der untere Teil des Kopfstücks gleicht sich mit an, sonst bleibt am Ansatz des Kragens eine Falte stehen.
    for(int i=0;i<von0;i++)if(q[i].y<1.625f){
     var s=V.zero;int z=0;if(kante.TryGetValue(i,out var k)){s=q[k.a]+q[k.b];z=2;}else foreach(int j in nachbar[i]){s+=q[j];z++;}
     // Auch er liegt außen auf dem Hemdkragen, sonst steht der Schulterkragen wie eine Stufe darüber.
     var v=V.Lerp(q[i],s/z,.55f*InverseLerp(1.625f,1.585f,q[i].y));if(Unterlage(v,out var o,out var auf,out _)>=0){float h=V.Dot(v-o,auf);if(h<Luft)v+=auf*((Luft-h)*InverseLerp(1.610f,1.580f,q[i].y));}neu[i]=v;}
    for(int i=von0;i<m;i++){
     var s=V.zero;int z=0;
     if(i>=saum){s=q[saum+(i-saum+breit-1)%breit]+q[saum+(i-saum+1)%breit];z=2;}
     else foreach(int j in nachbar[i]){s+=q[j];z++;}
     var v=z>0?V.Lerp(q[i],s/z,.6f):q[i];
     if(Unterlage(v,out var o,out var auf,out _)>=0){float h=V.Dot(v-o,auf);if(h<Luft){v+=auf*(Luft-h);if(h<Luft-.004f)offen++;}hoch[i]=auf;}
     neu[i]=v;}
    Array.Copy(neu,q,m);
   }
   for(int i=von0;i<m;i++){float h=((i-von0)/breit+1f)/((m-von0)/breit),phi=Atan2(q[i].x,-q[i].z);q[i]+=hoch[i]*(h*(.0050f*(1+Sin(9*phi+2*h))));}
   int Naechster(V v,out float d)=>Unterlage(v,out _,out _,out d);
   var folge=new float[m];var von=new int[m];
   for(int i=0;i<m;i++){von[i]=i>=von0?Naechster(q[i],out float d):-1;if(von[i]>=0){Naechster(q[i],out d);folge[i]=1-SmoothStep(0,1,InverseLerp(.02f,Reich,d));}}
   for(int i=0;i<m;i++)if(von[i]>=0&&folge[i]>0)g[i]=Misch(g[i],w[von[i]],folge[i]);
   for(int r=0;r<8;r++){var neu=g.ToArray();for(int i=0;i<m;i++){if(i<von0)continue;var s=new Dictionary<int,float>();Dazu(s,g[i],.4f);foreach(int j in nachbar[i])Dazu(s,g[j],.6f/nachbar[i].Count);neu[i]=Packen(s);}for(int i=0;i<m;i++)g[i]=neu[i];}
   if(Ablauf.Test)Ablauf.Log($"Fischerin · Kapuze auf Hemd gelegt, zuletzt {offen} Punkte über 4 mm zu tief");
  }
  static BoneWeight Misch(BoneWeight a,BoneWeight b,float f){
   var s=new Dictionary<int,float>();Dazu(s,a,1-f);Dazu(s,b,f);return Packen(s);
  }
  static void Dazu(Dictionary<int,float> s,BoneWeight a,float f){
   void Auf(int k,float x){if(x<=0)return;s.TryGetValue(k,out float y);s[k]=y+x;}
   Auf(a.boneIndex0,a.weight0*f);Auf(a.boneIndex1,a.weight1*f);Auf(a.boneIndex2,a.weight2*f);Auf(a.boneIndex3,a.weight3*f);
  }
  static BoneWeight Packen(Dictionary<int,float> s){
   var l=new List<KeyValuePair<int,float>>(s);l.Sort((x,y)=>y.Value.CompareTo(x.Value));while(l.Count<4)l.Add(new KeyValuePair<int,float>(0,0));
   float sum=l[0].Value+l[1].Value+l[2].Value+l[3].Value;
   return new BoneWeight{boneIndex0=l[0].Key,weight0=l[0].Value/sum,boneIndex1=l[1].Key,weight1=l[1].Value/sum,boneIndex2=l[2].Key,weight2=l[2].Value/sum,boneIndex3=l[3].Key,weight3=l[3].Value/sum};
  }
  // Gugel in eigenem Schnitt: zwei Hälften mit Naht vom Scheitel zum Nacken, unten ringsum ein Schulterkragen.
  // Der Umhang der Dochtwache, aus dem sie früher kam, ist am Nacken offen.
  // Weite in mm um (0;1,70;0) nach Richtung: je Zeile 15° von hinten nach vorn, je Spalte 10° von -10° bis Scheitel. Gemessen am Haar unter der Haube.
  static readonly byte[,] Weite={
   {72,68,67,70,75,84,95,111,124,128,130},{75,74,74,72,76,86,97,115,128,132,131},{84,82,82,82,87,97,108,119,127,131,131},{88,96,102,106,109,115,122,122,125,128,131},
   {80,92,107,112,119,125,128,127,127,128,131},{74,80,90,101,107,117,123,127,127,128,131},{72,76,84,96,104,114,123,127,126,128,131},{72,76,85,100,106,116,128,129,126,128,131},
   {90,100,104,108,115,127,135,137,128,129,131},{100,108,112,124,127,140,145,146,130,130,131},{104,112,120,130,145,150,150,146,136,132,131},{104,112,122,134,150,156,154,148,140,134,131},{104,112,122,134,150,158,156,150,142,136,131}};
  static float Kapuzenweite(V d){
   float el=Asin(Clamp(d.y,-1,1))*Rad2Deg,phi=Abs(Atan2(d.x,-d.z))*Rad2Deg,r=0,g=0;
   for(int i=0;i<13;i++)for(int j=0;j<11;j++){float x=(phi-15*i)*Max(.12f,Cos(el*Deg2Rad))/15,y=(el+10-10*j)/10,w0=Exp(-.8f*(x*x+y*y));if(j==0&&el<-10)w0=Max(w0,.02f);r+=w0*Weite[i,j];g+=w0;}
   // Unter den Schläfen liegt das Tuch am Hals an und wird erst zu den Schultern hin weiter. Vorn bleibt Platz für das Kinn.
   float unten=Clamp01(-el/52),fall=(94-9*Sin(PI*Min(1,unten*1.25f))+9*unten*unten+17*SmoothStep(0,1,InverseLerp(125,172,phi)))/Max(.3f,Cos(el*Deg2Rad));
   float eng=r/g+15,weit=Lerp(fall,90,SmoothStep(0,1,InverseLerp(5,75,el)));return .0005f*(eng+weit+Sqrt((eng-weit)*(eng-weit)+220));
  }
  internal void Kapuze(){
   const float Dicke=.0048f,Web=9.3f;const int Bahnen=7,S=96,T=56,K=26;
   var q=new List<V>();var g=new List<BoneWeight>();var t=new List<int>();var mitte=new V(0,1.70f,0);
   V Richtung(float phi,float el){phi*=Deg2Rad;el*=Deg2Rad;return new V(Cos(el)*Sin(phi),Sin(el),-Cos(el)*Cos(phi));}
   // Öffnung vor dem Haar über der Stirn, an den Wangen vorbei und unter dem Kinn geschlossen.
   V Rand(float k){var x=new[]{0f,.20f,.40f,.62f,.82f,1f};var f=new[]{180f,152f,131f,121f,134f,180f};var e=new[]{57f,50f,30f,-8f,-42f,-52f};int i=0;while(i<4&&k>x[i+1])i++;float u=SmoothStep(0,1,(k-x[i])/(x[i+1]-x[i]));u=Lerp(u,(k-x[i])/(x[i+1]-x[i]),.75f);return Richtung(Lerp(f[i],f[i+1],u),Lerp(e[i],e[i+1],u));}
   BoneWeight Halt(float y)=>VonBis(brust,kopf,SmoothStep(0,1,InverseLerp(1.560f,1.665f,y)));
   var id=new int[S+1,T+1];
   for(int i=0;i<=S;i++)for(int j=0;j<=T;j++){
    if(j==T&&i>S/2||j==0&&i==S){id[i,j]=id[S-i,j];continue;}
    float s=2f*i/S-1,k=Abs(s);var o=Rand(k);o.x=Abs(o.x)*Sign(s);if(i==S/2||i==0)o.x=0;
    // Oben führt der kürzeste Weg über den Scheitel nach hinten, unten der Weg rund um den Hals.
    float bis=Lerp(38,-53,k),u=(float)j/T,phi0=i==0||i==S?180:Atan2(Abs(o.x),-o.z)*Rad2Deg,el0=Asin(Clamp(o.y,-1,1))*Rad2Deg;var rund=Richtung(Lerp(phi0,0,u)*(s<0?-1:1),Lerp(el0,bis,u));
    var d=V.Slerp(V.Slerp(o,Richtung(0,bis),u).normalized,rund,SmoothStep(0,1,InverseLerp(.30f,.60f,k)));if(k>.6f)d=rund;if(j==T||i==S/2)d.x=0;d=d.normalized;
    var v=mitte+d*Kapuzenweite(d);if(i==0||i==S)v.y=Lerp(1.566f,1.552f,SmoothStep(0,1,InverseLerp(110,170,Lerp(phi0,0,u))));if(j==0&&i==0)v.x=0;
    // Kleiner Zipfel am Hinterkopf, vom eigenen Gewicht nach unten gezogen.
    {float dp=Atan2(d.x,-d.z)*Rad2Deg*Max(.2f,d.z<0?Sqrt(1-d.y*d.y):1)/40,de=(Asin(Clamp(d.y,-1,1))*Rad2Deg-24)/36,zipf=d.z<0?Exp(-(dp*dp+de*de)):0;v+=new V(0,-.016f*zipf*zipf,-.030f*zipf);}
    id[i,j]=q.Count;q.Add(v);g.Add(Halt(v.y));
   }
   void Vier(int a,int b,int c,int d){t.Add(a);t.Add(b);t.Add(c);if(c!=d&&b!=d){t.Add(c);t.Add(b);t.Add(d);}}
   for(int i=0;i<S;i++)for(int j=0;j<T;j++){int a=id[i,j],b=id[i+1,j],c=id[i,j+1],d=id[i+1,j+1];if(c==d){t.Add(a);t.Add(b);t.Add(c);}else Vier(a,b,c,d);}
   // Schulterkragen: ein geschlossener Ring vom Kinn um den Nacken, vorn mit zwei Knebeln.
   var kette=new List<int>();for(int j=0;j<=T;j++)kette.Add(id[0,j]);for(int j=T-1;j>0;j--)kette.Add(id[S,j]);
   float Oben(float x,float z){float y=0;for(int i=0;i<p.Count;i++){if(p[i].y>1.545f||p[i].y<1.3f||art[i].x==6)continue;float a=p[i].x-x,b=p[i].z-z;if(a*a+b*b<.0003f)y=Max(y,p[i].y);}return y;}
   int kragen=q.Count;var vor=kette.ToArray();
   for(int r=1;r<=K;r++){
    float h=(float)r/K;var zeile=new int[vor.Length];
    for(int c=0;c<zeile.Length;c++){
     var o=q[kette[c]];float w1=c==0?PI:Atan2(o.x,-o.z);
     var ziel=new V(.236f*Sin(w1),1.405f,-Cos(w1)*(Cos(w1)<0?.172f:.168f));
     var v=V.Lerp(o,ziel,h);v.y=Lerp(o.y,ziel.y,h*h*.55f+h*.45f);
     float seite=SmoothStep(0,1,InverseLerp(.10f,.15f,Abs(v.x)));if(seite>0){float y=Oben(v.x,v.z)+.013f;if(y>v.y)v.y=Lerp(v.y,y,seite);}
     zeile[c]=q.Count;q.Add(v);g.Add(An(brust));
    }
    for(int c=0;c<zeile.Length;c++){int c1=(c+1)%zeile.Length;Vier(vor[c],vor[c1],zeile[c],zeile[c1]);}vor=zeile;
   }
   var nn=new List<V>(new V[q.Count]);for(int i=0;i<t.Count;i+=3){int a=t[i],b=t[i+1],c=t[i+2];var x=V.Cross(q[b]-q[a],q[c]-q[a]);nn[a]+=x;nn[b]+=x;nn[c]+=x;}
   float aus=0;for(int i=0;i<q.Count;i++)aus+=V.Dot(nn[i].normalized,(q[i]-new V(0,1.6f,0)).normalized);
   if(aus<0){for(int i=0;i<t.Count;i+=3)(t[i+1],t[i+2])=(t[i+2],t[i+1]);for(int i=0;i<nn.Count;i++)nn[i]=-nn[i];}
   int m=q.Count;var aussen=q.ToArray();
   var kante=new Dictionary<int,(int a,int b)>();for(int i=1;i<S;i++)kante.Add(id[i,0],(id[i-1,0],id[i+1,0]));
   kante.Add(id[0,0],(id[1,0],id[S-1,0]));Auflegen(aussen,g,t,kragen,2*T,kante);
   // Normalen aus dem gelegten Tuch, nicht aus der glatten Vorlage.
   V[] Normalen(){
    var f=new V[m];for(int i=0;i<t.Count;i+=3){int a=t[i],b=t[i+1],c=t[i+2];var x=V.Cross(aussen[b]-aussen[a],aussen[c]-aussen[a]);f[a]+=x;f[b]+=x;f[c]+=x;}
    float sinn=0;for(int i=0;i<m;i++)sinn+=V.Dot(f[i].normalized,nn[i].normalized);if(sinn<0)for(int i=0;i<m;i++)f[i]=-f[i];
    for(int i=0;i<m;i++)f[i]=f[i].sqrMagnitude>1e-20f?f[i]/Sqrt(f[i].sqrMagnitude):nn[i].normalized;return f;
   }
   // Falten erst nach dem Auflegen, sonst schneidet dessen Glättung sie am Hals ab und es bleiben einzelne Beulen stehen.
   // Eine Schar allein: Bögen vom Kinn um den Nacken, breite Rücken und enge Täler. Zwei gekreuzte Scharen ergäben Buckel.
   var fn=Normalen();
   for(int i=0;i<m;i++){
    var v=aussen[i];float phi=Atan2(v.x,-v.z-.02f),vorn=(1-Cos(phi))*.5f;
    float hoehe=v.y+.052f*vorn+.007f*Sin(phi+.6f),mitteY=(hoehe-1.612f)/.043f,zug=Exp(-mitteY*mitteY);
    float welle=.5f+.5f*Sin(2*PI*hoehe/.037f+.6f*Sin(1.4f*phi+.9f)),ruecken=Pow(welle,.65f)-.3f*SmoothStep(0,1,InverseLerp(1.59f,1.63f,v.y));
    float lang=.0016f*Sin(5*phi+.8f)*SmoothStep(0,1,InverseLerp(1.80f,1.70f,v.y))*SmoothStep(0,1,InverseLerp(1.60f,1.66f,v.y))*(1-zug);
    aussen[i]=v+fn[i]*(.0068f*(.78f+.22f*Sin(2*phi+1))*zug*ruecken+lang);
   }
   fn=Normalen();
   float U(V v)=>Bahnen*(Atan2(v.x,v.z+.02f)/(2*PI)+.5f);
   var neu=new Dictionary<(int,int),int>();
   // lage 0 außen, 1 innen, 2 Saum; +4 für die Rückennaht, damit das Gewebe dort nicht zurückspringt.
   int P(int i,int lage,bool naht,V o,V k){var s=(i,lage+(naht?4:0));if(neu.TryGetValue(s,out int j))return j;j=Punkt(o,g[i]);n[j]=k;uv[j]=new Vector2(U(q[i])+(naht?Bahnen:0),Web*q[i].y);neu.Add(s,j);return j;}
   var kanten=new Dictionary<(int,int),int>();var f5=index[Haar];
   for(int i=0;i<t.Count;i+=3){
    float lo=9,hi=-9;for(int j=0;j<3;j++){float u=U(q[t[i+j]]);lo=Min(lo,u);hi=Max(hi,u);}bool quer=hi-lo>Bahnen*.5f;
    var e=new int[6];for(int j=0;j<3;j++){int a=t[i+j];bool naht=quer&&U(q[a])<Bahnen*.5f;e[j]=P(a,0,naht,aussen[a],fn[a]);e[3+j]=P(a,1,naht,aussen[a]-fn[a]*Dicke,-fn[a]);
     int b=t[i+(j+1)%3];var kk=a<b?(a,b):(b,a);kanten.TryGetValue(kk,out int z);kanten[kk]=z+1;}
    f5.Add(e[0]);f5.Add(e[1]);f5.Add(e[2]);f5.Add(e[3]);f5.Add(e[5]);f5.Add(e[4]);
   }
   // Die Saumrichtung je Punkt aus beiden Nachbarkanten, sonst klafft der Wulst an jedem Stück.
   int saum=0;var raus=new V[m];var rand=new List<(int a,int b)>();for(int i=0;i<t.Count;i+=3)for(int j=0;j<3;j++){
    int a=t[i+j],b=t[i+(j+1)%3],c=t[i+(j+2)%3];if(kanten[a<b?(a,b):(b,a)]!=1)continue;saum++;rand.Add((a,b));
    var lang=(aussen[b]-aussen[a]).normalized;var weg=(aussen[a]+aussen[b])*.5f-aussen[c];weg=(weg-lang*V.Dot(weg,lang)).normalized;raus[a]+=weg;raus[b]+=weg;}
   foreach(var (a,b) in rand){
    V Weg(int i0)=>(raus[i0]-fn[i0]*V.Dot(raus[i0],fn[i0])).normalized;
    int alt=-1,alt2=-1;for(int s=0;s<=6;s++){
     float w0=PI*s/6;V M(int i0){var mitte=aussen[i0]-fn[i0]*(.5f*Dicke);return mitte+(fn[i0]*(Cos(w0)*(.5f+.9f*Sin(w0)*Sin(w0)))+Weg(i0)*(Sin(w0)*1.1f))*Dicke;}
     V N(int i0)=>(fn[i0]*Cos(w0)+Weg(i0)*Sin(w0)).normalized;
     int x=Punkt(M(a),g[a]),y=Punkt(M(b),g[b]);n[x]=N(a);n[y]=N(b);uv[x]=new Vector2(U(q[a]),Web*q[a].y+.02f*s);uv[y]=new Vector2(U(q[a])+Web*(q[b]-q[a]).magnitude,uv[x].y);
     if(alt>=0){f5.Add(alt);f5.Add(x);f5.Add(alt2);f5.Add(alt2);f5.Add(x);f5.Add(y);}alt=x;alt2=y;}
   }
   Verschluss(aussen,fn,g,t,kragen,2*T,Dicke);
   if(Ablauf.Test)Ablauf.Log($"Fischerin · Kapuze {m} Punkte, {saum} Saumkanten");
  }
  // Vorn geknöpft: aufgesetzte Leiste mit Steppnaht, darauf zwei Lederknebel in Schlaufen, die auf angenähten Lederplättchen enden.
  // Alles wird Punkt für Punkt auf den gelegten Kragen gesetzt, nichts steht frei davor.
  void Verschluss(V[] q,V[] fn,List<BoneWeight> g,List<int> t,int von,int breit,float dicke){
   var nah=new List<int>();for(int i=0;i<t.Count;i+=3){bool ja=true;for(int j=0;j<3;j++){var v=q[t[i+j]];ja&=v.z>0&&Abs(v.x)<.085f&&v.y<1.60f;}if(ja)nah.Add(i);}
   bool Auf(float x,float y,out V ort,out V auf,out BoneWeight b){
    ort=auf=V.zero;b=An(brust);float z=-9;
    foreach(int i in nah){
     var a0=q[t[i]];var b0=q[t[i+1]];var c0=q[t[i+2]];float d=(b0.x-a0.x)*(c0.y-a0.y)-(c0.x-a0.x)*(b0.y-a0.y);if(Abs(d)<1e-12f)continue;
     float u=((x-a0.x)*(c0.y-a0.y)-(c0.x-a0.x)*(y-a0.y))/d,v=((b0.x-a0.x)*(y-a0.y)-(x-a0.x)*(b0.y-a0.y))/d;if(u<-.001f||v<-.001f||u+v>1.001f)continue;
     var o=a0+u*(b0-a0)+v*(c0-a0);if(o.z<=z)continue;z=o.z;ort=o;auf=(fn[t[i]]*(1-u-v)+fn[t[i+1]]*u+fn[t[i+2]]*v).normalized;if(auf.z<0)auf=-auf;b=g[u>.5f?t[i+1]:v>.5f?t[i+2]:t[i]];
    }
    return z>-9;
   }
   // Fläche mit gewünschter Außenseite, unabhängig vom Umlauf.
   void Seite(int f,int a,int b,int c,V weg){if(V.Dot(V.Cross(p[b]-p[a],p[c]-p[a]),weg)<0)Tri(f,a,c,b);else Tri(f,a,b,c);}
   // Schnur oder Leiste über das Tuch: halbe Breite rb, Höhe rh, Mitte hoch über dem Stoff.
   void Zug(int f,Func<float,(float x,float y,float hoch)> weg,int n0,float rb,float rh,int kanten=8){
    int alt=-1;V altMitte=V.zero;
    for(int i=0;i<=n0;i++){
     var (x,y,hoch)=weg(i/(float)n0);if(!Auf(x,y,out var o,out var auf,out var b)){alt=-1;continue;}
     var vor=weg(Min(1,(i+.5f)/n0));var rueck=weg(Max(0,(i-.5f)/n0));var lang=new V(vor.x-rueck.x,vor.y-rueck.y,0).normalized;
     var quer=V.Cross(auf,lang).normalized;var mitte=o+auf*hoch;int j=p.Count;float ende=i==0||i==n0?.55f:1;
     for(int k=0;k<kanten;k++){float w0=2*PI*k/kanten;int z=Punkt(mitte+quer*(rb*ende*Cos(w0))+auf*(rh*ende*Sin(w0)),b);uv[z]=new Vector2(9.3f*p[z].x,9.3f*p[z].y);}
     if(alt>=0)for(int k=0;k<kanten;k++){int k1=(k+1)%kanten;var aus=p[alt+k]+p[j+k1]-altMitte-mitte;Seite(f,alt+k,j+k,alt+k1,aus);Seite(f,alt+k1,j+k,j+k1,aus);}
     if(i==0||i==n0){int m0=Punkt(mitte,b);var aus=i==0?-lang:lang;for(int k=0;k<kanten;k++)Seite(f,j+k,j+(k+1)%kanten,m0,aus);}
     alt=j;altMitte=mitte;
    }
   }
   void Stich(float x,float y,float dx,float dy,float hoch)=>Zug(Kante,u=>(x+dx*(u-.5f),y+dy*(u-.5f),hoch),2,.00055f,.0005f,5);
   int erst=n.Count;float oben=1.60f,unten=q[q.Length-breit].y;while(oben>unten&&!Auf(0,oben,out _,out _,out _))oben-=.001f;
   Zug(Haar,u=>(0,Lerp(oben-.001f,unten+.0015f,u),.0004f),30,.0095f,.0024f,12);
   for(float y=oben-.010f;y>unten+.006f;y-=.0062f){Stich(.0070f,y,0,.0036f,.0021f);Stich(-.0070f,y,0,.0036f,.0021f);}
   foreach(int r in new[]{6,13}){
    float y0=q[von+r*breit].y;
    foreach(int s in new[]{-1,1}){
     // Lederplättchen, rundum niedergesteppt
     float mx=s*.0265f;int alt=-1;Auf(mx,y0,out var mo,out var ma,out var mb);
     foreach(var (gr,ho) in new[]{(1f,-.001f),(1f,.0012f),(.93f,.0019f),(.55f,.0022f)}){
      int j=p.Count;for(int k=0;k<20;k++){float w0=2*PI*k/20,cx=Cos(w0),cy=Sin(w0),e=Pow(Pow(Abs(cx),3)+Pow(Abs(cy),3),-1/3f);if(!Auf(mx+gr*.0105f*e*cx,y0+gr*.0098f*e*cy,out var o,out var auf,out var b)){o=mo;auf=ma;b=mb;}Punkt(o+auf*ho,b);}
      if(alt>=0)for(int k=0;k<20;k++){int k1=(k+1)%20;var aus=ma+(p[j+k]-mo).normalized*.6f;Seite(Leder,alt+k,j+k,alt+k1,aus);Seite(Leder,alt+k1,j+k,j+k1,aus);}alt=j;
     }
     int m0=Punkt(mo+ma*.0022f,mb);for(int k=0;k<20;k++)Seite(Leder,alt+k,alt+(k+1)%20,m0,ma);
     for(int k=0;k<10;k++){float w0=2*PI*(k+.5f)/10;Stich(mx+.0083f*Cos(w0),y0+.0078f*Sin(w0),-.0026f*Sin(w0),.0026f*Cos(w0),.0021f);}
     // Zwei Schnüre je Seite, unter dem Knebel zusammengeführt
     foreach(int z in new[]{-1,1})Zug(Kante,u=>{float x=Lerp(.0275f,.002f,u);return(s*x,y0+z*Lerp(.0046f,.0022f,SmoothStep(0,1,u)),.0019f+.0016f*SmoothStep(0,1,InverseLerp(.013f,.008f,x)));},10,.0014f,.0013f,7);
    }
    if(!Auf(0,y0,out var ko,out var ka,out var kb))continue;var sitz=ko+ka*(.0024f+.0030f);
    Knopf(Leder,kb,sitz,.0175f,.0048f,.0046f,14);Knopf(Kante,kb,sitz,.0032f,.0058f,.0056f,14);
   }
   for(int j=erst;j<n.Count;j++)n[j]=n[j].sqrMagnitude>1e-20f?n[j]/Sqrt(n[j].sqrMagnitude):V.forward;
  }
  // Tiefster Punkt des Gesäßes unter dem Beckengelenk, für den Sitz auf der Bank.
  internal float Sitz(){float y=9;for(int i=0;i<p.Count;i++)if(w[i].boneIndex0==becken&&w[i].weight0>.6f&&p[i].z<.02f&&Abs(p[i].x)>.05f)y=Min(y,p[i].y);return y>8?.104f:ruhe[becken].y-y;}
  void FreiePunkteEntfernen(){
   // Von den beiden Armausschnitten bleiben 42 unbenutzte Punkte.
   var map=new int[p.Count];int k=0;
   foreach(var f in index)foreach(int j in f)map[j]=1;
   for(int i=0;i<map.Length;i++)if(map[i]!=0){
    if(k!=i){p[k]=p[i];n[k]=n[i];uv[k]=uv[i];art[k]=art[i];w[k]=w[i];}
    map[i]=k++;
   }
   foreach(var f in index)for(int j=0;j<f.Count;j++)f[j]=map[f[j]];
   int rest=p.Count-k;
   p.RemoveRange(k,rest);n.RemoveRange(k,rest);uv.RemoveRange(k,rest);
   art.RemoveRange(k,rest);w.RemoveRange(k,rest);
  }
  internal void Schneidern(V[] gesicht,bool haube,bool fischerin=false){
   if(fischerin)latz=Haar;
   Leib();
   if(fischerin){foreach(int seite in new[]{-1,1}){Arm(seite);Bein(seite);}Achseln();foreach(int seite in new[]{-1,1})Schuerze(seite);}
   else foreach(int seite in new[]{-1,1}){Arm(seite);Bein(seite);Schuerze(seite);}
   if(haube)Frisur(gesicht);FreiePunkteEntfernen();
   for(int i=0;i<n.Count;i++){
    var v=n[i];
    n[i]=v.sqrMagnitude>1e-20f?v/Sqrt(v.sqrMagnitude):V.up;
   }
   if(fischerin)Rundlich();
  }
 }
}
}
