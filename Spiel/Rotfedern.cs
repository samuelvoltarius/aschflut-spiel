using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aschflut {
// Procedural rudd (Scardinius erythrophthalmus) library. Geometry is normalized
// to one metre total length and shared by all individuals through uniform scale.
// Body rings, a flexible tail stock, a forked caudal fin, dorsal/anal/pelvic/
// pectoral fins, opercula, mouth and laterally set eyes are real mesh parts.
public sealed class Rotfedern : IDisposable {
 public sealed class Teile {
   public GameObject wurzel;
   public MeshRenderer koerper,stiel,schwanz,ruecken;
   public Transform stielT,schwanzT,brustL,brustR,beckenL,beckenR;
   public Quaternion brustRuheL,brustRuheR,beckenRuheL,beckenRuheR;
   public Renderer[] nah;
   public bool detailAn=true;
   internal Mesh kFein,kFern,sFein,sFern,tFein,tFern,dFein,dFern;
   public void Sicht(bool nahSicht){
     if(nahSicht==detailAn)return;
     detailAn=nahSicht;
     if(nah!=null)for(int i=0;i<nah.Length;i++)if(nah[i])nah[i].gameObject.SetActive(nahSicht);
     if(koerper)koerper.GetComponent<MeshFilter>().sharedMesh=nahSicht?kFein:kFern;
     if(stiel)stiel.GetComponent<MeshFilter>().sharedMesh=nahSicht?sFein:sFern;
     if(schwanz)schwanz.GetComponent<MeshFilter>().sharedMesh=nahSicht?tFein:tFern;
     if(ruecken)ruecken.GetComponent<MeshFilter>().sharedMesh=nahSicht?dFein:dFern;
   }
 }
 static readonly float[] Z={.42f,.405f,.375f,.335f,.285f,.225f,.15f,.065f,-.02f,-.10f,-.17f,-.235f,-.30f,-.355f,-.395f};
 static readonly float[] H={.008f,.030f,.064f,.098f,.126f,.146f,.154f,.148f,.128f,.101f,.075f,.054f,.039f,.030f,.025f};
 static readonly float[] W={.005f,.012f,.022f,.031f,.038f,.043f,.046f,.044f,.039f,.032f,.024f,.018f,.013f,.011f,.009f};
 static readonly float[] Y={-.012f,-.010f,-.006f,-.001f,.002f,.004f,.005f,.004f,.001f,-.001f,-.002f,-.003f,-.003f,-.003f,-.003f};
 readonly List<Mesh> meshe=new List<Mesh>();
 readonly List<Material> stoff=new List<Material>();
 readonly Mesh[] koerperFein=new Mesh[3],koerperFern=new Mesh[3],stielFein=new Mesh[3],stielFern=new Mesh[3],schwanzFein=new Mesh[3],schwanzFern=new Mesh[3];
 Mesh rueckenFein,rueckenFern,afterMesh,brustRechts,brustLinks,augenMesh,pupillenMesh,kiemenMesh,maulMesh;
 Material flanke,bauch,ruecken,flosse,flosseHell,iris,pupille,kieme,maulStoff;
 Material[] koerperStoff;
 public Rotfedern(){
   flanke=Stoff(new Color(.66f,.56f,.24f),.38f);
   bauch=Stoff(new Color(.72f,.73f,.66f),.30f);
   ruecken=Stoff(new Color(.34f,.39f,.18f),.34f);
   flosse=Stoff(new Color(.86f,.27f,.19f),.36f);
   flosseHell=Stoff(new Color(.93f,.37f,.26f),.34f);
   iris=Stoff(new Color(.80f,.55f,.20f),.72f);
   pupille=Stoff(new Color(.025f,.022f,.018f),.78f);
   kieme=Stoff(new Color(.40f,.32f,.13f),.30f);
   maulStoff=Stoff(new Color(.12f,.075f,.045f),.30f);
   koerperStoff=new Material[]{flanke,bauch,ruecken};
   for(int v=0;v<3;v++){
     koerperFein[v]=BaueKoerper(v,true,"Rotfeder Körper fein "+(v+1),false);
     koerperFern[v]=BaueKoerper(v,false,"Rotfeder Körper fern "+(v+1),false);
     stielFein[v]=BaueKoerper(v,true,"Rotfeder Schwanzstiel fein "+(v+1),true);
     stielFern[v]=BaueKoerper(v,false,"Rotfeder Schwanzstiel fern "+(v+1),true);
     schwanzFein[v]=BaueSchwanz(v,true);
     schwanzFern[v]=BaueSchwanz(v,false);
   }
   rueckenFein=BaueRuecken(true);
   rueckenFern=BaueRuecken(false);
   afterMesh=BaueAfter();
   brustRechts=BauePaarflosse(false);
   brustLinks=BauePaarflosse(true);
   augenMesh=BaueKugelpaar("Rotfeder Augen",.0345f,.0215f,.343f,.0048f,.0132f,.0132f);
   pupillenMesh=BaueKugelpaar("Rotfeder Pupillen",.0380f,.0235f,.344f,.0019f,.0064f,.0064f);
   kiemenMesh=BaueKiemen();
   maulMesh=BaueMaul();
 }
 Material Stoff(Color c,float glanz){
   var sh=Shader.Find("Standard")??Shader.Find("Unlit/Color");
   var m=new Material(sh){color=c};
   if(sh!=null&&sh.name=="Standard"){m.SetFloat("_Glossiness",glanz);m.SetFloat("_Metallic",.04f);}
   stoff.Add(m);return m;
 }
 static float TiefeF(int v){return v==1?.92f:v==2?1.08f:1f;}
 static float BreiteF(int v){return v==1?.95f:v==2?1.04f:1f;}
 static float BauchF(int v){return v==2?1.07f:v==1?.97f:1f;}
 static int Fach(int j,int n){
   float a=(j+.5f)*6.2831853f/n;float cy=Mathf.Cos(a);
   return cy>.35f?2:cy<-.5f?1:0;
 }
 static int Ring(List<Vector3> v,float z,float h,float w,float yc,int n,int variante){
   int start=v.Count;float hf=TiefeF(variante)*h,wf=BreiteF(variante)*w;
   for(int j=0;j<n;j++){
     float a=j*6.2831853f/n,cy=Mathf.Cos(a),sy=Mathf.Sin(a);
     float yy=yc+cy*hf*(cy<0f?BauchF(variante):1f);
     v.Add(new Vector3(sy*wf,yy,z));
   }
   return start;
 }
 static void RichteAus(List<Vector3> v,List<int> t){
   for(int k=0;k+2<t.Count;k+=3){
     Vector3 a=v[t[k]],b=v[t[k+1]],c=v[t[k+2]];
     Vector3 nrm=Vector3.Cross(b-a,c-a);
     Vector3 mitte=(a+b+c)/3f;Vector3 aus=mitte-new Vector3(0f,0f,mitte.z);
     if(Vector3.Dot(nrm,aus)<0f){int tmp=t[k+1];t[k+1]=t[k+2];t[k+2]=tmp;}
   }
 }
 static void Beidseitig(List<Vector3> v,List<int> t,List<Vector3> p,List<int> d){
   int start=v.Count;
   for(int i=0;i<p.Count;i++)v.Add(p[i]);
   for(int i=0;i+2<d.Count;i+=3){t.Add(start+d[i]);t.Add(start+d[i+1]);t.Add(start+d[i+2]);}
   int back=v.Count;
   for(int i=0;i<p.Count;i++)v.Add(p[i]);
   for(int i=0;i+2<d.Count;i+=3){t.Add(back+d[i]);t.Add(back+d[i+2]);t.Add(back+d[i+1]);}
 }
 Mesh Fertig(string name,List<Vector3> v,List<int> t){
   var m=new Mesh{name=name};m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();meshe.Add(m);return m;
 }
 Mesh FertigMehr(string name,List<Vector3> v,List<int>[] subs){
   var m=new Mesh{name=name};m.SetVertices(v);m.subMeshCount=subs.Length;for(int s=0;s<subs.Length;s++)m.SetTriangles(subs[s],s);m.RecalculateNormals();m.RecalculateBounds();meshe.Add(m);return m;
 }
 Mesh BaueKoerper(int variante,bool fein,string name,bool stiel){
   var v=new List<Vector3>();var subs=new List<int>[]{new List<int>(),new List<int>(),new List<int>()};
   int n=fein?12:8;
   var ringe=new List<int>();
   if(stiel){
     ringe.Add(Ring(v,Z[9]+.118f,H[9],W[9],Y[9],n,variante));
     for(int i=10;i<=14;i++)if(fein||i==10||i==12||i==14)ringe.Add(Ring(v,Z[i]+.10f,H[i],W[i],Y[i],n,variante));
   }else{
     for(int i=0;i<=9;i++)if(fein||i==0||i==2||i==5||i==8||i==9)ringe.Add(Ring(v,Z[i],H[i],W[i],Y[i],n,variante));
   }
   for(int r=0;r+1<ringe.Count;r++){
     int a0=ringe[r],b0=ringe[r+1];
     for(int j=0;j<n;j++){
       int j2=(j+1)%n;int ia=a0+j,ib=a0+j2,ic=b0+j,id=b0+j2;int sm=Fach(j,n);
       subs[sm].Add(ia);subs[sm].Add(ib);subs[sm].Add(ic);
       subs[sm].Add(ib);subs[sm].Add(id);subs[sm].Add(ic);
     }
   }
   if(!stiel){
     int mitte=v.Count;v.Add(new Vector3(0f,Y[0]-.004f,Z[0]+.006f));int r0=ringe[0];
     for(int j=0;j<n;j++){int j2=(j+1)%n;subs[0].Add(mitte);subs[0].Add(r0+j2);subs[0].Add(r0+j);}
   }else{
     int mitte=v.Count;v.Add(new Vector3(0f,Y[14]-.003f,Z[14]+.10f-.006f));int rl=ringe[ringe.Count-1];
     for(int j=0;j<n;j++){int j2=(j+1)%n;subs[0].Add(mitte);subs[0].Add(rl+j);subs[0].Add(rl+j2);}
   }
   for(int s=0;s<subs.Length;s++)RichteAus(v,subs[s]);
   return FertigMehr(name,v,subs);
 }
 Mesh BaueSchwanz(int variante,bool fein){
   float yf=variante==1?.93f:variante==2?1.06f:1f;
   float zf=variante==1?.97f:variante==2?1.03f:1f;
   var p=new List<Vector3>();var d=new List<int>();
   if(fein){
     p.Add(new Vector3(0f,.030f*yf,-.005f));
     p.Add(new Vector3(0f,.080f*yf,-.055f*zf));
     p.Add(new Vector3(0f,.115f*yf,-.185f*zf));
     p.Add(new Vector3(0f,.040f*yf,-.118f*zf));
     p.Add(new Vector3(0f,0f,-.060f*zf));
     d.Add(0);d.Add(1);d.Add(2);d.Add(0);d.Add(2);d.Add(3);d.Add(0);d.Add(3);d.Add(4);
     int u=5;
     p.Add(new Vector3(0f,-.030f*yf,-.005f));
     p.Add(new Vector3(0f,-.080f*yf,-.055f*zf));
     p.Add(new Vector3(0f,-.115f*yf,-.185f*zf));
     p.Add(new Vector3(0f,-.040f*yf,-.118f*zf));
     p.Add(new Vector3(0f,0f,-.060f*zf));
     d.Add(u);d.Add(u+1);d.Add(u+2);d.Add(u);d.Add(u+2);d.Add(u+3);d.Add(u);d.Add(u+3);d.Add(u+4);
   }else{
     p.Add(new Vector3(0f,.030f*yf,-.005f));
     p.Add(new Vector3(0f,.082f*yf,-.060f*zf));
     p.Add(new Vector3(0f,.115f*yf,-.185f*zf));
     p.Add(new Vector3(0f,0f,-.060f*zf));
     d.Add(0);d.Add(1);d.Add(2);d.Add(0);d.Add(2);d.Add(3);
     int u=4;
     p.Add(new Vector3(0f,-.030f*yf,-.005f));
     p.Add(new Vector3(0f,-.082f*yf,-.060f*zf));
     p.Add(new Vector3(0f,-.115f*yf,-.185f*zf));
     p.Add(new Vector3(0f,0f,-.060f*zf));
     d.Add(u);d.Add(u+1);d.Add(u+2);d.Add(u);d.Add(u+2);d.Add(u+3);
   }
   var v=new List<Vector3>();var t=new List<int>();Beidseitig(v,t,p,d);
   return Fertig("Rotfeder Schwanzflosse "+(fein?"fein ":"fern ")+(variante+1),v,t);
 }
 Mesh BaueRuecken(bool fein){
   float yf=fein?1f:1f;
   var p=new List<Vector3>();var d=new List<int>();
   if(fein){
     p.Add(new Vector3(0f,.145f*yf,.125f));p.Add(new Vector3(0f,.195f*yf,.085f));p.Add(new Vector3(0f,.218f*yf,.035f));
     p.Add(new Vector3(0f,.212f*yf,-.025f));p.Add(new Vector3(0f,.170f*yf,-.075f));p.Add(new Vector3(0f,.118f*yf,-.110f));p.Add(new Vector3(0f,.088f*yf,-.130f));
     d.Add(0);d.Add(1);d.Add(2);d.Add(0);d.Add(2);d.Add(3);d.Add(0);d.Add(3);d.Add(4);d.Add(0);d.Add(4);d.Add(5);d.Add(0);d.Add(5);d.Add(6);
   }else{
     p.Add(new Vector3(0f,.145f*yf,.125f));p.Add(new Vector3(0f,.220f*yf,.040f));p.Add(new Vector3(0f,.165f*yf,-.080f));p.Add(new Vector3(0f,.088f*yf,-.130f));
     d.Add(0);d.Add(1);d.Add(2);d.Add(0);d.Add(2);d.Add(3);
   }
   var v=new List<Vector3>();var t=new List<int>();Beidseitig(v,t,p,d);
   return Fertig(fein?"Rotfeder Rückenflosse fein":"Rotfeder Rückenflosse fern",v,t);
 }
 Mesh BaueAfter(){
   var p=new List<Vector3>();var d=new List<int>();
   p.Add(new Vector3(0f,-.105f,.025f));p.Add(new Vector3(0f,-.165f,-.005f));p.Add(new Vector3(0f,-.178f,-.050f));
   p.Add(new Vector3(0f,-.130f,-.095f));p.Add(new Vector3(0f,-.055f,-.130f));
   d.Add(0);d.Add(1);d.Add(2);d.Add(0);d.Add(2);d.Add(3);d.Add(0);d.Add(3);d.Add(4);
   var v=new List<Vector3>();var t=new List<int>();Beidseitig(v,t,p,d);
   return Fertig("Rotfeder Afterflosse",v,t);
 }
 Mesh BauePaarflosse(bool links){
   float s=links?-1f:1f;var p=new List<Vector3>();var d=new List<int>();
   p.Add(new Vector3(0f,0f,0f));
   p.Add(new Vector3(s*.032f,-.010f,-.040f));
   p.Add(new Vector3(s*.062f,-.038f,-.100f));
   p.Add(new Vector3(s*.045f,-.040f,-.128f));
   p.Add(new Vector3(s*.020f,-.022f,-.100f));
   p.Add(new Vector3(0f,0f,-.028f));
   d.Add(0);d.Add(1);d.Add(2);d.Add(0);d.Add(2);d.Add(3);d.Add(0);d.Add(3);d.Add(4);d.Add(0);d.Add(4);d.Add(5);
   var v=new List<Vector3>();var t=new List<int>();Beidseitig(v,t,p,d);
   return Fertig(links?"Rotfeder Paarflosse links":"Rotfeder Paarflosse rechts",v,t);
 }
 static void Kugel(List<Vector3> v,List<int> t,Vector3 c,float rx,float ry,float rz,int seg,int ring){
   int top=v.Count;v.Add(c+new Vector3(0f,ry,0f));
   int start=v.Count;
   for(int i=1;i<ring;i++){
     float phi=Mathf.PI*i/ring,py=Mathf.Cos(phi),pr=Mathf.Sin(phi);
     for(int j=0;j<seg;j++){float th=6.2831853f*j/seg;v.Add(c+new Vector3(Mathf.Sin(th)*pr*rx,py*ry,Mathf.Cos(th)*pr*rz));}
   }
   int bottom=v.Count;v.Add(c+new Vector3(0f,-ry,0f));
   int ts=t.Count;
   for(int j=0;j<seg;j++){
     int j2=(j+1)%seg;
     t.Add(top);t.Add(start+j);t.Add(start+j2);
     for(int i=0;i<ring-2;i++){
       int a=start+i*seg+j,b=start+i*seg+j2,c2=start+(i+1)*seg+j,d=start+(i+1)*seg+j2;
       t.Add(a);t.Add(c2);t.Add(b);t.Add(b);t.Add(c2);t.Add(d);
     }
     int lr=start+(ring-2)*seg;
     t.Add(bottom);t.Add(lr+j2);t.Add(lr+j);
   }
   for(int k=ts;k+2<t.Count;k+=3){
     Vector3 p0=v[t[k]],p1=v[t[k+1]],p2=v[t[k+2]];
     Vector3 nrm=Vector3.Cross(p1-p0,p2-p0);Vector3 aus=(p0+p1+p2)/3f-c;
     if(Vector3.Dot(nrm,aus)<0f){int tmp=t[k+1];t[k+1]=t[k+2];t[k+2]=tmp;}
   }
 }
 Mesh BaueKugelpaar(string name,float x,float y,float z,float rx,float ry,float rz){
   var v=new List<Vector3>();var t=new List<int>();
   Kugel(v,t,new Vector3(x,y,z),rx,ry,rz,8,6);
   Kugel(v,t,new Vector3(-x,y,z),rx,ry,rz,8,6);
   return Fertig(name,v,t);
 }
 Mesh BaueKiemen(){
   var v=new List<Vector3>();var t=new List<int>();var p=new List<Vector3>();var d=new List<int>();
   for(int side=-1;side<=1;side+=2){
     int start=p.Count;
     float[] zz={.303f,.291f,.288f,.292f,.302f};float[] yy={.045f,.023f,.001f,-.022f,-.043f};
     float[] xx={.035f,.038f,.039f,.038f,.035f};
     for(int i=0;i<5;i++){
       float sx=side*(xx[i]+.0008f);
       p.Add(new Vector3(sx,yy[i],zz[i]-.0045f));
       p.Add(new Vector3(sx,yy[i],zz[i]+.0045f));
     }
     for(int i=0;i<4;i++){
       int a=start+i*2,b=a+1,c=a+2,dd=a+3;
       d.Add(a);d.Add(b);d.Add(c);d.Add(b);d.Add(dd);d.Add(c);
     }
   }
   Beidseitig(v,t,p,d);
   return Fertig("Rotfeder Kiemendeckel",v,t);
 }
 Mesh BaueMaul(){
   var v=new List<Vector3>();var t=new List<int>();
   Kugel(v,t,new Vector3(0f,-.0115f,.419f),.011f,.0055f,.007f,8,5);
   return Fertig("Rotfeder Maul",v,t);
 }
 GameObject Kind(string name,Transform parent,Mesh mesh,out MeshRenderer r){
   var o=new GameObject(name);o.layer=28;o.transform.SetParent(parent,false);
   o.AddComponent<MeshFilter>().sharedMesh=mesh;r=o.AddComponent<MeshRenderer>();return o;
 }
 GameObject KindMehr(string name,Transform parent,Mesh mesh,out MeshRenderer r){
   var o=new GameObject(name);o.layer=28;o.transform.SetParent(parent,false);
   o.AddComponent<MeshFilter>().sharedMesh=mesh;r=o.AddComponent<MeshRenderer>();r.sharedMaterials=koerperStoff;return o;
 }
 public Teile Erzeuge(string name,Transform parent,int variante,float laenge){
   variante=Mathf.Clamp(variante,0,2);
   var t=new Teile();int v=variante;
   t.wurzel=new GameObject(name);t.wurzel.layer=28;t.wurzel.transform.SetParent(parent,false);t.wurzel.transform.localScale=Vector3.one*laenge;
   Transform wr=t.wurzel.transform;
   KindMehr("Körper",wr,koerperFein[v],out t.koerper);
   var stielObj=KindMehr("Schwanzstiel",wr,stielFein[v],out t.stiel);
   t.stielT=stielObj.transform;t.stielT.localPosition=new Vector3(0f,0f,-.10f);
   var tailObj=Kind("Schwanzflosse",t.stielT,schwanzFein[v],out t.schwanz);
   t.schwanz.sharedMaterial=flosse;
   t.schwanzT=tailObj.transform;t.schwanzT.localPosition=new Vector3(0f,0f,-.295f);
   Kind("Afterflosse",t.stielT,afterMesh,out var afterR);afterR.sharedMaterial=flosse;
   Kind("Rückenflosse",wr,rueckenFein,out t.ruecken);t.ruecken.sharedMaterial=flosse;
   Kind("Augen",wr,augenMesh,out var augenR);augenR.sharedMaterial=iris;
   Kind("Pupillen",wr,pupillenMesh,out var pupR);pupR.sharedMaterial=pupille;
   Kind("Kiemen",wr,kiemenMesh,out var kiemR);kiemR.sharedMaterial=kieme;
   Kind("Maul",wr,maulMesh,out var maulR);maulR.sharedMaterial=maulStoff;
   var brR=Kind("Brustflosse rechts",wr,brustRechts,out var brRR);brRR.sharedMaterial=flosseHell;
   var brL=Kind("Brustflosse links",wr,brustLinks,out var brLR);brLR.sharedMaterial=flosseHell;
   t.brustR=brR.transform;t.brustL=brL.transform;
   t.brustR.localPosition=new Vector3(.036f,.002f,.245f);t.brustR.localRotation=t.brustRuheR=Quaternion.Euler(-8f,14f,-18f);
   t.brustL.localPosition=new Vector3(-.036f,.002f,.245f);t.brustL.localRotation=t.brustRuheL=Quaternion.Euler(-8f,-14f,18f);
   var beckR=Kind("Bauchflosse rechts",wr,brustRechts,out var beckRR);beckRR.sharedMaterial=flosse;beckR.transform.localScale=Vector3.one*.62f;
   var beckL=Kind("Bauchflosse links",wr,brustLinks,out var beckLR);beckLR.sharedMaterial=flosse;beckL.transform.localScale=Vector3.one*.62f;
   t.beckenR=beckR.transform;t.beckenL=beckL.transform;
   t.beckenR.localPosition=new Vector3(.016f,-.112f,.052f);t.beckenR.localRotation=t.beckenRuheR=Quaternion.Euler(18f,22f,-28f);
   t.beckenL.localPosition=new Vector3(-.016f,-.112f,.052f);t.beckenL.localRotation=t.beckenRuheL=Quaternion.Euler(18f,-22f,28f);
   t.nah=new Renderer[]{afterR,augenR,pupR,kiemR,maulR,brRR,brLR,beckRR,beckLR};
   t.kFein=koerperFein[v];t.kFern=koerperFern[v];t.sFein=stielFein[v];t.sFern=stielFern[v];
   t.tFein=schwanzFein[v];t.tFern=schwanzFern[v];t.dFein=rueckenFein;t.dFern=rueckenFern;
   return t;
 }
 public void Dispose(){
   for(int i=0;i<meshe.Count;i++)Daten.Entferne(meshe[i]);meshe.Clear();
   for(int i=0;i<stoff.Count;i++)Daten.Entferne(stoff[i]);stoff.Clear();
 }
}
}
