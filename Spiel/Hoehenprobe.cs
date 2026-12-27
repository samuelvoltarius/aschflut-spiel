using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using UnityEngine;
namespace Aschflut {
// --hoehenprobe: Die schnelle Bodenhöhe (O169) muss bis aufs letzte Bit gleich der alten sein. Im Dorf, an der Straße, am Rand des Bestands und draußen.
public partial class Ablauf {
 IEnumerator Hoehenprobe(){
  Bereit();ZumTitel();Bildgang(.01f);yield return null;var de=CultureInfo.InvariantCulture;
  var f=new Fahrt(0,0,2,6088227);Einschiffen(f);yield return null;var markt=f.MarktPosition(0);var g=f.g;
  void Alt(bool an){Weltmodell.hoeheAlt=an;Strassenbau.ohneUmriss=an;}
  foreach(var (name,mitte,weit) in new[]{("Markt",markt,new Vector2(20,20)),("Strasse",new Vector2(23,157),new Vector2(60,115)),("Bestand",Vector2.zero,new Vector2(260,260)),("Rand 250",new Vector2(250,0),new Vector2(4,300)),("draussen",Vector2.zero,new Vector2(1500,1500))}){
   var z=new System.Random(7);int n=name=="Bestand"||name=="draussen"?20000:40000;var p=new Vector2[n];for(int i=0;i<n;i++)p[i]=mitte+new Vector2((float)(z.NextDouble()*2-1)*weit.x,(float)(z.NextDouble()*2-1)*weit.y);
   var a=new float[n];var b=new float[n];var c=new float[n];var d=new float[n];
   Alt(true);var u=Stopwatch.StartNew();for(int i=0;i<n;i++)a[i]=g.Hoehe(p[i]);double ta=u.Elapsed.TotalMilliseconds;for(int i=0;i<n;i++)c[i]=g.strasse.Strassenmaske(p[i]);yield return null;
   Alt(false);u.Restart();for(int i=0;i<n;i++)b[i]=g.Hoehe(p[i]);double tb=u.Elapsed.TotalMilliseconds;for(int i=0;i<n;i++)d[i]=g.strasse.Strassenmaske(p[i]);yield return null;
   int anders=0,maske=0,ungueltig=0;float groesst=0;for(int i=0;i<n;i++){if(!float.IsFinite(b[i]))ungueltig++;if(BitConverter.SingleToInt32Bits(a[i])!=BitConverter.SingleToInt32Bits(b[i])){anders++;groesst=Mathf.Max(groesst,Mathf.Abs(a[i]-b[i]));}if(c[i]!=d[i])maske++;}
   Log(string.Format(de,"HOEHE | {0}: {1} Punkte, anders {2} (groesste {3:R} m), Strassenmaske anders {4}, ungueltig {5}; alt {6:F3} us, neu {7:F3} us je Abfrage",name,n,anders,groesst,maske,ungueltig,ta*1000/n,tb*1000/n));
   Check(anders==0&&maske==0&&ungueltig==0,"Bodenhöhe geändert: "+name);
  }
  Log("Hoehenprobe OK");Application.Quit(0);
 }
}
}
