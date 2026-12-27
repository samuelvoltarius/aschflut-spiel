using System;using System.Collections.Generic;using UnityEngine;using static Aschflut.Druck;
namespace Aschflut {
// Die Karte im Fenster der gemeinsamen Welt. Relief, Wege und Ortsnamen sind dieselben wie auf der Karte im Einzelspiel (Menues/Landkarte.cs).
// Deren Fenster hängt am eigenen Spielstand (besuchte Orte, Marken, Karrenroute), deshalb zeichnet diese Seite selbst.
public partial class Ablauf {
 // Was auf der Karte schon liegt: Namen weichen dem aus.
 readonly List<Rect> netzkarteBelegt=new List<Rect>();
 Texture2D netzkarteWasser;Rect netzkarteUfer;Gebiet netzkarteGebiet;
 void NetzKarte(float x,float y){
  const float w=900,h=450;float bx=x+30,by=y+102;var g=fahrt.g;var l=weltprobeLeitung;netzkarteBelegt.Clear();
  u.Wort(reiseNamen[g.id],bx,y+75,22,Elfen,3,0,0,1,w-490);
  if(u.Knopf("Deine Geschichte  "+TN(Bel.Buch),bx+w-470,y+59,220,32,false,netzGeschichte!=null))GeschichteOeffnen();
  if(u.Knopf("Aushang der Zuflucht"+(AushangZahl>0?" · "+AushangZahl:""),bx+w-240,y+59,240,32,AushangZahl>0))AushangOeffnen();
  u.Grund(bx,by,w,h,0x0b0b13);Vector2 min=g.min,max=g.max;float scale=Mathf.Min((w-50)/(max.x-min.x),(h-30)/(max.y-min.y));Vector2 off=new Vector2(bx+w/2,by+h/2)-(min+max)*(.5f*scale);
  Vector2 Map(float a,float b)=>new Vector2(a,b)*scale+off;bool Drin(Vector2 q)=>q.x>=bx+8&&q.x<=bx+w-8&&q.y>=by+8&&q.y<=by+h-8;
  ZeichneRelief(bx,by,w,h,scale,(min+max)*.5f);NetzkarteWasser(bx,by,w,h,(new Vector2(bx,by)-off)/scale,scale);
  foreach(var r in g.roads){
   var a=Map(r.beginn.x,r.beginn.y);var b=Map(r.beginn.x+r.delta.x,r.beginn.y+r.delta.y);if(!Drin(a)||!Drin(b))continue;
   u.Strich(a.x,a.y,b.x,b.y,0x150f0b,.8f,4.4f);u.Strich(a.x,a.y,b.x,b.y,0xe0bd7c,.9f,2.2f);
  }
  u.Rahmen(bx,by,w,h,Linie,.61f);
  foreach(var ort in netzOrte.Values){if(ort==null||!g.Bruch||Vector2.Distance(fahrt.p.ort,new Vector2(ort.x,ort.z))>100)continue;var q=Map(ort.x,ort.z);string name=NetzText(ort.name);u.Raute(q.x,q.y,6,Gold,1,true);u.Wort(name,q.x+11,q.y,13,Gold);netzkarteBelegt.Add(new Rect(q.x-8,q.y-9,u.Breite(name,13)+20,18));if(ort.plaetze!=null)foreach(var p in ort.plaetze)if(p!=null&&!string.IsNullOrEmpty(p.bau)){var z=Map(p.x,p.z);u.Raute(z.x,z.y,3,Elfen,1,true);}}
  AushangKarte(Map,bx,by,w,h);
  if(l!=null)foreach(var n in l.Figuren){if(n==null||n.id==l.Selbst)continue;var q=Map(n.x,n.z);if(!Drin(q))continue;u.Scheibe(q.x,q.y,3,n.art=="gegner"?Rot:Wasser);netzkarteBelegt.Add(new Rect(q.x-4,q.y-4,8,8));}
  var ich=Map(fahrt.p.ort.x,fahrt.p.ort.y);if(Drin(ich)){NetzkarteIch(ich.x,ich.y);netzkarteBelegt.Add(new Rect(ich.x-10,ich.y-10,20,20));}
  GeschichteKartenzeichen(Map,bx,by,w,h);NetzkarteOrte(Map,Drin,g);NetzkarteZeichen(bx,by+h+20,w);
 }
 void NetzkarteIch(float x,float y){u.Scheibe(x,y,8,0x0b090f,.85f);u.Kreis(x,y,7,Wasser,1);u.Scheibe(x,y,4,Elfen);}
 // Ortsnamen zuletzt und nur, wo noch Platz ist: zuerst die drei Marktorte, dann die großen.
 void NetzkarteOrte(Func<float,float,Vector2> ort,Func<Vector2,bool> drin,Gebiet g){
  var orte=new List<Gebiet.Ort>(g.zones);orte.Sort((a,b)=>{int c=(a.id<3?0:1).CompareTo(b.id<3?0:1);return c!=0?c:b.r.CompareTo(a.r);});
  foreach(var z in orte){
   var q=ort(z.P.x,z.P.y);float b=u.Breite(z.name,13)+10;if(!drin(q))continue;
   foreach(float dy in new[]{0f,16,-16,30,-30}){
    var r=new Rect(q.x-b*.5f,q.y+dy-9,b,18);if(!drin(r.min)||!drin(r.max)||netzkarteBelegt.Exists(o=>o.Overlaps(r)))continue;
    u.Grund(r.x,r.y,r.width,r.height,Dunkel,.62f);u.Wort(z.name,q.x,q.y+dy,13,Text,0,1);netzkarteBelegt.Add(r);break;
   }
  }
 }
 // Zeichenerklärung in einer Zeile unter der Karte
 void NetzkarteZeichen(float x,float y,float w){
  string[] n={"Du","Andere Spieler","Gegner","Hauptgeschichte","Herkunft","Siedlung oder Auftrag","Störung","Gebäude"};float voll=0;foreach(var t in n)voll+=u.Breite(t,13)+17;
  float luft=Mathf.Clamp((w-voll)/(n.Length-1),6,26),mitte=x+7;
  for(int i=0;i<n.Length;i++){
   if(i==0)NetzkarteIch(mitte,y);else if(i<3)u.Scheibe(mitte,y,3.6f,i==1?Wasser:Rot);else if(i==7)u.Raute(mitte,y,3,Elfen,1,true);else u.Raute(mitte,y,6,i==3?Elfen:i==4?Wasser:i==5?Gold:Stil.Schlecht,1,true);
   u.Wort(n[i],mitte+12,y,13,Text);mitte+=u.Breite(n[i],13)+17+luft;
  }
 }
 // Wasserflächen aus derselben Tiefe, in der man schwimmt. Einmal je Gebiet gerechnet.
 void NetzkarteWasser(float bx,float by,float w,float h,Vector2 von,float scale){
  const int B=450,H=225;
  if(!netzkarteWasser||netzkarteGebiet!=fahrt.g){
   if(netzkarteWasser)Daten.Entferne(netzkarteWasser);netzkarteGebiet=fahrt.g;netzkarteWasser=new Texture2D(B,H,TextureFormat.RGBA32,false){name="Netzkarte Wasser",wrapMode=TextureWrapMode.Clamp};
   var farben=new Color32[B*H];int i0=B,j0=H,i1=-1,j1=-1;
   for(int j=0;j<H;j++)for(int i=0;i<B;i++){
    float t=Wasserreise.Tiefe(fahrt.g,von+new Vector2((i+.5f)*w/B,(j+.5f)*h/H)/scale);
    if(t<=.02f)continue;i0=Mathf.Min(i0,i);j0=Mathf.Min(j0,j);i1=Mathf.Max(i1,i);j1=Mathf.Max(j1,j);farben[(H-1-j)*B+i]=new Color32(46,112,124,(byte)Mathf.RoundToInt(255*Mathf.Lerp(.5f,.85f,Mathf.Clamp01(t))));
   }
   netzkarteWasser.SetPixels32(farben);netzkarteWasser.Apply(false,true);netzkarteUfer=i1<0?default:new Rect(i0*w/B,j0*h/H,(i1-i0+1)*w/B,(j1-j0+1)*h/H);
  }
  u.Ausschnitt(netzkarteWasser,bx,by,w,h,new Rect(0,0,1,1));
  // Ein Weiher bleibt frei von Namen, ein großer See nicht: Dort wäre sonst kein Platz mehr.
  if(netzkarteUfer.width>0&&netzkarteUfer.width<80&&netzkarteUfer.height<80)netzkarteBelegt.Add(new Rect(bx+netzkarteUfer.x,by+netzkarteUfer.y,netzkarteUfer.width,netzkarteUfer.height));
 }
}
}
