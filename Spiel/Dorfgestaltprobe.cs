using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using static UnityEngine.Mathf;
using F=Aschflut.Figurform.F;
namespace Aschflut {
// --dorfgestaltprobe: dreimal derselbe Nachbar, vorher und als drei verschiedene Menschen, bei gleicher Kamera; dazu die Bildzeit.
public partial class Ablauf {
 static readonly (string name,float alter,int schnitt,float fuelle,Eigenfigur g)[] dorfMuster={
  ("alt",1f,2,-1f,Dorfgestalt.Neu(2,6,5,3,-.7f,(F.Statur,-.75f),(F.Muskeln,-.4f),(F.Schultern,-.6f),(F.Halsdicke,-.7f),(F.Wangen,-1),(F.Wangenknochen,.7f),(F.Augentiefe,.7f),(F.Lider,-.8f),(F.Brauen,-.5f),(F.Nasenlaenge,.9f),(F.Nasenruecken,.7f),(F.Nasenspitze,-.8f),(F.Ohren,.9f),(F.Lippen,-.8f),(F.Mundwinkel,-.6f),(F.Kiefer,-.5f))),
  ("jung",0f,0,0f,Dorfgestalt.Neu(5,1,1,1,.8f,(F.Statur,.15f),(F.Muskeln,1),(F.Schultern,.9f),(F.Taille,-.5f),(F.Armumfang,.5f),(F.Kiefer,.9f),(F.Kinnbreite,.8f),(F.Nasenbreite,1),(F.Nasenfluegel,.8f),(F.Lippen,1),(F.Mundbreite,.5f),(F.Augengroesse,.4f),(F.Beinlaenge,.5f))),
  ("rund",.45f,1,1f,Dorfgestalt.Neu(1,3,4,2,-.2f,(F.Statur,1),(F.Taille,1),(F.Huefte,.6f),(F.Wangen,1),(F.Kiefer,.5f),(F.Kinnlaenge,-.8f),(F.Halslaenge,-.8f),(F.Halsdicke,.7f),(F.Nasenbreite,.7f),(F.Nasenlaenge,-.8f),(F.Nasenspitze,.8f),(F.Augenabstand,.6f),(F.Augengroesse,-.5f),(F.Stirnhoehe,.7f)))};
 IEnumerator Dorfgestaltprobe(){
  Bereit();bQA=1440;hQA=900;dorfMuster[2].g.sprossen=.8f;
  er=new Erstellentwurf{schritt=9,weit=9,mann=true,klasse=0};er.g.name="Mirane";ErSichern();ErBeginne();yield return ErWarte();EKlick("weiter");yield return ErWarte();var f=fahrt;Check(ort==Ort.Reise&&!f.probe,"Reise");
  f.k.gegner.Clear();versteckt=true;for(int i=0;i<40;i++){f.k.gegner.Clear();Bildgang(1/30f);if(i%6==5)yield return null;}
  // Freie Reihe in der Nähe suchen, möglichst eben
  Vector2 mitte=f.p.ort,quer=Vector2.right;float gut=1e9f;
  for(int i=1;i<900;i++){var q=f.p.ort+Fahrt.Richtung(i*2.39996f)*(.8f*Sqrt(i)+9);for(int r=0;r<8;r++){var d=Fahrt.Richtung(r*PI/4);var v=new Vector2(-d.y,d.x);bool frei=true;float lo=1e9f,hi=-1e9f;
   for(int a=-5;a<=5&&frei;a++)for(int b=-2;b<=7&&frei;b++){var p=q+d*(a*.5f)+v*b;frei=f.BedarfPunktFrei(p,.34f);float h=f.g.Hoehe(p);lo=Min(lo,h);hi=Max(hi,h);}
   float w=(hi-lo)*30+(q-f.p.ort).magnitude;if(frei&&w<gut){gut=w;mitte=q;quer=d;}}}
  Check(gut<1e9f,"Freier Platz");var vor=new Vector2(-quer.y,quer.x);
  var leute=new List<(Gestalt g,Berufstracht t)>();
  for(int i=0;i<3;i++){var g=GastImSpiel(3);g.ort.name="Muster "+i;var t=Berufstracht.Versuche(g,Berufstracht.Nachbar,false);Check(t!=null,"Tracht "+i);var p=mitte+quer*((i-1)*1.15f);g.ort.SetPositionAndRotation(f.g.Szene(p),Quaternion.Euler(0,-Fahrt.Winkel(vor)*Rad2Deg,0));leute.Add((g,t));}
  float zeit=0;IEnumerator Lauf(int n,string pose="idle",bool erst=false){for(int i=0;i<n;i++){zeit+=1/30f;f.k.gegner.Clear();Bildgang(1/30f);foreach(var (g,t) in leute){Gastwetter(g);g.Spiele(pose,zeit,erst&&i==0?1:1/30f);t.Nachpose(false,false);}if(i%4==3)yield return null;}}
  void Bild(string n,Vector3 ziel,float abstand,float fov,float dreh=0){meldung=null;var v=f.g.Szene(mitte+vor)-f.g.Szene(mitte);v.y=0;cam.fieldOfView=fov;cam.transform.position=ziel+Quaternion.Euler(0,dreh,0)*v.normalized*abstand+Vector3.up*.12f;cam.transform.LookAt(ziel);spiegel.Tick();held.ort.gameObject.SetActive(false);meldung=null;meldungBis=0;Foto(n,bQA,hQA);held.ort.gameObject.SetActive(true);}
  void Reihe(string v){
   Bild(v+"reihe",f.g.Szene(mitte,.95f),5.4f,27);
   for(int i=0;i<3;i++){var k=leute[i].g.kopf.hof.r.Kopf;var fo=feldVon(i);if(fo!=null)k=fo.Punkt(k);Bild(v+"gesicht-"+dorfMuster[i].name,k+Vector3.up*.04f,1.25f,21,i==1?-22:22);}
  }
  var gestalten=new Dorfgestalt[3];Formfeld feldVon(int i)=>gestalten[i]?.feld;
  yield return Lauf(30,erst:true);Reihe("vorher-");
  for(int i=0;i<3;i++)gestalten[i]=new Dorfgestalt(leute[i].g.kopf.hof,dorfMuster[i].g,dorfMuster[i].alter,leute[i].g.ort.position.y,dorfMuster[i].schnitt,dorfMuster[i].fuelle);
  yield return Lauf(8);Reihe("nachher-");Check(Formfeld.Aktive>=3,"Drei Dorfleute geformt: "+Formfeld.Aktive);
  // Sohlen am Boden, Hände am Stab
  for(int i=0;i<3;i++){var r=leute[i].g.kopf.hof.r;var fo=gestalten[i].feld;foreach(var n in new[]{"foot_l","foot_r"}){var w=r.gelenke[r.mass.nr[n]].position;float hoch=fo.Punkt(w).y-leute[i].g.ort.position.y,soll=(w.y-leute[i].g.ort.position.y)*fo.mass.fuss;Log($"Dorfgestalt | {dorfMuster[i].name} {n}: Knöchel {hoch*1000:0} mm, Grundfigur mal Fußmaß {soll*1000:0} mm");}
   Log($"Dorfgestalt | {dorfMuster[i].name}: Kopfhöhe {(fo.Punkt(r.Kopf).y-leute[i].g.ort.position.y):0.000} m");}
  for(int k=0;k<3;k++){yield return Lauf(k==0?22:5,"move");Bild("nachher-gehen"+k,f.g.Szene(mitte,.95f),5.4f,27,35);}
  yield return Lauf(24);
  // Kosten: dieselbe Ansicht mit und ohne Feld, je das kleinste von vielen Bildern
  var ziel=RenderTexture.GetTemporary(1440,900,24);var eins=new Texture2D(1,1);
  float Messe(){float best=1e9f;for(int i=0;i<60;i++){var u=Stopwatch.StartNew();cam.targetTexture=ziel;cam.Render();RenderTexture.active=ziel;eins.ReadPixels(new Rect(0,0,1,1),0,0);best=Min(best,(float)u.Elapsed.TotalMilliseconds);}cam.targetTexture=null;RenderTexture.active=null;return best;}
  Bild("nachher-messung",f.g.Szene(mitte,.95f),5.4f,27);Messe();
  for(int d=0;d<3;d++){Formfeld.Uhr.Reset();Formfeld.Aufrufe=0;float mit=Messe(),cpu=(float)Formfeld.Uhr.Elapsed.TotalMilliseconds/Max(1,Formfeld.Aufrufe);
   for(int i=0;i<3;i++)gestalten[i].feld.Setze(null,true);float ohne=Messe();for(int i=0;i<3;i++)gestalten[i].feld.Setze(dorfMuster[i].g,true);
   Log($"Dorfgestalt | Durchgang {d}: Bild {mit:0.00} ms mit, {ohne:0.00} ms ohne, je Person {(mit-ohne)/3:0.000} ms, davon Prozessor {cpu:0.000} ms");}
  RenderTexture.ReleaseTemporary(ziel);Daten.Entferne(eins);
  int vorherAktiv=Formfeld.Aktive;foreach(var g in gestalten)g.Dispose();Check(Formfeld.Aktive==vorherAktiv-3,"Plätze zurück");foreach(var (g,t) in leute){t.Dispose();g.Zeige(false);}
  versteckt=false;ZumTitel();yield return null;Log("Dorfgestaltprobe OK");Application.Quit(0);
 }
}
}
