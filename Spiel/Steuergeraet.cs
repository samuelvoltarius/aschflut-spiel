using UnityEngine;
using System;
using System.Runtime.InteropServices;
using static UnityEngine.Mathf;
namespace Aschflut {
// Controller über XInput (beide Sticks, Trigger, Steuerkreuz) samt Menüfokus für Tastatur und Controller.
// Standard, änderbar in Spiel/Controllerbelegung.cs: linker Stick laufen, rechter Stick umsehen, RT Angriff, LT zweiter Angriff, A ansprechen, B ausweichen,
// X Rubintrank, Y Sprung, LB halten + A/B/X/Y Zauber 1 bis 4, RB Kampfstil, Steuerkreuz Inventar, Runen, Tränke,
// R3 Ziel festhalten, Ansichtstaste Karte, Menütaste Pause.
public sealed class Steuergeraet {
 [StructLayout(LayoutKind.Sequential)] struct Stand {public uint paket;public ushort tasten;public byte lt,rt;public short lx,ly,rx,ry;}
 [DllImport("xinput1_4.dll",EntryPoint="XInputGetState")] static extern uint Lies(uint nr,out Stand s);
 public const int Hoch=1,Runter=2,Links=4,Rechts=8,Start=16,Ansicht=32,L3=64,R3=128,LB=256,RB=512,A=4096,B=8192,X=16384,Y=32768,LT=1<<16,RT=1<<17;
 public bool da,zuletzt; // zuletzt: letzte Eingabe kam vom Controller
 public Vector2 links,rechts;public float lt,rt;
 int jetzt,vorher;float suche;bool tot;uint nr;
 public bool Neu(int t)=>da&&(jetzt&t)!=0&&(vorher&t)==0;
 public bool An(int t)=>da&&(jetzt&t)!=0;
 public int Gehalten=>da?jetzt:0;
 static Vector2 Zone(short x,short y){var v=new Vector2(x/32767f,y/32767f);float m=v.magnitude;return m<.22f?default:v/m*Clamp01((m-.22f)/.74f);}
 public void Takt(bool fokus){
   vorher=jetzt;
   if(tot)return;
   if(!da&&Time.unscaledTime<suche)return;
   Stand s=default;bool gut=false;
   try{
     if(da)gut=Lies(nr,out s)==0;
     else for(uint i=0;i<4&&!gut;i++)if(Lies(i,out s)==0){nr=i;gut=true;}
   }catch(Exception){tot=true;}
   if(!gut||!fokus){if(!gut){da=false;suche=Time.unscaledTime+2;}jetzt=0;links=rechts=default;lt=rt=0;return;}
   if(!da){da=true;vorher=s.tasten;}
   Setze(s.tasten,Zone(s.lx,s.ly),Zone(s.rx,s.ry),s.lt/255f,s.rt/255f);
 }
 void Setze(int tasten,Vector2 l,Vector2 r,float zl,float zr){
   tasten=tasten&0xffff|(zl>.35f?LT:0)|(zr>.35f?RT:0); // Trigger zählen ab gut einem Drittel als Taste
   jetzt=tasten;links=l;rechts=r;lt=zl;rt=zr;
   if(tasten!=vorher||l!=default||r!=default||zl>.3f||zr>.3f)zuletzt=true;
 }
 // Probe: Zustand ohne Gerät vorgeben
 public void Pruefe(int tasten,Vector2 l=default,Vector2 r=default,float zl=0,float zr=0){vorher=jetzt;da=true;Setze(tasten,l,r,zl,zr);}
}
public partial class Ablauf {
 readonly Steuergeraet pad=new Steuergeraet();
 bool padProbe,fokusBestaetigt;int fokusVerbraucht;string fokusSeite="";float fokusTakt;int fokusHaltX,fokusHaltY;Vector3 mausVorher;
 bool Menue=>ort!=Ort.Reise||fenster!=""||hilfe||vorOrt;
 // Seiten, die hoch/runter (oder alles) selbst belegen; dort wandert der Fokus nur mit links/rechts.
 bool EigeneListe=>ort==Ort.Titel?titelUntermenu==0||belSeite&&!belPad:ort==Ort.Reise&&!hilfe&&(belSeite&&!belPad||fenster=="buch"||JagdbankOffen&&(fenster=="schmiede"||fenster=="sack")||fenster=="karte"&&(!auftragsAnsicht||!rufBlatt&&!dienstAnsicht));
 bool FokusErlaubt=>Menue&&!standbild&&!gestaltOffen&&!kameraSeite&&!BelFangen&&!FeldAktiv&&(ort==Ort.Titel&&titelUntermenu!=3||ort==Ort.Atelier&&pad.zuletzt&&!hilfe&&!versteckt||ort==Ort.Reise&&fenster!="netz"&&fenster!="netzkontext");
 // Taste ist in diesem Bild schon für den Fokus verbraucht
 bool FokusSperrt(KeyCode k)=>fokusBestaetigt&&(k==KeyCode.Return||k==KeyCode.KeypadEnter||k==KeyCode.JoystickButton0)
   ||fokusVerbraucht==1&&(k==KeyCode.LeftArrow||k==KeyCode.RightArrow)||fokusVerbraucht==2&&(k==KeyCode.UpArrow||k==KeyCode.DownArrow);
 bool PadTaste(KeyCode k){
   if(!pad.da)return false;
   if(PadFangen)return k==KeyCode.Escape&&pad.Neu(Steuergeraet.Start); // Tasten gehören gerade der Aufnahme
   // Mit XInput kommen die Knöpfe nur von hier, sonst zählte Unity denselben Druck ein Bild später noch einmal.
   if(k>=KeyCode.JoystickButton0)return k<=KeyCode.JoystickButton5&&pad.Neu(k==KeyCode.JoystickButton0?Steuergeraet.A:k==KeyCode.JoystickButton1?Steuergeraet.B:k==KeyCode.JoystickButton2?Steuergeraet.X:k==KeyCode.JoystickButton3?Steuergeraet.Y:k==KeyCode.JoystickButton4?Steuergeraet.LB:Steuergeraet.RB);
   if(k==KeyCode.Escape&&pad.Neu(Steuergeraet.Start)&&!Menue)return true;
   if(Menue){
     bool eigen=ort==Ort.Reise&&!hilfe&&(fenster=="karte"||JagdbankOffen);
     if(k==KeyCode.Escape)return (!eigen||BelFangen)&&pad.Neu(Steuergeraet.B)||fenster=="karte"&&PadNeu(PB.Karte)||pad.Neu(Steuergeraet.Start);
     if(k==KeyCode.Return)return !eigen&&pad.Neu(Steuergeraet.A);
     if(k==KeyCode.DownArrow)return padStoss.y<0;if(k==KeyCode.UpArrow)return padStoss.y>0;
     if(k==KeyCode.RightArrow)return padStoss.x>0;if(k==KeyCode.LeftArrow)return padStoss.x<0;
     return false;
   }
   if(standbild)return k==KeyCode.Escape&&pad.Neu(Steuergeraet.B);
   if(fahrt!=null&&!fahrt.Einweisung.Laeuft&&EinweisungMoeglich&&Einweisung.Angebot(fahrt.s)){if(k==KeyCode.Return)return pad.Neu(Steuergeraet.A);if(k==KeyCode.Backspace)return pad.Neu(Steuergeraet.B);}
   if(WeltprobeAktiv&&k==KeyCode.Space)return PadNeu(PB.Ausweichen); // Netzwelt: Leertaste greift das gewählte Ziel an
   if(k==TasteFuer(Bel.Ausweichen))return PadNeu(PB.Ausweichen);if(k==TasteFuer(Bel.Springen))return PadNeu(PB.Springen);
   switch(k){
     case KeyCode.Alpha1:return PadNeu(PB.Zauber1);case KeyCode.Alpha2:return PadNeu(PB.Zauber2);
     case KeyCode.Alpha3:return PadNeu(PB.Zauber3);case KeyCode.Alpha4:return PadNeu(PB.Zauber4);
     case KeyCode.Return:return fahrt!=null&&fahrt.Liegend&&fahrt.p.angebot>0&&pad.Neu(Steuergeraet.A);
     case KeyCode.Alpha5:case KeyCode.Alpha6:case KeyCode.Alpha7:case KeyCode.Alpha8:case KeyCode.Alpha9:return RolleNeu(k-KeyCode.Alpha5);
     case KeyCode.V:return PadNeu(PB.Perspektive);case KeyCode.X:return PadNeu(PB.Schulterseite);
   }
   return false;
 }
 Vector2 padStoss;
 void FokusLauf(){
   if(!Test)pad.Takt(Application.isFocused);
   padSperre=Menue?0x3ffff:padSperre&pad.Gehalten; // im Fenster gedrückte Tasten wirken im Spiel erst nach dem Loslassen
   fokusBestaetigt=false;fokusVerbraucht=0;padStoss=default;
   // Maus oder Klick übernimmt sofort wieder
   if(!Test){
     var m=Input.mousePosition;bool maus=(m-mausVorher).sqrMagnitude>9||Input.GetMouseButtonDown(0)||Input.GetMouseButtonDown(1);
     if(maus){mausVorher=m;if(u.fokusAn)u.fokusAn=false;}
     if(maus||Input.anyKeyDown&&!Input.GetKeyDown(KeyCode.JoystickButton0)&&pad.links==default&&pad.rechts==default&&!pad.An(0x3ffff))pad.zuletzt=false;
   }
   if(pad.zuletzt!=padAnzeige){padAnzeige=pad.zuletzt;BelSpiegeln();}
   if(!Menue){u.fokusAn=false;fokusSeite="";return;}
   int px=pad.An(Steuergeraet.Rechts)||pad.links.x>.55f?1:pad.An(Steuergeraet.Links)||pad.links.x<-.55f?-1:0,py=px!=0?0:pad.An(Steuergeraet.Runter)||pad.links.y<-.55f?1:pad.An(Steuergeraet.Hoch)||pad.links.y>.55f?-1:0;
   int kx=Pfeil(KeyCode.RightArrow)?1:Pfeil(KeyCode.LeftArrow)?-1:0,ky=Pfeil(KeyCode.DownArrow)?1:Pfeil(KeyCode.UpArrow)?-1:0;
   int dx=px!=0?px:kx,dy=dx!=0?0:py!=0?py:ky;
   // Gehalten wiederholt sich die Bewegung nach kurzer Pause
   bool stoss=false;
   if(dx!=fokusHaltX||dy!=fokusHaltY){fokusHaltX=dx;fokusHaltY=dy;fokusTakt=.38f;stoss=dx!=0||dy!=0;}
   else if(dx!=0||dy!=0){fokusTakt-=Time.unscaledDeltaTime;if(fokusTakt<=0){fokusTakt=.11f;stoss=true;}}
   if(Test)fokusHaltX=fokusHaltY=0;
   if(stoss&&(px!=0||py!=0))padStoss=new Vector2(px,-py);
   if(!FokusErlaubt){u.fokusAn=false;return;}
   string seite=SeiteName;bool neu=seite!=fokusSeite;fokusSeite=seite;
   if(neu){u.FokusNeu();if(!u.fokusAn&&(pad.zuletzt||vorOrt&&!hilfe)&&!EigeneListe)u.fokusAn=true;else if(EigeneListe)u.fokusAn=false;}
   bool reihe=EigeneListe;
   if(stoss&&(!Test||fokusProbe)){
     if(reihe&&dy!=0)u.fokusAn=false;
     else if(u.FokusWeiter(dx,dy,reihe))fokusVerbraucht=dx!=0?1:2;
   }
   if(!u.fokusAn)return;
   bool ja=Gedrueckt(KeyCode.Return)||Gedrueckt(KeyCode.KeypadEnter)||Gedrueckt(KeyCode.JoystickButton0)||pad.Neu(Steuergeraet.A);
   u.FokusZeiger(ja,Gedrueckt(KeyCode.JoystickButton2)&&fenster!="karte");fokusBestaetigt=ja;
 }
 bool fokusProbe,padAnzeige;
 bool Pfeil(KeyCode k)=>Test?k==testTaste:Input.GetKey(k);
 string SeiteName=>ort+"|"+vorOrt+titelUntermenu+fenster+hilfe+lesbarkeitSeite+bildSeite+belSeite+belPad+klassenAnsicht+talentAnsicht+ausbildungAnsicht+rollenMenue+taschenVerwaltung+HebenOffen+JagdbankOffen+auftragsAnsicht+dienstAnsicht+rufBlatt+HilfeSeite;
 // Laufrichtung des Sticks in Bildschirmachsen wie D-A und S-W
 Vector2 PadLauf=>Test&&!padProbe||!pad.da?default:new Vector2(pad.links.x,-pad.links.y);
 bool PadLangsam=>pad.da&&pad.links!=default&&pad.links.magnitude<.55f;
 void PadKamera(bool schulter){
   if(!pad.da||pad.rechts==default)return;float dt=Min(Time.unscaledDeltaTime,.05f)*empfindlich;if(padProbe)dt=.02f;
   var r=pad.rechts*pad.rechts.magnitude;
   if(schulter){spielWinkel=Fahrt.Abstand(0,spielWinkel-r.x*2.9f*dt);spielNeigung=Clamp(spielNeigung-r.y*1.7f*dt*(yUmkehren?-1:1),-.546f,.93f);}
   else{spielWinkel+=r.x*2.4f*dt;spielNeigung=Clamp(spielNeigung-r.y*1.3f*dt,.21f,1.43f);}
 }
}
}
