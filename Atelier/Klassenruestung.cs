// Klassenmodelle lesen und bewegen. Übernommen aus Modelle/Klassenruestung.cs.txt (claude/klassen-modelle-79be69, d991dec); angezogen werden sie in Klassenkleid.cs.
// Rechnet genau wie Modelle/klassen/pose.py, damit gelten die Messwerte der Durchdringungsprüfung. Geändert gegen die Vorlage: Der Rockfall rechnet einmal je Figur
// statt einmal je Netz (Gewichte und Bindelage getrennt abrufbar), und die Netze können aus einem Ordner statt aus Resources kommen.
// Alle Orte in Metern im Raum der Figur (x rechts, y hoch, z vorn). "dreh" ist die Drehung des Gelenks gegenüber der Ruhelage: v' = ort + dreh*(v-ruhe).
using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
namespace Aschflut {
public sealed class Klassenruestung {
 public struct Gelenk {public V ort,ruhe;public Q dreh;}
 [Serializable] public sealed class Kopf {public string name,klasse,platz,koerper;public int rang;public float masse_kg;public float[] schwerpunkt,min,max;public Stufe[] stufen;public Fuehrung[] fuehrung;public Griff[] griffe;public float[] enge;}
 [Serializable] public sealed class Stufe {public Teil[] teile;}
 [Serializable] public sealed class Teil {public string name,textur;public int ecken,dreiecke,versatz;}
 [Serializable] public sealed class Fuehrung {public string teil,gelenk,ende,art;public float[] drehpunkt,ruhe,gitter,ballen,anker;public string[] knochen;public int saeulen;public float luft;}
 [Serializable] public sealed class Griff {public string name,gelenk;public float[] ort,achse,quer;}
 public Kopf kopf;public Mesh[][] netze; // [Stufe][Teil]
 // Je Körper eine eigene Datei: der Mann bekommt netz-mann, wenn es sie gibt (Rüstung und Halter); Waffen haben nur netz.
 public static Klassenruestung Lade(string id,bool mann){
  var d=(mann?Resources.Load<TextAsset>("Dinge/"+id+"/netz-mann"):null)??Resources.Load<TextAsset>("Dinge/"+id+"/netz");return Lies(d);
 }
 static Klassenruestung Lies(TextAsset d){if(d==null)return null;var b=d.bytes;Resources.UnloadAsset(d);return Lies(b);}
 public static Klassenruestung Lies(byte[] b){
  int n=BitConverter.ToInt32(b,0),o=4+n;var r=new Klassenruestung{kopf=JsonUtility.FromJson<Kopf>(System.Text.Encoding.UTF8.GetString(b,4,n))};r.netze=new Mesh[r.kopf.stufen.Length][];
  for(int s=0;s<r.netze.Length;s++){var t=r.kopf.stufen[s].teile;r.netze[s]=new Mesh[t.Length];for(int i=0;i<t.Length;i++)r.netze[s][i]=Netz(b,o+t[i].versatz,t[i]);}
  return r;
 }
 public void Weg(){foreach(var s in netze)foreach(var m in s)UnityEngine.Object.Destroy(m);}
 // Grobes Netz nur für den Schattenwurf (eine Stufe, nur Ort und Gewichte, gleiche Teile und Führung). Sichtbare Netze dann mit shadowCastingMode Off, dieses mit ShadowsOnly; null, wenn es keins gibt.
 public static Klassenruestung LadeSchatten(string id)=>Lies(Resources.Load<TextAsset>("Dinge/"+id+"/schatten"));
 // 15 Werte je Ecke: Ort 3, Normale 3, Tangente 4, UV 2, drei freie Werte
 static Mesh Netz(byte[] b,int o,Teil t){
  var w=new float[t.ecken*15];Buffer.BlockCopy(b,o,w,0,w.Length*4);var ix=new int[t.dreiecke*3];Buffer.BlockCopy(b,o+w.Length*4,ix,0,ix.Length*4);
  var p=new V[t.ecken];var n=new V[t.ecken];var g=new Vector4[t.ecken];var u=new Vector2[t.ecken];var f=new List<V>(t.ecken);
  for(int i=0,k=0;i<t.ecken;i++,k+=15){p[i]=new V(w[k],w[k+1],w[k+2]);n[i]=new V(w[k+3],w[k+4],w[k+5]);g[i]=new Vector4(w[k+6],w[k+7],w[k+8],w[k+9]);u[i]=new Vector2(w[k+10],w[k+11]);f.Add(new V(w[k+12],w[k+13],w[k+14]));}
  var m=new Mesh{name=t.name,indexFormat=t.ecken>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};m.vertices=p;m.normals=n;m.tangents=g;m.uv=u;m.SetUVs(1,f);m.triangles=ix;m.RecalculateBounds();return m;
 }
 // Teile mit art "haut" (schulter, aermel, rock) hängen mit Gewichten an zwei oder drei Gelenken wie die Kleidung darunter.
 // Hat die Führung ein "gitter" (rock), gilt für Stufe 0 und 1 der Rockfall unten; Haut reicht dort für ferne Stufen.
 // Einmal je Netz: Gewichte setzen, je Gelenk ein Hilfsknoten unter der Figur. In jedem Bild Stelle() rufen.
 public sealed class Haut {
  public SkinnedMeshRenderer bild;public Transform[] knoten;public string[] namen;
  public Haut(Mesh netz,Fuehrung f,Transform figur,Material stoff){
   int n=f.knochen.Length;var fr=new List<V>();netz.GetUVs(1,fr);var g=new BoneWeight[fr.Count];
   for(int i=0;i<g.Length;i++){float b=Clamp01(fr[i].x),c=n>2?Clamp01(fr[i].y):0;g[i]=new BoneWeight{boneIndex0=0,weight0=Max(0,1-b-c),boneIndex1=1,weight1=b,boneIndex2=n>2?2:0,weight2=c};}
   var bind=new Matrix4x4[n];knoten=new Transform[n];namen=f.knochen;
   for(int k=0;k<n;k++){bind[k]=Matrix4x4.Translate(-new V(f.ruhe[k*3],f.ruhe[k*3+1],f.ruhe[k*3+2]));knoten[k]=new GameObject("Haut "+f.teil+" "+namen[k]).transform;knoten[k].SetParent(figur,false);}
   netz.boneWeights=g;netz.bindposes=bind;
   var o=new GameObject("Haut "+f.teil);o.transform.SetParent(figur,false);bild=o.AddComponent<SkinnedMeshRenderer>();bild.sharedMesh=netz;bild.bones=knoten;bild.rootBone=knoten[0];bild.sharedMaterial=stoff;bild.updateWhenOffscreen=true;
  }
  public void Stelle(Func<string,Gelenk> hole){for(int k=0;k<knoten.Length;k++){var g=hole(namen[k]);knoten[k].localPosition=g.ort;knoten[k].localRotation=g.dreh;}}
 }
 // Rock als fallender Stoff: 16 Säulen mit 5 Knoten hängen am Bund, fallen nach unten und legen sich über Schenkel und Waden (Kugeln) und folgen dem Knie ihrer Seite. Gleiche Rechnung wie pose.py rockfall.
 // Einmal je Figur anlegen, in jedem Bild Stelle(hole,Time.deltaTime) rufen; dt 0 setzt ohne Trägheit.
 public sealed class Rockfall {
  // Zugabe: Die Beinhülle kennt Kniepolster nicht, das der Schattenklinge stand sonst rund 3 mm durch den Saum.
  const float EZ=.015f,WADE=.070f,Zugabe=.006f;const int N=5,W=4;static readonly float[] zuReihe={0,.35f,.8f,1};static readonly float[] wade={.06f,.20f,.34f,.48f};
  public readonly Transform[] knoten;readonly int ns,nr;readonly V[] g,ra;readonly V ru;readonly V[] kugel;readonly float[] rad;readonly Q[] rest;readonly V[] ruheBein=new V[2];
  readonly V[] x,o,c,ta;readonly float[] w,alt,rc,zug,quer;readonly bool[] drin;bool lief;
  static V F3(float[] f,int i)=>new V(f[i*3],f[i*3+1],f[i*3+2]);
  public Rockfall(Fuehrung f,Transform figur){
   ns=f.saeulen;nr=f.gitter.Length/3/ns;ru=F3(f.ruhe,0);g=new V[ns*nr];for(int i=0;i<g.Length;i++)g[i]=F3(f.gitter,i)-ru;
   ra=new V[ns];for(int k=0;k<ns;k++)ra[k]=new V(g[k].x,0,g[k].z-EZ).normalized;
   for(int b=0;b<2;b++)ruheBein[b]=F3(f.ruhe,Array.IndexOf(f.knochen,b==0?"thigh_r":"thigh_l"))-ru;
   int m=f.ballen.Length/4;kugel=new V[m];rad=new float[m];for(int i=0;i<m;i++){kugel[i]=new V(f.ballen[i*4],f.ballen[i*4+1],f.ballen[i*4+2]);rad[i]=f.ballen[i*4+3]+f.luft+Zugabe;}
   x=new V[ns*nr];o=new V[ns];ta=new V[ns];zug=new float[ns];quer=new float[ns];c=new V[m*2+W*2];rc=new float[c.Length];for(int i=0;i<c.Length;i++)rc[i]=i<m*2?rad[i%m]:WADE+f.luft+Zugabe;w=new float[ns];alt=new float[ns*(nr-1)];drin=new bool[ns];rest=new Q[ns*nr];
   for(int i=1;i<nr;i++)for(int k=0;k<ns;k++)rest[i*ns+k]=Q.Inverse(Rahmen(Richtung(g,i,k),ra[k]));
   knoten=new Transform[g.Length];for(int i=0;i<g.Length;i++){knoten[i]=new GameObject("Rock "+i/ns+" "+i%ns).transform;knoten[i].SetParent(figur,false);}
  }
  public static Matrix4x4[] Bindelage(Fuehrung f){var b=new Matrix4x4[f.gitter.Length/3];for(int i=0;i<b.Length;i++)b[i]=Matrix4x4.Translate(-F3(f.gitter,i));return b;}
  // Gewichte aus der Lage in der Ruhe: Winkel und Höhe, je Ecke vier Knoten
  public static BoneWeight[] Gewichte(V[] p,Fuehrung f){
   int ns=f.saeulen,nr=f.gitter.Length/3/ns;V ru=F3(f.ruhe,0);var g=new V[ns*nr];for(int i=0;i<g.Length;i++)g[i]=F3(f.gitter,i)-ru;
   var bw=new BoneWeight[p.Length];float y0=g[0].y,y1=g[(nr-1)*ns].y;
   for(int i=0;i<p.Length;i++){V q=p[i]-ru;float a=Repeat(Atan2(q.z-EZ,q.x)/(2*PI)*ns,ns),h=Clamp((y0-q.y)/(y0-y1)*(nr-1),0,nr-1.0001f),an=Anker(p[i],f.anker);if(an>0){int kn=(int)f.anker[0];a+=(kn%ns-a)*an;h=Min(h+(kn/ns-h)*an,nr-1.0001f);}int j=FloorToInt(a)%ns,j2=(j+1)%ns;float u=a-Floor(a);int z=(int)h;float e=h-z;
    bw[i]=new BoneWeight{boneIndex0=z*ns+j,weight0=(1-e)*(1-u),boneIndex1=z*ns+j2,weight1=(1-e)*u,boneIndex2=(z+1)*ns+j,weight2=e*(1-u),boneIndex3=(z+1)*ns+j2,weight3=e*u};}
   return bw;
  }
  // Metall auf dem Stoff (Glocke am Latz): die Lage im Gitter rückt dort auf einen Knoten, das Stück bleibt starr; ringsum läuft es stetig aus. anker: Knoten, Mitte x und y, halbe Breite, halbe Höhe, Auslauf.
  static float Anker(V p,float[] a){if(a==null||a.Length!=6||p.z<=EZ)return 0;float t=Clamp01(new Vector2(Max(Abs(p.x-a[1])-a[3],0),Max(Abs(p.y-a[2])-a[4],0)).magnitude/a[5]);return 1-t*t*(3-2*t);}
  V Richtung(V[] a,int i,int k){int m=Min(i,nr-2);return (a[i*ns+k]-a[(i-1)*ns+k]).normalized+(a[(m+1)*ns+k]-a[m*ns+k]).normalized;}
  static Q Rahmen(V d,V a){d.Normalize();V t=V.Cross(d,a).normalized;return Q.LookRotation(V.Cross(t,d),d);}
  public void Stelle(Func<string,Gelenk> hole,float dt){
   var b=hole("pelvis");Q q=b.dreh;int m=kugel.Length;
   for(int s=0;s<2;s++){var j=hole(s==0?"thigh_r":"thigh_l");for(int i=0;i<m;i++){V z=kugel[i];if(s>0)z.x=-z.x;c[s*m+i]=j.ort+j.dreh*(z-ruheBein[s]);}}
   // Waden und Weg des Knies im Raum des Beckens, gemessen an der Ruhe
   V knR=V.zero,knL=V.zero;for(int s=0;s<2;s++){var a=hole(s==0?"calf_r":"calf_l");var z=hole(s==0?"foot_r":"foot_l");for(int i=0;i<W;i++)c[m*2+s*W+i]=V.LerpUnclamped(a.ort,z.ort,wade[i]);V d=Q.Inverse(q)*(a.ort-b.ort)-(a.ruhe-b.ruhe);if(s==0)knR=d;else knL=d;}
   V D=(q*V.down*.25f+V.down*.75f).normalized;
   for(int k=0;k<ns;k++){V z=q*ra[k];o[k]=(z-D*V.Dot(z,D)).normalized;x[k]=b.ort+q*g[k];
    // Zug: der Stoff folgt dem Knie seiner Seite, statt im Ruhewinkel stehen zu bleiben
    float se=Clamp01(ra[k].x+.5f);se=se*se*(3-2*se);V u=(knR*se+knL*(1-se))/.55f;float zr=u.x*ra[k].x+u.z*ra[k].z;zug[k]=zr<0?Max(zr*1.3f,-.60f):Min(zr*.35f,.30f);quer[k]=Clamp((u.z*ra[k].x-u.x*ra[k].z)*.45f,-.30f,.30f);
    V t=V.Cross(D,o[k]);ta[k]=V.Dot(t,q*new V(-ra[k].z,0,ra[k].x))<0?-t:t;}
   for(int i=0;i<nr-1;i++){float zi=zuReihe[Min(i,3)];
    for(int k=0;k<ns;k++){V e=g[(i+1)*ns+k]-g[i*ns+k];w[k]=Atan2(V.Dot(e,ra[k]),-e.y);if(i>0)w[k]=Max(Max(w[k]+zug[k]*zi,-.35f),alt[(i-1)*ns+k]-.80f);
     float l=e.magnitude;for(int n=0;n<60;n++){V d=(D*Cos(w[k])+o[k]*Sin(w[k])+ta[k]*(quer[k]*zi)).normalized;if(w[k]>=1.75f||!Trifft(x[i*ns+k]+d*(l*.5f),.97f)&&!Trifft(x[i*ns+k]+d*l,1))break;w[k]+=.035f;}}
    for(int n=0;n<N;n++){float erst=w[0],vor=w[ns-1];for(int k=0;k<ns;k++){float hier=w[k],nach=k<ns-1?w[k+1]:erst;w[k]=Max(hier,(vor+nach)/2-.03f);vor=hier;}}
    for(int k=0;k<ns;k++){int z=i*ns+k;float t=w[k];if(lief&&dt>0)t=Lerp(alt[z],t,1-Exp(-dt/(t>alt[z]?.03f:.14f)));alt[z]=t; // Stoff weicht dem Bein schnell und fällt träge zurück
     x[z+ns]=x[z]+(D*Cos(t)+o[k]*Sin(t)+ta[k]*(quer[k]*zi)).normalized*(g[z+ns]-g[z]).magnitude;}
   }
   lief=true;
   for(int i=0;i<nr;i++)for(int k=0;k<ns;k++){int z=i*ns+k;knoten[z].localPosition=x[z];knoten[z].localRotation=i==0?q:Rahmen(Richtung(x,i,k),o[k])*rest[z];}
  }
  bool Trifft(V p,float k){for(int i=0;i<c.Length;i++){float r=rc[i]*k;if((p-c[i]).sqrMagnitude<r*r)return true;}return false;}
 }
 // Reiserock unter der Rüstung anlegen: einmal beim Anziehen auf eine Kopie des Kleidnetzes in der Ruhelage anwenden, beim Ablegen das alte Netz zurück.
 // p: Ecken im Raum der Figur; becken: Ruheort des Beckens; enge: aus dem Kopf des Gewands. Der Stoff bleibt da, er steht nur nicht mehr unter dem Rüstrock ab.
 public static void Anlegen(V[] p,V becken,float[] enge){
  const int A=36;const float EZ=.015f,Y0=-.42f;int H=enge.Length/A;
  float R(float y,float a){float h=Clamp((y-Y0)/.02f,0,H-1.001f),u=Repeat(a/(2*PI)*A,A);int i=(int)h,j=FloorToInt(u)%A,k=(j+1)%A;float f=h-i,g=u-Floor(u);return Lerp(Lerp(enge[i*A+j],enge[i*A+k],g),Lerp(enge[i*A+A+j],enge[i*A+A+k],g),f);}
  for(int n=0;n<p.Length;n++){V q=p[n]-becken;q.z-=EZ;if(q.y>=.10f||q.y<=-.44f)continue;float r=Sqrt(q.x*q.x+q.z*q.z);if(r>=.42f)continue;float a=Atan2(q.z,q.x),d=Clamp01((r-R(q.y,a)+.010f)/.03f),y=q.y<0?q.y*(1-.22f*d):q.y,g=R(y,a)-.010f,u=r-g;if(u<=0)continue;
   float k=(g+.010f*(1-Exp(-u/.05f)))/Max(r,1e-6f);p[n]=becken+new V(q.x*k,y,q.z*k+EZ);}
 }
 static float Weich(float a,float b,float x){x=Clamp01((x-a)/(b-a));return x*x*(3-2*x);}
 static Q Um(V achse,float rad)=>Q.AngleAxis(rad*Rad2Deg,achse);
 // Lage eines Teils ("rumpf", "wade_r" ...); nur starre Teile, für art "haut" siehe Haut in diesem Bild
 public static void Lage(string teil,Func<string,Gelenk> hole,out V x,out Q q){
  float seite=teil.EndsWith("_l")?-1:1;string e=seite>0?"_r":"_l",art=teil.EndsWith("_r")||teil.EndsWith("_l")?teil.Substring(0,teil.Length-2):teil;
  string von=art=="rumpf"||art=="ruecken"?"spine_03":art=="taille"?"spine_02":art=="becken"?"pelvis":art=="unterarm"?"lowerarm"+e:art=="wade"?"calf"+e:"foot"+e;
  string bis=art=="unterarm"?"hand"+e:art=="wade"?"foot"+e:null;
  var g=hole(von);x=g.ort;q=g.dreh;if(bis==null)return;
  var z=hole(bis);V y=(g.ruhe-z.ruhe).normalized;q*=Q.LookRotation(V.Cross(V.Cross(y,V.forward).normalized,y),y);
 }
 // Linke Hand an den Griffpunkt "zweithand" des Hammers. a,e,h: Schulter, Ellbogen, Handgelenk; ziel: Handgelenk, wenn die Hand am Griff liegt. Liefert Drehungen, die links auf Ober- und Unterarm kommen.
 public static void Zweithand(V a,V e,V h,V ziel,out Q ober,out Q unter){
  float l1=(e-a).magnitude,l2=(h-e).magnitude;V d=ziel-a;float l=Min(d.magnitude,(l1+l2)*.995f);d.Normalize();float x=(l1*l1-l2*l2+l*l)/(2*l);V p=e-a+V.down*.05f;p=(p-d*V.Dot(p,d)).normalized;
  V el=a+d*x+p*Sqrt(Max(l1*l1-x*x,0)),hh=a+d*l;ober=Q.FromToRotation(e-a,el-a);unter=Q.FromToRotation(ober*(h-e),hh-el)*ober;
 }
 // Oberarme mit Schulterstücken etwas vom Körper weg: 12 Grad, im Schlag 6. Vor dem Setzen von Unterarm und Hand auf den Oberarm anwenden.
 public static Q Spreizung(Q brust,bool rechts,bool schlag)=>Um(brust*V.forward,(schlag?6:12)*Deg2Rad*(rechts?1:-1));
 // Waffe außerhalb des Schlags nach außen kippen; linksmultipliziert auf die Drehung im Griff.
 public static Q Haltung(Q becken,bool rechts,float neigung,float gier){float v=rechts?1:-1;return Um(becken*V.up,gier*Deg2Rad*v)*Um(becken*V.forward,neigung*Deg2Rad*v);}
 // Waffe auf der Ablage des Rückenhalters: Lage des Halters (Teil "ruecken"), Punkt "ablage_hammer" oder "ablage_glocke"
 public static void Ablage(Griff g,V hx,Q hq,out V x,out Q q){V y=F(g.achse),r=F(g.quer);x=hx+hq*F(g.ort);q=hq*Q.LookRotation(V.Cross(r,y),y);}
 static V F(float[] w)=>new V(w[0],w[1],w[2]);
 // HDRP-Mask-Map aus "werk" (R Verdeckung, G Rauheit, B Metall, A Glut): R Metall, G Verdeckung, B 1, A Glätte. Nur im Editor beim Import nötig, die laufende Darstellung liest "werk" direkt.
 public static Color32 Maske(Color32 w)=>new Color32(w.b,w.r,255,(byte)(255-w.g));
}
}
