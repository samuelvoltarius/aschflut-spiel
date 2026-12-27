using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Andockstelle zwischen dem Fenster zum Flicken (O143, Menues/Flickfenster.cs) und den Handwerkern (O141).
// Das Fenster zeigt nur. Geld, Material und Arbeit bucht allein der Handwerker.
public interface IFlickstelle {
 string Beruf{get;}                              // "schneider" oder "schmied"
 string Name{get;}                               // „der Schneider“, „die Schmiedin“
 bool Da{get;}                                   // ansprechbar und nah genug
 bool Laeuft{get;}                               // ein Auftrag des Spielers ist offen, fertig oder nicht
 bool Fertig{get;}                               // der Auftrag kann abgeholt werden
 string Stand{get;}                              // ein Satz zum offenen Auftrag, sonst null
 bool Hat(IHaltbar a);                           // das Stück gehört zum offenen Auftrag
 string Fehlt(FlickRechnung r);                  // was dem Handwerker gerade an Material fehlt, sonst null
 bool Beauftragen(List<IHaltbar> was,out string rede);
 bool Abholen(out string rede);
}
public partial class Fahrt {
 // Die Oberfläche hängt sich hier ein: true, wenn sie das Fenster für diesen Beruf geöffnet hat. In Proben leer.
 public Func<string,bool> FlickOeffnen;
 // schmiede-kampf füllt das in einer eigenen Datei aus.
 partial void SchmiedStelle(ref IFlickstelle r);
 IFlickstelle schneiderStelle;
 public IFlickstelle FlickStelle(string beruf){
  if(beruf==SchneiderRegel.Beruf)return schneiderStelle??=new SchneiderStelle(this);
  IFlickstelle r=null;if(beruf=="schmied")SchmiedStelle(ref r);return r;
 }
 // Was der Handwerker verlangt: Lohn und sein Material. Vor der Dorfwirtschaft gibt es keine Warenpreise.
 public int FlickEndpreis(FlickRechnung r)=>r.lohn+(KBuch==null?0:FlickMaterialpreis(r));
 // Sagt nur, ob es ginge. Gebucht wird in FlickenSelbst.
 public bool FlickSelbstGeht(IHaltbar a,out string grund){
  grund="";if(a==null||a.Tausendstel>=Haltbarkeitszahlen.Voll){grund="Dieses Stück ist heil.";return false;}
  var x=FlickpreisVon(a);
  if(!BerufKann("held",x.beruf,2,out _)){grund="Dafür musst du "+(x.beruf=="schmied"?"Schmied":"Schneider")+" der Stufe 2 sein.";return false;}
  float ziel=FlickSelbstZiel(x.beruf);if(a.Zustand>=ziel-.001f){grund=FlickBesserNicht;return false;}if(!FlickSelbstOrt(x.beruf,out grund))return false;
  var w=KBuch;string fehlt="";
  void Pruefe(string ware,int n){if(n<=0||string.IsNullOrEmpty(ware))return;int hat=w==null||w.Akt(Spieler)==null?0:w.Frei(Spieler,ware);if(hat<n)fehlt+=(fehlt==""?"":" und ")+(n-hat)+" "+KetteWort(ware);}
  Pruefe(x.ware,x.menge);Pruefe(x.zweitware,x.zweitmenge);
  if(fehlt!=""){grund="Dir fehlt "+fehlt+" im Warenlager.";return false;}
  if(k.gefahr>0||p.hp<=0){grund="Nicht im Kampf.";return false;}
  grund=x.menge>0?"Kostet dich "+x.menge+" "+KetteWort(x.ware)+(x.zweitmenge>0?" und "+x.zweitmenge+" "+KetteWort(x.zweitware):"")+" aus dem Warenlager.":"Kostet dich kein Material.";if(ziel<.999f)grund+=" Du schaffst "+Mathf.RoundToInt(ziel*100)+" %.";return true;
 }
 sealed class SchneiderStelle:IFlickstelle {
  readonly Fahrt f;public SchneiderStelle(Fahrt x){f=x;}
  FlickKunde K=>f.SchneiderDa?f.Schneider.kunde:null;
  public string Beruf=>SchneiderRegel.Beruf;public string Name=>"der Schneider";
  public bool Da=>f.SchneiderDa&&f.Dorf!=null&&f.DorfNahe()==SchneiderPerson;
  public bool Laeuft=>K!=null&&K.da;public bool Fertig=>Laeuft&&K.fertig;
  public string Stand{get{
   if(!Laeuft)return null;if(K.fertig)return K.behelf?"Dem Schneider hat Material gefehlt. Deine Sachen sind nur geheftet.":"Der Schneider ist fertig. Hol dir deine Sachen ab.";
   if(!f.KundeMaterialDa(K))return "Dem Schneider fehlt noch "+(f.KBuch.Frei(SchneiderRegel.Konto,"garn")<K.garn?"Garn":"Leder")+". Kommt in drei Tagen nichts, heftet er nur.";
   return f.Schneider.werk=="kunde"?"Der Schneider sitzt gerade an deinen Sachen.":"Deine Sachen sind als Nächstes dran.";}}
  public bool Hat(IHaltbar a)=>Laeuft&&a is Fund x&&K.funde.Contains(x.id);
  public string Fehlt(FlickRechnung r){
   if(!f.SchneiderDa)return null;foreach(var x in r.ware)if(f.KBuch.Frei(SchneiderRegel.Konto,x.Key)<x.Value)return "Dem Schneider fehlt gerade "+KetteWort(x.Key)+". Es dauert länger.";return null;}
  public bool Beauftragen(List<IHaltbar> was,out string rede){
   if(!Da){rede="Der Schneider ist nicht in der Nähe.";return false;}if(Laeuft){rede=Stand;return false;}
   if(was.Count==0||was.Count>Haltbarkeit.Plaetze||!f.KetteTreuhand()){rede="Das nimmt der Schneider gerade nicht an.";return false;}
   return f.SchneiderAnnehmen(was,out rede);}
  public bool Abholen(out string rede){
   if(!Da){rede="Der Schneider ist nicht in der Nähe.";return false;}if(!Fertig){rede=Stand;return false;}
   rede=f.KundeAbholen(K);return !Laeuft;}
 }
}
}
