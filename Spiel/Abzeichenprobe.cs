using System;
using System.Collections;
using UnityEngine;
namespace Aschflut {
// --abzeichenprobe [--teil beruf,beruf]: Regeln aller Berufsabzeichen (Werkzeichen, Werkschurz, Werkmuetze) und Bilder der Dorfleute im Netzspiel.
// Ohne --teil die sechs neuen Berufe, je Frau und Mann; ein Bild von der ganzen Figur, eins vom Gürtel, beim Mann eins vom Kopf.
public partial class Ablauf {
 IEnumerator Abzeichenprobe(){
  int fehler=0;void Soll(bool ok,string t){Log((ok?"ok | ":"ABWEICHUNG | ")+"ABZEICHEN | "+t);if(!ok)fehler++;}
  Bereit();ton.stumm=true;
  var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);
  f.DorfWetter=()=>new Vector4(0,16,0,1);f.DorfProbeUhr(11);for(int i=0;i<20;i++)f.Tick(.05f);InsBild(.016f,true);Mitspieler(.016f);yield return null;
  foreach(var (name,pruefen) in new (string,Func<string>)[]{("Werkzeichen",Werkzeichen.Pruefen),("Werkschurz",Werkschurz.Pruefen),("Werkmuetze",()=>Werkmuetze.Pruefen(f.Auslagenstoff()))}){
   string t;try{t=pruefen();Soll(true,t);}catch(Exception ex){Soll(false,name+": "+ex.Message);}
   yield return null;
  }
  f.NetzAuge=cam;f.NetzbildVorbereiten();f.NetzSichtlinie=null;versteckt=true;
  var platz=f.g.Nahe(f.p.ort+new Vector2(5,4),1.4f,true,f.p.ort);int id=7100;
  foreach(string beruf in Arg("--teil","wirt,koch,wache,alchemist,imker,gerber").Split(',')){
   foreach(string form in new[]{"w","m"}){
    var n=new NetzFigur{id=++id,name=beruf,form=form,art="bewohner",beruf=beruf,hp=100,maxhp=100,aktion="ruhe",x=platz.x,z=platz.y,blick=0};var alle=new[]{n};
    // Die Kamera steht vor der Figur, damit sie als nah gilt und das ganze Modell bekommt.
    f.p.ort=platz+new Vector2(0,-3);InsBild(.016f,true);
    for(int i=0;i<24;i++){f.NetzbildAktualisieren(alle,int.MinValue,.033f);yield return null;}
    var t=f.NetzbildOrt(n.id);Soll(t,beruf+" "+form+" steht als ganzes Modell");if(!t)continue;
    int zeichen=0;foreach(var r in t.GetComponentsInChildren<Transform>())if(r.name.StartsWith("Werkzeichen · ")||r.name.StartsWith("Werkschurz · ")||r.name.StartsWith("Werkmuetze · "))zeichen++;
    Soll(zeichen==(form=="w"?1:beruf=="bau"||beruf=="handel"||beruf=="schreiber"?2:3),beruf+" "+form+" trägt "+zeichen+" Abzeichen");
    void Bild(string was,float hoehe,float abstand,float dreh,float weite){cam.fieldOfView=weite;var ziel=t.position+Vector3.up*hoehe;cam.transform.position=ziel+Quaternion.Euler(0,dreh,0)*t.forward*abstand+Vector3.up*.12f*abstand;cam.transform.LookAt(ziel);meldung=null;Foto("abzeichen_"+beruf+"_"+form+"_"+was,640,800);}
    Bild("ganz",.95f,4.2f,14,29);Bild("gurt",.93f,1.9f,24,22);if(form=="m"){Bild("kopf",1.72f,1.5f,22,20);Bild("hinten",1.72f,1.5f,205,20);}
   }
  }
  f.NetzbildLoeschen();Log("ABZEICHEN | Ende, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
public partial class Fahrt {
 internal Transform NetzbildOrt(int id)=>netzBilder.TryGetValue(id,out var e)&&e.original?e.root.transform:null; // nur für die Probe
}
}
