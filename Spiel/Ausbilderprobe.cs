using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// O181: --ausbilderprobe. Stehen Ausbilder und Dorfdienste bei Tag und bei Nacht frei, auch gemessen am Gezeichneten? Dazu das Lagerfeuer: Man geht nicht
// hindurch, und wer nach einem alten Spielstand daneben oder darin steht, kommt heraus.
public partial class Ablauf {
 IEnumerator Ausbilderprobe(){
  var c=CultureInfo.InvariantCulture;string Z(float x)=>x.ToString("F2",c);int fehler=0;void Soll(bool ok,string t){if(!ok)fehler++;Log("AUSBILDER | "+(ok?"ok":"FEHLER")+" | "+t);}
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);
  var feuer=new Vector2(Gebiet.Feuerring.x,Gebiet.Feuerring.y);var figuren=new Dictionary<Transform,string>();var karren=new Dictionary<Transform,string>();var dinge=new List<Renderer>();
  foreach(float stunde in new[]{11f,4.5f}){
   f.p.ort=f.g.altar.P;f.DorfProbeUhr(stunde);for(int i=0;i<40;i++){f.p.hueter=1;f.k.gegner.Clear();f.Tick(.05f);}InsBild(.016f,true);DorfAufbauen(f);yield return null;
   var orte=new List<(string name,Vector2 ort,Vector2 blick)>();
   foreach(int i in f.AusbilderSichtbar().ToArray()){bool nacht,geht;Vector2 o,b;if(i>=Dorfdienste.Ab)f.DienstStand(i-Dorfdienste.Ab,out nacht,out o,out b,out geht);else f.AusbilderStand(i,out nacht,out o,out b,out geht);
    orte.Add(((i>=Dorfdienste.Ab?Dorfdienste.Alle[i-Dorfdienste.Ab].Name[nacht?1:0]:nacht?Dorfdienste.NachtName[i]:Klassentafel.Alle[i].Ausbilder.Name),o,b));}
   Soll(orte.Count>0,orte.Count+" Personen um "+stunde+" Uhr");
   KoerperOrdnen(figuren,karren,dinge);cam.cullingMask|=1<<WerkEbene|1<<KarrenEbene|1<<FigurEbene;
   var gemessen=new float[orte.Count];var blick=new Koerperblick(~((1<<28)|(1<<FigurEbene)|(1<<KarrenEbene)|(1<<5)|(1<<2)));Wiese.Ausgeblendet=true;var weg=f.LeuteWeg();
   for(int n=0;n<orte.Count;n++){int m=n;var s=f.g.Szene(orte[n].ort);blick.Umschau(s);hain.Sicht(blick.kamera);Dinge.Tick(blick.kamera);foreach(var d in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back})blick.Schnitt(s-d*.16f,d,.32f,.3f,1.65f,.32f,r=>gemessen[m]=Max(gemessen[m],Koerperblick.Mittel(r,0,32)));}
   blick.Lesen();blick.Dispose();foreach(var o in weg)if(o)o.SetActive(true);Wiese.Ausgeblendet=false;
   for(int n=0;n<orte.Count;n++){var o=orte[n];string sperre=f.g.Sperrursache(o.ort,.34f);if(f.FestGezeichnet(o.ort))sperre+="+Geraet";float ab=Vector2.Distance(o.ort,feuer)-Gebiet.Feuerring.z;float nah=9;for(int m=0;m<orte.Count;m++)if(m!=n)nah=Min(nah,Vector2.Distance(orte[m].ort,o.ort));
    Soll(sperre==""&&ab>.3f&&gemessen[n]<.05f&&nah>.9f,stunde+" Uhr "+o.name+" bei "+Z(o.ort.x)+"/"+Z(o.ort.y)+", Steinring "+Z(ab)+" m, Sichtbares im Körper "+Z(gemessen[n])+", nächste Person "+Z(nah)+(sperre==""?"":", Sperre "+sperre));}
   for(int n=0;n<orte.Count;n++){var o=orte[n];var zu=o.blick.sqrMagnitude>.01f?o.blick.normalized:Vector2.up;f.p.ort=f.g.Nahe(o.ort+zu*2.6f,.36f,true,o.ort);f.p.winkel=Fahrt.Winkel(o.ort-f.p.ort);
    for(int i=0;i<5;i++){f.p.hueter=1;f.k.gegner.Clear();f.Tick(.016f);InsBild(.016f,i==0);yield return null;}
    var s=f.g.Szene(o.ort);var v=new Vector3(zu.x,0,-zu.y);float fov=cam.fieldOfView;cam.fieldOfView=50;cam.transform.position=s+v*3.6f+Vector3.Cross(Vector3.up,v)*1.4f+Vector3.up*1.9f;cam.transform.LookAt(s+Vector3.up*.7f);yield return null;Foto((stunde>6?"tag_":"nacht_")+o.name+".jpg",960,600);cam.fieldOfView=fov;}
  }
  // Schichtwechsel: Um 21 und um 6 Uhr gehen alle durch dieselbe Tür.
  foreach(float stunde in new[]{21f,6f}){f.DorfProbeUhr(stunde);float beginn=f.k.zeit,engste=9;string wer="";int paare=0;
   for(float t=0;t<80;t+=.2f){f.k.zeit=beginn+t;var l=new List<(Vector2 p,string n)>();foreach(int i in f.AusbilderSichtbar().ToArray()){bool nacht,geht;Vector2 o,b;if(i>=Dorfdienste.Ab)f.DienstStand(i-Dorfdienste.Ab,out nacht,out o,out b,out geht);else f.AusbilderStand(i,out nacht,out o,out b,out geht);l.Add((o,i+(nacht?"n":"t")+(geht?"g":"")));}
    for(int a=0;a<l.Count;a++)for(int b=a+1;b<l.Count;b++){float d=Vector2.Distance(l[a].p,l[b].p);if(d<.5f)paare++;if(d<engste){engste=d;wer=l[a].n+"/"+l[b].n+" nach "+Z(t)+" s bei "+Z(l[a].p.x)+"/"+Z(l[a].p.y);}}}
   f.k.zeit=beginn;Soll(paare==0,"Schichtwechsel "+stunde+" Uhr: engste Begegnung "+Z(engste)+" m ("+wer+"), "+paare+" Messungen unter 0,5 m");}
  // Das Lagerfeuer für die Spielfigur.
  int start=0,fest=0,drin=0;for(float x=-2.4f;x<=2.4f;x+=.15f)for(float y=-2.4f;y<=2.4f;y+=.15f){var q=feuer+new Vector2(x,y);bool frei=f.g.Frei(q,.341f,true,true);if(frei&&(q-feuer).magnitude<Gebiet.Feuerring.z+.33f)drin++;start++;
   // Freie Stelle: selbst herausgehen. Gesperrte: der Spielstand rückt beim Laden auf den nächsten freien Punkt, von dort muss es weitergehen.
   var von=frei?q:f.g.Nahe(q,.342f,true,f.g.altar.P,wasser:true);bool raus=false;for(int r=0;r<24&&!raus;r++){var p=von;for(int i=0;i<60&&!raus;i++){p=f.g.Gehe(p,Fahrt.Richtung(r*PI/12)*.1f,.341f,true,true);raus=(p-feuer).magnitude>3.3f;}}if(!raus){if(fest<40)Log("AUSBILDER | fest "+Z(q.x)+"/"+Z(q.y)+(frei?" frei":" gesperrt, von "+Z(von.x)+"/"+Z(von.y)));fest++;}}
  Soll(drin==0,"Niemand steht im Steinring, "+drin+" freie Punkte");Soll(fest==0,"Vom Feuer kommt man überall weg: "+fest+" von "+start+" Punkten fest");
  var quer=feuer+new Vector2(-3,-.2f);var lauf=quer;float nahe=9;for(int i=0;i<80;i++){lauf=f.g.Gehe(lauf,Vector2.right*.1f,.341f,true,true);nahe=Min(nahe,(lauf-feuer).magnitude);}Soll(nahe>Gebiet.Feuerring.z+.33f,"Geradeaus aufs Feuer zu: kleinster Abstand zur Mitte "+Z(nahe)+" m");
  Log("AUSBILDER | Ende, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
