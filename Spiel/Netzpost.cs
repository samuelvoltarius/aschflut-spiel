using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
// Post der gemeinsamen Welt. Der Server entscheidet alles (Server/post.py); hier wird nur angezeigt und angefragt.
public partial class Ablauf {
 [Serializable] sealed class NetzPostWare {public string ware,name;public int menge;}
 [Serializable] sealed class NetzPostStueck {public int id,stufe,gegenstandsstufe;public string name,fach,seltenheit;}
 [Serializable] sealed class NetzSendung {public int id,von,an,gold,nachnahme,bezug;public string art,vonName,betreff,text,danach;public NetzPostWare[] waren;public NetzPostStueck[] stuecke;public long zustellung,frist;public bool gelesen,abgeholt;}
 [Serializable] sealed class NetzPostfach {public string typ;public NetzSendung[] sendungen;public long jetzt;public int ungelesen,porto;public bool stelle;public NetzPostWeg[] ausgang;[NonSerialized] public bool neu;}
 [Serializable] sealed class NetzPostWeg {public int id;public string an,betreff;public long zustellung,frist;}
 NetzPostfach netzPost;float netzPostSeit,netzPostGefragt,netzPostAb;int netzPostNeu,netzPostWahl,netzPostArt;bool netzPostFrage,netzPostStuecke;string netzPostGold="";
 readonly string[] netzPostText={"","",""};readonly int[] netzPostMengen=new int[NetzWaren.Length];readonly List<int> netzPostStueck=new List<int>();
 void NetzPostLoeschen(){netzPost=null;netzPostNeu=netzPostWahl=netzPostArt=0;netzPostAb=0;netzPostFrage=false;netzPostText[0]="";NetzPostVerschickt();}
 bool NetzPostMeldung(string typ,string json){
  if(typ=="postwink"){var w=JsonUtility.FromJson<NetzPostfach>(json);if(w!=null&&w.ungelesen>=0){if(w.ungelesen>netzPostNeu)NetzToast(w.ungelesen==1?"Eine neue Sendung ist da.":w.ungelesen+" neue Sendungen sind da.",7);if(w.ungelesen!=netzPostNeu)netzPostFrage=true;netzPostNeu=w.ungelesen;}return true;}
  if(typ!="post")return false;var p=JsonUtility.FromJson<NetzPostfach>(json);if(p?.sendungen==null||p.sendungen.Length>200)return true;
  if(p.jetzt<=0)p.jetzt=DateTimeOffset.UtcNow.ToUnixTimeSeconds();p.neu=json.Contains("\"ausgang\"");p.ausgang??=new NetzPostWeg[0];netzPost=p;netzPostSeit=Time.realtimeSinceStartup;netzPostNeu=0;foreach(var s in p.sendungen)if(s!=null&&!s.gelesen&&s.zustellung<=p.jetzt)netzPostNeu++;netzPostNeu=Math.Max(netzPostNeu,p.ungelesen);return true;
 }
 // Serverzeit, seit der letzten Antwort weitergezählt.
 long NetzPostJetzt=>netzPost==null?0:netzPost.jetzt+(long)(Time.realtimeSinceStartup-netzPostSeit);
 static string NetzPostSchrift(string s,int n,bool zeilen=false){if(string.IsNullOrEmpty(s))return "";var b=new StringBuilder();foreach(char c in s){if(b.Length>=n)break;if((!char.IsControl(c)||zeilen&&c=='\n')&&c!='<'&&c!='>')b.Append(c);}return b.ToString();}
 static PostKarte NetzPostKarte(NetzSendung s,long jetzt){
  var a=new PostKarte{id=s.id,von=string.IsNullOrWhiteSpace(s.vonName)?"Aschflut":NetzPostSchrift(s.vonName,40),betreff=NetzPostSchrift(s.betreff,60),text=NetzPostSchrift(s.text,1000,true),neu=!s.gelesen&&s.zustellung<=jetzt};var t=new List<string>();
  if(s.waren!=null)foreach(var w in s.waren)if(w!=null&&w.menge>0){int i=Array.IndexOf(NetzWaren,w.ware);t.Add(w.menge+" × "+(i>=0?NetzWarenName[i]:NetzText(string.IsNullOrEmpty(w.name)?w.ware:w.name)));}
  if(s.stuecke!=null)foreach(var w in s.stuecke)if(w!=null)t.Add(NetzText(w.name)+(w.gegenstandsstufe>0?" (Stufe "+w.gegenstandsstufe+")":""));if(s.gold>0)t.Add(s.gold+" Münzen");a.anhang=string.Join(", ",t);
  bool da=s.zustellung<=jetzt;if(!da&&a.text=="")a.text="Noch unterwegs. Den Inhalt siehst du bei der Ankunft.";a.kannHolen=da&&!s.abgeholt&&t.Count>0;a.holen=s.nachnahme>0?"Bezahlen und abholen · "+s.nachnahme:"Abholen";a.zurueck=a.kannHolen&&s.art=="paket";a.kannWeg=da&&!a.kannHolen;
  long rest=s.frist-jetzt;string danach=s.danach=="zurueck"?", dann zurück":s.danach=="lager"?", dann ins Lager":"";a.stand=!da?"kommt in "+Math.Max(1,(s.zustellung-jetzt+59)/60)+" Min.":s.abgeholt?"abgeholt":s.frist>0&&t.Count>0?"liegt noch "+(rest>=86400?(rest+86399)/86400+" Tage":Math.Max(1,(rest+3599)/3600)+" Std.")+danach:"zugestellt";return a;
 }
 // Nach jeder Buchung holt das Fenster den Stand neu; die Meldung dazu bleibt stehen.
 bool NetzPostBefehl(string typ,int id){
  if(id<=0||!HilfeFrei)return false;if(typ!="postLesen")hilfeMeldung="";HilfeSende(typ,NetzJson(typ,"sendung",id),s=>{if(typ!="postLesen")HilfeSage(s);netzPostFrage=true;},()=>netzPostFrage=true);return true;
 }
 // Erst wenn der Server zugestimmt hat; nach einer Ablehnung bleibt alles zum Verbessern stehen.
 void NetzPostVerschickt(){netzPostText[1]=netzPostText[2]="";netzPostGold="";netzPostStuecke=false;Array.Clear(netzPostMengen,0,netzPostMengen.Length);netzPostStueck.Clear();}
 int NetzPostMuenzen=>int.TryParse(netzPostGold,out int g)?g:0;
 bool NetzPostPaket=>NetzPostMuenzen>0||netzPostStueck.Count>0||Array.Exists(netzPostMengen,m=>m>0);
 int NetzPostHabe(string ware){if(netzStand?.bestand!=null)foreach(var w in netzStand.bestand)if(w!=null&&w.ware==ware)return w.menge;return 0;}
 // Was fehlt noch? Leer, wenn alles beisammen ist.
 string NetzPostFehlt(){
  if(netzPostText[0].Trim().Length<2)return "An wen soll die Post gehen?";if(netzPostText[1].Trim()=="")return "Der Betreff fehlt noch.";
  if(!NetzPostPaket)return netzPostText[2].Trim()==""?"Schreib einen Text oder leg etwas bei.":"";
  if(netzPost!=null&&netzPost.neu&&!netzPost.stelle)return "Pakete gibst du an einem Marktstand auf.";
  return netzStand!=null&&NetzPostMuenzen+Math.Max(1,netzPost?.porto??1)>netzStand.gold?"So viele Münzen hast du nicht.":"";
 }
 bool NetzPostSenden(){
  string fehlt=NetzPostFehlt();if(fehlt!=""){HilfeSage(fehlt,true);return false;}if(!HilfeFrei)return false;
  string json=NetzJson("postSenden","an",netzPostText[0].Trim(),"betreff",netzPostText[1].Trim(),"text",netzPostText[2].Trim(),"gold",NetzPostMuenzen);var w=new StringBuilder();var m=new StringBuilder();
  if(netzPost!=null&&netzPost.neu){
   for(int i=0;i<netzPostMengen.Length;i++)if(netzPostMengen[i]>0){w.Append(w.Length>0?",\"":"\"").Append(NetzWaren[i]).Append('"');m.Append(m.Length>0?",":"").Append(netzPostMengen[i]);}
   json=json.Substring(0,json.Length-1)+",\"waren\":["+w+"],\"mengen\":["+m+"],\"stuecke\":["+string.Join(",",netzPostStueck)+"]}";
  }else{int i=Array.FindIndex(netzPostMengen,q=>q>0);json=json.Substring(0,json.Length-1)+",\"ware\":\""+(i<0?"":NetzWaren[i])+"\",\"menge\":"+(i<0?0:netzPostMengen[i])+"}";}
  hilfeMeldung="";HilfeSende("postSenden",json,s=>{HilfeSage(s);if(netzPostStueck.Count>0)schmiedeStand=null;NetzPostVerschickt();netzPostFrage=true;},()=>netzPostFrage=true);return true;
 }
 void NetzPostOeffnen(){Fenster("netzpost");netzRegister=0;netzPostArt=0;netzPostFrage=true;netzPostAb=0;hilfeMeldung="";}
 void NetzPostSeite(){
  if(!MiteinanderKopf("Post",out float x,out float y,out float b,out float h))return;
  // Kommt unterwegs Gemeldetes an, wird neu gefragt: Text und Anhang schickt der Server erst dann.
  if(netzPost!=null&&!netzPostFrage){long j=NetzPostJetzt;foreach(var s in netzPost.sendungen)if(s!=null&&s.zustellung>netzPost.jetzt&&s.zustellung<=j)netzPostFrage=true;}
  if((netzPost==null||netzPostFrage)&&HilfeFrei&&Time.unscaledTime>=netzPostAb){netzPostFrage=false;netzPostGefragt=Time.realtimeSinceStartup;netzPostAb=Time.unscaledTime+(netzPost==null?8:.5f);HilfeSende("post",NetzJson("post"));}
  if(netzPost==null){if(hilfeOffen!=null||hilfeMeldung=="")u.Wort("Post wird geholt …",x,y+20,16,Text);return;}
  int weg=netzPost.ausgang.Length;string eingang="Eingang"+(netzPostNeu>0?" · "+netzPostNeu:"");
  int neu=u.Reiter(netzPost.neu?new[]{eingang,"Schreiben","Verschickt"+(weg>0?" · "+weg:"")}:new[]{eingang,"Schreiben"},netzPostArt,x,y,netzPost.neu?540:360,38,15);if(neu!=netzPostArt){netzPostArt=neu;hilfeMeldung="";FeldEnde();}
  if(netzStand!=null){u.Symbol("muenze",x+b-u.Breite(netzStand.gold+" Münzen",16,1)-18,y+19,8,Gold);u.Wort(netzStand.gold+" Münzen",x+b,y+19,16,Elfen,1,2);}
  y+=52;h-=52;if(netzPostArt==0)NetzPostEingang(x,y,b,h);else if(netzPostArt==1)NetzPostSchreiben(x,y,b,h);else NetzPostAusgang(x,y,b,h);
 }
 void NetzPostEingang(float x,float y,float b,float h){
  bool anhang=Array.Exists(netzPost.sendungen,s=>s!=null&&!s.abgeholt&&(s.gold>0||s.waren?.Length>0||s.stuecke?.Length>0));if(anhang)h-=30;
  var l=new List<PostKarte>();long jetzt=NetzPostJetzt;foreach(var s in netzPost.sendungen)if(s!=null){var k=NetzPostKarte(s,jetzt);k.kannWeg&=netzPost.neu;l.Add(k);}
  bool frei=HilfeFrei;int alt=netzPostWahl,tat=PostBlatt("netzpost",x,y,b,h,l,ref netzPostWahl,frei);
  if(alt!=netzPostWahl&&l.Exists(q=>q.id==alt))hilfeMeldung=""; // Ist die Sendung gerade verschwunden, bleibt die Bestätigung stehen.
  if(tat==1)NetzPostBefehl("postHolen",netzPostWahl);else if(tat==2)NetzPostBefehl("postZurueck",netzPostWahl);else if(tat==4)NetzPostBefehl("postLoeschen",netzPostWahl);
  else if(frei)foreach(var s in netzPost.sendungen)if(s!=null&&s.id==netzPostWahl&&!s.gelesen&&s.zustellung<=netzPost.jetzt){s.gelesen=true;NetzPostBefehl("postLesen",s.id);break;}
  if(anhang&&netzStand!=null)u.Wort("Anhänge holst du an einem Marktstand ab. Deine Tasche ist mit "+netzStand.last+" von "+netzStand.kapazitaet+" beladen.",x,y+h+18,14,Text,0,0,0,1,b);
 }
 void NetzPostAusgang(float x,float y,float b,float h){
  u.Mulde(x,y,b,h,.6f);if(netzPost.ausgang.Length==0){u.Absatz("Von dir ist gerade kein Paket unterwegs.",x+16,y+26,b-32,16,Text);return;}
  float zeile=20*u.textSkala,hoch=Mathf.Max(54,2*zeile+12);RolleMitStick("postausgang");float yy=u.Rolle("postausgang",x+6,y+6,b-20,h-12)+1;long jetzt=NetzPostJetzt;
  foreach(var s in netzPost.ausgang){
   if(s==null)continue;u.Mulde(x+8,yy,b-26,hoch,.5f);float m=yy+6+zeile*.5f;u.Wort(NetzPostSchrift(s.betreff,60),x+22,m,16,Elfen,1,0,0,1,b-60);
   u.Wort("An "+NetzText(s.an)+" · "+(s.zustellung>jetzt?"kommt in "+Math.Max(1,(s.zustellung-jetzt+59)/60)+" Min. an":"liegt dort zum Abholen bereit"),x+22,m+zeile,14,Text,0,0,0,1,b-60);yy+=hoch+6;
  }
  u.RollEnde(yy);
 }
 void NetzPostSchreiben(float x,float y,float b,float h){
  const float rb=308;float lb=b-rb-24,rx=x+lb+24,unten=y+h-46;
  Textfeld("postan",ref netzPostText[0],x,y,lb,40,23,"An wen? Name der Figur");float yy=y+48;
  // Freunde ohne Tippen
  if(Freundesliste!=null&&Freundesliste.freunde.Length>0){float fx=x;foreach(var p in Freundesliste.freunde){string n=NetzText(p.name);float kb=u.Breite(n,13,1)+24;if(fx+kb>x+lb)break;if(u.Knopf(n,fx,yy,kb,32,netzPostText[0]==p.name,true,1,13)){netzPostText[0]=p.name;FeldEnde();}fx+=kb+6;}yy+=40;}
  Textfeld("postbetreff",ref netzPostText[1],x,yy,lb,40,60,"Betreff");yy+=48;Textfeld("posttext",ref netzPostText[2],x,yy,lb,unten-14-yy,500,"Text",true);
  // Anhang
  bool neu=netzPost.neu;float ay=y;
  if(neu){int s=netzPostStueck.Count,r=u.Reiter(new[]{"Waren","Einzelstücke"+(s>0?" · "+s:"")},netzPostStuecke?1:0,rx,ay,rb,36,14);if(r==1!=netzPostStuecke){netzPostStuecke=r==1;if(netzPostStuecke&&schmiedeStand==null)SchmiedeHolen();}}
  else u.Wort("Eine Ware beilegen",rx,ay+18,15,Gold,1);
  ay+=44;float my=unten-54,lh=my-10-ay;u.Mulde(rx,ay,rb,lh,.6f);
  if(!netzPostStuecke){
   RolleMitStick("postwaren");float zy=u.Rolle("postwaren",rx+4,ay+5,rb-14,lh-10)+1;bool leer=true;
   for(int i=0;i<NetzWaren.Length;i++){
    int habe=NetzPostHabe(NetzWaren[i]);netzPostMengen[i]=Mathf.Clamp(netzPostMengen[i],0,Mathf.Min(72,habe));if(habe<=0)continue;leer=false;int m=netzPostMengen[i];
    u.Wort(NetzWarenName[i],rx+14,zy+19,15,m>0?Elfen:Text,m>0?1:0,0,0,1,80);u.Wort(m+" von "+habe,rx+rb-108,zy+19,14,m>0?Gold:Grau,m>0?1:0,2,0,1,90);
    void Setze(int j,int w){if(!neu)Array.Clear(netzPostMengen,0,netzPostMengen.Length);netzPostMengen[j]=w;hilfeMeldung="";}
    if(u.Knopf("−",rx+rb-98,zy,38,38,false,m>0,1,18))Setze(i,m-1);if(u.Knopf("+",rx+rb-56,zy,38,38,false,m<Mathf.Min(72,habe),1,18))Setze(i,m+1);zy+=43;
   }
   u.RollEnde(zy);if(leer)u.Absatz("Du hast keine Waren bei dir.",rx+14,ay+26,rb-28,15,Text);
  }else if(schmiedeStand==null){u.Wort("Deine Tasche wird geholt …",rx+14,ay+26,15,Text,0,0,0,1,rb-28);if(HilfeFrei&&Time.unscaledTime>schmiedeFrage)SchmiedeHolen();}
  else{
   netzPostStueck.RemoveAll(i=>!Array.Exists(schmiedeStand.stuecke,q=>q.id==i&&!q.gesperrt));RolleMitStick("poststuecke");float zy=u.Rolle("poststuecke",rx+4,ay+5,rb-14,lh-10)+1;
   foreach(var q in schmiedeStand.stuecke){
    bool an=netzPostStueck.Contains(q.id),geht=!q.gesperrt&&(an||netzPostStueck.Count<6);if(u.Zeile(rx+6,zy,rb-24,46,an,geht)){if(an)netzPostStueck.Remove(q.id);else netzPostStueck.Add(q.id);hilfeMeldung="";}
    Fundbild(q.bild,rx+11,zy+4,38);u.Wort(NetzText(q.name),rx+58,zy+15,14,fahrt.w.Farbe(q.guete),1,0,0,1,rb-90);u.Wort(q.gesperrt?"gesperrt":"Gegenstandsstufe "+q.gegenstandsstufe,rx+58,zy+33,13,q.gesperrt?Stil.Warnung:Text,0,0,0,1,rb-90);zy+=51;
   }
   u.RollEnde(zy);if(schmiedeStand.stuecke.Length==0)u.Absatz("In deiner Tasche liegt kein Einzelstück.",rx+14,ay+26,rb-28,15,Text);
  }
  u.Wort("Münzen",rx,my+20,15,Gold,1);Textfeld("postgold",ref netzPostGold,rx+92,my,rb-92,40,6,"keine",false,true,true);
  // Abschicken: ein Paket kostet Porto, das steht vorher da.
  string fehlt=NetzPostFehlt();bool paket=NetzPostPaket;int porto=Math.Max(1,netzPost.porto);
  string satz=fehlt!=""?fehlt:paket?"Paket, "+porto+(porto==1?" Münze":" Münzen")+" Porto. Es kommt nach einer Stunde an.":"Ein Brief kostet nichts und kommt sofort an.";
  u.Absatz(satz,x+234,unten+(u.Zeilen(satz,lb-234,14)>1?10:22),lb-234,14,fehlt!=""?Stil.Warnung:Text,0,1.3f);
  if(u.Knopf(paket?"Paket abschicken":"Brief abschicken",x,unten,220,44,true,fehlt==""&&HilfeFrei))NetzPostSenden();
 }
}
}
