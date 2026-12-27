using System;
using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Wegetest(){
   using(var t=new StreamWriter(Path.Combine(report,"Wege.csv"))){
    t.WriteLine("gebiet;tor;ziel;erwartet;gefunden;ecken;schritte;rest;rand");
    for(int id=0;id<2;id++){
      var g=Gebiet.Lade(id);
      int fehler=0,proben=0;
      var route=new List<Vector2>();var auf=g.altar.P;
      foreach(var s in g.spawn)Check(g.Frei(s.P,Max(.37f,g.monsters[s.k].radius*(s.elite?1.19f:1)),true),"Besetzter Start "+s.P);
      foreach(bool offen in new[]{false,true}){
        void Pruefe(string name,Vector2 ziel,bool soll){
          var p=auf;float rand=100;
          bool ok=g.suche.Finde(p,ziel,offen,route);
          int n=0;
          foreach(var e in route){
             while((p-e).sqrMagnitude>.00015f&&n<1200){
               ++n;var q=g.Gehe(p,Vector2.ClampMagnitude(e-p,.143f),.35f,offen);
               if((q-p).sqrMagnitude<.000000001f)break;
               p=q;rand=Min(rand,g.Breite(p)-.35f);
               Check(g.Frei(p,.348f,offen),"Kollision "+name+" "+p);
             }
          }
          float rest=(ziel-p).magnitude;
          var line=FormattableString.Invariant($"{id};{offen};{name};{soll};{ok};{route.Count};{n};{rest:F3};{rand:F3}");
          t.WriteLine(line);proben++;
          if(ok!=soll||ok&&rest>1.82f){Log("Wegfehler "+line);fehler++;}
        }
        foreach(var z in g.zones)Pruefe(z.name,z.P,offen||!g.Zu(z.id));
        foreach(var s in g.shrines)Pruefe(s.name,s.P,offen||s.id==2||!g.Zu(g.Bezirk(s.P)));
        var tor=g.shrines[2].P;
        var ende=g.Gehe(tor+Vector2.up*1.35f,Vector2.down*4,.35f,offen);
        Check((ende.y<tor.y-1)==offen,"Tor nicht passend "+ende);
        yield return null;
      }
      Log("Routen "+id+" · "+proben+" / Fehler "+fehler);
      Check(fehler==0,"Routen");
    }
   }
   Log("Wegetest OK");Application.Quit(0);
 }
}
}