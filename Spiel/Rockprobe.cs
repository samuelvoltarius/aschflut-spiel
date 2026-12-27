using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// --rockprobe: Hängen vordere Bahn und beide Schleppenbahnen der Spielfigur an ihrer Seite? 14 Startplätze mit anderer Richtung und Haltung,
// je einmal nach dem Versetzen, nach dem Drehen im Stand und nach Loslaufen und Anhalten. Schlägt an, wenn eine Bahn fehlt oder innen am Bein klemmt.
// Der Anlass: Im Dorfplatzfilm stand der Rock rechts offen, und Seiden-, Figur- und Menschenprobe waren trotzdem grün.
public partial class Ablauf {
 // Wie weit die Bahn seitlich über die Hüftmitte hinausreicht, im Maß der Figur; -9 = Bahn fehlt. Gilt für jede Figur mit bewegtem Stoff.
 static float BahnReicht(Spielerin h,string bahn,int seite,out float vorn){
  float weit=-9;vorn=-9;var a=h.rig.Lokal("thigh_l");var b=h.rig.Lokal("thigh_r");var quer=b-a;quer.y=0;quer.Normalize();var mitte=(a+b)*.5f;var nach=Vector3.Cross(quer,Vector3.up);
  foreach(var f in h.ort.GetComponentsInChildren<MeshFilter>())if(f.name.EndsWith(bahn)&&f.sharedMesh&&f.TryGetComponent<Renderer>(out var r)&&r.enabled){
   var m=h.ort.worldToLocalMatrix*f.transform.localToWorldMatrix;foreach(var p in f.sharedMesh.vertices){var q=m.MultiplyPoint3x4(p)-mitte;if(q.y<-.75f)continue;weit=Max(weit,Vector3.Dot(q,quer)*seite);vorn=Max(vorn,Vector3.Dot(q,nach));}}
  return weit;
 }
 // Im Stand: Schleppe beidseits mindestens so weit außen wie die Hüfte breit ist, Schurz vorn. null = in Ordnung.
 static string RockFehler(Spielerin h,out string zahlen){
  float r=BahnReicht(h,"trainr",1,out _),l=BahnReicht(h,"trainl",-1,out _),s=BahnReicht(h,"front",1,out float v);var de=System.Globalization.CultureInfo.InvariantCulture;
  // Ärmelbahnen: über die Körpermitte und dabei weit nach vorn gestreckt heißt, der Stoff steht wie ein Brett vor dem Bauch.
  float ar=-BahnReicht(h,"sleever",-1,out float arv),al=-BahnReicht(h,"sleevel",1,out float alv);bool brett=ar<8&&ar<.02f&&arv>.42f||al<8&&al<.02f&&alv>.42f;
  zahlen=string.Format(de,"rechts {0:F2} links {1:F2} vorn {2:F2} Ärmel rechts {3:F2}/{4:F2} links {5:F2}/{6:F2} m",r,l,v,ar,arv,al,alv);
  return r<-8||l<-8||s<-8?"Bahn fehlt":r<.24f?"rechte Bahn klemmt innen":l<.24f?"linke Bahn klemmt innen":v<.05f?"vordere Bahn nicht vorn":brett?"Ärmelbahn steht vor dem Bauch":null;
 }
 // Dazu --person 0..2 für die drei Heldinnen und --rockalles: auch im Gehen (3 Zeitpunkte) und beim Aufstieg (Höhepunkt, Ende), mit Bildfolge und Schwung in Metern.
 IEnumerator Rockprobe(){
  Bereit();int nr=Clamp(int.Parse(Arg("--person","0")),0,2);bool alles=Flag("--rockalles");Fahrt f;if(nr==0)f=KpNeu(0,7).f;else{f=new Fahrt(nr,0,2,6088227);f.s.level=7;f.k.anfang=6;f.p.ort=f.g.altar.P;f.RolleWaehlen(KpRollen[0]);}Einschiffen(f);yield return null;versteckt=true;int schlecht=0,zahl=0,fotos=0;var de=System.Globalization.CultureInfo.InvariantCulture;
  IEnumerator Lauf(int n){for(int i=0;i<n;i++){f.k.gegner.Clear();f.k.strahlen.Clear();f.k.gefahr=0;versteckt=true;Bildgang(Fahrt.Takt);if(i%60==59)yield return null;}}
  void Pruefe(string wo){
   zahl++;var was=RockFehler(held,out var z);var spur=new List<string>();if(was!=null)schlecht++;
   Log($"{(was==null?"ROCK":"ABWEICHUNG | ROCK")} | {wo} | {z}{(was==null?"":" | "+was)}");
   if((was!=null&&fotos<6)||zahl==1){fotos++;foreach(int s in new[]{-150,-60,60,150}){float g=held.ort.lossyScale.y;var ziel=held.ort.position+Vector3.up*.8f*g;cam.transform.position=ziel+Quaternion.Euler(0,s,0)*held.ort.forward*4.2f*g;cam.transform.LookAt(ziel);cam.fieldOfView=32;Foto($"Rock-{zahl:D2}-{s}",600,750);}}
  }
  // Schwung: wie weit die äußere Kante im Ablauf wandert. Fällt er gegenüber --schleppefrei deutlich, ist der Halt zu steif.
  float links0=9,links1=-9,rechts0=9,rechts1=-9;int serie=0;void Null(){links0=rechts0=9;links1=rechts1=-9;}
  void Schwung(){float a=BahnReicht(held,"trainl",-1,out _),b=BahnReicht(held,"trainr",1,out _);links0=Min(links0,a);links1=Max(links1,a);rechts0=Min(rechts0,b);rechts1=Max(rechts1,b);}
  void Reihe(string name){float g=held.ort.lossyScale.y;var ziel=held.ort.position+Vector3.up*.8f*g;cam.transform.position=ziel+Quaternion.Euler(0,155,0)*held.ort.forward*4.2f*g;cam.transform.LookAt(ziel);cam.fieldOfView=32;Foto($"Schwung-{name}-{serie++:D2}",600,750);}
  string Weite()=>string.Format(de,"Schwung links {0:F2} rechts {1:F2} m",links1-links0,rechts1-rechts0);
  yield return Lauf(200);Pruefe("Beginn");var a=f.g.altar.P;int platz=0;
  for(int i=0;i<400&&platz<14;i++){
   var q=a+Fahrt.Richtung(i*2.39996f)*(3+1.1f*Sqrt(i*7));if(!f.g.Frei(q,1f,f.Offen))continue;platz++;f.Stopp();f.p.ort=q;f.p.winkel=platz*1.7f;
   yield return Lauf(210);Pruefe($"Platz {platz} versetzt");
   Null();for(int k=0;k<180;k++){if(k<30)f.p.winkel+=.07f;f.k.gegner.Clear();f.k.strahlen.Clear();f.k.gefahr=0;versteckt=true;Bildgang(Fahrt.Takt);if(alles&&k%6==5)Schwung();if(alles&&platz<=2&&k%12==11&&k<96){yield return null;Reihe("drehen"+platz);}if(k%60==59)yield return null;}
   if(alles)Log($"ROCK | Platz {platz} gedreht | {Weite()}");Pruefe($"Platz {platz} gedreht");
   for(int k=0;k<16&&f.route.Count==0;k++)f.Weg(f.p.ort+Fahrt.Richtung(k*PI/8+platz)*5);for(int k=0;k<3;k++){yield return Lauf(40);if(alles)Pruefe($"Platz {platz} geht {k+1}");}f.Stopp();yield return Lauf(180);Pruefe($"Platz {platz} angehalten");
   if(alles){f.Anstoss("level",f.p.ort,id:10);Null();serie=0;for(int k=0;k<252;k++){f.k.gegner.Clear();f.k.strahlen.Clear();f.k.gefahr=0;versteckt=true;Bildgang(Fahrt.Takt);if(k%6==5)Schwung();if(platz<=2&&k%30==29){yield return null;Reihe("aufstieg"+platz);}if(k==93)Pruefe($"Platz {platz} Aufstieg oben");}yield return null;Pruefe($"Platz {platz} Aufstieg Ende");Log($"ROCK | Platz {platz} Aufstieg | {Weite()}");}
  }
  Log($"ROCK | fertig | {schlecht} von {zahl} Prüfungen mit Fehler");Application.Quit(schlecht>0?1:0);
 }
}
}
