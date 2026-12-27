using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
namespace Aschflut {
// A cell is the coarse culling unit. Only visible silhouettes and nearby
// shadow casters reach the per-species draw lists. Footprints never swap LOD.
public sealed partial class Hain : IDisposable {
 sealed class Gruppe {
    public Mesh mesh;
    public Material stoff;
    public bool weich;
 }
 sealed class Art {
    public int typ;
    public float r,reaktion,breite,hoch,nah,mittel,ende,band0,band1,band2;
    public Vector3 farbe;
    public readonly Gruppe[][] zeichen=new Gruppe[3][];
    public readonly Matrix4x4[][] stapel=new Matrix4x4[3][],fest=new Matrix4x4[3][];
    public readonly MaterialPropertyBlock[] block=new MaterialPropertyBlock[3];
    public int[] menge=new int[3],mengeHart=new int[3];
    public bool weich,hart;
 }
 sealed class Baum {
    public Art art;
    public Matrix4x4 m;
    public Vector3 p,mmitte;
    public float faktor,reichweite,zuletzt=-40f;
    public int stufe=-1;
    public bool beruehrt,gefaellt,frei;
 }
 const float MaxWeite=1.18f/.69f;
 static readonly int LodAuge=Shader.PropertyToID("_LodAuge"),LodFov=Shader.PropertyToID("_LodFov"),
    LodNah=Shader.PropertyToID("_LodNah"),LodMittel=Shader.PropertyToID("_LodMittel"),LodEnde=Shader.PropertyToID("_LodEnde"),
    LodBand0=Shader.PropertyToID("_LodBand0"),LodBand1=Shader.PropertyToID("_LodBand1"),LodBand2=Shader.PropertyToID("_LodBand2"),
    LodHoch=Shader.PropertyToID("_LodHoch"),LodStufe=Shader.PropertyToID("_LodStufe"),Findling=Shader.PropertyToID("_Findling");
 static bool Weich(Material m){
    if(!m||!m.shader)return false;
    string n=m.shader.name;
    return n=="Aschflut/Hain"||n=="Aschflut/Wipfel";
 }
 sealed class Feld {
    public readonly List<Baum> gruppe=new List<Baum>();
    public Bounds grenzen;
    public float reichweite;
 }
 readonly Wiese wiese;
 public int Wiesenzellen=>wiese.Sichtbar;
 public int Wiesennah=>wiese.Nah;
 readonly Art[] arten;
 readonly List<Baum> rissorte=new List<Baum>();
 readonly List<Baum> hoehenorte=new List<Baum>();
 readonly List<Baum> windwurforte=new List<Baum>();
 readonly Feld[] felder;
 readonly Texture2D umriss;
 readonly Plane[] ebenen=new Plane[6];
 readonly Fahrt f;
 readonly Vector4[] spuren=new Vector4[12],kontakte=new Vector4[6];
 public int Nah{get;private set;}
 public int Mittel{get;private set;}
 public int Fern{get;private set;}
 public int Gesamt{get;private set;}
 public int Zellen{get;private set;}
 public int ZellenGesamt=>felder.Length;
 public int Zuege{get;private set;}
 public Hain(Fahrt f,Raum welt) {
    this.f=f;wiese=new Wiese();
    using var data=new BinaryReader(new GZipStream(File.OpenRead(Daten.Pfad("Wald2.gz")),CompressionMode.Decompress));
    if(data.ReadInt32()!=0x31444c57)throw new InvalidDataException("Waldformat");
    int n=data.ReadInt32();
    arten=new Art[n];
    umriss=new Texture2D(1024,1024,TextureFormat.RGBA32,true,true){
      name="Baumgrenze · Kronen",wrapMode=TextureWrapMode.Clamp,anisoLevel=1,filterMode=FilterMode.Trilinear};
    var gitter=new Dictionary<int,Feld>();
    for(int j=0;j<n;j++){
       var a=arten[j]=new Art{typ=data.ReadInt32(),r=data.ReadSingle(),reaktion=data.ReadSingle(),
          breite=data.ReadSingle(),hoch=data.ReadSingle(),nah=data.ReadSingle(),mittel=data.ReadSingle(),ende=data.ReadSingle(),
          farbe=new Vector3(data.ReadSingle(),data.ReadSingle(),data.ReadSingle())};
       float rohEnde=a.ende;
       a.ende=Max(rohEnde*1.34f,rohEnde+14f);
       a.band0=Min(Clamp(.075f*a.nah,.6f,3.5f),.3f*Max(.05f,a.mittel-a.nah));
       a.band1=Min(Clamp(.08f*a.mittel,1f,6f),.3f*Max(.05f,Min(a.mittel-a.nah,a.ende-a.mittel)));
       a.band2=Min(Clamp(.11f*a.ende,2.5f,16f),.45f*Max(.05f,a.ende-a.mittel));
       for(int i=0;i<3;i++){
          int k=data.ReadInt32();
          var liste=a.zeichen[i]=new Gruppe[k];
          for(int l=0;l<k;l++){
             var m=welt.meshes[data.ReadInt32()];
             var stoff=welt.stoff[data.ReadInt32()];
             var bbox=m.bounds;
             if(i==2){var x=bbox.extents;x.z=x.x;bbox.extents=x;stoff.SetTexture("_Kronen",umriss);}
             bbox.Expand(a.typ==5?.13f:.89f);m.bounds=bbox;
             if(!stoff.enableInstancing)throw new InvalidDataException("Instanzen fehlen · "+stoff.name);
             liste[l]=new Gruppe{mesh=m,stoff=stoff};
          }
       }
       for(int i=0;i<3;i++){
          if(a.zeichen[i].Length==0){
             int alt=i==0?(a.zeichen[1].Length>0?1:2):i==1?(a.zeichen[0].Length>0?0:2):(a.zeichen[1].Length>0?1:0);
             if(a.zeichen[alt].Length>0)a.zeichen[i]=a.zeichen[alt];
          }
          foreach(var g in a.zeichen[i]){g.weich=Weich(g.stoff);if(g.weich)a.weich=true;else a.hart=true;}
       }
       int count=data.ReadInt32();
       for(int i=0;i<3;i++){
          a.stapel[i]=new Matrix4x4[count];a.fest[i]=new Matrix4x4[count];
          var bp=a.block[i]=new MaterialPropertyBlock();
          bp.SetFloat(LodNah,a.nah);bp.SetFloat(LodMittel,a.mittel);bp.SetFloat(LodEnde,a.ende);
          bp.SetFloat(LodBand0,a.band0);bp.SetFloat(LodBand1,a.band1);bp.SetFloat(LodBand2,a.band2);
          bp.SetFloat(LodHoch,a.hoch);bp.SetFloat(LodStufe,i);
          // Typ 5 umfasst Kies (r=.53) und die deutlich größeren Findlinge.
          // Nur deren Vorlage wurde beim Erzeugen zweimal gamma-kodiert.
          bp.SetFloat(Findling,a.typ==5&&a.r>.8f?1f:0f);
       }
       for(int k=0;k<count;k++){
          var p=new Vector3(data.ReadSingle(),data.ReadSingle(),data.ReadSingle());
          float d=data.ReadSingle(),s=data.ReadSingle();
          if(f.g.strasse!=null){
             var ort=new Vector2(p.x,-p.z);float ab=f.g.strasse.Abstand(ort,out _);
             if(ab<3.8f)continue;
             if(ab<18)p.y=f.g.Hoehe(ort)+(p.y-f.g.GrundHoehe(ort));
          }
          int hash=FloorToInt(p.x/10)*1024+FloorToInt(p.z/10);
          var tr=Matrix4x4.TRS(p,Quaternion.Euler(0,d*Rad2Deg,0),Vector3.one*s);
          var b=new Baum{p=p,m=tr,art=a,faktor=s,mmitte=p+Vector3.up*(s*a.hoch*.47f),
            reichweite=s*Sqrt(a.breite*a.breite+.33f*a.hoch*a.hoch)+.44f};
          if(!gitter.TryGetValue(hash,out var feld))gitter.Add(hash,feld=new Feld{grenzen=new Bounds(p,Vector3.zero)});
          feld.gruppe.Add(b);feld.reichweite=Max(feld.reichweite,(a.ende+.02f)*MaxWeite);
          feld.grenzen.Encapsulate(new Bounds(b.mmitte,new Vector3(a.breite*2*s+1,a.hoch*1.35f*s+1,a.breite*2*s+1)));
          Gesamt++;
       }
    }
    RegistriereBiotop(gitter);
    Waldwinkel(gitter);
    Jungwuchs(gitter);
    Hanginseln(gitter);
    Felsrisse(gitter);
    HoehenNischen(gitter);
    Weiherhaenge(gitter);
    RegistriereBiotop(gitter);
    umriss.SetPixelData(data.ReadBytes(1024*1024*4),0);umriss.Apply(true,true);
    felder=new Feld[gitter.Count];gitter.Values.CopyTo(felder,0);
    Ablauf.Log($"Bewuchs · {Gesamt} Instanzen aus {n} Vorlagen in {felder.Length} Zellen");
 }
 // Alle Instanzen, unabhängig von Kamera und LOD; spätere Wiederholung
 // ergänzt die lokal erzeugten Hänge und erhält dynamische Zustände.
 void RegistriereBiotop(Dictionary<int,Feld> gitter){
    if(!f.g.Bruch)return;
    var bio=f.Biotop;bio.BeginneBestand();
    foreach(var feld in gitter.Values)foreach(var b in feld.gruppe){
       var a=b.art;bool beere=a.typ==2&&a.farbe.x<.18f&&a.farbe.y>.15f&&a.farbe.z<.08f;
       bio.MeldePflanze(new Vector2(b.p.x,-b.p.z),a.typ,b.faktor,a.breite,beere);
    }
    bio.EndeBestand();
 }
 // Einzelne Jungbäume in der Nähe gefallenen Holzes, nur wo Weg, Boden und
 // andere feste Nutzungen genügend Platz lassen; keine neuen Stamm-Collider.
 void Jungwuchs(Dictionary<int,Feld> gitter){
    var baeume=new List<Art>();foreach(var a in arten)if((a.typ==0||a.typ==1)&&a.zeichen[0].Length>0)baeume.Add(a);
    if(baeume.Count==0)return;int n=0;
    for(int j=0;j<windwurforte.Count;j++){
       var holz=windwurforte[j];var ursprung=new Vector2(holz.p.x,-holz.p.z);
       for(int k=0;k<12;k++){
          float phi=k*2.399963f+j*.713f,r=1.4f+.13f*(k%5);var p=ursprung+new Vector2(Cos(phi),Sin(phi))*r;
          if(!f.g.Frei(p,.45f,false)||f.g.feld.Luft(p)<.7f)continue;
          float h=f.g.Hoehe(p);if(Abs(h-f.g.Hoehe(ursprung))>.35f)continue;
          bool frei=true;
          foreach(var w in f.g.roads)if(w.Breite(p)>-1.8f)frei=false;
          foreach(var s in f.g.shrines)if((s.P-p).sqrMagnitude<25f)frei=false;
          foreach(var s in f.g.spawn)if((s.P-p).sqrMagnitude<25f)frei=false;
          int gx=FloorToInt(p.x/10),gz=FloorToInt(-p.y/10);
          for(int ix=-1;ix<=1;ix++)for(int iz=-1;iz<=1;iz++)
             if(gitter.TryGetValue((gx+ix)*1024+gz+iz,out var feld))foreach(var alt in feld.gruppe){
                if(alt.art.typ!=0&&alt.art.typ!=1&&alt.art.typ!=6)continue;
                float x=alt.p.x-p.x,z=-alt.p.z-p.y;if(x*x+z*z<2.25f)frei=false;
             }
          if(!frei)continue;
          var art=baeume[(j+k)%baeume.Count];float sk=.22f+.02f*(j%3);var pos=f.g.Szene(p,-.04f);
          var matrix=Matrix4x4.TRS(pos,Quaternion.Euler(0,phi*Rad2Deg,0),Vector3.one*sk);
          var b=new Baum{p=pos,art=art,faktor=sk,m=matrix,mmitte=matrix.MultiplyPoint3x4(Vector3.up*(art.hoch*.47f)),
             reichweite=sk*Sqrt(art.breite*art.breite+.33f*art.hoch*art.hoch)+.44f};
          int hash=FloorToInt(pos.x/10)*1024+FloorToInt(pos.z/10);
          if(!gitter.TryGetValue(hash,out var neu))gitter.Add(hash,neu=new Feld{grenzen=new Bounds(pos,Vector3.zero)});
          neu.gruppe.Add(b);neu.reichweite=Max(neu.reichweite,(art.ende+.02f)*MaxWeite);
          neu.grenzen.Encapsulate(new Bounds(b.mmitte,new Vector3(art.breite*2*sk+1,art.hoch*1.35f*sk+1,art.breite*2*sk+1)));
          for(int i=0;i<3;i++){Array.Resize(ref art.stapel[i],art.stapel[i].Length+1);Array.Resize(ref art.fest[i],art.fest[i].Length+1);}
          n++;Gesamt++;Ablauf.Log($"Jungwuchs · {p.x:F1}, {p.y:F1} · Windwurf {ursprung.x:F1}, {ursprung.y:F1}");break;
       }
    }
    Ablauf.Log($"Jungwuchs · {n} von {windwurforte.Count} Windwürfen");
 }
 // Näherung für Schutz durch gewachsene Bäume. Kein Licht- oder Bodenchemietest.
 bool Geschuetzt(Dictionary<int,Feld> gitter,Vector2 p){
    int gx=FloorToInt(p.x/10),gz=FloorToInt(-p.y/10);
    for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
       if(gitter.TryGetValue((gx+x)*1024+gz+z,out var feld))foreach(var b in feld.gruppe){
          if((b.art.typ!=0&&b.art.typ!=1)||b.faktor<.5f)continue;
          float dx=b.p.x-p.x,dz=-b.p.z-p.y;if(dx*dx+dz*dz<25f)return true;
       }
    return false;
 }
 // Zwei abgegrenzte Hochlagen: schattige Senken im Westgrat, exponierter
 // Geröllgrat im Osten. Nur vorhandene Vorlagen und kein Weg-/Tier-Collider.
 void HoehenNischen(Dictionary<int,Feld> gitter){
    if(!f.g.Bruch||f.g.zones.Length<32)return;
    var busch=new List<Art>();var farn=new List<Art>();var stein=new List<Art>();
    foreach(var a in arten){
       if(a.typ==2)busch.Add(a);else if(a.typ==3)farn.Add(a);else if(a.typ==5&&a.r<.8f)stein.Add(a);
    }
    if(busch.Count==0||farn.Count==0||stein.Count==0)return;
    // Nach numerischem Szenentest vor der Granitkante bzw. auf der
    // offenen Flanke der Spaltenbrücke; nicht hinter der verdeckenden Kuppe.
    Vector2[] stellen={new Vector2(-78f,-118f),new Vector2(-99f,-150f),
       new Vector2(55f,-161f),new Vector2(53f,-162f)};
    var reserve=new HashSet<Art>();
    for(int j=0;j<stellen.Length;j++){
       int n=0,bs=0,fs=0,st=0;float hs=0,ss=0;
       for(int k=0;k<160&&n<12;k++){
          float phi=k*2.399963f+j*.731f,rad=.2f+2.6f*Sqrt((k+.5f)/160f);
          var p=stellen[j]+new Vector2(Cos(phi),Sin(phi))*rad;float h=f.g.Hoehe(p);
          float dx=(f.g.Hoehe(p+Vector2.right*.25f)-f.g.Hoehe(p-Vector2.right*.25f))*2f;
          float dz=(f.g.Hoehe(p+Vector2.up*.25f)-f.g.Hoehe(p-Vector2.up*.25f))*2f;
          float s=Sqrt(dx*dx+dz*dz);
          if(h<12||h>32||s>.9f||f.g.feld.Luft(p)<.7f)continue;
          bool frei=true;
          foreach(var weg in f.g.roads)if(weg.Breite(p)>-1.8f)frei=false;
          foreach(var stelle in f.g.shrines)if((stelle.P-p).sqrMagnitude<49f)frei=false;
          foreach(var gegner in f.g.spawn)if((gegner.P-p).sqrMagnitude<49f)frei=false;
          foreach(var alt in hoehenorte)if((new Vector2(alt.p.x,-alt.p.z)-p).sqrMagnitude<.36f)frei=false;
          if(!frei)continue;
          float umgebung=(f.g.Hoehe(p+Vector2.right*1.5f)+f.g.Hoehe(p-Vector2.right*1.5f)
             +f.g.Hoehe(p+Vector2.up*1.5f)+f.g.Hoehe(p-Vector2.up*1.5f))*.25f;
          // Mulden sind nur ein Standortindikator, keine gemessene Bodenfeuchte.
          bool mulde=umgebung-h>.10f;int w=(j*31+k*17)%10;var habitat=f.Biotop.Ort(p);
          List<Art> auswahl=h>26?(w<7?stein:busch):mulde&&w<3&&habitat.Feuchte>.22f&&habitat.Licht<.85f&&Geschuetzt(gitter,p)?farn:s>.7f&&w<6?stein:s>.55f&&w<4?stein:busch;
          // Beerensträucher nur als Standort-Analogie: Bodenchemie ist hier nicht erfasst.
          var a=auswahl==busch&&busch.Count>4?(h>26||habitat.Licht<.35f?busch[4]:busch[1]):auswahl[(j+k)%auswahl.Count];
          float sk=auswahl==stein?.60f+.05f*(k%5):auswahl==busch?.32f+.035f*(k%5):.42f+.04f*(k%5);
          float fuss=Clamp(.18f*sk,.07f,.14f),tief=h,hoch=h;
          for(int u=0;u<8;u++){
             float winkel=u*PI*.25f;float y=f.g.Hoehe(p+new Vector2(Cos(winkel),Sin(winkel))*fuss);
             tief=Min(tief,y);hoch=Max(hoch,y);
          }
          if(hoch-tief>.22f)continue;
          float wurzel=auswahl==stein?0:Clamp(sk*.045f,.012f,.04f);
          var pos=f.g.Szene(p,-wurzel);var normal=new Vector3(-dx,1,dz).normalized;
          var neigung=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(Vector3.up,normal),.35f);
          var matrix=Matrix4x4.TRS(pos,neigung*Quaternion.Euler(0,phi*Rad2Deg,0),Vector3.one*sk);
          var b=new Baum{p=pos,art=a,faktor=sk,m=matrix,mmitte=matrix.MultiplyPoint3x4(Vector3.up*(a.hoch*.47f)),
             reichweite=sk*Sqrt(a.breite*a.breite+.33f*a.hoch*a.hoch)+.44f};
          int hash=FloorToInt(pos.x/10)*1024+FloorToInt(pos.z/10);
          if(!gitter.TryGetValue(hash,out var feld))gitter.Add(hash,feld=new Feld{grenzen=new Bounds(pos,Vector3.zero)});
          feld.gruppe.Add(b);feld.reichweite=Max(feld.reichweite,(a.ende+.02f)*MaxWeite);
          feld.grenzen.Encapsulate(new Bounds(b.mmitte,new Vector3(a.breite*2*sk+1,a.hoch*1.35f*sk+1,a.breite*2*sk+1)));
          if(reserve.Add(a))for(int i=0;i<3;i++){
             Array.Resize(ref a.stapel[i],a.stapel[i].Length+48);Array.Resize(ref a.fest[i],a.fest[i].Length+48);
          }
          hoehenorte.Add(b);n++;Gesamt++;hs+=h;ss+=s;
          if(auswahl==busch)bs++;else if(auswahl==farn)fs++;else st++;
       }
       Ablauf.Log($"Höhennische · {j} · {stellen[j].x:F1}, {stellen[j].y:F1} · {n} · Busch {bs} Farn {fs} Stein {st} · Höhe {(n>0?hs/n:0):F1} m · Steigung {(n>0?ss/n:0):F2}");
    }
 }
 // Kleine Pflanzenpolster und Geröll an den steileren, erdgetragenen
 // Schilfhainer Kanten. Die Höhen stammen aus dem gleichen Feld wie der Boden.
 void Felsrisse(Dictionary<int,Feld> gitter){
    if(!f.g.Bruch||f.g.zones.Length<32)return;
    var busch=new List<Art>();var farn=new List<Art>();var stein=new List<Art>();
    foreach(var a in arten){
       if(a.typ==2)busch.Add(a);else if(a.typ==3)farn.Add(a);
       else if(a.typ==5&&a.r<.8f)stein.Add(a);
    }
    if(busch.Count==0||farn.Count==0||stein.Count==0)return;
    // Vorderhang des Schilfhains: diese Standorte liegen vor der Kuppe,
    // nicht auf deren aus dem Tal verdeckter Rückseite.
    Vector2[] stellen={new Vector2(125.8f,79.7f),new Vector2(128.7f,76.4f),new Vector2(131.7f,78.2f),
       new Vector2(127.5f,80.8f),new Vector2(133f,82f),new Vector2(135.5f,84.5f)};
    var reserve=new HashSet<Art>();
    for(int j=0;j<stellen.Length;j++){
       int n=0;float hs=0,ss=0;
       for(int k=0;k<160&&n<12;k++){
          // Niedrige Ränge nicht zuerst im Zentrum häufen: eine deterministische
          // Permutation verteilt die ersten akzeptierten Punkte über die Insel.
          int platz=(k*67+j*23)%160;
          float phi=platz*2.399963f+j*.731f,rad=.2f+1.55f*Sqrt((platz+.5f)/160f);
          var p=stellen[j]+new Vector2(Cos(phi),Sin(phi))*rad;float h=f.g.Hoehe(p);
          float dx=(f.g.Hoehe(p+Vector2.right*.25f)-f.g.Hoehe(p-Vector2.right*.25f))*2f;
          float dz=(f.g.Hoehe(p+Vector2.up*.25f)-f.g.Hoehe(p-Vector2.up*.25f))*2f;
          float s=Sqrt(dx*dx+dz*dz);
          if(h<1.6f||h>12||s<.35f||s>1.6f||f.g.feld.Luft(p)<.35f)continue;
          bool frei=true;
          foreach(var weg in f.g.roads)if(weg.Breite(p)>-2f)frei=false;
          foreach(var stelle in f.g.shrines)if((stelle.P-p).sqrMagnitude<49f)frei=false;
          foreach(var gegner in f.g.spawn)if((gegner.P-p).sqrMagnitude<49f)frei=false;
          if(!frei)continue;
          float umgebung=(f.g.Hoehe(p+Vector2.right*1.5f)+f.g.Hoehe(p-Vector2.right*1.5f)
             +f.g.Hoehe(p+Vector2.up*1.5f)+f.g.Hoehe(p-Vector2.up*1.5f))*.25f;
          bool mulde=umgebung-h>.08f;var habitat=f.Biotop.Ort(p);
          int w=(j*31+k*17)%10;
          // Farn nur in modellhaft geschützten Mulden; lichte Ränder tragen
          // niedrige Beerensträucher, ohne ungemessene Bodenchemie zu behaupten.
          var auswahl=w<4?busch:w<7&&mulde&&habitat.Feuchte>.22f&&habitat.Licht<.85f&&Geschuetzt(gitter,p)?farn:w<7?busch:stein;
          var a=auswahl==busch&&busch.Count>4?busch[habitat.Licht<.35f?4:1]:auswahl[(j+k)%auswahl.Count];
          float sk=auswahl==stein?.70f+.05f*(k%5):auswahl==busch?.46f+.04f*(k%5):.53f+.04f*(k%5);
          // Nur den Wurzelpunkt leicht einbetten; der Rand darf nicht als
          // starre Bodenscheibe die gesamte Pflanze unter den Hang drücken.
          float fuss=Clamp(.18f*sk,.08f,.16f),tief=h,hoch=h;
          for(int u=0;u<8;u++){
             float winkel=u*PI*.25f;
             float q=f.g.Hoehe(p+new Vector2(Cos(winkel),Sin(winkel))*fuss);
             tief=Min(tief,q);hoch=Max(hoch,q);
          }
          if(hoch-tief>.28f)continue;
          float wurzel=auswahl==stein?0:Clamp(sk*.045f,.015f,.045f);
          var pos=f.g.Szene(p,-wurzel);
          var normal=new Vector3(-dx,1f,dz).normalized;
          var neigung=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(Vector3.up,normal),.45f);
          var matrix=Matrix4x4.TRS(pos,neigung*Quaternion.Euler(0,phi*Rad2Deg,0),Vector3.one*sk);
          var b=new Baum{p=pos,art=a,faktor=sk,m=matrix,
             mmitte=matrix.MultiplyPoint3x4(Vector3.up*(a.hoch*.47f)),reichweite=sk*Sqrt(a.breite*a.breite+.33f*a.hoch*a.hoch)+.44f};
          int hash=FloorToInt(pos.x/10)*1024+FloorToInt(pos.z/10);
          if(!gitter.TryGetValue(hash,out var feld))gitter.Add(hash,feld=new Feld{grenzen=new Bounds(pos,Vector3.zero)});
          feld.gruppe.Add(b);feld.reichweite=Max(feld.reichweite,(a.ende+.02f)*MaxWeite);
          feld.grenzen.Encapsulate(new Bounds(b.mmitte,new Vector3(a.breite*2*sk+1,a.hoch*1.35f*sk+1,a.breite*2*sk+1)));
          if(reserve.Add(a))for(int i=0;i<3;i++){
             Array.Resize(ref a.stapel[i],a.stapel[i].Length+72);Array.Resize(ref a.fest[i],a.fest[i].Length+72);
          }
          rissorte.Add(b);n++;Gesamt++;hs+=h;ss+=s;
       }
       Ablauf.Log($"Felsriss · {j} · {stellen[j].x:F1}, {stellen[j].y:F1} · {n} · Höhe {(n>0?hs/n:0):F1} m · Steigung {(n>0?ss/n:0):F2}");
    }
 }
 // Kleine Pflanzengesellschaften auf Erdterrassen des Schilfhainer Hangs.
 // Jeder Kandidat wird einzeln am tatsächlichen Höhenfeld verankert; Klippen,
 // Wege und Interaktionsorte werden nicht mit Dekoration verstellt.
 void Hanginseln(Dictionary<int,Feld> gitter){
    if(!f.g.Bruch||f.g.zones.Length<32)return;
    var baeume=new List<Art>();var busch=new List<Art>();var farne=new List<Art>();var kies=new List<Art>();
    foreach(var a in arten){
       if((a.typ==0||a.typ==1)&&a.zeichen[0].Length>0)baeume.Add(a);
       else if(a.typ==2&&a.zeichen[0].Length>0)busch.Add(a);
       else if(a.typ==3&&a.zeichen[0].Length>0)farne.Add(a);
       else if(a.typ==5&&a.r<.8f&&a.zeichen[0].Length>0)kies.Add(a);
    }
    if(baeume.Count==0||busch.Count==0||farne.Count==0||kies.Count==0)return;
    Vector2[] inseln={new Vector2(124,80),new Vector2(130,77),new Vector2(137,75),new Vector2(130,68),
       new Vector2(140,62),new Vector2(122,60),new Vector2(116,55),new Vector2(128,50),
       new Vector2(140,53),new Vector2(125,43),new Vector2(110,50),new Vector2(133,45)};
    var reserviert=new HashSet<Art>();
    for(int j=0;j<inseln.Length;j++){
       int anzahl=0;float hs=0,ss=0;
       for(int k=0;k<64&&anzahl<12;k++){
          float phi=k*2.399963f+j*.67f,rad=.35f+4.4f*Sqrt((k+.5f)/64f);
          var p=inseln[j]+new Vector2(Cos(phi),Sin(phi))*rad;
          float h=f.g.Hoehe(p),dx=(f.g.Hoehe(p+Vector2.right*.5f)-f.g.Hoehe(p-Vector2.right*.5f)),
             dz=(f.g.Hoehe(p+Vector2.up*.5f)-f.g.Hoehe(p-Vector2.up*.5f));
          float steigung=Sqrt(dx*dx+dz*dz);
          if(h<2f||h>23f||steigung>.68f||f.g.feld.Luft(p)<.7f)continue;
          bool frei=true;
          foreach(var weg in f.g.roads)if(weg.Breite(p)>-3f)frei=false;
          foreach(var s in f.g.shrines)if((s.P-p).sqrMagnitude<49f)frei=false;
          foreach(var s in f.g.spawn)if((s.P-p).sqrMagnitude<49f)frei=false;
          if(!frei)continue;
          // Lokale Mulden sind feuchter, exponierte Hänge tragen eher Kies.
          float umgebung=(f.g.Hoehe(p+Vector2.right*2)+f.g.Hoehe(p-Vector2.right*2)
             +f.g.Hoehe(p+Vector2.up*2)+f.g.Hoehe(p-Vector2.up*2))*.25f;
          bool feucht=h<7f||umgebung-h>.22f;
          int w=(j*31+k*17)%10;
          List<Art> auswahl=w<2&&steigung<.38f?baeume:w<5?busch:w<8&&feucht?farne:kies;
          var art=auswahl[(j*7+k)%auswahl.Count];
          float scale=auswahl==baeume?.25f+.04f*(k%4):auswahl==busch?.48f+.05f*(k%4):.55f+.06f*(k%4);
          float fuss=auswahl==baeume?.55f:.25f;
          float maxAbfall=Max(Max(Abs(f.g.Hoehe(p+Vector2.right*fuss)-h),Abs(f.g.Hoehe(p-Vector2.right*fuss)-h)),
             Max(Abs(f.g.Hoehe(p+Vector2.up*fuss)-h),Abs(f.g.Hoehe(p-Vector2.up*fuss)-h)));
          if(maxAbfall>.32f)continue;
          var pos=f.g.Szene(p,-.04f);float yaw=phi*Rad2Deg;
          var b=new Baum{p=pos,art=art,faktor=scale,m=Matrix4x4.TRS(pos,Quaternion.Euler(0,yaw,0),Vector3.one*scale),
             mmitte=pos+Vector3.up*(scale*art.hoch*.47f),reichweite=scale*Sqrt(art.breite*art.breite+.33f*art.hoch*art.hoch)+.44f};
          int hash=FloorToInt(pos.x/10)*1024+FloorToInt(pos.z/10);
          if(!gitter.TryGetValue(hash,out var feld))gitter.Add(hash,feld=new Feld{grenzen=new Bounds(pos,Vector3.zero)});
          feld.gruppe.Add(b);feld.reichweite=Max(feld.reichweite,(art.ende+.02f)*MaxWeite);
          feld.grenzen.Encapsulate(new Bounds(b.mmitte,new Vector3(art.breite*2*scale+1,art.hoch*1.35f*scale+1,art.breite*2*scale+1)));
          if(reserviert.Add(art))for(int i=0;i<3;i++){
             Array.Resize(ref art.stapel[i],art.stapel[i].Length+144);
             Array.Resize(ref art.fest[i],art.fest[i].Length+144);
          }
          anzahl++;Gesamt++;hs+=h;ss+=steigung;
       }
       Ablauf.Log($"Hanginsel · {j} · {inseln[j].x:F1}, {inseln[j].y:F1} · {anzahl} · Höhe {(anzahl>0?hs/anzahl:0):F1} m · Steigung {(anzahl>0?ss/anzahl:0):F2}");
    }
 }
 // Kleine, nicht kollidierende Windwurfgruppen an bestehenden Seitenorten.
 // Die Kandidaten werden gegen die echten Lauf- und Hindernisdaten geprüft;
 // Wegmitten, Begegnungen und Interaktionen bleiben frei.
 void Waldwinkel(Dictionary<int,Feld> gitter){
    if(!f.g.Bruch||f.g.zones.Length<32)return;
    var holz=new List<Art>();
    foreach(var a in arten)if(a.typ==7&&a.zeichen[0].Length>0)holz.Add(a);
    if(holz.Count==0)return;
    int[] ziele={21,22,25,26,28,31};
    foreach(int zi in ziele){
       var zone=f.g.zones[zi];int gesetzt=0;
       for(int k=0;k<192&&gesetzt<2;k++){
          float winkel=(k*2.399963f+zi*.731f),dist=zone.r*(.40f+.85f*((k*17%61)/60f));
          var p=zone.P+new Vector2(Cos(winkel),Sin(winkel))*dist;
          float richtung=winkel+.61f;
          bool frei=true;float h=f.g.Hoehe(p);
          for(int s=0;s<9&&frei;s++){
             float a=s*2*PI/8;
             var q=p+(s==8?Vector2.zero:new Vector2(Cos(a),Sin(a))*1.4f);
             if(!f.g.Frei(q,.8f,false)||Abs(f.g.Hoehe(q)-h)>1f)frei=false;
             foreach(var weg in f.g.roads)if(weg.Breite(q)>2f)frei=false;
             foreach(var stelle in f.g.shrines)if((stelle.P-q).sqrMagnitude<25f)frei=false;
             foreach(var gegner in f.g.spawn)if((gegner.P-q).sqrMagnitude<9f)frei=false;
             int gx=FloorToInt(q.x/10),gz=FloorToInt(-q.y/10);
             for(int ix=-1;ix<=1;ix++)for(int iz=-1;iz<=1;iz++)
                if(gitter.TryGetValue((gx+ix)*1024+gz+iz,out var feld))foreach(var baum in feld.gruppe){
                   if(baum.art.typ>1&&baum.art.typ!=6&&baum.art.typ!=7)continue;
                   float dx=baum.p.x-q.x,dz=-baum.p.z-q.y;
                   if(dx*dx+dz*dz<1.21f)frei=false;
                }
          }
          if(!frei)continue;
          var art=holz[(zi+k)%holz.Count];float scale=.42f+.02f*(k%5);
          var pos=f.g.Szene(p,-.04f);
          var b=new Baum{p=pos,art=art,faktor=scale,
             m=Matrix4x4.TRS(pos,Quaternion.Euler(0,-richtung*Rad2Deg,0),Vector3.one*scale),
             mmitte=pos+Vector3.up*(scale*art.hoch*.47f),
             reichweite=scale*Sqrt(art.breite*art.breite+.33f*art.hoch*art.hoch)+.44f};
          int hash=FloorToInt(pos.x/10)*1024+FloorToInt(pos.z/10);
          if(!gitter.TryGetValue(hash,out var feldNeu))gitter.Add(hash,feldNeu=new Feld{grenzen=new Bounds(pos,Vector3.zero)});
          feldNeu.gruppe.Add(b);feldNeu.reichweite=Max(feldNeu.reichweite,(art.ende+.02f)*MaxWeite);
          feldNeu.grenzen.Encapsulate(new Bounds(b.mmitte,new Vector3(art.breite*2*scale+1,art.hoch*1.35f*scale+1,art.breite*2*scale+1)));
          // Renderlisten müssen auch die zusätzlichen Instanzen aufnehmen können.
          for(int i=0;i<3;i++){Array.Resize(ref art.stapel[i],art.stapel[i].Length+1);Array.Resize(ref art.fest[i],art.fest[i].Length+1);}
          windwurforte.Add(b);gesetzt++;Gesamt++;
          Ablauf.Log($"Waldwinkel · {zone.name} · {p.x:F1}, {p.y:F1}");
       }
    }
 }
 bool ImBild(Vector3 p,float r){
    for(int i=0;i<6;i++)if(ebenen[i].GetDistanceToPoint(p)<-r)return false;
    return true;
 }
 public void Sicht(Camera kamera){
    if((kamera.cullingMask&(1<<27))==0)return;
    Nah=Mittel=Fern=Zuege=Zellen=0;
    foreach(var q in arten){
       q.menge[0]=q.menge[1]=q.menge[2]=0;
       q.mengeHart[0]=q.mengeHart[1]=q.mengeHart[2]=0;
    }
    GeometryUtility.CalculateFrustumPlanes(kamera,ebenen);
    Vector3 auge=kamera.transform.position;
    float fov=Clamp(Tan(.5f*Deg2Rad*kamera.fieldOfView)/.447f,.69f,1.22f);
    Zuege+=wiese.Sicht(kamera,ebenen,fov);
    foreach(var t in felder){
       float sq=t.grenzen.SqrDistance(auge);
       if(sq>t.reichweite*t.reichweite||sq>196f&&!GeometryUtility.TestPlanesAABB(ebenen,t.grenzen))continue;
       Zellen++;
       foreach(var b in t.gruppe){
          if(b.gefaellt||b.frei)continue;
          Art q=b.art;
          float d2=(b.mmitte-auge).sqrMagnitude;
          float d=Sqrt(d2)*fov/Clamp(.57f+.43f*b.faktor,.811f,1.18f);
          if(d>q.ende+.02f||d2>153f&&!ImBild(b.mmitte,b.reichweite+.77f))continue;
          float e=.02f;
          if(q.weich){
             // Both levels share one anchor and cross-fade by screen-space dissolve.
             if(d<=q.nah+q.band0+e&&q.zeichen[0].Length>0)q.stapel[0][q.menge[0]++]=b.m;
             if(d>=q.nah-q.band0-e&&d<=q.mittel+q.band1+e&&q.zeichen[1].Length>0)q.stapel[1][q.menge[1]++]=b.m;
             if(d>=q.mittel-q.band1-e&&d<=q.ende+e&&q.zeichen[2].Length>0)q.stapel[2][q.menge[2]++]=b.m;
          }
          if(q.hart){
             // Opaque materials without the canopy shader switch once, never twice.
             float pad=b.stufe<0?0:Min(1.7f,.064f*q.nah);
             int ix=d<q.nah+(b.stufe==0?pad:-pad)?0:d<q.mittel+(b.stufe==2?-pad:pad)?1:2;
             if(q.zeichen[ix].Length>0){b.stufe=ix;q.fest[ix][q.mengeHart[ix]++]=b.m;}
          }
       }
    }
    Vector4 augeV=new Vector4(auge.x,auge.y,auge.z,0f);
    foreach(var q in arten){
       Nah+=Max(q.menge[0],q.mengeHart[0]);Mittel+=Max(q.menge[1],q.mengeHart[1]);Fern+=Max(q.menge[2],q.mengeHart[2]);
       for(int i=0;i<3;i++){
          int weich=q.menge[i],hart=q.mengeHart[i];
          if(weich<1&&hart<1)continue;
          var bp=q.block[i];
          if(weich>0){bp.SetVector(LodAuge,augeV);bp.SetFloat(LodFov,fov);bp.SetFloat("_ReitKameraFrei",f.Reitet?1f:0f);}
          foreach(var g in q.zeichen[i]){
             int n=g.weich?weich:hart;
             if(n<1||!Messstufen.An("hain"))continue;
             var stapel=g.weich?q.stapel[i]:q.fest[i];
             var rp=new RenderParams(g.stoff){camera=kamera,layer=27,
               shadowCastingMode=i==2||i>0&&q.typ>2?ShadowCastingMode.Off:ShadowCastingMode.TwoSided,
               receiveShadows=true,lightProbeUsage=LightProbeUsage.Off,reflectionProbeUsage=ReflectionProbeUsage.Off};
             if(g.weich)rp.matProps=bp;
             for(int head=0;head<n;head+=480){
                Graphics.RenderMeshInstanced(rp,g.mesh,0,stapel,Min(480,n-head),head);
                Zuege++;
             }
          }
       }
    }
 }
 // Katalog-ID referenziert ausschließlich nachweislich vorhandene Vorlagen.
 // Der Katalog hält Typ/Variante und ist die einzige Artenzuordnung.
 public bool AussenDarstellen(string id,int lod,Matrix4x4[] matrizen,int anzahl,Camera kamera,bool weich){
    if(!Artenbuch.Suche(id,out var eintrag)||eintrag.ModellTyp<0||anzahl<=0||lod<0||lod>2)return false;
    int variante=0;Art art=null;
    foreach(var a in arten)if(a.typ==eintrag.ModellTyp){if(variante++==eintrag.ModellVariante){art=a;break;}}
    if(art==null||art.zeichen[lod].Length==0)return false;
    var auge=kamera.transform.position;var bp=art.block[lod];bp.SetVector(LodAuge,new Vector4(auge.x,auge.y,auge.z,0));
    bp.SetFloat(LodFov,Clamp(Tan(.5f*Deg2Rad*kamera.fieldOfView)/.447f,.69f,1.22f));
    foreach(var g in art.zeichen[lod]){
      if(g.weich!=weich)continue;
      var rp=new RenderParams(g.stoff){camera=kamera,layer=27,shadowCastingMode=lod==2||lod>0&&art.typ>2?ShadowCastingMode.Off:ShadowCastingMode.TwoSided,
         receiveShadows=true,lightProbeUsage=LightProbeUsage.Off,reflectionProbeUsage=ReflectionProbeUsage.Off};
      if(g.weich)rp.matProps=bp;
      Graphics.RenderMeshInstanced(rp,g.mesh,0,matrizen,anzahl,0);
    }
    return true;
 }
 public bool AussenGrenzen(string id,out Vector3 grenze,out Vector3 band){
    grenze=band=Vector3.zero;if(!Artenbuch.Suche(id,out var eintrag)||eintrag.ModellTyp<0)return false;
    int variante=0;foreach(var a in arten)if(a.typ==eintrag.ModellTyp&&variante++==eintrag.ModellVariante){grenze=new Vector3(a.nah,a.mittel,a.ende);band=new Vector3(a.band0,a.band1,a.band2);return true;}
    return false;
 }
 // The same concrete Hain instance is hidden after it falls; the saved
 // source coordinate is reapplied before the fire model enumerates trees.
 public bool BaumFaellen(Vector2 ort,bool nurPruefen=false){Baum best=null;float d2=.05f*.05f;foreach(var t in felder)foreach(var b in t.gruppe){if(b.gefaellt||(b.art.typ!=0&&b.art.typ!=1))continue;float dx=b.p.x-ort.x,dz=-b.p.z-ort.y,dd=dx*dx+dz*dz;if(dd<d2){best=b;d2=dd;}}if(best==null)return false;if(!nurPruefen)best.gefaellt=true;return true;}
 // Only the catalog's actual fern template is identified here. Colour-based
 // bushes and generic deadwood are not proof of a named species.
 // Enumerate only instances with an explicit catalog-to-template mapping.
 public void ArtStandorte(string id,List<Vector2> ziel,int grenze){
    if(ziel==null)return;ziel.Clear();if(id!="pflanze.dryopteris_filix_mas"||grenze<=0||felder==null)return;
    foreach(var feld in felder)foreach(var b in feld.gruppe)if(b.art.typ==3){
       ziel.Add(new Vector2(b.p.x,-b.p.z));if(ziel.Count>=grenze)return;
    }
 }
 // Template locations used to inspect habitat candidates, not a species claim.
 public void SammelStandorte(int kind,List<Vector2> ziel,int grenze){
    if(ziel==null)return;ziel.Clear();if(grenze<=0||felder==null||(kind!=0&&kind!=2))return;
    foreach(var feld in felder)foreach(var b in feld.gruppe){
       var a=b.art;bool passt=kind==2?a.typ==7:a.typ==2&&a.farbe.x<.18f&&a.farbe.y>.15f&&a.farbe.z<.08f;
       if(passt){ziel.Add(new Vector2(b.p.x,-b.p.z));if(ziel.Count>=grenze)return;}
    }
 }
 // Exclude actual placed stone templates as well as terrain slope.
 public bool FelsNahe(Vector2 punkt,float radius){
    if(radius<=0||felder==null)return false;
    foreach(var feld in felder){var p=new Vector3(punkt.x,feld.grenzen.center.y,-punkt.y);
      if(feld.grenzen.SqrDistance(p)>radius*radius)continue;
      foreach(var b in feld.gruppe)if(b.art.typ==5){float dx=b.p.x-punkt.x,dz=-b.p.z-punkt.y;float grenze=radius+b.art.r*b.faktor;if(dx*dx+dz*dz<grenze*grenze)return true;}
    }
    return false;
 }
 public bool ArtNahe(Vector2 punkt,string id,float radius){
    if(id!="pflanze.dryopteris_filix_mas"||radius<=0||felder==null)return false;
    float r2=radius*radius;
    foreach(var feld in felder){
       var nahe=new Vector3(punkt.x,feld.grenzen.center.y,-punkt.y);
       if(feld.grenzen.SqrDistance(nahe)>r2)continue;
       foreach(var b in feld.gruppe)if(b.art.typ==3){
          float dx=b.p.x-punkt.x,dz=-b.p.z-punkt.y;if(dx*dx+dz*dz<=r2)return true;
       }
    }
    return false;
 }
 public struct Baumstelle {
    public Vector2 ort;
    public float hoehe,faktor,reichweite,d2;
 }
 // Nächste Bäume um einen Kartenpunkt (Kartenkoordinaten x/-z) für Brandstoff und Laubnester.
 public void SammleBaeume(Vector2 mitte,float radius,List<Baumstelle> ziel,int grenze) {
    ziel.Clear();
    if(grenze<=0||radius<=0)return;
    float r2=radius*radius;
    var nah=new List<Baumstelle>();
    foreach(var t in felder)foreach(var b in t.gruppe){
       if(b.gefaellt||b.frei||(b.art.typ!=0&&b.art.typ!=1))continue;
       float dx=b.p.x-mitte.x,dz=-b.p.z-mitte.y;
       float d2=dx*dx+dz*dz;
       if(d2>r2)continue;
       nah.Add(new Baumstelle{ort=new Vector2(b.p.x,-b.p.z),hoehe=b.art.hoch*b.faktor,
          faktor=b.faktor,reichweite=b.reichweite,d2=d2});
    }
    nah.Sort((a,b)=>a.d2.CompareTo(b.d2));
    for(int i=0;i<nah.Count&&i<grenze;i++)ziel.Add(nah[i]);
 }
 public void Tick(float dt,float wind,float regen,Camera cam) {
    float t=f.k.Bild,az=.351f+.246f*Sin(t*.19f)+.186f*Sin(t*.082f);
    Shader.SetGlobalVector("_Talwind",new Vector4(Cos(az),Sin(az),wind,t));
    Shader.SetGlobalFloat("_Talboden",f.g.Hoehe(f.p.ort)+.85f);
    Reagieren(dt,wind,regen,cam);
    Shader.SetGlobalVectorArray("_Talspur",spuren);
    Shader.SetGlobalVectorArray("_Talast",kontakte);
 }
 partial void Reagieren(float dt,float wind,float regen,Camera cam);
 partial void Abbau();
 public void Dispose(){
    FreiGeaendert=null;Abbau();wiese.Dispose();Daten.Entferne(umriss);
    Shader.SetGlobalVector("_Talwind",Vector4.zero);
 }
}
}
