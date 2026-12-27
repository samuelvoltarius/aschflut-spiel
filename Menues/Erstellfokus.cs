using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Bedienelemente der Charaktererstellung. Jedes Feld meldet Name und Rechteck an; Maus, Pfeiltasten und
// Controller bedienen dieselbe Liste. Die Auswahl springt zum nächsten Feld in Pfeilrichtung.
public partial class Ablauf {
 struct EFeld{public string id;public Rect r;public bool regler;}
 List<EFeld> eFelder=new List<EFeld>(),eAlt=new List<EFeld>();
 string eFokus,eWunsch;bool eTasten,eEnter,eZurueck,eLB,eRB;int eStell;Vector2 eMaus;
 bool EPad(int k)=>!Test&&Pad.Unten(k);
 void EAnfang(bool tippt){
  if(!Test)Pad.Tick(uiZeit);
  (eAlt,eFelder)=(eFelder,eAlt);eFelder.Clear();
  int dx=0,dy=0;eEnter=eZurueck=eLB=eRB=false;eStell=0;
  if(!Test){if(((Vector2)Input.mousePosition-eMaus).sqrMagnitude>9||u.klick)eTasten=false;eMaus=Input.mousePosition;}
  if(EPad(Pad.Hoch)||Gedrueckt(KeyCode.UpArrow))dy=-1;if(EPad(Pad.Runter)||Gedrueckt(KeyCode.DownArrow))dy=1;
  if(EPad(Pad.Links)||Gedrueckt(KeyCode.LeftArrow))dx=-1;if(EPad(Pad.Rechts)||Gedrueckt(KeyCode.RightArrow))dx=1;
  bool um=!Test&&(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift));
  if(Gedrueckt(KeyCode.Tab)&&eAlt.Count>0){int i=eAlt.FindIndex(f=>f.id==eFokus);eFokus=eAlt[(i+(um?-1:1)+eAlt.Count)%eAlt.Count].id;eTasten=true;}
  eEnter=EPad(Pad.A)||Gedrueckt(KeyCode.Return)||!tippt&&Gedrueckt(KeyCode.Space);
  eZurueck=EPad(Pad.B)||Gedrueckt(KeyCode.Escape);eLB=EPad(Pad.LB)||Gedrueckt(KeyCode.PageUp);eRB=EPad(Pad.RB)||Gedrueckt(KeyCode.PageDown);
  if(dx!=0||dy!=0||eEnter&&!eTasten&&!tippt){
   if(!eTasten||!eAlt.Exists(f=>f.id==eFokus)){eTasten=true;eEnter=false;if(!eAlt.Exists(f=>f.id==eFokus)&&eAlt.Count>0)eFokus=eAlt[0].id;}
   else if(dx!=0&&eAlt.Find(f=>f.id==eFokus).regler)eStell=dx;
   else if(dx!=0||dy!=0)eFokus=ENachbar(eAlt.Find(f=>f.id==eFokus),dx,dy);
  }
  if(eWunsch!=null){eFokus=eWunsch;eWunsch=null;}
 }
 string ENachbar(EFeld a,int dx,int dy){
  string best=a.id;float wert=1e9f;
  foreach(var f in eAlt){
   if(f.id==a.id)continue;float vor,quer;
   if(dx!=0){vor=dx>0?f.r.xMin-a.r.xMax:a.r.xMin-f.r.xMax;quer=Max(0,Max(f.r.yMin-a.r.yMax,a.r.yMin-f.r.yMax))*3+Abs(f.r.center.y-a.r.center.y)*.3f;}
   else{vor=dy>0?f.r.yMin-a.r.yMax:a.r.yMin-f.r.yMax;quer=Max(0,Max(f.r.xMin-a.r.xMax,a.r.xMin-f.r.xMax))*2+Abs(f.r.center.x-a.r.center.x)*.25f;}
   if(vor<-6)continue;float w=Max(0,vor)+quer;if(w<wert){wert=w;best=f.id;}
  }
  return best;
 }
 bool EMelde(string id,float x,float y,float b,float h,bool regler=false){
  eFelder.Add(new EFeld{id=id,r=new Rect(x,y,b,h),regler=regler});
  bool f=eTasten&&eFokus==id;if(f){u.Rahmen(x-4,y-4,b+8,h+8,Elfen,1,2);}return f;
 }
 bool EKnopf(string id,string text,float x,float y,float b,float h=40,bool an=false,bool frei=true,float grad=15,int typ=1){
  bool f=frei&&EMelde(id,x,y,b,h);bool k=u.Knopf(text,x,y,b,h,an,frei,typ,grad);
  // Auswahl nie nur über Farbe: gewählte Felder tragen zusätzlich eine gefüllte Raute.
  if(an)u.Raute(x+9,y+9,4,Gold,1,true);
  if(k){eFokus=id;if(!Test)ton.Effekt("tap",.36f);}
  return k||f&&eEnter;
 }
 float eReglerStart;string eReglerZug;
 // Regler um 0 mit Mittelstrich. Liefert true, solange sich der Wert ändert; Schloss sperrt den Zufall.
 bool ERegler(string id,string name,float x,float y,float b,ref float w,float lo,float hi,string zahl,ref bool fest,bool schloss=true){
  float t=u.textSkala,h=EReglerHoehe-9*Min(1,EReglerHoehe/(35+20*t)),s=schloss?34+8*(t-1):0,l=b-(schloss?s+14:0);
  bool f=EMelde(id,x,y,l,h,true);float alt=w;
  u.Wort(name,x+8,y+4+8*t,15,f?Elfen:Text,0,0,0,1,l*.68f);u.Wort(zahl,x+l-8,y+4+8*t,15,Gold,1,2,0,1,l*.3f);
  float sx=x+12,sb=l-24,sy=y+h-13;
  bool ueber=u.Bereich(x,y,l,h);if(u.Taste(x,y,l,h))eReglerZug=id;
  if(!u.gedrueckt&&!Test||Test&&!u.klick)if(eReglerZug==id)eReglerZug=null;
  if(eReglerZug==id){u.blockiert=true;w=Lerp(lo,hi,(u.mx-sx)/sb);if(lo<0&&Abs(w)<(hi-lo)*.02f)w=0;}
  if(f&&eStell!=0){w=Clamp(w+eStell*(hi-lo)*.05f,lo,hi);if(Abs(w)<(hi-lo)*.01f)w=0;}
  float q=InverseLerp(lo,hi,w),m=lo<0?InverseLerp(lo,hi,0):0;
  u.Grund(sx,sy-1,sb,3,0x685746);u.Grund(sx+sb*Min(m,q),sy-1,sb*Abs(q-m),3,ueber||f?Elfen:Gold);
  if(lo<0)u.Grund(sx+sb*m-1,sy-6,2,13,Linie);
  u.Raute(sx+sb*q,sy+.5f,ueber||f?8:6.5f,ueber||f?Elfen:Gold,1,true);
  if(schloss&&ESchloss(id+".fest",x+b-s,y+(h-34)*.5f,s,34,fest))fest=!fest;
  return Abs(w-alt)>.00001f;
 }
 bool ESchloss(string id,float x,float y,float b,float h,bool zu){
  bool f=EMelde(id,x,y,b,h),k=u.Knopf("",x,y,b,h,zu);float mx=x+b*.5f,my=y+h*.5f;int c=zu?Gold:Grau;
  u.Grund(mx-7,my-1,14,10,c);u.Kreis(zu?mx:mx+5,my-2,5,c,1,20,1,1.8f);if(k)eFokus=id;return k||f&&eEnter;
 }
 // Zeile „Name  < Wert >  Schloss“
 int EWahl(string id,string name,string[] werte,int w,float x,float y,float b,ref bool fest,bool schloss=true,System.Func<int,Color> farbe=null){
  float t=u.textSkala,h=34+8*(t-1),s=schloss?34+8*(t-1):0,l=b-(schloss?s+14:0),yy=y+13+10*t;int alt=w,n=werte.Length;
  u.Rubrik(name,x+2,y+6*t);
  if(EKnopf(id+".-","<",x,yy,h,h))w=(w+n-1)%n;
  if(EKnopf(id+".+",">",x+l-h,yy,h,h))w=(w+1)%n;
  u.Grund(x+h+4,yy,l-2*h-8,h,0x100f14,.7f);
  float tx=x+l*.5f;
  if(farbe!=null){var c=farbe(w);int rgb=((int)(Clamp01(c.r)*255)<<16)|((int)(Clamp01(c.g)*255)<<8)|(int)(Clamp01(c.b)*255);if(w>0){u.Grund(x+h+12,yy+7,h-14,h-14,rgb);u.Rahmen(x+h+12,yy+7,h-14,h-14,Elfen,.7f);}}
  u.Wort(werte[w],tx,yy+h*.5f,17,Elfen,4,1,0,1,l-2*h-(farbe!=null?80:20));
  if(schloss&&ESchloss(id+".fest",x+b-s,yy,s,h,fest))fest=!fest;
  return w;
 }
 float EWahlHoehe=>13+10*u.textSkala+34+8*(u.textSkala-1)+12;
 float eReglerMax=999; // von der Seite gesetzt, wenn viele Regler bei großer Schrift zusammenrücken müssen
 float EReglerHoehe=>Min(26+20*u.textSkala+9,eReglerMax);
}
}
