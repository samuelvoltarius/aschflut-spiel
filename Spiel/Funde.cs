using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
[Serializable]public sealed class Wissen {
 [Serializable]public class Heldin { public string name,title,crystal,color,trait,desc; }
 [Serializable]public class Kunst { public string key,title,note;public float cost,cd;public int c; }
 [Serializable]public class Rune { public string name,effect;public int index; }
 [Serializable]public class Reihe { public string name,@short; public string[] bonus,pieces; }
 [Serializable]public class Effekt { public string name,desc,note; public int set; }
 [Serializable]public class Wert { public string name,key,unit,suffix;public int main;public double factor; }
 [Serializable]public class Modus { public string name,note;public double damage,vitality; }
 public Heldin[] cast;public Kunst[] spells;public Rune[] runes;public Reihe[] sets;
 public Effekt[] relics,gifts,charms,maritime;public Wert[] affixes;public Modus[] modes;
 public string[] slotNames,ink,rarity;public int maxLevel;
 public int Farbe(int rank)=>Convert.ToInt32(ink[rank].Substring(1),16);
 static Wissen buch;
 public static Wissen Buch=>buch??=Daten.Lese<Wissen>("Buch");
}
[Serializable]public sealed class Geschichten {
 [Serializable]public sealed class Eintrag { public string name,place,lead,@out,effect,chapter,hue,line;public int id,tile; }
 [Serializable]public sealed class Zeile {public string id,text;}
 public Eintrag[] records;public Zeile[] lines;
 public string Sage(string id){
    foreach(var l in lines)if(l.id==id)return l.text;
    return "";
 }
}
[Serializable]public sealed partial class Fund {
 public int id,slot,rank,set,up,level,sig=-1,gift=-1;
 public int mindestStufe; // 0: alter Fund bleibt uneingeschränkt tragbar
 // Only explicitly authored basic work clothing uses professional readiness.
 public string arbeitsBeruf;
 public int rollenMaske; // 0 = universell, auch alle alten Funde
 public bool Tragbar(int stufe)=>mindestStufe<=0||stufe>=mindestStufe;
 public bool IstArbeitskleidung()=>!string.IsNullOrEmpty(arbeitsBeruf)&&slot==0&&rank==0&&schmuck==0&&sig<0&&gift<0&&mindestStufe>=1;
 public int start; // Startausrüstung, an die Figur gebunden (Spiel/Startausruestung.cs); 0 = gewöhnlicher Fund
 public int schmuck; // Persistent recipe family & slot. 0 is an ordinary drop from either older chapter.
 public string name;
 public bool fest;
 public int[] arten,basis;
 // The cloth state belongs to this specific item, never to the slot.
 public string stoff;
 public int Preis=>up>=3?int.MaxValue:(up==0?5:up==1?9:16)+Max(0,rank-2);
 static readonly int[] werte={1,2,4,7,13,16};
 public int Splitter=>start>0?0:werte[rank]+up*3;
 public int Wert(int i)=>Rund(basis[i]*Hub*(1+.218*up));
 public int Guete{
   get{
      double a=0;
      for(int i=0;i<arten.Length;i++)a+=basis[i]*Hub/Wissen.Buch.affixes[arten[i]].factor;
      return Rund((Teilestufe*3+rank*9+15+a*1.6)*(1+.218*up));
   }
 }
 public string Zeile(int i){
    var a=Wissen.Buch.affixes[arten[i]];return "+"+Wert(i)+(a.unit??"")+" "+a.name;
 }
 public string Hinweis=>sig>=0?Wissen.Buch.relics[sig].desc:gift>=0?Wissen.Buch.gifts[gift].note:start>0?"Gehört zu deinem Anfang. An dich gebunden: nicht verkäuflich, nicht zu verschenken.":"";
 public static int Rund(double x)=>(int)Math.Floor(x+.5);
}
public sealed class Wirkung {
 public readonly int[] attr=new int[8],gruppen=new int[4];
 public readonly bool[] gabe=new bool[10];
 public readonly float[] kosten=new float[7],pause=new float[7],basisKosten=new float[7],basisPause=new float[7];
 public int relikt=-1,kraft,hp,fokus;
 // Fokuskosten mit Talenten: ganze Punkte, nie unter 1; ohne Wirkung bleibt der Basiswert unverändert.
 public static float TalentKosten(int hero,int level,int[] raenge,int zauber,float basis){
   float k=Talentpfade.Kosten(hero,level,raenge,zauber,basis);
   return k==basis?basis:Min(basis,Max(1,Fund.Rund(k)));
 }
 public float fluss,tempo,schutz,heilung,treffer,kritisch,radius;
 public Wirkung(Chronik s,Kapitel k,Fund probe=null){
   for(int i=0;i<6;i++){
     var o=probe?.slot==i?probe:s.Getragen(i);
     if(o==null||o.Unbrauchbar)continue; // O139: zerschlissen zählt nichts, auch nicht im Satz
     for(int j=0;j<o.arten.Length;j++)attr[o.arten[j]]+=o.WertJetzt(j);
     if(o.slot<5&&o.rank>0)gruppen[o.set]++;
     if(o.gift>=0)gabe[o.gift]=true;
     if(o.sig>=0)relikt=o.sig;
   }
   int l=s.level-1;var u=s.runen;var done=k.erinnerung.geloest;
   kraft=Fund.Rund((28+l*3.59+attr[1])*(1+u[0]*.12+(gruppen[0]>=2?.15:0))*(s.staerkung>0?1.15:1));
   hp=Fund.Rund((197+l*21+attr[0]+(done[0]?22:0))*(1+u[2]*.08+(gruppen[2]>=2?.24:0)));
   fokus=95+attr[5]+(done[2]?16:0);
   fluss=9.11f+u[4]*1.6f+(gruppen[1]>=2?4:0);
   tempo=6.12f*(1+Min(.52f,attr[2]*.01f));
   schutz=attr[4]/(attr[4]+160+l*6.37f);
   heilung=.591f+attr[7]+(done[1]?1.4f:0)+u[4]*1.2f;
   treffer=Min(.8f,.079f+(attr[3]+u[1]*6+(gruppen[3]>=2?13:0))*.01f);
   kritisch=1.68f+u[5]*.12f+attr[6]*.01f;radius=3.88f+u[2]*.6f;
   Herkunft.Anwenden(this,s.herkunft);
   for(int i=0;i<7;i++){
     var a=Wissen.Buch.spells[i];
     pause[i]=a.cd*(i!=0?1-.08f*u[3]:1)*(i==2&&gruppen[2]>=4?.5f:1)*(i==6&&gabe[2]?.68f:1);
     kosten[i]=i==1&&gruppen[1]>=4?7:a.cost;
     basisPause[i]=pause[i];basisKosten[i]=kosten[i];
     if(i>=Talentpfade.ErsterZauber&&i<=Talentpfade.LetzterZauber){
       pause[i]=Talentpfade.Abklingzeit(s.TalentBaum,s.level,s.AktiveTalentRaenge,i,pause[i]);
       kosten[i]=TalentKosten(s.TalentBaum,s.level,s.AktiveTalentRaenge,i,kosten[i]);
     }
   }
 }
}
[Serializable]public sealed class Lose {
 public Fund teil;public Vector2 ort;public float seit;
}
[Serializable]public sealed partial class Chronik {
 public Marktstand markt;
 public WirtschaftsDorf wirtschaftDorf;public SiedlungsZukunft siedlungsZukunft;public SchmiedPerson schmiedperson;public WirtPerson wirtperson;public Vorortkraft vorortkraft;public Personengang personengang;
 public FischdienstZustand fischdienst;
 public BergStand berg;
 public Berufsvorgang berufsvorgang;public int berufsfolge=1;
 public List<Berufseintrag> berufskenntnisse;
 public string weltfolgen;public float folgenRest;
 public List<Wegstamm> wegstaemme=new List<Wegstamm>();
 public System.Collections.Generic.List<Siedlung> siedlungen;
 public Gemeinschaft gemeinschaft=new Gemeinschaft();
 public Erschoepfung.Zustand ausdauer;
 public Hautbild.Befund haut;
 public string stoffOhne; // Schäden des Grundkleids, solange kein Gewand gefunden ist
 public int[] vorrat=new int[6];
 public int wunsch;
 public bool uebersicht;
 public int herkunft=-1; // Volk; -1 in Altständen
 public int art=-1; // Mensch/Zwerg/Elf, getrennt von Herkunft und Kampfstil; -1 in Altständen
 public KraeuterStand kraeuter=new KraeuterStand(); // optional; fehlt in Altständen
 public int format=1,hero,modus,gebiet,stil,folge=1,level=1,xp,splitter,siege,tode,seed,weltsaat;
 public long datum;
 public float spielzeit;
 public int[] runen=new int[6],gefunden=new int[6],aktiv=new int[6];
 // Ränge der Talentpfade je Knoten (Talentpfade.Knotenzahl); Altprofile ohne Feld starten leer.
 public int[] talentRaenge=new int[Talentpfade.Knotenzahl];
 public List<Fund> besitz=new List<Fund>();
 public List<Fund> lager=new List<Fund>();
 public List<NpcKleidung> npcKleidung=new List<NpcKleidung>();
 public int taschenBesitz,tascheAktiv,fokusflaschen,staerkeflaschen;
 // Handelsware ist getrennt von den eindeutig anlegbaren Taschen.
 public int wegTaschenWare,wegTaschenMarkt;
 public string ausruestungsRolle;
 // Unabhängige neue Figurenidentität; leer bei allen bisherigen Spielständen.
 public string figurenId;
 // Eigener Name und eigenes Aussehen; fehlt in Altständen, dann gilt die Vorlage.
 public Eigenfigur gestalt;
 public int platz; // 0: Bestandsfigur; ab 6 eigener Speicherplatz einer selbst erstellten Figur
 public float staerkung;
 public int TaschenKapazitaet=>tascheAktiv==2?96:tascheAktiv==1?80:72;
 public List<Kapitel> reisen=new List<Kapitel>();
 public int Punkte{get{int n=level-1;foreach(int i in runen)n-=i;return n;}}
 public int Grenze=>Stufentempo.Grenze(level);
 public Fund Finde(int nummer){
   if(nummer!=0)foreach(var a in besitz)if(a.id==nummer)return a;
   return null;
 }
 public Fund Getragen(int slot)=>Finde(aktiv[slot]);
 public int Tasche{get{int n=besitz.Count;foreach(var i in aktiv)if(i!=0)n--;return n;}}
 public double Wurf(){seed=(int)(((long)seed*16807)%2147483647);return seed/2147483647.0;}
 public float Los()=>(float)Wurf();
 public Kapitel Reise(int id){foreach(var q in reisen)if(q.id==id)return q;return null;}
}
public partial class Fahrt {
 public const int Platz=72;
 public readonly Chronik s;
 public Kapitel k;
 public Gebiet g;
 public Geschichten buch;
 public Wirkung fx;
 public readonly Wissen w=Wissen.Buch;
 public bool probe,geaendert;
 public Wanderin p=>k.frau;
 public bool IstFalk=>Reisegesicht.Profil(s.figurenId)>=3;
 public string FigurenName=>s.gestalt!=null&&!string.IsNullOrEmpty(s.gestalt.name)?s.gestalt.name:IstFalk?Reisegesicht.Name(Reisegesicht.Profil(s.figurenId)):w.cast[s.hero].name;
 public Wissen.Modus Modus=>w.modes[s.modus];
 public bool Offen=>g.Muehle?k.muehle.offen:g.Meer?k.tot[0]||k.tot[1]:k.tot[0]&&k.tot[1];
 public bool Daheim=>(p.ort-g.altar.P).sqrMagnitude<9.48f*9.48f;
 // Bereinigte Talentränge und Zaubertitel, einmal je Werte() berechnet; Kampf und Anzeige lesen nur diese Kopie.
 int[] talente;
 readonly string[] talentTitel=new string[7];
 public int[] Talente=>talente??=Talentpfade.Normalisiere(s.TalentBaum,s.level,s.AktiveTalentRaenge);
 public int TalenteFrei=>s.TalentPunkteFrei;
 public string TalentTitel(int i)=>talentTitel[i]??=Talentpfade.Titel(s.TalentBaum,s.level,Talente,i,w.spells[i].title);
 public void Werte(bool voll=false){
   talente=null;Array.Clear(talentTitel,0,talentTitel.Length);
   fx=new Wirkung(s,k);TeileMerken();
   p.hp=voll?fx.hp:Min(p.hp,fx.hp);p.fokus=voll?fx.fokus:Min(p.fokus,fx.fokus);
   for(int i=0;i<7;i++)p.cd[i]=Min(fx.pause[i],p.cd[i]);
   geaendert=true;
 }
 public bool Rune(int i,int menge){
   if(i<0||i>5||s.runen[i]+menge<0||s.runen[i]+menge>3||menge>s.Punkte)return false;
   s.runen[i]+=menge;Werte();return true;
 }
 // Ein Talentrang mehr (menge>0) oder weniger (menge<0); die Regeln (Punkte, Stufe, Eltern) liegen in Talentpfade.
 public bool Talent(int knoten,int menge){
   if(menge>0&&TalenteFrei<=0)return false;
   var neu=menge>0?Talentpfade.Investiere(s.TalentBaum,s.level,s.AktiveTalentRaenge,knoten):menge<0?Talentpfade.Zurueck(s.TalentBaum,s.level,s.AktiveTalentRaenge,knoten):null;
   if(neu==null)return false;
   s.AktiveTalentRaenge=neu;Werte();return true;
 }
 public bool TalentZuruecksetzen(){
   if(TalenteFrei==Talentpfade.Punkte(s.level))return false;
   s.TalenteAlleZuruecksetzen();Werte();return true;
 }
 public bool Trage(Fund a){
   if(a==null||a.slot<0||a.slot>=s.aktiv.Length||s.aktiv[a.slot]==a.id||s.Finde(a.id)!=a)return false;
   if(!FundAnforderung(a,"held",s.level,out string grund))return Sage(grund);
   s.aktiv[a.slot]=a.id;Werte();Anstoss("wear",p.ort,id:a.id);return true;
 }
 public bool Schmiede(Fund a){
   if(!(Daheim||Siedlungen.WerkstattNah(this))||probe||k.gefahr>0||a==null||s.Finde(a.id)!=a||a.up>=3||a.Preis>s.splitter)return false;
   s.splitter-=a.Preis;a.up++;Werte();Anstoss("craft",p.ort,id:a.id);Herkunftsweg.BeiSchmiede(this,a);return true;
 }
 public bool Zerlege(Fund a){
   if(a==null||a.rank>=5||a.fest||s.aktiv[a.slot]==a.id||!s.besitz.Remove(a))return false;
   int n=SplitterAus(a);s.splitter+=n;s.schmiedestaub+=StaubAus(a);geaendert=true;Anstoss("scrap",p.ort,id:n);return true;
 }
 public void Punkte(int n){
   if(s.level>=w.maxLevel)return;
   s.xp+=n;
   while(s.level<w.maxLevel&&s.xp>=s.Grenze){
      s.xp-=s.Grenze;s.level++;if(s.level==w.maxLevel)s.xp=0;
      Werte(true);Anstoss("level",p.ort,id:s.level);
   }
   geaendert=true;
 }
 static readonly int[] zeilen={1,2,3,3,4,4};
 public Fund Wuerfle(int slot=-1,int rank=-1,int set=-1,int sig=-1,int fundStufe=-1){
    double f=s.Wurf();
    if(sig>=0)slot=5;
    if(slot<0)slot=(int)(s.Wurf()*5);
    if(sig>=0)rank=5;
    if(rank<0)rank=f<.047?4:f<.268?3:f<.64?2:1;
    if(sig>=0)set=w.relics[sig].set;
    if(set<0)set=s.Wurf()<.432?s.hero:(int)(s.Wurf()*4);
    int main=slot==5?1:slot,n=zeilen[rank];
    var names=new List<int>{0,1,2,3,4,5,6,7};names.Remove(main);
    int fundLevel=Clamp(fundStufe<1?s.level:fundStufe,1,w.maxLevel);
    var a=new Fund{slot=slot,rank=rank,set=set,level=fundLevel,mindestStufe=fundLevel,id=s.folge++,sig=sig,arten=new int[n],basis=new int[n]};
    for(int j=0;j<n;j++){
      int pos=j==0?-1:(int)(s.Wurf()*names.Count);
      int index=pos<0?main:names[pos];if(pos>=0)names.RemoveAt(pos);
      double value=(1.74+.54*rank+.418*(a.level-1)+.14*k.flut)*(j==0?1:.669)*(.824+.308*s.Wurf());
      a.arten[j]=index;a.basis[j]=Max(1,Fund.Rund(value*w.affixes[index].factor));
    }
    a.name=sig>=0?w.relics[sig].name:w.sets[set].pieces[slot];
    if(rank==4){a.gift=(int)(s.Wurf()*4);a.name=w.gifts[a.gift].name+" · "+a.name;}
    else if(rank>0&&sig<0&&n>1)a.name+=" "+w.affixes[a.arten[1]].suffix;
    return a;
 }
 public Lose Fall(Vector2 bei,int slot=-1,int rank=-1,int set=-1,int sig=-1,float radius=1.09f,int fundStufe=-1,Fund stueck=null){
   if(s.modus==2&&sig<0&&rank<0&&s.Wurf()<.3)rank=s.Wurf()<.29?4:3;
   Fund a=stueck??Wuerfle(slot,rank,set,sig,fundStufe);
   var ziel=bei;
   for(int j=0;j<20;j++){
     Vector2 q=bei+Richtung(s.Los()*2*PI)*(radius*(.536f+s.Los()));
     if(!g.Frei(q,.253f,Offen))continue;
     bool platz=true;
     foreach(var b in k.beute)if((b.ort-q).sqrMagnitude<1.17f*1.17f){platz=false;break;}
     if(platz){ziel=q;break;}
   }
   if(!g.Frei(ziel,.264f,Offen))ziel=p.ort;
   var l=new Lose{teil=a,ort=ziel,seit=k.zeit};
   k.beute.Add(l);geaendert=true;Anstoss("loot",ziel,w.Farbe(a.rank),a.id);return l;
 }
 public bool Nehme(Lose l){
   if(l==null||(p.ort-l.ort).sqrMagnitude>2.475f*2.475f||!k.beute.Contains(l))return false;
   if(s.Tasche>=s.TaschenKapazitaet)return Sage("Tasche voll. Zerlege Ausrüstung mit "+TasteInventar+".");
   k.beute.Remove(l);s.besitz.Add(l.teil);s.gefunden[l.teil.rank]++;
   geaendert=true;Anstoss("item",l.ort,w.Farbe(l.teil.rank),l.teil.id);
   Herkunftsweg.BeiFund(this,l.teil);
   return true;
 }
}
}
