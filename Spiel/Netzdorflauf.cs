using System;using System.Collections;using System.Collections.Generic;using UnityEngine;
namespace Aschflut {
// --netzdorfprobe --weltport P --weltname N --weltrolle R --weltform F: ein echtes Spiel als Mitspieler im Durchlauf tools/dorf/durchspielen.py.
// Es nimmt die Einladung über das Fenster an, vergleicht Meldung und gebautes Dorf und hält jede Wendung im Bild fest.
public partial class Ablauf {
 IEnumerator Netzdorflauf(){
  Bereit();int fehl=0;void Soll(bool ok,string s){Log((ok?"ok | ":"FEHL | ")+"DORFLAUF | "+s);if(!ok)fehl++;}
  WeltprobeStart();float los=Time.realtimeSinceStartup;string spur="";int bilder=0,klicks=0,meist=0;bool lager=false,wechsel=false,neustart=false;var leitungen=new HashSet<int>();var bauten=new HashSet<string>();float naechstes=0;
  while(weltprobeLeitung!=null&&!weltprobeLeitung.Bereit&&Time.realtimeSinceStartup-los<180){Bildgang(1/30f);yield return null;}
  Soll(weltprobeLeitung!=null&&weltprobeLeitung.Bereit,"Mit dem Dienst verbunden");
  float still=Time.realtimeSinceStartup;bool war=true;
  while(weltprobeLeitung!=null&&Time.realtimeSinceStartup-los<1500){
   Bildgang(1/30f);yield return null;if(weltprobeLeitung==null)break;
   if(!weltprobeLeitung.Bereit){if(war){war=false;Log("DORFLAUF | Leitung unterbrochen");}if(Time.realtimeSinceStartup-still>45)break;continue;}
   if(!war){war=true;neustart=true;Log("DORFLAUF | wieder verbunden");}still=Time.realtimeSinceStartup;
   if(netzSiedlung==null&&netzEinladung!=null&&netzAusstehend==""&&klicks<5){
    Fenster("netz");netzRegister=1;u.merken=true;Bildgang(1/30f);if(klicks++==0){Foto("lauf-einladung");}
    Soll(ProbeKlick("Beitreten"),"Taste Beitreten");for(int i=0;i<60&&netzSiedlung==null;i++){Bildgang(1/30f);yield return null;}Fenster("");continue;
   }
   NetzSiedlung o=null;foreach(var x in netzOrte.Values)o=x;if(o==null||o.plaetze==null)continue;
   if(o.lager)lager=true;leitungen.Add(o.leitung);if(!string.IsNullOrEmpty(o.neueLeitung))wechsel=true;foreach(var p in o.plaetze)bauten.Add(p.bau);
   int leute=0;foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.art=="bewohner")leute++;meist=Mathf.Max(meist,leute);
   string jetzt=o.lager+"|"+o.rang+"|"+o.leitung+"|"+o.neueLeitung+"|"+o.plaetze.Length;
   if(jetzt==spur||Time.realtimeSinceStartup<naechstes)continue;spur=jetzt;naechstes=Time.realtimeSinceStartup+2;
   for(int i=0;i<25;i++){Bildgang(1/30f);yield return null;}if(weltprobeLeitung==null||!netzOrte.TryGetValue(o.ort,out o))break;
   if(o.plaetze.Length<=64)Soll(Mathf.Abs(netzBauten.Count-o.plaetze.Length)<=0,"Gebaut "+netzBauten.Count+" von "+o.plaetze.Length+" Gebäuden · "+(o.lager?"Lager":o.rang)+" · Einwohner "+o.einwohner+" · Bewohner in Sicht "+leute);
   if(bilder<14){
    var ui=versteckt;versteckt=true;meldung=null;var m=fahrt.g.Szene(new Vector2(o.x,o.z),1);cam.fieldOfView=46;cam.transform.position=m+Quaternion.Euler(0,35,0)*Vector3.forward*24+Vector3.up*13;cam.transform.LookAt(m);spiegel.Tick();Foto("lauf-"+bilder.ToString("00")+"-dorf");versteckt=ui;
    if(netzSiedlung!=null){Fenster("netz");netzRegister=1;dorfTeil=bilder%2;Bildgang(1/30f);Foto("lauf-"+bilder.ToString("00")+"-fenster");Fenster("");}bilder++;
   }
  }
  Soll(lager,"Das Lager gesehen");Soll(klicks>0,"Einladung über das Fenster angenommen");Soll(neustart,"Nach dem Neustart des Dienstes wieder verbunden");
  Soll(meist>=2,"Bewohner in Sicht, höchstens "+meist);Soll(bauten.Contains("werkstatt")&&bauten.Contains("hof")&&bauten.Contains("haus"),"Hof, Wohnhaus und Werkstatt gesehen");
  Soll(leitungen.Count>=2,"Leitungswechsel gesehen: "+leitungen.Count+" Leitungen");Soll(wechsel,"Ankündigung des Wechsels gesehen");
  Log("Netzdorfprobe "+(fehl==0?"OK":fehl+" FEHLER"));Application.Quit(fehl==0?0:1);
 }
}}
