using UnityEngine;
using System.IO;
using System.Collections;
using System.Collections.Generic;
namespace Aschflut {
public partial class Ablauf {
 // Glockenbruch-Demo wie Glockenprobe: echte Schüsse (Wirke) auf ein erreichbares Pilgerhaus, Dach- und Wandeinsturz,
 // Sicherung, Titel, Laden. Nur Testprofile im Prüfordner, nie das echte Profil.
 IEnumerator Hausprobe(){
   Bereit();ZumTitel();Bildgang();
   int nr=Mathf.Clamp(int.Parse(Arg("--person","0")),0,2);
   var profil=Spielstand.Pfad(nr);
   string Profilbild()=>File.Exists(profil)?File.ReadAllText(profil):null;
   var vorher=Profilbild();
   Prueftaste(KeyCode.Return);Bildgang();
   Check(ort==Ort.Wahl&&bruchDemo,"Demoeintrag");
   Prueftaste((KeyCode)((int)KeyCode.Alpha1+nr));Bildgang();
   Check(kapitelWahl==2&&schwester==nr,"Demoauswahl");
   Prueftaste(KeyCode.Return);yield return Beleg("Haus Start");
   var f=fahrt;var hb=hausbruch;
   Check(f!=null&&f.g.Bruch&&Frei&&Schulter,"Demo spielbereit");
   Check(hb!=null&&hb.Anzahl==Fahrt.HausAnzahl,"Drei Pilgerhäuser über das Label gefunden");
   f.HausHeilen();
   InsBild(.016f,true);
   int risse=0;
   for(int i=0;i<Fahrt.HausAnzahl;i++){
     var mass=hb.Mass(i);var versatz=hb.Mitte(i);risse+=hb.Rissplatz(i);
     Log($"Haus {i}: Wand {mass.x:F2}x{mass.y:F2} Mitte {versatz.x:F2}/{versatz.y:F2} · Trefferkasten {Fahrt.HausHalbe.x:F2}x{Fahrt.HausHalbe.y:F2} · Rissplätze {hb.Rissplatz(i)}");
     Check(hb.Achsen(i),"Hausachsen stimmen mit dem Trefferkasten überein "+i);
     Check(Mathf.Abs(mass.x-Fahrt.HausHalbe.x)<.9f&&Mathf.Abs(mass.y-Fahrt.HausHalbe.y)<.9f,"Trefferkasten deckt das Haus "+i);
     Check(hb.Risse(i)==0&&!hb.Zerlegt(i)&&hb.Weltbild(i)&&hb.Truemmer(i)==0&&hb.Tonung(i)==0,"Haus anfangs unversehrt "+i);
   }
   Check(risse>=6,"Risse finden Wandflächen");
   var weg=new List<Vector2>();
   bool Erreichbar(Vector2 p)=>f.g.suche.Finde(f.p.ort,p,false,weg)&&weg.Count>0&&Vector2.Distance(p,weg[weg.Count-1])<.6f;
   int haus=-1;Vector2 stand=default;
   for(int i=0;i<Fahrt.HausAnzahl&&haus<0;i++)for(int w=0;w<16&&haus<0;w++){
     var z=Fahrt.HausOrt[i];
     var q=z+Fahrt.Richtung(w*Mathf.PI/8)*(Fahrt.HausHalbe.magnitude+3.3f);
     if(!f.g.Frei(q,.39f,false)||!Erreichbar(q))continue;
     float t=f.Hausanteil(q,z);
     if(t>1||Vector2.Distance(Vector2.Lerp(q,z,t),z)>Fahrt.HausHalbe.magnitude+.3f)continue;
     haus=i;stand=q;
   }
   Check(haus>=0,"Erreichbarer Stand mit freier Schusslinie vor einem Pilgerhaus");
   var mitte=Fahrt.HausOrt[haus];
   int beiseite=0;
   foreach(var e in f.k.gegner)if(e.hp>0&&Vector2.Distance(e.ort,mitte)<16){e.hp=0;beiseite++;}
   Log("Haus "+haus+" Stand "+stand+" · Gegner beiseite "+beiseite);
   f.p.ort=stand;f.p.winkel=Fahrt.Winkel(mitte-stand);f.p.hueter=5;
   StartKamera();InsBild(.22f,true);
   yield return Beleg("Haus vorher");
   int bruch=0,einsturz=0;
   void Takt(){
     f.p.hueter=Mathf.Max(f.p.hueter,3);
     if(f.p.kunst<0&&f.p.cd[0]<=.002f)f.Wirke(0,mitte);
     f.Tick(Fahrt.Takt,default);
     foreach(var v in f.ausgabe){
       if(v.art=="bruch"&&v.id==haus)bruch++;
       if(v.art=="einsturz"&&v.id==haus)einsturz++;
       Folgeimpuls(v);
     }
     f.ausgabe.Clear();
     InsBild(Fahrt.Takt);Effekte(Fahrt.Takt);
   }
   for(int i=0;i<900&&bruch==0;i++){Takt();if(i%6==0)yield return null;}
   Check(bruch>0&&f.Hauslast(haus)>0,"Echter Schuss trifft das Haus");
   Check(hb.Fliegend>0,"Splitter nach dem ersten Treffer");
   for(int i=0;i<2400&&f.Hauslast(haus)<.3f;i++){Takt();if(i%6==0)yield return null;}
   Check(f.Hauslast(haus)>=.3f,"Schaden wächst mit weiteren Schüssen");
   for(int i=0;i<60;i++)Takt();
   Check(hb.Truemmer(haus)==0&&!System.Array.Exists(f.Bau(haus).teil,x=>x>=1),"Vor dem Bruch stehen alle Bauteile");
   Check(hb.Tonung(haus)>=.3f&&(hb.Rissplatz(haus)==0||hb.Risse(haus)>0),"Tönung und Risse");
   for(int i=0;i<2400&&f.Hauslast(haus)<.6f;i++){Takt();if(i%6==0)yield return null;}
   int vorSturz=bruch;
   Check(f.Hauslast(haus)>=.6f&&vorSturz>=3,"Dach fällt erst nach mehreren Treffern");
   for(int i=0;i<120;i++)Takt();
   int teil=System.Array.FindIndex(f.Bau(haus).teil,x=>x>=1);
   Check(teil>=0&&hb.Zerlegt(haus)&&hb.Fall(haus,teil)>=1,"Einzelnes Bauteil ist gefallen");
   Check(hb.Truemmer(haus,teil)>0,"Schutt am gefallenen Bauteil");
   yield return Beleg("Haus Bauteil gefallen");
   for(int i=0;i<3000&&f.Hauslast(haus)<1;i++){Takt();if(i%6==0)yield return null;}
   Check(f.Hauslast(haus)>=1&&einsturz>=1,"Einsturz gemeldet");
   for(int i=0;i<180;i++)Takt();
   for(int t=0;t<Fahrt.Bauteile;t++)Check(f.Bau(haus).teil[t]>=1&&hb.Fall(haus,t)>=1&&hb.Truemmer(haus,t)>0,"Gefallen mit Schutt: "+Fahrt.Bauteilname[t]);
   Check(hb.Feldnetz(haus,Fahrt.Bauteile)>0&&hb.Feldnetz(haus,4)==0&&hb.Feldnetz(haus,5)==0,"Sockel steht, Dach ist weg");
   for(int i=0;i<90;i++)Takt();
   Check(f.Hauslast(haus)==1,"Zerstörtes Haus bleibt bei 1");
   Log($"Haus {haus}: {bruch} Treffer, Dach nach {vorSturz}, Einsturz {einsturz}, Splitter {hb.Fliegend}, Schutt {hb.Truemmer(haus)}, Risse {hb.Risse(haus)}");
   yield return Beleg("Haus nachher");
   int b=(haus+1)%Fahrt.HausAnzahl,c=(haus+2)%Fahrt.HausAnzahl;
   var aussen=Fahrt.HausOrt[b]+Fahrt.HausVorn(b)*9;
   for(int i=0;i<12&&f.Hauslast(b)<.4f;i++)Check(f.Hausstoss(aussen,Fahrt.HausOrt[b],2.4f,false),"Direkter Stoß trifft Haus "+b);
   foreach(var v in f.ausgabe)Folgeimpuls(v);f.ausgabe.Clear();
   for(int i=0;i<90;i++){f.p.hueter=3;InsBild(Fahrt.Takt);Effekte(Fahrt.Takt);}
   Check(f.Hauslast(b)>=.4f&&f.Hauslast(c)==0,"Teilschaden nur am getroffenen Haus");
   float[] last={f.Hauslast(0),f.Hauslast(1),f.Hauslast(2)};
   int risseHaus=hb.Risse(haus),schutt=hb.Truemmer(haus);var teileB=(float[])f.Bau(b).teil.Clone();
   Prueftaste(KeyCode.Escape);yield return Beleg("Haus Pause");
   Check(fenster=="pause"&&Speichern(),"Pause und Sicherung");
   Heimseite();Bildgang();yield return null;Bildgang();
   Check(ort==Ort.Titel&&fahrt==null&&hausbruch==null,"Titel ohne Hauszustand");
   yield return null;
   Check(GameObject.Find("Hausbruch · Trümmer")==null&&GameObject.Find("Pilgerhaus · Bauteile")==null,"Keine Trümmer im Titel");
   Prueftaste(KeyCode.Return);Bildgang();Prueftaste((KeyCode)((int)KeyCode.Alpha1+nr));Bildgang();
   Prueftaste(KeyCode.Return);yield return Beleg("Haus geladen");
   f=fahrt;hb=hausbruch;
   Check(f!=null&&f.g.Bruch&&hb!=null&&hb.Anzahl==Fahrt.HausAnzahl,"Profil geladen");
   for(int i=0;i<Fahrt.HausAnzahl;i++)Check(Mathf.Abs(f.Hauslast(i)-last[i])<.001f,"Hausschaden geladen "+i);
   Check(hb.Zerlegt(haus)&&hb.Fall(haus,0)>=1&&hb.Risse(haus)==risseHaus&&hb.Truemmer(haus)==schutt,"Zerstörtes Haus nach dem Laden unverändert");
   for(int t=0;t<Fahrt.Bauteile;t++)Check(Mathf.Abs(f.Bau(b).teil[t]-teileB[t])<.001f,"Teilschaden nach dem Laden "+Fahrt.Bauteilname[t]);
   Check(!hb.Zerlegt(c)&&hb.Weltbild(c)&&hb.Risse(c)==0&&hb.Tonung(c)==0,"Unversehrtes Haus bleibt unversehrt");
   Check(hb.Fliegend==0,"Keine Splitter aus der alten Sitzung");
   Check(vorher==Profilbild(),"Hauptprofil unverändert");
   Log("Hausprobe OK "+nr);Application.Quit(0);
 }
}
}
