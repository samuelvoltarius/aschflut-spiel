using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using static UnityEngine.Mathf;
namespace Aschflut {
// Vergleich der eigenen Modelle (Buehne/Dinge.cs) mit der bisherigen Darstellung im selben Bau.
//   --dingprobe [--takte 40]   schreibt Bilder "alt-…" und "neu-…", Bildzeiten.csv; nichts wird gespeichert.
public partial class Ablauf {
 IEnumerator Dingprobe(){
   Bereit();ZumTitel();Rahmen(.01f,1440,900);yield return null;
   int takte=int.TryParse(Arg("--takte","0"),out int zahl)?Clamp(zahl,0,400):0;var d=CultureInfo.InvariantCulture;
   var zeiten=new List<string>{"Bild,Unteres_Viertel_ms,Median_ms"};int fehler=0;
   var ziel=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=2,name="Dingprobe"};var punkt=new Texture2D(1,1,TextureFormat.RGB24,false);
   void Messen(string name){
     if(takte==0)return;var bild=new List<double>();var alt=cam.targetTexture;var aktiv=RenderTexture.active;cam.targetTexture=ziel;hain?.Sicht(cam);
     for(int i=-4;i<takte;i++){double a=Time.realtimeSinceStartupAsDouble;cam.Render();RenderTexture.active=ziel;punkt.ReadPixels(new Rect(0,0,1,1),0,0);if(i>=0)bild.Add((Time.realtimeSinceStartupAsDouble-a)*1000);}
     cam.targetTexture=alt;RenderTexture.active=aktiv;bild.Sort();string z=string.Format(d,"{0},{1:F2},{2:F2}",name,bild[takte/4],bild[takte/2]);zeiten.Add(z);Log("Bildzeit "+z);
   }
   void Soll(bool gut,string was){if(!gut){fehler++;Log("FEHLER "+was);}}
   Dinge.sofort=true;var werte=Arg("--werte");if(!string.IsNullOrEmpty(werte)){var w=Array.ConvertAll(werte.Split(','),x=>float.Parse(x,d));Dinge.Werte=new Vector4(w[0],w[1],w[2],w[3]);}
   for(int neu=0;neu<2;neu++){
     Dinge.aus=neu==0;string vor0=neu==0?"alt-":"neu-";
     var f=new Fahrt(0,0,2,6088227);f.s.modus=0;f.s.stil=2;
     Fund Stueck(int slot,int rank){var a=new Fund{slot=slot,rank=rank,set=0,level=8,id=f.s.folge++,arten=new[]{0},basis=new[]{7},name=f.w.sets[0].pieces[slot]};return a;}
     var schiene=Stueck(1,2);var ringe=new[]{Stueck(4,1),Stueck(4,4)};
     foreach(var a in new[]{schiene,ringe[0],ringe[1]})f.s.besitz.Add(a);
     f.s.aktiv[1]=schiene.id;f.s.aktiv[4]=ringe[1].id;
     Einschiffen(f);versteckt=true;yield return null;
     f.k.gegner.Clear();f.k.gefahr=0;f.s.uebersicht=false;WetterZuruecksetzen();wetterModus=1;f.k.zeit=604;
     for(int i=0;i<=26;i++){f.k.zeit=604+i;VorDemSchritt();}
     // Ebenster freier Platz im Umkreis des zweiten Markts, alt und neu gleich.
     var mitte=f.MarktPosition(1);Vector2 platz=mitte;float best=1e9f;
     for(int r=8;r<60;r+=4)for(int w=0;w<24;w++){
       var q=mitte+new Vector2(Cos(w*PI/12),Sin(w*PI/12))*r;float lo=1e9f,hi=-1e9f;bool frei=true;
       for(int ix=-3;ix<=3;ix++)for(int iz=-5;iz<=2;iz++){var o=q+new Vector2(ix,-iz)*1.6f;float hoch=f.g.Hoehe(o);lo=Min(lo,hoch);hi=Max(hi,hoch);if((f.g.Nahe(o,.35f,true,o)-o).sqrMagnitude>.04f)frei=false;}
       float note=(hi-lo)*8+r*.03f+(frei?0:40);if(note<best){best=note;platz=q;}
     }
     f.p.ort=platz+new Vector2(0,7);f.Stopp();f.k.anker=f.g.Bezirk(f.p.ort);f.p.winkel=PI;StartKamera();
     IEnumerator Ruhe(int n){for(int i=0;i<n;i++){f.k.zeit=630+i/30f;VorDemSchritt();InsBild(1/30f,i==0);Effekte(1/30f);yield return null;}}
     yield return Ruhe(12);
     Log($"Dingprobe {vor0} Platz {platz} Güte {best:F2}, lodBias {QualitySettings.lodBias}");
     var haus=NetzGebaeude(0,platz,0,0,bau.ort,true);yield return Ruhe(4);
     var fuss=haus.transform.position;
     void Blick(Vector3 von,Vector3 nach,float fov=40){cam.transform.position=von;cam.transform.LookAt(nach);cam.fieldOfView=fov;Effekte(.0001f);Dinge.Tick(cam);u.Anfang(1440,900,true);}
     var schraeg=new Vector3(-.62f,0,-1).normalized;
     foreach(var m in new[]{6.5f,14f,34f,75f}){
       var von=fuss+schraeg*m+Vector3.up*(m<10?1.9f:m>30?m*.42f:2.4f+m*.05f);von.y=Max(von.y,f.g.Hoehe(new Vector2(von.x,-von.z))+1.5f);
       Blick(von,fuss+Vector3.up*1.9f,m<10?54:40);Foto(vor0+"haus-"+(int)m+"m",1440,900);Messen(vor0+"haus-"+(int)m+"m");
     }
     // Gleich großer Ausschnitt je Abstand: zeigt, was jede Stufe wirklich noch zeichnet.
     foreach(var m in new[]{14f,34f,75f}){var von=fuss+schraeg*m+Vector3.up*(m>30?m*.42f:2.4f+m*.05f);von.y=Max(von.y,f.g.Hoehe(new Vector2(von.x,-von.z))+1.5f);Blick(von,fuss+Vector3.up*1.9f,40);cam.fieldOfView=2*Atan(3.6f/m)*Rad2Deg;Foto(vor0+"haus-lupe-"+(int)m+"m",1440,900);}
     Blick(fuss+new Vector3(-2.2f,1.7f,-3.6f),fuss+new Vector3(-1.2f,1.6f,-2f),50);Foto(vor0+"haus-fenster",1440,900);
     Blick(fuss+new Vector3(.1f,1.75f,-3.3f),fuss+new Vector3(0,1.3f,2),58);Foto(vor0+"haus-tuer",1440,900);
     // Zwölf Häuser: Bildzeit eines Dorfes
     if(takte>0){
       var dorf=new List<GameObject>();for(int i=0;i<12;i++)dorf.Add(NetzGebaeude(0,platz+new Vector2(-14+(i%4)*9,-12-(i/4)*11),i*90%360,0,bau.ort,true));yield return Ruhe(2);
       Blick(fuss+new Vector3(-9,6,-11),fuss+new Vector3(2,1,12),54);Foto(vor0+"dorf",1440,900);Messen(vor0+"dorf-12");foreach(var o in dorf)Destroy(o);yield return null;
     }
     // Marktstand mit sechs Tränken
     haus.SetActive(false);var stand=NetzGebaeude(4,platz,0,0,bau.ort);stand.GetComponent<NetzhausDetail>().korb.Bestand(4,4,4,4,6,4);yield return Ruhe(3);
     var tisch=stand.transform.Find("Marktauslage").position;
     Blick(tisch+new Vector3(.45f,.62f,-1.15f),tisch+new Vector3(.62f,.10f,0),44);Foto(vor0+"trank",1440,900);Destroy(stand);yield return null;
     // Figur mit Schwert, Schiene, Ring und Kornsack
     f.p.ort=platz;f.p.winkel=0;warensack?.Dispose();warensack=new Warensack(held.ort);yield return Ruhe(20);
     foreach(Transform w in held.ort.Find("Getragene Warensäcke"))w.gameObject.SetActive(w.name=="Kornsack");
     var h=held.ort;Vector3 W(Vector3 p)=>h.TransformPoint(p);
     Vector3 vorn=h.forward,seit=h.right;
     Blick(h.position+vorn*2.9f+seit*1.0f+Vector3.up*1.35f,h.position+Vector3.up*.95f,42);Foto(vor0+"figur",1440,900);
     Blick(h.position-vorn*2.1f-seit*1.1f+Vector3.up*1.4f,h.position+Vector3.up*1.0f,42);Foto(vor0+"kornsack",1440,900);
     Vector3 Knochen(string n)=>W(held.rig.stelle[held.rig.mass.nr[n]]+Vector3.up*held.rig.hoehe);
     var arm=(Knochen("lowerarm_r")+Knochen("hand_r"))*.5f;var aussen=Vector3.ProjectOnPlane(arm-(h.position+Vector3.up*1.1f),Vector3.up).normalized;
     Blick(arm+aussen*.62f+vorn*.22f+Vector3.up*.12f,arm,40);Foto(vor0+"schiene",1440,900);
var (rp,rq)=RingLage();var hand=W(rp);var hin=h.rotation*rq*Vector3.back;Blick(hand+hin*.20f+Vector3.up*.07f+vorn*.05f,hand,34);Foto(vor0+"ring",1440,900);
     Blick(h.position+vorn*1.5f+seit*1.1f+Vector3.up*1.25f,h.position+seit*.3f+Vector3.up*.95f,46);Foto(vor0+"schwert",1440,900);
     // Beute am Boden
     var los=new[]{schiene,ringe[0],ringe[1]};for(int i=0;i<3;i++){f.s.besitz.Remove(los[i]);f.s.aktiv[1]=f.s.aktiv[4]=0;f.k.beute.Add(new Lose{teil=los[i],ort=platz+new Vector2(-1.1f+1.1f*i,2.4f),seit=f.k.zeit});}
     yield return Ruhe(10);var bp=f.g.Szene(platz+new Vector2(0,2.4f));
     Blick(bp+new Vector3(0,1.35f,-2.1f),bp+Vector3.up*.62f,46);Foto(vor0+"beute",1440,900);
     if(neu==1)Soll(beuteBild.Count==3,"Beute zeigt "+beuteBild.Count+" statt 3 Modelle");
     f.k.beute.Clear();foreach(var a in los)f.s.besitz.Add(a);f.s.aktiv[1]=schiene.id;f.s.aktiv[4]=ringe[1].id;
     versteckt=false;fenster="sack";Rahmen(.016f,1440,900);yield return null;Rahmen(.016f,1440,900);yield return null;Foto(vor0+"tasche",1440,900);fenster="";
     // Schnee auf fertigem Haus und Rohbau
     if(haus){
       haus.SetActive(true);var roh=Daten.Gruppe("Rohbau im Schnee");var rf=f.g.Szene(platz+new Vector2(6.2f,0),0);roh.transform.position=rf;var hb=new HausbauBild(roh.transform,f==fahrt?fahrt.Auslagenstoff():null);hb.Fortschritt(99);
       WetterZuruecksetzen();wetterModus=5;f.k.zeit=604;for(int i=0;i<=26;i++){f.k.zeit=604+i;VorDemSchritt();}for(int i=0;i<240;i++)Bodentick(1f);yield return Ruhe(6);
       Blick(fuss+new Vector3(3,5.2f,-10.5f),fuss+new Vector3(3,1.7f,0),50);Foto(vor0+"haus-schnee",1440,900);
       hb.Dispose();Destroy(roh);WetterZuruecksetzen();wetterModus=1;haus.SetActive(false);
     }
     if(neu==1){Log("Bestand "+Dinge.Bericht());foreach(var id in new[]{"wohnhaus","schwert-krieger","schmiedegold","siegelring-glut-magisch","siegelring-glut-legendaer","kornsack","rubintrank"}){Soll(Dinge.Da(id),"fehlt "+id);Soll(Dinge.Bild(id),"kein Taschenbild "+id);}}
     warensack?.Dispose();warensack=null;if(haus)Destroy(haus);ZumTitel();yield return null;yield return null;
     Soll(Dinge.Gestellt==0,"nach dem Titel noch "+Dinge.Gestellt+" Dinge aufgestellt");
   }
   Dinge.aus=Dinge.sofort=false;File.WriteAllLines(Path.Combine(report,"Bildzeiten.csv"),zeiten);
   Destroy(ziel);Destroy(punkt);Log(fehler==0?"Dingprobe OK":"Dingprobe "+fehler+" Fehler");Application.Quit(fehler==0?0:1);
 }
}
}
