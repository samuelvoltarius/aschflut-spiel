using System;using System.Collections.Generic;using UnityEngine;using static Aschflut.Druck;
namespace Aschflut {
// Beute in der Gruppe: Anzeige der offenen Wahl und der Vereinbarung. Regeln und Zuteilung liegen allein am Server (Server/beute.py).
public partial class Ablauf {
 [Serializable] sealed class BeuteLos {public int los,guete,stufe,rest;public string vorlage,name,fach,seltenheit,wahl;public bool bedarf;[NonSerialized] public float bis;}
 readonly List<BeuteLos> netzLose=new List<BeuteLos>();
 bool NetzBeuteMeldung(string typ,string json){
  if(typ!="beute"&&typ!="beuteende")return false;
  var l=JsonUtility.FromJson<BeuteLos>(json);if(l==null||l.los<=0)return true;
  int alt=netzLose.FindIndex(q=>q.los==l.los);if(alt>=0)netzLose.RemoveAt(alt);
  if(typ=="beuteende"||l.rest<=0||l.guete<0||l.guete>5||netzLose.Count>=20)return true;
  l.bis=Time.unscaledTime+Mathf.Min(l.rest,600);netzLose.Add(l);
  if(alt<0&&string.IsNullOrEmpty(l.wahl))NetzToast("Beute: "+NetzText(l.name)+". Wähle im Netzfenster unter Gruppe.");
  return true;
 }
 bool netzBeuteBild; // nur Oberflächenprobe: Gruppenseite mit Beispieldaten ohne Verbindung
 void NetzBeuteBeispiel(bool an){
  NetzGruppeLoeschen();netzBeuteBild=an;netzHinweis="";if(!an)return;
  netzGruppe=new GruppenAnsicht{online=4,leiter=1,beute="bedarf",mitglieder=new[]{new GruppenMitglied{id=1,hp=90,maxhp=100,name="Amelie",rolle="magie"},new GruppenMitglied{id=2,hp=100,maxhp=100,name="Bela",rolle="bogen"}}};
  NetzBeuteMeldung("beute","{\"los\":1,\"guete\":3,\"stufe\":2,\"rest\":110,\"name\":\"Siegelring der Glut\",\"fach\":\"Ring\",\"seltenheit\":\"Episch\",\"wahl\":\"\",\"bedarf\":false}");
 }
 // Belegt den unteren Teil der Gruppenseite, solange eine Wahl offen ist.
 bool NetzBeuteWahl(float x,float y){
  netzLose.RemoveAll(q=>Time.unscaledTime>=q.bis);var l=netzLose.Find(q=>string.IsNullOrEmpty(q.wahl))??(netzLose.Count>0?netzLose[0]:null);if(l==null)return false;
  int farbe=fahrt.w.Farbe(l.guete);bool offen=string.IsNullOrEmpty(l.wahl),frei=netzAusstehend=="";
  u.Wort("Beute der Gruppe · noch "+Mathf.CeilToInt(l.bis-Time.unscaledTime)+" s",x+30,y+375,15,Gold);
  u.Wort(NetzText(l.name)+" · "+NetzText(l.seltenheit)+" · "+NetzText(l.fach)+" · Stufe "+l.stufe,x+30,y+405,16,farbe,1,0,0,1,600);
  if(!offen){u.Wort("Gewählt: "+(l.wahl=="bedarf"?"Bedarf":l.wahl=="zweitbedarf"?"Zweitbedarf":"Verzicht")+". Es wird noch auf andere gewartet.",x+30,y+440,15,Text);return true;}
  void Wahl(string text,string wahl,float bx,bool geht){if(u.Knopf(text,x+bx,y+425,155,40,false,frei&&geht))NetzSende("beuteWahl","{\"typ\":\"beuteWahl\",\"los\":"+l.los+",\"wahl\":\""+wahl+"\"}");}
  Wahl("Bedarf","bedarf",30,l.bedarf);Wahl("Zweitbedarf","zweitbedarf",195,true);Wahl("Verzicht","verzicht",360,true);
  if(!l.bedarf)u.Wort("Bedarf geht nicht: Du hast für diesen Platz schon etwas Gleichwertiges.",x+30,y+515,14,Text);
  return true;
 }
 void NetzBeuteRegel(float x,float y){
  var g=netzGruppe;if(g?.mitglieder==null||g.mitglieder.Length==0)return;bool bedarf=g.beute=="bedarf",leitung=g.leiter==(weltprobeLeitung?.Selbst??-1);
  if(leitung){if(u.Knopf("Einzelstücke: "+(bedarf?"nach Bedarf":"persönlich verlost"),x+240,y+320,330,40,false,netzAusstehend==""))NetzSende("gruppeBeute","{\"typ\":\"gruppeBeute\",\"art\":\""+(bedarf?"persoenlich":"bedarf")+"\"}");}
  else u.Wort("Einzelstücke: "+(bedarf?"nach Bedarf":"persönlich verlost"),x+240,y+340,15,Text);
 }
}
}
