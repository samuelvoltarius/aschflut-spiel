using System;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Aschflut {
// Friedliche Tiere haben weder Einträge als Gegner noch Spielstandsdaten.
// Die Beobachterlogik lebt länger als ihre sichtbare Darstellung.
public sealed partial class Talfauna:IDisposable {
 public Action<Vector3> Ruf;
 public Action<int,Vector3,float,int,float> Spur;
 readonly Transform wurzel;
 readonly TalfaunaNetz[] netze;
 readonly TalfaunaTal tal;
 readonly Fahrt platzFahrt;readonly Gebiet platzGebiet;
 public void Klima(float regen,float wind,float temperatur,float sonne,float vorzeichen=0){
    if(tal==null)return;
    tal.Vorzeichen=vorzeichen;zugabeRegen=regen;zugabeTemp=temperatur;
    tal.SetzeWetter(regen,wind,temperatur,sonne);
 }
 readonly Wildspur wildspur;
 readonly Bild[] bilder;
 readonly Material stoff;
 bool beendet,strahlen,grossVersucht;
 float diagWarte;
 string diagLetzt;
 Spiegel spiegel;
 static readonly int artID=Shader.PropertyToID("_Talart"),stufeID=Shader.PropertyToID("_TalStufe"),mischID=Shader.PropertyToID("_TalMisch");
 sealed class Bild {
    public Transform ort;
    public Transform[] gelenke;
    public TalfaunaPose pose;
    public SkinnedMeshRenderer nah,fern;
    public MaterialPropertyBlock block;
    public bool weit;
    public float misch;
 }
 // nurTier: In der gemeinsamen Welt gibt es keine Wildtiere, nur die Tiere der Wildhüter (Netztier.cs).
 public Talfauna(Fahrt f,Transform parent,bool nurTier=false){
    if(f==null||f.g==null)return;
    // In den übrigen Gebieten leben keine Wildtiere; dort zeigt Talfauna nur den Gefährten des Wildhüters.
    if(!f.g.Bruch||nurTier){wurzel=Daten.Gruppe("Tiergefährte",parent).transform;stoff=new Material(Daten.Effekt("Talfauna")){name="Talfauna · Feder und Fell"};bilder=new Bild[0];platzGebiet=f.g;return;}
    wurzel=Daten.Gruppe("Wildtiere · Glockenbruch",parent).transform;
    netze=TalfaunaNetz.Lade();
    stoff=new Material(Daten.Effekt("Talfauna")){name="Talfauna · Feder und Fell"};
    tal=new TalfaunaTal(f,Sperre);
    wildspur=new Wildspur(f,tal);
    bilder=new Bild[tal.tiere.Count];
    GrossAnlegen(f);
    platzFahrt=f;platzGebiet=f.g;f.PlatzAnzeigen+=PlatzTiere;
 }
 static bool Sperre(Vector3 a,Vector3 b,float r){
    var d=b-a;float n=d.magnitude;
    return n>.0001f&&Physics.SphereCast(a,r,d/n,out _,n,1<<27,QueryTriggerInteraction.Ignore);
 }
 public void Schatten(Spiegel glanz){
    if(beendet||wurzel==null||spiegel==glanz)return;
    spiegel?.Vergiss(wurzel);spiegel=glanz;GrossSchatten();
    if(glanz==null)return;
    for(int i=0;i<bilder.Length;i++)if(bilder[i]!=null)Anmelden(bilder[i],tal.tiere[i].art);
 }
 static readonly bool mitTieren=Ablauf.Flag("--strahlen-tiere");
 void Anmelden(Bild b,int art){
    // Raben und Hasen bleiben aus der Strahlenstruktur (O178): Alle zusammen angemeldet hängen unter D3D12 die Karte auf,
    // einzeln und in kleinen Gruppen nicht. Mit --strahlen-tiere lässt sich der Absturz nachstellen.
    if(spiegel==null||art==2||!mitTieren)return;
    var c=Daten.Farbe(art==0?0x2a2b33:0x9c7951).linear;
    spiegel.Objekt(b.nah,c,true);spiegel.Objekt(b.fern,c,true);
 }
 Bild Erstelle(TalfaunaTier tier,bool weit){
    int art=tier.art;
    var nah=netze[art*2];
    var b=new Bild{weit=weit,pose=new TalfaunaPose(art,nah.nr,nah.bind),block=new MaterialPropertyBlock()};
    b.block.SetVector(artID,new Vector4(art,tier.ton,tier.nr%3,tier.mass));
    b.ort=Daten.Gruppe(nah.mesh.name,wurzel).transform;
    b.ort.localScale=Vector3.one*tier.mass;
    b.gelenke=new Transform[nah.bind.Length];
    for(int i=0;i<nah.bind.Length;i++){
       var p=b.gelenke[i]=Daten.Gruppe(nah.namen[i],b.ort).transform;
       p.localPosition=nah.bind[i];
    }
    SkinnedMeshRenderer Modell(TalfaunaNetz m,bool an){
       var o=Daten.Gruppe(m.fern?"Ferne":"Nähe",b.ort);
       o.layer=28;
       var r=o.AddComponent<SkinnedMeshRenderer>();
       r.sharedMesh=m.mesh;r.sharedMaterial=stoff;r.rootBone=b.ort;r.bones=b.gelenke;
       r.quality=SkinQuality.Bone2;r.localBounds=m.mesh.bounds;
       r.shadowCastingMode=art==2?ShadowCastingMode.Off:ShadowCastingMode.On;
       r.receiveShadows=true;r.updateWhenOffscreen=true;r.skinnedMotionVectors=false;
       r.SetPropertyBlock(b.block);r.enabled=an;
       return r;
    }
    b.nah=Modell(nah,!weit);
    if(art!=2)b.fern=Modell(netze[art*2+1],weit);
    Anmelden(b,art);
    return b;
 }
 public void Tick(Fahrt f,Camera cam,float dt){
    if(beendet||wurzel==null||f==null||f.g!=platzGebiet||!cam)return;
    bool dxr=spiegel!=null&&spiegel.aktiv;
    if(strahlen!=dxr){
       strahlen=dxr;
       if(dxr)stoff.EnableKeyword("ASCH_DXR");else stoff.DisableKeyword("ASCH_DXR");
    }
    if(tal==null){if((f.BegleiterKoerper!=null||f.NetzTierbilder.Count>0)&&!grossVersucht){grossVersucht=true;GrossAnlegen(f);}if(grossVersucht)GrossTick(f,cam.transform.position,dt);return;}
    tal.Schritt(f,dt);
    // Nur im Spieltest und höchstens alle 10 s, nur bei geänderter Lage der nahen Gruppe.
    if(Ablauf.Test&&dt>0&&(diagWarte-=dt)<=0){
       diagWarte=10f;
       var s=tal.NahDiagnose(f.p.ort,20f);
       if(s!=null&&s!=diagLetzt){diagLetzt=s;Ablauf.Log(s);}
    }
    if(Weltzeit.Szenenphase<0)wildspur?.Tick(f,cam,dt);else wildspur?.Verbergen(); // Tiere, die nur in einer Szene im Bild sind, gelten nicht als beobachtet
    ZugabeTick(f,cam,dt);
    var auge=cam.transform.position;
    GrossTick(f,auge,dt);
    for(int i=0;i<bilder.Length;i++){
       var t=tal.tiere[i];var b=bilder[i];
       if(t.fort){if(b!=null&&b.ort.gameObject.activeSelf)b.ort.gameObject.SetActive(false);continue;}
       var ort=f.g.Szene(t.ort,t.hoch);
       if(dt>0&&t.art<2&&t.hoch<=0&&!(t.fliegt&&t.unterwegs))Spur?.Invoke(5000+i,ort,dt,t.art==0?3:4,t.mass);
       float weg=(ort-auge).sqrMagnitude;
       bool lebt=b!=null&&b.ort.gameObject.activeSelf;
       float grenze=(t.art==2?11.2f:t.art==1?29.6f:35.8f)+(lebt?2.36f:0);
       if(weg>grenze*grenze){
          if(lebt)b.ort.gameObject.SetActive(false);
          continue;
       }
       // Nah- und Fernmodell per Schirmraster überblenden; der Zustandswechsel liegt außen,
       // damit das Nahmodell beim Zurückgehen länger sichtbar bleibt.
       float dist=Sqrt(weg);
       bool weit=b!=null?b.weit:t.art!=2&&dist>=13f;
       float misch=t.art==2?0f:weit?SmoothStep(0f,1f,InverseLerp(10.2f,13.8f,dist)):SmoothStep(0f,1f,InverseLerp(11.83f,15.6f,dist));
       if(t.art!=2&&(weit?misch<=.0001f:misch>=.9999f))weit=!weit;
       if(b==null)b=bilder[i]=Erstelle(t,weit);
       if(!lebt)b.ort.gameObject.SetActive(true);
       bool wechsel=b.weit!=weit;
       if(wechsel)b.weit=weit;
       bool nahAn=misch<.9999f,fernAn=b.fern!=null&&misch>.0001f;
       if(b.nah.enabled!=nahAn)b.nah.enabled=nahAn;
       if(b.fern&&b.fern.enabled!=fernAn)b.fern.enabled=fernAn;
       bool mischWechsel=b.misch!=misch;b.misch=misch;
       if(lebt&&!wechsel&&!mischWechsel&&dt<=0)continue;
       b.pose.Stelle(t,f.g,wildspur!=null?wildspur.Regung(i):default(WildspurRegung));
       b.ort.SetPositionAndRotation(ort,b.pose.dreh);
       for(int j=0;j<b.gelenke.Length;j++)b.gelenke[j].SetLocalPositionAndRotation(b.pose.p[j],b.pose.q[j]);
       var block=b.block;
       block.SetFloat(mischID,misch);
       block.SetFloat(stufeID,0f);b.nah.SetPropertyBlock(block);
       if(b.fern){block.SetFloat(stufeID,1f);b.fern.SetPropertyBlock(block);}
       if(t.art==0){
          b.nah.SetBlendShapeWeight(0,b.pose.offen*100);
          if(b.fern)b.fern.SetBlendShapeWeight(0,b.pose.offen*100);
          if(t.ruft&&dt>0&&weg<24*24)Ruf?.Invoke(ort+b.pose.dreh*(b.pose.schnabel*t.mass));
       }
    }
 }
 void PlatzTiere(Fahrt f){
    if(beendet||f.g!=platzGebiet||!wurzel||!wurzel.gameObject.activeInHierarchy)return;
    for(int i=0;i<bilder.Length;i++){
      var b=bilder[i];var t=tal.tiere[i];
      if(t.art==2||b==null||!b.ort||!b.ort.gameObject.activeInHierarchy)continue;
      float r=(t.art==0?.23f:.20f)*t.mass;
      // Am Bild ist die Höhe der Flug- oder Sprungbahn bereits berücksichtigt.
      f.PlatzMerken(b.ort.position,r,(t.art==0?.56f:.41f)*t.mass,Fahrt.Richtung(t.winkel),.10f*t.mass);
    }
 }
 public void Sichern(Fahrt f){wildspur?.Sichern(f);tal?.Sichern(f);}
  public void Dispose(){
    if(beendet)return;
    if(platzFahrt!=null)platzFahrt.PlatzAnzeigen-=PlatzTiere;
    // Beim Entladen des Gebiets bleiben Kennung, Aufenthaltsort und Ziel im Kapitel erhalten.
    tal?.Sichern(platzFahrt);
    beendet=true;Ruf=null;Spur=null;wildspur?.Dispose();
    if(wurzel==null)return;
    spiegel?.Vergiss(wurzel);spiegel=null;
    if(wurzel){wurzel.gameObject.SetActive(false);Daten.Entferne(wurzel.gameObject);}
    if(platzFahrt!=null&&platzFahrt.Kleintiere==tal)platzFahrt.Kleintiere=null;
    GrossEnde();
    if(netze!=null)foreach(var n in netze)Daten.Entferne(n.mesh);
    Daten.Entferne(stoff);
 }
}
}

