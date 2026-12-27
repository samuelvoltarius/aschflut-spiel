using System;
using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
using System.Linq;
using System.Collections.Generic;
namespace Aschflut {
public sealed partial class Skelett {
 // Nur bei einem Waffenclipwechsel im Wasser: Ausgangsarme vor Paddel-IK
 // übernehmen. Wechsel() überblendet sonst aus einer schon gepaddelten Pose,
 // auf die Schwimmpose() und Paddelkontakt() ein zweites Mal angewandt werden.
 Vector3[] wasserGrundOrt;
 Quaternion[] wasserGrundDrehung;
 string wasserGrundClip;
 internal void Spielerprobe(string key,float seconds,float dt,bool loop,float dauer){
   bool nass=schwimmAnteil>.001f&&Array.IndexOf(Fahrt.Stellungen,key)>=0;
   if(nass&&dauer>0&&wasserGrundClip!=null&&wasserGrundClip==name&&key!=name&&schwimmBaum!=null){
     for(int s=0;s<2;s++){
       int arm=schwimmWurzel[SOA+s];if(arm<0)continue;
       int p=mass.parent[arm];if(p<0)continue;
       var q=drehung[p]*Quaternion.Inverse(wasserGrundDrehung[p]);
       foreach(int k in schwimmBaum[SOA+s]){
         stelle[k]=stelle[p]+q*(wasserGrundOrt[k]-wasserGrundOrt[p]);
         drehung[k]=q*wasserGrundDrehung[k];
       }
     }
   }
   Probe(key,seconds,dt,loop,dauer);
   wasserGrundClip=nass?name:null;
   if(!nass)return;
   wasserGrundOrt??=new Vector3[stelle.Length];
   wasserGrundDrehung??=new Quaternion[drehung.Length];
   Array.Copy(stelle,wasserGrundOrt,stelle.Length);
   Array.Copy(drehung,wasserGrundDrehung,drehung.Length);
 }
}
public sealed partial class Spielerin:IDisposable {
 public readonly int id;
 public readonly Transform ort;
 public readonly GameObject figur;
 public readonly Renderer[] teile;
 public readonly Skelett rig;
 public readonly Klima klima=new Klima();
 public Wetter wetter=new Wetter();
 public readonly Dictionary<string,Material> stoff=new Dictionary<string,Material>();
 public readonly Dictionary<string,Renderer> typ=new Dictionary<string,Renderer>();
 public readonly Dictionary<Renderer,int> gruppe=new Dictionary<Renderer,int>();
 public Fundboden fall;public Umkleide umkleide;
 public Kerben kerben;
 public bool kragen=true;
 public bool KragenDefekt=>(kerben!=null&&kerben.Gezeichnet("Stehkragen"))||(schaden!=null&&schaden.KragenVerloren);
 public void Schliesse(bool fest){
   if(fest&&KragenDefekt){pflege.hinweis="Kragen gerissen · neues Teststück wählen";return;}
   kragen=fest;if(!fest)amulet=false;Anziehen();
 }
 public bool brille=true,ring=true,amulet=true,armreif=true,ohrringe=true;
 public bool[] lagen={true,true,true,true,true,true};
 public int farbe,schnitt=1;
 public float tuell=.285f;
 public float wind,klimaTempo=1;
 Vector3 schwimmOrt;bool schwimmOrtGueltig;
 internal readonly Zahnlicht zahnlicht;
 public readonly Hautbild hautbild=new Hautbild();
 public Auflage auflage;
 public Muskelzug muskeln;
 public readonly Dehnung dehnung;
 public readonly Nachlauf nachlauf;
 public readonly Lastpfad lastpfad;
 public Gewebe gewebe;
 public readonly Hueftketten hueftketten;
 public readonly Fassung fassung;
 readonly Ohrpendel[] pendel;
 public Frisur haar;
 public Flaum flaum;
 public Futter futter;
 public readonly Abdeckung abdeckung;
 public readonly Insignien zeichen;
 public int stil=-1;
 public Fussform fussform;
 public Auftritt tritt;
 public Gestrick strick;
 public Pflege pflege;
 public Schaden schaden;
 public bool ruecken;
 public int frisur;
 // Eigenes Aussehen (Z55). null = Vorlage.
 public Eigenfigur gestalt{get;private set;}
 public Color Haarton=>gestalt==null?HaarFarbe(id):gestalt.Haarfarbe(HaarFarbe(id));
 // Körper- und Gesichtsform der eigenen Figur; null oder nicht aktiv = Grundfigur. FalkBild setzt formMann.
 public Formfeld form{get;private set;}
 internal bool formMann;
 public void Gestalten(Eigenfigur g,Camera cam){
  gestalt=g==null||g.Leer?null:g.Kopie();var a=gestalt??new Eigenfigur();
  foreach(var m in stoff.Values)a.Toenen(m,HaarFarbe(id));
  if(form==null&&gestalt!=null)form=new Formfeld(this);form?.Setze(gestalt,formMann);rig.haltung=a.haltung;if(!formMann)Zierde(null);
  if(haar!=null){int typ=a.frisur>0?a.frisur-1:id;if(frisur!=typ)Frisieren(cam,typ);else haar.Farbton(gestalt);}
 }
 // Schmuck am eigenen Kopf; FalkBild ruft mit dem Kopfgelenk des Männermodells.
 Zierde zierde;internal int ZierTeile=>zierde?.Teile??0;
 internal void Zierde(Transform falkKopf){if(zierde==null&&(gestalt==null||gestalt.ohr==0&&gestalt.stirn==0))return;(zierde??=new Zierde(this)).Setze(gestalt,falkKopf);}
 public void Frisieren(Camera cam,int typ){
  haar?.Dispose();frisur=typ;
  haar=new Frisur(this,frisur,cam);
 }
 public bool studio;
 public bool rtx;
 public Vector4 feuer,licht;
 public float umgebung,zeit;
 public int stoffTest;
 public static Color HaarFarbe(int id)=>Daten.Farbe(new[]{0x401712,0x331c16,0xba8359}[id]).linear;
 public static Color[] Farben={Daten.Farbe(0x291e34),Daten.Farbe(0x191829),Daten.Farbe(0xe4cdb0),Daten.Farbe(0x59122a),Daten.Farbe(0x073936),Daten.Farbe(0x36475e),Daten.Farbe(0x31273a)};
 public Color akzent=>Daten.Farbe(new[]{0xe5472c,0x4275be,0x37b8b2}[id]).linear;
 public static readonly string[] lagenText={"Oberteil","Schärpe","Schleppe","Schleier","Strümpfe","Schuhe"};
 public Spielerin(int actor,bool showroom,bool netzLeicht=false){
  Formfeld.Bereit();id=actor;farbe=id;studio=showroom;brille=id==1;
  string name=Daten.Namen[actor];ort=Daten.Gruppe(name).transform;
  var src=Resources.Load<GameObject>("Besetzung/"+name);
  if(!src)throw new FileNotFoundException(name);
  figur=UnityEngine.Object.Instantiate(src,ort);
  foreach(var a in figur.GetComponentsInChildren<Animator>(true))a.enabled=false;
  teile=figur.GetComponentsInChildren<Renderer>(true);rig=new Skelett(Mass.Lade(id),ort,teile);rig.schauspielerin=id;
  foreach(var r in teile){
   typ[r.name]=r;
   var smr=r as SkinnedMeshRenderer;
   if(smr){
    smr.updateWhenOffscreen=true;smr.quality=SkinQuality.Bone4;
    Koordinaten(smr,smr==rig.haut,id,smr==rig.beine);
    if(smr.name=="Zunge")rig.zunge=smr;
   }
   r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
   r.shadowCastingMode=r.name=="Brille"||r.name.Contains("Schleier")?ShadowCastingMode.Off:ShadowCastingMode.TwoSided;
   r.sharedMaterials=Array.ConvertAll(r.sharedMaterials,m=>MaterialFuer(m.name));
   gruppe[r]=Lage(r.name);
   if(gruppe[r]==9)Gliederkette.Separat(r);
  }
  Sitznaht.Verbinden(typ);
  abdeckung=new Abdeckung(this,!netzLeicht);
  if(netzLeicht){abdeckung.Tick(0);zeichen=new Insignien(this);Anziehen();rig.Probe("ruhe",0,0,true,0);rig.Anwenden();return;}
  zahnlicht=new Zahnlicht(rig.haut.sharedMesh,rig.mass.skin,rig.haut.transform.localToWorldMatrix);
  zeichen=new Insignien(this);fassung=new Fassung(this);
  pendel=new[]{new Ohrpendel(rig,"drop_l"),new Ohrpendel(rig,"drop_r")};
  futter=new Futter(this);fussform=new Fussform(this);strick=new Gestrick(this);tritt=new Auftritt(this);
  flaum=new Flaum(this);lastpfad=new Lastpfad(this);lastpfad.Eichung();muskeln=new Muskelzug(this);nachlauf=new Nachlauf(this);dehnung=new Dehnung(this);auflage=Auflage.Lade(this);Anziehen();Pose("ruhe",0,1,true,0);gewebe=new Gewebe(this);pflege=new Pflege(this);kerben=new Kerben(this);fall=new Fundboden(this);schaden=new Schaden(this);hueftketten=new Hueftketten(this);umkleide=new Umkleide(this);
  rumpfRuhe=Quaternion.Inverse(Daten.Q(rig.mass.refPose,rig.mass.nr["pelvis"]*7+3))*Daten.Q(rig.mass.refPose,rig.mass.nr["spine_03"]*7+3);
 }
 static Vector3Int Raster(Vector3 p)=>Vector3Int.RoundToInt(p*100000f);
 static readonly HashSet<Mesh> vorbereitet=new HashSet<Mesh>();
 internal static void Koordinaten(SkinnedMeshRenderer r,bool haut,int id,bool beine){
  Mesh m=r.sharedMesh;
  if(!vorbereitet.Add(m))return;
  if(r.name=="Stehkragen")Leder.Glanz(r);
  var v=m.vertices;var pos=new Vector3[v.Length];var ao=new Vector2[v.Length];
  Matrix4x4 mat=r.transform.localToWorldMatrix;
  for(int j=0;j<v.Length;j++)pos[j]=mat.MultiplyPoint3x4(v[j]);
  if(r.name=="Zunge")Mundraum.Zunge(m,v,pos,mat);
  if(haut||beine){
   var start=new Vector3[v.Length];var norm=m.normals;var nmat=mat.inverse.transpose;
   for(int i=0;i<v.Length;i++){start[i]=new Vector3(-pos[i].x,pos[i].y,pos[i].z);norm[i]=nmat.MultiplyVector(norm[i]).normalized;norm[i].x*=-1;}
   m.SetUVs(4,start);m.SetUVs(5,norm);
  }
  if(haut){
   var f=Mass.Roh("Teint"+id);
   var profil=Kopfform.Datenfeld(id);
   var back=mat.inverse;var normalBack=mat.transpose;
   var ids=new Dictionary<Vector3Int,int>(f.Length/8);
   for(int k=0;k<f.Length;k+=8)ids[Raster(Daten.V(f,k))]=k;
   int nein=0;
   var oral=new Vector2[v.Length];var normals=m.normals;var nmat=mat.inverse.transpose;
   float Gate(float a,float b,float value)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,value));
   for(int j=0;j<v.Length;j++){
     var pt=pos[j];
     if(pt.z>.056f&&Mathf.Abs(pt.x)<.035f&&Mathf.Abs(pt.y-1.648f)<.019f){
      Vector3 normal=nmat.MultiplyVector(normals[j]).normalized;
      float inside=1-Gate(-.42f,.15f,Vector3.Dot(normal,new Vector3(pt.x*24,(pt.y-1.648f)*15,1)));
      float under=1-Gate(.1284f,.1326f,pt.z+16.9f*pt.x*pt.x);
      float rim=(1-Gate(.014f,.019f,Mathf.Abs(pt.y-1.648f)))*(1-Gate(.030f,.035f,Mathf.Abs(pt.x)));
      oral[j].x=inside*under*rim*Gate(.056f,.095f,pt.z);
     }
     Vector3Int key=Raster(pos[j]);
     if(!ids.TryGetValue(key,out int k)){
      bool gefunden=false;
      for(int q=-1;q<=1&&!gefunden;q++)
       for(int x=-1;x<=1&&!gefunden;x++)
        for(int z=-1;z<=1&&!gefunden;z++)gefunden=ids.TryGetValue(key+new Vector3Int(q,x,z),out k);
      if(!gefunden){nein++;pos[j].x*=-1;continue;}
     }
     int b=6*(k/8);
     var delta=Daten.V(profil,b);
     if(delta.sqrMagnitude>1e-16f){
        v[j]+=back.MultiplyVector(delta);
        var dn=Daten.V(profil,b+3);
        normals[j]=normalBack.MultiplyVector(nmat.MultiplyVector(normals[j]).normalized+dn).normalized;
     }
     pos[j]=Daten.V(f,k+3);ao[j]=new Vector2(f[k+6],f[k+7]);
   }
   if(Ablauf.Test)Ablauf.Log($"Teint {id}: {v.Length-nein}/{v.Length} · Koordinaten {v[0]} · {mat.MultiplyPoint3x4(v[0])} · {pos[0]}");
   m.vertices=v;m.normals=normals;m.uv3=ao;m.uv4=oral;
  }else{
    for(int j=0;j<v.Length;j++)pos[j].x*=-1;
    if(beine){
      // Unity's default input stream for a missing UV may carry nonzero
      // occlusion or oral marks. Explicitly initialize the leg surface.
      var ext=Mass.Roh("Beinlicht"+id);
      var nach=new Dictionary<Vector3Int,int>(ext.Length/5);
      for(int k=0;k<ext.Length;k+=5)nach[Raster(Daten.V(ext,k))]=k;
      int offen=0;
      for(int j=0;j<v.Length;j++){
        var tag=Raster(mat.MultiplyPoint3x4(v[j]));
        if(!nach.TryGetValue(tag,out int k)){
          bool ok=false;
          for(int z=-1;z<=1&&!ok;z++)
           for(int y=-1;y<=1&&!ok;y++)
            for(int x=-1;x<=1&&!ok;x++)ok=nach.TryGetValue(tag+new Vector3Int(x,y,z),out k);
          if(!ok){offen++;continue;}
        }
        ao[j]=new Vector2(ext[k+3],ext[k+4]);
      }
      m.uv3=ao;m.uv4=new Vector2[pos.Length];
      if(Ablauf.Test)Ablauf.Log($"Beinlicht {id} · {pos.Length-offen}/{pos.Length}, {offen} ohne Daten");
    }
  }
  m.SetUVs(1,pos);
  if(r.name=="Brille"||r.name.StartsWith("Zierkette")||r.name.StartsWith("Satinbahn")||r.name.StartsWith("Halskette")||r.name=="Stehkragen")
    Abstand.Einnaehen(id,r.name,m,pos,mat);
 }
 static int Lage(string n){
  if(n.StartsWith("Zierkette")||n.StartsWith("Satinbahn")||n.StartsWith("Brustgurt")||n.StartsWith("Rippenkette")||n.StartsWith("Ziersteg")||n.StartsWith("Schließe")||n=="Brosche")return 0;
  if(n.StartsWith("Schleppe"))return 2;
  if(n.StartsWith("Schleier")||n.StartsWith("Oberarmreif"))return 3;
  if(n=="Kettenschloss"||n.StartsWith("Taillen")||n.StartsWith("Seitenriemen")||n.StartsWith("Seitenkette"))return 0;
  if(n=="Rückenspange"||n.StartsWith("Oberer Riemen")||n.StartsWith("Unterer Riemen"))return 1;
  if(n.StartsWith("Strumpf")||n.StartsWith("Spitzenband")||n.Contains("Halter"))return 4;
  if(n.StartsWith("Sandale")||n.StartsWith("Schuhriemen"))return 5;
  if(n=="Brille")return 6;
  if(n.StartsWith("Ring "))return 7;
  if(n.StartsWith("Armreif"))return 8;
  if(n.StartsWith("Halskette")||n=="Kragenschmuck"||n=="Medaillon"||n=="Stehkragen")return 9;
  if(n.Contains("Anhänger")||n.Contains("Ohrstecker"))return 10;
  if(n.Contains("Körper")||n.Contains("Haut")||n.Contains("Unterschenkel")||n=="Augen"||n=="Zähne oben"||n=="Zähne unten"||n=="Zunge"||n=="Nägel"||n=="Wimpern")return -1;
  return 1;
 }
 public static int Art(string key){
  switch(key){
   case "innen":return 34;case "seide0":case "seide1":case "seide2":case "seide3":return 35;case "zwickel":return 23;case "nachtaster":return 21;case "skin":return 0;case "lining":return 1;case "legs":return 2;
   case "eye":return 3;case "lash":return 4;case "mouth":return 5;
   case "enamel":case "mandible":return 6;case "tongue":return 7;case "nail":return 8;
   case "gold":case "light":return 9;case "bronzed":case "brace":return 10;
   case "ring":case "wrist":case "chain":return 11;
   case "ziermetall":case "zierleder":return 36;case "zierstein":return 11;
   case "crystal":return 20;case "ruby":case "bootgem":return 11;case "spectacles":return 12;case "optics":return 13;
   case "satin":case "selvedge":return 14;case "train":return 15;
   case "veils":return 16;case "silk":case "sockcap":return 17;case "guipure":return 18;
   default:return 19;
  }
 }
 internal Material MaterialFuer(string key){
  if(stoff.TryGetValue(key,out var mat))return mat;
  int art=Art(key);
  mat=new Material(Daten.Effekt("Figur")){name=key};
  mat.SetInt("_Art",art);
  mat.SetInt("_Id",id);
  mat.SetTexture("_Teint",Resources.Load<Texture2D>("Art/"+new[]{"seraphine","nora","aurelia"}[id]));
  mat.SetTexture("_Spitze",Resources.Load<Texture2D>(art==21?"Art/Nachtaster":"Art/guipure"));
  mat.SetTexture("_FilmWasser",klima.film);mat.SetTexture("_Quelle",klima.quelle);
  mat.SetVector("_Schmuck",(Vector4)akzent);
  if(gestalt!=null)gestalt.Toenen(mat,HaarFarbe(id));else mat.SetVector("_Haar",(Vector4)HaarFarbe(id));
  mat.SetFloat("_Rahmen",studio?1:0);
  mat.SetFloat("_Schimmer",key=="light"?1:0);
  if(art==13||art==16||art==17||art==18){
   mat.SetFloat("_ZWrite",0);mat.SetInt("_Src",(int)BlendMode.SrcAlpha);mat.SetInt("_Dst",(int)BlendMode.OneMinusSrcAlpha);
   mat.renderQueue=art==13?3020:art==16?3010:2990;
  }
  stoff.Add(key,mat);return mat;
 }
 public bool Sichtbar(int lage){
   if(lage<0)return true;if(lage<6)return lagen[lage];
   if(lage==6)return brille;if(lage==7)return ring;if(lage==8)return armreif;if(lage==9)return amulet;return ohrringe;
 }
 public bool Tragen(Renderer r,int lage){
   if(r.name=="Stehkragen")return kragen;
   if(!Sichtbar(lage)||r==rig.wimpern||Gewebe.Frei(r.name))return false;
   var n=r.name;
   if(Gliederkette.Alt(n))return false;
   if(lage==4&&n.Contains("Halter"))return lagen[1];
   // Verbinden Oberteil und Schärpe: ohne eine der beiden Lagen baumeln sie sonst allein.
   if(n.StartsWith("Taillen")||n.StartsWith("Seitenkette")||n.StartsWith("Seitenriemen"))return lagen[1];
   if(n.StartsWith("Oberer Riemen")||n.StartsWith("Unterer Riemen"))return lagen[4];
   if(r.name=="Kettenschloss"||r.name=="Rückenspange")return amulet;
   return true;
 }
 public void Anziehen(){
   pflege?.sitz.Wechsel();
   if(KragenDefekt)amulet=false;
   if(amulet)kragen=true;
   foreach(var kv in gruppe)kv.Key.enabled=Tragen(kv.Key,kv.Value);
   if(gewebe!=null)foreach(var b in gewebe.bahnen){
     bool an=lagen[b.lage]&&b.verbrannt<1;
     b.ausgabe.enabled=an;
     // Der nächste Takt heftet nur das wieder angezogene Teil neu.
     if(!an)b.aktiv=false;
   }
   strick?.Sicht();futter?.Tick();abdeckung?.Tick(0);pflege?.Bortenpause();schaden?.Tick(0,true);
   wetter.Ebenen(lagen);umkleide?.Nach();
   Satzfarbe();
 }
 public void Ray(bool an){
  if(an==rtx)return;rtx=an;zeichen.Ray(an);
  foreach(var m in stoff.Values)if(an)m.EnableKeyword("ASCH_DXR");else m.DisableKeyword("ASCH_DXR");
 }
 // In a deep lunge let the front knee open out as the ribcage descends.
 // Keep the planted front shoe in its original frame and both lengths fixed.
 internal void Landung(){
   rig.Schwung(id);
   var k=rig.mass.nr;int a=k["thigh_l"],b=k["calf_l"],c=k["foot_l"];
   Vector3 p=rig.stelle[a],mid=rig.stelle[b],ziel=rig.stelle[c];
   var abstand=Vector3.Dot((mid-p).normalized,(rig.Lokal("spine_03")-p).normalized);
   float f=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.06f,.33f,abstand))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.77f,.43f,p.y));
   if(f<.00001f)return;
   var q=rig.drehung[c];
   rig.Kette(a,b,c,ziel,mid+f*new Vector3(-.066f,-.021f,0),1);
   rig.DreheUm(c,q*Quaternion.Inverse(rig.drehung[c]));
 }
 static readonly string[] posten={"D Bewegung","D Klima, Haut, Schaden","D Fussstand","D Last und Nachlauf","D Muskeln","D Skelett setzen, Kleider","D Strick","D Abdeckung und Gewebe","D Fusskontakt","D Pflege, Ketten, Umkleide","D Haar","D Stoffdaten"};
 readonly static bool Zeiten=Ablauf.Flag("--profiling");
 readonly double[] abschnitte=new double[12];long start;int anzahl;
 void Messpunkt(int i){
    if(Figurzeit.An){if(i>0)Figurzeit.Bis(posten[i-1],start);start=Figurzeit.Los();}
    if(!Zeiten)return;
    long zeit=System.Diagnostics.Stopwatch.GetTimestamp();
    if(i>0)abschnitte[i-1]+=(zeit-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
    start=zeit;
    if(i==12&&++anzahl%24==0){
      Ablauf.Log("Zeitprofil ms · "+string.Join(" / ",Array.ConvertAll(abschnitte,x=>(x/24).ToString("F2"))));
      Array.Clear(abschnitte,0,abschnitte.Length);
    }
 }
 // Letzte Haltung über der Grundpose, z. B. Sitz im Sattel. Läuft vor Strick, Stoff,
 // Bändern und Haar, damit alle dieselben Beine sehen wie die Kamera.
 internal Action nachhaltung;
 // Wahr, solange eine andere Darstellung (FalkBild) den ganzen Körper ersetzt: Strick, Bahnen und Ketten sieht dann niemand.
 internal bool verborgen;
 internal void Verborgen(bool an){if(verborgen==an)return;verborgen=an;if(!an)gewebe?.Versetzen();}
 // Rumpf und Arme vor dem Fußaufsatz (Fehltritt, Abstützen, Übersteigen); nur in der Reise gesetzt.
 internal Action<float> oberhaltung;
 public void Pose(string key,float seconds,float dt,bool loop=true,float dauer=.215f,float last=-1){
  wind=wetter.wind;Messpunkt(0);tritt.Loesen();zeit+=dt;if(form!=null)form.sitz=form.werk=0;
  if(pflege!=null)pflege.Bewegung(ref key,ref seconds,dt,ref loop,ref dauer);
  rig.Spielerprobe(key,seconds,dt,loop,dauer);
  if(rig.schwimmAnteil>.001f){
    Schwimmstuetze.Ausrichten(rig,ort,rig.schwimmWasserstand,rig.schwimmTauchtiefe,rig.schwimmAtem,rig.schwimmAnteil);
    // Der Wasserspiegel fuer Gewebe und Klima bleibt die lokale Weltlinie,
    // auch wenn die Figur fuer die Schwimmlage vertikal verschoben wurde.
    if(wetter.wasser>-50f)wetter.wasser=(rig.schwimmWasserstand-ort.position.y)/ort.lossyScale.y;
  }
  rig.schwimmTauch=rig.schwimmAnteil>.01f?Mathf.Clamp01((rig.schwimmWasserstand-.12f-ort.TransformPoint(rig.stelle[rig.kopf]+Vector3.up*rig.hoehe).y)/.33f):0;
  // Tatsächliches Welttempo (horizontal) aus der Ortsänderung; Warps/Sprünge >6 m/s und der erste Wasserframe zählen als Ruhe.
  if(rig.schwimmAnteil>.01f&&dt>0){
    Vector3 weltOrt=ort.position;
    float v=schwimmOrtGueltig?new Vector2(weltOrt.x-schwimmOrt.x,weltOrt.z-schwimmOrt.z).magnitude/dt:0;
    rig.schwimmIst=v>6f?0:Mathf.Clamp01(v/1.4f);
    schwimmOrt=weltOrt;schwimmOrtGueltig=true;
  }else{schwimmOrtGueltig=false;rig.schwimmIst=0;}
  rig.Schwimmpose(dt);
  Schwimmstuetze.Fussfreiheit(rig,ort,rig.schwimmAnteil);
  Schwimmstuetze.Paddelkontakt(rig,ort,rig.schwimmAnteil);
  bool dehn=Dehnung.Ist(key);
  float act=last>=0?last:dehn?.369f:key=="laufen"?.98f:key=="gehen"?.39f:key=="sprung"||key=="studie"?.98f:key=="tango"||key=="mond"?.76f:0;
  if(pflege!=null)act=Mathf.Max(act,pflege.Belastung);
  Messpunkt(1);klima.Schritt(dt*klimaTempo,wetter,act,studio?0:Mathf.DeltaAngle(180,ort.eulerAngles.y));
  schaden?.Tick(dt);
  hautbild.Tick(dt,klimaTempo,klima,wetter);hautbild.Hitze(schaden,dt);
  hautbild.Haltung(rig,key=="atelier"||key=="ruhe"||key=="gehen"||key=="laufen");
  schaden?.Schreck(dt);Trefferhaltung(dt);schaden?.Hitzeschutz(dt);
  if(key=="sprung")Landung();
  if(dehn)dehnung.Stellen(key,seconds,dt);
  oberhaltung?.Invoke(dt);
  Messpunkt(2);if(rig.schwimmAnteil<.5f)tritt.Stand(key,dt);Messpunkt(3);
  if(dehn)dehnung.Haende();
  if(studio)auflage.Tick(this,dt);
  lastpfad.Schritt(dt);pflege?.sitz.Tick(dt);nachlauf.Schritt(dt);Messpunkt(4);muskeln.Aktualisiere(dt,act);Messpunkt(5);
  foreach(var p in pendel)p.Bewege(this,dt);
  fassung.Greifen();
  rig.Anwenden();
  fassung.Aktualisiere();zeichen.Tick(key,rig.t,stil,0,dt);
  rig.Passform(key=="richten"?.84f:0,key=="lachen"?.84f:0,key=="mond"||key=="tango"?.27f:0);
  nachhaltung?.Invoke();umkleide?.Haende(dt);
  nachlauf.Kleider();schaden?.Ausklopfen(dt);
  Messpunkt(6);
  try{
    if(!verborgen)strick?.Beginnen(dt,act);Messpunkt(7);
    if(!verborgen){abdeckung.Tick(dt);gewebe?.Tick(dt);}Messpunkt(8);
  }finally{if(!verborgen)strick?.Abschliessen();}
  tritt.Einlagen(dt);Messpunkt(9);
  pflege?.Kontakt(dt);schaden?.Restteile();if(!verborgen)hueftketten?.Tick(dt);fall?.Tick(dt);umkleide?.Tick(dt);Messpunkt(10);haar?.Tick(dt);Messpunkt(11);Stoffdaten();Messpunkt(12);
 }
 Quaternion rumpfRuhe=Quaternion.identity;
 public void Stoffdaten(){
  futter?.Tick();
  Vector4 klimaWert=new Vector4(klima.last*.01f,klima.rate,klima.haar,wetter.regen);
  zahnlicht.Stelle(rig.formen);
  var gaze=new Vector4(rig.werte[3],rig.werte[4],rig.formen[0],rig.formen[6]);
  var kopf=Matrix4x4.Scale(new Vector3(-1,1,1))*Matrix4x4.Rotate(Quaternion.Inverse(rig.KopfQ));
  // Beugen, Neigen und Drehen des Rumpfs falten Oberteil, Gurte und Borten (Tragefalten.cginc).
  var rumpf=Quaternion.Inverse(rig.drehung[rig.mass.nr["pelvis"]])*rig.drehung[rig.mass.nr["spine_03"]]*Quaternion.Inverse(rumpfRuhe);
  var auf=rumpf*Vector3.up;var quer=rumpf*Vector3.right;
  var falten=new Vector4(Mathf.Clamp(Mathf.Abs(auf.z)*2.4f,0,1),Mathf.Clamp(auf.x*3.2f,-1,1),Mathf.Clamp(quer.z*2.2f,-1,1),0);
  foreach(var m in stoff.Values){
   if(m.name=="satin"||m.name=="selvedge"||Art(m.name)==19)m.SetVector("_Falten",falten);
   if(Art(m.name)<=2)hautbild.Binden(m);
   if(m.name=="enamel"||m.name=="mandible")zahnlicht.Setze(m);
   if(m.name=="eye")m.SetMatrix("_Kopf",kopf);
   if(m.name=="optics"){
     m.SetVector("_Augenhoehe",fassung.punkt);
     m.SetMatrix("_Kopf",Matrix4x4.Scale(new Vector3(-1,1,1))*Matrix4x4.Rotate(Quaternion.Inverse(fassung.richtung)));
   }
   m.SetVector("_Klima",klimaWert);m.SetVector("_Schnitt",wetter.Auswahl(Art(m.name)).Kennung(stoffTest));
   m.SetVector("_Blick",gaze);m.SetVector("_Feuer",feuer);m.SetVector("_Licht",licht);
   m.SetFloat("_Puls",zeit);m.SetFloat("_Probe",schnitt);
  }
 }
 public void Dispose(){
  form?.Dispose();zierde?.Dispose();
  if(ort)ort.gameObject.SetActive(false);
  foreach(var m in stoff.Values)Daten.Entferne(m);
  umkleide?.Dispose();abdeckung?.Dispose();hueftketten?.Dispose();fall?.Dispose();schaden?.Dispose();zeichen?.Dispose();tritt?.Dispose();pflege?.Dispose();muskeln?.Dispose();gewebe?.Dispose();haar?.Dispose();flaum?.Dispose();futter?.Dispose();strick?.Dispose();klima.Dispose();if(ort)Daten.Entferne(ort.gameObject);
 }
}
}
