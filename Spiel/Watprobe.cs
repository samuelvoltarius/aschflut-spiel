using System.Collections;
using System.Globalization;
using System.Linq;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // Steigendes Wasser wie im Dorfablauf: laufen, waten, stehen. Steht der Stoff über dem Wasser wie ein Brett weg, und
 // treibt er darunter mit der Strömung? Ohne und mit Wasser im Stoff. Aufruf: --seidenprobe --waten. Nur ganze Figur.
 IEnumerator Watprobe(int profil,System.Action<string> Info){
  var c=CultureInfo.InvariantCulture;int fehler=0;string Z(float x)=>x.ToString("F2",c);var standVorher=0f;var laufVorher=0f;
  bool suche=System.Environment.GetCommandLineArgs().Contains("--suche");
  // Fläche nur fürs Bild: zeigt, wo das Wasser steht.
  var see=GameObject.CreatePrimitive(PrimitiveType.Quad);Destroy(see.GetComponent<Collider>());see.transform.rotation=Quaternion.Euler(90,0,0);see.transform.localScale=Vector3.one*7;var naeher=new Material(Shader.Find("Sprites/Default")){color=new Color(.16f,.34f,.42f,.45f)};see.GetComponent<Renderer>().material=naeher;
  // Knietief und hüfttief, je drei Bildraten. --suche vergleicht statt dessen Einstellungen bei 30 Bildern.
  var saetze=suche?new[]{(1.6f,4.5f,2.5f),(2.4f,4.5f,2.5f),(1.6f,6,2.5f)}:new[]{(Gewebe.stromzug,Gewebe.auftrieb,Gewebe.nasslast)};
  foreach(bool hueft in new[]{false,true})foreach(int rate in suche?new[]{30}:new[]{30,60,12})for(int satz=-1;satz<saetze.Length;satz++){
   bool alt=satz<0;if(!alt)(Gewebe.stromzug,Gewebe.auftrieb,Gewebe.nasslast)=saetze[satz];
   float dt=1f/rate;string name=(alt?"vorher":"nachher"+(suche?satz.ToString():""))+(hueft?"_hueft":"_knie");
   var f=new Fahrt(profil,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.g.altar.P;Einschiffen(f);f.DorfWetter=()=>new Vector4(0,16,0,1);
   var start=f.g.Nahe(f.p.ort+new Vector2(3,4),1.2f,true,f.p.ort);Vector2 weg=Vector2.right;float weit=-1;
   for(int i=0;i<16;i++){var r=new Vector2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8));float w=0;while(w<8&&f.g.Frei(start+r*w,.7f,true,true))w+=.25f;if(w>weit){weit=w;weg=r;}}
   f.p.ort=start;f.p.winkel=f.p.richtung=Fahrt.Winkel(weg);InsBild(.016f,true);for(int i=0;i<rate;i++){InsBild(dt);if(i%10==9)yield return null;}
   // Strömung quer zur Laufrichtung, damit Nachschleppen und Treiben zu unterscheiden sind.
   var quer=new Vector3(weg.y,0,weg.x).normalized*.85f;float ging=0,brettLauf=0,brettStand=0,treibt=0;int bild=0,unten=0;var zeiten=new[]{.6f,1.2f,2f,3.5f,4.9f};
   for(int i=0;i*dt<5f;i++){
    float t=i*dt,tiefe=Mathf.Lerp(.18f,hueft?.80f:.42f,t/(hueft?1.2f:3));var a=f.p.ort;f.k.gegner.Clear();
    if(!alt){held.gewebe.wasserHoehe=held.ort.position.y+tiefe;held.gewebe.strom=quer;}
    f.Reisetick(dt,t<2.2f&&ging<weit-.6f?weg:default,true,false,false,f.p.ort,0);ging+=Vector2.Distance(a,f.p.ort);InsBild(dt);see.transform.position=held.ort.position+Vector3.up*tiefe;
    // Schleppe über dem Wasser: Wie flach steht sie weg (0 hängt senkrecht, 1 steht waagrecht)?
    float brett=0,drift=0;int n=0;float pegel=held.ort.position.y+tiefe;
    foreach(var b in held.gewebe.bahnen.Skip(1).Take(2))if(b.aktiv){
     var oben=held.ort.TransformPoint(b.p[0]);
     for(int k=b.p.Length/3;k<b.p.Length;k++){var q=held.ort.TransformPoint(b.p[k]);var d=q-oben;if(q.y>pegel||hueft)brett=Mathf.Max(brett,new Vector2(d.x,d.z).magnitude/Mathf.Max(.05f,d.magnitude));if(q.y<=pegel){n++;drift+=Vector3.Dot(d,quer.normalized);}}
    }
    if(t>.6f&&t<2.2f)brettLauf=Mathf.Max(brettLauf,brett);if(t>4.2f){brettStand=Mathf.Max(brettStand,brett);if(n>0){treibt=drift/n;unten=n;}}
    if(rate==30&&bild<zeiten.Length&&t>=zeiten[bild]){for(int s=0;s<2;s++){Blick(f.g.Szene(f.p.ort)+Vector3.up*.85f,.10f,Mathf.Atan2(weg.x,-weg.y)+Mathf.PI/2+s*Mathf.PI/3,4.2f);Foto("Waten_"+name+"_"+bild+"_"+s,700,700);}bild++;}
    if(i%6==5)yield return null;
   }
   held.gewebe.wasserHoehe=-1000;held.gewebe.strom=Vector3.zero;
   if(alt){laufVorher=brettLauf;standVorher=treibt;}
   bool ok=ging>1.2f&&unten>0&&(alt||brettLauf<laufVorher+(hueft?.02f:0)&&treibt>standVorher+.06f&&treibt<standVorher+.32f);if(!ok)fehler++;
   Log((ok?"":"ABWEICHUNG | ")+"SEIDE | Waten "+name+" | "+rate+" Bilder je s | gelaufen "+Z(ging)+" m | weggestreckt: laufend "+Z(brettLauf)+", stehend "+Z(brettStand)+" | unter Wasser mit der Strömung "+Z(treibt)+" m ("+unten+" Punkte)");
  }
  Destroy(see);Info("Ende Waten Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
