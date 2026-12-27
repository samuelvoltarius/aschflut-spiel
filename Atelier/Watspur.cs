using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Wasser um watende Beine (O49): Ringe an der Wasserlinie, Bugwelle und Spritzer nach Tempo des Unterschenkels.
// Nutzt die vorhandenen Tropfen. Eigentümer ist, wer die Person führt; ein Aufruf je Bild und Person.
public sealed class Watspur {
 readonly Vector3[] war=new Vector3[2];readonly float[] rest=new float[4];readonly bool[] drin=new bool[2];bool gueltig;
 static readonly string[] knie={"calf_l","calf_r"},fuss={"foot_l","foot_r"};
 // pegel ist die Höhe der Wasserfläche in der Szene. rock: Radius eines langen Rocks an der Wasserlinie, sonst 0.
 public void Tick(Skelett r,Niederschlag n,float pegel,float dt,float rock=0){
  if(dt<=0||n==null)return;
  for(int i=0;i<2;i++){
   var k=r.Welt(knie[i]);var f=r.Welt(fuss[i]);bool nass=f.y<pegel;
   var p=nass&&k.y>pegel?Vector3.Lerp(f,k,(pegel-f.y)/Max(.01f,k.y-f.y)):f;p.y=pegel;
   var v=gueltig?(f-war[i])/dt:Vector3.zero;war[i]=f;if(v.sqrMagnitude>400)v=Vector3.zero;var flach=new Vector3(v.x,0,v.z);float tempo=flach.magnitude,tief=Clamp01((pegel-f.y)/.12f);
   if(gueltig&&nass!=drin[i]&&k.y>pegel){
    // Eintauchen und Herausreißen: ein Kranz Tropfen.
    float kraft=Clamp01((Abs(v.y)+tempo*.5f)/2.4f);int z=RoundToInt(10+34*kraft);for(int j=0;j<z;j++){float w=j*2.39996f;n.WatTropfen(p,flach*.25f,new Vector3(Cos(w),0,Sin(w)),.35f+.8f*kraft);}n.WatRing(p,.16f+.10f*kraft,.9f);
   }
   drin[i]=nass;if(!nass||k.y<pegel-.5f)continue;
   rest[i]+=dt*tief*Max(0,tempo-.55f)*46;while(rest[i]>1){rest[i]-=1;n.WatTropfen(p+flach.normalized*.05f,flach*.55f,Vector3.zero,Clamp(tempo*.28f,.2f,1.1f));}
   rest[i+2]+=dt*(2.2f+tempo*3.2f);while(rest[i+2]>1){rest[i+2]-=1;n.WatRing(p+flach*.02f,Lerp(.13f,.30f,Clamp01(tempo/3))+rock,.85f);}
  }
  gueltig=true;
 }
}
public sealed partial class Niederschlag {
 public void WatTropfen(Vector3 ort,Vector3 fahrt,Vector3 seite,float kraft){
  float w=Los()*6.2832f;var quer=seite.sqrMagnitude>0?seite:new Vector3(Cos(w),0,Sin(w));
  Neu(Art.Flug,ort+quer*(.03f+.05f*Los())+Vector3.up*.012f,fahrt*(.5f+.7f*Los())+quer*(kraft*(.35f+.9f*Los()))+Vector3.up*(kraft*(.8f+1.7f*Los())),.0022f+.0034f*Los()*Los(),1.2f);
 }
 public void WatRing(Vector3 ort,float radius,float dauer)=>Neu(Art.Ring,ort+Vector3.up*.004f,Vector3.zero,radius,dauer);
 // Eigenes Wasser für Proben und Vorschauen, ohne Regen und ohne Gebiet.
 public void Wasserbild(Camera cam,float dt,float pegel,Wetter w,Vector3 ort){Beginn(cam,dt,pegel,w,ort);objekt.layer=28;Ende(dt);}
}
}
