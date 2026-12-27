using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// O117: Wie stark jeder Muskel gerade vortritt, 0..1, aus Gelenkwinkel, Schwung und Last. Kennt kein Netz:
// Wer Formen mit diesen Namen hat, bekommt sie über Binde/Setze; ohne solche Formen kostet es nichts.
//   Form auf 0   = Bindelage (Arm fast gestreckt, Bein gestreckt, ohne Kraft)
//   Form auf 100 = Gelenk voll gebeugt (Ellbogen 130 Grad, Knie 110, Arm 110 gehoben, Fuß 35 gestreckt) unter voller Last
// Vorrang hat der Winkel: Er allein bringt höchstens gut die Hälfte, den Rest bringt die Kraft.
public sealed class Muskelspiel {
 public static readonly string[] Namen={"Bizeps_L","Bizeps_R","Trizeps_L","Trizeps_R","Unterarm_L","Unterarm_R","Schulter_L","Schulter_R","Oberschenkel_L","Oberschenkel_R","Beinbeuger_L","Beinbeuger_R","Wade_L","Wade_R","Brust","Ruecken","Bauch","Nacken"};
 public readonly float[] wert=new float[18];readonly float[] soll=new float[18];
 readonly List<(SkinnedMeshRenderer r,int form,int m)> formen=new List<(SkinnedMeshRenderer,int,int)>();public int Formen=>formen.Count;
 readonly int[] g=new int[14];readonly float[] beugAlt=new float[4];Skelett von;bool erst=true;
 // Netze anmelden. Doppelte Namen in mehreren Kleidungsstücken laufen alle mit, der Ärmel also mit dem Arm.
 public void Binde(SkinnedMeshRenderer r){var z=r.sharedMesh;for(int i=0;i<z.blendShapeCount;i++){string n=z.GetBlendShapeName(i);int p=n.LastIndexOf('.');if(p>=0)n=n.Substring(p+1);int m=Array.IndexOf(Namen,n);if(m>=0)formen.Add((r,i,m));}}
 public void Setze(){foreach(var (r,f,m) in formen)if(r)r.SetBlendShapeWeight(f,100*wert[m]);}
 // Im Spiel diesen Weg nehmen: Ab MuskelNah laufen die Formen weich aus, ab MuskelFern steht alles still und kostet nur den Abstandsvergleich.
 public const float MuskelNah=9,MuskelFern=13;bool ruht;public static long Ticks;public static int Aufrufe;
 public void Fuehre(Skelett s,float dt){
  if(formen.Count==0)return;var k=Leben.Kamera;float d=k?(s.pivot.position-k.transform.position).magnitude*Tan(k.fieldOfView*.5f*Deg2Rad)*1.732f:0,nah=1-Clamp01((d-MuskelNah)/(MuskelFern-MuskelNah));
  if(nah<=0){if(!ruht){ruht=true;foreach(var (r,f,m) in formen)if(r)r.SetBlendShapeWeight(f,0);}return;}
  long a=System.Diagnostics.Stopwatch.GetTimestamp();if(ruht){ruht=false;erst=true;}Tick(s,dt);foreach(var (r,f,m) in formen)if(r)r.SetBlendShapeWeight(f,100*nah*wert[m]);
  Ticks+=System.Diagnostics.Stopwatch.GetTimestamp()-a;Aufrufe++;
 }
 public static string Kosten=>Aufrufe==0?"Muskeln: keine Formen":$"Muskeln {Ticks*1000.0/System.Diagnostics.Stopwatch.Frequency/Aufrufe:F4} ms je Aufruf, {Aufrufe} Aufrufe";
 void Gelenke(Skelett s){von=s;erst=true;var n=s.mass.nr;for(int h=0;h<2;h++){string e=h==0?"_l":"_r";int o=h*6;g[o]=n["upperarm"+e];g[o+1]=n["lowerarm"+e];g[o+2]=n["hand"+e];g[o+3]=n["thigh"+e];g[o+4]=n["calf"+e];g[o+5]=n["foot"+e];}g[12]=n["ball_l"];g[13]=n["ball_r"];}
 // Nach der fertigen Haltung rufen. last 0..1 trägt oder schiebt die Person etwas, sonst reicht die Regung des Skeletts.
 public void Tick(Skelett s,float dt,float last=0){
  if(von!=s)Gelenke(s);var P=s.stelle;var l=s.leben;if(l!=null)last=Max(last,Max(l.last,Max(l.Muehe,l.Stoss)));float spann=.12f*(l?.Bang??0);last=Clamp01(last);dt=Max(dt,.0001f);
  float druck=0,zug=0;float tiefer=Min(P[g[5]].y,P[g[11]].y);
  for(int h=0;h<2;h++){
   int o=h*6;Vector3 oa=P[g[o+1]]-P[g[o]],ua=P[g[o+2]]-P[g[o+1]],os=P[g[o+4]]-P[g[o+3]],us=P[g[o+5]]-P[g[o+4]],fu=P[g[12+h]]-P[g[o+5]];
   float ell=Vector3.Angle(oa,ua),knie=Vector3.Angle(os,us),heben=Vector3.Angle(oa,Vector3.down);
   // Schwung: Strecken spannt den Trizeps, Beugen den Bizeps (Grad je Sekunde).
   float schwung=erst?0:Clamp((ell-beugAlt[h])/dt/420,-1,1);beugAlt[h]=ell;
   float hebel=new Vector2(ua.x,ua.z).magnitude/Max(.01f,ua.magnitude);                     // waagerechter Unterarm trägt schwerer
   float arm=Clamp01(last*(.45f+.55f*hebel)+spann);
   soll[h]=Clamp01(ell/130)*(.45f+.55f*arm)+.22f*arm+.30f*Max(0,schwung);
   soll[2+h]=.55f*Clamp01(1-ell/110)*arm+.45f*Max(0,-schwung)+.12f*Clamp01(heben/110);
   soll[4+h]=.12f+.75f*last+.35f*Abs(schwung)+spann;
   soll[6+h]=Clamp01(heben/110)*(.55f+.45f*arm)+.25f*arm;
   float traegt=1-Clamp01((P[g[o+5]].y-tiefer)/.09f),streck=erst?0:Clamp((beugAlt[2+h]-knie)/dt/380,-1,1);beugAlt[2+h]=knie;
   soll[8+h]=Clamp01(knie/110)*(.35f+.65f*traegt)+.30f*traegt*Max(0,streck)+.22f*traegt*last;
   soll[10+h]=Clamp01(knie/110)*(.75f-.35f*traegt)+.25f*Max(0,-streck);
   float fuss=Vector3.Angle(us,fu);                                                         // 90 flach, größer = Ferse hoch
   soll[12+h]=Clamp01((fuss-62)/50)*(.35f+.65f*traegt)+.18f*traegt*last;
   if(oa.y+ua.y>-.35f*(oa.magnitude+ua.magnitude)){druck+=.5f*arm*(1-ell/180);zug+=.5f*arm*(ell/130);}else zug+=.3f*arm;
  }
  float atem=l?.Atem??0;soll[14]=druck+.10f*atem;soll[15]=.25f*last+zug;soll[16]=.55f*last+.35f*(l?.Stoss??0)+spann;soll[17]=.45f*last+2*spann;
  // Anspannen geht schnell, Loslassen langsamer.
  for(int i=0;i<18;i++){float z=Clamp01(soll[i]);wert[i]=erst?z:Lerp(wert[i],z,1-Exp(-dt*(z>wert[i]?14:5.5f)));}erst=false;
 }
}
}
