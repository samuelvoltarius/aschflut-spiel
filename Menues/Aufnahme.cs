using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 int motiv;
 float breitengrad,laengengrad,brennweite,fokusPunkt,aufnahmeLicht,blende;
 bool vorherAus;
 Vector3 aufnahmeMitte;
 static readonly string[] motive={"1   Gesicht","2   Figur","3   Szene"};
 partial void FotoBeginn(){
    vorherAus=versteckt;standbild=true;kampfKlick=false;versteckt=false;meldungBis=0;
    aufnahmeLicht=1;Fotostand(2);
 }
 partial void FotoEnde(){
    standbild=false;versteckt=vorherAus;meldungBis=0;
    film.iris=0;film.vordergrund=false;film.ebene=0;film.belichtung=1;
    cam.fieldOfView=29;cam.nearClipPlane=.065f;
    if(fahrt!=null)Szenenblick(0,false);
 }
 void Fotostand(int nr){
    motiv=nr;var rig=held.rig;
    var dir=(nr==0?rig.KopfQ:held.ort.rotation)*Vector3.forward;
    laengengrad=Atan2(dir.x,-dir.z)+.094f;
    if(nr==0){
      aufnahmeMitte=rig.Kopf+rig.KopfQ*(new Vector3(0,1.695f,.059f)-Daten.V(rig.mass.rest,rig.kopf*3))*(rig.KopfMass*groesse);if(held.form!=null)aufnahmeMitte=held.form.Punkt(aufnahmeMitte);
      breitengrad=-.042f;fokusPunkt=2.76f;brennweite=11.6f;blende=.53f;
    }else if(nr==1){
      aufnahmeMitte=held.ort.TransformPoint(new Vector3(0,.916f,0));
      breitengrad=.053f;fokusPunkt=7.74f;brennweite=22;blende=.22f;
    }else{
      aufnahmeMitte=spielMitte;laengengrad=spielWinkel;breitengrad=spielNeigung;
      fokusPunkt=spielWeite;brennweite=cam.fieldOfView;blende=0;
    }
 }
 void AufnahmeLinse(){
    film.belichtung=aufnahmeLicht;film.ebene=fokusPunkt;film.iris=blende;film.vordergrund=motiv<2||fokusPunkt<11;
    cam.fieldOfView=brennweite;
    cam.nearClipPlane=motiv==0?Max(.045f,fokusPunkt-.89f):motiv==1?Max(.05f,fokusPunkt-1.04f):.065f;
    Blick(aufnahmeMitte,breitengrad,laengengrad,fokusPunkt);
 }
 partial void Reisesicht(float dt){
    for(int i=0;i<3;i++)if(Gedrueckt(KeyCode.Alpha1+i))Fotostand(i);
    if(Gedrueckt(KeyCode.H))versteckt=!versteckt;
    if(Gedrueckt(KeyCode.Home))Fotostand(motiv);
    if(Gedrueckt(KeyCode.F8))Aufnehmen();
    if(!versteckt){
      u.Verlauf(0,0,u.w,107,0x08070b,.91f,0,true);
      u.Verlauf(0,u.h-154,u.w,154,0x08070b,0,.96f,true);
      u.Rubrik("Fotomodus",44,42);
      for(int i=0;i<3;i++)if(u.Knopf(motive[i],u.w/2-221+i*150,23,141,39,motiv==i))Fotostand(i);
      if(u.Knopf("F8    Foto",u.w-332,23,138,39,true))Aufnehmen();
      if(u.Knopf("P    Weiter",u.w-183,23,139,39)){FotoEnde();return;}
      u.Schutz(0,u.h-117,u.w,117);
      u.Schutz(0,0,u.w,87);
      float y=u.h-82;
      aufnahmeLicht=u.Regler("fotobel","Belichtung",43,y,321,aufnahmeLicht*100,48,184," %")*.01f;
      blende=u.Regler("fotodof","Hintergrundunschärfe",406,y,312,blende*100,0,100," %")*.01f;
      brennweite=u.Regler("fotow","Bildwinkel",757,y,291,brennweite,8,56,"°",1);
      if(u.Knopf("Pos1    Zurücksetzen",u.w-334,y-1,178,38))Fotostand(motiv);
      if(u.Knopf("H    Frei",u.w-145,y-1,101,38))versteckt=true;
      u.Wort("Links ziehen oder Pfeile   Drehen          Rechts ziehen oder WASD   Verschieben          Mausrad   Zoom          Esc   Zurück",u.w*.5f,u.h-19,14,Text,1,1);
    }
    float tempoFoto=dt*(Halt(KeyCode.LeftShift)?1.8f:.61f);
    float dx=tempoFoto*((Halt(KeyCode.RightArrow)?1:0)-(Halt(KeyCode.LeftArrow)?1:0));
    float dy=tempoFoto*((Halt(KeyCode.DownArrow)?1:0)-(Halt(KeyCode.UpArrow)?1:0));
    float x=tempoFoto*((Halt(KeyCode.D)?1:0)-(Halt(KeyCode.A)?1:0));
    float h=tempoFoto*((Halt(KeyCode.W)?1:0)-(Halt(KeyCode.S)?1:0));
    if(!Test&&!u.blockiert){
       float mx=Input.GetAxisRaw("Mouse X"),my=Input.GetAxisRaw("Mouse Y");
       if(Input.GetMouseButton(0)){dx+=mx*.048f;dy-=my*.036f;}
       if(Input.GetMouseButton(1)){x-=mx*.035f;h-=my*.035f;}
       fokusPunkt=Clamp(fokusPunkt*Exp(-u.rad*.119f),.36f,39);
    }
    laengengrad+=dx;breitengrad=Clamp(breitengrad+dy,-1.47f,1.49f);
    float radius=fokusPunkt*Tan(brennweite*PI/360);
    aufnahmeMitte+=(cam.transform.right*x+cam.transform.up*h)*radius;
    var f=fahrt;var mitte=f.g.Szene(f.p.ort,1);
    aufnahmeMitte=mitte+Vector3.ClampMagnitude(aufnahmeMitte-mitte,15);
 }
}
}
