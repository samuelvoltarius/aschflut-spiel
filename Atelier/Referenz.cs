using System;
using UnityEngine;
using System.IO;
using System.Linq;
using System.Collections;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 bool referenz,aufnahme;
 int ReferenzNummer=>ansicht==5?2:ansicht==1?1:0;
 void Referenz(bool an,bool ansagen=true){
   referenz=an&&held!=null;
   if(held==null)return;
   if(an){
     if(folge!="atelier")SpielerPose("atelier");
     held.zeichen.Tick("atelier",0);held.fassung.Aufsetzen();folgendePose=null;aufsetzen=false;
     leiste=0;auswahl=false;hilfe=false;still=false;
     essenz=lichtArt=0;Shader.SetGlobalFloat("_Studie",0);StudioLicht(1.542f);
     Ausschnitt(ansicht==1||ansicht==5?ansicht:0,true);
     held.rig.Original(ReferenzNummer);held.rig.Anwenden();held.haar.Tick(1);
   }else{
     held.rig.name=null;abschnitt=0;
   }
   if(ansagen)Melde(an?"Vergleichspose   ·   1 Gesicht     2 Porträt     6 Profil     F6 weiter":"Freie Bewegung");
 }
 void Aufnehmen(){
   if(aufnahme)return;
   aufnahme=true;
   // Use the same camera and render passes as the current frame. No UI.
   StartCoroutine(FotoSchritt());
 }
 IEnumerator FotoSchritt(){
   yield return new WaitForEndOfFrame();
   Aufzeichnen(Screen.width,Screen.height);
   aufnahme=false;
 }
 void Aufzeichnen(int w,int h){
   var alt=film.druck;var vorher=cam.targetTexture;
   film.druck=null;
   try{
    string basis=Test?report:Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"Aschflut");
    string name=Test?"Spielerbild":"Aschflut-"+DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff");
    if(!Test){int idx=2;var start=name;while(File.Exists(Path.Combine(basis,name+".png")))name=start+"-"+idx++;}
    Foto(name,w,h,basis);
    Melde("Aufnahme gespeichert   ·   "+name+".png",4);
   }catch(Exception e){
    Melde("Aufnahme fehlgeschlagen   ·   "+e.Message,6);
    if(Test)throw;
   }finally{film.druck=alt;cam.targetTexture=vorher;}
 }
 IEnumerator Referenzprobe(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
   foreach(int i in new[]{1,0,2}){
    if(rolle!=i)Modell(i);
    Ausschnitt(0,true);
    Referenz(true,false);
    Rahmen(.03f,1440,900);yield return null;Foto("Kontrolle"+held.id,1440,900);
    foreach(var nr in new[]{0,5}){
      Ausschnitt(nr,true);Rahmen(1/60f,1440,900);yield return null;
      Aufzeichnen(850,1024);
      File.Copy(Path.Combine(report,"Spielerbild.png"),Path.Combine(report,(nr==0?"Ansicht":"Profil")+held.id+".png"),true);
      var rig=held.rig;var vor=rig.Kopf;
      var finger=rig.Welt("index_03_l");
      for(int j=0;j<20;j++)Rahmen(.032f,1440,900);
      Check((rig.Kopf-vor).sqrMagnitude<1e-10f&&(rig.Welt("index_03_l")-finger).sqrMagnitude<1e-10f,"Referenz hält nicht");
      yield return null;
    }
    Referenz(false,false);
    var p=held.rig.Kopf;
    for(int j=0;j<24;j++)Rahmen(.017f,1440,900);
    Check((held.rig.Kopf-p).sqrMagnitude>1e-10f,"Atmung startet nicht");
    yield return null;
   }
   ZumTitel();Rahmen(.016f,1440,900);yield return null;Foto("Titel",1440,900);
   Log("Referenzpose halten, Kamera, Aufnahme und Rückkehr OK");Application.Quit(0);
 }
}
}
