using System;
using UnityEngine;
namespace Aschflut {
// Jede Rolle übernimmt genau eine vorhandene Gestalt. Die sichtbare
// Grundausstattung bleibt erhalten, bis die neue Darstellung bereit ist.
internal sealed class Berufstracht:IDisposable {
 public const int Ackerbauer=0,Baecker=1,Lagermeister=2,Wirt=3,Nachbar=4,Bote=5,Wegmacher=6,Brueckenbauer=7,Schneider=8;
 public readonly int beruf;
 readonly G2Berufstracht hof;
 readonly WerkstattTracht werk;
 bool beendet;
 internal G2Berufstracht Darsteller=>hof??werk;
 internal Leben Regung=>hof?.Regung??werk?.Regung;
 public int Teile=>hof?.Teile??werk?.Teile??0;
 Berufstracht(int nr,G2Berufstracht a,WerkstattTracht b){beruf=nr;hof=a;werk=b;}
 // selbst: die Person, der die Tracht gehört. Handwerker, die nur die Kleidung tragen, bekommen weder Filzhut noch Altersgesicht des Nachbarn.
 public static Berufstracht Versuche(Gestalt g,int beruf,bool selbst=true){
  var k=g?.kopf;var h=k?.hof;
  if(h==null||!h.mantel||!k.haut||beruf<Ackerbauer||beruf>Schneider)return null;
  var grund=g.ort.GetComponentsInChildren<Renderer>(true);
  var aktiv=Array.ConvertAll(grund,r=>r.enabled);
  var pose=k.Berufspose;var werkhaltung=h.Werkhaltung;
  var maske=k.haar?.pruefmaske??0;bool gang=h.NetzGang;
  var figur=h.figur.localScale;var ort=h.figur.localPosition;var hals=k.hals.localScale;
  var laterne=h.Laterne.localScale;
  try{
   if(beruf!=Baecker&&beruf!=Lagermeister){
    var tracht=G2Berufstracht.Versuche(g,beruf,selbst);
    if(tracht!=null)return new Berufstracht(beruf,tracht,null);
   }else{
    var tracht=WerkstattTracht.Versuche(g,beruf);
    if(tracht!=null)return new Berufstracht(beruf,null,tracht);
   }
  }catch(Exception e){
   Debug.LogWarning("Berufstracht "+beruf+" · Grundkleidung nach "+e.GetType().Name+" · "+e.Message);
  }
  // Keine zusätzliche Tätigkeit auslösen, nur die vorherige Sicht wiederherstellen.
  for(int i=0;i<grund.Length;i++)if(grund[i])grund[i].enabled=aktiv[i];
  k.Berufspose=pose;h.Werkhaltung=werkhaltung;
  h.figur.localScale=figur;h.figur.localPosition=ort;k.hals.localScale=hals;
  h.NetzGang=gang;h.Laterne.localScale=laterne;
  if(k.haar!=null)k.haar.pruefmaske=maske;
  h.mantel.enabled=true;k.haut.enabled=true;
  if(Ablauf.Test)Ablauf.Log("Berufstracht "+beruf+" · Grundkleidung sichtbar, Ersatz nicht geladen");
  return null;
 }
 public void Nachpose(bool arbeit,bool reist){
  if(beendet)return;
  if(Zunfttuch.Stand(Fahrt.ZunftPerson(beruf),out var z)){hof?.Zunft(z);werk?.Zunft(z);}
  if(hof!=null)hof.Nachpose(arbeit,reist);else werk?.Nachpose(arbeit,reist);
 }
 public void Dispose(){
  if(beendet)return;
  beendet=true;hof?.Dispose();werk?.Dispose();
 }
}
}
