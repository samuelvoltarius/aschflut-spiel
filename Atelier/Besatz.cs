using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// A hit on a belt used to ignite the whole central train. Keep a separate
// entry for every fitted binding, including the two stocking clips. Save
// indices above 22 never overlap the original 23-slot outfit format.
public sealed partial class Schaden {
 public const int Besatz=23;
 public static int Stueck(string name){
    int i=Array.IndexOf(Kerben.Riemen,name);
    return i<0?-1:Besatz+i;
 }
 public bool KragenVerloren=>teile[Besatz+18].Grad>=.61f;
 public bool BundVerloren=>teile[Besatz+16].Grad>=.91f;
 readonly Renderer[] original=new Renderer[Zahl-Besatz],besatz=new Renderer[Zahl-Besatz];
 readonly Vector3[] sitz=new Vector3[Zahl-Besatz];
 readonly float[] groesse=new float[Zahl-Besatz];
 void Aufnahme(){
    if(Kerben.Riemen.Length!=Zahl-Besatz)throw new InvalidOperationException("Verschlussliste");
    Schmuckliste();
    var v=new List<Vector3>();
    for(int j=0;j<Kerben.Riemen.Length;j++){
       string name=Kerben.Riemen[j];
       if(!h.typ.TryGetValue(name,out var r))continue;
       original[j]=r;besatz[j]=h.kerben.Netz(name);
       var mesh=r is SkinnedMeshRenderer a?a.sharedMesh:r.GetComponent<MeshFilter>().sharedMesh;
       mesh.GetUVs(1,v);
       if(v.Count==0)continue;
       var q=v[0];
       for(int l=1;l<v.Count;l++)if(v[l].z>q.z)q=v[l];
       sitz[j]=q;zellen[Besatz+j]=Raster(q);
       float lmax=.05f;foreach(var x in v)lmax=Max(lmax,(x-q).magnitude);
       groesse[j]=lmax+.006f;
    }
 }
 bool Vorhanden(int j){
    var r=original[j];if(!r)return false;
    return h.Tragen(r,h.gruppe[r]);
 }
 public int Alles(float kraft){
    int n=0;
    for(int i=0;i<Zahl;i++){
       if(i==8||i==9)continue;
       if(Start(i,kraft))n++;
    }
    return n;
 }
 public string NameDesTeils(int i)=>i<Besatz||i>=Zahl?"":Kerben.Riemen[i-Besatz].Replace(".l"," links").Replace(".r"," rechts");
 // Do this after passive cloth simulation, which re-enables all original
 // stocking meshes. Carbonised supports stay out of the visible pass.
 // Detach every object (including its stone) from the lost mounting.
 // Visibility of an unrelated chain depends solely on its own supports.
 readonly List<(Renderer r,string code,int s,int art)> schmuck=new List<(Renderer,string,int,int)>();
 readonly HashSet<string> lose=new HashSet<string>();
 void Schmuckliste(){
    foreach(var kv in h.gruppe){
       string n=kv.Key.name;
       int s=n.EndsWith(".l",StringComparison.OrdinalIgnoreCase)?0:n.EndsWith(".r",StringComparison.OrdinalIgnoreCase)?1:2;
       int art=n=="Gürtelschnalle"||n=="Rückenspange"?1:
           n.StartsWith("Hüftkette")?2:n.StartsWith("Seitenkette")||n.StartsWith("Taillenkette")?3:
           n=="Kragenschmuck"?4:n.StartsWith("Schließe")||n.StartsWith("Rippenkette")||
           n.StartsWith("Zierkette")||n=="Brosche"||n=="Kettenschloss"?5:0;
       if(art!=0)schmuck.Add((kv.Key,n,s,art));
    }
 }
 bool Trennung(int art,int s){
    float oben=s<2?teile[s].Grad:Min(teile[0].Grad,teile[1].Grad);
    float unten=teile[Besatz+16].Grad;
    switch(art){
       case 1:return unten>.48f;
       case 2:return unten>.77f||teile[Besatz+8+Min(s,1)].Grad>.51f;
       case 3:return unten>.62f||oben>.71f||teile[Besatz+14+Min(s,1)].Grad>.59f;
       case 4:return KragenVerloren;
       default:return oben>(s<2?.43f:.58f);
    }
 }
 void Verlust(string code,Renderer r,bool ab,bool an,bool kette){
    if(ab){
       if(lose.Add(code)&&an&&r&&r.enabled&&ausloesen)h.fall.Loese(code,r,kette);
       if(r)r.enabled=false;
    }else if(lose.Remove(code)){
       h.fall.Hole(code);if(r)r.enabled=an;
    }
 }
 bool ausloesen;
 void Schmuckstand(){
    foreach(var e in schmuck){
       var r=e.r;
       Verlust(e.code,r,Trennung(e.art,e.s),h.Tragen(r,h.gruppe[r]),e.code.Contains("kette"));
    }
    var a=h.futter.collier;
    Verlust("Collier",a.Bild,KragenVerloren,h.amulet,true);
    Verlust("Collierstein",a.SteinBild,KragenVerloren,h.amulet,false);
    Verlust("Rückenkette",h.futter.kette.Bild,Max(teile[4].Grad,teile[5].Grad)>.78f,h.ruecken&&!h.lagen[1],true);
 }
 public bool Kettenhalt=>Max(teile[4].Grad,teile[5].Grad)<=.78f;
 public int Verloren=>lose.Count;
 public void Restteile(){
    for(int s=0;s<2;s++){
       if(teile[6+s].Grad>=1){
          var b=h.strick.seiten[s];b.strumpf.ausgabe.enabled=b.spitze.ausgabe.enabled=false;
       }
    }
    if(lose.Count>0)Schmuckstand();
    for(int j=0;j<besatz.Length;j++)if(besatz[j]&&teile[j+Besatz].Grad>=1)besatz[j].enabled=false;
 }
 void BesatzZeichnen(){
    Schmuckstand();
    for(int j=0;j<besatz.Length;j++){
       var rd=besatz[j];if(!rd)continue;
       int i=j+Besatz;
       rd.enabled=Vorhanden(j)&&teile[i].Grad<1;
       Setze(rd,i,1);
    }
 }
 int Besatzfunke(int i){
    int j=i-Besatz;
    if(!besatz[j]||!besatz[j].enabled)return 0;
    var p=teile[i].ort;
    // Use the surface anchor instead of a fixed joint when it is present.
    if(p.y>.785f&&p.y<1.53f){
       var a=h.pflege.innenhaut;
       if(h.lagen[0]&&h.lagen[1]){h.futter.Kopie();a.Lese();}
       int n=0;float best=1e6f;
       for(int k=0;k<a.Muster.Count;k++){
          float d=(a.Muster[k]-p).sqrMagnitude;
          if(d<best){n=k;best=d;}
       }
       if(best<.005f){funke[0]=a.Punkt(n);return 1;}
    }
    funke[0]=h.ort.InverseTransformPoint(besatz[j].bounds.center);return 1;
 }
}
}
