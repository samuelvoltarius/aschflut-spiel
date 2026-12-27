using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 Marktbedarf bewohnerBedarf;Vector2 bewohnerOrt,bewohnerZiel;bool bewohnerGesetzt;
 float bewohnerPruefzeit;readonly List<Vector2> bewohnerFlucht=new List<Vector2>();
 bool BedarfAussen=>Markt.bedarf!=null&&Markt.bedarf.Ziel==4;
 public bool BedarfPunktFrei(Vector2 q,float radius)=>BedarfAussen?g.Frei(q,radius,Offen,true)&&Wasserreise.Tiefe(g,q)<.2f:g.Frei(q,radius,Offen);
 public bool BedarfDirekt(Vector2 a,Vector2 b,float radius){
   if(!BedarfAussen)return g.Direkt(a,b,radius,Offen);
   int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/.15f));
   for(int i=0;i<=n;i++)if(!BedarfPunktFrei(Vector2.Lerp(a,b,(float)i/n),radius))return false;return true;
 }
 bool BedarfFeindNahe(Vector2 punkt,float radius){
   if(k?.gegner==null)return false;float rr=radius*radius;
   foreach(var w in k.gegner)if(w!=null&&w.hp>0&&(w.ort-punkt).sqrMagnitude<rr)return true;
   return false;
 }
 bool BedarfStandNeben(Vector2 ort,out Vector2 stand){
   for(int i=0;i<16;i++){
     float w=i*Mathf.PI/8;var q=ort+new Vector2(Mathf.Sin(w),Mathf.Cos(w))*2;
     if(BedarfPunktFrei(q,.38f)&&!BedarfFeindNahe(q,8)&&BedarfDirekt(ort,q,.12f)){stand=q;return true;}
   }
   stand=ort;return false;
 }
 bool BedarfSicherenStandort(Vector2 mitte,out Vector2 ort){
   var start=BedarfAussen?StauVorort.Wagen:g.Nahe(mitte,.38f,Offen,mitte,22);var weg=new List<Vector2>();
   for(int ring=1;ring<=5;ring++)for(int i=0;i<16;i++){
     float w=i*Mathf.PI/8;var q=mitte+new Vector2(Mathf.Sin(w),Mathf.Cos(w))*(4+ring*4);
     if(!BedarfPunktFrei(q,.4f)||BedarfFeindNahe(q,10)||!BedarfStandNeben(q,out var stand))continue;
     weg.Clear();if(BedarfAussen){if(!BedarfDirekt(start,stand,.38f))continue;}
     else if(!g.suche.Finde(start,stand,Offen,weg)||weg.Count==0||Vector2.Distance(weg[weg.Count-1],stand)>2.66f)continue;
     ort=q;return true;
   }
   ort=default;return false;
 }
 public Vector2 BedarfBewohnerOrt(){
   var b=Markt.bedarf;if(b==null||!MarktOrt(b.Ziel))return p.ort;
   if(!ReferenceEquals(bewohnerBedarf,b)){
     bewohnerBedarf=b;bewohnerGesetzt=false;bewohnerFlucht.Clear();bewohnerPruefzeit=0;
     if(BedarfSicherenStandort(MarktPosition(b.Ziel),out var q)){bewohnerOrt=bewohnerZiel=q;bewohnerGesetzt=true;}
   }
   if(b.AufsuchAktiv){bewohnerOrt=b.AufsuchOrt;bewohnerGesetzt=true;}
   return bewohnerGesetzt?bewohnerOrt:MarktPosition(b.Ziel);
 }
 public bool BedarfBewohnerVorhanden(){BedarfBewohnerOrt();return bewohnerGesetzt;}
 public bool BedarfBewohnerSicher(){BedarfBewohnerOrt();return bewohnerGesetzt&&!BedarfFeindNahe(bewohnerOrt,8);}
 public bool BedarfGespraechsplatz(out Vector2 stand){
   var ort=BedarfBewohnerOrt();if(!bewohnerGesetzt||!BedarfBewohnerSicher()){stand=ort;return false;}
   return BedarfStandNeben(ort,out stand);
 }
 public void BedarfBewohnerTick(float dt){
   var b=Markt.bedarf;if(b==null||dt<=0)return;BedarfBewohnerOrt();
   if(!bewohnerGesetzt){
     bewohnerPruefzeit-=dt;if(bewohnerPruefzeit<=0){bewohnerPruefzeit=1;
       if(BedarfSicherenStandort(MarktPosition(b.Ziel),out var neu)){bewohnerOrt=bewohnerZiel=neu;bewohnerGesetzt=true;}}
     if(!bewohnerGesetzt)return;
   }
   bewohnerPruefzeit-=dt;
   if(bewohnerPruefzeit<=0){
     bewohnerPruefzeit=1;
     if(BedarfFeindNahe(bewohnerOrt,10)&&BedarfSicherenStandort(MarktPosition(b.Ziel),out var ziel)){
       var weg=new List<Vector2>();bool gefunden=BedarfAussen?BedarfDirekt(bewohnerOrt,ziel,.38f):g.suche.Finde(bewohnerOrt,ziel,Offen,weg)&&weg.Count>0;
       if(gefunden){if(BedarfAussen)weg.Add(ziel);bewohnerZiel=ziel;bewohnerFlucht.Clear();bewohnerFlucht.AddRange(weg);}
     }else if((p.ort-bewohnerOrt).sqrMagnitude<.64f&&BedarfStandNeben(bewohnerOrt,out var ausweich)){
       bewohnerZiel=ausweich;bewohnerFlucht.Clear();bewohnerFlucht.Add(ausweich);
     }
   }
   while(bewohnerFlucht.Count>0&&(bewohnerFlucht[0]-bewohnerOrt).sqrMagnitude<.09f)bewohnerFlucht.RemoveAt(0);
   if(bewohnerFlucht.Count>0){var d=bewohnerFlucht[0]-bewohnerOrt;bewohnerOrt=g.Gehe(bewohnerOrt,Vector2.ClampMagnitude(d,Mathf.Min(.18f,dt*1.7f)),.38f,Offen,BedarfAussen);if(b.AufsuchAktiv){b.AufsuchOrt=bewohnerOrt;b.AufsuchWeg=null;geaendert=true;}}
 }
}
}
