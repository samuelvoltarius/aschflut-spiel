using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Waffen, Zweitstück und Halter der neuen Klassen am Körper: Stand, Lauf, Schlag, Rücken, Begleiter.
//   --klassenwaffenprobe   schreibt Bilder "Klassenwaffe-…"; geprüft wird nur, was messbar ist, der Rest wird angesehen.
public partial class Ablauf {
 IEnumerator Klassenwaffenprobe(){
  Bereit();Dinge.sofort=true;int faelle=0,fehler=0;
  void Fall(bool ok,string was,string wert=""){faelle++;if(!ok)fehler++;Log("Klassenwaffenprobe | "+(ok?"ok":"ABWEICHUNG")+" | "+was+(wert==""?"":" | "+wert));}
  var haupt=new[]{Glockenlehre.Klasse,Spielmannslehre.Klasse};
  void Auf(Vector3 vor,Vector3 nach,float fov){cam.transform.position=vor;cam.transform.LookAt(nach);cam.fieldOfView=fov;Effekte(.0001f);Dinge.Tick(cam);u.Anfang(1440,900,true);}
  void Rund(string name,Transform h){
   Vector3 v=h.forward,s=h.right,m=h.position+Vector3.up*1.0f;
   foreach(var (art,weg) in new[]{("vorn",v*2.6f+s*.7f),("rechts",s*2.5f+v*.6f),("links",-s*2.5f+v*.6f),("hinten",-v*2.6f-s*.5f)}){Auf(m+weg+Vector3.up*.35f,m,42);Foto("Klassenwaffe-"+name+"-"+art,1100,1100);}
  }
  foreach(int klasse in haupt){
   string wort=Klassentafel.Alle[klasse].Kennung;
   for(int rang=1;rang<=4;rang+=rang==1?2:1){
    var n=KpFertig(klasse,1,9);var f=n.f;var w=f.s.Getragen(0);if(w!=null)w.rank=rang;Einschiffen(f);f.k.gegner.Clear();f.k.gefahr=0;yield return null; // Startplatz am Weg: Am Altar stehen Dorfleute im Bild.
    for(int i=0;i<30;i++)Bildgang(Fahrt.Takt);var waffe=held.zeichen.klasse;int stufe=Klassenwaffen.Stufe(rang);
    Fall(waffe.An&&waffe.Eigen(2)&&waffe.Eigen(3)&&waffe.Bericht.EndsWith("-"+stufe),wort+" trägt Waffe, Zweitstück und Halter, Rang "+rang,waffe.Bericht);
    if(rang==3){continue;}
    Rund(wort+"-"+stufe+"-stand",held.ort);yield return null;
    if(rang!=4)continue;
    // Schlag: jeder Grundangriff im Augenblick des Treffers
    var z=n.Gegner(2,1.9f,ruhig:true);z.hp=z.max=1e6f;
    for(int k=0;k<4;k++){f.Wirke(k==0?0:k+1,z.ort,null,true,z.id);bool bild=false;for(int i=0;i<90;i++){f.k.gefahr=1;z.starr=9;Bildgang(Fahrt.Takt);if(i%12==0)yield return null;if(!bild&&f.p.gesendet){bild=true;var h=held.ort;Auf(h.position+h.right*2.4f+h.forward*1.6f+Vector3.up*1.4f,h.position+Vector3.up*1.05f+h.forward*.3f,46);Foto("Klassenwaffe-"+wort+"-schlag"+k,1100,1100);}}}
    f.k.gegner.Clear();f.k.gefahr=0;for(int i=0;i<40;i++)Bildgang(Fahrt.Takt);
    // Beide Hände am Stiel (O74), gezogene Waffen: Das Zweitstück geht in den Halter und kommt danach zurück.
    if(klasse==Glockenlehre.Klasse){
     void Wach(){if(!f.k.gegner.Contains(z))f.k.gegner.Add(z);z.ort=f.p.ort+new Vector2(3,0);z.hp=z.max;z.alarm=6;z.kennt=true;z.starr=z.warten=9;f.k.gefahr=1;f.p.hp=f.fx.hp;}
     for(int i=0;i<90;i++){Wach();Bildgang(Fahrt.Takt);if(i%12==0)yield return null;}
     float vorher=waffe.LinksAb;for(int i=0;i<30;i++){Wach();var s=held.rig.schlag??=new Hammerkampf();s.art="schlag1";s.u=1;s.gewicht=1;Bildgang(Fahrt.Takt);}
     float drin=waffe.LinksAb,koerper=waffe.HalterAb;var h=held.ort;Auf(h.position+h.right*2.4f+h.forward*1.6f+Vector3.up*1.4f,h.position+Vector3.up*1.05f,46);Foto("Klassenwaffe-"+wort+"-beidhaendig-vorn",1100,1100);Auf(h.position-h.forward*2.6f-h.right*.5f+Vector3.up*1.35f,h.position+Vector3.up,42);Foto("Klassenwaffe-"+wort+"-beidhaendig-hinten",1100,1100);
     held.rig.schlag.gewicht=0;for(int i=0;i<60;i++){Wach();Bildgang(Fahrt.Takt);}yield return null;f.k.gegner.Clear();
     Fall(vorher>.2f&&drin<.03f&&waffe.LinksAb>.2f,"Beidhändiger Schlag: Glocke hängt solange im Halter","Abstand zur Ablage vorher "+vorher.ToString("F2")+", im Schlag "+drin.ToString("F2")+", danach "+waffe.LinksAb.ToString("F2")+" m, Halter zum Körper "+koerper.ToString("F3")+" m");
    }
    // Lauf: gerade Strecke über mehrere Schritte, drei Bilder im Lauf
    for(int i=0;i<150;i++){f.p.hueter=1;f.Tick(Fahrt.Takt,new Vector2(1,0));InsBild(Fahrt.Takt);if(i%12==0)yield return null;if(i==60||i==70||i==80){var h=held.ort;Auf(h.position+h.forward*2.4f+h.right*1.2f+Vector3.up*1.35f,h.position+Vector3.up,44);Foto("Klassenwaffe-"+wort+"-lauf"+(i-60)/10,1100,1100);Auf(h.position-h.forward*2.4f-h.right*1.0f+Vector3.up*1.35f,h.position+Vector3.up,44);Foto("Klassenwaffe-"+wort+"-laufhinten"+(i-60)/10,1100,1100);}}
   }
  }
  // Ohne eigene Modelle kommt die alte Waffe zurück, nichts bleibt hängen.
  {var f=KpFertig(2,1,9).f;Einschiffen(f);yield return null;for(int i=0;i<10;i++)Bildgang(Fahrt.Takt);yield return null;Fall(!held.zeichen.klasse.An&&held.ort.GetComponentsInChildren<Ding>().Length<=1,"Krieger trägt wieder Schwert und Schild",held.ort.GetComponentsInChildren<Ding>().Length+" Dinge");Rund("krieger",held.ort);}
  // Begleiter der Klassen, darunter der Mann mit eigenen Ablagen
  {var n=KpFertig(0,1,9);var f=n.f;var wer=new System.Collections.Generic.List<int>();for(int i=0;i<Anwaerter.Alle.Length&&wer.Count<4;i++)if(Anwaerter.Alle[i].Da&&System.Array.IndexOf(haupt,Anwaerter.Alle[i].Klasse)>=0)wer.Add(i);RpGruppe(f,wer.ToArray());Einschiffen(f);f.k.gegner.Clear();f.k.gefahr=0;
   for(int i=0;i<60;i++){Bildgang(Fahrt.Takt);if(i%6==0)yield return null;}
   int mit=0;foreach(int i in wer){var a=Anwaerter.Alle[i];var h=f.GefaehrteKoerper(Fahrt.GefaehrtenId+i);if(!h){Log("Klassenwaffenprobe | kein Körper für "+a.Name);continue;}int dinge=0;foreach(var d in h.GetComponentsInChildren<Ding>())dinge++;if(dinge>=3)mit++;Rund("begleiter-"+a.Name,h);}
   Fall(wer.Count>0&&mit==wer.Count,"Begleiter tragen die Modelle ihrer Klasse",mit+" von "+wer.Count);}
  Dinge.sofort=false;Log("Klassenwaffenprobe | Ergebnis | Fälle "+(faelle-fehler)+"/"+faelle);Application.Quit(fehler==0?0:2);
 }
}
}
