using System;
using UnityEngine;
namespace Aschflut {
// Save only material state. A hand pose, a constraint pointer, and the
// integrator's world-space history must never follow a change of actor.
[Serializable] public sealed class Nahtstand {
 [Serializable] public struct Band {
   public bool offen,knoten,wahl;
   public int riss,riss2;
   public float straff,warm,asche,brand;
   public Vector3 rest,zug;
   // Only the world-space points of a detached middle piece; valid solely for
   // the same figure, garment, field/atelier state and map that stored them.
   public int stand,figur,kleid,umgebung;
   public bool feld;
   public Vector3[] mitte;
   // Stoffleben: ältere Stände haben hier 0; ein alter Knoten gilt dann als ordentlich.
   public float mued,guete,rutsch,fort;public int flicken,stoerung;
   public Band(Pflege.Borte b){
     offen=b.offen;knoten=b.knoten;wahl=b.zierGewaehlt;
     riss=b.riss;riss2=b.riss2;straff=knoten?b.gestrafft:0;warm=b.waerme;asche=b.asche;brand=b.brennt;
     rest=b.Rest;zug=b.arbeitet?b.Rest:b.reaktion;
     figur=b.h.id;kleid=b.KleidKennung;umgebung=Pflege.Umgebung;feld=b.FeldKennung;
     stand=0;mitte=null;mued=b.mued;guete=b.guete;rutsch=b.rutsch;flicken=b.flicken;stoerung=b.stoerung;
     fort=b.HalberStand;
     if(b.MitteMerken(out var welt)){mitte=welt;stand=1;}
   }
   public void Anwenden(Pflege.Borte b){
     b.Neu();
     if(offen)b.Schneiden(riss/(float)(b.p.Length-1));
     if(offen&&riss2>0)b.Schneiden(riss2/(float)(b.p.Length-1));
     b.zierGewaehlt=wahl;b.knoten=knoten&&offen&&asche<=0;
     b.gestrafft=b.knoten?straff:0;b.waerme=warm;b.asche=asche;b.brennt=brand;
     b.Rest=rest;b.reaktion=zug;
     b.mued=mued;b.rutsch=rutsch;b.fort=offen&&!knoten?fort:0;b.stoerung=stoerung;b.flicken=b.knoten?Mathf.Max(1,flicken):flicken;b.guete=b.knoten&&guete<=0?.7f:guete;
     bool gesetzt=false;
     if(stand==1&&mitte!=null&&mitte.Length>0&&b.Zweifach&&!b.knoten&&b.asche<1&&b.Sichtbar&&
        figur==b.h.id&&kleid==b.KleidKennung&&feld==b.FeldKennung&&umgebung==Pflege.Umgebung)
       gesetzt=b.MitteSetzen(mitte);
     if(b.Zweifach&&!gesetzt)b.MitteVerloren();
   }
 }
 [Serializable] public struct Bahn {
   public int spalte,anfang,x,y;
   public float riss,entzuendet,verbrannt,senkung,mued;
   public bool ab;
   public Gewebe.Bahn.Rissort[] kerben;
   public Bahn(Gewebe.Bahn b){
     kerben=b.kerben.ToArray();spalte=b.spalte;anfang=b.anfang;x=b.feuerX;y=b.feuerY;ab=b.ab;
     mued=b.mued;senkung=b.senkung;riss=b.riss;entzuendet=b.entzuendet;verbrannt=b.verbrannt;
   }
   public void Anwenden(Gewebe.Bahn b){
     b.Neu();if(kerben!=null)b.kerben.AddRange(kerben);b.spalte=spalte;b.anfang=anfang;b.feuerX=x;b.feuerY=y;b.ab=ab;
     b.mued=mued;b.senkung=senkung;b.riss=riss;b.entzuendet=entzuendet;b.verbrannt=verbrannt;
     b.Hefte(true);b.Auffrischen();
   }
 }
 [Serializable] public struct Strick {
   public float[] weg;
   public float falte;
   public Strick(Gestrick.Bund b){weg=(float[])b.weg.Clone();falte=b.falten;}
   public void Anwenden(Gestrick.Bund b){
     b.Reset();if(weg==null||weg.Length!=b.weg.Length)return;
     Array.Copy(weg,b.weg,weg.Length);b.falten=falte;
     foreach(float d in weg)b.gleiten+=d/weg.Length;
   }
 }
 [Serializable] public sealed class Garnitur {
    public Band links,rechts,zierL,zierR;
    public Kerben.Stelle[] kerben;
    public float[] nass;
    public Brandstelle[] garn,riemen,zier;
    public void Merken(Spielerin h){
       var a=h.pflege.baender;
       kerben=h.kerben.Merken(true);
       garn=h.schaden.Merken(2,4);riemen=h.schaden.Merken(17,2);zier=h.schaden.Merken(21,2);
       links=new Band(a[2]);rechts=new Band(a[3]);zierL=new Band(a[6]);zierR=new Band(a[7]);
       if(nass==null)nass=new float[2*Klima.N];
       int n=0;foreach(var z in h.klima.teile){nass[n++]=z.futter.aussen;nass[n++]=z.futter.innen;}
    }
    public void Laden(Spielerin h){
       var a=h.pflege.baender;
       h.kerben.Laden(kerben,true);
       links.Anwenden(a[2]);rechts.Anwenden(a[3]);zierL.Anwenden(a[6]);zierR.Anwenden(a[7]);
       h.schaden.Laden(garn,2,4);h.schaden.Laden(riemen,17,2);h.schaden.Laden(zier,21,2);
       int n=0;
       foreach(var z in h.klima.teile){
         if(nass==null||nass.Length!=2*Klima.N)z.futter.Leeren();
         else {z.futter.aussen=nass[n++];z.futter.innen=nass[n++];}
       }
       h.klima.Aktualisiere();
    }
 }
 public Garnitur[] schnitte=new Garnitur[7];
 public Band[] baender;
 public Sitz.Stand[] sitz;
 public Bahn[] bahnen;
 public Strick[] buende;
 public float[] raster;
 public Wetter wetter;
 public Brandstelle[] brand;
 public Kerben.Stelle[] risse;
 public bool kragenAb;
 public bool reaktion=true;
 public float stress,rate,haar,aufwand,menge,tempo,weg;
 public bool warm,automatik;
 public int id=-1,schadensstufe;
 public void Wechsel(Spielerin h,int neu){
    if(neu==h.schnitt||neu<0||neu>=schnitte.Length)return;
    var p=h.pflege;
    if(p.Beschaeftigt&&p.angefasst!=null&&p.angefasst.innen)p.Abbruch();
    (schnitte[h.schnitt]??=new Garnitur()).Merken(h);
    h.schnitt=neu;
    (schnitte[neu]??=new Garnitur()).Laden(h);
    p.hinweis=null;h.Anziehen();p.Kontakt(0f);
 }
 public void Merken(Spielerin h){
    kragenAb=!h.kragen;risse=h.kerben.Merken(false);
    id=h.id;brand=h.schaden.Merken();reaktion=h.schaden.reaktion;
    var p=h.pflege;
    sitz=p.sitz.Lager;
    baender=Array.ConvertAll(p.baender,b=>new Band(b));
    bahnen=Array.ConvertAll(h.gewebe.bahnen,b=>new Bahn(b));
    buende=Array.ConvertAll(h.strick.seiten,b=>new Strick(b));
    (schnitte[h.schnitt]??=new Garnitur()).Merken(h);
    raster=new float[10*Klima.N];int n=0;
    var k=h.klima;
    foreach(var z in k.teile){
       raster[n++]=z.haut.aussen;raster[n++]=z.haut.innen;
       raster[n++]=z.futter.aussen;raster[n++]=z.futter.innen;
       raster[n++]=z.stoff.aussen;raster[n++]=z.stoff.innen;
       raster[n++]=z.eis;raster[n++]=z.waerme;raster[n++]=z.schweiss;raster[n++]=z.regen;
    }
    stress=k.last;rate=k.rate;haar=k.haar;menge=k.schweissMenge;aufwand=k.aufwand;
    wetter=JsonUtility.FromJson<Wetter>(JsonUtility.ToJson(h.wetter));tempo=h.klimaTempo;
    weg=p.zugweg;warm=p.warmreiben;automatik=p.automatik;schadensstufe=p.schadensstufe;
 }
 public void Laden(Spielerin h){
    if(h.id!=id||baender==null||baender.Length!=8||bahnen==null||bahnen.Length!=h.gewebe.bahnen.Length||buende==null||buende.Length!=2||raster==null||raster.Length!=10*Klima.N)return;
    var p=h.pflege;
    if(p.Beschaeftigt)p.Abbruch();
    if(schnitte==null||schnitte.Length!=7)schnitte=new Garnitur[7];
    h.kragen=!kragenAb;p.sitz.Lager=sitz;
    h.kerben.Laden(risse,false);h.kerben.Laden(schnitte[h.schnitt]?.kerben,true);
    for(int i=0;i<8;i++)baender[i].Anwenden(p.baender[i]);
    h.gewebe.Reset();
    for(int i=0;i<bahnen.Length;i++)bahnen[i].Anwenden(h.gewebe.bahnen[i]);
    for(int i=0;i<2;i++)buende[i].Anwenden(h.strick.seiten[i]);
    var k=h.klima;int n=0;
    foreach(var z in k.teile){
       z.haut.aussen=raster[n++];z.haut.innen=raster[n++];
       z.futter.aussen=raster[n++];z.futter.innen=raster[n++];
       z.stoff.aussen=raster[n++];z.stoff.innen=raster[n++];
       z.eis=raster[n++];z.waerme=raster[n++];z.schweiss=raster[n++];z.regen=raster[n++];
    }
    k.last=stress;k.rate=rate;k.haar=haar;k.schweissMenge=menge;k.aufwand=aufwand;
    k.Aktualisiere();
    if(wetter!=null)h.wetter=JsonUtility.FromJson<Wetter>(JsonUtility.ToJson(wetter));
    h.schaden.reaktion=reaktion;h.schaden.Laden(brand);
    h.klimaTempo=tempo;p.zugweg=weg;p.warmreiben=warm;p.automatik=automatik;p.schadensstufe=schadensstufe;
    h.Anziehen();p.Kontakt(0f);
 }
}
}
