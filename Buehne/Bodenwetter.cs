using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Feld=Aschflut.BodenwetterFeld;
using Tritte=Aschflut.BodenwetterSpuren;

namespace Aschflut {
// Scoped to the currently loaded Glockenbruch. Terrain simulation and
// sparse track history survive camera cuts, independently of particle rain.
public sealed class Bodenwetter : IDisposable {
 static readonly int Raster=Shader.PropertyToID("_BruchBodenKarte"),
    Map=Shader.PropertyToID("_BruchBodenFeld"),Lauf=Shader.PropertyToID("_BruchBodenLauf"),
    Fenster=Shader.PropertyToID("_BruchBodenSpur"),Muster=Shader.PropertyToID("_BruchBodenAbdruck"),DachSchnee=Shader.PropertyToID("_BruchDachSchnee"),Wall=Shader.PropertyToID("_BruchBodenWall");
 readonly Gebiet gebiet;
 readonly Feld feld;
 readonly Tritte spuren;
 readonly Texture2D wetter,abdruck;
 Vector2 fokus;
 Regenlauf lauf;
 bool aus,inLuft,laufNeu;
 static Bodenwetter szene;
 internal Vector4 Strom(Vector3 welt){
    if(aus)return default;
    int k=Feld.Index(welt.x,welt.z);
    return k<0?default:feld.Strom(k);
 }
 internal static Vector4 AbflussAmOrt(Vector3 welt)=>szene?.Strom(welt)??Vector4.zero;
 // Strongest runoff regions inside the drawn range and the camera view (QA).
 internal int BachZellen=>lauf?.Bach??0;
 internal int SeeZellen=>lauf?.See??0;
 internal int FallZellen=>lauf?.Fall??0;
 internal Vector3 BachOrt=>lauf?.BachOrt??Vector3.zero;
 internal Vector3 SeeOrt=>lauf?.SeeOrt??Vector3.zero;
 internal Vector3 FallOrt=>lauf?.FallOrt??Vector3.zero;
 public float Schneedecke=>feld?.Schneedecke??0;
 public float Feuchte=>feld?.Feuchte??0;
 public float Wasser=>feld?.Wasser??0;
 public float Spurtiefe=>spuren?.MaxDruck??0;
 public int Abdruecke=>spuren?.Anzahl??0;
 public int HeldKontakte=>spuren?.HeldKontakte??0;
 public int[] Faehrten=>spuren?.Faehrten??Array.Empty<int>();
 public Vector3 PfuetzenOrt=>feld?.Pfuetze??Vector3.zero;
 public Vector3 SchneeOrt=>feld?.Schneeort??Vector3.zero;
 public Vector3 LetzteSpur=>Abdruecke==0?Vector3.zero:gebiet.Szene(new Vector2(spuren.Letzte.x,-spuren.Letzte.y));
 public double EintragLiter=>feld?.Eintrag??0;
 public double VerlustLiter=>feld?.Abtrag??0;
 public double VorratLiter=>feld?.Vorrat??0;
 public Bodenwetter(Fahrt f,Topografie auflage,Raum welt){
    if(f?.g==null||!f.g.Bruch){aus=true;return;}
    gebiet=f.g;
    feld=new Feld((x,z)=>gebiet.Hoehe(new Vector2(x,-z)),auflage==null?null:auflage.Oben);
    spuren=new Tritte(feld);
    var feuer=welt?.satz?.fires;
    if(feuer!=null)foreach(var e in feuer){
       if(e.size<.21f||e.c!=null&&e.c.Length>=3&&e.c[2]>e.c[0])continue;
       feld.Waerme(e.Ort,Clamp(e.size*1.48f,.23f,1.5f),1,true);
    }
    wetter=new Texture2D(Feld.N,2*Feld.N,TextureFormat.RGBA32,false,true){
       name="Glockenbruch · Niederschlagskarte",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
    abdruck=new Texture2D(Tritte.Seite,Tritte.Seite,TextureFormat.R8,false,true){
       name="Glockenbruch · Fährten",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
    szene=this;
    fokus=new Vector2(f.p.ort.x,-f.p.ort.y);
    Karte();
    Shader.SetGlobalTexture(Map,wetter);Shader.SetGlobalTexture(Muster,abdruck);
    Shader.SetGlobalVector(Raster,new Vector4(Feld.X-Feld.D*.5f,Feld.Z-Feld.D*.5f,1/(Feld.N*Feld.D),1));
    Shader.SetGlobalVector(Lauf,Vector4.zero);Shader.SetGlobalVector(Fenster,Vector4.zero);
 }
 void Karte(){
    wetter.SetPixelData(feld.Karte,0);wetter.Apply(false,false);
 }
 void Zeichnen(bool neu=false){
    if(spuren.Anzahl==0){Shader.SetGlobalVector(Fenster,Vector4.zero);return;}
    if(!spuren.Fenster(fokus,neu))return;
    abdruck.SetPixelData(spuren.Bild,0);abdruck.Apply(false,false);
    var v=spuren.Mitte;
    Shader.SetGlobalVector(Fenster,new Vector4(v.x,v.y,Tritte.Raster/(float)Tritte.Seite,1f/Tritte.Seite));Shader.SetGlobalVector(Wall,new Vector4(2.4f,0,0,0));
 }
 public void Tick(Fahrt f,Camera cam,float dt,float regen,float schnee,float temperatur,float wind,float sonne){
    if(aus||szene!=this||!(dt>0)||!float.IsFinite(dt)||f?.g!=gebiet)return;
    var w=new Feld.Wetter(regen,schnee,temperatur,wind,sonne);
    bool schritt=feld.Tick(dt,w);
    if(schritt)Karte();
    Shader.SetGlobalFloat(DachSchnee,feld.Schneedecke);
    if(cam!=null){
       lauf??=new Regenlauf(feld,(x,z)=>gebiet.Hoehe(new Vector2(x,-z)));
       lauf.Aktualisieren(cam,dt,schritt||laufNeu);
       laufNeu=false;
    }
    spuren.Altern(dt,w);
    var p=f.p;
    var punkt=new Vector2(p.ort.x,-p.ort.y);
    if(p.hp>0){
       bool eisen=(f.s.Getragen(2)?.schmuck??0)>0;
       spuren.Spur(0,punkt,dt,eisen?5:0,1,p.winkel,p.schritt,p.langsam,p.schub>0||inLuft);
    }
    foreach(var m in f.k.gegner){
       if(m.hp<=0||m.tot>0)continue;
       int tier=m.k>=9?m.k-9:m.k/3;
       float skala=Max(.1f,m.hoch/(tier==0?2.7f:tier==1?3f:4.8f));
       int muster=Max(0,m.combo-1)%5;
       bool flug=m.k==10&&muster==2&&m.ritt>0;
       bool aufbaeumen=m.k==11&&muster==1&&m.gesang>0;
       spuren.Wild(m.id,new Vector2(m.ort.x,-m.ort.y),dt,tier,skala,m.winkel,m.spur,
                   m.tempo,m.bewegt||m.ritt>0,flug,aufbaeumen);
    }
    fokus=punkt;
    if(cam!=null){
       var v=cam.transform.forward;
       fokus+=new Vector2(v.x,v.z)*1.39f;
    }
    Zeichnen();
    Shader.SetGlobalVector(Lauf,new Vector4(feld.Phase,w.regen,spuren.Zeit,w.wind));
 }
 // Fährte eines großen Tiers, das den Weg schon gegangen ist (Kartenpunkte, ältester zuerst). Sie verwittert wie jede andere.
 public void Wildspur(int id,int tier,float hoch,List<Vector2> weg){
    if(aus||weg==null||weg.Count<2)return;
    float skala=Max(.1f,hoch/(tier==0?2.7f:tier==1?3f:4.8f)),lauf=0;const float dt=.05f,tempo=2;
    for(int i=0;i+1<weg.Count;i++){
       var v=weg[i+1]-weg[i];float l=v.magnitude,w=Fahrt.Winkel(v);int n=Max(1,CeilToInt(l/(tempo*dt)));
       for(int j=0;j<n;j++){var q=weg[i]+v*(j/(float)n);lauf+=dt;spuren.Wild(id+500000,new Vector2(q.x,-q.y),dt,tier,skala,w,lauf,tempo,true,false,false);}
    }
 }
 // Input positions here and in Waerme/Probe are Unity world coordinates.
 public void Spur(int id,Vector3 welt,float dt,int art,float skala){
    if(aus||!(dt>0)||art<0||art>4)return;
    spuren.Spur(id,new Vector2(welt.x,welt.z),dt,art,skala);
 }
 public void Waerme(Vector3 ort,float leistung,float dt){
    if(!aus)feld.Waerme(ort,leistung,dt);
 }
 // While the heroine is airborne no print is made. The landing places the
 // usual single heavy contact. Fed each frame from the jump state.
 public void Sprung(bool luft){inLuft=luft;}
 // Wet-ground contact for fires and other consumers (Unity world position):
 // x snow, y soil moisture, z standing water, w frozen film, all 0..1.
 public Vector4 Nasse(Vector3 welt)=>aus?Vector4.zero:feld.Probe(welt.x,welt.z);
 public Vector4 Probe(Vector3 welt){
    if(aus)return Vector4.zero;
    var v=feld.Probe(welt.x,welt.z);
    v.w=spuren.Probe(new Vector2(welt.x,welt.z));
    return v;
 }
 public string Speichern()=>aus?string.Empty:BodenwetterSpeicher.Schreiben(feld,spuren);
 public void Laden(string zustand){
    if(aus||szene!=this||!BodenwetterSpeicher.Lesen(zustand,feld,spuren))return;
    Karte();Zeichnen(true);laufNeu=true;
    Shader.SetGlobalFloat(DachSchnee,feld.Schneedecke);
    Shader.SetGlobalVector(Lauf,new Vector4(0,0,spuren.Zeit,0));
 }
 public void Dispose(){
    if(aus)return;
    aus=true;feld.Abschliessen();
    lauf?.Dispose();lauf=null;
    if(szene==this){
       szene=null;
       Shader.SetGlobalVector(Raster,Vector4.zero);Shader.SetGlobalVector(Fenster,Vector4.zero);
       Shader.SetGlobalVector(Lauf,Vector4.zero);Shader.SetGlobalFloat(DachSchnee,0);
       Shader.SetGlobalTexture(Map,null);Shader.SetGlobalTexture(Muster,null);
    }
    Daten.Entferne(wetter);Daten.Entferne(abdruck);
 }
}
}
