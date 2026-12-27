using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
namespace Aschflut {
// D17 · Bodendetails am Waldrand. Die Kleingruppen sitzen an vorhandenen
// Wiesenwurzeln, werden einmal beim Aufbau aus lokalen Standortmerkmalen
// (Wegsaum, Mulde, Hang, Uebergang) gewaehlt und danach nur noch als feste
// Listen gezeichnet. Keine Kollision, keine Einzelzeichnungen, keine Suche
// pro Bild ausserhalb des kleinen Nahbereichsrasters.
sealed class Waldrand:IDisposable {
 public const int MaxGruppen=2048,TeileJeGruppe=4,EckenJeTeil=24,ZellenGrenze=32;
 const int EckenJeGruppe=EckenJeTeil*TeileJeGruppe;
 const float SichtWeite=13f,SichtBand=3f,RasterGroesse=8f;
 const int BodenWeg=0,BodenStreu=1,BodenMulde=2,BodenLicht=3;
 [Serializable] sealed class Wegang {
    public Gebiet.Ort[] zones;
    public Gebiet.Weg[] roads;
 }
 struct Kandidat {
    public uint rang;
    public Vector4 ort,saat;
 }
 readonly GraphicsBuffer gruppenPuffer,auswahl;
 readonly Material stoff;
 readonly int[] raster=new int[MaxGruppen];
 readonly Bounds[] huellen;
 readonly Dictionary<long,List<int>> gitter=new Dictionary<long,List<int>>();
 readonly int anzahl;
 public int Gruppen=>anzahl;
 public int Sichtbar{get;private set;}
 public int Obergrenze=>MaxGruppen*EckenJeGruppe;
 static uint Streu(uint p){
    unchecked{
       p^=p>>16;p*=0x7feb352du;p^=p>>15;p*=0x846ca68bu;p^=p>>16;
       return p;
    }
 }
 static uint Hasch(uint h,int salz){
    unchecked{return Streu(h+(uint)salz*0x9E3779B9u);}
 }
 static float Zufall(uint h)=>(Streu(h)&0xFFFFFFu)/16777216f;
 static uint WurzelSaat(int kachel,int platz,float x,float z){
    unchecked{
       uint h=(uint)kachel*73856093u^(uint)platz*19349663u;
       h^=(uint)RoundToInt(x*64f)*83492791u^(uint)RoundToInt(z*64f)*2654435761u;
       return Streu(h);
    }
 }
 static long Zelle(int x,int z)=>((long)x<<32)|(long)(uint)z;
 public Waldrand(Shader shader,float[] rohdaten,int kacheln){
    Gebiet.Ort[] orte=null;Gebiet.Weg[] wege=null;
    try{
       string pfad=Daten.Pfad("Weg2.json");
       if(File.Exists(pfad)){
          var w=JsonUtility.FromJson<Wegang>(File.ReadAllText(pfad));
          if(w!=null&&w.zones!=null&&w.zones.Length>0&&w.roads!=null){
             orte=w.zones;wege=w.roads;
             for(int i=0;i<wege.Length;i++)wege[i].Aufbau(orte);
          }
       }
    }catch(Exception){orte=null;wege=null;}
    Hang hang=null;
    try{hang=new Hang();}catch(Exception){hang=null;}
    // Jede Rasterzelle behaelt nur ihre besten Kandidaten. So bleibt die
    // Dichte oertlich verankert, statt die ganze Karte auf wenige Gruppen
    // auszuduennen; die Gesamtzahl ist durch Zellen mal ZellenGrenze begrenzt.
    var zellen=new Dictionary<long,List<Kandidat>>();
    for(int t=0;t<kacheln;t++){
       int begin=t*32*8;float summe=0f;int gueltig=0;
       for(int r=0;r<32;r++){
          int o=begin+r*8;
          if(rohdaten[o+3]<=0f)break;
          summe+=rohdaten[o+1];gueltig++;
       }
       float mittel=gueltig>0?summe/gueltig:0f;
       for(int r=0;r<32;r++){
          int o=begin+r*8;float hoch=rohdaten[o+3];
          if(hoch<=0f)break;
          float x=rohdaten[o],y=rohdaten[o+1],z=rohdaten[o+2];
          var m=new Vector2(x,-z);
          // Der sichtbare Wegrad ist schmaler als der begehbare Korridor:
          // Weg.Breite liefert r minus Mittelabstand, der Wiesenbau trennt
          // den ausgetretenen Streifen bei 1.18 m (bzw. 1.55 m bei breiten
          // Wegen) ab. Daraus folgt der lokale Saumabstand ohne Kartentrick.
          float trail=999f;
          if(wege!=null)for(int i=0;i<wege.Length;i++){
             float tr=wege[i].r-wege[i].Breite(m)-(wege[i].r>6f?1.55f:1.18f);
             if(tr<trail)trail=tr;
          }
          float dichte;
          if(wege==null){dichte=.44f;}
          else if(trail<0f){
             float tiefe=Clamp01(-trail/1.35f);
             dichte=1f-tiefe;dichte*=dichte;
          }else{
             float saum=Exp(-(trail*trail)/(2.4f*2.4f));
             dichte=.34f+.66f*saum;
          }
          float uebergang=0f;
          if(orte!=null)for(int i=0;i<orte.Length;i++){
             float zd=Abs(orte[i].Rand(m));
             float zf=Exp(-(zd*zd)/(1.8f*1.8f));
             if(zf>uebergang)uebergang=zf;
          }
          if(trail>=0f&&uebergang>0f)dichte=Min(1f,dichte+.18f*uebergang);
          uint saat=WurzelSaat(t,r,x,z);
          if(Zufall(Hasch(saat,1))>=.60f*dichte)continue;
          float gx=0f,gz=0f,mulde=mittel-y,h0=y+.017f;
          if(hang!=null){
             h0=hang.Hoehe(m);
             gx=(hang.Hoehe(m+new Vector2(.4f,0f))-hang.Hoehe(m-new Vector2(.4f,0f)))*1.25f;
             float gzM=(hang.Hoehe(m+new Vector2(0f,.4f))-hang.Hoehe(m-new Vector2(0f,.4f)))*1.25f;
             gz=-gzM;
             float umgebung=(hang.Hoehe(m+new Vector2(.55f,0f))+hang.Hoehe(m-new Vector2(.55f,0f))
                +hang.Hoehe(m+new Vector2(0f,.55f))+hang.Hoehe(m-new Vector2(0f,.55f)))*.25f;
             mulde=umgebung-h0;
          }
          int typ;
          if(trail<.95f)typ=BodenWeg;
          else if(mulde>.03f)typ=BodenMulde;
          else if(mulde<-.02f||Abs(gx)+Abs(gz)>.24f)typ=BodenLicht;
          else typ=BodenStreu;
          float r2=Zufall(Hasch(saat,2));
          int teile;
          if(r2<.14f)teile=1;
          else{
             float u=(r2-.14f)/.86f;
             teile=2+(int)Min(2f,u*3f);
          }
          float seed=Zufall(Hasch(saat,3));
          // Wiese legt ihre Wurzeln 17 mm in den Boden. Die Details stehen
          // auf der tatsaechlichen Geländehöhe, damit Blaetter, Zweige und
          // Steinchen nicht unter der Grasnarbe verschwinden.
          var k=new Kandidat{rang=Hasch(saat,4),
             ort=new Vector4(x,h0,z,typ),
             saat=new Vector4(seed,Clamp(gx,-1.5f,1.5f),Clamp(gz,-1.5f,1.5f),teile)};
          long zk=Zelle(FloorToInt(x/RasterGroesse),FloorToInt(z/RasterGroesse));
          if(!zellen.TryGetValue(zk,out var liste)){liste=new List<Kandidat>(ZellenGrenze);zellen.Add(zk,liste);}
          if(liste.Count<ZellenGrenze){liste.Add(k);continue;}
          int min=0;
          for(int q=1;q<liste.Count;q++)if(liste[q].rang<liste[min].rang)min=q;
          if(k.rang>liste[min].rang)liste[min]=k;
       }
    }
    var schluessel=new List<long>(zellen.Keys);schluessel.Sort();
    int gesamt=0;foreach(long s in schluessel)gesamt+=zellen[s].Count;
    var daten=new Vector4[Max(1,gesamt*2)];
    huellen=new Bounds[gesamt];
    int[] typZahl=new int[4];
    int index=0;
    for(int s=0;s<schluessel.Count;s++){
       long sch=schluessel[s];var liste=zellen[sch];var indizes=new List<int>(liste.Count);
       for(int q=0;q<liste.Count;q++){
          var k=liste[q];int i=index++;
          daten[i*2]=k.ort;daten[i*2+1]=k.saat;
          float stufe=Abs(k.saat.y)+Abs(k.saat.z);
          float unten=k.ort.y-.47f*stufe-.04f,oben=k.ort.y+.47f*stufe+.22f;
          huellen[i]=new Bounds(new Vector3(k.ort.x,(unten+oben)*.5f,k.ort.z),new Vector3(1.36f,oben-unten,1.36f));
          indizes.Add(i);
          int ti=(int)k.ort.w;if(ti>=0&&ti<4)typZahl[ti]++;
       }
       gitter.Add(sch,indizes);
    }
    anzahl=index;
    gruppenPuffer=new GraphicsBuffer(GraphicsBuffer.Target.Structured,Max(1,anzahl*2),16);
    gruppenPuffer.SetData(daten);
    auswahl=new GraphicsBuffer(GraphicsBuffer.Target.Structured,MaxGruppen,sizeof(int));
    stoff=new Material(shader){name="Waldrand"};
    stoff.SetInt("_DetailModus",1);
    stoff.SetBuffer("_WaldrandGruppen",gruppenPuffer);
    stoff.SetBuffer("_WaldrandFelder",auswahl);
    stoff.SetFloat("_WaldrandWeite",SichtWeite);
    stoff.SetFloat("_WaldrandBand",SichtBand);
    Ablauf.Log($"Waldrand · {anzahl} Kleingruppen in {gitter.Count} Zellen · Wegsaum {typZahl[BodenWeg]} Streu {typZahl[BodenStreu]} Mulde {typZahl[BodenMulde]} Licht {typZahl[BodenLicht]} · Grenze {MaxGruppen}×{EckenJeGruppe} · Zelle {ZellenGrenze}");
 }
 public int Sicht(Camera cam,Plane[] ebenen,Vector3 auge){
    Sichtbar=0;
    if(anzahl<1)return 0;
    float reich2=SichtWeite*SichtWeite;
    int x0=FloorToInt((auge.x-SichtWeite)/RasterGroesse),x1=FloorToInt((auge.x+SichtWeite)/RasterGroesse);
    int z0=FloorToInt((auge.z-SichtWeite)/RasterGroesse),z1=FloorToInt((auge.z+SichtWeite)/RasterGroesse);
    for(int cz=z0;cz<=z1&&Sichtbar<MaxGruppen;cz++)for(int cx=x0;cx<=x1&&Sichtbar<MaxGruppen;cx++){
       if(!gitter.TryGetValue(Zelle(cx,cz),out var liste))continue;
       for(int k=0;k<liste.Count&&Sichtbar<MaxGruppen;k++){
          int i=liste[k];Bounds h=huellen[i];
          if(h.SqrDistance(auge)>reich2)continue;
          if(!GeometryUtility.TestPlanesAABB(ebenen,h))continue;
          raster[Sichtbar++]=i;
       }
    }
    if(Sichtbar<1||!Messstufen.An("waldrand"))return 0;
    auswahl.SetData(raster,0,0,Sichtbar);
    var rp=new RenderParams(stoff){camera=cam,layer=27,
       worldBounds=new Bounds(auge,Vector3.one*2f*(SichtWeite+2f)),
       shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true,
       lightProbeUsage=LightProbeUsage.Off,reflectionProbeUsage=ReflectionProbeUsage.Off};
    Graphics.RenderPrimitives(rp,MeshTopology.Triangles,EckenJeGruppe,Sichtbar);
    return 1;
 }
 public void Dispose(){
    auswahl.Dispose();gruppenPuffer.Dispose();Daten.Entferne(stoff);
 }
}
}
