using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// O181: --koerperprobe [--bild 0.095] [--dauer 300] [--beginn 6] [--ort x,z]. Ein Dorftag wie im Spiel, mit Szene und mit der Bildzeit eines langsamen Rechners.
// Jede gezeichnete Figur, jede Karre und jedes Tier wird gegen alles Gezeichnete geprüft, auch gegen Werkplätze ohne Kollisionskörper (siehe Sperrprobe.cs).
public partial class Fahrt {
 internal string KoerperName(Vector2 q,float weit){
  string best=null;float d=weit*weit;void An(string n,Vector2? o){if(o.HasValue&&(o.Value-q).sqrMagnitude<d){d=(o.Value-q).sqrMagnitude;best=n;}}
  foreach(var id in dorfIds)An(DorfName(id),DorfOrt(id));if(Dorfkette!=null)for(int i=0;i<KetteZahl;i++){var a=KetteMann(i);if(a!=null)An(KetteName(a.id),a.Ort);}return best;
 }
}
public partial class Ablauf {
 const int WerkEbene=29,KarrenEbene=25;
 static bool Werkbau(string n)=>n=="Sortierkiste"||n=="Ablagekiste"||n=="Löschkübel"||n.Contains("Werkplätze")||n.Contains("Arbeitsplätze")||n=="Fischerboot"||n=="Wegbauten"||n.StartsWith("Nähplatz")||n.StartsWith("Nähtisch");
 static bool Karrenbau(string n)=>n.StartsWith("Schubkarre")||n=="Handelskarren"||n.StartsWith("Reisekarren")||n.StartsWith("Eigenkarren");
 // Figuren, Karren und Werkplätze teilen sich im Spiel die Ebene 28. Für die Messung bekommt jede Gruppe ihre eigene.
 void KoerperOrdnen(Dictionary<Transform,string> figuren,Dictionary<Transform,string> karren,List<Renderer> dinge){
  figuren.Clear();karren.Clear();dinge.Clear();
  foreach(var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
   if(!r.enabled||r.forceRenderingOff)continue;int e=r.gameObject.layer;
   if(e==27||e==0&&!(r is SkinnedMeshRenderer)&&r.transform.IsChildOf(bau.ort)||e==WerkEbene){dinge.Add(r);continue;}
   if(e!=28&&e!=FigurEbene&&e!=KarrenEbene)continue;var t=r.transform;
   while(t.parent!=null&&t.parent!=bau.ort&&t.parent.name!="Weidetiere"&&!t.parent.name.StartsWith("Wildtiere"))t=t.parent;
   if(Werkbau(t.name)){r.gameObject.layer=WerkEbene;dinge.Add(r);}
   else if(Karrenbau(t.name)){r.gameObject.layer=KarrenEbene;karren[t]=t.name;}
   else{r.gameObject.layer=FigurEbene;if(r is SkinnedMeshRenderer||r.bounds.size.y>.5f&&t.name.StartsWith("Gast"))figuren[t]=t.name;}
  }
 }
 IEnumerator Koerperprobe(){
  var c=CultureInfo.InvariantCulture;string Z(float x)=>x.ToString("F2",c);float Zahl(string k,float v)=>float.TryParse(Arg(k,""),NumberStyles.Float,c,out float x)?x:v;
  Bereit();ton.stumm=true;float schritt=Zahl("--bild",.095f),dauer=Zahl("--dauer",300);
  var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");
  var oa=Arg("--ort","").Split(',');f.p.ort=oa.Length==2?f.g.Nahe(new Vector2(float.Parse(oa[0],c),float.Parse(oa[1],c)),.4f,true,f.g.altar.P):f.g.altar.P;Einschiffen(f);f.DorfProbeUhr(Zahl("--beginn",6));InsBild(.016f,true);InsBild(.016f,true);FestnetzSofort(f);yield return null;
  var figuren=new Dictionary<Transform,string>();var karren=new Dictionary<Transform,string>();var dinge=new List<Renderer>();KoerperOrdnen(figuren,karren,dinge);cam.cullingMask|=1<<WerkEbene|1<<KarrenEbene|1<<FigurEbene;
  foreach(var x in figuren)Log("KOERPER | Figur "+x.Key.name+" bei "+x.Key.position.ToString("F1")+" "+f.KoerperName(new Vector2(x.Key.position.x,-x.Key.position.z),1));foreach(var x in karren)Log("KOERPER | Karren "+x.Key.name);
  if(held?.ort)held.ort.gameObject.SetActive(false);
  static bool Kleintier(string n)=>n.StartsWith("Kolkrabe")||n.StartsWith("Feldhase");
  // Wer die Karre schiebt oder führt, steht zu Recht an ihr. Gezählt wird nur eine fremde.
  bool FremdeKarre(string wer,Vector3 ort){foreach(var x in karren)if(x.Key&&x.Key.gameObject.activeInHierarchy&&!x.Value.EndsWith(wer)&&!(x.Value=="Handelskarren"&&(wer.StartsWith("Gast")||wer=="Glutläufer"||wer=="Aschhirsch"))&&(x.Key.position-ort).sqrMagnitude<5.8f)return true;return false;}
  int still=~((1<<28)|(1<<FigurEbene)|(1<<KarrenEbene)|(1<<5)|(1<<2)),nurKarren=1<<KarrenEbene;var blick=new Koerperblick(still);Wiese.Ausgeblendet=false;
  var csv=new StringBuilder("zeit;stunde;wer;x;z;deckung;unten;oben;tempo;gegen\n");var funde=new List<(float g,string wer,Vector3 ort,string gegen)>();var gezeigt=new Dictionary<string,int>();var huellen=new Dictionary<Transform,Bounds>();var letzt=new Dictionary<Transform,Vector3>();
  int proben=0,treffer=0,feld=0,paare=0,bilder=0,n=0;float takt=0,mitteH=f.g.Hoehe(f.p.ort);var stoppuhr=new System.Diagnostics.Stopwatch();
  void Melden(string wer,Vector3 ort,float g,float u,float o,float v,string gegen){csv.Append(Z(f.k.zeit)+";"+Z(Repeat(f.k.zeit/TalfaunaTal.TagLaenge+.5f,1)*24)+";"+wer+";"+Z(ort.x)+";"+Z(-ort.z)+";"+Z(g)+";"+Z(u)+";"+Z(o)+";"+Z(v)+";"+gegen.Replace(';',',')+"\n");funde.Add((g,wer,ort,gegen));}
  for(float zeitlauf=0;zeitlauf<dauer;zeitlauf+=schritt,n++){
   f.p.hueter=1;if(f.p.hp<1)f.p.hp=1;f.k.gegner.Clear();takt+=Min(schritt,.12f);while(takt+1e-7f>=Fahrt.Takt){f.Reisetick(Fahrt.Takt,default,false,false,false,null,0);takt-=Fahrt.Takt;}f.ausgabe.Clear();
   Wiese.Ausgeblendet=false;InsBild(schritt);
   int alle=Max(1,RoundToInt(.3f/schritt));if(n%alle==0){
    if(n%(alle*4)==0)KoerperOrdnen(figuren,karren,dinge);Wiese.Ausgeblendet=true;var m=f.g.Szene(f.p.ort);blick.Umschau(m+Vector3.up*18);blick.kamera.fieldOfView=100;hain.Sicht(blick.kamera);weltpflanzen?.Sicht(blick.kamera);Wiese.Ausgeblendet=false;blick.kamera.cullingMask=still;
    var liste=new List<(Transform t,Vector3 p,string wer,bool mensch,float v)>();
    foreach(var x in figuren){var t=x.Key;if(!t||!t.gameObject.activeInHierarchy)continue;var p=t.position;var q=new Vector2(p.x,-p.z);if((q-f.p.ort).sqrMagnitude>40*40)continue;float boden=f.g.Hoehe(q);if(Abs(p.y-boden)>.9f||Abs(t.up.y)<.45f)continue;p.y=boden;
     string wer=f.KoerperName(q,.6f)??t.name;if(Kleintier(t.name)||Kleintier(wer)&&f.KoerperName(q,.6f)==null)continue;bool mensch=!t.name.Contains("tier")&&!t.name.Contains("Tier")&&t.name!="Glutläufer"&&t.name!="Aschhirsch";if(!mensch)wer=t.name;float v=letzt.TryGetValue(t,out var vor)?(p-vor).magnitude/(alle*schritt):0;letzt[t]=p;liste.Add((t,p,wer,mensch,v));}
    foreach(var x in liste){float unten=x.mensch?.35f:.35f,oben=x.mensch?1.65f:.85f;
     foreach(int maske in new[]{still,nurKarren}){if(maske==nurKarren&&!FremdeKarre(x.wer,x.p))continue;float best=0,bu=0,bo=0;int offen=4;var y=x;int ma=maske;proben++;blick.kamera.cullingMask=maske;foreach(var d in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back})blick.Schnitt(x.p-d*.16f,d,.32f,unten,oben,.32f,r=>{float g=Koerperblick.Mittel(r,0,32);if(g>best){best=g;bu=Koerperblick.Mittel(r,0,14);bo=Koerperblick.Mittel(r,14,32);}
       if(--offen==0&&best>(ma==nurKarren?.12f:.05f)){var an=ma==nurKarren?"Karren":DingeAn(dinge,new Bounds(y.p+Vector3.up*(unten+oben)*.5f,new Vector3(.32f,oben-unten,.32f)));if(an.StartsWith("acker_")||an.StartsWith("Kornreihe")){feld++;return;}treffer++;Melden(y.wer,y.p,best,bu,bo,y.v,an+hain.ProbeNahe(new Vector2(y.p.x,-y.p.z),.16f));}});}
     foreach(var y in liste)if(string.CompareOrdinal(x.wer,y.wer)<0&&x.mensch&&y.mensch&&(x.p-y.p).magnitude<.5f&&x.t!=y.t){paare++;Melden(x.wer,x.p,1-(x.p-y.p).magnitude,0,0,x.v,"Person "+y.wer);}}
    blick.kamera.cullingMask=still;
    foreach(var x in karren){var t=x.Key;if(!t||!t.gameObject.activeInHierarchy)continue;var q=new Vector2(t.position.x,-t.position.z);if((q-f.p.ort).sqrMagnitude>40*40)continue;
     if(!huellen.TryGetValue(t,out var h)){bool leer=true;foreach(var r in t.GetComponentsInChildren<MeshFilter>()){if(!r.sharedMesh)continue;var b=r.sharedMesh.bounds;for(int i=0;i<8;i++){var e=t.InverseTransformPoint(r.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)*2-1,(i&2)-1,(i&4)/2-1))));if(leer){h=new Bounds(e,Vector3.zero);leer=false;}else h.Encapsulate(e);}}if(leer)continue;huellen[t]=h;Log("KOERPER | Hülle "+t.name+" "+h.min.ToString("F2")+" bis "+h.max.ToString("F2"));}
     bool lang=h.size.z>=h.size.x;var ax=lang?t.forward:t.right;ax.y=0;ax.Normalize();var mi=t.TransformPoint(h.center);var fu=mi;fu.y=f.g.Hoehe(new Vector2(mi.x,-mi.z));float l=(lang?h.size.z:h.size.x)-.1f,br=(lang?h.size.x:h.size.z)-.06f,ho=Max(.6f,Min(1.6f,h.max.y));float va=letzt.TryGetValue(t,out var vor)?(t.position-vor).magnitude/(alle*schritt):0;letzt[t]=t.position;proben++;float best=0;int offen=2;var tt=t;foreach(int s in new[]{-1,1})blick.Schnitt(fu-ax*(s*l*.5f),ax*s,br,.25f,ho,l,r=>{best=Max(best,Koerperblick.Mittel(r,0,32));if(--offen==0&&best>.04f){treffer++;Melden(tt.name,fu,best,0,0,va,DingeAn(dinge,new Bounds(fu+Vector3.up*(.25f+ho)*.5f,new Vector3(br,ho-.25f,br)))+hain.ProbeNahe(new Vector2(fu.x,-fu.z),br*.5f));}});
    }
    blick.Lesen();
    // Von jeder neuen Stelle ein Bild, höchstens 60.
    foreach(var x in funde){string k=x.wer+" "+RoundToInt(x.ort.x)+" "+RoundToInt(-x.ort.z)+(x.gegen.StartsWith("Person")?"P":"");gezeigt.TryGetValue(k,out int z);gezeigt[k]=z+1;if(z!=0||x.g<.10f||bilder>=60)continue;bilder++;
     var q=x.ort+Vector3.up*1.05f;float weit=0,gier=0;for(int i=0;i<24;i++){float y=i*PI/12;Blick(q,.22f,y,4.2f);var ab=cam.transform.position-q;float d=Physics.SphereCast(q,.2f,ab.normalized,out var hit,ab.magnitude,1<<27,QueryTriggerInteraction.Ignore)?hit.distance:ab.magnitude;if(d>weit+.05f){weit=d;gier=y;}}float fov=cam.fieldOfView;cam.fieldOfView=42;QualitySettings.shadows=ShadowQuality.All;Blick(q,.22f,gier,Max(2.2f,weit-.1f));Foto("k"+bilder.ToString("00")+"_"+x.wer.Replace(' ','_').Replace('·','-')+".jpg",960,640);QualitySettings.shadows=ShadowQuality.Disable;cam.fieldOfView=fov;Log("KOERPER | Bild k"+bilder.ToString("00")+" | "+x.wer+" bei "+Z(x.ort.x)+"/"+Z(-x.ort.z)+" Deckung "+Z(x.g)+" gegen "+x.gegen);}
    funde.Clear();
   }
   if(n%4==0)yield return null;if(n%600==0)Log("KOERPER | "+Z(zeitlauf)+" s, "+treffer+" Treffer, "+figuren.Count+" Figuren, "+karren.Count+" Karren");
  }
  File.WriteAllText(Path.Combine(report,"koerper.csv"),csv.ToString());blick.Dispose();Log("KOERPER | Ende, "+proben+" Proben, "+treffer+" in etwas Sichtbarem ("+feld+" im Getreide nicht gezählt), "+paare+" ineinander");Application.Quit(treffer+paare==0?0:2);
 }
}
}
