using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Ratsprobe(){
   int iTest=0;
   for(int id=0;id<2;id++)for(int nr=0;nr<3;nr++){
     var f=new Fahrt(nr,0,id);bool meer=f.g.Meer;
     foreach(var line in f.buch.lines)Check(Resources.Load<AudioClip>("Audio/v-"+line.id),"Spur "+line.id);
     void Position(int i){
        var a=f.g.shrines[i];
        var q=f.g.Nahe(a.P,.37f,f.Offen,f.p.ort);
        Check((q-a.P).magnitude<1.53f&&f.g.Frei(q,.34f,f.Offen),"Nähe "+a.name);
        f.p.ort=q;f.k.zeit+=8;f.Begegnung(.18f);
     }
     void Laden(){
        Check(Spielstand.Speichere(f,out var fehler),fehler);
        var stand=Spielstand.Lade(nr,out fehler);Check(stand!=null,fehler);
        f=new Fahrt(nr,0,id,stand:stand);
     }
     void Aktion(int i){Position(i);Check(f.Interaktion(i),"Interaktion "+i);}
     int seed=f.s.seed;
     Position(8);Check(f.geselle.art=="greet"&&f.geselle.text==f.buch.Sage(f.Stimme("gruss"+nr)),"Erste Begrüßung");
     Check(f.Interaktion(8),"Kontakt");Laden();
     Position(8);Check(f.e.besuche==1&&f.geselle.text==f.buch.Sage(f.Stimme("zurueck")),"Wiedersehen");
     f.k.gefahr=1;f.Begegnung(.15f);Check(f.geselle.art=="warn"&&!f.Interaktion(8),"Warnung");
     f.k.gefahr=0;f.p.hp=50;f.k.zeit+=5;f.Begegnung(.12f);
     Check(f.geselle.art=="care"&&f.Empfehlung()==1,"Hilfe");
     Check(f.Zeige(1)&&f.geselle.art=="point"&&f.e.verfolge==1&&f.route.Count==0,"Nur weisen");
     Check(f.s.seed==seed,"Ratgeber ändert Beute");
     f.Werte(true);Aktion(5);Check(f.k.beute.Count==2&&!f.Interaktion(5)&&f.s.splitter==6,"Erstausstattung");
     Check(f.Nehme(f.k.beute[0])&&f.Nehme(f.k.beute[0]),"Sammeln");
     Aktion(9);
     if(!meer)Check(f.Ton((f.e.A[0]+1)%3)=="miss"&&f.e.folge.Count==0,"Fehlton");
     for(int r=0;r<2;r++){
       int[] los=meer?r==0?new[]{0,2}:new[]{1,1,2}:f.e.Melodie;
       for(int j=0;j<los.Length;j++){
          string status=f.Ton(los[j]);
          Check(status==(j<los.Length-1?"tone":r==0?"again":"win"),"Runde "+r+" "+status);
          if(j==0){Laden();Check(f.e.folge.Count==1,"Teilfolge");}
       }
     }
     Check(f.e.geloest[0]&&f.Ton(1)=="","Doppelte Erinnerung");
     foreach(int i in new[]{11,12,10}){Aktion(i);Check(!f.Interaktion(i),"Doppelte Blüte");}
     Position(8);Check(f.Empfehlung()==(meer?2:-1),"Ziel vor Tor");
     if(!meer){f.k.tot[0]=true;Check(f.Empfehlung()==-1,"Ein Siegel");f.k.tot[1]=true;}
     Check(f.Empfehlung()==2&&f.Zeige(2),"Kompass");
     Aktion(13);Laden();
     int n=meer?8:64;
     for(int c=0;c<n;c++){
        f.e.ringe=new[]{c% (meer?2:4),meer?(c>>1)%2:(c>>2)%4,meer?(c>>2)%2:(c>>4)%4};
        if(meer?Fahrt.Lichtweg(f.e.ringe):c==0)continue;
        f.e.geloest[2]=false;f.k.offen[13]=false;
        for(int j=0;j<3&&!f.e.geloest[2];j++){
           int ziel=meer&&j==2?1:0;
           for(int l=0;l<4&&f.e.ringe[j]!=ziel&&!f.e.geloest[2];l++)f.Drehe(j);
        }
        Check(f.e.geloest[2],"Ungelöst "+c);iTest++;
     }
     Check(f.e.verfolge==3&&f.e.Anzahl==3,"Rückkehr");
     Aktion(8);if(nr==2)while(f.s.Tasche<Fahrt.Platz)f.s.besitz.Add(f.Wuerfle());
     var teil=f.Lohn(nr);Check(teil!=null&&teil.fest&&teil.gift==nr+(meer?7:4)&&f.Lohn(nr)==null,"Belohnung");
     if(nr==2)Check(f.k.beute.Count==1&&f.k.beute[0].teil==teil,"Ablage statt Verlust");
     Laden();Check(f.e.preis==nr&&f.Lohn(nr)==null,"Doppelte Rückkehr");
     if(meer){
        Position(14);Check(!f.Interaktion(14),"Schlüssel");f.k.tot[0]=true;
        Check(f.Offen&&!f.Interaktion(14),"Schleuse");f.k.tot[1]=true;
        Check(f.Interaktion(14)&&!f.Interaktion(14),"Tresor");
     }
     Log($"Rat {id} / {nr} · 48 Stimmen, Weg, Notlage, Fortschritt, Alarm, Wiedersehen, alle Rätsel, Amulett OK");
     yield return null;
   }
   Log("Rat und Rätsel OK · "+iTest+" Startpositionen gelöst");Application.Quit(0);
 }
}
}