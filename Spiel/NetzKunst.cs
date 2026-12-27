using System;
using UnityEngine;
using static Aschflut.Druck;

namespace Aschflut {
public partial class Fahrt {
 Wirkbild netzFunken;
 public bool NetzWirkungAktiv=>netzFunken!=null&&netzFunken.Aktiv;
 static float NetzLos(int rolle)=>rolle==1?.34f:rolle==0?.18f:.13f;
 static float NetzZeit(Spielerin person,string pose,int rolle,float elapsed){
    return NetzZeit(person.rig,pose,rolle,elapsed);
 }
 static float NetzZeit(Skelett rig,string pose,int rolle,float elapsed){
    var marken=rig.Clip(pose).marks;
    if(marken==null||marken.Length==0)return elapsed;
    var m=marken[0];float los=NetzLos(rolle);
    if(elapsed<=los)return m.t+Mathf.Lerp(-.040f,m.start,elapsed/los);
    return m.t+Mathf.Lerp(m.start,m.end,(elapsed-los)/(rolle==1?.28f:.386f));
 }
 public void NetzWirkung(int id,int rolle,Vector2 von,Vector2 bis,int variante){
   if(g==null||p==null||(p.ort-von).sqrMagnitude>32*32||(von-bis).sqrMagnitude>14*14)return;
   if(netzFunken==null)netzFunken=new Wirkbild(null,NetzMaterial(false),NetzMaterial(true));
   if(netzBilder.TryGetValue(id,out var e)){
      e.zauberRolle=rolle;e.zauberArt=variante;e.zauberZiel=bis;e.zauberStart=Time.unscaledTime;
      e.aktionZeit=.0001f;e.vonServer=true;e.ausloesen=true;
   }
 }
 void NetzAbschuss(NetzBildEintrag e){
   if(!e.ausloesen||e.aktionZeit<NetzLos(e.zauberRolle))return;
   e.ausloesen=false;
   var von=e.ort;var bis=e.zauberZiel;int rolle=e.zauberRolle;
   Vector3 anfang=g.Szene(von)+Vector3.up*(rolle==2?1.32f:1.43f);
   Vector3 ziel=g.Szene(bis)+Vector3.up*1.12f;
   Vector3 nach=ziel-anfang;
   if(nach.sqrMagnitude>.8f)anfang+=nach.normalized*(rolle==0?.48f:.36f);
   if(e.spielfigur!=null&&e.spielfigur.zeichen!=null&&rolle!=2){
      Vector3 spitze=e.spielfigur.zeichen.punkt;
      if((spitze-anfang).sqrMagnitude<2.25f)anfang=spitze;
   }
   netzFunken?.Spielen(rolle,anfang,ziel,e.zauberArt);
 }
}

public partial class Ablauf {
 [Serializable] sealed class NetzKunstDaten {
  public float rest,deckung,x,z,ex,ez;
  public int von,ziel,rolle,variante,quelle;
 }
 float netzKunstBis,netzWachtBis;
 string NetzKunstName()=>EigeneNetzklasse.Kunst;
 string NetzKunstHilfe()=>EigeneNetzklasse.Kunsthilfe;
 bool NetzKunstMeldung(string typ,string json){
   if(typ!="kunststand"&&typ!="wirkung"&&typ!="unterbrochen")return false;
   var k=JsonUtility.FromJson<NetzKunstDaten>(json);
   if(k==null||weltprobeLeitung==null||!weltprobeLeitung.Bereit)return true;
   if(typ=="kunststand"){
     if(k.rest>=0&&k.rest<=15&&k.deckung>=0&&k.deckung<=5){netzKunstBis=Time.unscaledTime+k.rest;netzWachtBis=Time.unscaledTime+k.deckung;}
   }else if(typ=="unterbrochen"){
     if(k.quelle>0)for(int i=0;i<netzWarnungen.Length;i++)if(netzWarnungen[i]!=null&&netzWarnungen[i].quelle==k.quelle)netzWarnungen[i]=null;
   }else if(k.von>0&&k.ziel>0&&k.von!=k.ziel&&k.rolle>=0&&k.rolle<=2&&k.variante>=0&&k.variante<2&&
       NetzKoordinate(k.x)&&NetzKoordinate(k.z)&&NetzKoordinate(k.ex)&&NetzKoordinate(k.ez)){
     Netzraum.Verlege(ref k.x,ref k.z);Netzraum.Verlege(ref k.ex,ref k.ez);
     fahrt?.NetzWirkung(k.von,k.rolle,new Vector2(k.x,k.z),new Vector2(k.ex,k.ez),k.variante);
   }
   return true;
 }
 void NetzKunstLeiste(){
   float rest=netzKunstBis-Time.unscaledTime;
   string info=netzWachtBis>Time.unscaledTime?"Block":rest>0?Mathf.CeilToInt(rest)+" s":"Bereit";
   u.Grund(20,88,247,32,Dunkel,.84f);u.Grund(20,88,2,32,Gold,.8f);
   {string t=ZauberTaste(1);u.Wort(t,36,103,14,Gold);u.Wort(NetzKunstName(),36+Mathf.Max(24,t.Length*13),103,14,Elfen);}
   u.Wort(info,253,103,13,rest>0&&netzWachtBis<=Time.unscaledTime?Grau:Gold,0,2);
   if(rest>0){float dauer=EigeneNetzklasse.Pause;u.Grund(22,118,245*Mathf.Clamp01(1-rest/dauer),2,Gold,.7f);}
 }
 void NetzKunstEinsatz(){
   if(netzKunstBis>Time.unscaledTime){NetzToast(NetzKunstName()+" lädt noch.");return;}
   int ziel=netzZiel;
   if(ziel<=0){
     var n=NetzWahlAn(Schulter?new Vector2(u.w*.5f,u.h*.5f):u.Maus,64);
     ziel=n==null?0:n.id;
   }
   if(ziel<=0||!NetzAngriff(ziel,true)){NetzToast("Ein sichtbares Ziel in Reichweite wählen.");return;}
   netzZiel=ziel;
 }
 readonly Ratsbuch netzRatsbuch=new Ratsbuch();
 string[] netzVerlauf;
 int netzVerlaufOrt;
 void NetzRatsseite(float x,float y){
   var o=netzSiedlung??NetzNaechsterOrt();
   u.Wort("Ortschronik",x+30,y+119,19,Gold);
   if(o==null){u.Wort("In der Nähe ist noch kein Ort bekannt.",x+30,y+164,16,Text);return;}
   u.Wort(NetzText(o.name),x+188,y+119,19,Elfen);
   u.Wort("Beobachtungen seit der Anmeldung. Die jüngste Änderung steht oben.",x+30,y+151,14,Grau);
   if(netzVerlauf==null||netzVerlaufOrt!=o.ort){netzVerlauf=netzRatsbuch.Verlauf(o.ort);netzVerlaufOrt=o.ort;}
   int nr=0;
   for(int i=netzVerlauf.Length-1;i>=0&&nr<10;i--){
      float yy=y+198+nr*40;
      u.Grund(x+30,yy-18,886,36,nr==0?0x483a27:0x302a27,nr==0?.8f:(nr%2==1?.3f:.48f));
      u.Wort(i==0?"Basis":(i==netzVerlauf.Length-1?"Neu":"·"),x+44,yy,14,Gold);
      u.Wort(netzVerlauf[i],x+109,yy,15,Elfen,0,0,0,1,796);nr++;
   }
   u.Wort("F7 / Esc · schließen",x+30,y+627,13,Grau);
 }
}
}
