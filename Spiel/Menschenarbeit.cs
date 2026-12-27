using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Prüfhilfe: --menschenprobe --szenen arbeit [--film] [--plaetze 2,3,0] filmt die echten Handwerker der Dorfkette von nahem bei der Arbeit (O118).
// Läuft über den gewöhnlichen Spielweg (KettenBild, RegungFuehren), nichts ist gestellt.
public partial class Ablauf {
 IEnumerator MenschArbeit(){
  G2Berufstracht.AlleLebendig=Flag("--regungalle");var de=CultureInfo.InvariantCulture;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);versteckt=true;InsBild(.016f,true);Mitspieler(.016f);f.DorfWetter=()=>new Vector4(0,16,0,1);
  void Schritt(float dt){f.k.gegner.Clear();f.p.hueter=1;f.k.gefahr=0;f.Tick(dt);}
  for(int i=0;i<900&&f.Dorfkette==null;i++)Schritt(.1f);var k=f.Dorfkette;if(k==null){Log("ABWEICHUNG | MENSCH | keine Kette");Application.Quit(2);yield break;}
  var offen=new List<int>();foreach(var z in Arg("--plaetze","2,3,0").Split(','))offen.Add(int.Parse(z));float frist=f.k.zeit+1500;int bild=0;
  while(offen.Count>0&&f.k.zeit<frist){
   Schritt(.1f);if(++bild%200==0)yield return null;float std=Weltzeit.Stunde(f.k.zeit);if(std<8||std>16.5f)continue;
   foreach(int platz in offen.ToArray()){
    var a=k.leute[platz];if(!Kettenansicht.Schafft(a)||(a.dauer-a.fortschritt)*TalfaunaTal.TagLaenge/24<6.5f)continue;offen.Remove(platz);
    var zu=(k.Platz(platz)-a.Ort).normalized;if(a.tat==KettenTat.Faellen&&a.baum>=0)zu=(k.baeume[a.baum].P-a.Ort).normalized;
    // Die Spielfigur steht außer Sicht hinter der Kamera; die Kamera sucht die freieste Seite schräg von vorn.
    f.p.ort=f.g.Nahe(a.Ort-zu*9,.4f,true,a.Ort,20);for(int n=0;n<30;n++){Schritt(.03f);InsBild(.03f);Mitspieler(.03f);if(n%6==5)yield return null;}
    var rig=kettenFigur[platz]?.g.kopf?.hof?.r;if(rig==null){Log("ABWEICHUNG | MENSCH | keine Figur an "+KettenRegel.Ortsname[platz]);continue;}
    string ordner=Path.Combine(report,"film","arbeit-"+platz);Directory.CreateDirectory(ordner);cam.enabled=false;Leben.Kamera=cam;
    var ziel=rig.Kopf+Vector3.down*.20f;var vorn=new Vector3(zu.x,0,-zu.y);Vector3 lage=default;float gut=-9;
    foreach(float w in new[]{40f,-40f,62f,-62f,85f,-85f}){var d=Quaternion.Euler(0,w,0)*vorn;var p=ziel+d*2.3f+Vector3.up*.12f;float frei=-Abs(w)*.004f;for(int j=2;j<=8;j++){var q=ziel+d*(2.3f*j/8);if(f.g.Frei(new Vector2(q.x,-q.z),.12f,true))frei+=.125f;}if(frei>gut){gut=frei;lage=p;}}
    int zahl=0;var l=rig.leben;float lidMax=0,lastMax=0,griffMax=0;
    for(int n=0;n<RoundToInt(5.5f/MenschTakt);n++){
     Schritt(MenschTakt);InsBild(MenschTakt);Mitspieler(MenschTakt);yield return null;
     ziel=Vector3.Lerp(ziel,rig.Kopf+Vector3.down*.32f,.06f);cam.transform.position=lage;cam.transform.LookAt(ziel);cam.fieldOfView=30;cam.nearClipPlane=.05f;
     MenschBild(Path.Combine(ordner,n.ToString("D4")+".jpg"),720,900);zahl++;griffMax=Max(griffMax,KettenGriffe[platz]);if(l!=null){lidMax=Max(lidMax,l.Schluss);lastMax=Max(lastMax,l.last);}
    }
    Log((griffMax>.04f?"ABWEICHUNG | ":"")+$"MENSCH | arbeit | {KettenRegel.Ortsname[platz]} | {KettenTat.Name(a.tat)} | {zahl} Bilder | Regung {(l!=null?"ja":"nein")} | Last {lastMax.ToString("F2",de)} | Lidschluss bis {lidMax.ToString("F2",de)} | Hand verfehlt den Griff höchstens {(griffMax*100).ToString("F1",de)} cm");
   }
  }
  foreach(int p in offen)Log("ABWEICHUNG | MENSCH | an "+KettenRegel.Ortsname[p]+" hat niemand lange genug gearbeitet");
  Log("MENSCH | fertig");Application.Quit(offen.Count==0?0:2);
 }
}
}
