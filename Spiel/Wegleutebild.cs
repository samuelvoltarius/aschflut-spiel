using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Einzelne Hölzer und Steine als ein Netz: Bohlen mit gebrochenen Kanten, Rundhölzer mit Stirnholz, Feldsteine.
public sealed class Holzbau {
 readonly List<Vector3> v=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int>[] tri={new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>()};readonly System.Random r;
 public Holzbau(int saat){r=new System.Random(saat);}
 public float Zufall(float a,float b)=>Mathf.Lerp(a,b,(float)r.NextDouble());
 void Viereck(int k,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector2 ua,Vector2 ub,Vector2 uc,Vector2 ud,Vector3 aus){
  int i=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);uv.Add(ua);uv.Add(ub);uv.Add(uc);uv.Add(ud);
  if(Vector3.Dot(Vector3.Cross(b-a,c-a)+Vector3.Cross(c-a,d-a),aus)>=0)tri[k].AddRange(new[]{i,i+1,i+2,i,i+2,i+3});else tri[k].AddRange(new[]{i,i+2,i+1,i,i+3,i+2});}
 public void Bohle(Vector3 a,Vector3 b,float breit,float hoch,Vector3 oben,int stoff=0,int stirn=1){
  var d=(b-a).normalized;var q=Vector3.Cross(oben,d).normalized;var p=Vector3.Cross(d,q);float x=breit*.5f,y=hoch*.5f,f=Mathf.Min(x,y)*.35f,l=(b-a).magnitude,u0=Zufall(0,9),v0=Zufall(0,9);
  var pr=new[]{new Vector2(-x+f,-y),new Vector2(x-f,-y),new Vector2(x,-y+f),new Vector2(x,y-f),new Vector2(x-f,y),new Vector2(-x+f,y),new Vector2(-x,y-f),new Vector2(-x,-y+f)};
  for(int i=0;i<8;i++){var s=pr[i];var t=pr[(i+1)%8];var e=q*s.x+p*s.y;var g=q*t.x+p*t.y;float w=i*.07f+v0;Viereck(stoff,a+e,a+g,b+g,b+e,new Vector2(u0,w),new Vector2(u0,w+.07f),new Vector2(u0+l,w+.07f),new Vector2(u0+l,w),e+g);}
  foreach(var (o,n) in new[]{(a,-d),(b,d)}){int m=v.Count;foreach(var s in pr){v.Add(o+q*s.x+p*s.y);uv.Add(s);}for(int i=1;i<7;i++)Dreieck(stirn,m,m+i,m+i+1,n);}
 }
 void Dreieck(int k,int a,int b,int c,Vector3 aus){if(Vector3.Dot(Vector3.Cross(v[b]-v[a],v[c]-v[a]),aus)>=0)tri[k].AddRange(new[]{a,b,c});else tri[k].AddRange(new[]{a,c,b});}
 public void Rundholz(Vector3 a,Vector3 b,float ra,float rb,int stoff=2){
  const int n=10,l=4;var d=(b-a).normalized;var q=Vector3.Cross(Mathf.Abs(d.y)>.9f?Vector3.right:Vector3.up,d).normalized;var p=Vector3.Cross(d,q);float lang=(b-a).magnitude,u0=Zufall(0,9),biege=Zufall(-.012f,.012f)*lang;int m=v.Count;
  for(int j=0;j<=l;j++){float t=j/(float)l;var o=Vector3.Lerp(a,b,t)+q*(biege*Mathf.Sin(t*Mathf.PI));for(int i=0;i<=n;i++){float w=(i%n)*2*Mathf.PI/n,rr=Mathf.Lerp(ra,rb,t)*(1+.06f*Mathf.Sin(w*3+u0+t*2));v.Add(o+(q*Mathf.Cos(w)+p*Mathf.Sin(w))*rr);uv.Add(new Vector2(u0+t*lang,i*2*Mathf.PI/n*ra));}}
  for(int j=0;j<l;j++)for(int i=0;i<n;i++){int x=m+j*(n+1)+i,y=x+n+1;var aus=v[x]+v[x+1]-2*Vector3.Lerp(a,b,j/(float)l);Dreieck(stoff,x,x+1,y+1,aus);Dreieck(stoff,x,y+1,y,aus);}
  foreach(int j in new[]{0,l}){var o=j==0?a:b;int c=v.Count;for(int i=0;i<n;i++){var e=v[m+j*(n+1)+i];v.Add(e);uv.Add(new Vector2(Vector3.Dot(e-o,q),Vector3.Dot(e-o,p)));}for(int i=1;i<n-1;i++)Dreieck(1,c,c+i,c+i+1,j==0?-d:d);}
 }
 public void Stein(Vector3 o,float gross){
  int m=v.Count;const int n=8,l=5;float s=Zufall(0,50),dreh=Zufall(0,6);var mass=new Vector3(Zufall(.8f,1.25f),Zufall(.55f,.8f),Zufall(.8f,1.2f))*gross;var rot=Quaternion.Euler(Zufall(-12,12),dreh*57,Zufall(-12,12));
  for(int j=0;j<=l;j++)for(int i=0;i<=n;i++){float a=j*Mathf.PI/l,w=(i%n)*2*Mathf.PI/n;var e=new Vector3(Mathf.Sin(a)*Mathf.Cos(w),Mathf.Cos(a),Mathf.Sin(a)*Mathf.Sin(w));float k=.82f+.36f*Mathf.PerlinNoise(s+e.x*1.3f+e.y,s+e.z*1.3f-e.y);v.Add(o+rot*Vector3.Scale(e*k,mass));uv.Add(new Vector2(i*.12f,j*.12f)*gross*4);}
  for(int j=0;j<l;j++)for(int i=0;i<n;i++){int x=m+j*(n+1)+i,y=x+n+1;var aus=v[x]+v[x+1]+v[y]+v[y+1]-4*o;if(j>0)Dreieck(3,x,x+1,y+1,aus);if(j<l-1)Dreieck(3,x,y+1,y,aus);}
 }
 public void Flaeche(int stoff,int spalten,int reihen,Func<float,float,Vector3> ort){
  int m=v.Count;for(int j=0;j<=reihen;j++)for(int i=0;i<=spalten;i++){var o=ort(i/(float)spalten,j/(float)reihen);v.Add(o);uv.Add(new Vector2(o.x,o.z));}
  for(int j=0;j<reihen;j++)for(int i=0;i<spalten;i++){int x=m+j*(spalten+1)+i,y=x+spalten+1;Dreieck(stoff,x,x+1,y+1,Vector3.up);Dreieck(stoff,x,y+1,y,Vector3.up);}
 }
 public Mesh Netz(string name){var m=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};m.SetVertices(v);m.SetUVs(0,uv);m.subMeshCount=5;for(int i=0;i<5;i++)m.SetTriangles(tri[i],i);m.RecalculateNormals();m.RecalculateBounds();return m;}
}
// Zeigt Brücke und Knüppellagen genau so, wie sie im Stand der Wegleute stehen.
public sealed class Wegbauten:IDisposable {
 readonly Fahrt f;readonly GameObject root;readonly Material[] stoff;GameObject bruecke;string zustand="";readonly Dictionary<Wegflick,GameObject> flicken=new Dictionary<Wegflick,GameObject>();
 public Material Holz=>stoff[0];
 public Wegbauten(Fahrt fahrt,Transform eltern){f=fahrt;root=new GameObject("Wegbauten"){layer=28};root.transform.SetParent(eltern,false);
  stoff=new[]{Werkstattnetze.Stoff("Brückenbohle",new Color(.37f,.25f,.14f),0),Werkstattnetze.Stoff("Stirnholz",new Color(.50f,.36f,.21f),1),Werkstattnetze.Stoff("Rundholz",new Color(.25f,.165f,.09f),0),Werkstattnetze.Stoff("Feldstein",new Color(.33f,.32f,.29f),3),Werkstattnetze.Stoff("Erdböschung",new Color(.21f,.145f,.085f),3)};}
 GameObject Objekt(string name,Mesh m){var o=new GameObject(name){layer=28};o.transform.SetParent(root.transform,false);o.AddComponent<MeshFilter>().sharedMesh=m;o.AddComponent<MeshRenderer>().sharedMaterials=stoff;return o;}
 static void Weg(GameObject o){if(!o)return;Daten.Entferne(o.GetComponent<MeshFilter>().sharedMesh);Daten.Entferne(o);}
 public void Tick(){
  var d=f.Wegleute;var b=d.bruecke;int bohlen=b.stand==1?b.bohlen:0;string jetzt=b.stand+"|"+bohlen+"|"+b.gemessen+"|"+b.ax+"|"+b.az+(b.stand==2&&b.zustand<.6f?"|alt":"");
  if(jetzt!=zustand){zustand=jetzt;Weg(bruecke);bruecke=b.stand==0||!b.gemessen||b.stand==1&&bohlen==0?null:Objekt("Bohlenbrücke",Bruecke(b,bohlen));}
  if(bruecke)bruecke.SetActive((b.Mitte-f.p.ort).sqrMagnitude<14400);
  foreach(var q in d.flicken)if(!flicken.ContainsKey(q))flicken[q]=Objekt("Knüppellage",Flick(q));
  List<Wegflick> alt=null;foreach(var p in flicken){if(!d.flicken.Contains(p.Key))(alt??=new List<Wegflick>()).Add(p.Key);else p.Value.SetActive((p.Key.Ort-f.p.ort).sqrMagnitude<6400);}if(alt!=null)foreach(var q in alt){Weg(flicken[q]);flicken.Remove(q);}
 }
 Mesh Flick(Wegflick w){
  var h=new Holzbau(Mathf.RoundToInt(w.x*31+w.z*17));var vor=new Vector2(w.dx,w.dz);var quer=new Vector2(-vor.y,vor.x);
  for(float s=-1.9f;s<=1.9f;s+=.155f){float l=h.Zufall(1.15f,1.4f),r=h.Zufall(.055f,.075f),schraeg=h.Zufall(-.05f,.05f);var a=w.Ort+vor*(s+schraeg)-quer*l;var b=w.Ort+vor*(s-schraeg)+quer*l;var m=w.Ort+vor*s;var A=f.g.Szene(a,.015f);var B=f.g.Szene(b,.015f);float heb=Mathf.Max(0,f.g.Szene(m,.0f).y-(A.y+B.y)*.5f);h.Rundholz(A+Vector3.up*heb,B+Vector3.up*heb,r,r*.86f);}
  return h.Netz("Knüppellage");
 }
 Mesh Bruecke(Wegbruecke b,int fertig){
  var h=new Holzbau(4711+b.nr);float lang=Vector2.Distance(b.A,b.B);var vor=(b.B-b.A)/lang;var quer=new Vector2(vor.y,-vor.x);
  Vector3 P(float s,float v,float hoch){var q=b.A+vor*s+quer*v;return new Vector3(q.x,b.Deckhoehe(Mathf.Clamp01(s/lang))+hoch,-q.y);}
  // Drei tragende Stämme und Querhölzer auf dem Senkengrund.
  foreach(float v in new[]{-1.15f,0,1.15f})for(int i=0;i<3;i++)h.Rundholz(P(lang*i/3f+.05f,v+(i-1)*.03f,-.20f),P(lang*(i+1)/3f+.12f,v,-.20f),.125f,.115f);
  int n=Mathf.RoundToInt(lang/.235f);bool bau=b.stand==1,kaputt=b.stand==3;int bis=bau?n*fertig/12:n;
  for(int i=0;i<bis;i++){
   float s=(i+.5f)*lang/n,l=Wegbruecke.Halb+h.Zufall(-.05f,.03f),l2=Wegbruecke.Halb+h.Zufall(-.05f,.03f),dreh=h.Zufall(-.012f,.012f),breit=h.Zufall(.205f,.222f),hoch=h.Zufall(-.036f,-.028f);
   if(kaputt&&Mathf.Abs(i-n/2)<=1)continue;var a=P(s-dreh,-l,hoch);var e=P(s+dreh,l2,hoch);if(kaputt&&i==n/2+2)a+=Vector3.down*.17f;if(kaputt&&i==n/2-2)e=Vector3.Lerp(a,e,.46f);
   var oben=Vector3.Cross(P(s+.1f,0,0)-P(s-.1f,0,0),e-a);if(oben.y<0)oben=-oben;h.Bohle(a,e,breit,.058f,oben.normalized);
  }
  if(kaputt){h.Bohle(P(lang*.5f-.2f,-.9f,-.33f),P(lang*.5f+.25f,.5f,-.40f),.21f,.055f,Vector3.up);}
  if(!bau)for(int seite=-1;seite<=1;seite+=2)for(int i=0;i<3;i++){float von=.12f+(lang-.24f)*i/3f,zu=.12f+(lang-.24f)*(i+1)/3f-.05f;h.Rundholz(P(von,seite*(Wegbruecke.Halb-.09f),.055f),P(zu,seite*(Wegbruecke.Halb-.09f),.055f),.062f,.056f);}
  // Böschung aus Erde und Feldsteinen; dieselbe Fläche, auf der man auch geht.
  if(!bau)for(int seite=-1;seite<=1;seite+=2){
   Vector3 H(float u,float w){float s=lang*u,v=seite*Mathf.Lerp(Wegbruecke.Halb-.03f,Wegbruecke.Halb+Wegbruecke.Boeschung+.12f,w);var q=b.A+vor*s+quer*v;var o=f.g.Szene(q);o.y+=w<.05f?-.05f:w>.95f?-.06f:.012f;return o;}
   h.Flaeche(4,28,6,H);
   for(int i=0;i<70;i++){float u=h.Zufall(.03f,.97f),w=h.Zufall(.12f,.95f);var o=H(u,w);var grund=f.g.Szene(b.A+vor*lang*u);if(o.y<-99)continue;h.Stein(o+Vector3.down*.02f,h.Zufall(.07f,.17f));}
  }
  return h.Netz("Bohlenbrücke");
 }
 public void Dispose(){Weg(bruecke);foreach(var o in flicken.Values)Weg(o);flicken.Clear();Daten.Entferne(root);foreach(var m in stoff)Daten.Entferne(m);}
}
public partial class Ablauf {
 sealed class WegFigur{public Gestalt g;public Berufstracht tracht;public GameObject werkzeug;public float gewicht,gier;public bool bekannt;}
 Wegbauten wegbauten;Fahrt wegFahrt;Hain wegHain;int wegFrei=-1;readonly WegFigur[] wegFigur=new WegFigur[3];
 public readonly float[] WegGriffe=new float[3];
 void WegleuteBildEnde(){
  SchneiderBildEnde();SplitterlichtEnde();for(int i=0;i<wegFigur.Length;i++){var x=wegFigur[i];if(x==null)continue;x.tracht?.Dispose();if(x.g!=null){x.g.Zeige(false);x.g.Dispose();}WegWerkzeugWeg(x);wegFigur[i]=null;}
  wegbauten?.Dispose();wegbauten=null;wegFahrt=null;wegFrei=-1;}
 static void WegWerkzeugWeg(WegFigur x){if(!x.werkzeug)return;Daten.Entferne(x.werkzeug.GetComponent<MeshFilter>().sharedMesh);Daten.Entferne(x.werkzeug);x.werkzeug=null;}
 void WegleuteBild(float dt){
  var f=fahrt;if(f==null||!f.g.Bruch||bau==null){if(wegbauten!=null)WegleuteBildEnde();return;}
  if(wegbauten==null||wegFahrt!=f){WegleuteBildEnde();wegbauten=new Wegbauten(f,bau.ort);wegFahrt=f;}
  // Auf Brücke und Knüppellagen wächst nichts.
  var d=f.Wegleute;int marke=d.flicken.Count*2+(d.bruecke.stand>0?1:0);if(hain!=null&&(wegHain!=hain||wegFrei!=marke)){wegHain=hain;wegFrei=marke;if(d.bruecke.stand>0)for(int i=0;i<=4;i++)hain.ArbeitsplatzFreistellen(Vector2.Lerp(d.bruecke.A,d.bruecke.B,i/4f),2.5f);foreach(var q in d.flicken)hain.ArbeitsplatzFreistellen(q.Ort,1.9f);}
  wegbauten.Tick();WegFigurBild(0,Fahrt.WegmacherPerson,Berufstracht.Wegmacher,dt);WegFigurBild(1,Fahrt.BrueckenbauerPerson,Berufstracht.Brueckenbauer,dt);SchneiderBild(dt);SplitterlichtBild(dt);
 }
 void WegFigurBild(int i,string id,int beruf,float dt){
  var f=fahrt;var a=f.WegfachVon(id);var x=wegFigur[i];bool sicht=a!=null&&(a.Ort-f.p.ort).sqrMagnitude<2025;
  if(x==null){if(!sicht)return;x=wegFigur[i]=new WegFigur();x.g=GastImSpiel(3);x.g.ort.name=Fahrt.DorfName(id);x.tracht=Berufstracht.Versuche(x.g,beruf,i!=2);}
  bool erst=!x.g.ort.gameObject.activeSelf;x.g.Zeige(sicht);if(!sicht){if(x.werkzeug)x.werkzeug.SetActive(false);x.bekannt=false;return;}
  var p=f.DorfPersonVon(id);bool geht=f.DorfGeht(id,out var blick);bool schafft=p!=null&&p.stufe==2&&p.zweck==Dorfzweck.Richten&&f.StoerungOffen(p.partner)&&f.StoerungVon(p.partner).art!=Fahrt.StoerungGeleit;
  if(!f.DorfFuehrt(id)){blick=a.Arbeitsort-a.Ort;geht=blick.sqrMagnitude>.04f;if(!geht)blick=(f.p.ort-a.Ort).sqrMagnitude<20?f.p.ort-a.Ort:f.MarktPosition(0)-a.Ort;}else if(schafft)blick=f.StoerungOrt(f.StoerungVon(p.partner))-a.Ort;
  if(i==2){schafft=!geht&&f.SchneiderNaeht;if(schafft)blick=f.SchneiderTisch-a.Ort;}
  float ziel=-Fahrt.Winkel(blick)*Mathf.Rad2Deg;if(!x.bekannt)x.gier=ziel;else if(blick.sqrMagnitude>.0004f)x.gier=Mathf.MoveTowardsAngle(x.gier,ziel,260*dt);x.bekannt=true;
  x.g.ort.SetPositionAndRotation(f.g.Szene(a.Ort),Quaternion.Euler(0,x.gier,0));Gastwetter(x.g);x.g.Spiele(geht?"move":schafft?"idle":f.DorfFuehrt(id)?f.DorfPose(id):"idle",f.k.Bild,erst?1:dt);
  x.gewicht=Mathf.MoveTowards(x.gewicht,schafft?1:0,dt*3.5f);if(erst)x.gewicht=schafft?1:0;var rig=x.g.kopf?.hof?.r;bool pose=rig!=null&&schafft&&x.gewicht>.01f;
  if(pose){var soll=new Vector3(blick.x,0,-blick.y);var vorn=soll.sqrMagnitude>.0001f?Quaternion.Euler(0,Mathf.DeltaAngle(ziel,x.gier),0)*soll.normalized:x.g.ort.forward;WegPose(x,i,rig,vorn);rig.Anwenden();}else if(x.werkzeug)x.werkzeug.SetActive(false);
  x.tracht?.Nachpose(pose,false);
 }
 // Schaufeln und Zimmern: beide Hände greifen den Stiel dort, wo er wirklich ist.
 void WegPose(WegFigur x,int i,Skelett rig,Vector3 vorn){
  float w=Mathf.SmoothStep(0,1,x.gewicht),zeit=fahrt.k.Bild,gross=rig.pivot.lossyScale.y;var fuss=x.g.ort.position;var basis=Quaternion.LookRotation(vorn,Vector3.up);var z=new Berufszyklus();Quaternion q;Vector3 mitte;float griffL,griffR;
  if(i==2){SchneiderPose(x,rig,w,zeit);return;}
  if(!x.werkzeug)x.werkzeug=WegWerkzeug(i);
  if(i==0){ // stechen, heben, zur Seite werfen
   float u=Mathf.Repeat(zeit/2.3f,1);float stich=u<.3f?Mathf.SmoothStep(0,1,u/.3f):u<.45f?1:u<.7f?Mathf.SmoothStep(1,0,(u-.45f)/.25f):0;float wurf=u<.55f?0:u<.8f?Mathf.SmoothStep(0,1,(u-.55f)/.25f):Mathf.SmoothStep(1,0,(u-.8f)/.2f);
   q=basis*Quaternion.Euler(0,-52*wurf,0)*Quaternion.Euler(Mathf.Lerp(122,147,stich),0,0);mitte=fuss+basis*new Vector3(.06f-.05f*wurf,Mathf.Lerp(1.05f,.99f,stich),Mathf.Lerp(.25f,.27f,stich))*gross;griffL=.02f;griffR=-.34f;z.rumpfVor=Mathf.Lerp(12,27,stich);z.rumpfDreh=-22*wurf;
  }else{ // Bohle mit der Axt anpassen: heben, zuschlagen
   float u=Mathf.Repeat(zeit/1.45f,1),schlag=u<.58f?Mathf.SmoothStep(1,0,u/.58f):u<.74f?Mathf.Pow((u-.58f)/.16f,1.7f):1;
   q=basis*Quaternion.Euler(Mathf.Lerp(38,122,schlag),0,0)*Quaternion.Euler(0,-90,0);mitte=fuss+basis*new Vector3(.03f,Mathf.Lerp(1.20f,.95f,schlag),Mathf.Lerp(.27f,.31f,schlag))*gross;griffL=-.38f;griffR=-.20f;z.rumpfVor=Mathf.Lerp(8,26,schlag);
  }
  var t=x.werkzeug.transform;x.werkzeug.SetActive(true);t.rotation=q;t.position=mitte-q*new Vector3(0,(griffL+griffR)*.5f,0);var L=t.TransformPoint(new Vector3(0,griffL,0));var R=t.TransformPoint(new Vector3(0,griffR,0));
  Berufsgesten.Haltung(rig,L,R,z,w,true,true);WegGriffe[i]=Mathf.Max(w<.99f?0:WegGriffe[i],Berufsbild.Kontakt(rig,"_l",L,w),Berufsbild.Kontakt(rig,"_r",R,w));Berufsbild.Greife(rig,"_l",w,t);Berufsbild.Greife(rig,"_r",w,t);
 }
 GameObject WegWerkzeug(int i){
  var h=new Holzbau(11+i);
  if(i==0){h.Rundholz(new Vector3(0,-.42f,0),new Vector3(0,.58f,0),.0135f,.0145f,0);h.Rundholz(new Vector3(-.055f,-.42f,0),new Vector3(.055f,-.42f,0),.013f,.013f,0);h.Rundholz(new Vector3(0,.50f,0),new Vector3(0,.63f,0),.018f,.021f,3);h.Bohle(new Vector3(0,.60f,0),new Vector3(0,.85f,-.012f),.20f,.007f,Vector3.forward,3);h.Bohle(new Vector3(0,.84f,-.011f),new Vector3(0,.89f,-.016f),.13f,.006f,Vector3.forward,3);}
  else{h.Rundholz(new Vector3(0,-.46f,0),new Vector3(0,.33f,0),.0140f,.0135f,0);h.Bohle(new Vector3(-.055f,.27f,0),new Vector3(.05f,.27f,0),.058f,.040f,Vector3.forward,3);h.Bohle(new Vector3(.045f,.268f,0),new Vector3(.135f,.262f,0),.10f,.014f,Vector3.forward,3);}
  var o=new GameObject(i==0?"Schaufel":"Zimmermannsaxt"){layer=28};o.transform.SetParent(bau.ort,false);o.AddComponent<MeshFilter>().sharedMesh=h.Netz(o.name);var eisen=wegEisen?wegEisen:wegEisen=Werkstattnetze.Stoff("Werkzeugeisen",new Color(.20f,.20f,.21f),3);o.AddComponent<MeshRenderer>().sharedMaterials=new[]{wegbauten.Holz,wegbauten.Holz,wegbauten.Holz,eisen,eisen};return o;
 }
 Material wegEisen;
}
}
