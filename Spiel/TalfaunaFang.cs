using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Hase und Rabe als Ziel des Fangversuchs (G3). Das Tier behält seine eigene Bewegung: Futter ist nur ein
// neuer Aufenthaltsort, Zutrauen verkleinert seine Scheu. Gefangene Tiere fehlen, bis ihr Platz neu besetzt ist.
sealed class Kleinziel:Fangziel {
 readonly TalfaunaTal tal;readonly Fahrt f;public readonly TalfaunaTier t;
 public Kleinziel(TalfaunaTal tal,Fahrt f,TalfaunaTier t){
  this.tal=tal;this.f=f;this.t=t;art=t.art==0?Tierart.Rabe:Tierart.Hase;kennung=tal.Kennung(t);saat=(int)(1000+t.nr*7907);mass=t.mass;ton=t.ton;
 }
 public bool Verloren=>t.fort||t.unterwegs&&t.flieht;
 public override Vector2 Ort=>t.ort;public override bool Bewegt=>t.unterwegs;
 public override void Zutrauen(float x)=>t.zutrauen=x;
 public override void Locken(Vector2 q){if(t.unterwegs)return;t.heim=q;t.lage=0;t.lagepruefung=20;t.gewarnt=0;if(t.ruhe>.6f)t.ruhe=.6f;}
 public override void Halten(bool frisst){
  if(t.unterwegs)return;t.ruhe=Max(t.ruhe,3);t.lagepruefung=20;
  if(frisst){t.aufmerksam=0;if(t.picke<=.05f)t.picke=t.art==0?.377f:1.2f;t.naechster=2;}
  else{t.picke=0;t.aufmerksam=.3f;t.naechster=2;t.seite=Clamp(tal.Seite(t,f.p.ort),-1,1);}
 }
 public override void Loslassen(){t.zutrauen=0;t.heim=t.futter;t.lagepruefung=1;t.ruhe=Max(t.ruhe,2);}
 public override void Fliehen(Vector2 vor){t.zutrauen=0;t.heim=t.futter;t.lagepruefung=8;tal.Scheuche(t,f,vor);}
}
sealed partial class TalfaunaTal {
 public float Seite(TalfaunaTier t,Vector2 zu)=>Differenz(t.winkel,Winkel(zu-t.ort))*.763f;
 public void Scheuche(TalfaunaTier t,Fahrt f,Vector2 vor){
  t.unterwegs=false;var weg=t.ort-vor;if(weg.sqrMagnitude<.0004f)weg=Dir(t.winkel);t.gefahr=vor;
  if(!Plane(t,f,weg.normalized,true)){t.flucht=.34f;t.aufmerksam=1.3f;}
 }
 public Kleinziel Naechstes(Fahrt f,float weite){
  TalfaunaTier best=null;float d=weite*weite;
  foreach(var t in tiere){if(t.art==2||t.fort||t.unterwegs&&(t.fliegt||t.flieht))continue;float x=(t.ort-f.p.ort).sqrMagnitude;if(x<d){d=x;best=t;}}
  return best==null?null:new Kleinziel(this,f,best);
 }
 public int Bestand(int art){int n=0;foreach(var t in tiere)if(t.art==art&&!t.fort)n++;return n;}
 // Gleicht die lebenden Kleintiere mit den Lücken im Bestand ab. Ein neues Tier erscheint nie vor den Augen der Figur.
 public void Abgleich(Fahrt f){
  if(f==null||f.g!=g)return;
  foreach(var t in tiere){
   if(t.art==2)continue;bool fort=f.TierFort(Kennung(t));if(fort==t.fort)continue;
   if(fort){t.fort=true;t.unterwegs=t.fliegt=t.flieht=false;t.hoch=0;t.zutrauen=0;t.hatPlatz=false;t.ort=t.start=t.ziel=t.heim=new Vector2(90000+60*t.nr,90000);}
   else if((t.futter-f.p.ort).sqrMagnitude>45*45||f.k.zeit<1){t.fort=false;t.ort=t.start=t.ziel=t.heim=t.futter;t.lage=0;t.lagepruefung=2;t.ruhe=4;t.aufmerksam=0;t.picke=t.folgend=0;}
  }
 }
}
}
