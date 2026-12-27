using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Eigenes Holz für die Wegtafeln: Pfeilbretter und Pfosten als eigene Meshes,
// eigene Kammer-Materialien. Der Eigentümer ergänzt den Pfostenkollider.
public static class WegtafelHolz {
 public const float BrettLaenge=2.05f,BrettHoehe=.64f,BrettStaerke=.075f,KopfLaenge=.44f,KopfHoehe=.39f;
 public const float TextMitte=-.22f,TextBreite=1.36f,TextHoehe=.50f;
 // Beide Bildseiten tragen dieselbe Aufschrift: Größe der Abwicklung und Schriftfeld darin, Anteile von links unten.
 public static Vector2 Flaeche=>new Vector2(BrettLaenge,2*KopfHoehe);
 public static Rect Schriftfeld=>new Rect(.5f+(TextMitte-TextBreite*.5f)/BrettLaenge,.5f-TextHoehe*.25f/KopfHoehe,TextBreite/BrettLaenge,TextHoehe*.5f/KopfHoehe);
 public const float PfostenUnten=-.45f,PfostenOben=3.10f,PfostenSpitze=3.20f;
 public static Material Stoff(string name,Shader shader,Vector4 dye,float rau){
  var m=new Material(shader){name=name};
  Color c=new Color(dye.x,dye.y,dye.z,dye.w);
  m.SetVector("_Dye",QualitySettings.activeColorSpace==ColorSpace.Linear?c.linear:c);
  return m;
 }
 static void Punkt(List<Vector3> v,List<Vector3> n,List<Color32> c,List<Vector2> uv,Vector3 pos,Vector3 nor,float grau,float u,float w){
  v.Add(pos);n.Add(nor);byte b=(byte)Mathf.Clamp(Mathf.RoundToInt(grau*255f),0,255);c.Add(new Color32(b,b,b,255));uv.Add(new Vector2(u,w));
 }
 static float Korn(float x,float y)=>Mathf.Clamp(.94f+.04f*Mathf.Sin(x*11.3f+y*19.1f),.78f,1f);
 // Pfeilbrett in der lokalen XY-Ebene, Spitze nach +X, Dicke in Z.
 public static Mesh Pfeil(){
  var v=new List<Vector3>(64);var n=new List<Vector3>(64);var c=new List<Color32>(64);var uv=new List<Vector2>(64);var tri=new List<int>(96);
  float x0=-BrettLaenge*.5f,x2=BrettLaenge*.5f,x1=x2-KopfLaenge;
  float y0=-BrettHoehe*.5f,y1=-y0,yk=-KopfHoehe,yh=KopfHoehe,z=BrettStaerke*.5f;
  Vector2[] p={new Vector2(x0,y1),new Vector2(x1,y1),new Vector2(x1,yh),new Vector2(x2,0f),new Vector2(x1,yk),new Vector2(x1,y0),new Vector2(x0,y0)};
  float U(float x)=>(x-x0)/BrettLaenge;
  float W(float y)=>(y+KopfHoehe)/(2f*KopfHoehe);
  int s=v.Count;
  for(int i=0;i<p.Length;i++)Punkt(v,n,c,uv,new Vector3(p[i].x,p[i].y,-z),new Vector3(0f,0f,-1f),Korn(p[i].x,p[i].y),U(p[i].x),W(p[i].y));
  for(int i=1;i<p.Length-1;i++){tri.Add(s);tri.Add(s+i);tri.Add(s+i+1);}
  s=v.Count;
  for(int i=0;i<p.Length;i++)Punkt(v,n,c,uv,new Vector3(p[i].x,p[i].y,z),new Vector3(0f,0f,1f),Korn(p[i].x+.07f,p[i].y+.11f),1f-U(p[i].x)+2f*TextMitte/BrettLaenge,W(p[i].y));
  for(int i=1;i<p.Length-1;i++){tri.Add(s);tri.Add(s+i+1);tri.Add(s+i);}
  for(int i=0;i<p.Length;i++){
   Vector2 a=p[i],b=p[(i+1)%p.Length],d=b-a;float len=d.magnitude;if(len<.0001f)continue;
   Vector2 nn=new Vector2(-d.y,d.x)/len;var n3=new Vector3(nn.x,nn.y,0f);
   s=v.Count;
   Punkt(v,n,c,uv,new Vector3(a.x,a.y,-z),n3,.78f,U(a.x),W(a.y));
   Punkt(v,n,c,uv,new Vector3(b.x,b.y,-z),n3,.78f,U(b.x),W(b.y));
   Punkt(v,n,c,uv,new Vector3(b.x,b.y,z),n3,.78f,U(b.x),W(b.y));
   Punkt(v,n,c,uv,new Vector3(a.x,a.y,z),n3,.78f,U(a.x),W(a.y));
   tri.Add(s);tri.Add(s+1);tri.Add(s+2);tri.Add(s);tri.Add(s+2);tri.Add(s+3);
  }
  var m=new Mesh{name="Wegtafel · Pfeilbrett"};
  m.vertices=v.ToArray();m.normals=n.ToArray();m.colors32=c.ToArray();m.uv=uv.ToArray();m.triangles=tri.ToArray();m.RecalculateBounds();
  return m;
 }
 // Achteckiger, leicht verjüngter Pfosten mit flacher Spitze; unten in den Boden eingelassen.
 public static Mesh Pfosten(){
  const int seiten=8;var v=new List<Vector3>(96);var n=new List<Vector3>(96);var c=new List<Color32>(96);var uv=new List<Vector2>(96);var tri=new List<int>(96);
  float rb=.105f,rt=.084f;
  for(int i=0;i<seiten;i++){
   float aa=i*Mathf.PI*2f/seiten,ab=(i+1)*Mathf.PI*2f/seiten;
   float ca=Mathf.Cos(aa),sa=Mathf.Sin(aa),cb=Mathf.Cos(ab),sb=Mathf.Sin(ab);
   Vector3 a0=new Vector3(ca*rb,PfostenUnten,sa*rb),b0=new Vector3(cb*rb,PfostenUnten,sb*rb);
   Vector3 b1=new Vector3(cb*rt,PfostenOben,sb*rt),a1=new Vector3(ca*rt,PfostenOben,sa*rt);
   Vector3 na=new Vector3(ca,0f,sa),nb=new Vector3(cb,0f,sb);
   float grau=i%2==0?.93f:.85f;int s=v.Count;float ua=i/(float)seiten,ub=(i+1)/(float)seiten;
   Punkt(v,n,c,uv,a0,na,grau,ua,0f);
   Punkt(v,n,c,uv,b0,nb,grau,ub,0f);
   Punkt(v,n,c,uv,b1,nb,grau+.03f,ub,1f);
   Punkt(v,n,c,uv,a1,na,grau+.03f,ua,1f);
   tri.Add(s);tri.Add(s+1);tri.Add(s+2);tri.Add(s);tri.Add(s+2);tri.Add(s+3);
  }
  for(int i=0;i<seiten;i++){
   float aa=i*Mathf.PI*2f/seiten,ab=(i+1)*Mathf.PI*2f/seiten;
   float ca=Mathf.Cos(aa),sa=Mathf.Sin(aa),cb=Mathf.Cos(ab),sb=Mathf.Sin(ab);
   Vector3 oa=new Vector3(ca*rt,PfostenOben,sa*rt),ob=new Vector3(cb*rt,PfostenOben,sb*rt),sp=new Vector3(0f,PfostenSpitze,0f);
   Vector3 nor=new Vector3((ca+cb)*.34f,1f,(sa+sb)*.34f).normalized;int s=v.Count;
   Punkt(v,n,c,uv,oa,nor,.9f,0f,1f);Punkt(v,n,c,uv,ob,nor,.9f,1f,1f);Punkt(v,n,c,uv,sp,nor,.94f,.5f,1.05f);
   tri.Add(s);tri.Add(s+1);tri.Add(s+2);
  }
  var m=new Mesh{name="Wegtafel · Pfosten"};
  m.vertices=v.ToArray();m.normals=n.ToArray();m.colors32=c.ToArray();m.uv=uv.ToArray();m.triangles=tri.ToArray();m.RecalculateBounds();
  return m;
 }
}
}
