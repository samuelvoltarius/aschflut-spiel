using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 // Nur für --beilprobe: eine Baustelle in der Bauphase, ohne den Siedlungskauf davor.
 internal SiedlungsBauvorhaben BeilProbeBau(Vector2 platz){
  var d=Wirtschaft;if(s.siedlungsZukunft==null)s.siedlungsZukunft=new SiedlungsZukunft();
  return s.siedlungsZukunft.bau=new SiedlungsBauvorhaben{id=1,siedlung=1,gebiet=g.id,art=0,status=2,x=platz.x,z=platz.y,standX=d.npcX,standZ=d.npcZ,heimX=d.npcX,heimZ=d.npcZ,dauer=20,lager="probe",holzQuelle="spieler",arbeiter="dorf.feldkraft",grund="",weg=new List<Vector2>()};
 }
}
public partial class Ablauf {
 // Z83: Zimmerer am Balken. Griff, Fortschritt am Werkstück, Aufräumen nach der Arbeit.
 IEnumerator Beilprobe(){
  int fehler=0,geprueft=0;var c=CultureInfo.InvariantCulture;
  void Soll(bool ok,string t){geprueft++;Log((ok?"BEIL | ok | ":"ABWEICHUNG | BEIL | ")+t);if(!ok)fehler++;}
  Bereit();ton.stumm=true;
  var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);
  Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");Einschiffen(f);
  var d=f.Wirtschaft;Vector2 von=d.NpcOrt;var platz=von;float weit=-1;
  for(int i=0;i<16;i++){var r=new Vector2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8));float w=0;while(w<5&&f.g.Frei(von+r*w,.5f,true,true))w+=.25f;if(w>weit){weit=w;platz=von+r*2.6f;}}
  var bau=f.BeilProbeBau(platz);f.p.ort=f.g.Nahe(von+(platz-von).normalized*-2.5f,.4f,true,von);
  float schlimm=0;int gesehen=0,erwartet=0;var bilder=new Dictionary<int,string>{{60,"Anfang"},{208,"Ausholen"},{216,"Schlag"},{420,"Spaet"}};
  // Um die Bilder herum in feinen Schritten, dazwischen gröber.
  int schritt=1;
  for(int i=0;i<=500;i+=schritt){
   float h=.04f*schritt;bau.arbeit=.04f*i;f.k.zeit+=h;InsBild(h,true);Mitspieler(h);schritt=i>=36&&i<64||i>=200&&i<224||i>=412&&i<424||i>=464?1:4;
   if(i>30&&i<470)erwartet++;
   if(i>30&&i<470&&feldkraftArbeitsbild!=null&&feldkraftArbeitsbild.Sichtbar){gesehen++;schlimm=Mathf.Max(schlimm,feldkraftArbeitsbild.GriffFehler);}
   if(i%4==0)yield return null;
   if(!bilder.TryGetValue(i,out var name))continue;
   var q=f.g.Szene(von)+Vector3.up*.95f;Vector3 vor=f.g.Szene(platz)-f.g.Szene(von);
   for(int s=0;s<2;s++){float gier=0,best=-9;for(int n=0;n<24;n++){float y=n*Mathf.PI/12;Blick(q,.14f,y,4.2f);var ab=cam.transform.position-q;float wert=Vector3.Dot(ab.normalized,Vector3.Cross(Vector3.up,vor.normalized)*(s==0?1:-1)+vor.normalized*.5f);if(Physics.SphereCast(q,.2f,ab.normalized,out _,ab.magnitude,~0,QueryTriggerInteraction.Ignore))wert-=1;if(wert>best){best=wert;gier=y;}}
    Blick(q,.14f,gier,4.2f);yield return null;Foto("Beil_"+name+(s==0?"":"_b"),1280,960);}
  }
  Soll(gesehen>80&&gesehen>=erwartet*.9f,"Beil in der Hand in "+gesehen+" von "+erwartet+" Bildern");Soll(schlimm<.035f,"Beide Hände am Stiel, größte Abweichung "+(schlimm*1000).ToString("F0",c)+" mm");
  bau.status=4;for(int i=0;i<5;i++)Mitspieler(.04f);yield return null;var rest=GameObject.Find("Zimmererbalken");Soll(!rest||!rest.activeInHierarchy,"Nach der Arbeit sind Beil und Balken weg");
  Log("BEIL | Ende "+geprueft+" Prüfungen, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
