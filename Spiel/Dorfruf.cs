using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// O11: Kurze Rufe der Dorfleute. Hier entsteht nur der Anlass; Klang und Lautstärke macht Buehne/Dorfstimmen.cs.
// Welche Fassungen es gibt, steht in Doku/Stimmen/rufliste.txt. Der ganze Satz bleibt Text (DorfSage).
public struct Dorfruf {public string id,stimme,anlass;public Vector2 ort;public int rang;public float weite;}
public partial class Fahrt {
 // Nicht gespeichert: Nach dem Laden darf jeder wieder grüßen.
 public readonly List<Dorfruf> DorfRufe=new List<Dorfruf>();
 readonly Dictionary<string,float> rufPause=new Dictionary<string,float>();
 readonly System.Random rufZufall=new System.Random(); // eigener Zufall, damit Rufe den Spielverlauf nicht ändern
 static readonly string[] kettenStimmen={"holzfaeller","koehler","hauer","schmelzer","schmiedin","baeuerin","fischer","nachbar","nachbar"};
 public static string DorfStimme(string id){
  if(string.IsNullOrEmpty(id))return null;
  switch(id){
   case MuellerPerson:return "mueller";case BaeckerPerson:return "baecker";case FeldPerson:return "feldkraft";case SchmiedPerson.Id:return "schmiedin";
   case WirtPerson.Id:return "wirt";case Vorortkraft.Id:return "lagermeister";case VesperPerson:return "vesper";case "haendler":case "nachbar":case "bote":return id;
  }
  if(id.StartsWith("bote.",StringComparison.Ordinal))return "bote";
  int i=Array.IndexOf(KettenRegel.Personen,id);return i<0?null:kettenStimmen[i];
 }
 // Wo die Person gerade steht; der Ruf wandert mit ihr.
 public Vector2? RufOrt(string id){
  if(!g.Bruch||id==null)return null;
  if(id=="haendler"){Vector2? best=null;float d=float.MaxValue;if(Markt?.routen!=null)foreach(var r in Markt.routen)if(r?.Weg!=null&&r.Weg.Count>1){var q=Handelsposition(r);float x=(q-p.ort).sqrMagnitude;if(x<d){d=x;best=q;}}return best;}
  if(id=="nachbar")return Markt?.bedarf!=null&&BedarfBewohnerVorhanden()?(Vector2?)BedarfBewohnerOrt():null;
  if(id=="bote"||id.StartsWith("bote.",StringComparison.Ordinal))return Bote!=null&&Bote.phase!=3?(Vector2?)Bote.ort:null;
  for(int i=0;i<KettenRegel.Anzahl;i++)if(KetteSteht(i,out var kette,out var ort)&&kette==id)return ort;
  return DorfOrt(id);
 }
 bool RufFrei(string was,float abstand,bool belegen=true){
  if(rufPause.TryGetValue(was,out var z)&&k.zeit<z&&z-k.zeit<=abstand)return false;if(belegen)rufPause[was]=k.zeit+abstand;return true;
 }
 public void DorfRufen(string id,string anlass){
  if(!g.Bruch||probe||p.hp<=0)return;string stimme=DorfStimme(id);var ort=stimme==null?null:RufOrt(id);if(!ort.HasValue)return;
  bool not=anlass=="gefahr"||anlass=="hilfe"||anlass=="mut";
  float weite=not?32:anlass=="platz"||anlass=="schmerz"?22:16,pause=anlass=="schmerz"?1.5f:anlass=="platz"?5:not?7:12;
  if((ort.Value-p.ort).sqrMagnitude>weite*weite||!RufFrei(stimme+"."+anlass,pause))return;
  if(DorfRufe.Count>=8)DorfRufe.RemoveAt(0);
  DorfRufe.Add(new Dorfruf{id=id,stimme=stimme,anlass=anlass,ort=ort.Value,weite=weite,rang=anlass=="schmerz"?4:not?3:anlass=="platz"||anlass=="schaden"||anlass=="sieg"||anlass=="beistand"?2:1});
 }
 // Beim Ansprechen und im Vorbeigehen: Ansehen zuerst, dann Wetter, Beruf und Tageszeit.
 public string DorfGruss(string id){
  var b=DorfBindungVon(id,"spieler");int wert=b?.wert??0;double x=rufZufall.NextDouble();
  if(wert<=-15)return "kuehl";if(b!=null&&b.gespraeche==0&&x<.5)return "fremd";if(wert>=25&&x<.6)return "freund";
  if(DorfWetter!=null&&DorfWetter().x>.25f&&x<.75)return "regen";
  float h=DorfStunde;if(x>.75&&h>=7&&h<18&&id!=VesperPerson&&DorfStimme(id)!="nachbar")return "beruf";
  return h>=5&&h<11?"morgen":h>=11&&h<18?"tag":"abend";
 }
 // Wer angesprochen wurde oder gerade gegrüßt hat, grüßt im Vorbeigehen erst nach zwei Minuten wieder.
 void DorfAnrufen(string id,bool dringend){string s=DorfStimme(id);if(s==null)return;rufPause[s+".vorbei"]=k.zeit+120;DorfRufen(id,dringend?"gefahr":DorfGruss(id));}
 void DorfGruessen(){
  if(Bote!=null&&Bote.phase==2)DorfRufen(BoteAkteur(Bote),"hilfe");
  if(k.gefahr>0||p.hp<=0||!RufFrei("gruss",6,false))return;
  string wer=null;float nah=4.5f*4.5f;
  void Pruefe(string id){string s=DorfStimme(id);var o=s==null?null:RufOrt(id);if(!o.HasValue)return;float d=(o.Value-p.ort).sqrMagnitude;if(d<nah&&RufFrei(s+".vorbei",120,false)&&BedarfKontakt(o.Value,p.ort,5)){nah=d;wer=id;}}
  foreach(var id in dorfIds){var a=DorfPersonVon(id);if(!DorfSchlaeft(id)&&(a==null||!Dorfzweck.Dringend(a.zweck)))Pruefe(id);}
  for(int i=0;i<KettenRegel.Anzahl;i++)if(KetteSteht(i,out var kette,out _))Pruefe(kette);
  Pruefe("haendler");Pruefe("nachbar");if(Bote!=null&&Bote.phase<2)Pruefe(BoteAkteur(Bote));
  if(wer!=null){RufFrei("gruss",6);DorfAnrufen(wer,false);}
 }
}
}
