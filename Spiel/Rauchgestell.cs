using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Zeigt den Räucherfisch am Backhaus: ein Gestell mit einem Fisch je drei Stück im Buch, Rauch zwölf Buchstunden lang ab dem Aufhängen.
// Die Buchzeit beginnt mit dem Spiel und läuft nicht mit dem Sonnenstand: 20 Uhr im Buch ist draußen heller Tag.
public sealed partial class Kettenansicht {
 GameObject rauchPlatz,rauchFeuer,glutFeuer;readonly Werkteil[] rauchFisch=new Werkteil[8];Werkteil rauchBock;public Vector2 RauchOrt;public bool Raucht=>rauchFeuer!=null&&rauchFeuer.activeSelf;public bool RauchDa=>rauchPlatz!=null;
 // Der Schneider findet seinen Platz erst im laufenden Spiel und hat wenig Auswahl. Das Gestell rückt ihm aus dem Weg.
 bool rauchNachSchneider;const float RauchZumSchneider=3.4f;
 bool RauchStelle(out Vector2 ort,out Vector2 zu){ort=zu=default;
  var schneider=f.SchneiderDa&&f.Schneider.wohnt?f.Schneider.person.Arbeitsort:(Vector2?)null;
  var wd=f.Wirtschaft;if(wd?.x==null||wd.x.Length<3)return false;Vector2 ofen=wd.Platz(2),markt=f.MarktPosition(0);float best=float.MaxValue;
  // Am Rand des Backplatzes: frei stehend, aber dort, wo nebenan schon etwas steht. So führt kein Weg hindurch.
  for(int ring=0;ring<6;ring++)for(int i=0;i<24;i++){float w=i*Mathf.PI/12;var q=ofen+new Vector2(Mathf.Cos(w),Mathf.Sin(w))*(2.2f+ring*.45f);
   if(!f.g.Frei(q,.6f,true,true)||Wasserreise.Tiefe(f.g,q)>.02f)continue;bool eng=schneider.HasValue&&(schneider.Value-q).sqrMagnitude<RauchZumSchneider*RauchZumSchneider;for(int p=0;p<2;p++)eng|=(wd.Platz(p)-q).sqrMagnitude<6;for(int p=0;p<7;p++)eng|=(f.Dorfkette.Platz(p)-q).sqrMagnitude<9;if(eng||(markt-q).sqrMagnitude<9)continue;
   int rand=0;for(int k=0;k<8;k++)if(!f.g.Frei(q+new Vector2(Mathf.Cos(k*Mathf.PI/4),Mathf.Sin(k*Mathf.PI/4))*1.1f,.3f,true,true))rand++;
   float wert=ring*.45f-rand*.5f+Mathf.Max(0,Vector2.Dot((q-ofen).normalized,(markt-ofen).normalized))*3;if(wert<best){best=wert;ort=q;}}
  if(best==float.MaxValue)return false;zu=(ofen-ort).normalized;return true;
 }
 void RauchStellen(Vector2 ort,Vector2 zu){RauchOrt=ort;rauchPlatz.transform.SetPositionAndRotation(f.g.Szene(ort),Quaternion.LookRotation(new Vector3(zu.x,0,-zu.y),Vector3.up));}
 void Rauchgestell(){
  if(!RauchStelle(out var ort,out var zu))return;rauchNachSchneider=f.SchneiderDa&&f.Schneider.wohnt;
  rauchPlatz=new GameObject("Räuchergestell");rauchPlatz.layer=28;rauchPlatz.transform.SetParent(root.transform,false);RauchStellen(ort,zu);
  rauchBock=new Werkteil(netze,"fisch_gestell",rauchPlatz.transform);for(int i=0;i<8;i++)rauchFisch[i]=new Werkteil(netze,"fisch"+i,rauchPlatz.transform);
  // Ohne Lichtschein: Die Scheibe schnitt am flachen Boden eine gerade Kante.
  rauchFeuer=Feuer(rauchPlatz.transform,97,new Vector3(0,-.30f,0),.42f,0,0,48);glutFeuer=Feuer(rauchPlatz.transform,98,new Vector3(0,.09f,0),.13f,2,3,0,false);Feuerstelle();
 }
 // Steinkranz mit angekohlten Hölzern, darauf liegt die Glut.
 Material[] rauchStoff;
 void Feuerstelle(){
  var h=new Holzbau(43);for(int i=0;i<9;i++){float w=i*Mathf.PI*2/9+h.Zufall(-.12f,.12f);h.Stein(new Vector3(Mathf.Cos(w)*.27f,.015f,Mathf.Sin(w)*.27f),h.Zufall(.055f,.080f));}
  for(int i=0;i<5;i++){float w=i*Mathf.PI*2/5+.4f;var aus=new Vector3(Mathf.Cos(w),0,Mathf.Sin(w));h.Rundholz(aus*.21f+Vector3.up*.02f,-aus*.02f+Vector3.up*(.075f+i*.006f),.024f,.018f);}
  rauchStoff=new[]{Werkstattnetze.Stoff("Rauchholz",new Color(.13f,.09f,.06f),0),Werkstattnetze.Stoff("Rauchholz Stirn",new Color(.10f,.07f,.05f),1),Werkstattnetze.Stoff("Rauchholz rund",new Color(.10f,.07f,.05f),0),Werkstattnetze.Stoff("Herdstein",new Color(.27f,.26f,.24f),3),Werkstattnetze.Stoff("Asche",new Color(.2f,.2f,.2f),3)};
  var o=new GameObject("Feuerstelle"){layer=28};o.transform.SetParent(rauchPlatz.transform,false);var m=h.Netz("Feuerstelle");eigene.Add(m);o.AddComponent<MeshFilter>().sharedMesh=m;o.AddComponent<MeshRenderer>().sharedMaterials=rauchStoff;
 }
 void RauchTick(Ortswirtschaft w,Vector2 ich){
  if(rauchPlatz==null)return;if(!rauchNachSchneider&&f.SchneiderDa&&f.Schneider.wohnt){rauchNachSchneider=true;if((f.Schneider.person.Arbeitsort-RauchOrt).sqrMagnitude<RauchZumSchneider*RauchZumSchneider&&RauchStelle(out var neu,out var zu))RauchStellen(neu,zu);}
  float weit=(RauchOrt-ich).magnitude;bool nah=weit<95;if(rauchPlatz.activeSelf!=nah)rauchPlatz.SetActive(nah);if(!nah)return;int s=weit<14?0:weit<36?1:2;rauchBock.Stufe(s);foreach(var t in rauchFisch)t.Stufe(s);
  const string b="dorf.baecker",x="raeucherfisch";int da=w.Bestand(b,x),h=w.Takt%Ortswirtschaft.StundenTag;Zahl(rauchFisch,da,3);
  bool an=da>0&&(h>=20?w.Frei(b,x)>w.Alt(b,x,1):h<8&&w.Frei(b,x)>w.Alt(b,x,2));rauchFeuer.SetActive(an);glutFeuer.SetActive(an);
 }
}
public partial class Ablauf {
 // Räuchern in der Szene: hängt am Gestell, was im Buch steht, und raucht es nur in den ersten zwölf Buchstunden?
 IEnumerator Rauchprobe(){
  int fehler=0;void Soll(bool ok,string t){if(!ok)fehler++;Log((ok?"RAUCH | ok | ":"ABWEICHUNG | RAUCH | ")+t);}
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);f.DorfWetter=()=>new Vector4(0,16,0,1);
  void Schritt(float dt){f.k.gegner.Clear();f.k.gefahr=0;f.p.hueter=1;f.Tick(dt);}
  for(int i=0;i<9000&&f.Dorfkette==null;i++)Schritt(.1f);if(f.Dorfkette==null){Log("ABWEICHUNG | RAUCH | keine Kette");Application.Quit(2);yield break;}
  var w=f.Wirtschaft.buch;const string b="dorf.baecker";f.p.ort=f.g.Nahe(f.Wirtschaft.Platz(2),.38f,true,f.Wirtschaft.Platz(2));InsBild(.016f,true);Mitspieler(.016f);yield return null;
  var k=kettenansicht;Soll(k!=null&&k.RauchDa,"Gestell steht "+(k==null?"":Vector2.Distance(k.RauchOrt,f.Wirtschaft.Platz(2)).ToString("F1")+" m vom Backofen"));if(k==null||!k.RauchDa){Application.Quit(2);yield break;}
  Soll(!k.Raucht,"Ohne Fisch kein Rauch");
  for(int i=0;i<4000&&w.Takt%Ortswirtschaft.StundenTag!=20;i++)Schritt(.1f);w.Mitbringen(b,"raeucherfisch",12);
  IEnumerator Bild(string n){var ziel=f.g.Szene(k.RauchOrt)+Vector3.up*.8f;versteckt=true;float beste=-1;Vector3 auge=ziel+Vector3.up*4;for(int i=0;i<24;i++){var ab=Quaternion.Euler(-22,i*15,0)*Vector3.forward;float d=Physics.SphereCast(ziel,.2f,ab,out var hit,5,~0,QueryTriggerInteraction.Ignore)?hit.distance:5;for(float m=1;m<d;m+=.5f){var p=ziel+ab*m;if(!f.g.Frei(new Vector2(p.x,-p.z),.25f,true)){d=m-.5f;break;}}if(d>beste){beste=d;auge=ziel+ab*Mathf.Max(1.8f,d-.2f);}}
   Mitspieler(.016f);for(int i=0;i<6;i++)yield return null;cam.transform.position=auge;cam.transform.LookAt(ziel);cam.fieldOfView=48;held.ort.gameObject.SetActive(false);Effekte(.0001f);u.Anfang(1280,800,true);Foto(n,1280,800);held.ort.gameObject.SetActive(true);versteckt=false;}
  Mitspieler(.016f);Soll(k.Raucht,"Frisch aufgehängt: es raucht");yield return Bild("rauch-an");
  for(int i=0;i<9000&&w.Takt%Ortswirtschaft.StundenTag!=10;i++){Schritt(.1f);if(i%200==0)yield return null;}
  InsBild(.016f,true);Mitspieler(.016f);Soll(!k.Raucht&&w.Bestand(b,"raeucherfisch")>0,"Nach vierzehn Buchstunden ist der Rauch aus, Fisch hängt noch: "+w.Bestand(b,"raeucherfisch"));yield return Bild("rauch-aus");
  Soll(w.Bilanz()==null,"Buch stimmt");Log("RAUCH | Ende, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
