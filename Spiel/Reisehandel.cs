using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 public const int Reisekapazitaet=12;
 public bool HaendlerErreichbar(){
   if(g==null||!g.Bruch||probe||k==null||p.hp<=0||k.gefahr>0||s.markt==null||s.markt.routen.Count!=1)return false;
   var r=s.markt.routen[0];return !r.Angehalten&&(p.ort-Handelsposition(r)).sqrMagnitude<=16;
 }
 public int Reisekaufpreis(Handelsroute r){
   if(r==null||r.AgrarFracht>0||!MarktOrt(r.Start)||!MarktOrt(r.Ziel)||r.Art<0||r.Art>=6)return 0;
   return Mathf.Max(MarktPreis(r.Start,r.Art),MarktPreis(r.Ziel,r.Art))+2;
 }
 public int Reiseverkaufspreis(Handelsroute r){
   if(r==null||r.AgrarFracht>0||!MarktOrt(r.Start)||!MarktOrt(r.Ziel)||r.Art<0||r.Art>=6)return 0;
   return Mathf.Max(1,Mathf.Min(MarktPreis(r.Start,r.Art),MarktPreis(r.Ziel,r.Art))/2);
 }
 public bool ReiseKaufen(){
   if(!HaendlerErreichbar())return false;var r=Markt.routen[0];int preis=Reisekaufpreis(r);
   if(preis<=0||r.Menge<=0||s.vorrat[r.Art]>=9999||Markt.muenzen<preis)return false;
   Markt.muenzen-=preis;r.Menge--;s.vorrat[r.Art]++;geaendert=true;return true;
 }
 public bool ReiseVerkaufen(){
   if(!HaendlerErreichbar())return false;var r=Markt.routen[0];int preis=Reiseverkaufspreis(r);
   if(preis<=0||r.Menge>=(Markt.zugtier?10:Reisekapazitaet)||s.vorrat[r.Art]<=0||Markt.muenzen>int.MaxValue-preis)return false;
   s.vorrat[r.Art]--;r.Menge++;Markt.muenzen+=preis;geaendert=true;return true;
 }
}
}
