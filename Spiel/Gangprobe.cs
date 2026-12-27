using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // C02/C05: Haltung am Hang und bei Müdigkeit sowie Sohlenabstand im Gang, gemessen an der gezeigten Figur.
 IEnumerator Gangprobe(){
   Bereit();ZumTitel();Bildgang();Prueftaste(KeyCode.Return);Bildgang();
   Check(ort==Ort.Wahl&&bruchDemo,"Demoeintrag");
   Prueftaste(KeyCode.Alpha1);Bildgang();Prueftaste(KeyCode.Return);Bildgang();
   var f=fahrt;var g=f.g;f.s.einweisung=Einweisung.Entschieden;
   void Ruhe(){f.k.gefahr=0;f.Heile(f.fx.hp);foreach(var m in f.k.gegner){m.alarm=0;m.reiz=false;}}
   for(int i=0;i<60;i++){Bildgang(.022f);Ruhe();if(i%12==11)yield return null;}
   // Rumpf gegen Becken in der Laufebene: positiv = nach vorn.
   float Rumpf(){var r=held.rig;var v=held.ort.rotation*(r.stelle[r.kopf]-r.stelle[r.becken]);var d=Fahrt.Richtung(f.p.winkel);return Atan2(Vector3.Dot(v,new Vector3(d.x,0,-d.y)),v.y)*Rad2Deg;}
   // Stetiger Hang ohne Kante, auf dem man gehen und nicht stürzen kann; dieselbe Strecke hinauf und hinab laufen.
   bool Stetig(Vector2 a,Vector2 b,float soll){
      for(int i=0;i<20;i++){float s=(g.Hoehe(Vector2.Lerp(a,b,(i+1)/20f))-g.Hoehe(Vector2.Lerp(a,b,i/20f)))/.25f;if(Abs(s-soll)>.16f)return false;}
      return true;
   }
   Vector2 von=default,nach=default;float best=0,flach=1;Vector2 fv=default,fn=default;
   foreach(var road in g.roads)for(float t=0;t<=1;t+=.1f){
      var a=road.beginn+road.delta*t;
      for(int w=0;w<8;w++){var b=a+Fahrt.Richtung(w*PI/4)*5;
         if(f.Offen==false&&(g.Tor(a,1)||g.Tor(b,1))||!g.Direkt(a,b,.44f,f.Offen))continue;
         float h=(g.Hoehe(b)-g.Hoehe(a))/5;if(!Stetig(a,b,h)||!f.PlatzStreckeFrei(b)&&Vector2.Distance(a,f.p.ort)<12)continue;
         if(h>best&&h<.4f){best=h;von=a;nach=b;}
         if(Abs(h)<flach){flach=Abs(h);fv=a;fn=b;}}
   }
   Log("Gang Strecke steil "+best.ToString("F3")+" · flach "+flach.ToString("F3"));
   float[] mittel=new float[4],lage=new float[4],sohle=new float[8];
   IEnumerator Lauf(int nr,string name,Vector2 a,Vector2 b,float muede){
      f.p.ort=a;f.Stopp();f.Sprung.Beenden("Probe",true);f.p.winkel=f.p.richtung=Fahrt.Winkel(b-a);
      var alt=f.s.ausdauer;var dir=(b-a).normalized;float summe=0,haltung=0,tiefst=1,hoechst=-1;int n=0;Vector2 start=a;
      for(int i=0;i<110&&Vector2.Distance(start,f.p.ort)<4.6f;i++){
         if(muede>0)Muede(muede);Ruhe();
         f.Reisetick(Fahrt.Takt,dir,false,false,false,f.p.ort,0);InsBild(Fahrt.Takt);
         Check(!f.k.sturzAktiv&&!f.SturzSichtbar&&!f.Sprung.Aktiv&&!f.Reitet,"Gang gestört "+name);
         if(i>25){summe+=Rumpf();haltung+=held.rig.oberkoerperNick;n++;
            // Tragender Fuß: der tiefere von beiden soll am Boden stehen.
            float unten=Min(Sohle(0),Sohle(1));tiefst=Min(tiefst,unten);hoechst=Max(hoechst,unten);}
         if(i==45)yield return Beleg("Gang_"+name);
         if(i%8==7)yield return null;
      }
      Check(n>8,"Gang zu kurz "+name+" "+n);mittel[nr]=summe/n;lage[nr]=haltung/n;sohle[nr]=tiefst;sohle[nr+4]=hoechst;
      Log("Gang "+name+" · Rumpf "+mittel[nr].ToString("F2")+" Grad · Haltung "+lage[nr].ToString("F2")+" · tragende Sohle "+(tiefst*1000).ToString("F0")+" bis "+(hoechst*1000).ToString("F0")+" mm · Bilder "+n);
      f.s.ausdauer=alt;
   }
   void Muede(float m){var e=f.EigeneKraft;for(int i=0;i<4000&&f.KraftMuede<m;i++)Erschoepfung.Schritt(e,.5f,1.4f,1,.3f,0,18,false,false,false);}
   // Ballen des gezeigten Fußes über dem Gelände an genau dieser Stelle.
   float Sohle(int seite){var r=held.rig;var w=held.ort.TransformPoint(r.stelle[r.mass.nr[seite==0?"ball_l":"ball_r"]]+Vector3.up*r.hoehe);return w.y-g.Hoehe(new Vector2(w.x,-w.z));}
   yield return Lauf(0,"flach",fv,fn,0);
   yield return Lauf(1,"bergauf",von,nach,0);
   yield return Lauf(2,"bergab",nach,von,0);
   yield return Lauf(3,"muede",fv,fn,.6f);
   Log("Gang Werte · flach "+mittel[0].ToString("F2")+" · bergauf "+mittel[1].ToString("F2")+" · bergab "+mittel[2].ToString("F2")+" · müde "+mittel[3].ToString("F2"));
   Check(best>.08f,"Kein Hang gefunden");
   Check(lage[1]>lage[0]+.8f&&lage[2]<lage[0]-.4f&&mittel[1]>mittel[0]&&mittel[2]<mittel[0],"Haltung am Hang");
   Check(lage[3]>lage[0]+.8f&&mittel[3]>mittel[0],"Haltung bei Müdigkeit");
   Check(sohle[1]>-.02f&&sohle[2]>-.02f,"Fuß sinkt am Hang ein");
   Check(sohle[5]<sohle[4]+.035f&&sohle[6]<sohle[4]+.035f,"Tragender Fuß schwebt am Hang");
   Log("Gangprobe OK");Application.Quit(0);
 }
}
}
