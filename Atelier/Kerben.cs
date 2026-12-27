using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Persistent marks belong to the renderer that was actually hit. They
// must never be set on the shared material, on the underlying body or
// on every piece using the same colour. The outer folds have their own
// topological cuts in Gewebe.Bahn.
public sealed class Kerben {
 [Serializable] public struct Stelle {
    public string teil;public Vector3 punkt,achse;
    public float laenge,weite;
 }
 public const int Limit=24;
 public static readonly string[] Riemen={
   "Vorderer Halter.l","Vorderer Halter.r","Seitlicher Halter.l","Seitlicher Halter.r",
   "Brustgurt.l","Brustgurt.r","Seitenriemen.l","Seitenriemen.r",
   "Hüftgurt.l","Hüftgurt.r","Oberer Riemen.l","Oberer Riemen.r",
   "Unterer Riemen.l","Unterer Riemen.r","Taillenband.l","Taillenband.r",
   "Gürtel","Innenfutter","Stehkragen","Ziersteg.l","Ziersteg.r","Schuhriemen.l","Schuhriemen.r"
 };
 static readonly int Anzahl=Shader.PropertyToID("_Nahtzahl"),Wo=Shader.PropertyToID("_Rissort"),Wohin=Shader.PropertyToID("_Rissweg");
 readonly Vector4[] ort=new Vector4[Limit],weg=new Vector4[Limit];
 readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
 readonly List<Stelle> lager=new List<Stelle>();
 readonly Dictionary<string,Renderer> ziele=new Dictionary<string,Renderer>();
 readonly Spielerin h;
 public int Zahl=>lager.Count;
 public Kerben(Spielerin fig){
    h=fig;
    ziele["Garnitur"]=h.futter.netz;ziele["Steg"]=h.futter.mitte.ausgabe;
    foreach(var key in Riemen)if(h.typ.TryGetValue(key,out var r)){
       if(r is SkinnedMeshRenderer a&&h.strick.stoff.TryGetValue(a,out var o))r=o.ausgabe;
       ziele[key]=r;
    }
    for(int s=0;s<2;s++){
       string seite=s==0?".l":".r";
       var b=h.strick.seiten[s];
       ziele["Satinbahn"+seite]=h.typ["Satinbahn"+seite];
       ziele["Strumpf"+seite]=b.strumpf.ausgabe;
       ziele["Spitzenband"+seite]=b.spitze.ausgabe;
    }
 }
 public Renderer Netz(string key)=>ziele.TryGetValue(key,out var r)?r:null;
 public static bool Innen(Stelle k)=>k.teil=="Garnitur"||k.teil=="Steg";
 public bool Gezeichnet(string name)=>lager.Exists(k=>k.teil==name);
 public bool Sichtbar(Stelle k){
    if(Innen(k))return k.teil=="Steg"?h.futter.unten:h.futter.netz.enabled&&(k.punkt.y>1.10f?h.futter.oben:h.futter.unten);
    if(k.teil==null||!h.typ.TryGetValue(k.teil,out var rd))return false;
    return h.Tragen(rd,h.gruppe[rd]);
 }
 public Stelle[] Merken(bool innen)=>lager.FindAll(k=>Innen(k)==innen).ToArray();
 public void Laden(Stelle[] quelle,bool innen){
    bool neu=lager.RemoveAll(k=>Innen(k)==innen)>0;
    if(quelle!=null)foreach(var k in quelle){
       if(k.teil==null||Innen(k)!=innen||!ziele.ContainsKey(k.teil)||k.laenge<=0||k.weite<=0)continue;
       lager.Add(k);neu=true;
    }
    if(neu)Zeigen();
 }
 public void Neu(bool alle){
    if(lager.RemoveAll(k=>alle||k.teil=="Stehkragen"||Sichtbar(k))>0)Zeigen();
 }
 void Zeigen(){
    foreach(var paar in ziele){
       var rd=paar.Value;if(!rd)continue;
       int n=0;
       foreach(var k in lager)if(k.teil==paar.Key&&n<Limit){
          ort[n]=new Vector4(k.punkt.x,k.punkt.y,k.punkt.z,k.laenge);
          weg[n]=new Vector4(k.achse.x,k.achse.y,k.achse.z,k.weite);n++;
       }
       if(n==0&&!rd.HasPropertyBlock())continue;
       rd.GetPropertyBlock(block);block.SetFloat(Anzahl,n);
       if(n>0){block.SetVectorArray(Wo,ort);block.SetVectorArray(Wohin,weg);}
       rd.SetPropertyBlock(block);
    }
 }
 public bool Schnitt(Nahtsuche.Treffer hit){
    string name=hit.name;if(name==null||!ziele.TryGetValue(name,out var r)||!r||!r.enabled)return false;
    int anzahl=0;foreach(var k in lager)if(k.teil==name)anzahl++;
    if(anzahl==Limit){h.pflege.hinweis="24 Schnitte · neues Teststück wählen";return false;}
    Vector3 p=hit.bindung;
    if(float.IsNaN(p.x+p.y+p.z)||float.IsInfinity(p.x+p.y+p.z)||p.sqrMagnitude<.00001f)return false;
    // Use the surface frame saved by the two neighbouring pixels when
    // available. A narrow, curved strap needs a transverse slit.
    var norm=hit.normal;
    if(norm.sqrMagnitude<.5f)norm=new Vector3(p.x,0,p.z).normalized;
    bool gurt=name=="Gürtel"||name.Contains("Riemen")||name.Contains("gurt")||name.Contains("band")||name=="Stehkragen";
    bool garn=name=="Garnitur";
    bool quer=garn&&(p.y>1.266f&&p.y<1.416f||p.y<1.105f&&Abs(p.x)>.032f||p.z<.02f&&p.y<1.38f);
    var hoch=Vector3.ProjectOnPlane(Vector3.up,norm).normalized;
    if(hoch.sqrMagnitude<.5f)hoch=Vector3.ProjectOnPlane(Vector3.forward,norm).normalized;
    var rechts=Vector3.Cross(hoch,norm).normalized;
    bool diagonal=!garn&&!gurt&&!name.Contains("Halter")&&!name.Contains("steg");
    Vector3 achse=(gurt||quer?hoch+.14f*rechts:rechts+(diagonal?.48f:.10f)*hoch).normalized;
    var kerbe=new Stelle{teil=name,punkt=p,achse=achse,laenge=gurt?.022f:garn?.018f:.026f,weite=gurt?.0035f:.0046f};
    lager.Add(kerbe);Zeigen();
    if(name.Contains("Halter")||name.StartsWith("Spitzenband"))h.strick.seiten[name.EndsWith(".l")?0:1].Rutschen(.65f);
    if(name=="Stehkragen")h.Schliesse(false);
    h.pflege.hinweis=(name=="Garnitur"?Futter.Namen[h.schnitt]:name.Replace(".l"," links").Replace(".r"," rechts"))+" · Schnitt "+(anzahl+1);
    return true;
 }
 // Distance of the tapered cut in the same rest chart as unterseite().
 // Endpoints are tips, so they cannot trigger at the full centre width.
 public static float Rand(Stelle k,Vector3 mitte){
    var rel=k.punkt-mitte;rel.z*=.788f;
    var a=k.achse;a.z*=.788f;
    float t=Clamp(-Vector3.Dot(rel,a)/Max(1e-8f,a.sqrMagnitude),-k.laenge,k.laenge);
    float Abstand(float x)=>(rel+x*a).magnitude-k.weite*Sqrt(Max(0,1-Abs(x)/k.laenge));
    // Convex on the interval between the widest and the nearest section.
    float l=Min(0,t),r=Max(0,t);
    for(int i=0;i<12;i++){
       float s=(r-l)/3;
       if(Abstand(l+s)<Abstand(r-s))r-=s;else l+=s;
    }
    return Min(Abstand((l+r)*.5f),Min(Abstand(t),Abstand(0)))-Futter.Radius;
 }
 public static bool Beruehrt(Stelle k,Vector3 mitte)=>k.punkt.z>.108f&&Rand(k,mitte)<=.0016f;
 public Vector4 Lichtziel(){
    Vector4 v=default;
    foreach(var k in lager){
       if(!Sichtbar(k))continue;
       var q=k.punkt;int s=q.x>0?0:1;
       if(q.y>=1.1f){
          if(k.teil!="Garnitur"&&!k.teil.StartsWith("Satinbahn."))continue;
          if(Beruehrt(k,h.futter.Anker(s)))v[s]=1;
       }else if(k.teil=="Steg"||((k.teil=="Garnitur"||k.teil=="Innenfutter")&&
                Abs(q.x)<(q.z>0?.064f:.031f)&&q.y>.794f&&q.y<(q.z>0?.972f:1.021f)))v[q.z<0?3:2]=1;
    }
    return v;
 }
}
}
