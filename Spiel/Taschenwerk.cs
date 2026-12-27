using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
public delegate bool BerufsVoraussetzung(string akteur,string berufId,int stufe,out string grund);
public partial class Fahrt {
 // Integration binds this to the shared Fahrt.BerufKann; no duplicate levels.
 // Before the profession system exists, legacy crafting remains available.
 public BerufsVoraussetzung BerufsPruefung;
 bool BerufZulaessig(string beruf,int stufe){
  var pruefung=BerufsPruefung??BerufKann;
  if(pruefung("held",beruf,stufe,out string grund))return true;
  return Sage(string.IsNullOrEmpty(grund)?"Berufsstufe fehlt.":grund);
 }
 public List<Fund> Lager=>s.lager??=new List<Fund>();
 public List<Fund> MarktFunde=>Markt.funde??=new List<Fund>();
 public bool TaschenBesitzt(int nr)=>nr==0||nr>=1&&nr<=2&&(s.taschenBesitz&(1<<nr))!=0;
 public bool MarktNah(){
  if(probe||g==null||!g.Bruch||p.hp<=0||k.gefahr>0)return false;
  for(int i=0;i<5;i++)if(MarktOrt(i)&&(p.ort-MarktPosition(i)).sqrMagnitude<36f)return true;
  return false;
 }
 public bool TascheErwerben(int nr,bool fertigen){
  if(nr<1||nr>2||TaschenBesitzt(nr)||p.hp<=0||k.gefahr>0||probe)return false;
  int preis=nr==1?12:28;
  if(fertigen){if(!Daheim||s.splitter<preis)return Sage("Fertigung benötigt Zuflucht und "+preis+" Splitter.");if(!BerufZulaessig("schneider",nr==1?1:2))return false;int vorgang=BerufVorgangReservieren();if(vorgang==0)return Sage("Keine freie Herstellungsnummer.");s.splitter-=preis;BerufLernenEinmal("held","schneider",20,vorgang);}
  else{int kosten=nr==1?35:80;if(!MarktNah()||Markt.muenzen<kosten)return Sage("Kauf benötigt einen nahen Markt und "+kosten+" Münzen.");Markt.muenzen-=kosten;}
  s.taschenBesitz|=1<<nr;geaendert=true;Sage("Tasche erworben. Im Inventar kannst du sie ausrüsten.");return true;
 }
 // Wiederholbare echte Ware: keine Aenderung an angelegten Taschen oder deren Inhalt.
 public const int WegTaschenPreis=25,WegTaschenGrenze=9;
 public bool WegtascheNaeharbeit(){
  if(probe||!Daheim||p.hp<=0||k.gefahr>0)return Sage("Näharbeit nur sicher in der Zuflucht.");
  if(s.wegTaschenWare>=WegTaschenGrenze)return Sage("Handelswaren voll; zuerst eine Wegtasche verkaufen.");
  if(s.splitter<12)return Sage("Für die Wegtasche fehlen 12 Splitter.");
  if(!BerufZulaessig("schneider",1))return false;
  int id=BerufVorgangReservieren();if(id==0)return Sage("Keine freie Herstellungsnummer.");
  s.splitter-=12;s.wegTaschenWare++;BerufLernenEinmal("held","schneider",20,id);geaendert=true;
  Sage("Wegtasche genäht: Handelsware +1, Schneider +20 Erfahrung.");return true;
 }
 public bool WegtascheUebernehmen(){
  if(probe||p.hp<=0||k.gefahr>0)return Sage("Tasche nur ausser Gefahr übernehmen.");
  if(TaschenBesitzt(1))return Sage("Eine Wegtasche ist bereits vorhanden.");
  if(s.wegTaschenWare<=0)return Sage("Keine genähte Wegtasche verfügbar.");
  s.wegTaschenWare--;s.taschenBesitz|=1<<1;geaendert=true;
  Sage("Genähte Wegtasche übernommen; im Inventar anlegbar.");return true;
 }
 public bool WegtascheVerkaufen(){
  if(!MarktNah())return Sage("Zum Verkaufen einen sicheren Markt aufsuchen.");
  if(s.wegTaschenWare<=0)return Sage("Keine genähte Wegtasche zum Verkauf.");
  if(s.wegTaschenMarkt>=WegTaschenGrenze)return Sage("Der Markt nimmt gerade keine weiteren Wegtaschen an.");
  if(Markt.muenzen>int.MaxValue-WegTaschenPreis)return Sage("Münzbeutel voll.");
  s.wegTaschenWare--;s.wegTaschenMarkt++;Markt.muenzen+=WegTaschenPreis;geaendert=true;
  Sage("Wegtasche verkauft; Rückkauf am Markt bleibt möglich.");return true;
 }
 public bool WegtascheZurueckkaufen(){
  if(!MarktNah())return Sage("Zum Rückkauf einen sicheren Markt aufsuchen.");
  if(s.wegTaschenMarkt<=0)return Sage("Keine verkaufte Wegtasche am Markt.");
  if(s.wegTaschenWare>=WegTaschenGrenze)return Sage("Handelswaren voll.");
  if(Markt.muenzen<WegTaschenPreis)return Sage("Für den Rückkauf fehlen 25 Münzen.");
  s.wegTaschenMarkt--;s.wegTaschenWare++;Markt.muenzen-=WegTaschenPreis;geaendert=true;
  Sage("Dieselbe Wegtasche zurückgekauft.");return true;
 }
 public bool TascheWechseln(int nr){
  if(nr<0||nr>2||!TaschenBesitzt(nr)||nr==s.tascheAktiv||p.hp<=0||k.gefahr>0)return false;
  int platz=nr==2?96:nr==1?80:72;
  if(s.Tasche>platz)return Sage("Zu viele Funde: erst Platz schaffen oder einlagern.");
  s.tascheAktiv=nr;geaendert=true;Sage("Tasche gewechselt: "+platz+" Plätze.");return true;
 }
 public bool Einlagern(Fund a){
  if(!Daheim||probe||k.gefahr>0||a==null||a.slot<0||a.slot>=6||s.Finde(a.id)!=a||s.aktiv[a.slot]==a.id||Lager.Count>=96)return false;
  if(!s.besitz.Remove(a))return false;Lager.Add(a);geaendert=true;return true;
 }
 public bool Auslagern(int id){
  if(!Daheim||probe||k.gefahr>0||s.Tasche>=s.TaschenKapazitaet)return false;
  var a=Lager.Find(x=>x!=null&&x.id==id);if(a==null||s.Finde(id)!=null)return false;
  Lager.Remove(a);s.besitz.Add(a);geaendert=true;return true;
 }
 public static int FundVerkaufspreis(Fund a)=>a==null?0:Mathf.Clamp(3+a.rank*3+a.up*2,3,50);
 public bool FundVerkaufen(Fund a){
  if(!MarktNah()||a==null||a.slot<0||a.slot>=6||s.Finde(a.id)!=a||s.aktiv[a.slot]==a.id||a.fest||a.start>0||MarktFunde.Count>=96)return false;
  int preis=FundVerkaufspreis(a);if(Markt.muenzen>int.MaxValue-preis)return false;
  if(!s.besitz.Remove(a))return false;MarktFunde.Add(a);Markt.muenzen+=preis;geaendert=true;return true;
 }
 public bool FundZurueckkaufen(int id){
  if(!MarktNah()||s.Tasche>=s.TaschenKapazitaet)return false;
  var a=MarktFunde.Find(x=>x!=null&&x.id==id);if(a==null||s.Finde(id)!=null)return false;
  int preis=FundVerkaufspreis(a)+2;if(Markt.muenzen<preis)return false;
  Markt.muenzen-=preis;MarktFunde.Remove(a);s.besitz.Add(a);geaendert=true;return true;
 }
 // Recipe is a fixed, explicit game rule; ingredients are paid only on success.
 public bool TrankBrauen(bool staerke){
  int stoff=staerke?1:0;if(probe||!Daheim||k.gefahr>0||p.hp<=0||s.vorrat==null||s.vorrat.Length<=stoff||s.vorrat[stoff]<1||s.splitter<2)return false;
  if(staerke?s.staerkeflaschen>=9:s.fokusflaschen>=9)return false;
  if(!BerufZulaessig("heiler",staerke?2:1))return false;
  int vorgang=BerufVorgangReservieren();if(vorgang==0)return Sage("Keine freie Herstellungsnummer.");
  s.vorrat[stoff]--;s.splitter-=2;if(staerke)s.staerkeflaschen++;else s.fokusflaschen++;BerufLernenEinmal("held","heiler",10,vorgang);geaendert=true;return true;
 }
 public bool FokusTrank(){
  if(p.hp<=0||p.trankzeit>0)return false;if(s.fokusflaschen<=0)return Sage("Kein Fokustrank vorhanden.");
  if(p.fokus>=fx.fokus)return Sage("Dein Fokus ist bereits voll.");
  s.fokusflaschen--;p.trankzeit=1.58f;Fokus(fx.fokus*.45f);geaendert=true;Anstoss("potion",p.ort,0x719bf2);return true;
 }
 public bool StaerkeTrank(){
  if(p.hp<=0||p.trankzeit>0)return false;if(s.staerkeflaschen<=0)return Sage("Kein Krafttrank vorhanden.");
  if(s.staerkung>0)return Sage("Der Krafttrank wirkt noch.");
  s.staerkeflaschen--;p.trankzeit=1.58f;s.staerkung=30f;Werte();geaendert=true;Anstoss("potion",p.ort,0xe6b77b);return true;
 }
}
}
