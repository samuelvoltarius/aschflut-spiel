using System;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Eigener Name und eigenes Aussehen über einer der sechs Bestandsfiguren. version 0 (auch die leere
// Hülle, die JsonUtility aus Altständen macht) heißt: unveränderte Vorlage. Kleidung, Schnitt und
// Abdeckung gehören nicht dazu; keine Einstellung hier kann sie verändern.
[Serializable]public sealed class Eigenfigur {
 public const int Version=3,Felder=6; // 1: Name und Farben; 2: dazu Volk, Körper, Gesicht, Tracht, Stimme; 3: dazu Zeichen, Volksmerkmal, Schmuck, Haltung
 public const float MaxGroesse=.045f;
 public int version;
 public string name;
 public int haut,haar,auge,frisur;      // 0 = wie Vorlage
 public float sprossen,groesse;         // 0..1 und -1..1
 // Ab Fassung 2. Alte Figuren behalten 0 und sehen damit genau aus wie zuvor.
 public int volk,bart,narbe,tracht,stimme;public float stimmlage;public float[] form;
 // Ab Fassung 3, Listen in Merkmale.cs. merkmal zählt innerhalb des Volkes.
 public int zeichen,zeichenton,merkmal,ohr,stirn,metall,haltung;
 public static readonly string[] BartNamen={"Vorlage","Ohne Kinnbart","Kinnbart","Langer Bart"},NarbenNamen={"Keine","Wange links","Braue rechts","Kinn","Nasenrücken"},
  TrachtNamen={"Vorlage","Nachtviolett","Tiefblau","Sand","Weinrot","Tannengrün","Schieferblau","Aschgrau"};
 public float Wert(int i)=>form!=null&&i<form.Length?form[i]:0;
 public void Setze(int i,float w){if(form==null||form.Length!=Figurform.Anzahl){var alt=form;form=new float[Figurform.Anzahl];if(alt!=null)Array.Copy(alt,form,Math.Min(alt.Length,form.Length));}form[i]=Mathf.Clamp(w,-1,1);}
 public bool FormLeer{get{if(form!=null)foreach(var x in form)if(Mathf.Abs(x)>.0005f)return false;return true;}}
 public static Color Probe(int feld,int i)=>feld==0?i==0?Daten.Farbe(0xC79A82):new Color(.72f*hautton[i].r,.55f*hautton[i].g,.46f*hautton[i].b):feld==1?Daten.Farbe(haarton[i]):feld==2?Daten.Farbe(augenton[i]):i==0?Color.gray:Spielerin.Farben[i-1];
 public static readonly string[] FeldNamen={"Hautton","Haarfarbe","Augenfarbe","Frisur","Sommersprossen","Körpergröße"};
 public static readonly string[] HautNamen={"Vorlage","Porzellan","Hell","Oliv","Bronze","Umbra","Ebenholz"},
  HaarNamen={"Vorlage","Schwarz","Kastanie","Kupfer","Honig","Asche","Silber"},AugenNamen={"Vorlage","Haselnuss","Bernstein","Moosgrün","Seeblau","Grau","Violett"},
  FrisurNamen={"Vorlage","Halboffen","Hochgesteckt","Geflochten"};
 static readonly Color[] hautton={Color.white,new Color(1.16f,1.17f,1.19f),new Color(1.07f,1.05f,1.02f),new Color(.80f,.76f,.62f),new Color(.63f,.52f,.42f),new Color(.40f,.31f,.25f),new Color(.23f,.17f,.14f)};
 static readonly int[] haarton={0,0x100E10,0x3B2016,0x8A3A1A,0xC4925A,0x7C7369,0xC9CACC},augenton={0,0x7A5230,0xB9782A,0x4F7A3E,0x3A78B4,0x8C9AA6,0x7A5AA8};
 static readonly HashSet<string> reserviert=new HashSet<string>(StringComparer.Ordinal){"seraphine","lyra","aurelia","falk","jorin","bram","system","server","admin","administrator","aschflut","moderator","spielleitung"};
 // Später dazugekommen: gilt nur für neue Namen, ein vorhandener Spielstand mit diesem Namen bleibt gültig.
 static readonly HashSet<string> spaeterReserviert=new HashSet<string>(StringComparer.Ordinal){"vesper","pip"};
 public bool Leer=>version==0;
 public Eigenfigur Kopie(){var k=(Eigenfigur)MemberwiseClone();if(form!=null)k.form=(float[])form.Clone();return k;}
 public bool Gleich(Eigenfigur b)=>b!=null&&(name??"")==(b.name??"")&&haut==b.haut&&haar==b.haar&&auge==b.auge&&frisur==b.frisur&&Mathf.Abs(sprossen-b.sprossen)<.0005f&&Mathf.Abs(groesse-b.groesse)<.0005f&&volk==b.volk&&Merkmale.Gleich(this,b)&&bart==b.bart&&narbe==b.narbe&&tracht==b.tracht&&stimme==b.stimme&&Mathf.Abs(stimmlage-b.stimmlage)<.0005f&&FormGleich(b);
 bool FormGleich(Eigenfigur b){for(int i=0;i<Figurform.Anzahl;i++)if(Mathf.Abs(Wert(i)-b.Wert(i))>=.0005f)return false;return true;}
 // Dieselbe Regel wie Server/kern.py name_von: NFC, 2 bis 23 Zeichen, Buchstabe zuerst, einzelne Trennzeichen.
 public static string Ordne(string roh)=>(roh??"").Trim().Normalize(NormalizationForm.FormC);
 public static string Schluessel(string roh)=>Ordne(roh).ToLowerInvariant().Replace("ß","ss");
 public static string NameFehler(string roh,bool neu=true){
  string n;try{n=Ordne(roh);}catch(ArgumentException){return "Der Name enthält ungültige Zeichen.";}
  if(n.Length<2)return "Mindestens 2 Zeichen.";if(n.Length>23)return "Höchstens 23 Zeichen.";
  if(!char.IsLetter(n[0]))return "Der Name beginnt mit einem Buchstaben.";
  bool trenner=false;
  foreach(char c in n){
   if(char.IsLetterOrDigit(c)){trenner=false;continue;}
   if(c!='-'&&c!=' '&&c!='\'')return "Erlaubt sind Buchstaben, Ziffern, Leerzeichen, - und '.";
   if(trenner)return "Trennzeichen nur einzeln.";trenner=true;
  }
  if(trenner)return "Der Name endet mit einem Buchstaben oder einer Ziffer.";
  return reserviert.Contains(Schluessel(n))||neu&&spaeterReserviert.Contains(Schluessel(n))?"Dieser Name gehört einer Figur der Geschichte.":null;
 }
 public string Fehler(){
  if(version==0)return null;if(version<1||version>Version)return "Fassung "+version;
  bool F(float a,float lo,float hi)=>a>=lo&&a<=hi;
  if(haut<0||haut>=HautNamen.Length||haar<0||haar>=HaarNamen.Length||auge<0||auge>=AugenNamen.Length||frisur<0||frisur>=FrisurNamen.Length)return "Auswahl";
  if(!F(sprossen,0,1)||!F(groesse,-1,1))return "Maße";
  if(volk<0||volk>=Figurform.VolkNamen.Length||bart<0||bart>=BartNamen.Length||narbe<0||narbe>=NarbenNamen.Length||tracht<0||tracht>=TrachtNamen.Length||stimme<0||stimme>=Figurstimme.Anzahl||!F(stimmlage,-1,1)||!Figurform.Gueltig(form)||!Merkmale.Gueltig(this))return "Gestalt";
  return string.IsNullOrEmpty(name)?null:NameFehler(name,false);
 }
 public float Mass=>1+MaxGroesse*Mathf.Clamp(groesse,-1,1);
 public Color Haarfarbe(Color vorlage)=>haar==0?vorlage:Daten.Farbe(haarton[haar]).linear;
 // Setzt nur Farbwerte; Stoffe der Kleidung lesen keinen davon.
 // Narben in Bindehaltung: Anfang und Ende je Kopfart (links ist die linke Seite der Figur, also -x).
 static readonly Vector3 kopfort=new Vector3(0,1.6775f,.0228f);
 static readonly Vector3[,] narbenFrau={{new Vector3(-37,-2,86),new Vector3(-50,-26,70)},{new Vector3(27,60,99),new Vector3(35,39,94)},{new Vector3(9,-52,100),new Vector3(15,-67,92)},{new Vector3(-9,19,104),new Vector3(10,13,106)}};
 static readonly Vector3[,] narbenMann={{new Vector3(-42,-14,106),new Vector3(-58,-46,86)},{new Vector3(30,48,120),new Vector3(39,24,112)},{new Vector3(10,-74,124),new Vector3(17,-94,114)},{new Vector3(-10,4,126),new Vector3(11,-3,129)}};
 public void Toenen(Material m,Color haarVorlage,bool mann=false){
  Vector4 na=default,nb=default;
  if(narbe>0){var o=mann?narbenMann:narbenFrau;Vector3 a0=kopfort+o[narbe-1,0]*.001f,b0=kopfort+o[narbe-1,1]*.001f;na=new Vector4(a0.x,a0.y,a0.z,.0017f);nb=new Vector4(b0.x,b0.y,b0.z,1);}
  Merkmale.Toenen(m,this,mann);
  m.SetVector("_NarbeA",na);m.SetVector("_NarbeB",nb);
  var h=hautton[haut];m.SetVector("_Hautton",new Vector4(h.r,h.g,h.b,haut==0?0:1));
  var a=Daten.Farbe(augenton[auge]).linear;m.SetVector("_Augenton",new Vector4(a.r,a.g,a.b,auge==0?0:1));
  m.SetFloat("_Sprossen",sprossen);m.SetVector("_Haar",(Vector4)Haarfarbe(haarVorlage));
 }
 public void Zufall(System.Random r,bool[] fest){
  version=Version;
  if(!fest[0])haut=r.Next(HautNamen.Length);if(!fest[1])haar=r.Next(HaarNamen.Length);if(!fest[2])auge=r.Next(AugenNamen.Length);
  if(!fest[3])frisur=r.Next(FrisurNamen.Length);if(!fest[4])sprossen=r.Next(3)==0?(float)r.NextDouble():0;if(!fest[5])groesse=(float)(r.NextDouble()*2-1);
 }
}
// Rückgängig und Wiederholen: jeder Schritt ein ganzer Stand, höchstens 64.
public sealed class FigurVerlauf {
 readonly List<Eigenfigur> stand=new List<Eigenfigur>();int ort;
 public FigurVerlauf(Eigenfigur a){stand.Add(a.Kopie());}
 public bool Zurueck=>ort>0;public bool Vor=>ort<stand.Count-1;public Eigenfigur Jetzt=>stand[ort].Kopie();
 public void Merke(Eigenfigur a){if(stand[ort].Gleich(a))return;stand.RemoveRange(ort+1,stand.Count-ort-1);stand.Add(a.Kopie());if(stand.Count>64)stand.RemoveAt(0);ort=stand.Count-1;}
 public Eigenfigur Schritt(int d){ort=Mathf.Clamp(ort+d,0,stand.Count-1);return Jetzt;}
}
}
