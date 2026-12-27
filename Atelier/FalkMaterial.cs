using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// The skinned traveller uses OBJ UVs for the face and an additional
// three metric coordinates on clothing and hair. Shared atlases remain
// owned by Resources and are not destroyed by a departing actor.
public sealed class FalkMaterial:IDisposable {
 readonly List<Material> alle=new List<Material>();
 public FalkMaterial(GameObject figur){
  var shader=Daten.Effekt("Figur");if(!shader)throw new InvalidOperationException("Figur-Shader fehlt");
  var teile=new Dictionary<string,Material>();
  foreach(var r in figur.GetComponentsInChildren<Renderer>(true)){
   if(r.name.StartsWith("Satz_",StringComparison.Ordinal))r.enabled=false;
   var alt=r.sharedMaterials;var neu=new Material[alt.Length];
   for(int i=0;i<alt.Length;i++){
    string n=alt[i]?alt[i].name:r.name;int art=Teil(n);Material m;
    if(!teile.TryGetValue(n,out m)){
     m=new Material(shader){name="Falk · "+n};m.SetInt("_Art",art);
     m.SetColor("_Farbe",Daten.Farbe(Ton(n,art)).linear);m.SetFloat("_EigenerHalt",1);
     if(art==50){
      m.SetTexture("_Teint",Karte("Farbe"));m.SetTexture("_Spitze",Karte("Relief"));m.SetTexture("_FalkGlanz",Karte("Glanz"));
     }
     teile.Add(n,m);alle.Add(m);
    }
    neu[i]=m;
   }
   r.sharedMaterials=neu;
  }
 }
 // Schaft der Wanderstiefel in eigener Farbe; das Sattelleder von Gurt und Armschienen bleibt.
 public void Stiefel(GameObject figur,int ton){
  if(ton<=0)return;
  foreach(var r in figur.GetComponentsInChildren<Renderer>(true)){
   if(r.name!="Fahrtbein_Wanderstiefel")continue;var teile=r.sharedMaterials;
   for(int i=0;i<teile.Length;i++)if(teile[i]&&teile[i].name.Contains("Sattelleder")){var m=new Material(teile[i]){name="Falk · Stiefelschaft"};m.SetColor("_Farbe",Daten.Farbe(ton).linear);alle.Add(m);teile[i]=m;}
   r.sharedMaterials=teile;
  }
 }
 static Texture2D Karte(string stufe){
  var bild=Resources.Load<Texture2D>("Besetzung/Falk/"+stufe);
  if(!bild)throw new InvalidOperationException("Falk benötigt die Materialkarte "+stufe);
  return bild;
 }
 static int Teil(string n){
  if(n.Contains("Iris"))return 52;if(n.Contains("Augen"))return 51;
  if(n.Contains("Haut")||n.Contains("Gesicht"))return 50;
  if(n.Contains("Haar")||n.Contains("Braue"))return 53;
  if(n.Contains("Wams")||n.Contains("Tunika"))return 54;
  if(n.Contains("Hose"))return 55;
  if(n.Contains("Lederpanzer")||n.Contains("Brustpanzer"))return 56;
  if(n.Contains("Guertel"))return 57;if(n.Contains("Eisen"))return 58;
  return 59;
 }
 static int Ton(string n,int art){
  if(n.Contains("_Nacht"))return 0x343D4C;
  if(n.Contains("_Blank"))return 0x828B92;
  if(n.Contains("_Rotguss"))return 0xB45D37;
  if(n.Contains("_Kohle"))return 0x2A2424;
  if(n.Contains("_Tinte"))return 0x19334D;
  if(n.Contains("_See"))return 0x225965;
  if(n.Contains("_Silber"))return 0xB8C0BE;
  if(n.Contains("_Farn"))return 0x244731;
  if(n.Contains("_Kastanie"))return 0x663B26;
  if(n.Contains("_Tanne"))return 0x2B4434;
  if(n.Contains("_Granat"))return 0xBE3622;
  if(n.Contains("_Lapis"))return 0x21849C;
  if(n.Contains("_Mondlicht"))return 0xCFA977;
  if(n.Contains("_Karmesin"))return 0x712A29;
  if(n.Contains("Wams_Krapp"))return 0x692C2B;
  if(n.Contains("Wams_Innen"))return 0x2B1718;
  if(n.Contains("Moosachat"))return 0x227666;
  if(n.Contains("Moos"))return 0x223631;
  if(n.Contains("Gewebt"))return 0x9C7044;
  if(n.Contains("Sand"))return 0x876B50;
  if(n.Contains("Messing"))return 0xB67F3B;
  if(n.Contains("Gold"))return 0xDFA85F;
  if(n.Contains("Bronze"))return 0x855627;
  if(n.Contains("Sattelleder"))return 0x623622;
  if(n.Contains("Kante"))return 0x301A10;
  if(n.Contains("Haar_Licht"))return 0x40291C;
  if(n.Contains("Haar_Schatten"))return 0x160F0D;
  if(n.Contains("Braue"))return 0x211511;
  return Farbe(art);
 }
 static int Farbe(int art){
  switch(art){
   case 53:return 0x281B16;
   case 54:return 0x3B4841;
   case 55:return 0x332D29;
   case 56:return 0x4D2B1D;
   case 57:return 0x36211A;
   case 58:return 0x62584F;
   default:return 0x2F201A;
  }
 }
 public void Profil(int nr){
  foreach(var m in alle){
   int art=m.GetInt("_Art");
   if(m.HasProperty("_ReiseKopf"))m.SetFloat("_ReiseKopf",nr-3);
   if(art!=53)continue;
   string n=m.name;int ton=Ton(n,art);
   if(nr!=3){
    bool licht=n.Contains("Haar_Licht"),dunkel=n.Contains("Haar_Schatten"),braue=n.Contains("Braue");
    ton=nr==4?braue?0x251E1A:licht?0x443832:dunkel?0x0C0D12:0x1B181B:
     braue?0x3E322C:licht?0x8B7B6A:dunkel?0x312925:0x594B40;
   }
   m.SetColor("_Farbe",Daten.Farbe(ton).linear);
  }
 }
 // Eigene Haarfarbe: Strähnenlichter heller, Tiefen und Brauen dunkler wie bei den Vorlagen.
 // Haut, Augen, Sommersprossen und Narbe der eigenen Figur; die Haarfarbe setzt Haar().
 public void Eigen(Eigenfigur g){foreach(var m in alle){int art=m.GetInt("_Art");if(art==50||art==52)g.Toenen(m,default,true);if(art==50)m.SetFloat("_Halsnaht",g.Leer?0:1);}}
 public void Bartansatz(bool an){foreach(var m in alle)if(m.GetInt("_Art")==50)m.SetFloat("_Bartansatz",an?1:0);}
 public void Startstoff(int nr){foreach(var m in alle){int art=m.GetInt("_Art");if(art==54)m.SetFloat("_Startmuster",nr);}}
 public void Haar(Color c){
  foreach(var m in alle)if(m.GetInt("_Art")==53){float k=m.name.Contains("Haar_Licht")?1.7f:m.name.Contains("Haar_Schatten")?.38f:m.name.Contains("Braue")?.72f:1;m.SetColor("_Farbe",new Color(c.r*k,c.g*k,c.b*k,1));}
 }
 Zunftstand tuch;
 public void Zunft(Zunftstand z){if(z.Gleich(tuch))return;tuch=z;foreach(var m in alle)if(m.GetInt("_Art")>=54)Zunfttuch.Setze(m,z);}
 public void Dispose(){foreach(var m in alle)if(m)UnityEngine.Object.Destroy(m);alle.Clear();}
}
}
