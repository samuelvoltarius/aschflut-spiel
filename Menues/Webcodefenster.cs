using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Kopplungscode für die Website: Wer ihn dort eingibt, verbindet diese Figur mit dem eigenen Konto. Der Server gibt ihn aus, er steht in keinem Protokoll.
public partial class Ablauf {
 string webcode="";float webcodeBis;
 void WebcodeOeffnen(){Fenster("webcode");hilfeMeldung="";if(webcode==""||Time.realtimeSinceStartup>=webcodeBis)WebcodeHolen();}
 void WebcodeHolen(){
   webcode="";hilfeMeldung="";
   HilfeSende("webcode",NetzJson("webcode"),s=>{int i=s==null?-1:s.TrimEnd().LastIndexOf(' ');webcode=i<0?"":HilfeText(s.TrimEnd().Substring(i+1),20);webcodeBis=Time.realtimeSinceStartup+600;});
 }
 void WebcodeSeite(){
   const float B=760,H=440;float x=Platte("Gemeinsame Welt","Mit der Website verbinden",B,H,out var y)+36;float b=B-72;y+=122;
   y=u.Absatz("Gib diesen Code auf der Website bei deinen Figuren ein. Danach gehört diese Figur zu deinem Konto.",x,y,b,16,Text)+6;
   float rest=webcodeBis-Time.realtimeSinceStartup;bool da=webcode!=""&&rest>0;
   u.Mulde(x,y,b,104,.8f,da?Gold:Stil.Bronze,da?.8f:.4f);
   u.Wort(da?webcode:hilfeOffen!=null||hilfeAus.Count>0?"Einen Augenblick …":hilfeMeldung!=""?"Kein Code":"Abgelaufen",x+b*.5f,y+44,da?38:22,da?Elfen:Grau,1,1,da?3:0);
   if(da)u.Wort("Noch "+FloorToInt(rest/60)+":"+FloorToInt(rest%60).ToString("00")+" Minuten gültig",x+b*.5f,y+84,14,Grau,0,1);
   y+=118;HilfeFuss(x,y+8,b);
   float k=(b-24)/3,ky=(u.h+H)*.5f-70;
   if(u.Knopf("Kopieren",x,ky,k,44,false,da)){GUIUtility.systemCopyBuffer=webcode;HilfeSage("Der Code liegt in der Zwischenablage.");}
   if(u.Knopf("Neuer Code",x+k+12,ky,k,44,false,HilfeFrei))WebcodeHolen();
   if(u.Knopf("Zurück",x+2*(k+12),ky,k,44,true))HilfeZurueck();
 }
}
}
