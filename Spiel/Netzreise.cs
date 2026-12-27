using UnityEngine;
namespace Aschflut {
// Narrow private movement demonstration; all networking remains in Weltleitung.
public partial class Ablauf {
 internal const int NetzWeltsaat=63533777;
 Weltleitung weltprobeLeitung;bool weltprobeTemporaer,weltprobeBewegt;string weltprobeForm,weltprobeName,weltprobeRolle;int weltprobePort,weltprobeFigur;float weltprobeSendezeit;
 string WeltkontoRoot=>Test?report:System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),"Aschflut");
 internal System.Func<KeyCode,bool> WeltprobeTaste;internal System.Func<bool> WeltprobeFokus;
 bool WeltTaste(KeyCode k)=>WeltprobeTaste!=null?WeltprobeTaste(k):Halt(k);
 bool WeltprobeAktiv=>weltprobeLeitung!=null&&weltprobeTemporaer;
 void WeltprobeStart(){
  string name=Arg("--weltname"),rolle=Arg("--weltrolle"),form=Arg("--weltform");
  if(!int.TryParse(Arg("--weltport"),out int port)||port<1||port>65535||string.IsNullOrWhiteSpace(name)||name.Length<2||name.Length>23||!char.IsLetter(name[0])||!Netzklassen.Gilt(rolle)||(form!="m"&&form!="w")){Melde("Privater Weltversuch: ungültige Startparameter.",8);return;}
  string ticket="";if(Flag("--weltkonto")){try{ticket=Netzkonto.Laden(WeltkontoRoot,port,name);if(string.IsNullOrEmpty(ticket))throw new System.InvalidOperationException();}catch{Melde("Gespeichertes Weltkonto nicht verfügbar.",8);return;}}
  int figur=form=="m"?3:0;string gewuenscht=Arg("--weltfigur");if(gewuenscht!=null&&(!int.TryParse(gewuenscht,out figur)||form=="m"&&(figur<3||figur>5)||form=="w"&&(figur<0||figur>2))){Melde("Figur passt nicht zur gewählten Form.",8);return;}
  WeltprobeVerbinden(port,name,rolle,form,ticket,figur);
 }
 void WeltprobeVerbinden(int port,string name,string rolle,string form,string ticket,int figur){
  weltprobeName=name;weltprobePort=port;weltprobeRolle=rolle;weltprobeFigur=figur;weltprobeTemporaer=true;weltprobeForm=form;var f=new Fahrt(figur>=3?0:figur,0,2,NetzWeltsaat);f.k.gegner.Clear();f.NetzAuge=cam;f.NetzbildVorbereiten(true);Einschiffen(f);if(held!=null)held.ort.gameObject.SetActive(false);
  BelegLeeren();weltprobeLeitung=new Weltleitung();weltprobeLeitung.Meldung+=NetzMeldung;weltprobeLeitung.Start(port,name,rolle,form,ticket,figur);ticket=null;weltprobeSendezeit=0;Melde("Privater Weltversuch: Verbindung wird aufgebaut.",4);
 }
 Vector2 WeltprobeEingabe(){if(!Frei||!(WeltprobeFokus!=null?WeltprobeFokus():Application.isFocused))return Vector2.zero;float x=(WeltTaste(KeyCode.D)?1:0)-(WeltTaste(KeyCode.A)?1:0),y=(WeltTaste(KeyCode.S)?1:0)-(WeltTaste(KeyCode.W)?1:0);return Vector2.ClampMagnitude(new Vector2(Mathf.Cos(spielWinkel)*x+Mathf.Sin(spielWinkel)*y,-Mathf.Sin(spielWinkel)*x+Mathf.Cos(spielWinkel)*y),1);}
 Weltleitung netzKameraAuf;string netzTrennung="";
 void WeltprobeVor(float dt,Vector2 lauf){
  var netz=weltprobeLeitung;if(netz==null)return;netz.Ticken();
  if(netz.Fehler!=null){BelegGetrennt();fahrt?.NetzbildLoeschen();netz.Meldung-=NetzMeldung;netz.Dispose();weltprobeLeitung=null;NetzZustandLoeschen();fahrt?.Stopp();if(held!=null)held.ort.gameObject.SetActive(true);Melde(netz.Auskunft+" · Esc zurück zum Titel.",8);netzTrennung="";return;}
  if(!netz.Bereit){
   // Beim ersten Bild ohne Verbindung alles Offene verwerfen: Der Server schickt den Stand nach der Rückkehr neu.
   if(netz.Unterbrochen&&!belegGetrennt){NetzOffenMerken();BelegGetrennt();NetzZustandLoeschen();fahrt?.Stopp();weltprobeBewegt=false;}
   if(netz.Auskunft!=netzTrennung){netzTrennung=netz.Auskunft;Melde(netzTrennung,20);}
   return;
  }
  if(netzTrennung!=""){if(belegGetrennt){var da=NetzWiederDa();Melde(da,da.Length>40?10:4);}else if(meldung==netzTrennung)meldungBis=0;netzTrennung="";}
  HilfeTick();ChatTick(Time.unscaledDeltaTime);NetzMuehleTick();NetzWegeTick();NetzKraftTick(Time.unscaledDeltaTime);NetzKuensteTick();
  if(belegGetrennt)BelegLeeren();
  if(belegVorschauAktiv)return;
  if(netzWandert=NetzUmzugPlanen())return;
  belegWunsch=lauf;
  if(netzKameraAuf!=netz){
    foreach(var n in netz.Figuren)if(n!=null&&n.id==netz.Selbst&&NetzKoordinate(n.blick)){
      fahrt.p.winkel=-n.blick*Mathf.Deg2Rad;StartKamera();netzKameraAuf=netz;return;
    }
    return;
  }
  weltprobeSendezeit-=dt;bool bewegt=lauf.sqrMagnitude>.0001f,stop=weltprobeBewegt&&!bewegt;
  if(weltprobeSendezeit<=0||stop){
     weltprobeSendezeit=.1f;float winkel=bewegt?-Fahrt.Winkel(lauf)*Mathf.Rad2Deg:-(Time.unscaledTime<netzBlickBis?netzBlick:fahrt.p.winkel)*Mathf.Rad2Deg;
     int vorher=netz.LetzteNummer;
     if(netz.Lauf(lauf.x,lauf.y,winkel)){
       weltprobeBewegt=bewegt;
       // Auch gedrosselte Richtungen können true liefern, ohne ein Paket einzureihen.
       if(netz.LetzteNummer!=vorher)BelegGesendet(lauf,winkel,netz.LetzteNummer);
     }
   }
 }
 void WeltprobeNach(float dt){
  var netz=weltprobeLeitung;var f=fahrt;if(netz==null||f==null||!netz.Bereit||netzWandert)return;
  var vorUebernahme=f.p.ort;
  foreach(var n in netz.Figuren)if(n!=null&&n.id==netz.Selbst&&!float.IsNaN(n.x)&&!float.IsInfinity(n.x)&&!float.IsNaN(n.z)&&!float.IsInfinity(n.z)&&!float.IsNaN(n.blick)&&!float.IsInfinity(n.blick)){
    f.p.ort=new Vector2(n.x,n.z);f.p.winkel=-n.blick*Mathf.Deg2Rad;f.p.tempo=n.aktion=="lauf"?1:0;break;
  }
  BelegAufnehmen(netz,f,vorUebernahme);NetzraumStand(f,dt);NetzraumFiguren(f);NetzTierBildTick(f,dt);
  f.NetzAuge=cam;f.NetzSichtlinie=WeltBeschriftungSichtbar;f.NetzEigeneId=netz.Selbst;f.NetzbildAktualisieren(NetzMitLehrer(NetzMitOdo(netz.Figuren)),int.MinValue,dt);if(!f.g.Bruch)return;NetzBautenTick(dt);AushangWelt();NetzArbeitTick(dt,netz.Figuren);
 }
 static int NetzMerkfigur(NetzFigur n)=>n.form=="m"?Mathf.Clamp(n.figurenId,3,5):Mathf.Clamp(n.figurenId,0,2);
 void WeltkontoSichern(){
  if(weltprobeLeitung==null||!weltprobeLeitung.Bereit||string.IsNullOrEmpty(weltprobeLeitung.Ticket)){netzHinweis="Noch kein Konto zum Merken verfügbar.";return;}
  try{
   int figur=weltprobeFigur;string rolle=weltprobeRolle,form=weltprobeForm;
   foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.id==weltprobeLeitung.Selbst){
    figur=NetzMerkfigur(n);rolle=n.rolle;form=n.form;break;
   }
   Netzkonto.Sichern(WeltkontoRoot,weltprobePort,weltprobeName,weltprobeLeitung.Ticket,form,rolle,figur);
   netzHinweis="Konto für dieses Windows-Profil geschützt gespeichert.";
  }catch{netzHinweis="Konto konnte nicht geschützt gespeichert werden.";}
 }
 void WeltkontoWegwerfen(){try{Netzkonto.Vergessen(WeltkontoRoot,weltprobePort,weltprobeName);}catch{netzHinweis="Gespeichertes Konto konnte nicht gelöscht werden.";return;}var l=weltprobeLeitung;if(l!=null){l.TicketWegwerfen();l.Meldung-=NetzMeldung;l.Dispose();weltprobeLeitung=null;}fahrt?.NetzbildLoeschen();fahrt?.Stopp();if(held!=null)held.ort.gameObject.SetActive(true);NetzZustandLoeschen();BelegLeeren();Melde("Sitzung verworfen · Esc zurück zum Titel.",6);}
 void WeltprobeEnde(){netzKameraAuf=null;BelegLeeren();if(weltprobeLeitung!=null){weltprobeLeitung.TicketWegwerfen();weltprobeLeitung.Meldung-=NetzMeldung;weltprobeLeitung.Dispose();weltprobeLeitung=null;}NetzZustandLoeschen();fahrt?.NetzbildLoeschen();weltprobeTemporaer=weltprobeBewegt=false;weltprobeForm=weltprobeName=weltprobeRolle=null;weltprobePort=weltprobeFigur=0;}
}
}
