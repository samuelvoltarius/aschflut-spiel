using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
namespace Aschflut {
// Modelle aus tools/wirtschaft/werkstatt.py (eigene Arbeit), je Teil drei Detailstufen.
public sealed class Werkstattnetze:IDisposable {
 public sealed class Teil{public Mesh[] stufe=new Mesh[3];public int[][] stoffe=new int[3][];}
 public readonly Dictionary<string,Teil> teile=new Dictionary<string,Teil>();
 public readonly Material[] stoff;
 static readonly Color[] farben={new Color(.40f,.25f,.12f),new Color(.24f,.145f,.07f),new Color(.16f,.16f,.17f),new Color(.36f,.35f,.33f),new Color(.33f,.22f,.14f),new Color(.035f,.033f,.035f),new Color(.34f,.15f,.075f),new Color(1f,.30f,.05f),new Color(.42f,.33f,.21f),new Color(.17f,.12f,.08f),new Color(.22f,.27f,.10f),new Color(.01f,.01f,.012f),new Color(.62f,.45f,.17f),new Color(.22f,.34f,.09f),new Color(.42f,.46f,.48f),new Color(.45f,.345f,.24f)};
 static readonly float[] arten={0,0,1,3,3,3,3,3,2,0,3,3,2,2,3,3};
 public static Material Stoff(string name,Color c,float art){var m=new Material(Daten.Effekt("WegHolz")){name=name};m.SetVector("_Dye",QualitySettings.activeColorSpace==ColorSpace.Linear?c.linear:c);m.SetFloat("_Art",art);return m;}
 public Werkstattnetze(){
  stoff=new Material[farben.Length];for(int i=0;i<stoff.Length;i++)stoff[i]=Stoff("Werkstatt "+i,farben[i],arten[i]);stoff[7].SetVector("_Dye",new Vector4(7,1.5f,.16f,1));
  using var b=new BinaryReader(new MemoryStream(File.ReadAllBytes(Daten.Pfad("Werkstatt.bin"))));
  if(b.ReadInt32()!=0x4B575341||b.ReadInt32()!=1)throw new InvalidDataException("Werkstatt.bin");
  int n=b.ReadInt32();if(n<1||n>400)throw new InvalidDataException("Werkstatt.bin");
  for(int t=0;t<n;t++){
   string name=Encoding.UTF8.GetString(b.ReadBytes(b.ReadInt32()));var teil=new Teil();
   for(int l=0;l<3;l++){
    int nv=b.ReadInt32(),ns=b.ReadInt32();if(nv<0||nv>200000||ns<0||ns>16)throw new InvalidDataException(name);
    var p=new Vector3[nv];var q=new Vector3[nv];var uv=new Vector2[nv];
    for(int i=0;i<nv;i++){p[i]=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());q[i]=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());uv[i]=new Vector2(b.ReadSingle(),b.ReadSingle());}
    var m=new Mesh{name="Werkstatt · "+name+" "+l,indexFormat=nv>65000?IndexFormat.UInt32:IndexFormat.UInt16,vertices=p,normals=q,uv=uv,subMeshCount=ns};teil.stoffe[l]=new int[ns];
    for(int s=0;s<ns;s++){teil.stoffe[l][s]=b.ReadInt32();var ix=new int[b.ReadInt32()];for(int i=0;i<ix.Length;i++)ix[i]=b.ReadInt32();m.SetTriangles(ix,s,false);}
    m.RecalculateBounds();m.UploadMeshData(l!=1);teil.stufe[l]=m;
   }
   teile[name]=teil;
  }
 }
 public void Dispose(){foreach(var t in teile.Values)foreach(var m in t.stufe)Daten.Entferne(m);foreach(var m in stoff)Daten.Entferne(m);}
}
// Ein Teil in der Szene; die Detailstufe kommt von seinem Platz.
public sealed class Werkteil {
 public readonly GameObject o;readonly Werkstattnetze.Teil t;readonly MeshFilter f;readonly MeshRenderer r;readonly Material[] stoff;int stufe=-1;
 public Transform Ort=>o.transform;
 public Werkteil(Werkstattnetze n,string name,Transform eltern){
  t=n.teile[name];stoff=n.stoff;o=new GameObject(name);o.layer=28;o.transform.SetParent(eltern,false);f=o.AddComponent<MeshFilter>();r=o.AddComponent<MeshRenderer>();Stufe(1);}
 public void Stufe(int s){if(s==stufe)return;stufe=s;f.sharedMesh=t.stufe[s];r.sharedMaterials=Array.ConvertAll(t.stoffe[s],i=>stoff[i]);r.shadowCastingMode=s==2?ShadowCastingMode.Off:ShadowCastingMode.On;}
 public void An(bool an){if(o.activeSelf!=an)o.SetActive(an);}
}
// Zeigt die Dorfkette. Alle Mengen kommen aus dem Wirtschaftsbuch, aller Fortschritt aus der Kette;
// die Ansicht besitzt und erzeugt nichts.
public sealed partial class Kettenansicht:IDisposable {
 // Verschiebung des Modells auf den Arbeitenden zu und Drehung der Arbeitsseite, je Platz.
 static readonly float[] schub={.30f,0,.80f,-.55f,.2f,0,0,.95f,.85f},dreh={0,180,270,270,180,0,0,0,0};
 readonly Fahrt f;readonly GameObject root;readonly Werkstattnetze netze;readonly GameObject[] platz=new GameObject[KettenRegel.Anzahl];readonly List<Werkteil>[] teile=new List<Werkteil>[KettenRegel.Anzahl];
 readonly Werkteil[] lage=new Werkteil[6],kohle=new Werkteil[4],erz=new Werkteil[4],barren=new Werkteil[6],vorrat=new Werkteil[6],fertig=new Werkteil[3],stumpf=new Werkteil[12];
 readonly Werkteil[] gruen=new Werkteil[5],reif=new Werkteil[5],garbe=new Werkteil[6],fisch=new Werkteil[8];readonly float[] boden=new float[5];
 readonly Werkteil[] topf=new Werkteil[4],wachs=new Werkteil[3],biene=new Werkteil[9],haut=new Werkteil[3],lederstueck=new Werkteil[3],rinde=new Werkteil[3];
 readonly Werkteil waffe,holzmeiler,decke,haspel,kuebel,wasser,glut,balg,leder;readonly GameObject seil;readonly Material seilstoff;
 readonly GameObject meilerRauch,ofenFeuer,ofenRauch;readonly List<Mesh> eigene=new List<Mesh>();readonly Material funken;
 public Werkstattnetze Netze=>netze;public Vector3 Kurbel{get;private set;} public float KurbelMitte=>haspel.Ort.position.y; public Vector3 Balggriff{get;private set;}
 Werkteil Neu(int p,string name){var t=new Werkteil(netze,name,platz[p].transform);teile[p].Add(t);return t;}
 public Transform Platz(int i)=>platz[i].transform;
 public Kettenansicht(Fahrt fahrt,Transform eltern){
  f=fahrt;ImkerDa=!f.KetteFehlt(KettenRegel.Imker);GerberDa=!f.KetteFehlt(KettenRegel.Gerber);netze=new Werkstattnetze();funken=new Material(Daten.Effekt("Funken"));var d=f.Dorfkette;
  root=new GameObject("Dorfkette · Werkplätze");root.layer=28;root.transform.SetParent(eltern,false);
  for(int i=0;i<KettenRegel.Anzahl;i++){
   teile[i]=new List<Werkteil>();if(f.KetteFehlt(i))continue;if(i==6){Fischplatz();continue;}var zu=(d.Stand(i)-d.Platz(i)).normalized;platz[i]=new GameObject(KettenRegel.Ortsname[i]);platz[i].layer=28;platz[i].transform.SetParent(root.transform,false);
   var ort=d.Platz(i)+zu*schub[i];
   // Der Platz liegt in der mittleren Neigung des Bodens, damit nichts schwebt oder versinkt.
   float r=KettenRegel.Radius[i]*.7f;Vector3 a=f.g.Szene(ort+Vector2.right*r),b=f.g.Szene(ort-Vector2.right*r),c=f.g.Szene(ort+Vector2.up*r),e=f.g.Szene(ort-Vector2.up*r);var oben=Vector3.Cross(c-e,a-b).normalized;if(oben.y<0)oben=-oben;if(i==KettenRegel.Schmiede||i==KettenRegel.Ofen)oben=Vector3.Slerp(oben,Vector3.up,.8f);
   var mitte=f.g.Szene(ort);mitte.y=(a.y+b.y+c.y+e.y)*.25f;platz[i].transform.position=mitte;
   platz[i].transform.rotation=Quaternion.FromToRotation(Vector3.up,oben)*Quaternion.LookRotation(new Vector3(zu.x,0,-zu.y),Vector3.up)*Quaternion.Euler(0,dreh[i],0);
  }
  Neu(0,"holz_bock");for(int i=0;i<6;i++)lage[i]=Neu(0,"holz_lage"+i);
  Neu(1,"meiler_platz");holzmeiler=Neu(1,"meiler_holz");decke=Neu(1,"meiler_decke");for(int i=0;i<4;i++)kohle[i]=Neu(1,"kohle_haufen"+i);
  Neu(2,"grube_bau");haspel=Neu(2,"grube_haspel");haspel.Ort.localPosition=new Vector3(0,1.56f,0);kuebel=Neu(2,"grube_kuebel");wasser=Neu(2,"grube_wasser");wasser.Ort.localRotation=Quaternion.Euler(0,45,0);for(int i=0;i<4;i++)erz[i]=Neu(2,"erz_haufen"+i);
  seilstoff=Werkstattnetze.Stoff("Haspelseil",new Color(.42f,.33f,.21f),2);seil=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Daten.Entferne(seil.GetComponent<Collider>());seil.name="Seil";seil.layer=28;seil.transform.SetParent(platz[2].transform,false);seil.GetComponent<Renderer>().sharedMaterial=seilstoff;
  Neu(3,"ofen_bau");glut=Neu(3,"ofen_glut");Neu(3,"ofen_balg_fuss");var fest=new Vector3(.7f,.29f,0);Neu(3,"ofen_balg_unten").Ort.localPosition=fest;balg=Neu(3,"ofen_balg_oben");balg.Ort.localPosition=fest+Vector3.up*.05f;leder=Neu(3,"ofen_balg_leder");leder.Ort.localPosition=fest;for(int i=0;i<6;i++)barren[i]=Neu(3,"eisen_barren"+i);
  Neu(4,"gestell");for(int i=0;i<6;i++)vorrat[i]=Neu(4,"gestell_eisen"+i);for(int i=0;i<3;i++)fertig[i]=Neu(4,"gestell_werkzeug"+i);waffe=Neu(4,"gestell_waffe");
  if(platz[5]!=null)for(int i=0;i<5;i++){
   // Jeder Streifen liegt für sich auf dem Boden.
   var lage0=new Vector3(0,0,-2.04f+i*1.02f);Vector3 Auf(float x){var q=platz[5].transform.TransformPoint(lage0+Vector3.right*x);return f.g.Szene(new Vector2(q.x,-q.z));}
   var li=Auf(-1.9f);var re=Auf(1.9f);var streifen=new GameObject("Streifen "+i).transform;streifen.SetParent(platz[5].transform,false);streifen.position=(li+re+Auf(0))/3+Vector3.up*.01f;var quer=(re-li).normalized;streifen.rotation=Quaternion.LookRotation(Vector3.Cross(quer,Vector3.up),Vector3.up)*Quaternion.identity;streifen.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.Cross(quer,Vector3.up),quer),Vector3.Cross(Vector3.Cross(quer,Vector3.up),quer).y>0?Vector3.Cross(Vector3.Cross(quer,Vector3.up),quer):Vector3.up);
   Werkteil Am(string n0){var t0=new Werkteil(netze,n0,streifen);teile[5].Add(t0);return t0;}Am("acker_erde");gruen[i]=Am("acker_gruen");reif[i]=Am("acker_reif");}
  if(platz[5]!=null)for(int i=0;i<6;i++){garbe[i]=Neu(5,"acker_garbe");var q=platz[5].transform.TransformPoint(new Vector3(-2.35f+(i%2)*.1f,0,-1.6f+i*.62f));garbe[i].Ort.position=f.g.Szene(new Vector2(q.x,-q.z));}
  NeueWerke();
  for(int i=0;i<stumpf.Length;i++){stumpf[i]=new Werkteil(netze,"stumpf",root.transform);stumpf[i].An(false);}
  meilerRauch=Feuer(1,new Vector3(0,.75f,0),.55f,0,0,7);ofenFeuer=Feuer(3,new Vector3(0,.16f,-.42f),.17f,1,6,0);ofenRauch=Feuer(3,new Vector3(0,1.0f,0),.34f,0,8,4);
  Rauchgestell();Tick(0);
 }
 // Imker und Gerber (O41). Sie kommen erst später ins Dorf, dann baut KettenBild die Ansicht neu.
 public readonly bool ImkerDa,GerberDa;
 public Vector2 Werkmitte(int i)=>f.Dorfkette.Platz(i)+(f.Dorfkette.Stand(i)-f.Dorfkette.Platz(i)).normalized*schub[i];
 void NeueWerke(){
  if(platz[KettenRegel.Imker]!=null){const int p=KettenRegel.Imker;Neu(p,"zeidel_stand");Neu(p,"zeidel_bank");for(int i=0;i<topf.Length;i++)topf[i]=Neu(p,"honig_topf"+i);for(int i=0;i<wachs.Length;i++)wachs[i]=Neu(p,"wachs_scheibe"+i);for(int i=0;i<biene.Length;i++)biene[i]=Neu(p,"biene");}
  if(platz[KettenRegel.Gerber]!=null){const int p=KettenRegel.Gerber;Neu(p,"gerb_grube");Neu(p,"gerb_lohe");Neu(p,"gerb_baum");Neu(p,"gerb_gestell");for(int i=0;i<3;i++){haut[i]=Neu(p,"gerb_haut"+i);lederstueck[i]=Neu(p,"gerb_leder"+i);rinde[i]=Neu(p,"gerb_rinde"+i);}}
 }
 void NeueWerkeTick(Ortswirtschaft w,Vector2 ich,float zeit){
  if(platz[KettenRegel.Imker]!=null&&platz[KettenRegel.Imker].activeSelf){
   Zahl(topf,w.Bestand(KettenRegel.Imkerei,"honig"),3);Zahl(wachs,w.Bestand(KettenRegel.Imkerei,"wachs"),1);
   // Bienen kreisen vor den Fluglöchern, solange sie fliegen können.
   bool fliegt=(f.Dorfkette.Platz(KettenRegel.Imker)-ich).sqrMagnitude<196&&ZeidelRegel.Flugwetter(f.KetteWetter)&&!Weltzeit.IstNacht(f.k.zeit)&&ZeidelRegel.Zeit(Weltzeit.Zeit(f.k.zeit))>0;
   for(int i=0;i<biene.Length;i++){biene[i].An(fliegt);if(!fliegt)continue;float a=zeit*(1.5f+.23f*i)+i*2.1f,x=-.8f+.8f*(i%3);var q=new Vector3(x+.30f*Mathf.Sin(a)+.06f*Mathf.Sin(a*5.3f),.80f+.22f*Mathf.Sin(a*.7f+i)+.03f*Mathf.Sin(a*7),.62f+.24f*Mathf.Cos(a));biene[i].Ort.localPosition=q;biene[i].Ort.localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg+90,0);}}
  if(platz[KettenRegel.Gerber]!=null&&platz[KettenRegel.Gerber].activeSelf){
   var a=f.Dorfkette.leute[KettenRegel.Gerber];int nass=w.Bestand(KettenRegel.Gerberei,"fell");if(Schafft(a)&&a.tat==KettenTat.Werken)nass=Mathf.Max(1,nass);Zahl(haut,nass,1);Zahl(lederstueck,w.Bestand(KettenRegel.Gerberei,"leder"),2);Zahl(rinde,w.Bestand(KettenRegel.Gerberei,"rinde"),1);}
 }
 public Vector2 FischGestell;
 void Fischplatz(){
  // Das Gestell steht an Land neben dem Fischer, die Rückseite zum Wasser.
  var d=f.Dorfkette;var zu=(d.Platz(6)-d.Stand(6)).normalized;var quer=new Vector2(-zu.y,zu.x);var ort=d.Stand(6)-zu*.55f+quer*1.75f;if(!f.g.Frei(ort,.5f,true)){ort=d.Stand(6)-zu*.55f-quer*1.75f;}
  FischGestell=ort;platz[6]=new GameObject(KettenRegel.Ortsname[6]);platz[6].layer=28;platz[6].transform.SetParent(root.transform,false);platz[6].transform.SetPositionAndRotation(f.g.Szene(ort),Quaternion.LookRotation(new Vector3(zu.x,0,-zu.y),Vector3.up));Neu(6,"fisch_gestell");for(int i=0;i<8;i++)fisch[i]=Neu(6,"fisch"+i);
 }
 // Gleiche Punktform wie Glut: 0 Flamme, 1 Funke, 2 Schein, 4 Rauch.
 GameObject Feuer(int p,Vector3 ort,float gross,int flammen,int spruehen,int rauch)=>Feuer(platz[p].transform,p,ort,gross,flammen,spruehen,rauch);
 GameObject Feuer(Transform eltern,int p,Vector3 ort,float gross,int flammen,int spruehen,int rauch,bool schein=true){
  var o=new GameObject("Feuer und Rauch");o.layer=28;o.transform.SetParent(eltern,false);var v=new List<Vector3>();var c=new List<Color>();var uv=new List<Vector4>();var typ=new List<Vector3>();var ix=new List<int>();var r=new System.Random(77+p);
  void Punkt(int art,Vector3 q,float s){float w=(float)r.NextDouble()*97;int i=v.Count;for(int k=0;k<4;k++){v.Add(q);c.Add(new Color(1f,.42f,.12f));uv.Add(new Vector4(k==1||k==2?1:0,k>=2?1:0,s,w));typ.Add(new Vector3(art,.55f+Mathf.Abs(Mathf.Cos(w))*.43f,-1));}ix.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});}
  for(int i=0;i<flammen;i++){Punkt(0,ort,gross);if(schein)Punkt(2,ort+Vector3.up*.1f,gross*1.6f);}for(int i=0;i<spruehen;i++)Punkt(1,ort,gross);for(int i=0;i<rauch;i++)Punkt(4,ort,gross);
  var m=new Mesh{name="Kettenfeuer"};m.SetVertices(v);m.SetColors(c);m.SetUVs(0,uv);m.SetUVs(1,typ);m.SetTriangles(ix,0);m.bounds=new Bounds(ort+Vector3.up*2,Vector3.one*8);eigene.Add(m);
  o.AddComponent<MeshFilter>().sharedMesh=m;var mr=o.AddComponent<MeshRenderer>();mr.sharedMaterial=funken;mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;return o;
 }
 static void Zahl(Werkteil[] t,int menge,int je){int n=menge<=0?0:Mathf.Min(t.Length,(menge+je-1)/je);for(int i=0;i<t.Length;i++)t[i].An(i<n);}
 public static bool Schafft(KettenPerson a)=>a!=null&&a.stufe==2&&(a.tat!=KettenTat.Helfen||a.dauer>0)&&(a.tat==KettenTat.Werken||a.tat==KettenTat.Faellen||a.tat==KettenTat.Graben||a.tat==KettenTat.Schoepfen||a.tat==KettenTat.Aufschichten||a.tat>=KettenTat.Ernten);
 public void Tick(float dt){
  var d=f.Dorfkette;var w=f.Wirtschaft?.buch;if(d==null||w==null)return;var ich=f.p.ort;float zeit=f.k.Bild;
  for(int i=0;i<KettenRegel.Anzahl;i++){if(platz[i]==null)continue;float weit=(d.Platz(i)-ich).magnitude;bool nah=weit<95;if(platz[i].activeSelf!=nah)platz[i].SetActive(nah);if(!nah)continue;int s=weit<14?0:weit<36?1:2;foreach(var t in teile[i])t.Stufe(s);}
  string was=f.KetteSpielerRezept;bool Amt(int p,params int[] taten){var a=d.leute[p];return Schafft(a)&&Array.IndexOf(taten,a.tat)>=0;}
  Zahl(lage,w.Bestand(KettenRegel.Forst,"holz"),4);
  bool brennt=d.meilerDauer>0;holzmeiler.An(!brennt&&d.meilerHolz>0||Amt(1,KettenTat.Aufschichten)&&d.leute[1].fortschritt>d.leute[1].dauer*.35f||was=="holzkohle");decke.An(brennt);meilerRauch.SetActive(brennt);Zahl(kohle,w.Bestand(KettenRegel.Koehlerei,"holzkohle"),3);
  Zahl(erz,w.Bestand(KettenRegel.Erzgrube,"eisenerz"),5);
  bool dreht=Amt(2,KettenTat.Graben,KettenTat.Schoepfen)||was=="graben"||was=="schoepfen";
  // Der Kübel fährt auf und ab, die Kurbel dreht passend dazu (Seil auf 0,1 m Halbmesser).
  float hub=dreht?.5f-.5f*Mathf.Cos(zeit*.9f):0;float tief=.55f+.42f*hub;float winkel=(tief-.55f)/.1f*Mathf.Rad2Deg;
  bool bruch=f.KetteDefekt(Fahrt.GeraetHaspel);haspel.Ort.localRotation=Quaternion.Euler(winkel,0,bruch?-9:0);if(bruch)tief=.42f; // gebrochenes Lager: die Welle hängt schief, der Kübel liegt unten
  kuebel.Ort.localPosition=new Vector3(0,tief,0);float oben=1.47f,unten=tief+.53f;seil.transform.localPosition=new Vector3(0,(oben+unten)*.5f,0);seil.transform.localScale=new Vector3(.022f,Mathf.Max(.001f,(oben-unten)*.5f),.022f);
  Kurbel=haspel.Ort.TransformPoint(new Vector3(1.27f,.32f,0));
  wasser.An(d.grubenWasser>.03f);wasser.Ort.localPosition=new Vector3(0,.06f+.45f*d.grubenWasser,0);
  bool heiss=Amt(3,KettenTat.Werken)||was=="eisen";glut.An(heiss);ofenFeuer.SetActive(heiss);ofenRauch.SetActive(heiss);Zahl(barren,w.Bestand(KettenRegel.Huette,"eisen"),1);
  float pump=heiss?9+7*Mathf.Sin(zeit*2.6f):5;balg.Ort.localRotation=Quaternion.Euler(0,0,pump);if(f.KetteDefekt(Fahrt.GeraetBalg)){pump=1;balg.Ort.localRotation=Quaternion.Euler(0,0,pump);}leder.Ort.localScale=new Vector3(1,Mathf.Tan(pump*Mathf.Deg2Rad)*.74f+.05f,1);Balggriff=balg.Ort.TransformPoint(new Vector3(1.05f,.21f,0));
  Zahl(vorrat,w.Bestand(KettenRegel.Schmiedehof,"eisen"),1);Zahl(fertig,w.Bestand(KettenRegel.Schmiedehof,"werkzeug"),1);waffe.An(w.Bestand(KettenRegel.Schmiedehof,"waffe")>0);
  if(platz[5]!=null){for(int i=0;i<5;i++){var x=w.Feld(d.acker[i]);bool steht=x!=null&&x.Zustand==0;float alter=steht?Mathf.Clamp01((w.Tag-x.Tag+Mathf.Repeat(w.Takt,24)/24f)/Ortswirtschaft.ReifeTage):0;bool voll=alter>=.8f;
    // Schaden macht den Bestand sichtbar niedriger.
    float hoch=Mathf.Lerp(.06f,.78f,alter)*(steht?1-.45f*x.Schaden/100f:1);gruen[i].An(steht&&!voll);reif[i].An(steht&&voll);(voll?reif[i]:gruen[i]).Ort.localScale=new Vector3(1,hoch,1);}
   Zahl(garbe,w.Bestand(KettenRegel.Ackerhof,"getreide"),8);}
  NeueWerkeTick(w,ich,zeit);RauchTick(w,ich);if(platz[6]!=null)Zahl(fisch,w.Bestand(KettenRegel.Fischerei,"fisch"),1);
  int n=0;foreach(var b in d.baeume){if(n>=stumpf.Length)break;if(b.gefaellt<=0||(b.P-ich).sqrMagnitude>1600)continue;var t=stumpf[n++];t.An(true);t.Ort.position=f.g.Szene(b.P);t.Ort.localRotation=Quaternion.Euler(0,b.x*77,0);t.Stufe((b.P-ich).sqrMagnitude<200?0:1);}
  while(n<stumpf.Length)stumpf[n++].An(false);
 }
 public void Dispose(){Daten.Entferne(root);netze.Dispose();foreach(var m in eigene)Daten.Entferne(m);Daten.Entferne(funken);Daten.Entferne(seilstoff);if(rauchStoff!=null)foreach(var m in rauchStoff)Daten.Entferne(m);}
}
public partial class Ablauf {
 Kettenansicht kettenansicht;Fahrt kettenFahrt;
 sealed class KettenFigur{public Gestalt g;public Berufstracht tracht;public GameObject karre;public Werkteil rad;public readonly Werkteil[] last=new Werkteil[7];public Werkteil werkzeug;public string werkzeugName="";public float gier,gewicht;public Vector2 vor;public string wer;public bool bekannt;public Werkteil kasten;public Karrengang schieben;public bool karreAn;public int last0=-1;}
 readonly KettenFigur[] kettenFigur=new KettenFigur[2*KettenRegel.Anzahl];
 static readonly string[] kettenLast={"last_holz","last_kohle","last_erz","last_eisen","last_ware","last_korn","last_fisch"};
 void KettenBildEnde(){
  for(int i=0;i<kettenFigur.Length;i++)KettenFigurWeg(i);
  kettenansicht?.Dispose();kettenansicht=null;kettenFahrt=null;
 }
 void KettenFigurWeg(int i){var x=kettenFigur[i];if(x==null)return;DorfmannWeg(x.wer);x.tracht?.Dispose();if(x.g!=null){x.g.Zeige(false);x.g.Dispose();}Daten.Entferne(x.karre);if(x.werkzeug!=null)Daten.Entferne(x.werkzeug.o);kettenFigur[i]=null;}
 Hain kettenHain;
 void KettenBild(float dt){
  FestnetzPruefen(fahrt,dt);var f=fahrt;if(f?.Dorfkette==null||bau==null){if(kettenansicht!=null)KettenBildEnde();return;}
  if(kettenansicht==null||kettenFahrt!=f||kettenansicht.ImkerDa==f.KetteFehlt(KettenRegel.Imker)||kettenansicht.GerberDa==f.KetteFehlt(KettenRegel.Gerber)){KettenBildEnde();kettenansicht=new Kettenansicht(f,bau.ort);kettenFahrt=f;kettenHain=null;}
  // Gras und Büsche weichen auf den Arbeitsplätzen; ein neuer Wald bekommt sie erneut gesagt.
  if(hain!=null&&kettenHain!=hain){kettenHain=hain;for(int i=0;i<4;i++)hain.ArbeitsplatzFreistellen(f.Dorfkette.Platz(i),KettenRegel.Radius[i]+.35f);if(!f.KetteFehlt(5))hain.ArbeitsplatzFreistellen(f.Dorfkette.Platz(5),2.9f);if(!f.KetteFehlt(6)){var st=f.Dorfkette.Stand(6);hain.ArbeitsplatzFreistellen(Vector2.Lerp(st,f.Dorfkette.Platz(6),.35f),1.7f);hain.ArbeitsplatzFreistellen(kettenansicht.FischGestell,1.3f);}for(int i=KettenRegel.Imker;i<KettenRegel.Anzahl;i++)if(!f.KetteFehlt(i))hain.ArbeitsplatzFreistellen(kettenansicht.Werkmitte(i),2.3f);if(kettenansicht.RauchDa)hain.ArbeitsplatzFreistellen(kettenansicht.RauchOrt,1.5f);}
  kettenansicht.Tick(dt);const int nl=KettenRegel.Anzahl;for(int i=0;i<nl;i++)if(i!=4&&!f.KetteFehlt(i))KettenFigurBild(i,f.Dorfkette.leute[i],dt);
  // Lehrlinge stehen in den Plätzen hinter den Meistern, je einer beim Meister.
  for(int i=0;i<nl;i++){var x=f.KetteLehrling(i);if(x==null||x.zuhause>=0||kettenFigur[nl+i]?.wer!=null&&kettenFigur[nl+i].wer!=x.a.id)KettenFigurWeg(nl+i);if(x!=null&&x.zuhause<0)KettenFigurBild(nl+i,x.a,dt);}
 }
 void KettenFigurBild(int nr,KettenPerson a,float dt){
  var f=fahrt;int i=a.platz;bool lehre=nr>=KettenRegel.Anzahl;var x=kettenFigur[nr];float weit=(a.Ort-f.p.ort).sqrMagnitude;bool sicht=weit<2025&&!f.KetteDrinnen(a);
  if(x==null){if(!sicht)return;x=kettenFigur[nr]=new KettenFigur{wer=a.id};x.g=GastImSpiel(3);x.g.ort.name=Fahrt.KetteName(a.id);if(lehre)x.g.ort.localScale*=.93f;x.tracht=Berufstracht.Versuche(x.g,lehre?Berufstracht.Bote:new[]{Berufstracht.Nachbar,Berufstracht.Nachbar,Berufstracht.Lagermeister,Berufstracht.Nachbar,0,Berufstracht.Ackerbauer,Berufstracht.Nachbar,Berufstracht.Nachbar,Berufstracht.Lagermeister}[i],false);
   var n=kettenansicht.Netze;x.karre=new GameObject("Schubkarre "+Fahrt.KetteName(a.id));x.karre.layer=28;x.karre.transform.SetParent(bau.ort,false);x.kasten=new Werkteil(n,"karre",x.karre.transform);x.rad=new Werkteil(n,"karre_rad",x.karre.transform);x.schieben=new Karrengang(x.karre.transform,x.rad.Ort);for(int j=0;j<7;j++)x.last[j]=new Werkteil(n,kettenLast[j],x.karre.transform);}
  bool erst=!x.g.ort.gameObject.activeSelf;x.g.Zeige(sicht);
  if(!sicht){x.karre.SetActive(false);x.karreAn=false;x.werkzeug?.An(false);x.bekannt=false;return;}
  bool geht=f.KetteLaeuft(a),schafft=Kettenansicht.Schafft(a);var d=f.Dorfkette;
  // Mit der Karre: anfassen, anheben, wenden, gehen, absetzen. Die Zeiten dazu hält Fahrt.KarrenHalt ein.
  bool karre=a.karre&&(a.tat==KettenTat.Liefern||a.tat==KettenTat.Rueck)&&a.stufe==1,setzt=!karre&&x.karreAn&&!schafft&&!geht&&(x.schieben.Hub>0||x.gewicht>.01f);
  Vector2 blick=setzt||karre&&x.karreAn&&x.schieben.Hub<.95f&&!geht?new Vector2(x.schieben.Karre.forward.x,-x.schieben.Karre.forward.z):karre&&a.weg.Count>a.index?f.KarrenBlick(a):geht?a.weg[a.index]-a.Ort:a.tat==KettenTat.Faellen&&a.baum>=0?d.baeume[a.baum].P-a.Ort:d.Platz(i)-a.Ort;
  float ziel=-Fahrt.Winkel(blick)*Mathf.Rad2Deg;if(!x.bekannt||blick.sqrMagnitude<.0004f)x.gier=x.bekannt?x.gier:ziel;else x.gier=Mathf.MoveTowardsAngle(x.gier,ziel,Mathf.Max((karre&&x.karreAn?115:260)*dt,karre&&geht?Mathf.Abs(Mathf.DeltaAngle(x.gier,ziel))*(1-Mathf.Exp(-8*dt)):0)); // Unterwegs darf die Karre dem Weg nie weit nachhängen, sonst steht das Rad neben der geprüften Spur.
  int art=a.menge<=0?-1:a.ware=="holz"?0:a.ware=="holzkohle"?1:a.ware=="eisenerz"?2:a.ware=="eisen"?3:a.ware=="getreide"?5:a.ware=="fisch"?6:4;
  x.g.ort.SetPositionAndRotation(f.g.Szene(a.Ort),Quaternion.Euler(0,x.gier,0));Gastwetter(x.g);RegungFuehren(x.tracht?.Regung,a.id,a.Ort,karre||setzt?f.g.Szene(a.Ort+blick.normalized*2.2f,.5f):schafft?f.g.Szene(a.Ort+blick.normalized*.7f,.8f):(Vector3?)null,karre||setzt?(art>=0?.75f:.3f):schafft?.6f:0,dt);x.g.Spiele(karre||setzt?"action":geht?"move":"idle",f.k.Bild,erst?1:dt);
  var rig=x.g.kopf?.hof?.r;var vorn=x.g.ort.forward;if(Vector3.Dot(vorn,new Vector3(blick.x,0,-blick.y))<0&&!geht&&Mathf.Abs(Mathf.DeltaAngle(x.gier,ziel))<20)vorn=-vorn;
  // Laufrichtung aus dem Weg statt aus der Modellachse: die Figur blickt je nach Vorlage entlang +Z oder -Z.
  float g=(x.gier-ziel)*Mathf.Deg2Rad;var soll=new Vector3(blick.x,0,-blick.y);vorn=soll.sqrMagnitude>.0001f?Quaternion.Euler(0,Mathf.DeltaAngle(ziel,x.gier),0)*soll.normalized:x.g.ort.forward;
  float gross=rig!=null?rig.pivot.lossyScale.y:1;
  // Die Karre steht erst da, wenn der Mann in Fahrtrichtung blickt. Nach dem Absetzen bleibt sie stehen, bis er weitergeht.
  float weg=x.bekannt?(a.Ort-x.vor).magnitude:0;if(weg>.6f)weg=0;
  if(karre&&!x.karreAn&&(Mathf.Abs(Mathf.DeltaAngle(x.gier,ziel))<5||geht)){x.karreAn=true;x.schieben.Neu();x.gewicht=0;x.last0=art;if(geht)x.gewicht=1;}
  else if(!karre&&!setzt&&x.karreAn&&(geht||schafft))x.karreAn=false;
  if(x.schieben.Hub<.05f&&karre)x.last0=art;else if(!karre)x.last0=-1;
  x.karre.SetActive(x.karreAn);bool faehrt=x.karreAn&&(karre||setzt);
  if(x.karreAn){int s=weit<200?0:weit<900?1:2;x.kasten.Stufe(s);x.rad.Stufe(s);for(int j=0;j<7;j++){x.last[j].An(j==x.last0);x.last[j].Stufe(s);}}
  x.vor=a.Ort;x.bekannt=true;
  x.gewicht=Mathf.MoveTowards(x.gewicht,schafft||faehrt&&(karre||x.schieben.Hub>0)?1:0,dt*3.5f);if(erst)x.gewicht=schafft||faehrt?1:0;
  if(rig!=null&&faehrt){
   x.werkzeug?.An(false);float ab=karre&&(geht||x.gewicht>.98f)&&!(a.tat==KettenTat.Rueck&&a.gangZeit<Fahrt.KarreAbladen)?1:0;
   x.schieben.Pose(rig,x.g.ort.position,vorn,weg,dt,x.last0>=0?1:0,ab,Mathf.SmoothStep(0,1,x.gewicht),p=>f.g.Szene(new Vector2(p.x,-p.z)).y);KettenGriffe[nr]=x.schieben.HandFehler;rig.Anwenden();}
  else if(rig!=null&&x.gewicht>.01f&&schafft){KettenPose(x,i,nr,a,rig,vorn,gross);rig.Anwenden();}else x.werkzeug?.An(false);
  x.tracht?.Nachpose(rig!=null&&x.gewicht>.01f&&(schafft||faehrt),false);DorfmannBild(a.id,x.g,x.tracht,erst?1:dt,schafft||faehrt);
 }
 void KettenPose(KettenFigur x,int i,int nr,KettenPerson a,Skelett rig,Vector3 vorn,float gross){
  float w=Mathf.SmoothStep(0,1,x.gewicht),zeit=fahrt.k.Bild;var fuss=x.g.ort.position;var basis=Quaternion.LookRotation(vorn,Vector3.up);Vector3 L,R;Transform griff=null;var z=new Berufszyklus();string werkzeug="";int tat=a.tat==KettenTat.Helfen?LehrTat[i]:a.tat;bool hilft=a.tat==KettenTat.Helfen;
  if(i==2&&!hilft&&tat!=KettenTat.Richten){var k=kettenansicht.Kurbel;var achse=kettenansicht.Platz(2).right*(.055f*Mathf.Sign(Vector3.Dot(kettenansicht.Platz(2).right,basis*Vector3.right)+.001f));L=k-achse;R=k+achse;z.rumpfVor=Mathf.Lerp(26,1,Mathf.InverseLerp(kettenansicht.KurbelMitte-.32f,kettenansicht.KurbelMitte+.32f,k.y));} // unten beugt er sich, oben streckt er sich
  else if(i==3&&!hilft&&tat!=KettenTat.Richten){var k=kettenansicht.Balggriff;var s=kettenansicht.Platz(3).right*.05f;L=k-s;R=k+s;z.rumpfVor=36-6*Mathf.Sin(zeit*2.6f);}
  else{
   float u=Mathf.Repeat(zeit/1.7f+nr*.3f,1);float schlag=u<.62f?Mathf.SmoothStep(1,0,u/.62f):u<.76f?Mathf.Pow((u-.62f)/.14f,1.6f):1;Quaternion q;Vector3 mitte;float griffL,griffR;
   if(tat==KettenTat.Faellen){werkzeug="axt";float seit=Mathf.Lerp(78,4,schlag);q=basis*Quaternion.Euler(0,seit,0)*Quaternion.Euler(92-14*(1-schlag),0,0)*Quaternion.Euler(0,-90,0);mitte=fuss+basis*new Vector3(Mathf.Lerp(.24f,.05f,schlag),.98f,Mathf.Lerp(.24f,.40f,schlag))*gross;griffL=-.36f;griffR=-.12f;z.rumpfDreh=Mathf.Lerp(26,-8,schlag);z.rumpfVor=10;}
   else if(tat==KettenTat.Aufschichten){werkzeug="scheitlast";q=basis;mitte=fuss+basis*new Vector3(0,.95f+.10f*Mathf.Sin(zeit*1.8f),.36f)*gross;griffL=griffR=0;z.rumpfVor=14+8*Mathf.Sin(zeit*1.8f);}
   else if(tat==KettenTat.Fischen){werkzeug="angel";q=basis*Quaternion.Euler(52+4*Mathf.Sin(zeit*.8f),6,0);mitte=fuss+basis*new Vector3(.05f,1.0f,.34f)*gross;griffL=-.42f;griffR=-.12f;z.rumpfVor=4;}
   else if(i==KettenRegel.Imker&&tat==KettenTat.Werken){werkzeug="wabenmesser";float zug=.5f-.5f*Mathf.Cos(zeit*2.2f);q=basis*Quaternion.Euler(84,0,0);mitte=fuss+basis*new Vector3(.03f,1.02f+.10f*zug,.44f)*gross;griffL=-.25f;griffR=-.10f;z.rumpfVor=15+4*zug;}
   else if(i==KettenRegel.Gerber&&tat==KettenTat.Werken){werkzeug="kohlrechen";float zug=.5f-.5f*Mathf.Cos(zeit*2f);q=basis*Quaternion.Euler(112,0,0);mitte=fuss+basis*new Vector3(.05f,1.02f,.36f-.12f*zug)*gross;griffL=-.36f;griffR=-.10f;z.rumpfVor=16+6*zug;}
   else if(tat==KettenTat.Richten){werkzeug="hammer";q=basis*Quaternion.Euler(Mathf.Lerp(28,96,schlag),0,0);mitte=fuss+basis*new Vector3(.10f,Mathf.Lerp(1.12f,.88f,schlag),.38f)*gross;griffL=-.20f;griffR=-.08f;z.rumpfVor=Mathf.Lerp(14,26,schlag);}
   else if(i>=KettenRegel.Imker&&tat==KettenTat.Ernten){werkzeug="wabenmesser";float zug=.5f-.5f*Mathf.Cos(zeit*1.6f);q=basis*Quaternion.Euler(120,0,0);mitte=fuss+basis*new Vector3(.04f,.93f-.06f*zug,.36f)*gross;griffL=-.25f;griffR=-.10f;z.rumpfVor=30+6*zug;}
   else if(tat==KettenTat.Ernten){werkzeug="sense";float zug=.5f-.5f*Mathf.Cos(zeit*2.1f);q=basis*Quaternion.Euler(0,Mathf.Lerp(48,-38,zug),0)*Quaternion.Euler(128,0,0)*Quaternion.Euler(0,-90,0);mitte=fuss+basis*new Vector3(Mathf.Lerp(.12f,-.06f,zug),.95f,.34f)*gross;griffL=-.42f;griffR=-.02f;z.rumpfDreh=Mathf.Lerp(20,-20,zug);z.rumpfVor=13;}
   else{werkzeug="kohlrechen";float zug=.5f-.5f*Mathf.Cos(zeit*2.4f);q=basis*Quaternion.Euler(112,0,0);mitte=fuss+basis*new Vector3(.06f,.98f,.46f-.20f*zug)*gross;griffL=-.42f;griffR=-.08f;z.rumpfVor=12+7*zug;}
   if(x.werkzeugName!=werkzeug){if(x.werkzeug!=null)Daten.Entferne(x.werkzeug.o);x.werkzeug=new Werkteil(kettenansicht.Netze,werkzeug,bau.ort);x.werkzeugName=werkzeug;x.werkzeug.Stufe(0);}
   var t=x.werkzeug.Ort;t.rotation=q;t.position=mitte-q*new Vector3(0,(griffL+griffR)*.5f,0);
   if(werkzeug=="scheitlast"){L=t.TransformPoint(new Vector3(-.22f,-.03f,0));R=t.TransformPoint(new Vector3(.22f,-.03f,0));}else{L=t.TransformPoint(new Vector3(0,griffL,0));R=t.TransformPoint(new Vector3(0,griffR,0));griff=t;}
  }
  x.werkzeug?.An(werkzeug!="");
  Berufsgesten.Haltung(rig,L,R,z,w,true,true);KettenGriffe[nr]=Mathf.Max(Berufsbild.Kontakt(rig,"_l",L,w),Berufsbild.Kontakt(rig,"_r",R,w));
  // Aus der Nähe schließen sich die Hände wirklich um Stiel, Holm und Kurbel. Die Scheitlast liegt auf offenen Händen.
  if(werkzeug!="scheitlast"&&Hammerkampf.GriffLohnt(rig)){var quer=basis*Vector3.right;Hammerkampf.Hinlehnen(rig,(L+R)*.5f,griff?w*.35f:w);
   // Reicht eine Hand nicht so weit, greift sie am Stiel näher zur anderen.
   if(griff)for(int n=0;n<16&&(L-R).magnitude>.17f;n++){float l=Hammerkampf.Fernhand(rig,0,L),r=Hammerkampf.Fernhand(rig,1,R);if(l<.005f&&r<.005f)break;if(r>=l)R=Vector3.MoveTowards(R,L,.02f);else L=Vector3.MoveTowards(L,R,.02f);}
   KettenGriffe[nr]=Mathf.Max(Hammerkampf.Fasse(rig,0,L,griff?griff.up:quer,w),Hammerkampf.Fasse(rig,1,R,griff?griff.up:-quer,w));}
  else{Berufsbild.Greife(rig,"_l",w,griff);Berufsbild.Greife(rig,"_r",w,griff);}
 }
 public readonly float[] KettenGriffe=new float[2*KettenRegel.Anzahl];
 // Handgriff des Lehrlings je Platz: Holz tragen, Rechen, Hammer, Rechen, Hammer, Rechen, Angel, Hammer, Rechen.
 static readonly int[] LehrTat={KettenTat.Aufschichten,KettenTat.Werken,KettenTat.Richten,KettenTat.Werken,KettenTat.Richten,KettenTat.Werken,KettenTat.Fischen,KettenTat.Richten,KettenTat.Werken}; // je Person, sonst überschreibt die zuletzt gestellte Figur den Wert
}
}
