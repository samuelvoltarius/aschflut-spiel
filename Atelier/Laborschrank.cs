using System;
using System.Collections;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;

namespace Aschflut {
public partial class Ablauf {
 [Serializable] sealed class Etikett {
    public int format=1, figur;
    public string inhalt, pruefung;
 }
 bool schrankZeigen;
 float naechstesMerken;
 string schrankText;
 readonly string[] stempel=new string[3];
 readonly bool[] zurueckgesichert=new bool[3];
 static bool LaborAktiv=>!Test||Flag("--laborstand");
 static string Fach(int id)=>Path.Combine(Pruefstart?report:Application.persistentDataPath,"Atelier","Anprobe"+id+".json");
 static string Summe(string data){
    using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(data)));
 }
 static void PruefeFach(Anprobe a,int id){
    var n=a?.naht;
    if(n==null||n.id!=id||a.schnitt<0||a.schnitt>=7||a.haar<0||a.haar>=3||a.farbe<0||a.farbe>=Spielerin.Farben.Length||
       a.set?.Length!=5||a.lagen?.Length!=11||!float.IsFinite(a.tuell)||a.tuell<.0f||a.tuell>1.001f||
       n.baender?.Length!=8||n.bahnen?.Length!=5||n.buende?.Length!=2||n.raster?.Length!=10*Klima.N||
       n.schnitte?.Length!=7||n.sitz?.Length!=16||n.wetter==null)throw new InvalidDataException("Ausstattung passt nicht zur Figur");
    foreach(int w in a.set)if(w< -1||w>3)throw new InvalidDataException("Unbekannte Garnitur");
    foreach(float w in n.raster)if(!float.IsFinite(w))throw new InvalidDataException("Fehlerhafte Klimadaten");
    foreach(var s in n.sitz)if(!float.IsFinite(s.weg)||!float.IsFinite(s.ruhe)||!float.IsFinite(s.speed)||!float.IsFinite(s.licht))throw new InvalidDataException("Fehlerhafte Stofflage");
 }
 static Anprobe LiesFach(string pfad,int id,out string hash){
    if(new FileInfo(pfad).Length>4000000)throw new InvalidDataException("Daten zu groß");
    var z=JsonUtility.FromJson<Etikett>(File.ReadAllText(pfad));
    if(z==null||z.format!=1||z.figur!=id||string.IsNullOrEmpty(z.inhalt)||Summe(z.inhalt)!=z.pruefung)throw new InvalidDataException("Prüfsumme");
    var a=JsonUtility.FromJson<Anprobe>(z.inhalt);PruefeFach(a,id);hash=z.pruefung;return a;
 }
 void SchrankLesen(){
    if(!LaborAktiv||gestaltOffen)return;
    int id=held.id;
    naechstesMerken=uiZeit+3;
    schrankText="Automatisch alle 3 Sekunden";
    if(ausstattung[id].lagen!=null){schrankText="Aus der Anprobe übernommen";return;}
    stempel[id]=null;zurueckgesichert[id]=false;
    string datei=Fach(id);
    foreach(var f in new[]{datei,datei+".bak"}){
       if(!File.Exists(f))continue;
       try{
          ausstattung[id]=LiesFach(f,id,out stempel[id]);
          zurueckgesichert[id]=f!=datei;
          schrankText=zurueckgesichert[id]?"Letzte Sicherung geladen":"Gespeicherten Zustand geladen";
          if(zurueckgesichert[id])Hinweis(schrankText);
          return;
       }catch(Exception e){
          Log("Laborstand unlesbar · "+e.Message);
          schrankText="Sicherung nicht lesbar";zurueckgesichert[id]=true;
       }
    }
    if(zurueckgesichert[id])Hinweis(schrankText);
 }
 bool SchrankSichern(bool manuell=false){
    if(!LaborAktiv||gestaltOffen||held==null||ort!=Ort.Atelier||ausstattung==null)return false;
    naechstesMerken=uiZeit+3;
    int id=held.id;var a=ausstattung[id];string datei=Fach(id);
    try{
       a.Merken(held);PruefeFach(a,id);
       string json=JsonUtility.ToJson(a);
       var z=new Etikett{figur=id,inhalt=json,pruefung=Summe(json)};
       if(z.pruefung!=stempel[id]||zurueckgesichert[id]||manuell){
          Directory.CreateDirectory(Path.GetDirectoryName(datei));
          string tmp=datei+".neu";
          var bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(z));
          using(var s=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)){s.Write(bytes,0,bytes.Length);s.Flush(true);}
          LiesFach(tmp,id,out _);
          if(File.Exists(datei)){
             string ersatz=datei+".bak";
             try{LiesFach(datei,id,out _);}
             catch(Exception){ersatz=datei+".alt-"+DateTime.UtcNow.Ticks;}
             File.Replace(tmp,datei,ersatz);
          }else File.Move(tmp,datei);
          stempel[id]=z.pruefung;zurueckgesichert[id]=false;
          schrankText="Gespeichert um "+DateTime.Now.ToString("HH:mm:ss");
       }
       if(manuell)Hinweis("Anprobe gespeichert");
       return true;
    }catch(Exception e){
       Log("Laborstand konnte nicht gesichert werden · "+e.Message);
       if(manuell||schrankText!="Speicherfehler")Hinweis("Anprobe konnte nicht gespeichert werden");
       schrankText="Speicherfehler";return false;
    }
 }
 void SchrankTafel(float x,float y,float b){
    var h=held;var pf=h.pflege;var sitz=pf.sitz;
    u.Wort(rollen.catalogue[rolle].name,x,y+9,26,Elfen,4);
    u.Wort(h.lagen[0]?"Obergewand":Futter.Namen[h.schnitt],x+b,y+11,15,Gold,1,2);
    u.Grund(x,y+38,b,1,Linie,.65f);
    u.Rubrik("Verbindungen",x,y+65);
    u.Wort("Links",x+175,y+65,13,Grau,1,1);
    u.Wort("Rechts",x+270,y+65,13,Grau,1,1);
    string[] titel={"Schulter","Innenträger","Ärmel","Zierband"};
    for(int i=0;i<4;i++){
       var yy=y+98+31*i;
       u.Wort(titel[i],x,yy,15,Text);
       for(int s=0;s<2;s++){
          var band=pf.baender[2*i+s];
          bool betont=band.offen||band.Abgehaengt||band.asche>0;
          u.Wort(band.Zustand,x+175+95*s,yy,13,betont?Gold:band.Sichtbar?Text:Grau,1,1,0,1,91);
       }
    }
    u.Grund(x,y+215,b,1,Linie,.58f);
    int brand=0,risse=h.kerben.Zahl;
    foreach(var n in h.gewebe.bahnen)risse+=n.kerben.Count;
    foreach(var n in pf.baender)if(n.offen)risse++;
    foreach(var n in h.schaden.teile)if(n.Grad>.001f)brand++;
    void Eintrag(string wort,string wert,int i){
       float yy=y+241+29*i;
       u.Wort(wort,x,yy,15,Grau);u.Wort(wert,x+b,yy,15,Text,1,2,0,1,b*.62f);
    }
    Eintrag("Risse gesamt",risse.ToString(),0);
    Eintrag("Brandstellen",brand+(h.schaden.Feuer?"  ·  Feuer":"  ·  keine Flammen"),1);
    Eintrag("Versatz",(sitz.versatz*1000).ToString("F0")+" mm"+(sitz.Status==""?"":"  ·  "+sitz.Status),2);
    Eintrag("Feuchtigkeit",RoundToInt(100*(h.lagen[0]?h.klima.stoff:h.klima.futter))+" %",3);
    if(u.Knopf("Selbst richten",x,y+355,(b-8)*.5f,40,pf.automatik))pf.automatik=!pf.automatik;
    if(u.Knopf("Hochziehen",x+(b+8)*.5f,y+355,(b-8)*.5f,40,false,sitz.beide&&!sitz.richtet&&!h.schaden.Feuer)){
       if(!sitz.Richten())Hinweis("Erst die Bewegung beenden");
    }
    u.Grund(x,y+421,b,1,Linie,.65f);
    u.Rubrik("Anprobe speichern",x,y+448);
    u.Wort(schrankText??"Testprofil",x,y+479,15,Text);
    u.Wort("Je Figur und Schnitt · getrennt vom Spiel",x,y+506,14,Grau,0,0,0,1,b);
    if(u.Knopf("Jetzt speichern",x,y+542,b,44,true))SchrankSichern(true);
 }
 IEnumerator SchrankProbe(){
    bool einmal=Flag("--schreiben");
    if(Flag("--defekt")){
       for(int id=0;id<3;id++){
          Check(File.Exists(Fach(id)+".bak"),"Zweite Fassung");
          File.WriteAllText(Fach(id),"{"); // Test only, private report folder.
       }
    }
    Bereit();if(ort!=Ort.Atelier)ZumAtelier(0);
    for(int q=0;q<3;q++){
       if(rolle!=q)Modell(q);
       var h=held;int id=h.id;
       var a=ausstattung[id];var pf=h.pflege;var sitz=pf.sitz;
       int muster=id==2?5:1+id;
       if(einmal){
          h.pflege.Neu();h.amulet=false;h.kragen=true;h.schnitt=muster;
          h.tuell=.16f+id*.16f;pf.automatik=false;
          Faserprobe(true);
          h.wetter.regen=.29f+id*.19f;
          Check(pf.BandAb(Pflege.Typ.Schulter,0,.37f),"Erster Träger");
          Check(pf.BandAb(Pflege.Typ.Schulter,1,.62f),"Zweiter Träger");
          for(int k=0;k<16;k++)Bildgang(1/24f);
          Check(sitz.versatz>.035f,"Erstes Rutschen");
          a.naht.Wechsel(h,6);
          Check(!sitz.aktiv&&!pf.baender[2].offen,"Schnitt ohne Riss");
          Check(pf.BandAb(Pflege.Typ.Schulter,1,.47f),"Nur rechts");
          a.naht.Wechsel(h,muster);
          Check(sitz.versatz>.035f&&sitz.beide,"Rückkehr");
          Faserprobe(false);Check(!sitz.aktiv,"Eigenes Obergewand");
          Check(pf.BandAb(Pflege.Typ.Schulter,id%2,.55f),"Gewandträger");
          Faserprobe(true);
          h.hautbild.Leeren();h.hautbild.Probe((Hautbild.Art)id,0,id%2,.84f);
          Check(SchrankSichern(true)&&SchrankSichern(true),"Eigene Sicherung mit Ersatz");
       }else{
          Check(!Flag("--defekt")||zurueckgesichert[id],"Zweitsicherung verwendet");
          Check(h.hautbild.Zahl==1&&h.hautbild[0].art==id,"Hautzustand nach Neustart");
          Check(h.schnitt==muster&&!h.lagen[0]&&Abs(h.tuell-(.16f+id*.16f))<.001f&&Abs(h.wetter.regen-(.29f+id*.19f))<.001f,"Anprobe und Regen");
          Check(sitz.versatz>.035f&&pf.baender[2].offen&&pf.baender[3].offen&&!pf.automatik,"Sitz nach Neustart");
          Check(pf.baender[id%2].offen&&!pf.baender[1-id%2].offen,"Getrennte Lagen");
          a.naht.Wechsel(h,6);
          Check(!pf.baender[2].offen&&pf.baender[3].offen,"Einzelner Schaden je Schnitt");
          pf.Teststueck();
          a.naht.Wechsel(h,muster);
          Check(sitz.versatz>.035f&&pf.baender[2].offen&&pf.baender[3].offen,"Andere Schnitte erhalten");
       }
       versteckt=false;leiste=0;Ausschnitt(2,true);
       Prueftaste(KeyCode.F3);Prueftaste(KeyCode.F4);
       Check(leiste==3&&sitz.beide,"Träger beim Wechsel F3 F4");
       Klicke(1255,134);Bildgang();
       Check(schrankZeigen,"Zustand erreichbar");
       yield return Beleg("Zustand"+id);
       Log($"Schrank {id} · {muster} · {sitz.versatz*1000:F1} mm · eingeblendet · "+schrankText);
    }
    ZumTitel();Log("Laborstand geprüft · "+(einmal?"Sichern":Flag("--defekt")?"Ersatz":"Neustart"));Application.Quit(0);
 }
}
}
