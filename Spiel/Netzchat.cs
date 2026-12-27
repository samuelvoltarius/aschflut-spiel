using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Chat der gemeinsamen Welt. Format und Regeln: Doku/Wo-ist-was/chat.md (Session homepage). Der Server entscheidet, wer was hört.
// Eigener Sendeweg: Ein Gespräch wartet nie auf Kampf, Handel oder Tickets und hält sie auch nicht auf.
public partial class Ablauf {
 [Serializable] sealed class ChatZeile{public int id,von,an;public string kanal,name,anName,text;public bool leitung;public long zeit;[NonSerialized] public float da;}
 [Serializable] sealed class ChatPerson{public int id;public string name;}
 [Serializable] sealed class ChatLage{public bool an,stumm;public string fluestern,stummGrund;public ChatPerson[] ausgeblendet;public long stummBis,jetzt;public int tage,laenge;public float reichweite;public string[] gruende;}
 [Serializable] sealed class NameAntwort{public string name,grund;public bool frei;}
 sealed class ChatAuftrag{public Action<string> gut;public Action schlecht;public float frist,seit;}
 static readonly string[] ChatKanaele={"umgebung","gruppe","gilde","fluestern"};
 const int ChatMerken=200;
 readonly List<ChatZeile> chatZeilen=new List<ChatZeile>();readonly Dictionary<int,ChatAuftrag> chatOffen=new Dictionary<int,ChatAuftrag>();
 ChatLage chatLage;int chatNeu;bool chatTicket;string chatMeldung="";bool chatSchlecht;
 Vector2 chatOrt;float chatWeg;
 bool ChatDa=>weltprobeLeitung!=null&&weltprobeLeitung.Bereit&&chatLage!=null;
 // Wandern: seit einer Sekunde in Bewegung
 bool ChatWandert=>chatWeg>1;

 void ChatSage(string t,bool schlecht=false){chatMeldung=HilfeText(t,300).Replace('\n',' ');chatSchlecht=schlecht;}
 const string ChatWird="Wird gesendet …";
 bool ChatSende(string json,Action<string> gut=null,Action schlecht=null){
   if(weltprobeLeitung==null||!weltprobeLeitung.Bereit||!weltprobeLeitung.Senden(json)){ChatSage("Keine Verbindung. Dein Text bleibt stehen.",true);schlecht?.Invoke();return false;}
   chatOffen[weltprobeLeitung.LetzteNummer]=new ChatAuftrag{gut=gut,schlecht=schlecht,seit=Time.unscaledTime,frist=Time.unscaledTime+NetzWarteEnde};return true;
 }
 void ChatTick(float dt){
   if(fahrt!=null){chatWeg=(fahrt.p.ort-chatOrt).sqrMagnitude>1e-6f?Mathf.Min(3,chatWeg+dt):Mathf.Max(0,Mathf.Min(chatWeg,1.4f)-dt);chatOrt=fahrt.p.ort;}
   if(chatOffen.Count==0)return;
   int alt=0;foreach(var k in chatOffen)if(Time.unscaledTime>k.Value.frist){alt=k.Key;break;}else if(chatMeldung==""&&Time.unscaledTime-k.Value.seit>NetzWarteBald)ChatSage(ChatWird);
   if(alt==0)return;var a=chatOffen[alt];chatOffen.Remove(alt);
   ChatSage("Der Server hat nicht geantwortet. Sieh nach, ob es angekommen ist, bevor du es noch einmal schickst.",true);a.schlecht?.Invoke();
 }
 void ChatLoeschen(){
   chatOffen.Clear();chatLage=null;chatTicket=false;chatMeldung="";
   if(weltprobeLeitung!=null&&weltprobeLeitung.Unterbrochen)return; // gleich wieder da: Gelesenes und Getipptes bleiben stehen
   chatZeilen.Clear();chatNeu=0;chatText=chatAn="";chatWahl=0;chatMelden=chatEinstellung=chatTafel=false;
 }
 // true: gehört zum Chat und ist verarbeitet
 bool NetzChatMeldung(string typ,int nr,string text,string json){
   switch(typ){
     case "ok":case "fehler":
       if(!chatOffen.TryGetValue(nr,out var a))return false;
       chatOffen.Remove(nr);if(chatMeldung==ChatWird)chatMeldung="";if(typ=="ok")a.gut?.Invoke(text);else{ChatSage(text,true);a.schlecht?.Invoke();}
       return true;
     case "chat":{
       var z=JsonUtility.FromJson<ChatZeile>(json);if(z==null||z.id<=0||string.IsNullOrEmpty(z.text))return true;
       foreach(var alt in chatZeilen)if(alt.id==z.id)return true;
       z.text=HilfeText(z.text,220).Replace('\n',' ');z.name=NetzText(z.name);z.anName=string.IsNullOrEmpty(z.anName)?"":NetzText(z.anName);z.da=Time.unscaledTime;
       chatZeilen.Add(z);if(chatZeilen.Count>ChatMerken)chatZeilen.RemoveAt(0);
       if(fenster!="chat"&&z.von!=weltprobeLeitung?.Selbst)chatNeu++;
       if(chatWahl==0)u.RolleAnsEnde("chat"); // wer gerade eine Zeile gewählt hat, liest weiter
       return true;}
     case "chatlage":{var l=JsonUtility.FromJson<ChatLage>(json);if(l==null)return true;l.ausgeblendet??=new ChatPerson[0];l.gruende??=new string[0];if(l.laenge<=0)l.laenge=200;chatLage=l;ServerUhr(l.jetzt);return true;}
     // Eine Meldung legt ein Ticket an. Das gehört nicht zum Ticketformular, sonst ginge ein dort liegendes Bild an die falsche Stelle.
     case "ticketNeu":if(!chatTicket)return false;chatTicket=false;return true;
     case "namefrei":{var n=JsonUtility.FromJson<NameAntwort>(json);if(n!=null)nameAntwort=n;return true;}
   }
   return false;
 }
 void ChatSenden(){
   string t=chatText.Trim(),an=chatAn.Trim();if(t=="")return;
   if(chatKanal==3&&an==""){ChatSage("Wem möchtest du flüstern?",true);return;}
   string kanal=ChatKanaele[chatKanal];chatMeldung="";
   ChatSende(chatKanal==3?NetzJson("chat","kanal",kanal,"text",t,"an",an):NetzJson("chat","kanal",kanal,"text",t),s=>{if(chatText.Trim()==t)chatText="";});
 }
 bool ChatWartet=>chatOffen.Count>0;
 void ChatAusblenden(int figur,bool an)=>ChatSende(NetzJson("chatAusblenden","figur",figur,"an",an),s=>{ChatSage(s);if(an){chatZeilen.RemoveAll(z=>z.von==figur);chatWahl=0;}});
 void ChatMelden(int nachricht,string grund){
   chatTicket=true;if(!ChatSende(NetzJson("chatMelden","nachricht",nachricht,"grund",grund,"text",""),s=>{ChatSage(s);chatMelden=false;chatWahl=0;},()=>chatTicket=false))chatTicket=false;
 }

 // Name schon beim Tippen prüfen: erst wenn 300 ms keine Taste kam, und nur die Antwort zum aktuellen Text zählt.
 NameAntwort nameAntwort;string nameText="",nameFrage="";float nameSeit;
 // null = noch keine Antwort, "" = frei, sonst der Grund
 string NamePruefen(string name,string art){
   name=(name??"").Trim();if(name.Length<2)return null;
   if(name!=nameText){nameText=name;nameSeit=Time.unscaledTime;}
   if(nameAntwort!=null&&nameAntwort.name==name)return nameAntwort.frei?"":HilfeText(nameAntwort.grund,200);
   if(nameFrage!=art+name&&Time.unscaledTime-nameSeit>=.3f&&HilfeFrei){nameFrage=art+name;HilfeSende("namefrei",NetzJson("namefrei","name",name,"art",art));}
   return null;
 }
}
}
