using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Reversible Freistellung für Netzhäuser: Instanzen werden nur markiert, nie gelöscht.
public sealed partial class Hain {
 readonly Freistellung freiflaechen=new Freistellung();
 readonly List<string> freiSchluessel=new List<string>();
 public Action<Vector2,Vector2> FreiGeaendert;
 public int FreiAnzahl=>freiflaechen.Anzahl;
 public bool FreiAn(Vector2 karte,float rand)=>freiflaechen.Anzahl>0&&freiflaechen.Frei(karte,rand);
 static float FreiRand(Baum b){
    // The full authored horizontal extent matters: reducing or capping it
    // leaves broad tree crowns and branches inside roofs and rooms.
    Vector3 up=b.m.MultiplyVector(Vector3.up);
    float neigung=Mathf.Sqrt(up.x*up.x+up.z*up.z);
    return Mathf.Max(.15f,b.art.breite*b.faktor+b.art.hoch*neigung+.15f);
 }
 float freiMaxRand=-1;
 float FreiMaxRand(){if(freiMaxRand>=0)return freiMaxRand;freiMaxRand=0;foreach(var feld in felder)foreach(var b in feld.gruppe)freiMaxRand=Mathf.Max(freiMaxRand,FreiRand(b));return freiMaxRand;}
 public bool AussenAusmass(string id,out Vector2 mass){mass=Vector2.zero;if(!Artenbuch.Suche(id,out var eintrag)||eintrag.ModellTyp<0)return false;int variante=0;foreach(var a in arten)if(a.typ==eintrag.ModellTyp&&variante++==eintrag.ModellVariante){mass=new Vector2(a.breite,a.hoch);return true;}return false;}
 public bool HausFreistellen(string key,Vector2 punkt,int winkel,Vector2 mass,bool tuer){
    if(string.IsNullOrEmpty(key)||winkel<0||winkel>=360||winkel%90!=0||felder==null)return false;
    bool hatAlt=freiflaechen.Umkreis(key,out var amin,out var amax);
    if(!freiflaechen.Setze(key,punkt,winkel,mass,tuer))return false;
    freiflaechen.Umkreis(key,out var min,out var max);
    if(hatAlt){min=Vector2.Min(min,amin);max=Vector2.Max(max,amax);}
    FreiNeubewerten(min,max);return true;
 }
 public bool HausFreigeben(string key){
    if(!freiflaechen.Umkreis(key,out var min,out var max))return false;
    freiflaechen.Entferne(key);FreiNeubewerten(min,max);return true;
 }
 public int HaeuserFreigeben(string praefix){
    freiSchluessel.Clear();freiflaechen.Schluessel(praefix,freiSchluessel);int n=0;
    foreach(var k in freiSchluessel)if(HausFreigeben(k))n++;
    return n;
 }
 // Nur Zellen im betroffenen Kartenrechteck, keine Suche über die gesamte Welt.
 void FreiNeubewerten(Vector2 min,Vector2 max){
    float extra=Mathf.Max(0,FreiMaxRand()-Freistellung.Umkreisrand);
    var box=new Bounds();box.SetMinMax(new Vector3(min.x-extra,-10000f,-max.y-extra),new Vector3(max.x+extra,10000f,-min.y+extra));
    foreach(var t in felder){
       if(!t.grenzen.Intersects(box))continue;
       foreach(var b in t.gruppe)b.frei=freiflaechen.Anzahl>0&&freiflaechen.Frei(new Vector2(b.p.x,-b.p.z),FreiRand(b))||ArbeitsplatzFrei(b);
    }
    wiese.Neubewerten(p=>freiflaechen.Anzahl>0&&freiflaechen.Frei(p,.15f)||ArbeitsplatzFrei(p,.05f),min,max);
    FreiGeaendert?.Invoke(min,max);
 }
}
}
