using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Aschflut {
// Alle Instanzen einer Art teilen sich die Netze und das Material.
// Die sichtbare Bruchstelle benutzt dieselben Bindepunkte wie das abgebrochene Teil.
public sealed class Jagdtier : IDisposable {
 public readonly Transform ort;
 public Func<Vector2,float> boden;
 readonly Wache m;
 readonly Wildform form;
 readonly Wildgang gang; readonly Mesh[] tierNetze;
 readonly Transform mass;
 internal readonly Transform[] gelenke;
 readonly SkinnedMeshRenderer[] netze=new SkinnedMeshRenderer[3];
 readonly MaterialPropertyBlock licht=new MaterialPropertyBlock();
 static readonly int ruf=Shader.PropertyToID("_Wildruf"),haut=Shader.PropertyToID("_Wildhaut");
 Spiegel spiegel;
 int schaden=-1;
 bool beendet;
 Mesh messNetz; List<int>[][] sohlenPunkte;

 // Zahme Tiere mit eigenem Fell und Zeug. Fehlt ihre Datei, bleibt die alte Gestalt.
 public Zahm Zahmheit {get;private set;}
 public static Vector3 Auge; // Ort der Kamera für die Fernstufe
 bool fern; readonly Mesh[] zubehoer=new Mesh[2];
 public Material Stoff=>form.stoff;
 Vector3 AmTier(string knochen,Vector3 meter){int i=form.gelenke[knochen];return gelenke[i].TransformPoint(meter/Reitmass.Mass(Zahmheit)-form.bindung[i]);}
 // Die Haut zwischen Rumpf und Brust gehört beiden Gelenken; der Sitz deshalb auch.
 Vector3 AmRuecken(Vector3 meter)=>(AmTier("rumpf",meter)+AmTier("brust",meter))*.5f;
 public Vector3 SitzOrt=>Zahmheit==Zahm.Nein?Rumpf.TransformPoint(new Vector3(0,.62f,.04f)):AmRuecken(Reitmass.Sitz(Zahmheit)+Vector3.up*.10f);
 // Der Leib als höchstens zehn Kapseln in Weltkoordinaten, aus der gezeigten Haltung: Rumpf 3, je Hinterbein 2, Rolle, beim Glutläufer Schweif 2.
 // 0 bei alter Gestalt. Fasst ziel nur acht, fehlt der Schweif.
 public int Leib(Tierleib[] ziel){
    if(Zahmheit==Zahm.Nein||beendet||ziel==null||ziel.Length<8)return 0;
    var t=Reitmass.Leib(Zahmheit);float m=mass.lossyScale.y/Reitmass.Mass(Zahmheit);
    Vector3 Ort(int i)=>t[i];Vector3 brust=AmTier("brust",Ort(0)),bauch=AmRuecken(Ort(1)),lende=AmTier("rumpf",Ort(2)),kruppe=AmTier("rumpf",Ort(3));
    ziel[0]=new Tierleib{a=brust,b=bauch,ra=t[0].w*m,rb=t[1].w*m};
    ziel[1]=new Tierleib{a=bauch,b=lende,ra=t[1].w*m,rb=t[2].w*m};
    ziel[2]=new Tierleib{a=lende,b=kruppe,ra=t[2].w*m,rb=t[3].w*m};
    for(int s=0;s<2;s++){
       string e=s==0?"L":"R";Vector3 P(int i)=>s==0?Ort(i):Vector3.Scale(Ort(i),new Vector3(-1,1,1));
       // Das Knie dreht zwischen Schenkel und Unterschenkel, sein Punkt gehört deshalb beiden.
       Vector3 huefte=AmTier("hinter"+e+"0",P(4)),knie=(AmTier("hinter"+e+"0",P(5))+AmTier("hinter"+e+"1",P(5)))*.5f,sprung=AmTier("hinter"+e+"1",P(6));
       ziel[3+2*s]=new Tierleib{a=huefte,b=knie,ra=t[4].w*m,rb=t[5].w*m};
       ziel[4+2*s]=new Tierleib{a=knie,b=sprung,ra=t[5].w*m,rb=t[6].w*m};
    }
    ziel[7]=new Tierleib{a=AmTier("rumpf",Ort(7)),b=AmTier("rumpf",Vector3.Scale(Ort(7),new Vector3(-1,1,1))),ra=t[7].w*m,rb=t[7].w*m};
    if(t.Length<11||ziel.Length<10)return 8;
    var mitte=AmTier("schweif1",Ort(9));
    ziel[8]=new Tierleib{a=AmTier("schweif0",Ort(8)),b=mitte,ra=t[8].w*m,rb=t[9].w*m};
    ziel[9]=new Tierleib{a=mitte,b=AmTier("schweif1",Ort(10)),ra=t[9].w*m,rb=t[10].w*m};
    return 10;
 }
 // Nur für Proben: wie weit das gezeigte Fell und Zeug hinter der Brust aus den Kapseln ragt (x = Anteil über 3 cm, y = 99 von 100 Punkten liegen darunter)
 // und wie viel Luft die Kapseln über dem Rücken lassen (z). Gemessen wird am verformten Netz.
 public Vector3 LeibMessen(){
    var k=new Tierleib[10];int zahl=Leib(k);if(zahl==0||!netze[0]||!netze[0].enabled)return Vector3.zero;
    var bind=netze[0].sharedMesh.vertices;var netz=new Mesh();netze[0].BakeMesh(netz,true);var jetzt=netz.vertices;Daten.Entferne(netz);
    var ab=new List<float>();int weit=0;float g=Reitmass.Mass(Zahmheit),luft=0;
    for(int i=0;i<jetzt.Length;i+=7){
       var b=bind[i]*g;bool schweif=zahl>8&&b.z>.99f&&b.y>.6f&&b.y<1.3f;if(!schweif&&(b.z<-.1f||b.z>.7f||b.y<.8f||b.y>1.6f))continue;
       var p=netze[0].transform.TransformPoint(jetzt[i]);float best=99;
       for(int j=0;j<zahl;j++){var c=k[j];var d=c.b-c.a;float w=Clamp01(Vector3.Dot(p-c.a,d)/Max(1e-6f,d.sqrMagnitude));best=Min(best,Vector3.Distance(p,c.a+d*w)-Lerp(c.ra,c.rb,w));}
       ab.Add(best);if(best>.03f)weit++;
       // Rückenlinie: nur die obersten Punkte sind sicher Außenhaut.
       if(!schweif&&Abs(b.x)<.03f&&b.z>.5f&&b.y>(Reitmass.Form(Zahmheit)==3?1.26f:1.38f))luft=Max(luft,-best);
    }
    if(ab.Count==0)return Vector3.zero;ab.Sort();return new Vector3(weit/(float)ab.Count,ab[(int)(ab.Count*.99f)],luft);
 }
 // Seite 0 ist links von der sitzenden Figur. Sie blickt nach −Z, links liegt also bei +X.
 static Vector3 Seite(Vector3 v,int i)=>i==0?v:new Vector3(-v.x,v.y,v.z);
 public Vector3 RiemenOrt(int i)=>AmRuecken(Seite(Reitmass.Riemen(Zahmheit),i));
 public Vector3 TrenseOrt(int i)=>Zahmheit==Zahm.Nein?Kopf.TransformPoint(new Vector3(i==0?.22f:-.22f,-.2f,-.45f)):AmTier("kopf",Seite(Reitmass.Trense(Zahmheit),i));
 public Vector3 HalsOrt(int i)=>AmTier("hals",Seite(Reitmass.Halspunkt,i));
 public Vector3 ZugOrt(int i)=>Zahmheit==Zahm.Nein?Rumpf.TransformPoint(new Vector3(i==0?-.79f:.79f,.07f,-.55f)):AmTier("brust",Seite(Reitmass.Zugring,i));
 public Mesh Zubehoer(int maske){int i=maske==64?0:1;return zubehoer[i]??(zubehoer[i]=form.Lose(maske));}
 void Fernstufe(){
    if(Zahmheit==Zahm.Nein||!netze[1])return;
    float d=(Auge-ort.position).magnitude;fern=d>(fern?17f:20f);
    if(netze[0].enabled==fern){netze[0].enabled=!fern;netze[1].enabled=fern;}
 }
 public Jagdtier(Wache m,Zahm zahm=Zahm.Nein){
    if(zahm!=Zahm.Nein&&!Reitmass.Da(zahm)){Ablauf.Log("Wild"+Reitmass.Form(zahm)+".bin fehlt: "+zahm+" behält die alte Gestalt.");zahm=Zahm.Nein;}
    this.m=m;Zahmheit=zahm;
    int art=m.k>=9?m.k-9:m.k/3;
    int rolle=m.k>=9?8:(1<<(m.k%3))|(m.elite?16:0);
    if(zahm!=Zahm.Nein){art=2;rolle=Reitmass.Teile(zahm);}
    form=Wildform.Hole(zahm==Zahm.Nein?art:Reitmass.Form(zahm));
    var teile=tierNetze=form.Netz(rolle);
    gang=new Wildgang(art,m,form.gelenke,form.bindung);
    ort=Daten.Gruppe(m.name??"Jagd").transform;
    mass=Daten.Gruppe("Wild · "+m.k,ort).transform;
    // Fahrt.Stelle rechnet die Elitegröße bereits in m.hoch ein. Ihre Skalierung
    // und das Versinken am Lebensende verbleiben beim Aufrufer auf der Wurzel.
    float voll=art==0?2.7f:art==1?3f:4.8f;
    mass.localScale=Vector3.one*(zahm!=Zahm.Nein?Reitmass.Mass(zahm)*Reitmass.Groesse(zahm,m.hoch):Max(.02f,m.hoch/(voll*(m.elite?1.19f:1))));
    gelenke=new Transform[form.bindung.Length];
    foreach(var k in form.gelenke){
       var t=gelenke[k.Value]=Daten.Gruppe(k.Key,mass).transform;
       t.localPosition=form.bindung[k.Value];
    }
    for(int i=0;i<netze.Length;i++){
       var netz=teile[i];
       if(!netz)continue;
       var obj=Daten.Gruppe(netz.name,mass);
       obj.layer=28;
       var r=netze[i]=obj.AddComponent<SkinnedMeshRenderer>();
       r.sharedMesh=netz;r.sharedMaterial=form.stoff;r.rootBone=mass;r.bones=gelenke;
       r.quality=SkinQuality.Bone2;r.localBounds=form.grenze;
       r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;
       r.updateWhenOffscreen=true;r.skinnedMotionVectors=false;
    }
    licht.SetVector(haut,new Vector4(art,m.elite?1:0,m.k>=9?1:0,m.k%3));
    Bruch();
 }
 void Bruch(){
    if(Zahmheit!=Zahm.Nein){if(schaden<0){schaden=0;if(netze[1])netze[1].enabled=false;}Fernstufe();return;}
    int jetzt=m.bruch&1;
    if(jetzt==schaden)return;
    schaden=jetzt;
    if(netze[1])netze[1].enabled=jetzt==0;
    if(netze[2])netze[2].enabled=jetzt!=0;
 }
 Wildgang.Sohlenprobe[][] Sohlenpunkte(Mesh[] teile){
    var result=new Wildgang.Sohlenprobe[4][];
    for(int h=0;h<4;h++){
       int id=form.gelenke[(h<2?"hinter":"vor")+(h%2==0?"L":"R")+"3"];
       var punkte=new List<Wildgang.Sohlenprobe>();
       foreach(var mesh in teile){
          if(!mesh)continue;var pos=mesh.vertices;var w=mesh.boneWeights;
          for(int i=0;i<pos.Length&&i<w.Length;i++){
             float anteil=(w[i].boneIndex0==id?w[i].weight0:0)+(w[i].boneIndex1==id?w[i].weight1:0)+(w[i].boneIndex2==id?w[i].weight2:0)+(w[i].boneIndex3==id?w[i].weight3:0);
             if(anteil>=.5f)punkte.Add(new Wildgang.Sohlenprobe{punkt=pos[i],a=w[i].boneIndex0,b=w[i].boneIndex1,c=w[i].boneIndex2,d=w[i].boneIndex3,wa=w[i].weight0,wb=w[i].weight1,wc=w[i].weight2,wd=w[i].weight3});
          }
       }
       // Exact same dominant-foot set as SohleMessen, including high bind vertices
       // that can rotate below the foot. Build once, only for opted-in mounts.
       result[h]=punkte.ToArray();
    }
    return result;
 }
 public float Lahm{set=>gang.Lahm=value;} // 0 bis 1, siehe Lahmgang.cs
 public bool SohleStuetzt(int i)=>i>=0&&i<gang.SohlenStuetze.Length&&gang.SohlenStuetze[i];
 public bool Bodensohle {get=>gang.SohlenAusgleich;set{if(value&&gang.Sohlenpunkte==null)gang.Sohlenpunkte=Sohlenpunkte(Zahmheit==Zahm.Nein?tierNetze:new[]{tierNetze[0]});gang.SohlenAusgleich=value;}}
 public Transform Rumpf=>gelenke[form.gelenke["rumpf"]];
 public Transform Kopf=>gelenke[form.gelenke["kopf"]];
 public Transform Huf(int i)=>gelenke[form.gelenke[(i<2?"hinter":"vor")+(i%2==0?"L":"R")+"3"]];
 // Test-only measurement: lowest baked mesh vertex with dominant foot-bone weight.
 // This measures deformed foot geometry rather than the joint centre.
 public void SohleMessen(float[] abstand){
    if(abstand==null||abstand.Length<4||boden==null)return;
    if(messNetz==null)messNetz=new Mesh{name="Hufmessung"};
    if(sohlenPunkte==null){
       sohlenPunkte=new List<int>[netze.Length][];
       for(int n=0;n<netze.Length;n++){
          sohlenPunkte[n]=new List<int>[4];for(int h=0;h<4;h++)sohlenPunkte[n][h]=new List<int>();
          var r=netze[n];if(!r||!r.sharedMesh)continue;var w=r.sharedMesh.boneWeights;
          for(int i=0;i<w.Length;i++)for(int h=0;h<4;h++){
             int id=form.gelenke[(h<2?"hinter":"vor")+(h%2==0?"L":"R")+"3"];
             float anteil=(w[i].boneIndex0==id?w[i].weight0:0)+(w[i].boneIndex1==id?w[i].weight1:0)+
                          (w[i].boneIndex2==id?w[i].weight2:0)+(w[i].boneIndex3==id?w[i].weight3:0);
             if(anteil>=.5f)sohlenPunkte[n][h].Add(i);
          }
       }
    }
    for(int h=0;h<4;h++)abstand[h]=float.PositiveInfinity;
    for(int n=0;n<netze.Length;n++){
       var r=netze[n];if(!r||!r.enabled)continue;r.BakeMesh(messNetz);var vertices=messNetz.vertices;
       for(int h=0;h<4;h++)foreach(int i in sohlenPunkte[n][h]){
          if(i>=vertices.Length)continue;var v=r.transform.TransformPoint(vertices[i]);
          abstand[h]=Min(abstand[h],v.y-boden(new Vector2(v.x,-v.z)));
       }
    }
    for(int h=0;h<4;h++)if(float.IsPositiveInfinity(abstand[h]))abstand[h]=float.NaN;
 }
 public void Zeige(bool an){
    if(!beendet&&ort.gameObject.activeSelf!=an)ort.gameObject.SetActive(an);
 }
 public void Schatten(Spiegel glanz){
    if(beendet||spiegel==glanz)return;
    spiegel?.Vergiss(ort);spiegel=glanz;
    if(glanz==null)return;
    foreach(var r in netze)if(r)glanz.Objekt(r,form.spiegelfarbe,true);
    form.Strahlen(glanz.aktiv);
 }
 public void Tick(float zeit,float dt,bool neu){
    if(beendet)return;
    Bruch();
    if(spiegel!=null)form.Strahlen(spiegel.aktiv);
    float faktor=Max(.001f,mass.lossyScale.x);
    gang.Schritt(zeit,dt,neu,ort.position,faktor,boden);
    for(int i=0;i<gelenke.Length;i++)
       gelenke[i].SetLocalPositionAndRotation(gang.p[i],gang.q[i]);
    licht.SetVector(ruf,gang.licht);
    foreach(var r in netze)if(r&&r.enabled)r.SetPropertyBlock(licht);
 }
 public void Dispose(){
    if(beendet)return;
    beendet=true;
    spiegel?.Vergiss(ort);
    if(ort){ort.gameObject.SetActive(false);Daten.Entferne(ort.gameObject);}
    if(messNetz)Daten.Entferne(messNetz);messNetz=null;
    foreach(var z in zubehoer)if(z)Daten.Entferne(z);
    form.Frei();
 }
}

// AWD3 ist das kompakte Ausgabeformat aus tools/jagdtiere/form.py.
// Ein Datensatz je Tier, darin eine gemeinsame Haut und rollenabhängige Aufbauten.
sealed class Wildform {
 static readonly Wildform[] arten=new Wildform[5]; // 3 Aschhirsch, 4 Glutläufer und Zugtier: zahm, mit Fell
 readonly Dictionary<int,Mesh[]> vorlagen=new Dictionary<int,Mesh[]>();
 public readonly Dictionary<string,int> gelenke=new Dictionary<string,int>();
 public readonly Vector3[] bindung;
 readonly Matrix4x4[] invers;
 public readonly Material stoff;
 public readonly Color spiegelfarbe;
 public readonly Bounds grenze;
 readonly int art;
 int nutzer;
 bool strahlen;
 sealed class Teil {
    public int maske,bruch;
    public Vector3[] p,n;
    public Color32[] farben;
    public Vector2[] uv;
    public Vector4[] stoff;
    public BoneWeight[] gewicht;
    public int[] index;
 }
 readonly Teil[] teile;
 public static Wildform Hole(int art){
    var f=arten[art]??(arten[art]=new Wildform(art));
    f.nutzer++;return f;
 }
 public void Frei(){
    if(--nutzer>0)return;
    arten[art]=null;
    foreach(var satz in vorlagen.Values)foreach(var m in satz)Daten.Entferne(m);
    Daten.Entferne(stoff);
 }
 public void Strahlen(bool an){
    if(strahlen==an)return;
    strahlen=an;
    if(an)stoff.EnableKeyword("ASCH_DXR");else stoff.DisableKeyword("ASCH_DXR");
 }
 static int Zahl(BinaryReader b,int max){
    int i=b.ReadInt32();
    if(i<=0||i>max)throw new InvalidDataException("Jagd · Anzahl");
    return i;
 }
 static void Block(BinaryReader b,Array ziel){
    int n=Buffer.ByteLength(ziel);
    var bytes=b.ReadBytes(n);
    if(bytes.Length!=n)throw new EndOfStreamException("Jagd · Netz");
    Buffer.BlockCopy(bytes,0,ziel,0,n);
 }
 Wildform(int art){
    this.art=art;
    using var b=new BinaryReader(new MemoryStream(File.ReadAllBytes(Daten.Pfad("Wild"+art+".bin"))));
    if(b.ReadInt32()!=0x33445741)throw new InvalidDataException("Jagd · Bindung");
    int anzahl=Zahl(b,128);
    teile=new Teil[Zahl(b,64)];
    bindung=new Vector3[anzahl];invers=new Matrix4x4[anzahl];
    for(int i=0;i<anzahl;i++){
       gelenke.Add(b.ReadString(),i);
       bindung[i]=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
       invers[i]=Matrix4x4.Translate(-bindung[i]);
    }
    for(int j=0;j<teile.Length;j++){
       var t=teile[j]=new Teil{maske=b.ReadInt32(),bruch=b.ReadInt32()};
       int n=Zahl(b,100000),ind=Zahl(b,600000);
       var pos=new float[n*3];var nor=new short[n*3];var tex=new float[n*2];
       Block(b,pos);Block(b,nor);var farbe=b.ReadBytes(n*4);Block(b,tex);
       var stoffe=b.ReadBytes(n*4);var gewichte=b.ReadBytes(n*3);
       t.index=new int[ind];Block(b,t.index);
       t.p=new Vector3[n];t.n=new Vector3[n];t.farben=new Color32[n];t.uv=new Vector2[n];
       t.stoff=new Vector4[n];t.gewicht=new BoneWeight[n];
       for(int i=0;i<n;i++){
          int a=i*3,h=i*4;
          t.p[i]=new Vector3(pos[a],pos[a+1],pos[a+2]);
          t.n[i]=new Vector3(nor[a],nor[a+1],nor[a+2])*(1f/32767);
          t.farben[i]=new Color32(farbe[h],farbe[h+1],farbe[h+2],farbe[h+3]);
          t.uv[i]=new Vector2(tex[2*i],tex[2*i+1]);
          t.stoff[i]=new Vector4(stoffe[h],stoffe[h+1]/255f,stoffe[h+2]/255f,stoffe[h+3]/255f);
          int x=gewichte[a],y=gewichte[a+1];
          float w=gewichte[a+2]/255f;
          if(x>=anzahl||y>=anzahl)throw new InvalidDataException("Jagd · Gelenk");
          if(w>.5f){int z=x;x=y;y=z;w=1-w;}
          t.gewicht[i]=new BoneWeight{boneIndex0=x,weight0=1-w,boneIndex1=y,weight1=w};
       }
       foreach(int k in t.index)if(k<0||k>=n)throw new InvalidDataException("Jagd · Fläche");
    }
    if(b.BaseStream.Position!=b.BaseStream.Length)throw new InvalidDataException("Jagd · Dateiende");
    spiegelfarbe=Daten.Farbe(art==0?0x68463b:art==1?0x558498:art==2?0x584234:art==3?0x7a6858:0x6b422a).linear;
    stoff=new Material(Daten.Effekt(art>2?"Talfauna":"Wild")){name="Jagd · "+art};
    if(art>2)stoff.SetVector("_Talart",new Vector4(1,.8f,0,1));
    // Aus den verformten Gelenkhüllen aller Angriffe einschließlich des
    // aufgerichteten Federregens, mit Reserve für unebenen Boden.
    grenze=art>2?new Bounds(new Vector3(0,2.3f,-.3f),new Vector3(4.2f,5.8f,7f)):art==0?new Bounds(new Vector3(0,1.23f,.82f),new Vector3(4.8f,4.4f,7)):
           art==1?new Bounds(new Vector3(0,2.26f,.70f),new Vector3(8.5f,6.1f,6.6f)):
                  new Bounds(new Vector3(0,2.42f,-.89f),new Vector3(6.3f,6.7f,7.4f));
 }
 // Ein loses Teil ohne Gelenke, in Metern um seinen eigenen Nullpunkt.
 public Mesh Lose(int maske){
    foreach(var t in teile)if(t.maske==maske){
       var m=new Mesh{name="Zubehör · "+maske};m.vertices=t.p;m.normals=t.n;m.colors32=t.farben;m.uv=t.uv;m.SetUVs(1,t.stoff);m.SetTriangles(t.index,0,true);return m;
    }
    return null;
 }
 public Mesh[] Netz(int rolle){
    if(vorlagen.TryGetValue(rolle,out var gruppe))return gruppe;
    gruppe=new Mesh[3];
    for(int j=0;j<gruppe.Length;j++){
       int n=0,f=0;
       foreach(var t in teile)if((t.maske&rolle)!=0&&t.bruch==j){n+=t.p.Length;f+=t.index.Length;}
       if(n==0)continue;
       var p=new Vector3[n];var norm=new Vector3[n];var farbe=new Color32[n];
       var uv=new Vector2[n];var mat=new Vector4[n];var gew=new BoneWeight[n];var index=new int[f];
       int a=0,ix=0;
       foreach(var t in teile){
          if((t.maske&rolle)==0||t.bruch!=j)continue;
          t.p.CopyTo(p,a);t.n.CopyTo(norm,a);t.farben.CopyTo(farbe,a);
          t.uv.CopyTo(uv,a);t.stoff.CopyTo(mat,a);t.gewicht.CopyTo(gew,a);
          foreach(int v in t.index)index[ix++]=a+v;
          a+=t.p.Length;
       }
       // Das Zugtier ist der gleiche Schlag, aber falb.
       if(art==4&&(rolle&8)!=0)for(int i=0;i<n;i++)if(Abs(mat[i].x-3)<.5f){
          var h=farbe[i];farbe[i]=new Color32((byte)Min(255,h.r*1.10f+22),(byte)Min(255,h.g*1.22f+24),(byte)Min(255,h.b*1.22f+20),h.a);
       }
       var mesh=gruppe[j]=new Mesh{name=j==0?"Jagd · Körper":j==1?"Jagd · Krone":"Jagd · Bruch"};
       if(n>65534)mesh.indexFormat=IndexFormat.UInt32;
       mesh.vertices=p;mesh.normals=norm;mesh.colors32=farbe;mesh.uv=uv;mesh.SetUVs(1,mat);
       mesh.bindposes=invers;mesh.boneWeights=gew;
       mesh.SetTriangles(index,0,false);mesh.bounds=grenze;
    }
    vorlagen.Add(rolle,gruppe);return gruppe;
 }
}
}
