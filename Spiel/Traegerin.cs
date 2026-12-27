using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// A worn outfit may have a different history than its wearer. Restore the
// current person after loading the old wetness, knots and holes of an item.
public sealed class Traegerin {
 readonly float[] feld=new float[7*Klima.N];
 readonly float last,rate,haar,aufwand,menge;
 readonly Brandstelle[] haarbrand;
 readonly Nahtstand.Garnitur basis=new Nahtstand.Garnitur();
 readonly Wetter umwelt;
 public Traegerin(Spielerin h){
    var k=h.klima;
    int i=0;
    foreach(var z in k.teile){
       feld[i++]=z.haut.aussen;feld[i++]=z.haut.innen;
       feld[i++]=z.schweiss;feld[i++]=z.waerme;feld[i++]=z.einfall;
       feld[i++]=z.regen;feld[i++]=z.eis;
    }
    last=k.last;rate=k.rate;haar=k.haar;menge=k.schweissMenge;aufwand=k.aufwand;
    haarbrand=h.schaden.Merken(8,2);
    basis.Merken(h);umwelt=h.wetter;
 }
 public void Anlegen(Spielerin h,bool neu){
    var k=h.klima;
    int i=0;
    foreach(var z in k.teile){
       z.haut.aussen=feld[i++];z.haut.innen=feld[i++];
       z.schweiss=feld[i++];z.waerme=feld[i++];z.einfall=feld[i++];
       z.regen=feld[i++];
       float eis=feld[i++];
       if(neu)z.stoff.Leeren();
       int nr=i/7-1;
       if(umwelt.Lage(nr%Klima.Breite,nr/Klima.Breite)<0)z.eis=eis;
       else if(neu)z.eis=0;
    }
    k.last=last;k.rate=rate;k.haar=haar;k.schweissMenge=menge;k.aufwand=aufwand;
    if(h.wetter!=umwelt){
       umwelt.Kleid.Wie(h.wetter.Kleid);
       umwelt.Schleier.Wie(h.wetter.Schleier);
       umwelt.Strick.Wie(h.wetter.Strick);
       // Auch das Futter (Dessous, Tüll) ist ein eigener Stoff mit eigenem Shaderwert.
       umwelt.Futter.Wie(h.wetter.Futter);
    }else if(neu){
       umwelt.Kleid.Normal();umwelt.Schleier.Normal();umwelt.Strick.Normal();umwelt.Futter.Normal();
    }
    h.wetter=umwelt;
    h.schaden.Laden(haarbrand,8,2);basis.Laden(h);
    h.Anziehen();h.Stoffdaten();
 }
}
}
