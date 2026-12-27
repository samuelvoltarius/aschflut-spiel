using System;
using UnityEngine;
namespace Aschflut {
// A single expression timebase per performer. Gaze and closure are independent.
// Der schnelle Lidschluss, eine kurze Ruhe und das langsamere Öffnen werden
// getrennt angetrieben. Die Zeiten sind Animationswerte für diese Spielfigur.
public sealed class FalkBlick {
 struct Kanal {
  SkinnedMeshRenderer haut;
  int index;
  float alt;
  Kanal[] mit; // Netze, die dieselbe Form im gleichen Maß tragen (Hornhaut, Wimpern, Bart, Zähne)
  public Kanal(SkinnedMeshRenderer h,string name,bool pflicht,System.Collections.Generic.List<SkinnedMeshRenderer> andere):this(h,name,pflicht){
   if(!Da||andere==null)return;var l=new System.Collections.Generic.List<Kanal>();
   foreach(var x in andere){var k=new Kanal(x,name,false);if(k.Da)l.Add(k);}
   if(l.Count>0)mit=l.ToArray();
  }
  public Kanal(SkinnedMeshRenderer h,string name,bool pflicht=true){
   mit=null;
   if(!h||!h.sharedMesh){if(!pflicht){haut=null;index=-1;alt=-1f;return;}throw new InvalidOperationException("Gesichtsnetz fehlt bei "+name);}
   haut=h;alt=-1f;index=-1;
   var m=h.sharedMesh;
   for(int i=0;i<m.blendShapeCount;i++){
    string n=m.GetBlendShapeName(i);
    if(n==name||n.EndsWith("."+name,StringComparison.Ordinal)){index=i;break;}
   }
   if(index<0&&pflicht)throw new InvalidOperationException(h.name+" ohne Form "+name);
  }
  public bool Da=>haut&&index>=0;
  public void Setze(float w){
   if(!Da)return;
   w=float.IsNaN(w)?0f:Mathf.Clamp01(w);
   if(Mathf.Abs(w-alt)<.0008f)return;
   alt=w;haut.SetBlendShapeWeight(index,w*100f);
   if(mit!=null)for(int i=0;i<mit.Length;i++)mit[i].Setze(w);
  }
 }
 struct Iris {
  Kanal links,rechts,oben,unten;
  public Iris(SkinnedMeshRenderer h,System.Collections.Generic.List<SkinnedMeshRenderer> mit=null){
   links=new Kanal(h,"BlickLinks",true,mit);rechts=new Kanal(h,"BlickRechts",true,mit);
   oben=new Kanal(h,"BlickHoch",true,mit);unten=new Kanal(h,"BlickTief",true,mit);
  }
  public void Blick(float x,float y){links.Setze(-x);rechts.Setze(x);oben.Setze(y);unten.Setze(-y);}
 }
 Kanal deckel,eng,lachen;
 Kanal kiefer,breit,rund,schluss,brauen,sorge,brauen2,sorge2,bart;
 // Zusatzformen der neuen Köpfe (figurenbau, O118). Fehlen sie, ändert sich nichts.
 Kanal lidL,lidR,weit,zorn,nase,trauer,wangen;
 Iris l,r;
 readonly Lidschlag lider=new Lidschlag();float letzte;
 public float Schluss{get;private set;}
 public FalkBlick(GameObject model){
  SkinnedMeshRenderer gesicht=null,a=null,b=null;
  foreach(var h in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
   if(h.name=="Gesicht_und_Haende")gesicht=h;
   if(h.name=="Iris_L")a=h;if(h.name=="Iris_R")b=h;
  }
  // Nur Netze mit eigener Hornhaut führen ihre Gesichtsteile gemeinsam; die älteren bleiben, wie sie waren.
  System.Collections.Generic.List<SkinnedMeshRenderer> mit=null,horn=null;
  foreach(var h in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(h.name=="hornhaut")horn=new System.Collections.Generic.List<SkinnedMeshRenderer>{h};
  if(horn!=null){mit=new System.Collections.Generic.List<SkinnedMeshRenderer>();foreach(var h in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(h!=gesicht&&h.name!="Brauen_Augenwinkel")mit.Add(h);}
  var brauenmit=mit;if(mit!=null)foreach(var h in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(h.name=="Brauen_Augenwinkel"){mit=new System.Collections.Generic.List<SkinnedMeshRenderer>(brauenmit){h};}
  deckel=new Kanal(gesicht,"Lidschluss",true,mit);eng=new Kanal(gesicht,"BlickEng",true,mit);
  l=new Iris(a,horn);r=new Iris(b);
  lachen=new Kanal(gesicht,"Laecheln",false,mit); // optional: altes FBX ohne Form bleibt unverändert
  kiefer=new Kanal(gesicht,"Kiefer",false,mit);breit=new Kanal(gesicht,"Mundbreit",false,mit);rund=new Kanal(gesicht,"Mundrund",false,mit);schluss=new Kanal(gesicht,"Lippenschluss",false,mit);
  brauen=new Kanal(gesicht,"Brauenhoch",false,brauenmit);sorge=new Kanal(gesicht,"Sorge",false,brauenmit);
  foreach(var h in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(h.name=="Brauen_Augenwinkel"){brauen2=new Kanal(h,"Brauenhoch",false);sorge2=new Kanal(h,"Sorge",false);}
  lidL=new Kanal(gesicht,"Lidschluss_L",false,mit);lidR=new Kanal(gesicht,"Lidschluss_R",false,mit);weit=new Kanal(gesicht,"Augenweit",false,mit);nase=new Kanal(gesicht,"Naseruempfen",false,mit);
  trauer=new Kanal(gesicht,"Mundwinkeltief",false,mit);wangen=new Kanal(gesicht,"Wangenhoch",false,mit);zorn=new Kanal(gesicht,"Brauentief",false,mit);
  Probe(0,0,0,0);
 }
 public void Bart(SkinnedMeshRenderer h){bart=new Kanal(h,"Kiefer",false);}
 // Gesicht aus der lebendigen Schicht statt aus der festen Zeitschiene (Atelier/Leben.cs).
 public void Fuehren(Leben a){
  float m=a.Muehe,st=a.Stoss;float bx=Mathf.Lerp(a.BlickX,a.ZielX,a.Zielblick),by=Mathf.Lerp(a.BlickY,a.ZielY,a.Zielblick);
  float tief=Mathf.Clamp01(-by/16f),hoch=Mathf.Clamp01(by/13f);
  float zu=Mathf.Lerp(Mathf.Clamp01(.02f+.27f*tief-.05f*hoch+.10f*m+.32f*a.Lidschwere),1,a.Schluss*(1-.8f*m)); // im Schlag blinzelt niemand
  Probe(zu,bx/26f,by/20f,Mathf.Lerp(.5f*a.Eng,1,m));if(m<.01f){float offen=Mathf.Clamp01(.02f+.27f*tief-.05f*hoch+.32f*a.Lidschwere);Lider2(zu,Mathf.Lerp(offen,1,a.SchlussR));}
  float k=Mathf.Lerp(.02f+.72f*a.Kiefer,.03f+.38f*st,m);
  lachen.Setze(.75f*a.Laecheln*(1-m));kiefer.Setze(k);bart.Setze(k);breit.Setze(Mathf.Lerp(a.Breit,.75f,m));rund.Setze(a.Rund*(1-m));schluss.Setze(Mathf.Lerp(a.Lippenschluss,.9f*(1-st),m));
  float hebt=a.Brauen*(1-m),eng=Mathf.Lerp(a.Sorge*(1-a.Brauen),1,m);brauen.Setze(hebt);brauen2.Setze(hebt);
  // Mit eigener Zornform trägt die Sorge die Anstrengung nur noch zum kleinen Teil.
  float muehe=Mathf.Max(m,a.Schwerarbeit),angst=a.Furcht;if(zorn.Da)eng=Mathf.Lerp(eng,.25f*eng,muehe);
  sorge.Setze(eng);sorge2.Setze(eng);zorn.Setze(.65f*muehe*(1-angst));nase.Setze(.45f*muehe*(1-angst));
  weit.Setze(.7f*angst*(1-Schluss));wangen.Setze(.6f*a.Laecheln*(1-m)*(1-angst));trauer.Setze(.3f*a.muede*(1-a.Laecheln)*(1-m));
 }
 public void Tick(float zeit){
  float dt=Mathf.Clamp(zeit-letzte,0,.25f);letzte=zeit;lider.Tick(dt,0,0);
  Probe(lider.Links,lider.X/26f,lider.Y/20f,.06f);
 }
 // Eine Spur Ungleichheit der Lider beim Schlag, nur mit eigenen Lidformen
 void Lider2(float links,float rechts){if(!lidL.Da||!lidR.Da)return;float beide=Mathf.Min(links,rechts);deckel.Setze(beide);lidL.Setze(links-beide);lidR.Setze(rechts-beide);}
 public bool HatLaecheln=>lachen.Da;
 // Normiertes Lächelsignal 0..1 (Skelett.formen[1]); 0 setzt die Form zurück.
 public void Laechle(float w){lachen.Setze(w);}
 public void Probe(float zu,float x,float y,float schmal){
  Schluss=Mathf.Clamp01(zu);deckel.Setze(Schluss);lidL.Setze(0);lidR.Setze(0);eng.Setze(schmal*(1f-Schluss));
  // Combined shape weights remain convex even at a diagonal glance.
  float faktor=1f/Mathf.Max(1f,Mathf.Abs(x)+Mathf.Abs(y));
  l.Blick(x*faktor,y*faktor);r.Blick(x*faktor,y*faktor);
 }
}
}
