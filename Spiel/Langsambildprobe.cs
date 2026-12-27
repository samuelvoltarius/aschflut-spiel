using System.Collections;
using System.Globalization;
using System.Linq;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // --langsambildprobe [--profil 0]: Hält die Kleidung, wenn das Spiel nur 10 bis 20 Bilder je Sekunde schafft?
 // Umdrehen, losrennen, quer abbiegen, anhalten. "alle" holt die ganze Zeit nach wie früher, "begrenzt" höchstens 1/24 s je Bild.
 // 60 Bilder je Sekunde ist die Messlatte: schlechter als dort oder als früher darf es nicht werden.
 IEnumerator Langsambildprobe(){
  var c=CultureInfo.InvariantCulture;int fehler=0,profil=int.Parse(Arg("--profil","0"),c);Bereit();ton.stumm=true;versteckt=true;float steckt60=0,klafft60=0;
  string Mm(float x)=>(x*1000).ToString("F0",c);
  foreach(int rate in new[]{60,20,15,10}){float stecktAlle=0,klafftAlle=0;int hinterAlle=0;foreach(bool alle in new[]{true,false}){
   if(rate==60&&alle)continue;
   Teilschritt.alle=alle;float dt=1f/rate;string name=rate+(alle?"-alle":"-begrenzt");
   var f=new Fahrt(profil,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.g.altar.P;Einschiffen(f);f.DorfWetter=()=>new Vector4(0,16,0,1);
   var start=f.g.Nahe(f.p.ort+new Vector2(3,4),1.2f,true,f.p.ort);Vector2 weg=Vector2.right;float weit=-1;
   for(int i=0;i<16;i++){var r=new Vector2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8));float w=0;while(w<8&&f.g.Frei(start+r*w,.7f,true,true))w+=.25f;if(w>weit){weit=w;weg=r;}}
   f.p.ort=start;f.p.winkel=f.p.richtung=Fahrt.Winkel(-weg);InsBild(.016f,true);for(int i=0;i<rate;i++){InsBild(dt);if(i%10==9)yield return null;}
   float steckt=0,klafft=0,ging=0,schlimm=0;int hinter=0,bild=0;var zeiten=new[]{.4f,.9f,1.5f,2.1f,3.2f};
   for(int i=0;i*dt<3.4f;i++){
    float t=i*dt;var ziel=t<1.1f?weg:t<1.9f?-weg:default;var a=f.p.ort;f.k.gegner.Clear();
    // Wie im Spiel: die Welt geht in festen Takten weiter, das Bild nur einmal.
    for(int q=Mathf.RoundToInt(dt/Fahrt.Takt);q>0;q--)f.Reisetick(Fahrt.Takt,ziel,false,false,false,f.p.ort,0);
    ging+=Vector2.Distance(a,f.p.ort);InsBild(dt);
    float s=held.gewebe.bahnen.Max(b=>b.front?0:b.Steckt());if(s>steckt){steckt=s;schlimm=t;}
    var sp=new float[11];foreach(var b in held.abdeckung.bahnen.Take(2)){b.Klaffen(held.gewebe,sp);hinter=Mathf.Max(hinter,b.Dahinter(held.gewebe));}klafft=Mathf.Max(klafft,sp.Take(5).Max());
    if(bild<zeiten.Length&&(i+1)*dt>=zeiten[bild]){for(int k=0;k<4;k++){ProbenBlick(f,f.g.Szene(f.p.ort)+Vector3.up*.95f,.05f,Mathf.Atan2(weg.x,-weg.y)+k*Mathf.PI/2+.45f,3.4f);Foto("Langsam_"+name+"_"+bild+"_"+k,420,620);}bild++;}
    if(i%6==5)yield return null;
   }
   if(rate==60){steckt60=steckt;klafft60=klafft;}if(alle){stecktAlle=steckt;klafftAlle=klafft;hinterAlle=hinter;}
   bool ok=alle||rate==60||ging>2&&steckt<=Mathf.Max(steckt60,stecktAlle)+.003f&&klafft<=Mathf.Max(klafft60,klafftAlle)+.010f&&hinter<=hinterAlle;if(!ok)fehler++;
   Log((ok?"":"ABWEICHUNG | ")+"LANGSAM | "+name+" | gelaufen "+ging.ToString("F1",c)+" m | Stoff steckt im Leib hoechstens "+Mm(steckt)+" mm bei "+schlimm.ToString("F2",c)+" s | obere Seide steht ab "+Mm(klafft)+" mm | Seidenpunkte hinter dem Innenteil "+hinter+" | Innenteil an "+held.rig.haut.enabled);
  }}
  Teilschritt.alle=false;Log("LANGSAM | Ende, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
