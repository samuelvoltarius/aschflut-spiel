using System;
using UnityEngine;
namespace Aschflut {
// Zeichen im Gesicht, Merkmale des Volkes, Schmuck und Haltung einer eigenen Figur (O34). Reiner Aussehenswert.
// Die Reihenfolge der Listen steht im Spielstand und in Server/gestalt.py; Neues nur hinten anhängen.
public static class Merkmale {
 public static readonly string[] ZeichenNamen={"Keines","Augenband","Wangenzüge","Kinnlinien","Stirnsichel","Flutwellen","Punktreihe"},
  ZeichentonNamen={"Asche","Krapp","Indigo","Kalk","Kupfer"},
  OhrNamen={"Vorlage","Ohne","Stecker","Ringe","Tropfen"},
  StirnNamen={"Ohne","Stirnreif","Reif mit Stein","Lederband"},
  MetallNamen={"Gold","Silber","Bronze","Eisen"},
  HaltungNamen={"Vorlage","Aufrecht","Stolz","Lässig","Gebeugt"},
  // Je Volk vier Stellen; die Nummer in der Gestalt zählt nur innerhalb des eigenen Volkes.
  MerkmalNamen={"Keines","Muttermal","Rote Wangen","Sonnenbraun","Keines","Steinadern","Rußlider","Ahnenrune","Keines","Blattadern","Sternsprenkel","Mondschimmer"};
 public const int JeVolk=4;
 public static readonly string[] HaltungText={"Du stehst, wie du immer gestanden hast.","Rücken gerade, Blick nach vorn.","Brust heraus, Kinn hoch.","Das Gewicht auf einer Seite, die Schultern locker.","Die Schultern nach vorn, der Blick am Boden."};
 static readonly int[] ton={0x1C1A1C,0x7A1F18,0x1F2E5C,0xE4DCCB,0x9A5526},metall={0xC9963F,0xB9C0C6,0x8A5A30,0x3E4147},stein={0x9E1F2B,0x2B5FA8,0xC77A1E,0x2E7A5A};
 public static string[] VomVolk(int volk){var a=new string[JeVolk];Array.Copy(MerkmalNamen,volk*JeVolk,a,0,JeVolk);return a;}
 public static Color Ton(int i)=>Daten.Farbe(ton[i]);public static Color Metall(int i)=>Daten.Farbe(metall[i]);public static Color Stein(int i)=>Daten.Farbe(stein[i]);
 public static bool Gueltig(Eigenfigur g){bool F(int w,int n)=>w>=0&&w<n;
  return F(g.zeichen,ZeichenNamen.Length)&&F(g.zeichenton,ton.Length)&&F(g.merkmal,JeVolk)&&F(g.ohr,OhrNamen.Length)&&F(g.stirn,StirnNamen.Length)&&F(g.metall,metall.Length)&&F(g.haltung,HaltungNamen.Length);}
 public static bool Gleich(Eigenfigur a,Eigenfigur b)=>a.zeichen==b.zeichen&&a.zeichenton==b.zeichenton&&a.merkmal==b.merkmal&&a.ohr==b.ohr&&a.stirn==b.stirn&&a.metall==b.metall&&a.haltung==b.haltung;
 // Bindehaltung in Metern: Mund und Augen der beiden Kopfarten geben Ort und Größe der Zeichnung vor.
 public static void Toenen(Material m,Eigenfigur g,bool mann){
  m.SetVector("_Zeichen",new Vector4(g.zeichen,g.merkmal==0?0:Mathf.Clamp(g.volk,0,2)*JeVolk+g.merkmal,mann?1.6255f:1.6495f,mann?.0715f:.060f));
  var c=Ton(g.zeichenton).linear;m.SetVector("_Zeichenton",new Vector4(c.r,c.g,c.b,g.zeichenton==3?.80f:.86f));
 }
}
}
