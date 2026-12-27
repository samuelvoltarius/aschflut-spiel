using System;
using System.Collections.Generic;
namespace Aschflut {
// Alle Waren des Wirtschaftsbuchs in einer Tabelle. Eine neue Ware braucht nur eine Zeile hier.
// Spalten: id|Name|Grundpreis|Haltbar in Tagen (0 = verdirbt nicht)|Sollbestand je Kopf|Herkunft
// Herkunft: natur = Gewinnen() am Ort, feld = Ernte, rezept = aus Ortswirtschaft.Rezepte, fund = Fund() mit Ursache, offen = vorgesehen, noch ohne Quelle.
// Die ersten 19 Zeilen sind der alte Bestand; Reihenfolge nicht ändern, Ortsbild rechnet mit ihnen.
public static class Warenbuch {
 public const int Grundzahl=19;
 public static readonly string[] Zeilen={
  "getreide|Korn|4|180|2|feld","saatgut|Saatgut|6|0|1|rezept","mehl|Mehl|8|90|2|rezept","brot|Brot|9|4|3|rezept","holz|Holz|3|0|2|natur","holzkohle|Kohle|9|0|1|rezept","fisch|Fisch|8|3|1|natur","salz|Salz|12|0|1|natur","eisenerz|Erz|5|0|1|natur",
  "eisen|Eisen|38|0|1|rezept","kupfererz|Kupfererz|16|0|1|natur","silbererz|Silbererz|40|0|1|natur","quarz|Quarz|14|0|1|natur","bergkristall|Bergkristall|60|0|1|natur","milch|Milch|5|2|1|natur","heu|Heu|2|0|1|natur","werkzeug|Werkzeug|52|0|1|rezept","ruestung|Rüstung|170|0|1|rezept","waffe|Waffe|125|0|1|rezept",
  // Dorfkette und Weltfolgen
  "hanf|Hanf|3|0|0|fund","glockenerz|Glockenerz|90|0|0|fund","meisterwaffe|Meisterwaffe|420|0|0|rezept","flutstein|Flutstein|45|0|0|fund","bauplan|Bauplan|80|0|0|fund","raeucherfisch|Räucherfisch|9|40|0|rezept",
  // Vorgesehen für gasthaus
  "hopfen|Hopfen|6|120|0|offen","honig|Honig|14|0|0|fund","wachs|Wachs|10|0|0|fund","fass|Fass|22|0|0|offen","bier|Bier|7|30|0|offen","met|Met|12|0|0|offen","most|Most|6|40|0|offen","fleisch|Fleisch|12|3|0|offen","kaese|Käse|11|40|0|offen","butter|Butter|9|12|0|offen","obst|Obst|4|10|0|offen",
  // Vorgesehen für alchemie und Apotheker
  "kraeuter|Kräuter|5|20|0|offen","glas|Glas|12|0|0|offen","flutasche|Flutasche|18|0|0|offen","salbe|Salbe|16|60|0|offen","verband|Verband|8|0|0|offen",
  // Vorgesehen für die neuen Berufe
  "wasser|Wasser|1|0|0|offen","sand|Sand|1|0|0|offen","lehm|Lehm|2|0|0|offen","rinde|Rinde|2|0|0|fund","kupfer|Kupfer|45|0|0|offen","zinnerz|Zinnerz|18|0|0|offen","zinn|Zinn|48|0|0|offen","blei|Blei|20|0|0|offen","bretter|Bretter|7|0|0|offen","naegel|Nägel|6|0|0|offen","seil|Seil|9|0|0|offen",
  "sehne|Sehne|4|0|0|fund","fell|Fell|10|0|0|fund","federn|Federn|3|0|0|offen","horn|Horn|8|0|0|offen","leder|Leder|18|0|0|rezept","wolle|Wolle|7|0|0|offen","garn|Garn|3|0|0|rezept","tuch|Tuch|20|0|0|offen","krug|Krug|6|0|0|offen","ziegel|Ziegel|3|0|0|offen","eimer|Eimer|9|0|0|offen"
 };
 public sealed class Ware {public string id,name,herkunft;public int preis,haltbar,jeKopf;}
 static readonly Dictionary<string,Ware> buch=new Dictionary<string,Ware>();
 public static readonly string[] Ids;
 static Warenbuch(){
  Ids=new string[Zeilen.Length];
  for(int i=0;i<Zeilen.Length;i++){var f=Zeilen[i].Split('|');var w=new Ware{id=f[0],name=f[1],preis=int.Parse(f[2]),haltbar=int.Parse(f[3]),jeKopf=int.Parse(f[4]),herkunft=f[5]};buch.Add(w.id,w);Ids[i]=w.id;}
 }
 public static Ware Von(string id)=>id!=null&&buch.TryGetValue(id,out var w)?w:null;
 public static string Name(string id)=>Von(id)?.name??id;
 public static bool Natur(string id)=>Von(id)?.herkunft=="natur";
}
}
