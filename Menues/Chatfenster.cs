using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Chatfenster: klein unten links, die Welt bleibt sichtbar. Enter öffnet, schreibt und schließt; am Controller Umschalttaste + Ansicht.
public partial class Ablauf {
 int chatKanal,chatWahl;string chatText="",chatAn="";bool chatMelden,chatEinstellung,chatTafel,chatErstesBild,chatGross;
 static readonly string[] ChatReiter={"Gespräch","Freunde","Gruppensuche","Gilde"},ChatNamen={"Umgebung","Gruppe","Gilde","Flüstern"};
 static readonly string[] ChatSchnell={"Hallo!","Danke!","Komm mit.","Warte kurz.","Ich brauche Hilfe.","Ja, gern.","Nein, danke.","Bis bald!"};
 static readonly string[] ChatBuchstaben={"abcdefghij","klmnopqrst","uvwxyzäöüß","0123456789",".,?!-:'()"};
 static int ChatFarbe(ChatZeile z)=>z.leitung?Gold:z.kanal=="gruppe"?Wasser:z.kanal=="gilde"?Stil.Gut:z.kanal=="fluestern"?0xd9a4e8:Elfen;
 bool ChatTaste(){
   if(fenster!=""||!ChatDa||!(Gedrueckt(KeyCode.Return)||Gedrueckt(KeyCode.KeypadEnter)||pad.da&&PadNeu(PB.Auswahl)))return false;
   ChatOeffnen();return true;
 }
 void ChatOeffnen(){
   Fenster("chat");chatNeu=0;chatMeldung="";chatMelden=chatEinstellung=false;chatWahl=0;chatErstesBild=true;chatTafel=pad.zuletzt;u.RolleAnsEnde("chat");
   if(!pad.zuletzt&&ChatHinweisGelesen){feldFokus=false;feld="chattext";feldMarke=chatText.Length;}
 }
 bool chatHinweisProbe;
 bool ChatHinweisGelesen{get=>Test?chatHinweisProbe:PlayerPrefs.GetInt("Chathinweis",0)>0;set{chatHinweisProbe=value;if(!Test)PlayerPrefs.SetInt("Chathinweis",value?1:0);}}
 void ChatZurueck(){if(FeldAktiv&&pad.zuletzt){FeldEnde();return;}if(chatMelden){chatMelden=false;return;}if(chatEinstellung){chatEinstellung=false;return;}FeldEnde();Fenster("");}

 void ChatSeite(){
   const float b=680,h=470;Fenstermass(b,h,false);float x=22,y=u.h-h-22;u.Tafel(x,y,b,h,.95f);
   if(!ChatDa){u.Wort("Keine Verbindung zur gemeinsamen Welt.",x+24,y+40,16,Text);if(u.Knopf("Schließen",x+b-174,y+h-62,150,40,true))Fenster("");return;}
   float ix=x+20,ib=b-40;
   int seite=u.Reiter(ChatReiter,0,ix,y+14,ib-52,34,14);if(seite>0){FeldEnde();if(seite==1)NetzFreundeOeffnen();else if(seite==2)NetzSucheOeffnen();else NetzGildeOeffnen();return;}
   if(u.Knopf("×",x+b-56,y+12,38,38,false,true,0,25)){FeldEnde();Fenster("");return;}
   float oben=y+60,unten=y+h-142,lh=unten-oben;
   if(!ChatHinweisGelesen)ChatHinweis(ix,oben,ib,y+h-20-oben);
   else if(chatEinstellung)ChatRegeln(ix,oben,ib,y+h-20-oben);
   else{
     if(chatTafel)ChatTastenfeld(ix,oben,ib,lh);else ChatListe(ix,oben,ib,lh);
     ChatEingabe(ix,unten+10,ib);
   }
   chatErstesBild=false;
 }
 void ChatHinweis(float x,float y,float b,float h){
   u.Wort("Bevor du schreibst",x,y+14,20,Gold,3);
   float yy=u.Absatz("Gespräche werden "+chatLage.tage+" Tage gespeichert. Die Moderation darf sie lesen, wenn sich jemand beschwert.",x,y+50,b,16,Elfen)+8;
   u.Absatz("Stört dich jemand, wähle die Zeile an. Dann kannst du die Person ausblenden oder die Nachricht melden.",x,yy,b,16,Text);
   if(u.Knopf("Verstanden",x+b-200,y+h-46,200,44,true)){ChatHinweisGelesen=true;if(!pad.zuletzt){feldFokus=false;feld="chattext";feldMarke=chatText.Length;}}
 }
 void ChatListe(float x,float y,float b,float h){
   ChatZeile wahl=null;foreach(var z in chatZeilen)if(z.id==chatWahl)wahl=z;
   float fuss=wahl==null?0:chatMelden?86:46;
   u.Mulde(x,y,b,h,.6f);
   if(chatZeilen.Count==0)u.Absatz("Noch ist es still. Umgebung hören alle im Umkreis von "+RoundToInt(chatLage.reichweite)+" Metern.",x+14,y+24,b-28,15,Grau);
   float yy=u.Rolle("chat",x+6,y+6,b-12,h-12-fuss)+1;const int g=15;int selbst=weltprobeLeitung.Selbst;
   foreach(var z in chatZeilen){
     bool eigen=z.von==selbst;string wer=ChatWer(z,eigen);float zeile=g*u.textSkala*1.32f,nb=u.Breite(wer,g,1)+8;
     // Der Name steht in der ersten Zeile, der Text läuft daneben, lange Namen bekommen eine eigene Zeile.
     bool eigeneZeile=nb>b*.42f;float tx=eigeneZeile?0:nb,tb=b-44-tx;int n=u.Zeilen(z.text,tb,g);float hoch=(n+(eigeneZeile?1:0))*zeile+8;
     if(!eigen&&u.Zeile(x+8,yy,b-28,hoch,z.id==chatWahl)){chatWahl=chatWahl==z.id?0:z.id;chatMelden=false;chatMeldung="";}
     u.Wort(wer,x+16,yy+4+zeile*.5f,g,ChatFarbe(z),1,0,0,1,b-44);
     u.Absatz(z.text,x+16+tx,yy+4+zeile*(eigeneZeile?1.5f:.5f),tb,g,Elfen,0,1.32f);
     yy+=hoch+2;
   }
   u.RollEnde(yy+4);
   if(wahl==null)return;
   float ky=y+h-fuss+2;
   if(!chatMelden){
     float k=(b-24-24)/4;
     if(u.Knopf("Flüstern",x+12,ky,k,36,false,!wahl.leitung,1,14)){chatKanal=3;chatAn=wahl.name;chatWahl=0;}
     if(u.Knopf("Ausblenden",x+20+k,ky,k,36,false,!ChatWartet&&!wahl.leitung,1,14))ChatAusblenden(wahl.von,true);
     if(u.Knopf("Befreunden",x+36+3*k,ky,k,36,false,!ChatWartet&&!wahl.leitung&&!NetzIstFreund(wahl.von)&&!NetzFreundGefragt(wahl.von),1,14))ChatSende(NetzJson("freundAnfragen","name",wahl.name),s=>ChatSage(s));
     if(u.Knopf("Melden",x+28+2*k,ky,k,36,false,!ChatWartet,1,14))chatMelden=true;
   }else{
     u.Wort("Was stört daran? Ein Klick schickt die Meldung ab.",x+14,ky+14,14,Stil.Warnung,1,0,0,1,b-150);
     if(u.Knopf("Doch nicht",x+b-124,ky-2,112,32,false,true,1,13)){chatMelden=false;return;}
     var gr=chatLage.gruende;float k=(b-24-6*(gr.Length-1))/Max(1,gr.Length);
     for(int i=0;i<gr.Length;i++)if(u.Knopf(HilfeText(gr[i],24),x+12+i*(k+6),ky+38,k,36,false,!ChatWartet,1,13))ChatMelden(wahl.id,gr[i]);
   }
 }
 static string ChatWer(ChatZeile z,bool eigen){
   if(z.leitung)return "Spielleitung "+z.name+(eigen?" an "+z.anName:"")+":";
   if(z.kanal=="fluestern")return eigen?"Du an "+z.anName+":":z.name+" flüstert:";
   return (z.kanal=="gruppe"?"Gruppe · ":z.kanal=="gilde"?"Gilde · ":"")+(eigen?"Du":z.name)+":";
 }
 void ChatEingabe(float x,float y,float b){
   bool stumm=chatLage.stumm,frei=chatLage.an&&!stumm;
   int neu=u.Reiter(ChatNamen,chatKanal,x,y,b-236,32,13);if(neu!=chatKanal){chatKanal=neu;chatMeldung="";}
   if(u.Knopf(chatTafel?"Gespräch":"Tastenfeld",x+b-226,y-1,116,34,chatTafel,true,1,13)){chatTafel=!chatTafel;FeldEnde();}
   if(u.Knopf("Regeln",x+b-102,y-1,102,34,false,true,1,13)){chatEinstellung=true;FeldEnde();}
   float fx=x,fy=y+42;if(chatKanal==3){Textfeld("chatan",ref chatAn,x,fy,170,40,23,"An wen?",false,frei);fx+=178;}
   bool los=Textfeld("chattext",ref chatText,fx,fy,x+b-110-fx,40,chatLage.laenge,!chatLage.an?"Der Chat ist gerade abgeschaltet.":stumm?"Du bist stummgeschaltet.":"Nachricht",false,frei);
   if(chatErstesBild)los=false; // dasselbe Enter, das geöffnet hat
   if(los&&chatText.Trim()==""){FeldEnde();Fenster("");return;}
   if(u.Knopf("Senden",x+b-102,fy,102,40,true,frei&&chatText.Trim()!=""&&!ChatWartet)||los&&!ChatWartet)ChatSenden();
   string t=chatMeldung!=""?(chatSchlecht?"! ":"")+chatMeldung:stumm?"Stumm "+Bis(chatLage.stummBis)+(string.IsNullOrEmpty(chatLage.stummGrund)?"":": "+HilfeText(chatLage.stummGrund,200)):chatText.Length>chatLage.laenge-40?"Noch "+(chatLage.laenge-chatText.Length)+" Zeichen":"";
   if(t!="")u.Absatz(t,x,fy+54,b,13,chatMeldung!=""?chatSchlecht?Stil.Schlecht:Stil.Gut:stumm?Stil.Warnung:Grau,1,1.25f);
 }
 // Schreiben ohne Tastatur: fertige Sätze und Buchstaben, alles mit dem Fokus erreichbar
 void ChatTastenfeld(float x,float y,float b,float h){
   float k=(b-3*6)/4;for(int i=0;i<ChatSchnell.Length;i++)if(u.Knopf(ChatSchnell[i],x+i%4*(k+6),y+i/4*36,k,32,false,true,1,13))ChatTippe(chatText==""||chatText.EndsWith(" ")?ChatSchnell[i]:" "+ChatSchnell[i]);
   float oy=y+78,g=(b-9*5)/10,zh=Min(34,(h-78)/6);
   for(int r=0;r<ChatBuchstaben.Length;r++)for(int i=0;i<ChatBuchstaben[r].Length;i++){
     char c=ChatBuchstaben[r][i];if(chatGross&&c!='ß')c=char.ToUpper(c);
     if(u.Knopf(c.ToString(),x+i*(g+5),oy+r*zh,g,zh-4,false,true,1,14)){ChatTippe(c.ToString());chatGross=false;}
   }
   float ly=oy+5*zh;
   if(u.Knopf("Groß",x,ly,110,zh-4,chatGross,true,1,13))chatGross=!chatGross;
   if(u.Knopf("Leerzeichen",x+116,ly,b-116-262,zh-4,false,true,1,13))ChatTippe(" ");
   if(u.Knopf("Löschen",x+b-256,ly,125,zh-4,false,chatText!="",1,13))chatText=chatText.Substring(0,chatText.Length-1);
   if(u.Knopf("Alles löschen",x+b-125,ly,125,zh-4,false,chatText!="",1,13))chatText="";
 }
 void ChatTippe(string s){string neu=chatText+s;if(neu.Length<=chatLage.laenge)chatText=neu;}
 void ChatRegeln(float x,float y,float b,float h){
   u.Wort("Wer darf dir flüstern?",x,y+12,17,Gold,1);string[] w={"alle","bekannte","niemand"},n={"Alle","Bekannte","Niemand"};float k=(b-12)/3;
   for(int i=0;i<3;i++)if(u.Knopf(n[i],x+i*(k+6),y+32,k,38,chatLage.fluestern==w[i],!ChatWartet,1,14)&&chatLage.fluestern!=w[i])ChatSende(NetzJson("chatWahl","fluestern",w[i]),s=>ChatSage(s));
   float yy=u.Absatz("Bekannte sind deine Gruppe, deine Freunde und alle, die du zuletzt selbst angeflüstert hast. Gespräche werden "+chatLage.tage+" Tage gespeichert, die Moderation darf sie bei Beschwerden lesen.",x,y+92,b,14,Text);
   u.Wort("Ausgeblendet",x,yy+12,17,Gold,1);yy+=30;float lh=y+h-56-yy;var l=chatLage.ausgeblendet;
   u.Mulde(x,yy,b,lh,.6f);if(l.Length==0)u.Wort("Niemand.",x+14,yy+22,15,Grau);
   float zy=u.Rolle("chataus",x+6,yy+6,b-12,lh-12)+1;
   foreach(var p in l){if(p==null)continue;u.Wort(NetzText(p.name),x+16,zy+19,15,Elfen,0,0,0,1,b-200);if(u.Knopf("Wieder zeigen",x+b-172,zy,144,36,false,!ChatWartet,1,13))ChatAusblenden(p.id,false);zy+=42;}
   u.RollEnde(zy);
   if(chatMeldung!="")u.Absatz((chatSchlecht?"! ":"")+chatMeldung,x,y+h-24,b-180,13,chatSchlecht?Stil.Schlecht:Stil.Gut,1,1.25f);
   if(u.Knopf("Zurück",x+b-160,y+h-42,160,42,true)){chatEinstellung=false;chatMeldung="";}
 }
 // Im Spiel: die letzten Zeilen über dem Hinweis unten links. Beim Wandern verschwinden sie schneller.
 void ChatHud(){
   if(!ChatDa)return;
   float dauer=ChatWandert?4:14,unten=u.h-88,b=Min(380,u.w*.29f);const int g=14;float zeile=g*u.textSkala*1.3f;int gezeigt=0;
   for(int i=chatZeilen.Count-1;i>=0&&gezeigt<5;i--){
     var z=chatZeilen[i];float alter=Time.unscaledTime-z.da,a=Clamp01(dauer+1-alter);if(a<=.02f)break;
     string t=ChatWer(z,z.von==weltprobeLeitung.Selbst)+" "+z.text;int n=u.Zeilen(t,b-20,g);float hoch=n*zeile+8;unten-=hoch+3;if(unten<u.h*.45f)break;
     u.Grund(20,unten,b,hoch,Dunkel,.84f*a);u.Grund(20,unten,2,hoch,ChatFarbe(z),.9f*a);
     if(a>.35f)u.Absatz(t,32,unten+4+zeile*.5f,b-20,g,ChatFarbe(z),0,1.3f);
     gezeigt++;
   }
   string taste=padAnzeige?PN(PB.Auswahl):"Enter";
   if(gezeigt==0&&ChatWandert&&chatNeu==0)return;
   u.Wort(taste+" · Chat"+(chatNeu>0?" · "+chatNeu+" neu":""),24,unten-14,13,chatNeu>0?Gold:Grau);
 }
}
}
