using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Lagerprobe(){
   Bereit();ZumAtelier(1);
   foreach(int nr in new[]{1,0,2}){
     if(rolle!=nr)Modell(nr);
     var h=held;var p=h.pflege;p.automatik=false;
     p.Neu();Faserprobe(false);
     var a=ausstattung[h.id];
     int s=nr%2;
     Check(p.BandAb(Pflege.Typ.Schulter,s,.39f),"Oberteil");
     Check(p.Beginne(Pflege.Typ.Schulter,s),"Enden aufnehmen");
     for(int i=0;i<200&&p.Beschaeftigt;i++){
       Rahmen(1/24f,1440,900);
       if(i%18==0)yield return null;
     }
     var b=p.baender[s];
     Check(b.knoten,"Kein Knoten");
     int riss=b.riss;
     var schlepp=h.gewebe.bahnen[1];schlepp.Riss(.52f,.42f);
     for(int i=0;i<12;i++)Rahmen(.04f,1440,900);
     int spalte=schlepp.spalte;
     Check(schlepp.riss>.99f,"Riss zu kurz");
     Faserprobe(true);
     h.klima.Reset(.731f,.048f);h.wetter.regen=.68f;
     h.strick.seiten[1].weg[11]=.0365f;
     int alt=h.schnitt;
     Check(p.BandAb(Pflege.Typ.Schulter,1-s,.43f),"Feine Naht");
     a.naht.Wechsel(h,5);
     Check(!p.baender[3-s].offen&&b.knoten,"Riss übertragen");
     Check(h.klima.teile[134].futter.voll<.0001f,"Neuer Schnitt nicht trocken");
     Check(p.BandAb(Pflege.Typ.Zier,s,.62f),"Zierband");
     a.naht.Wechsel(h,alt);
     Check(p.baender[3-s].offen&&!p.baender[s+6].offen&&b.knoten,"Schnitt vergessen");
     Check(Abs(h.klima.teile[134].futter.voll-.731f)<.00001f,"Feuchtigkeit vergessen");
     Modell(3);
     yield return null;
     a.naht=JsonUtility.FromJson<Nahtstand>(JsonUtility.ToJson(a.naht));
     Modell(nr);yield return null;
     h=held;p=h.pflege;b=p.baender[s];schlepp=h.gewebe.bahnen[1];
     Check(b.knoten&&b.riss==riss&&!p.baender[1-s].offen&&p.baender[3-s].offen,"Rollenwechsel");
     Check(schlepp.spalte==spalte&&schlepp.riss>.99f,"Saum vergessen");
     Check(Abs(h.klima.teile[134].futter.voll-.731f)<.00001f&&Abs(h.wetter.regen-.68f)<.0001f,"Wetter vergessen");
     Check(Abs(h.strick.seiten[1].weg[11]-.0365f)<.00001f,"Bund vergessen");
     a.naht.Wechsel(h,5);
     Check(!p.baender[3-s].offen&&p.baender[s+6].offen,"Zierband vergessen");
     p.Teststueck();
     Check(!p.baender[s+6].offen&&b.knoten&&schlepp.spalte==spalte,"Fremde Lage ersetzt");
     a.naht.Wechsel(h,alt);
     Check(p.baender[3-s].offen,"Fremden Schnitt ersetzt");
     Faserprobe(false);Ausschnitt(1,true);
     leiste=2;stoffSeiteTab=1;stoffSeite=s;bandTyp=0;
     for(int i=0;i<12;i++)Rahmen(.033f,1440,900);
     yield return null;
     Foto("Rueckkehr"+nr,1440,900);
     Check(b.knoten&&b.enden[0].An,"Knoten beim Anlegen unsichtbar");
     p.Teststueck();
     Check(!b.knoten&&p.baender[3-s].offen&&schlepp.spalte<0,"Andere Lage gelöscht");
     p.Neu();
     Log($"Garderobe {nr} · 2 Schnitte, Naht {riss}, Saum {spalte}, Feuchte, Bund, JSON und getrennte Teststücke OK");
   }
   Application.Quit(0);
 }
}
}
