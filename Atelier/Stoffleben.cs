using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Was ein Stoffteil schon erlebt hat: Ermüdung durch Treffer und Bewegung, Güte jedes Knotens und der
// Stand einer unterbrochenen Reparatur. Schäden treffen nur Außenteile; der Innenteil der Abdeckung
// ist kein Kleidungsstück, hat hier keinen Eintrag und kann weder reißen noch verrutschen.
public sealed partial class Pflege {
 public const int MaxKnoten=4;
 public enum Ziel{Nichts,Schulter,Arm,Aermel,Vorn,Hinten}
 // Nässe und Eis an der Stelle, 0..1. Gefrorener Stoff bricht, nasser reißt leichter und rutscht im Knoten.
 (float nass,float eis) Zustand(float y,int s,bool vorn){
   int x=vorn?(s==0?1:10):(s==0?4:7);int z=Clamp(RoundToInt(y/1.86f*Aschflut.Klima.Hoehe),0,Aschflut.Klima.Hoehe-1);
   var k=h.klima.teile[x+z*Aschflut.Klima.Breite];return(Clamp01(k.stoff.voll),Clamp01(k.eis));
 }
 // Welche sichtbare Lage an dieser Stelle zuoberst liegt; nur sie nimmt Schaden.
 public Ziel Getroffen(Vector3 d,float y,int s){
   var q=new Vector2(d.x,d.z).normalized;bool seitlich=Abs(q.x)>.62f,vorn=q.y>0;
   if(y>=1.36f)return seitlich&&h.lagen[3]&&!h.gewebe.bahnen[4-s].ab?Ziel.Arm:h.lagen[0]?Ziel.Schulter:Ziel.Nichts;
   if(y>=1.02f)return seitlich&&h.lagen[3]&&!h.gewebe.bahnen[4-s].ab?Ziel.Aermel:h.lagen[0]?Ziel.Schulter:Ziel.Nichts;
   if(vorn&&!seitlich)return h.lagen[1]&&!h.gewebe.bahnen[0].ab?Ziel.Vorn:Ziel.Nichts;
   return h.lagen[2]&&!h.gewebe.bahnen[2-s].ab?Ziel.Hinten:Ziel.Nichts;
 }
 // Ein Treffer ermüdet die getroffene Stelle; erst wenn die Fasern erschöpft sind, reißt genau dieses Teil.
 public bool Stofftreffer(Vector3 d,float y,int s,float kraft){
   var ziel=Getroffen(d,y,s);if(ziel==Ziel.Nichts||kraft<=0)return false;
   var (nass,eis)=Zustand(y,s,d.z>0);float last=Clamp01(kraft)*.55f*(1+.45f*nass)*(1+1.1f*eis);
   if(ziel==Ziel.Schulter||ziel==Ziel.Arm){
     var b=Auswahl(ziel==Ziel.Arm?Typ.Arm:Typ.Schulter,s);if(!b.Sichtbar||b.asche>0)return false;
     if(b.knoten)last*=1.45f-.45f*b.guete;
     b.mued=Min(1,b.mued+last);if(b.mued<1||b.offen&&!b.knoten)return false;
     // Ein Knoten ist die schwächste Stelle: er geht auf, statt dass das Band ein zweites Mal reißt.
     if(b.knoten){if(arbeitet(b))Abbruch();b.Aufgehen();b.mued=.35f;hinweis=b.name+" · Knoten aufgerissen";return true;}
     // Vorn getroffen reißt der Träger nah am Stoff, von hinten nah am Hals.
     if(!BandAb(b.typ,s,d.z>0?.66f:.32f))return false;
     b.mued=.35f;return true;
   }
   var bahn=h.gewebe.bahnen[ziel==Ziel.Vorn?0:ziel==Ziel.Aermel?4-s:2-s];
   bahn.mued=Min(1,bahn.mued+last);if(bahn.mued<1)return false;
   var q=new Vector2(d.x,d.z).normalized;
   if(!bahn.RissHier(Clamp(.5f+.32f*(ziel==Ziel.Vorn?q.x:Abs(q.x)-.5f),.12f,.88f),Clamp(((ziel==Ziel.Aermel?1.42f:1.02f)-y)/1.1f,.12f,.86f)))return false;
   bahn.mued=.45f;hinweis="Stoff gerissen";return true;
 }
 // Bewegung zehrt an offenen Rissen und an schlechten Knoten.
 internal void Ermuedung(float dt){
   if(dt<=0)return;float arbeit=Max(0,h.klima.aufwand-.22f);if(arbeit<=0)return;
   foreach(var b in baender){
     if(!b.Sichtbar||!b.knoten||arbeitet(b))continue;
     b.rutsch+=dt*arbeit*(1-b.guete)*(1+.6f*b.nass)*.022f;
     if(b.rutsch>=1){b.Aufgehen();hinweis=b.name+" · Knoten hat sich gelöst";}
   }
   foreach(var q in h.gewebe.bahnen){
     if(!q.aktiv||q.ab||q.spalte<0||q.kerben.Count>=6)continue;
     q.mued+=dt*arbeit*.0045f;if(q.mued<1)continue;
     q.mued=.3f;int k=q.kerben.Count;q.RissHier(Repeat((q.spalte+.5f)/q.nx+.23f*(k+1),1),Clamp(.35f+.17f*k,.2f,.85f));
   }
 }
 bool arbeitet(Borte b)=>angefasst==b&&Beschaeftigt;
 public sealed partial class Borte {
   // Ermüdung 0..1, Güte des letzten Knotens 0..1, wie weit er nachgegeben hat, Zeitstand einer
   // abgebrochenen Reparatur (Sekunden der Handlung), Zahl der Knoten und der Unterbrechungen.
   public float mued,guete,rutsch,fort;public int flicken,stoerung;
   void LebenNeu(){mued=guete=rutsch=fort=0;flicken=stoerung=0;}
   internal void Unterbrochen(float t){if(offen&&!knoten&&t>1.2f){fort=Min(4.1f,Max(fort,t));stoerung++;}}
   // Auch mitten im Binden gespeichert: der Zwischenstand gehört zum Band, nicht zur Handhaltung.
   internal float HalberStand=>arbeitet&&pf.job!=Typ.Ziehen&&!knoten&&pf.t>1.2f?Min(4.1f,Max(fort,pf.t)):fort;
   internal float Aufholen(float t)=>fort>0&&t>=.71f&&t<fort-.25f?2.6f:1;
   void Geknotet(){
     flicken++;
     float stoff=Lerp(.78f,1,Clamp01(Material.reibung/1.2f)),hand=Min(.12f,pf.erfolge*.01f);
     guete=Clamp((1-.34f*nass-.50f*eis-.22f*mued-.10f*(flicken-1)-.07f*Min(3,stoerung))*stoff+hand,.12f,1);
     rutsch=fort=0;stoerung=0;
   }
   internal void Aufgehen(){knoten=false;gestrafft=0;rutsch=0;init=false;Array.Clear(freiAktiv,0,N+1);Array.Clear(frischFrei,0,N+1);}
   // Jeder Knoten verbraucht Band: das Teil sitzt danach dauerhaft höher.
   internal float Kuerzung=>1+.32f*Max(0,flicken-1);
 }
}
}
