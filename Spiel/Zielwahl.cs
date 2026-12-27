using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Bedrohung und Zielwahl der Gegner (Z62.1). Platz 0 ist die Spielfigur, 1 bis 4 sind die Gefährten.
// Ohne Gefährten bleibt das Ziel immer die Spielfigur; dann ändert diese Datei nichts am bisherigen Kampf.
// (Der Name "Bedrohung" ist in Beutearten.cs schon für die Gegnerstufe vergeben, deshalb hier "Hass".)
[Serializable] public sealed class Leid {public int art,von;public float rest,takt,kraft;}
public partial class Fahrt {
 public const int Gruppenplaetze=5;
 public const float ZwangDauer=4,ZwangVorsprung=1.1f,WechselNah=1.1f,WechselFern=1.3f,TankHass=4,HeilHass=.5f;
 public static readonly string[] LeidName={"Glutmal","Schlammgift","Bannfluch"};
 public static readonly int[] LeidFarbe={0xff8a3c,0x9ccf52,0xc88cff};
 public bool GruppeDa=>!probe&&s.gruppe!=null&&s.gruppe.Count>0;
 public Gefaehrte Mitglied(int wer){
  if(wer<=0||s.gruppe==null)return null;foreach(var c in s.gruppe)if(c.platz==wer)return c;return null;
 }
 public bool Lebt(int wer)=>wer==0?p.hp>0:Mitglied(wer)?.hp>0;
 public Vector2 Ortvon(int wer)=>wer==0?p.ort:Mitglied(wer)?.ort??p.ort;
 public string Namevon(int wer)=>wer==0?FigurenName:Mitglied(wer)?.name??"";
 public float Lebenvon(int wer){if(wer==0)return p.hp/fx.hp;var c=Mitglied(wer);return c==null?0:c.hp/c.max;}
 Vector2 Zort(Wache m)=>m.opfer==0?Werk.Opferort(this,m):Ortvon(m.opfer);
 public float Hass(Wache m,int wer)=>m.hass==null?0:m.hass[wer];
 void HassDazu(Wache m,int wer,float menge){
  if(!GruppeDa||m.hp<=0||menge<=0)return;
  if(m.hass==null)m.hass=new float[Gruppenplaetze];
  m.hass[wer]+=menge*(RolleVon(wer)==Rolle.Tank?TankHass:1);
 }
 // Wirksame Heilung und Schutz verteilen sich auf alle Gegner, die gerade kämpfen.
 void HeilHassDazu(int wer,float menge){
  if(!GruppeDa||menge<=0)return;int n=0;foreach(var m in k.gegner)if(m.hp>0&&m.alarm>0)n++;
  if(n>0)foreach(var m in k.gegner)if(m.hp>0&&m.alarm>0&&Vector2.Distance(m.ort,Ortvon(wer))<30)HassDazu(m,wer,menge*HeilHass/n);
 }
 void ZielWaehlen(Wache m,float dt){
  m.zwangzeit=Max(0,m.zwangzeit-dt);m.leidpause=Max(0,m.leidpause-dt);SchwaecheTick(m,dt);
  if(m.fessel>0){m.fessel=Max(0,m.fessel-dt);if(m.fessel>0)m.starr=Max(m.starr,.1f);}
  if(!GruppeDa){m.opfer=0;m.hass=null;return;}
  if(m.alarm<=0){m.hass=null;m.zwangzeit=0;m.opfer=0;return;}
  if(m.hass==null){m.hass=new float[Gruppenplaetze];m.hass[0]=1;}
  for(int i=0;i<Gruppenplaetze;i++)if(!Lebt(i))m.hass[i]=0;
  if(m.zwangzeit>0&&!Lebt(m.zwang))m.zwangzeit=0; // Fällt der Rufende, ist sein Ruf vorbei, auch wenn ihm gleich jemand aufhilft.
  // Solange der Ruf wirkt, behält der Rufende einen Vorsprung. Sonst überholt ihn jemand in dieser Zeit, und der Gegner dreht sich am Ende sofort um.
  if(m.zwangzeit>0){
   float andere=0;for(int i=0;i<Gruppenplaetze;i++)if(i!=m.zwang)andere=Max(andere,m.hass[i]);
   m.hass[m.zwang]=Max(m.hass[m.zwang],andere*ZwangVorsprung);m.opfer=m.zwang;return;
  }
  int best=-1;for(int i=0;i<Gruppenplaetze;i++)if(Lebt(i)&&(best<0||m.hass[i]>m.hass[best]))best=i;
  if(best<0){m.opfer=0;return;}
  if(best==m.opfer||!Lebt(m.opfer)){m.opfer=best;return;}
  // Ein neues Ziel muss deutlich mehr Bedrohung haben, aus der Ferne noch mehr.
  // Während eines angesagten Angriffs bleibt das Ziel stehen, damit die Warnfläche gilt.
  if(m.gesang<=0&&m.ritt<=0&&m.hass[best]>m.hass[m.opfer]*(Vector2.Distance(Ortvon(best),m.ort)<m.r+3?WechselNah:WechselFern))m.opfer=best;
 }
 // Herausforderung: zieht genau diesen Gegner. Ein ahnungsloser Gegner kommt allein, er ruft den Verband nicht.
 void Herausfordern(Wache m,int wer){
  bool gelockt=m.alarm<=0;
  m.rufzeit=0;m.verdacht=0;m.alarm=5.8f;m.kennt=true;m.reizort=Ortvon(wer);
  if(gelockt)m.angeschlagen=true; // Sonst alarmiert der erste schwere Treffer den Verband doch noch.
  if(GruppeDa){
   if(m.hass==null)m.hass=new float[Gruppenplaetze];float hoch=0;foreach(float h in m.hass)hoch=Max(hoch,h);
   m.hass[wer]=Max(m.hass[wer],hoch*1.05f+1);m.zwang=wer;m.zwangzeit=ZwangDauer;m.opfer=wer;
  }
  Anstoss("herausgefordert",m.ort,0xffc46a,m.id,r:m.r+.8f,ziel:Ortvon(wer),hoehe:m.hoch+.5f);
 }
 // ---- Schaden und Heilung an einem Gruppenplatz ----
 void LeidenAn(int wer,float kraft,Wache m,string grund=null,Vector2? kontakt=null,float z=0){
  if(wer==0){Leiden(kraft,m,grund,kontakt,z);return;}
  var c=Mitglied(wer);if(c==null||c.hp<=0||k.finale>0||c.hueter>0)return;
  float schaden=kraft*(.9f+.2f*c.Los())*GefaehrtenSchutz(c)*LeidensFaktor(wer,m);
  schaden=Round(Teilen(wer,schaden));
  if(c.schild>0){float b=Min(schaden,c.schild);c.schild-=b;schaden-=b;}
  c.hp=Max(0,c.hp-schaden);c.schmerz=1;Bericht.erlitten[wer]+=schaden;c.hueter=.081f;c.liegt=0;
  Anstoss("zahl",c.ort,schaden>0?0xff9a80:0x84e3fd,text:schaden>0?"−"+RoundToInt(schaden):"Block",hoehe:2.43f);
  LeidGeben(wer,m,grund);
  if(c.hp<=0)GefaehrteFaellt(c,m);
 }
 // Deckung: Der Beschützer nimmt einen Teil des Schadens auf sich und hält davon selbst etwas ab.
 float Teilen(int wer,float schaden){
  if(!GruppeDa)return schaden;
  int schutz=-1;if(p.deckt==wer&&p.decktzeit>0&&wer!=0&&p.hp>0&&Vector2.Distance(p.ort,Ortvon(wer))<14)schutz=0;
  else foreach(var c in s.gruppe)if(c.deckt==wer&&c.decktzeit>0&&c.platz!=wer&&c.hp>0&&Vector2.Distance(c.ort,Ortvon(wer))<14)schutz=c.platz;
  if(schutz<0)return schaden;
  float teil=schaden*.5f,rest=teil*.7f;
  // Der umgelenkte Teil tötet den Beschützer nicht und löst keine weitere Teilung aus.
  if(schutz==0){if(p.schild>0){float b=Min(rest,p.schild);p.schild-=b;rest-=b;}p.hp=Max(1,p.hp-rest);}
  else{var c=Mitglied(schutz);if(c.schild>0){float b=Min(rest,c.schild);c.schild-=b;rest-=b;}c.hp=Max(1,c.hp-rest);}
  Anstoss("deckung",Ortvon(schutz),0xffcd86,schutz,ziel:Ortvon(wer));gedeckt+=teil;
  return schaden-teil;
 }
 public float gedeckt;
 // Gibt zurück, was wirklich geheilt wurde; nur das zählt als Bedrohung.
 float HeileAn(int wer,float menge,int von){
  if(!Lebt(wer)||menge<=0)return 0;float echt;
  if(wer==0){echt=Min(menge,fx.hp-p.hp);p.hp+=echt;}
  else{var c=Mitglied(wer);echt=Min(menge,c.max-c.hp);c.hp+=echt;}
  if(echt>=1)Anstoss("zahl",Ortvon(wer),0x8befb2,text:"+"+RoundToInt(echt),hoehe:2.5f);
  Anstoss("heilung",Ortvon(wer),0x9ff0c0,wer,r:1.1f,ziel:Ortvon(von));
  HeilHassDazu(von,echt);Bericht.geheilt[von]+=echt;
  return echt;
 }
 void SchildAn(int wer,float menge,int von){
  if(!Lebt(wer))return;
  if(wer==0){p.schild=Max(p.schild,Round(menge));p.huelle=Max(p.huelle,8);}
  else{var c=Mitglied(wer);c.schild=Max(c.schild,Round(menge));c.huelle=8;}
  Anstoss("schutzlicht",Ortvon(wer),0x84f2eb,wer,r:1.2f,ziel:Ortvon(von));HeilHassDazu(von,menge*.5f);
 }
 // ---- Zustände, die ein Heiler reinigen kann ----
 List<Leid> Leidvon(int wer)=>wer==0?p.leid??=new List<Leid>():Mitglied(wer)?.leid;
 public IReadOnlyList<Leid> Zustaende(int wer)=>Leidvon(wer);
 void LeidGeben(int wer,Wache m,string grund){
  // Nur starke Gegner und nur gegen Gruppen: allein bleibt der Kampf, wie er war.
  if(!GruppeDa||m==null||!m.elite&&m.Boss<0||!Lebt(wer)||m.leidpause>0)return;
  if(grund!="pool"&&grund!="funke"&&grund!="ray"&&grund!="surge"||Eigenlos(m)>.4f)return;
  m.leidpause=6;int art=m.k<9?m.k/3%3:m.Boss%3;LeidAn(wer,art,8,m.kraft*.22f,m.id);
 }
 internal void LeidAn(int wer,int art,float dauer,float kraft,int von){
  var l=Leidvon(wer);if(l==null)return;
  var x=l.Find(q=>q.art==art);if(x==null){x=new Leid{art=art,takt=1};l.Add(x);}
  x.rest=Max(x.rest,dauer);x.kraft=Max(x.kraft,kraft);x.von=von;
  Anstoss("leid",Ortvon(wer),LeidFarbe[art],art,wer==0?LeidName[art]+". Ein Heiler kann dich reinigen.":null);
 }
 bool Reinigen(int wer,int von){
  var l=Leidvon(wer);if(l==null||l.Count==0||!Lebt(wer))return false;
  l.Clear();Anstoss("gereinigt",Ortvon(wer),0xe9fff2,wer,r:1.2f,ziel:Ortvon(von));HeilHassDazu(von,fx.hp*.1f);gereinigt++;return true;
 }
 public int gereinigt,erweckt,unterbrochen;
 void LeidTick(int wer,float dt){
  var l=Leidvon(wer);if(l==null||l.Count==0)return;
  if(!Lebt(wer)){l.Clear();return;}
  for(int i=l.Count-1;i>=0;i--){
   var x=l[i];x.rest-=dt;x.takt-=dt;
   if(x.takt<=0){
    x.takt=1;float n=Max(1,Round(x.kraft));
    if(wer==0){if(p.hueter>1)n=0;if(n>0){p.hp=Max(0,p.hp-n);Anstoss("zahl",p.ort,LeidFarbe[x.art],text:"−"+n,hoehe:2.1f);if(p.hp<=0){Umfallen(LeidName[x.art]);return;}}}
    else{var c=Mitglied(wer);c.hp=Max(0,c.hp-n);Anstoss("zahl",c.ort,LeidFarbe[x.art],text:"−"+n,hoehe:2.1f);if(c.hp<=0){GefaehrteFaellt(c,null);return;}}
   }
   if(x.rest<=0)l.RemoveAt(i);
  }
 }
}
}
