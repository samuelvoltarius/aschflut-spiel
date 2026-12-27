using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Spielt eine Szene ab. Das Spiel steht dabei vollständig still. Ort, Uhr, Gegner und Wetter der Szene
// gelten nur innerhalb eines einzelnen Bildaufbaus und werden sofort danach zurückgesetzt. Deshalb kann
// eine Szene keinen Spielstand verändern, auch nicht bei Abbruch, Absturz oder Beenden mittendrin.
public partial class Ablauf {
 Szene szene;int szenenNr;float szenenZeit,szenenUhr;bool szenenPause;Action szenenDanach;
 Einstellung Szenenbild=>szene==null||szenenNr>=szene.bilder.Count?null:szene.bilder[szenenNr];
 RenderTexture szenenBlende;float blendeRest,blendeDauer;
 readonly List<Gestalt> statisten=new List<Gestalt>();readonly List<Berufstracht> statistenTracht=new List<Berufstracht>();
 readonly List<Wache> szenenTiere=new List<Wache>();
 readonly System.Diagnostics.Stopwatch szenenMessung=new System.Diagnostics.Stopwatch();
 Vector3 reiseAuge;Quaternion reiseDrehung;float reiseFov;
 // Doppel: Der Schmied arbeitet im Hintergrund weiter, ohne dass seine Arbeitszeit im Spielstand läuft.
 readonly List<(Transform t,Vector3 p)> versenkt=new List<(Transform t,Vector3 p)>();
 SchmiedPerson szenenSchmied;Szenenflut flut;
 static T Doppel<T>(T a) where T:class=>a==null?null:JsonUtility.FromJson<T>(JsonUtility.ToJson(a));

 void SzeneBeginnen(Szene neu,Action danachTun=null){
   if(neu==null||neu.bilder.Count==0||fahrt==null||ort!=Ort.Reise&&ort!=Ort.Erstellung||szene!=null||fahrt.p.hp<=0)return;
   if(standbild)FotoEnde();
   if(fenster!=""&&fenster!="szene")Fenster("");
   ton.Ruhe();hilfe=versteckt=kampfKlick=false;meldungBis=0;fahrt.Stopp();fahrt.ausgabe.Clear();
   funkeln.Leeren();FangMaus(false);fundlicht?.Dispose();if(fundlicht!=null)fundlicht=new Fundortlicht();erinnerungslicht?.Dispose();if(erinnerungslicht!=null)erinnerungslicht=new Erinnerungslicht();
   // Endpunkt der letzten Fahrt: die Kamera, mit der die Reise danach weitergeht.
   if(ort==Ort.Reise){StartKamera();InsBild(.6f,true);}
   reiseAuge=cam.transform.position;reiseDrehung=cam.transform.rotation;reiseFov=cam.fieldOfView;
   szene=neu;szenenNr=0;szenenZeit=szenenUhr=0;szenenPause=false;szenenDanach=danachTun;fenster="szene";blendeRest=0;
   szenenSchmied=Doppel(fahrt.s.schmiedperson);
   foreach(var e in neu.bilder)if(!float.IsNaN(e.flutVon)){flut=Szenenflut.Versuche();break;}
   int n=0;foreach(var e in neu.bilder)n=Max(n,e.statisten.Count);
   for(int i=0;i<n;i++){var g=GastImSpiel(3);g.ort.name="Statist "+i;g.Zeige(false);statisten.Add(g);statistenTracht.Add(null);}
   // Trachten gleich jetzt laden, solange das Bild schwarz ist. Sonst stockt der Schnitt mitten in der Szene.
   foreach(var e in neu.bilder)for(int i=0;i<e.statisten.Count;i++)if(e.statisten[i].tracht>=0&&statistenTracht[i]==null)statistenTracht[i]=Berufstracht.Versuche(statisten[i],e.statisten[i].tracht);
   SzenenbooteLaden(neu);
   foreach(var a in tiere.Values)a.Zeige(false);
   EinstellungBeginnen();
 }
 void EinstellungBeginnen(){
   var e=Szenenbild;szenenZeit=0;
   wegtafeln?.Zeigen(e.zurReise); // Entfernungsschilder stören jedes Bild, erst zur freien Reise stehen sie wieder da
   for(int i=0;i<statisten.Count;i++){
     bool an=i<e.statisten.Count;statisten[i].Zeige(false);
     if(an&&e.statisten[i].tracht>=0&&statistenTracht[i]==null)statistenTracht[i]=Berufstracht.Versuche(statisten[i],e.statisten[i].tracht);
   }
   // Zwei Vorläufe ohne Zeit: Gewand, Boden und Schatten sitzen, bevor das erste Bild zu sehen ist.
   SzenenAufbau(.27f,true);SzenenAufbau(1/60f,false);
 }
 // Die eigene Rahmenschleife der Szene, ersetzt Reise(dt) solange sie läuft.
 void SzenenTakt(float dt){
   var e=Szenenbild;bool ende=false;
   // Lesbarkeit und Tasten zuerst, damit ein Druck sofort wirkt.
   if(SzenenTasten()){SzeneEnde();return;}
   float s=szenenPause?0:Min(dt,.1f);
   float vor=szenenZeit;szenenZeit+=s;szenenUhr+=s;blendeRest=Max(0,blendeRest-s);
   foreach(var t in e.toene)if(!szenenPause&&t.bei>=vor&&t.bei<szenenZeit)SzenenTon(t,e);
   if(!szenenPause)ErzaehlerTakt(e,vor,szenenZeit);
   if(szenenZeit>=e.dauer){
     if(szenenNr+1<szene.bilder.Count){
       var neu=szene.bilder[szenenNr+1];
       if(neu.ueberblenden>0&&e.blendeAus<=0)BildFesthalten(neu.ueberblenden);
       szenenNr++;EinstellungBeginnen();e=Szenenbild;
     }else ende=true;
   }
   if(ende){SzeneEnde();return;}
   still=false;ton.Wechsel(e.musik,fahrt.g.id);
   if(ratgeber?.kopf!=null)ratgeber.kopf.Sprechen(ton.Lesung.StartsWith("v-docht")?ton.Silbe:default);
   SzenenAufbau(s,false);
   SzenenHud();
 }
 void SzenenTon(Szenenton t,Einstellung e){
   if(t.art=="bruch")ton.Bruch(t.name,t.laut,t.hoehe);
   else if(t.art=="stimme"){string text="";foreach(var u in e.texte)if(Abs(u.von-t.bei)<.6f)text=u.text;ton.Spreche("v-"+t.name,text);}
   else ton.Effekt(t.name,t.laut,t.hoehe);
 }
 // Ein Bild der Szene. Alles, was dem Spielstand gehört, wird vorher gemerkt und im finally zurückgegeben.
 void SzenenAufbau(float dt,bool direkt){
   var f=fahrt;var e=Szenenbild;var p=f.p;if(e==null)return;
   var ort0=p.ort;float winkel0=p.winkel,schritt0=p.schritt,tempo0=p.tempo,zeit0=f.k.zeit;bool langsam0=p.langsam,unterwegs0=p.unterwegs;int kunst0=p.kunst;
   var gegner0=f.k.gegner;var uebersicht0=f.s.uebersicht;var schmied0=f.s.schmiedperson;bool geaendert0=f.geaendert;
   float u=Clamp01(szenenZeit/Max(.01f,e.dauer));
   try{
     f.k.zeit=zeit0+szenenUhr;f.k.gegner=szenenTiere;f.s.uebersicht=false;f.s.schmiedperson=szenenSchmied;
     Weltzeit.Szenenphase=Repeat(e.lichtBis>=e.lichtVon?Lerp(e.lichtVon,e.lichtBis,u):Lerp(e.lichtVon,e.lichtBis,u),1);
     p.kunst=-1;p.langsam=true;p.unterwegs=false;p.tempo=0;
     Vector2 q=e.buehne;
     if(e.gehtNach.HasValue){
       var weg=e.gehtNach.Value-q;float strecke=Min(weg.magnitude,e.tempo*szenenZeit);
       if(weg.sqrMagnitude>.0001f){q+=weg.normalized*strecke;p.winkel=Fahrt.Winkel(weg);}
       p.tempo=strecke<weg.magnitude-.02f?1:0;p.schritt=szenenUhr*e.tempo/1.25f;
     }else p.winkel=e.winkel;
     p.ort=q;
     szenenTiere.Clear();var wild=e.tier?.Invoke(szenenZeit);if(wild!=null)szenenTiere.Add(wild);
     DorfHeben();VorDemSchritt();InsBild(dt,direkt);if(e.leer)DorfVersenken();
     szenenMessung.Start();StatistenStellen(e,dt,direkt);SzenenbooteStellen(e,dt,direkt);szenenMessung.Stop();
     // Funken und Rauch ja, Markierungen an Schreinen, Beute und Zielen nein.
     funkeln.Beginn(cam,f.g);funkeln.Tick(dt);SzenenLichter(e);funkeln.Ende();
     if(e.ohneFigur)held.ort.position+=Vector3.down*40;
     // Die Kamera steht erst nach den Figuren, damit sie an Kopf und Körper hängen kann.
     SzenenKamera();licht.ortsfeuer=Lerp(e.ortslichtVon,e.ortslichtBis,u);licht.Tick(f.k.Bild,spielMitte);
     if(flut!=null){if(float.IsNaN(e.flutVon))flut.Weg();else flut.Stellen(cam.transform.position,Lerp(e.flutVon,float.IsNaN(e.flutBis)?e.flutVon:e.flutBis,u),e.asche,e.glut);}
     hain?.Sicht(cam);
   }finally{
     szenenSchmied=f.s.schmiedperson;
     p.ort=ort0;p.winkel=winkel0;p.schritt=schritt0;p.tempo=tempo0;p.langsam=langsam0;p.unterwegs=unterwegs0;p.kunst=kunst0;
     f.k.zeit=zeit0;f.k.gegner=gegner0;f.s.uebersicht=uebersicht0;f.s.schmiedperson=schmied0;f.geaendert=geaendert0;Weltzeit.Szenenphase=-1;
   }
 }
 // Nur die Darstellung verschwindet unter dem Boden; vor dem nächsten Bild und am Ende steht jede Figur wieder an ihrem Platz.
 void DorfVersenken(){
   void Weg(Transform t){if(!t)return;versenkt.Add((t,t.position));t.position+=Vector3.down*40;}
   foreach(var g in new[]{ratgeber,markthaendler,bedarfBewohner,feldkraft,wirt,botenGestalt,vorortGestalt,fachGestalt[0],fachGestalt[1]})Weg(g?.ort);
   Weg(schmiedewacht?.SchmiedOrt);
   foreach(var o in fahrt.NetzKoerper())Weg(o.transform); // Wirt, Heilerin, Stallknecht, Lehrer, Müller und die eigene Gruppe
   foreach(var x in kettenFigur)if(x!=null){Weg(x.g?.ort);if(x.karre)Weg(x.karre.transform);} // Handwerker und Lehrlinge samt Schubkarre
   foreach(var x in wegFigur)Weg(x?.g?.ort); // Wegmacher und Brückenbauer
 }
 void DorfHeben(){foreach(var v in versenkt)if(v.t)v.t.position=v.p;versenkt.Clear();}
 // Kopf, Verneigung und eigener Clip der Figur; aufgerufen aus ZeigHeldin (Spiel/Reisegang.cs).
 bool SzenenPose(float dt){
   var e=Szenenbild;if(e==null)return false;
   if(string.IsNullOrEmpty(e.clip))return false;
   bool umgehaengt=e.waffe is 4 or 5;held.rig.laufAnteil=0;held.stil=e.waffe>=0&&!umgehaengt?e.waffe:fahrt.s.stil;
   // Die Ruhehaltung (Spiel/Heldenruhe.cs) hat die Waffe womöglich weggesteckt; in bewaffneten Szenen gehört sie in die Hand.
   if(held.stil!=3){held.zeichen.arbeitVerwahrt=umgehaengt?1:0;held.rig.leben=null;}
   held.ort.SetPositionAndRotation(fahrt.g.SzeneSpieler(fahrt.p.ort,-Auftritt.Grund*groesse),Quaternion.Euler(0,180-fahrt.p.winkel*Rad2Deg,0));
   VorDemSchritt();saumkontakt?.Beginn(dt);SzenenGeste();
   if(Spielt(e))held.nachhaltung=LauteSpielen;
   try{held.Pose(e.clip,Min(e.clipBis,e.clipVon+szenenZeit*e.clipTempo),dt,false,.45f,.1f);}finally{if(e.waffe==5)held.nachhaltung=null;}
   saumkontakt?.Ende(dt);return true;
 }
 void SzenenGeste(){
   var e=Szenenbild;if(e==null)return;
   float g=SmoothStep(0,1,Clamp01((szenenZeit-e.gesteAb)/Max(.05f,e.gesteDauer)));
   held.rig.kopfVorlauf=Lerp(e.kopfVon,e.kopfBis,g);held.rig.oberkoerperNick=Lerp(e.nickVon,e.nickBis,g);
 }
 void StatistenStellen(Einstellung e,float dt,bool direkt){
   for(int i=0;i<e.statisten.Count&&i<statisten.Count;i++){
     var s=e.statisten[i];var g=statisten[i];g.Zeige(true);
     var weg=s.nach-s.von;float strecke=Min(weg.magnitude,s.tempo*szenenZeit);
     var q=weg.sqrMagnitude>.0001f?s.von+weg.normalized*strecke:s.von;bool geht=s.tempo>0&&strecke<weg.magnitude-.02f;
     g.ort.SetPositionAndRotation(fahrt.g.Szene(q),Quaternion.Euler(0,-Fahrt.Winkel(weg)*Rad2Deg,0));
     Gastwetter(g);g.Spiele(geht?"move":s.pose=="move"?"idle":s.pose,fahrt.k.Bild+s.versatz,direkt?1:dt);statistenTracht[i]?.Nachpose(false,false);
   }
 }
 void SzenenKamera(){
   var e=Szenenbild;if(e==null)return;
   float u=Clamp01(szenenZeit/Max(.01f,e.dauer));
   // Bewegungsarm: Das Bild steht in der Mitte der Fahrt still, Schnitte werden zu ruhigen Blenden.
   float t=bewegungAus?(e.zurReise?1:.5f):e.gleichmaessig?u:Lerp(u,SmoothStep(0,1,u),.8f);
   var k=Kamerastand.Mische(e.von,e.bis,t);
   if(!e.ohneFigur&&e.anker==null){k.auge.y*=ErHoehe;k.blick.y*=ErHoehe;} // Zwerge und Elfen bleiben in Augenhöhe
   var a=e.anker!=null?e.anker():new Rahmenlage(fahrt.g.Szene(e.buehne),Quaternion.Euler(0,180-e.winkel*Rad2Deg,0));
   Vector3 auge=a.Welt(k.auge),blick=a.Welt(k.blick);
   auge.y=Max(auge.y,fahrt.g.Hoehe(new Vector2(auge.x,-auge.z))+.22f);
   var dreh=Quaternion.LookRotation((blick-auge).sqrMagnitude>.0001f?blick-auge:Vector3.forward);float fov=k.fov;if(e.rollVon!=0||e.rollBis!=0)dreh*=Quaternion.Euler(0,0,Lerp(e.rollVon,e.rollBis,t));
   if(e.zurReise){
     // Im Bogen um die Figur herum, damit sie auf dem ganzen Weg im Bild bleibt
     Vector3 da=auge-a.ort,dz=reiseAuge-a.ort;float wa=Atan2(da.x,da.z),wz=wa+DeltaAngle(wa*Rad2Deg,Atan2(dz.x,dz.z)*Rad2Deg)*Deg2Rad,ww=Lerp(wa,wz,t);
     float weg=Lerp(new Vector2(da.x,da.z).magnitude,new Vector2(dz.x,dz.z).magnitude,t);
     auge=a.ort+new Vector3(Sin(ww)*weg,Lerp(da.y,dz.y,t),Cos(ww)*weg);var ziel=Vector3.Lerp(blick,reiseAuge+reiseDrehung*Vector3.forward*(a.ort+Vector3.up-reiseAuge).magnitude,t);
     dreh=Quaternion.Slerp(Quaternion.LookRotation(ziel-auge),reiseDrehung,SmoothStep(0,1,InverseLerp(.8f,1,t)));fov=Lerp(fov,reiseFov,t);}
   cam.transform.SetPositionAndRotation(auge,dreh);cam.fieldOfView=fov;
   float weit=Max(.3f,Vector3.Dot((e.schaerfe!=null?e.schaerfe():blick)-auge,dreh*Vector3.forward));
   film.belichtung=Lerp(e.belichtungVon,e.belichtungBis,u);
   film.iris=e.zurReise?k.iris*(1-t):k.iris;film.ebene=film.iris>.001f?weit:0;film.vordergrund=film.iris>.001f;cam.nearClipPlane=.065f;
   var fern=auge+dreh*Vector3.forward*Min(weit,9);
   spielMitte=weit<14?blick:new Vector3(fern.x,fahrt.g.Hoehe(new Vector2(fern.x,-fern.z))+.9f,fern.z);
 }
 // Schauer.Aussenlicht: Regen, Wolken und Schnee der laufenden Einstellung, ohne die Wetterwahl anzufassen.
 void SzenenWetter(ref float regen,ref float wolke,ref float truebe,ref float kaelte,ref float fall){
   var e=Szenenbild;if(e==null)return;
   regen=e.regen;wolke=truebe=e.wolken;fall=e.schnee;kaelte=e.schnee>0?1:0;
 }
 void BildFesthalten(float dauer){
   int w=cam.pixelWidth,h=cam.pixelHeight;if(Test){w=bQA;h=hQA;}
   if(szenenBlende!=null&&(szenenBlende.width!=w||szenenBlende.height!=h)){szenenBlende.Release();Destroy(szenenBlende);szenenBlende=null;}
   if(szenenBlende==null)szenenBlende=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){name="Szenenblende"};
   var alt=cam.targetTexture;var druck=film.druck;
   // Laub gilt nur für ein Bild und muss neu angemeldet werden.
   try{film.druck=null;cam.targetTexture=szenenBlende;hain?.Sicht(cam);cam.Render();}finally{film.druck=druck;cam.targetTexture=alt;}
   blendeRest=blendeDauer=dauer;
 }
 void SzeneEnde(){
   if(szene==null)return;
   bool nahtlos=Szenenbild!=null&&szenenZeit>=Szenenbild.dauer-.01f&&Szenenbild.zurReise;
   if(!nahtlos&&ort==Ort.Reise)BildFesthalten(.7f);else blendeRest=0;
   var tun=szenenDanach;SzeneAufraeumen();
   if(ort==Ort.Erstellung){tun?.Invoke();return;}
   if(fahrt==null||ort!=Ort.Reise)return;
   fenster="";StartKamera();held.gewebe.Versetzen();VorDemSchritt();InsBild(.6f,true);Effekte(.016f);
   if(!nahtlos)StartKamera();
   tun?.Invoke();
 }
 // Springt an den Anfang des nächsten Teils. Gibt es keinen mehr, endet die Szene.
 void TeilUeberspringen(){
   int n=szenenNr+1;while(n<szene.bilder.Count&&szene.bilder[n].teil==Szenenbild.teil)n++;
   if(n>=szene.bilder.Count){SzeneEnde();return;}
   BildFesthalten(.7f);ton.Ruhe();szenenNr=n;szenenPause=false;EinstellungBeginnen();
 }
 // Auch von ReiseSchluss gerufen: Beim Verlassen mitten in der Szene bleibt nichts zurück.
 void SzeneAufraeumen(){
   if(szene==null)return;
   szene=null;szenenDanach=null;szenenPause=false;ton.Ruhe();DorfHeben();flut?.Dispose();flut=null;licht.ortsfeuer=1;wegtafeln?.Zeigen(true);
   foreach(var t in statistenTracht)(t as IDisposable)?.Dispose();statistenTracht.Clear();
   foreach(var g in statisten)g.Dispose();statisten.Clear();SzenenbooteWeg();
   foreach(var w in new List<Wache>(tiere.Keys))if(fahrt==null||!fahrt.k.gegner.Contains(w)){tiere[w].Dispose();tiere.Remove(w);}
   szenenTiere.Clear();film.iris=0;film.vordergrund=false;film.ebene=0;film.belichtung=1;if(cam){cam.fieldOfView=29;cam.nearClipPlane=.065f;}
   if(fenster=="szene")fenster="";
 }
}
}
