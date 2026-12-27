using System;using System.Collections.Generic;using UnityEngine;
namespace Aschflut {public partial class Ablauf {
 sealed class NetzBauDarstellung{public bool stock;public GameObject zeichen;public string marke;public NetzhausDetail detail;public int ortsnummer;public GameObject objekt,sichtKoerper;public Light[] lichter;public GameObject ortsbild;public string rang;public bool wappen;public int art,winkel;public float boden;public Vector2 ort;}
 struct NetzBauKandidat{public bool stock;public string marke,key,rang;public bool wappen;public int id,art,winkel,ortsnummer;public float boden;public Vector2 ort;public float abstand;}
 readonly Dictionary<string,NetzBauDarstellung> netzBauten=new Dictionary<string,NetzBauDarstellung>();
 readonly List<NetzBauKandidat> netzBauKandidaten=new List<NetzBauKandidat>();readonly HashSet<string> netzBauSoll=new HashSet<string>();readonly List<string> netzBauFort=new List<string>();
 GameObject netzBauRoot;float netzBauZeit;bool netzBauNeu;
 void NetzBautenMarkieren(){netzBauNeu=true;}
 static int NetzBauArt(string bau){switch(bau){case "haus":case "heim":case "backhaus":case "gasthaus":case "wachhaus":case "heilhaus":case "imkerei":case "gerberei":return 0;case "brunnen":return 1;case "hof":return 2;case "werkstatt":return 3;case "markt":return 4;default:return -1;}}
 Hain netzBauHain;
 // Getrennter Aufruf je Bauplatz; auch die Aufnahmeprobe kann damit die Freistellung registrieren.
 bool NetzHausFreistellen(string key,int art,Vector2 ort,int winkel)=>hain!=null&&hain.HausFreistellen("netz:"+key,ort,winkel,NetzGebaeudeMass(art),art==0||art==2||art==3);
 bool NetzHausFreigeben(string key)=>hain!=null&&hain.HausFreigeben("netz:"+key);
 // Ein neu erzeugter Hain kennt die Grundrisse noch nicht.
 void NetzBautenFrei(){if(hain==netzBauHain)return;netzBauHain=hain;if(hain==null)return;foreach(var kv in netzBauten){NetzHausFreistellen(kv.Key,kv.Value.art,kv.Value.ort,kv.Value.winkel);if(!kv.Value.sichtKoerper&&kv.Value.objekt)kv.Value.sichtKoerper=NetzSichtBau(kv.Value.objekt,kv.Value.art);}}
 sealed class NetzRohbau:IDisposable{
  public GameObject root;public HausbauBild bau;public int platz;
  public void Dispose(){if(root)root.SetActive(false);bau?.Dispose();if(root)Daten.Entferne(root);root=null;bau=null;}
 }
 readonly Dictionary<int,NetzRohbau> netzRohbau=new Dictionary<int,NetzRohbau>();
 readonly List<int> bauende=new List<int>();
 bool NetzBauNah(NetzSiedlung o){
  var p=o?.baustelle;
  return p!=null&&NetzBauArt(p.bau)==0&&!(o.plaetze!=null&&Array.Exists(o.plaetze,q=>q!=null&&q.id==p.id))&&p.id>=0&&p.winkel>=0&&p.winkel<360&&p.winkel%90==0&&NetzKoordinate(p.x)&&NetzKoordinate(p.z)&&NetzKoordinate(p.boden)&&(fahrt.p.ort-new Vector2(p.x,p.z)).sqrMagnitude<68*68;
 }
 void NetzRohbauTick(){
  bauende.Clear();
  foreach(var eintrag in netzRohbau)if(!netzOrte.TryGetValue(eintrag.Key,out var ort)||!NetzBauNah(ort)||ort.baustelle.id!=eintrag.Value.platz)bauende.Add(eintrag.Key);
  foreach(var id in bauende){netzRohbau[id].Dispose();netzRohbau.Remove(id);}
  foreach(var o in netzOrte.Values)if(NetzBauNah(o)){
   var p=o.baustelle;
   if(!netzRohbau.TryGetValue(o.ort,out var stelle)){
    if(netzRohbau.Count>=8)continue;
    if(!netzBauRoot)netzBauRoot=Daten.Gruppe("Netzwelt · Gebäude");
    var go=Daten.Gruppe("Baustelle "+o.ort,netzBauRoot.transform);
    Vector2 ort=new Vector2(p.x,p.z);
    float min=p.boden,hoehe=p.boden;
    for(int k=-2;k<=2;k++)for(int j=-2;j<=2;j++){
      float h=fahrt.g.Hoehe(ort+new Vector2(1.10f*k,1.10f*j));min=Mathf.Min(h,min);hoehe=Mathf.Max(h+.05f,hoehe);
    }
    go.transform.SetPositionAndRotation(new Vector3(p.x,hoehe,-p.z),Quaternion.Euler(0,p.winkel,0));
    stelle=new NetzRohbau{root=go,platz=p.id,bau=new HausbauBild(go.transform,fahrt.Auslagenstoff())};
    stelle.bau.Untergrund(hoehe-min);netzRohbau.Add(o.ort,stelle);
   }
   // Steht jemand noch im Baufeld, bleibt Eddas fast fertiger Rohbau sichtbar.
   stelle.bau.Fortschritt(Mathf.Clamp(o.prozent,0,99));
  }
 }
 void NetzBautenLoeschen(){foreach(var roh in netzRohbau.Values)roh.Dispose();netzRohbau.Clear();bauende.Clear();hain?.HaeuserFreigeben("netz:");netzBauHain=null;foreach(var b in netzBauten.Values){NetzSichtWeg(b.sichtKoerper);if(b.objekt)Daten.Entferne(b.objekt);}netzBauten.Clear();if(netzBauRoot)Daten.Entferne(netzBauRoot);netzBauRoot=null;netzBauZeit=0;netzBauNeu=false;}
 static int[] Marktmengen(NetzMarktAngebot[] angeboten){
  int[] imRegal=new int[6];
  if(angeboten!=null)foreach(var a in angeboten){
   if(a==null||a.menge<=0)continue;
   int slot;
   switch(a.ware){case "holz":slot=0;break;case "stein":slot=1;break;case "korn":slot=2;break;
    case "erz":slot=3;break;case "trank":slot=4;break;case "fell":slot=5;break;default:continue;}
   imRegal[slot]+=Math.Min(a.menge,6-imRegal[slot]);
  }
  return imRegal;
 }
 static void Einraeumen(Marktkorb korb,int[] mengen){
  if(mengen==null||mengen.Length!=6)korb.Bestand(0,0,0,0,0,0);
  else korb.Bestand(mengen[0],mengen[1],mengen[2],mengen[3],mengen[4],mengen[5]);
 }
 static bool ArbeitAnEsse(NetzFigur[] figuren,Vector2 punkt){
  if(figuren!=null)foreach(var m in figuren)
   if(m!=null&&m.art=="bewohner"&&m.beruf=="schmied"&&m.aktion=="bau"&&
      (new Vector2(m.x,m.z)-punkt).sqrMagnitude<2.1f)return true;
  return false;
 }
 void NetzArbeitTick(float dt,NetzFigur[] figuren){
  foreach(var bau in netzBauten.Values)if(bau.detail&&bau.detail.esse!=null)
   bau.detail.esse.Tick(dt,ArbeitAnEsse(figuren,bau.ort)?1f:0f);
 }
 void NetzBautenTick(float dt){
  if(fahrt==null||siedlungsansicht==null)return;NetzBautenFrei();netzBauZeit-=Mathf.Max(0,dt);if(netzBauZeit>0&&!netzBauNeu)return;netzBauZeit=1;netzBauNeu=false;NetzRohbauTick();netzBauKandidaten.Clear();
  foreach(var o in netzOrte.Values){if(o==null||o.plaetze==null||(fahrt.p.ort-new Vector2(o.x,o.z)).sqrMagnitude>10000)continue;
   // Nur eine sichtbare Zunfttafel pro Ort. Sie wechselt zum ersten Werkhaus.
   int haus=int.MaxValue,werk=int.MaxValue;
   foreach(var p in o.plaetze){if(p==null||p.id<0)continue;if(p.bau=="haus")haus=Math.Min(haus,p.id);if(p.bau=="werkstatt")werk=Math.Min(werk,p.id);}
   int traeger=werk==int.MaxValue?haus:werk;
   foreach(var p in o.plaetze){if(p==null||p.id<0||!NetzKoordinate(p.x)||!NetzKoordinate(p.z))continue;int art=NetzBauArt(p.bau);if(art<0||p.winkel<0||p.winkel>=360||p.winkel%90!=0||!NetzKoordinate(p.boden))continue;var pos=new Vector2(p.x,p.z);float d=(pos-fahrt.p.ort).sqrMagnitude;if(d>10000)continue;netzBauKandidaten.Add(new NetzBauKandidat{stock=NetzZweistoeckig(p),marke=DorfMarke(p),key=o.ort+":"+p.id,id=p.id,wappen=p.id==traeger,ortsnummer=o.ort,art=art,winkel=p.winkel,boden=p.boden,ort=pos,abstand=d,rang=o.rang});}
  }
  netzBauKandidaten.Sort((a,b)=>{int n=a.abstand.CompareTo(b.abstand);return n!=0?n:string.CompareOrdinal(a.key,b.key);});netzBauSoll.Clear();int count=Mathf.Min(64,netzBauKandidaten.Count);for(int i=0;i<count;i++)netzBauSoll.Add(netzBauKandidaten[i].key);
  netzBauFort.Clear();foreach(var kv in netzBauten)if(!netzBauSoll.Contains(kv.Key))netzBauFort.Add(kv.Key);foreach(var key in netzBauFort){NetzSichtWeg(netzBauten[key].sichtKoerper);if(netzBauten[key].objekt)Daten.Entferne(netzBauten[key].objekt);netzBauten.Remove(key);NetzHausFreigeben(key);}
  for(int i=0;i<count;i++){var n=netzBauKandidaten[i];if(netzBauten.TryGetValue(n.key,out var alt)){if(alt.art==n.art&&alt.stock==n.stock&&alt.winkel==n.winkel&&Mathf.Abs(alt.boden-n.boden)<.001f&&(alt.ort-n.ort).sqrMagnitude<.0001f){if(alt.rang!=n.rang||alt.wappen!=n.wappen){alt.wappen=n.wappen;if(alt.ortsbild){alt.ortsbild.SetActive(false);Daten.Entferne(alt.ortsbild);}alt.rang=n.rang;alt.ortsbild=NetzOrtSchmuck(alt.objekt,n.art,n.ort,n.winkel,n.boden,n.rang,n.ortsnummer,n.wappen);}if(alt.marke!=n.marke){if(alt.zeichen){alt.zeichen.SetActive(false);Daten.Entferne(alt.zeichen);}alt.marke=n.marke;alt.zeichen=NetzDorfzeichen(alt.objekt,n.marke,n.ort,n.winkel,n.boden);}continue;}NetzSichtWeg(alt.sichtKoerper);if(alt.objekt)Daten.Entferne(alt.objekt);netzBauten.Remove(n.key);}if(!netzBauRoot)netzBauRoot=Daten.Gruppe("Netzwelt · Gebäude");var objekt=NetzGebaeude(n.art,n.ort,n.winkel,n.boden,netzBauRoot.transform,false,n.stock);objekt.name="Netzbau "+n.key;netzBauten[n.key]=new NetzBauDarstellung{stock=n.stock,objekt=objekt,marke=n.marke,zeichen=NetzDorfzeichen(objekt,n.marke,n.ort,n.winkel,n.boden),detail=objekt.GetComponent<NetzhausDetail>(),ortsnummer=n.ortsnummer,sichtKoerper=NetzSichtBau(objekt,n.art),ortsbild=NetzOrtSchmuck(objekt,n.art,n.ort,n.winkel,n.boden,n.rang,n.ortsnummer,n.wappen),wappen=n.wappen,rang=n.rang,lichter=objekt.GetComponentsInChildren<Light>(true),art=n.art,winkel=n.winkel,boden=n.boden,ort=n.ort};NetzHausFreistellen(n.key,n.art,n.ort,n.winkel);}
  foreach(var bau in netzBauten.Values)if(bau.detail&&bau.detail.korb!=null){
   netzOrte.TryGetValue(bau.ortsnummer,out var ort);
   Einraeumen(bau.detail.korb,ort?.auslage);
  }
  foreach(var bau in netzBauten.Values)if(bau.detail&&bau.detail.winde!=null){
    netzOrte.TryGetValue(bau.ortsnummer,out var ort);
    bau.detail.Hub(ort?.hub??0f);
  }
  NetzLichtBudget(count);
 }
 // Höchstens vier nahe Laternen beleuchten; die sichtbaren Laternen selbst bleiben bestehen.
 void NetzLichtBudget(int count){
  int aktiveLichter=0;for(int i=0;i<count;i++){var n=netzBauKandidaten[i];if(!netzBauten.TryGetValue(n.key,out var bau)||bau.lichter==null)continue;foreach(var licht in bau.lichter){if(!licht)continue;bool an=n.abstand<400&&aktiveLichter<4;licht.enabled=an;if(an)aktiveLichter++;}}
 }
}}
