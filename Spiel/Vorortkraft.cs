using System;using UnityEngine;
namespace Aschflut {
// One real market worker; goods remain exclusively in Markt.bestand.
[Serializable] public sealed class Vorortkraft {
 public const string Id="welt.glockenbruch.stauweg.lagerkraft",Beruf="lagermeister";
 public float x,z,arbeitsX,arbeitsZ,hp=100;public Vector2 Ort=>new Vector2(x,z);public Vector2 Arbeitsort=>new Vector2(arbeitsX,arbeitsZ);
}
public partial class Fahrt {
 public Vorortkraft VorortPerson=>s.vorortkraft;
 public bool VorortKraftVorbereiten(){
  if(!g.Bruch||!MarktOrt(4))return false;if(VorortPerson!=null)return true;if(!VorortWagenHalt(out var halt))return false;
  for(int ring=0;ring<3;ring++)for(int i=0;i<24;i++){
   float a=i*Mathf.PI/12;var q=halt+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*(1.7f+ring*.4f);
   if((q-StauVorort.Markt).sqrMagnitude>64||!BotPunkt(q)||!BotDirekt(q,halt)||BedarfFeindNahe(q,8))continue;
   s.vorortkraft=new Vorortkraft{x=q.x,z=q.y,arbeitsX=q.x,arbeitsZ=q.y};geaendert=true;return true;
  }
  return false;
 }
 public bool VorortKraftArbeitet(){
  if(!VorortKraftVorbereiten())return false;var b=Bote;
  return VorortPerson.hp>0&&!DorfFuehrt(Vorortkraft.Id)&&(b==null||b.akteur!=Vorortkraft.Id||b.phase==3)&&(VorortPerson.Ort-VorortPerson.Arbeitsort).sqrMagnitude<.16f&&!BedarfFeindNahe(VorortPerson.Ort,8);
 }
 void VorortKraftTick(float dt){
  var m=VorortPerson;if(m==null||m.hp<=0||!g.Bruch||dt<=0||DorfFuehrt(Vorortkraft.Id)||BedarfFeindNahe(m.Ort,8))return;var b=Bote;if(b!=null&&b.akteur==Vorortkraft.Id&&b.phase!=3)return;
  float rest=1.3f*dt;int schritte=0;
  while(rest>0&&schritte++<128){
   var ziel=m.Arbeitsort;if((m.Ort-ziel).sqrMagnitude<.04f)return;
   if(!BotDirekt(m.Ort,ziel)){if(!VorortWagenHalt(out var halt)||!BotDirekt(m.Ort,halt))return;ziel=halt;}
   var d=ziel-m.Ort;float l=Mathf.Min(d.magnitude,rest,.18f);if(l<=.0001f)return;var q=g.Gehe(m.Ort,d.normalized*l,.34f,Offen,true);
   float bewegt=Vector2.Distance(q,m.Ort);if(bewegt<.001f)return;m.x=q.x;m.z=q.y;rest-=bewegt;geaendert=true;
  }
 }
}
}
