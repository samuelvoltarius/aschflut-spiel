using System.Collections;using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
namespace Aschflut {
// Messreihe --kettenjahr --jahresreihe: je Wetter und Regelstand zwölf Jahre ohne Szene. Ein einzelnes Jahr schwankt um 10 bis 20 Hungertage
// und taugt deshalb nicht als Vergleich. Die Läufe beginnen um je 22 Minuten versetzt, und Katzen laufen zu anderen Zeiten fort (MausRegel.Salz).
public partial class Ablauf {
 // --flutpause (O108): Die Leute stehen während der Aschflut auf der Anhöhe. Gebaut waren 790 s alle 5640 s (wirt-177, wirt-181).
 // Bäcker, Müller, Schmied und Schneider ab dem Höchststand (nach 370 s) zurückzuschicken half nicht (wirt-177).
 // (fort, Runde) in Sekunden, eine Zeile je Fall der Messreihe. Runde = Abstand von Beginn zu Beginn.
 static readonly (float fort,float runde)[] FlutFall={(0,5280),(350,5280),(240,5280),(350,8400),(350,11400)};
 IEnumerator Jahresreihe(string text){
  const int n=12;var de=CultureInfo.InvariantCulture;int fehler=0;
  bool flut=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--flutpause")>=0;
  var faelle=flut?new[]{(0,"ohne Flut"),(0,"350 s fort alle 5280 s"),(0,"240 s fort alle 5280 s"),(0,"350 s fort alle 8400 s"),(0,"350 s fort alle 11400 s")}:new[]{(3,"ohne Anschreiben, ohne Schneider"),(2,"mit Anschreiben, ohne Schneider"),(4,"mit Schneider, ohne Imker und Gerber"),(0,"mit Schneider, Imker und Gerber")};
  // --nurnass: nur das verregnete Jahr mit und ohne Imker und Gerber, für schnelle Vergleiche
  bool nurnass=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--nurnass")>=0;if(nurnass)faelle=new[]{(4,"ohne Imker und Gerber"),(0,"mit Imker und Gerber")};
  foreach(int art in nurnass?new[]{2}:new[]{0,1,2})for(int fall=0;fall<faelle.Length;fall++){var (versuch,name)=faelle[fall];var wer=new float[KettenRegel.Anzahl];var geldArm=new float[KettenRegel.Anzahl];float leer=0;var zeit=new float[4];float lehr=0;var konto=new float[KettenRegel.Anzahl];
   float hunger=0,quadrat=0,brot=0,fisch=0,genaeht=0,behelf=0,hanf=0,garn=0,leder=0,sehne=0,geld=0,netz=0;int schlimm=0;float neue=0,honig=0,wachs=0;
   for(int salz=0;salz<n;salz++){
    MausRegel.Salz=salz*100;var x=new Fahrt(0,0,2,stand:JsonUtility.FromJson<Chronik>(text));x.KetteFern=true;x.KetteVersuch=versuch;if((versuch&4)!=0||versuch>1)x.KetteOhneNachzug();var w=x.Wirtschaft.buch;var vor=new bool[KettenRegel.Anzahl];int hier=0;
    for(int i=0;i<salz*9;i++)x.KetteFernlauf(.5f,new Vector4(0,14,0,2)); // versetzter Beginn, höchstens vier Stunden
    for(float t=0;t<48*TalfaunaTal.TagLaenge;t+=.5f){
     int b=w.Tag;for(int i=0;i<KettenRegel.Anzahl;i++)vor[i]=x.Dorfkette.leute[i].hungerTage>0;float z=x.k.zeit;Wetterlauf.Bei(z,out _,out float regen,out _,out _);float r=art==1?0:art==2?.55f:regen;
     if(flut&&fall>0){var (fort,runde)=FlutFall[fall];x.KetteRuht=Mathf.Repeat(t+salz*(runde/n),runde)<fort?2:0;}
     x.KetteFernlauf(.5f,new Vector4(r,12+Weltzeit.Saisonwaerme(z)-2*r,r>.8f?.8f:0,art==1?6:2+10*r));
     if(w.Tag>b){for(int i=0;i<KettenRegel.Anzahl;i++)if(i!=4&&vor[i]){hier++;wer[i]++;zeit[(int)Weltzeit.Zeit(x.k.zeit)]++;int da=0;foreach(var s in Fahrt.KetteSpeisen)da+=w.Frei(Fahrt.KetteSpeiseBei(s),s);if(da==0)leer++;else if(w.Geld(KettenRegel.Personen[i])+w.Geld(KettenRegel.Betriebe[i])<9)geldArm[i]++;if(i>=7)neue++;}if(x.KetteDefekt(Fahrt.GeraetNetz))netz++;lehr+=x.Dorfkette.lehrlinge.Count;}
    }
    for(int i=0;i<KettenRegel.Anzahl;i++)konto[i]+=w.Geld(KettenRegel.Betriebe[i]);
    string bilanz=w.Bilanz();if(bilanz!=null){fehler++;Log("ABWEICHUNG | JAHRESREIHE | "+bilanz);}
    var sn=x.Schneider;if(!Fahrt.SchneiderGueltig(sn)){fehler++;Log("ABWEICHUNG | JAHRESREIHE | Stand des Schneiders ungültig");}
    hunger+=hier;quadrat+=hier*hier;schlimm=Mathf.Max(schlimm,hier);brot+=w.Zugang("brot");fisch+=w.Zugang("fisch");genaeht+=sn.genaeht;behelf+=sn.behelf;hanf+=w.Zugang("hanf");garn+=w.Zugang("garn");leder+=w.Zugang("leder");honig+=w.Zugang("honig");wachs+=w.Zugang("wachs");sehne+=w.Zugang("sehne");geld+=w.Geld(SchneiderRegel.Konto);
    if(salz%3==2)yield return null;
   }
   string M(float v)=>(v/n).ToString("F1",de);float m=hunger/n;
   Log("JAHRESREIHE | "+new[]{"wechselhaft","trocken","nass"}[art]+" | "+name+" | Hungertage "+M(hunger)+" ± "+Mathf.Sqrt(Mathf.Max(0,quadrat/n-m*m)).ToString("F1",de)+" (davon Imker und Gerber "+M(neue)+", höchstens "+schlimm+"), Brot "+M(brot)+", Fisch "+M(fisch)+", Tage mit gerissenem Netz "+M(netz)+(versuch==0?" | geflickt "+M(genaeht)+", notdürftig "+M(behelf)+", Hanf "+M(hanf)+", Garn "+M(garn)+", Leder "+M(leder)+", Honig "+M(honig)+", Wachs "+M(wachs)+", Sehne "+M(sehne)+", Kasse "+M(geld):""));var teile=new List<string>();for(int i=0;i<KettenRegel.Anzahl;i++)teile.Add(KettenRegel.Ortsname[i]+" "+M(wer[i])+" (ohne Geld "+M(geldArm[i])+", Konto "+M(konto[i])+")");Log("JAHRESREIHE | Wer hungert | "+string.Join(", ",teile)+" | Speicher leer "+M(leer)+" | je Zeit "+string.Join("/",System.Array.ConvertAll(zeit,M))+" | Lehrlingstage "+M(lehr));
  }
  MausRegel.Salz=0;Log("JAHRESREIHE | Ende, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
