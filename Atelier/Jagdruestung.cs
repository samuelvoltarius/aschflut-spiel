using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Aschflut {
// Rigid pieces follow the sampled model frame, not the FBX edit-bone axes.
// They have no influence on the base garment, its save data or the pose.
public sealed class Jagdruestung : IDisposable {
 readonly Spielerin held;
 readonly Skelett rig;
 readonly int brust;
 readonly bool npcPassform;
 internal string beruf;
 readonly Garnitur[] fach=new Garnitur[3];
 Spiegel spiegel;
 bool beendet;
 static readonly int Puls=Shader.PropertyToID("_Jagdzeit"),Nass=Shader.PropertyToID("_Jagdregen");

 enum Gelenk { Rumpf, Taille, Kreuz, Schoss, Schulter, Aufsatz, Unterarm, Wade, Schuh }
 sealed class Stueck {
    public MeshRenderer netz;
    public Mesh mesh;
    public Vector3[] bodenpunkte;
    public int knochen,ende,seite,huefte,hand;
    public float zuletzt=float.NaN,auslenkung,tempo;
    public Gelenk gelenk;
    public Quaternion achsen;
 }
 sealed class Garnitur {
    public readonly List<Stueck> teile=new List<Stueck>(9);
    public int rezept,rang,frisur,muster;
    public Transform wurzel;
    public Material metall;
    public Reisekleid tuch;
    public Color farbe;
    public bool ray;
 }
 public Jagdruestung(Spielerin h,bool npcPassform=false){
    held=h??throw new ArgumentNullException(nameof(h));this.npcPassform=npcPassform;
    rig=h.rig;brust=rig.mass.nr["spine_03"];
 }
 public void Anlegen(Fund gewand,Fund armreif,Fund stiefel){
    if(beendet)return;
    Tausche(0,gewand);Tausche(1,armreif);Tausche(2,stiefel);
    Tick(held.zeit);
 }
 // Dasselbe über viele Bilder verteilt; die Formen rechnet ein Nebenfaden. Nur für Körper, die noch niemand sieht.
 internal System.Collections.IEnumerator AnlegenLauf(Fund[] f){
    for(int i=0;i<3&&!beendet;i++)using(var l=TauscheLauf(i,f[i],true))while(l.MoveNext())yield return null;
    if(!beendet)Tick(held.zeit);
 }
 void Tausche(int slot,Fund fund){using(var l=TauscheLauf(slot,fund,false))while(l.MoveNext()){}}
 public void Schatten(Spiegel glanz){
    if(beendet)return;
    if(spiegel!=glanz){
       if(spiegel!=null)foreach(var g in fach)if(g!=null)spiegel.Vergiss(g.wurzel);
       spiegel=glanz;
    }
    foreach(var g in fach)if(g!=null)Binde(g);
 }
 void Binde(Garnitur g){
    if(spiegel==null)return;
    if(g.tuch!=null&&!spiegel.Registriert(g.tuch.netz))spiegel.Objekt(g.tuch.netz,g.farbe);
    foreach(var a in g.teile)if(!spiegel.Registriert(a.netz))spiegel.Objekt(a.netz,g.farbe);
 }
 IEnumerator<int> TauscheLauf(int slot,Fund fund,bool verteilt){
    int id=fund?.schmuck??0;
    if(id<1||id>9||(id-1)%3!=slot)id=0;
    int rang=Clamp(fund?.up??0,0,3);int muster=Ruestungsmuster.Von(fund);
    var alt=fach[slot];
    if(alt==null?id==0:alt.rezept==id&&alt.rang==rang&&(slot!=0||alt.frisur==held.frisur&&alt.muster==muster))yield break;
    Entferne(alt);fach[slot]=null;
    if(id==0)yield break;
    int serie=(id-1)/3;
    string name=(serie==0?"Glutpanzer":serie==1?"Nebelflügel":"Kronenhirsch")
                  +(slot==0?" · Kürass":slot==1?" · Armreifen":" · Stiefel");
    var g=fach[slot]=new Garnitur{rezept=id,rang=rang,muster=muster,frisur=held.frisur,wurzel=Daten.Gruppe(name,held.ort).transform};
    g.metall=new Material(Daten.Effekt("Jagdmetall")){name=name};
    g.metall.SetFloat("_Jagdserie",serie);
    g.metall.SetFloat("_Jagdrang",rang);
    g.farbe=Daten.Farbe(serie==0?0x654643:serie==1?0x6097ab:0x916a3e).linear;
    void StueckMontieren(Jagdform form,Gelenk art,int seite,string ort,string ende){
       string s=seite>0?"_r":seite<0?"_l":"";
       var a=new Stueck{gelenk=art,seite=seite,knochen=rig.mass.nr[art==Gelenk.Schoss?ort:ort+s],achsen=Quaternion.identity};
       if(art==Gelenk.Schoss){
          a.huefte=rig.mass.nr["thigh"+s];a.ende=rig.mass.nr["calf"+s];a.hand=rig.mass.nr["hand"+s];
       }else if(ende!=null){
          a.ende=rig.mass.nr[ende+s];
          Vector3 oben=(Daten.V(rig.mass.rest,3*a.knochen)-Daten.V(rig.mass.rest,3*a.ende)).normalized;
          a.achsen=Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward,oben),oben);
       }
       var obj=Daten.Gruppe(art+s,g.wurzel);
       obj.layer=held.rig.haut.gameObject.layer;
       a.mesh=form.Giessen(name+" · "+obj.name,seite<0);Zunftstoff.Faerben(a.mesh,beruf);
       if(npcPassform&&art==Gelenk.Rumpf){
          // NPC fit: increase side clearance near the underarms, without
          // changing the player's shared armor or translating any bones.
          var punkte=a.mesh.vertices;
          for(int i=0;i<punkte.Length;i++){
            var v=punkte[i];float seiten=SmoothStep(0,1,InverseLerp(.10f,.15f,Abs(v.x)));
            float oben=SmoothStep(0,1,InverseLerp(.06f,.15f,v.y));
            v.x+=Sign(v.x)*.028f*seiten*oben;punkte[i]=v;
          }
          a.mesh.vertices=punkte;a.mesh.RecalculateNormals();a.mesh.RecalculateBounds();
       }
       obj.AddComponent<MeshFilter>().sharedMesh=a.mesh;
       a.netz=obj.AddComponent<MeshRenderer>();a.netz.sharedMaterial=g.metall;
       a.netz.shadowCastingMode=ShadowCastingMode.TwoSided;
       a.netz.lightProbeUsage=LightProbeUsage.Off;a.netz.reflectionProbeUsage=ReflectionProbeUsage.Off;
       g.teile.Add(a);
    }
    Jagdform Entwurf(Gelenk art,int punkte){
       var form=new Jagdform(serie,rang,held.id,held.frisur,punkte){arbeit=beruf!=null};
       switch(art){
          case Gelenk.Rumpf:form.Harnisch();form.RangzeichenBrust();form.FundzeichenBrust(muster);break;
          case Gelenk.Taille:form.Bauch();break;
          case Gelenk.Kreuz:form.Kreuz();break;
          case Gelenk.Schoss:form.Schoss();break;
          case Gelenk.Schulter:form.Schulter();break;
          case Gelenk.Aufsatz:form.Aufsatz();break;
          case Gelenk.Unterarm:form.Schiene(false);break;
          case Gelenk.Wade:form.Schiene(true);break;
          case Gelenk.Schuh:form.Spann();break;
       }
       return form;
    }
    var plan=new List<(Gelenk art,int punkte,string ort,string ende)>();
    void Fertigen(Gelenk art,int punkte,string ort,string ende=null)=>plan.Add((art,punkte,ort,ende));
    bool fertig=false;try{
    if(slot==0){
       if(verteilt){var karte=Reisekleid.Feldkarte(rig);yield return 0;var t=System.Threading.Tasks.Task.Run(()=>new Reisekleid(held,serie,beruf,karte));while(!t.IsCompleted)yield return 0;g.tuch=t.Result;}
       else g.tuch=new Reisekleid(held,serie,beruf,null);
       g.tuch.Naehen(g.wurzel,g.metall);if(verteilt)yield return 0;
       Zunftstoff.Faerben(g.tuch.netz.sharedMesh,beruf);
       Fertigen(Gelenk.Rumpf,25000,"spine_03");
       Fertigen(Gelenk.Taille,9900,"spine_02");
       if(serie==0){
          Fertigen(Gelenk.Kreuz,760,"pelvis");
          Fertigen(Gelenk.Schoss,1950,"pelvis");
       }
       Fertigen(Gelenk.Schulter,6200,"upperarm","lowerarm");
       if(beruf==null)Fertigen(Gelenk.Aufsatz,3600,"upperarm","lowerarm");
    }
    if(slot==1)Fertigen(Gelenk.Unterarm,8200,"lowerarm","hand");
    if(slot==2){
       if(beruf==null)Fertigen(Gelenk.Wade,9800,"calf","foot"); // unter dem Strumpf der Berufskleidung stand nur der Rand der Schiene durch
       Fertigen(Gelenk.Schuh,3250,"foot");
    }
    foreach(var x in plan){
       Jagdform form;if(verteilt){var t=System.Threading.Tasks.Task.Run(()=>Entwurf(x.art,x.punkte));while(!t.IsCompleted)yield return 0;form=t.Result;}else form=Entwurf(x.art,x.punkte);
       if(x.art==Gelenk.Rumpf||x.art==Gelenk.Taille||x.art==Gelenk.Kreuz)StueckMontieren(form,x.art,0,x.ort,x.ende);
       else for(int s=-1;s<=1;s+=2){StueckMontieren(form,x.art,s,x.ort,x.ende);if(verteilt)yield return 0;}
       if(verteilt)yield return 0;
    }
    fertig=true;}finally{if(!fertig&&fach[slot]==g){Entferne(g);fach[slot]=null;}} // abgebrochen: kein halbes Stück im Vorrat
    Binde(g);
 }

 // Nur die lose Überschicht des bisherigen Schnitts wechselt mit dem
 // Rumpfteil. Inventar, Zustand und die darunter getragene Kleidung bleiben.
 System.Collections.Generic.List<Renderer> gesaeumt;
 void Schleppe(bool ersetzt){
    if(!ersetzt){
       if(gesaeumt!=null){
          foreach(var r in gesaeumt)if(r)r.forceRenderingOff=false;
          gesaeumt=null;
       }
       return;
    }
    if(held.gewebe==null||gesaeumt!=null)return;
    gesaeumt=new System.Collections.Generic.List<Renderer>(5);
    foreach(var b in held.gewebe.bahnen){
       var r=b.ausgabe;if(!r||r.forceRenderingOff)continue;
       gesaeumt.Add(r);r.forceRenderingOff=true;
    }
    // Ganz unter Ärmel und Hose getragen: Oberarmbänder, Schenkelriemen, Halter und Strumpfspitze.
    // Unsichtbar sind sie dort ohnehin, bei weiten Schritten stachen sie durch das Tuch.
    if(beruf==null)foreach(var r in held.ort.GetComponentsInChildren<Renderer>(true)){
       string n=r.name;if(r.forceRenderingOff)continue;
       if(!(n.StartsWith("Ärmelband")&&n.EndsWith("oben"))&&!n.StartsWith("Oberer Riemen")&&!n.StartsWith("Unterer Riemen")&&!n.StartsWith("Passform Vorderer Halter")&&!n.StartsWith("Passform Seitlicher Halter")&&!n.StartsWith("Passform Spitzenband"))continue;
       gesaeumt.Add(r);r.forceRenderingOff=true;
    }
 }

 // The immutable support envelope is built lazily once for a worn player shoe.
 // Within each x/z cell only the lowest actual mesh point can support the shoe.
 static Vector3[] Sohlenpunkte(Mesh mesh){
    var gitter=new Dictionary<long,Vector3>();
    foreach(var p in mesh.vertices){
       int x=FloorToInt(p.x/.035f),z=FloorToInt(p.z/.035f);long k=((long)x<<32)^(uint)z;
       if(!gitter.TryGetValue(k,out var alt)||p.y<alt.y)gitter[k]=p;
    }
    var aus=new Vector3[gitter.Count];gitter.Values.CopyTo(aus,0);return aus;
 }
 // Actor-space equivalent of the real vertical gap, evaluated before the IK
 // changes the ankle. Returns null when this visible shoe is not equipped.
 public float? SchuhBodenabstand(int seite,Func<Vector2,float> boden){
    if(beendet||boden==null||seite<0||seite>1||!held.lagen[5])return null;
    var g=fach[2];if(g==null||g.wurzel==null||!g.wurzel.gameObject.activeInHierarchy)return null;
    float auf=held.ort.TransformVector(Vector3.up).y;if(auf<.3f)return null;
    foreach(var a in g.teile){
       if(a.gelenk!=Gelenk.Schuh||a.seite!=(seite==0?-1:1)||a.netz==null||!a.netz.enabled||a.netz.forceRenderingOff||!a.netz.gameObject.activeInHierarchy)continue;
       var q=rig.drehung[a.knochen]*a.achsen;
       // The lower envelope is only valid while local shoe-up still points up.
       // Unusual inverted poses retain the established support path.
       if(held.ort.TransformVector(q*Vector3.up).y<=.15f)return null;
       if(a.bodenpunkte==null)a.bodenpunkte=Sohlenpunkte(a.mesh);
       float tief=float.PositiveInfinity;var p=rig.stelle[a.knochen]+Vector3.up*rig.hoehe;
       foreach(var v in a.bodenpunkte){var welt=held.ort.TransformPoint(p+q*v);float y=boden(new Vector2(welt.x,-welt.z));if(float.IsNaN(y)||float.IsInfinity(y))return null;tief=Min(tief,welt.y-y);}
       return float.IsInfinity(tief)?(float?)null:tief/auf;
    }
    return null;
 }
 public void Tick(float zeit){
    if(beendet)return;
    Schleppe(fach[0]?.tuch!=null&&held.lagen[0]);
    var q=rig.drehung[brust];
    Vector3 hub=Vector3.up*rig.hoehe;
    for(int i=0;i<fach.Length;i++){
       var g=fach[i];if(g==null)continue;
       bool an=i==0?held.lagen[0]:i==1?held.armreif:held.lagen[5];
       if(g.wurzel.gameObject.activeSelf!=an)g.wurzel.gameObject.SetActive(an);
       if(!an)continue;
       bool ray=spiegel!=null&&spiegel.aktiv;
       if(ray!=g.ray){
          if(ray)g.metall.EnableKeyword("ASCH_DXR");else g.metall.DisableKeyword("ASCH_DXR");
          g.ray=ray;
       }
       g.metall.SetFloat(Puls,zeit);
       g.metall.SetFloat(Nass,Clamp01(held.wetter.regen));
       foreach(var a in g.teile){
          var p=rig.stelle[a.knochen];var rot=rig.drehung[a.knochen]*a.achsen;
          if(a.gelenk==Gelenk.Schoss){
             // Each leaf swings from a short pin at the hip. The leg opens
             // it on contact. Its return is damped and has a hard stop.
             var lokal=Quaternion.Inverse(rot);
             Vector3 bein=lokal*(rig.stelle[a.ende]-rig.stelle[a.huefte]).normalized;
             Vector3 hand=lokal*(rig.stelle[a.hand]-p);
             float anschlag=Max(0,-bein.z*32)+4*Max(0,bein.x*a.seite-.12f);
             float ziel=anschlag+Max(0,bein.z-.13f)*4.7f;
             float dt=zeit-a.zuletzt;a.zuletzt=zeit;
             if(!(dt>=0&&dt<.19f)){a.auslenkung=ziel;a.tempo=0;}
             else if(dt>0){
                a.auslenkung=SmoothDamp(a.auslenkung,ziel,ref a.tempo,.115f,130,dt);
                if(a.auslenkung<anschlag){a.auslenkung=anschlag;a.tempo=0;}
             }
             Vector3 bolzen=new Vector3(a.seite*.129f,.076f,-.13f);
             p+=rot*bolzen;
             rot*=Quaternion.AngleAxis(a.auslenkung,Vector3.right);
             p-=rot*bolzen;
             // The outer edge slides along the belt when the bracer
             // sweeps back or the knee rises past the waist.
             float arm=SmoothStep(0,1,InverseLerp(-.006f,-.089f,hand.z))
                      *SmoothStep(0,1,InverseLerp(.17f,.07f,hand.y))
                      *SmoothStep(0,1,InverseLerp(.339f,.249f,Abs(hand.x)));
             float knien=SmoothStep(0,1,InverseLerp(.05f,.70f,bein.y));
             float schwenk=Max(arm*(6+8*held.id),knien*(14+4*held.id));
             rot*=Quaternion.AngleAxis(a.seite*schwenk,Vector3.up);
          }else if(a.gelenk==Gelenk.Schulter||a.gelenk==Gelenk.Aufsatz){
             // The lames slide up the deltoid once the free play is exhausted.
             // Use the arm direction without transferring its axial twist.
             Vector3 d=Quaternion.Inverse(q)*(rig.stelle[a.ende]-p).normalized;
             float winkel=Acos(Clamp(-d.y,-1,1));
             float heben=SmoothStep(0,1,InverseLerp(.16f,1.97f,winkel));
             float kippen=Max(0,winkel*Rad2Deg-24*(1-.4f*Abs(d.z)));
             Vector3 achse=Vector3.Cross(Vector3.down,d);
             if(achse.sqrMagnitude<.000001f)achse=Vector3.forward*a.seite;
             rot=q*Quaternion.AngleAxis(kippen,achse);
             p+=q*new Vector3(a.seite*(.004f+.017f*heben),.006f+.018f*heben,-.002f);
             if(a.gelenk==Gelenk.Aufsatz&&g.rezept<=3){
                // The crest rides on an outer track and counter-rotates.
                // A fixed crest would pass through the temple on a high cut.
                float weg=SmoothStep(0,1,InverseLerp(.43f,1.97f,winkel));
                float oben=SmoothStep(0,1,InverseLerp(1.95f,2.50f,winkel));
                var fuss=new Vector3(a.seite*.065f,.035f,-.006f);
                var schiene=new Vector3(a.seite*(.059f*weg+.006f*oben),-.068f*weg-.033f*oben,0);
                p+=rot*(fuss+schiene);
                rot*=Quaternion.AngleAxis(-a.seite*(79*weg+8*oben),Vector3.forward);
                p-=rot*fuss;
             }
          }
          a.netz.transform.SetLocalPositionAndRotation(p+hub,rot);
       }
    }
 }
 void Entferne(Garnitur g){
    if(g==null)return;
    spiegel?.Vergiss(g.wurzel);
    if(g.wurzel){g.wurzel.gameObject.SetActive(false);Daten.Entferne(g.wurzel.gameObject);}
    foreach(var a in g.teile)Daten.Entferne(a.mesh);
    g.tuch?.Dispose();Daten.Entferne(g.metall);
 }
 public void Dispose(){
    if(beendet)return;
    beendet=true;Schleppe(false);
    foreach(var g in fach)Entferne(g);
    spiegel=null;
 }
}
}
