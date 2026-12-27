using System;
using System.Collections.Generic;
namespace Aschflut {
// Persisted receipt ledger, in the same profile object as the actual stock.
[Serializable] public sealed class OwWeideBeleg { public string tx,akteur,ware;public int menge;public bool zugang; }
public sealed partial class Ortswirtschaft {
 public List<OwWeideBeleg> WeideBelege;
 public static string WeideKonto(string eigentuemer)=>string.IsNullOrEmpty(eigentuemer)||eigentuemer=="dorf.hof"?"dorf.hof":eigentuemer=="spieler"?"weide.lager.spieler":eigentuemer=="dorf.feldkraft"?"weide.lager.dorf.feldkraft":null;
 public bool WeideKontoAnlegen(string eigentuemer){string id=WeideKonto(eigentuemer);if(id==null)return false;if(id=="dorf.hof")return Akt(id)!=null;var a=Akt(id);if(a==null){if(!Akteur(id,5,0,1,"weidelager",eigentuemer))return false;a=Akt(id);}return a.Ort==0&&a.Art==5&&a.Betrieb=="weidelager"&&a.Eigentuemer==eigentuemer;}

 OwWeideBeleg WeideBeleg(string tx){if(WeideBelege!=null)foreach(var b in WeideBelege)if(b!=null&&b.tx==tx)return b;return null;}
 internal int WeideGebucht(string tx){var b=WeideBeleg(tx);return b==null?0:b.menge;}
 internal bool WeideEntnehmen(string tx,string akteur,string ware,int menge){
  if(string.IsNullOrEmpty(tx)||tx.Length>160||ware!="heu"||menge<=0||menge>MaxMenge)return Fehl("weide_beleg");
  var alt=WeideBeleg(tx);if(alt!=null)return !alt.zugang&&alt.akteur==akteur&&alt.ware==ware&&alt.menge==menge||Fehl("beleg_konflikt");
  if(!Verbrauchen(akteur,ware,menge))return false;
  if(WeideBelege==null)WeideBelege=new List<OwWeideBeleg>();WeideBelege.Add(new OwWeideBeleg{tx=tx,akteur=akteur,ware=ware,menge=menge});return true;
 }
 internal bool WeideEinlagern(string tx,string akteur,string ware,int menge){
  if(string.IsNullOrEmpty(tx)||tx.Length>160||ware!="milch"&&ware!="heu"||menge<=0||menge>MaxMenge)return Fehl("weide_beleg");
  var alt=WeideBeleg(tx);if(alt!=null)return alt.zugang&&alt.akteur==akteur&&alt.ware==ware&&alt.menge==menge||Fehl("beleg_konflikt");
  var a=Akt(akteur);if(a==null)return Fehl("akteur");if((long)Summe(a,ware)+menge>MaxMenge)return Fehl("lager_voll");
  // Called only for milk or hay already removed from the corresponding real source.
  Fuegen(a.Lager,ware,Quelle(a),Tag,menge);B(ware).Zugang+=menge;
  if(WeideBelege==null)WeideBelege=new List<OwWeideBeleg>();WeideBelege.Add(new OwWeideBeleg{tx=tx,akteur=akteur,ware=ware,menge=menge,zugang=true});return true;
 }
}
}
