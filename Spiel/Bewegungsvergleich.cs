using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // --bewegungsvergleich [--szenen a,b] [--bilder n]: ein Dorfbewohner mit heutiger und mit freier Bewegung (O162), gleicher Ort, gleiche Kamera.
 // Bilder unter film/<szene>-<alt|neu>-NNNN.jpg. Misst Fußrutschen und die Hände an Kiste und Hammer.
 IEnumerator Bewegungsvergleich(){
  foreach(string o in new[]{"film","nah"})System.IO.Directory.CreateDirectory(System.IO.Path.Combine(report,o));
  int fehler=0;var de=CultureInfo.InvariantCulture;string Z(float x,int n=1)=>x.ToString("F"+n,de);void Soll(bool ok,string t){Log((ok?"BEWEGUNG | ok | ":"ABWEICHUNG | BEWEGUNG | ")+t);if(!ok)fehler++;}
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);f.DorfWetter=()=>new Vector4(0,16,0,1);versteckt=true;
  foreach(var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))c.enabled=false;
  // Ebene, freie Strecke von 9 m.
  Vector2 a=default,d=default;float gut=1e9f;
  for(int i=1;i<4000;i++){var q=f.g.altar.P+Fahrt.Richtung(i*2.39996f)*(1.05f*Sqrt(i)+6);for(int r=0;r<8;r++){var e=Fahrt.Richtung(r*PI/4);float h0=f.g.Hoehe(q),krumm=0;for(int n=1;n<=9;n++)krumm=Max(krumm,Abs(f.g.Hoehe(q+e*n)-h0));float w=krumm*10+(q-f.g.altar.P).magnitude*.03f;if(w>=gut)continue;bool frei=true;for(float x=-2;x<=11&&frei;x+=.5f)frei=f.BedarfPunktFrei(q+e*x,.55f)&&f.BedarfPunktFrei(q+e*x+new Vector2(-e.y,e.x)*1.8f,.3f)&&f.BedarfPunktFrei(q+e*x+new Vector2(-e.y,e.x)*3.4f,.3f);if(!frei||(q-new Vector2(-.44f,29.41f)).magnitude<18)continue;gut=w;a=q;d=e;}}
  Check(gut<1e8f,"Strecke");Log("BEWEGUNG | Ort "+a+" Güte "+Z(gut,2));held.ort.gameObject.SetActive(false);Weltzeit.Szenenphase=.26f;
  f.p.ort=a+d*4-new Vector2(-d.y,d.x)*6;for(int n=0;n<8;n++){f.k.gegner.Clear();f.p.hueter=1;f.Tick(1/30f);InsBild(1/30f,true);yield return null;}
  for(float x=-3;x<=12;x+=.8f)for(int q=-3;q<=5;q++)hain?.ArbeitsplatzFreistellen(a+d*x+new Vector2(-d.y,d.x)*(q*.9f),1.1f);
  var vorn=new Vector3(d.x,0,-d.y).normalized;var quer=f.g.Szene(a+new Vector2(-d.y,d.x))-f.g.Szene(a);quer.y=0;quer.Normalize();
  var person=Dorfpersonen.Von(KettenRegel.PHuette);const float dt=1/25f;string szenen=Arg("--szenen","foldarms,talking,hammering");int laenge=int.Parse(Arg("--bilder","100"),de);
  var holz=Werkstattnetze.Stoff("Kistenholz",new Color(.37f,.25f,.14f),0);var stirn=Werkstattnetze.Stoff("Stirnholz",new Color(.50f,.36f,.21f),1);var eisen=Werkstattnetze.Stoff("Hammereisen",new Color(.20f,.20f,.21f),3);
  GameObject Ding(string name,Holzbau h){var o=new GameObject(name){layer=28};o.AddComponent<MeshFilter>().sharedMesh=h.Netz(name);o.AddComponent<MeshRenderer>().sharedMaterials=new[]{holz,stirn,holz,eisen,holz};return o;}
  foreach(string szene in szenen.Split(','))foreach(bool neu in new[]{false,true}){
   bool geht=szene=="relaxed"||szene=="carry",traegt=szene=="carry",schlaegt=szene=="hammering";string was=szene+"-"+(neu?"neu":"alt");
   var g=GastImSpiel(3);g.ort.name="Bewegung "+was;var kleid=Berufstracht.Versuche(g,Berufstracht.Nachbar,false);float gier=-Fahrt.Winkel(d)*Rad2Deg+(geht?0:62);g.ort.SetPositionAndRotation(f.g.Szene(geht?a:a+d*3),Quaternion.Euler(0,gier,0));
   var form=new Dorfmann(g,kleid,person);form.Formen();var sk=g.kopf.hof.r;var nr=sk.mass.nr;
   if(neu){string clip="frei_"+(geht?"walk-":schlaegt?"":"idle-")+szene;Check(sk.Frei(clip),"Bewegung "+clip+" fehlt in Kleider/Frei0");if(geht)sk.freiGang=clip;else if(szene=="listening")sk.freiOben=clip;}
   // Reden und verschränkte Arme laufen über den Weg des Spiels (Freiruhe).
   Freiruhe.Aus=!neu;Freiruhe.Zeige=neu&&szene=="foldarms"?"arme":neu&&szene=="talking"?"reden":null;
   // Zuhören: Die rechte Hand bleibt an der Hüfte, die linke hängt neben der Schürze.
   if(neu&&szene=="listening"){sk.freiOhne="_r";sk.freiNach=()=>{int l=nr["hand_l"],h=nr["hand_r"];var z=sk.stelle[l];z.x=Min(z.x,sk.freiHand[0].x-.015f);sk.Kette(nr["upperarm_l"],nr["lowerarm_l"],l,z,sk.stelle[nr["lowerarm_l"]]+Vector3.left*.05f,1);sk.Kette(nr["upperarm_r"],nr["lowerarm_r"],h,sk.freiHand[1],sk.stelle[nr["lowerarm_r"]],1);sk.DreheUm(h,sk.freiHandR*Quaternion.Inverse(sk.drehung[h]));};}
   // Kiste: fester Griff links und rechts unten, die Hände werden daran gehalten.
   GameObject kiste=null;int bildNr=0;float handF=0;const float breit=.40f;
   if(traegt){var h=new Holzbau(7);for(int i=0;i<3;i++){float y=-.09f+i*.09f;foreach(float s in new[]{-1f,1f}){h.Bohle(new Vector3(-breit*.5f,y,s*.14f),new Vector3(breit*.5f,y,s*.14f),.022f,.084f,Vector3.up);h.Bohle(new Vector3(s*breit*.47f,y,-.13f),new Vector3(s*breit*.47f,y,.13f),.022f,.084f,Vector3.up);}h.Bohle(new Vector3(-breit*.46f,.115f,-.10f+i*.1f),new Vector3(breit*.46f,.115f,-.10f+i*.1f),.094f,.02f,Vector3.up);h.Bohle(new Vector3(-breit*.46f,-.125f,-.10f+i*.1f),new Vector3(breit*.46f,-.125f,-.10f+i*.1f),.094f,.02f,Vector3.up);}kiste=Ding("Kiste",h);kiste.transform.SetParent(g.kopf.hof.figur,false);
    var mitte0=Vector3.zero;bool da=false;int L=nr["hand_l"],Re=nr["hand_r"];
    sk.freiNach=()=>{var m=neu?(sk.stelle[L]+sk.stelle[Re])*.5f:sk.stelle[nr["spine_02"]]+new Vector3(0,-.03f,.40f);m.x=Lerp(m.x,sk.stelle[nr["spine_03"]].x,.5f);mitte0=da?Vector3.Lerp(mitte0,m,.35f):m;da=true;var o=mitte0+new Vector3(0,.15f,.09f);
     foreach(int s in new[]{-1,1}){string e=s<0?"_l":"_r";int H=nr["hand"+e];var ziel=o+new Vector3(s*(breit*.5f+.012f),-.168f,-.115f);sk.Kette(nr["upperarm"+e],nr["lowerarm"+e],H,ziel,sk.stelle[nr["lowerarm"+e]]+new Vector3(s*.10f,-.12f,-.10f),1);
      // Die Kiste liegt auf den Händen: Handfläche oben, Finger schräg nach innen unter den Boden.
      var lang=(sk.stelle[nr["middle_01"+e]]-sk.stelle[H]).normalized;var breitH=(sk.stelle[nr["index_01"+e]]-sk.stelle[nr["pinky_01"+e]]).normalized;var sollL=new Vector3(-s*.55f,.04f,.83f).normalized;var sollB=Vector3.ProjectOnPlane(new Vector3(s*.83f,0,.55f),sollL).normalized;
      sk.DreheUm(H,Quaternion.LookRotation(sollL,sollB)*Quaternion.Inverse(Quaternion.LookRotation(lang,Vector3.ProjectOnPlane(breitH,lang))));handF=Max(handF,(sk.stelle[H]-ziel).magnitude);}
     kiste.transform.localPosition=o+Vector3.up*sk.hoehe;};}
   // Heute hämmern die Leute der Lieferkette mit der Haltung „Richten“.
   KettenFigur heute=null;KettenPerson arbeiter=null;if(schlaegt&&!neu){heute=new KettenFigur{g=g,tracht=kleid,gewicht=1,werkzeug=new Werkteil(new Werkstattnetze(),"hammer",bau.ort),werkzeugName="hammer"};heute.werkzeug.Stufe(0);arbeiter=new KettenPerson{id=person.id,platz=4,tat=KettenTat.Richten};}
   // Neu: Schmied am Amboss, Ton und Funken auf dem Trefferbild.
   Freihammer schmied=null;if(schlaegt&&neu)schmied=new Freihammer(sk,g,0,0,g.ort.position,Ding,eisen,p=>{ton.Bruch("Amboss",.8f);funkeln.Neu("uebung",p,0xff942b,.047f,.086f,p+Vector3.up*.06f+quer*.05f);funkeln.Neu("uebung",p,0xffb347,.030f,.12f,p+Vector3.up*.10f-quer*.07f);Log("BEWEGUNG | Schlag im Bild "+bildNr+", Bahn "+Z(schmied.Spalt*1000)+" mm über dem Werkstück");});
   float zeit=0,weg=0,rutsch=0;int kontakt=0;var alt=new Vector3[2];var unten=new bool[2];Vector3 tief=Vector3.up*99;float tempo=traegt?.95f:1.1f;
   var ziel=g.kopf.hof.figur;int vorlauf=60;
   for(int n=-vorlauf;n<laenge;n++){
    bool erst=n==-vorlauf;zeit+=dt;if(geht&&!erst)weg+=tempo*dt;g.ort.position=f.g.Szene(geht?a+d*(weg-1):a+d*3);if(sk.leben!=null){sk.leben.partner=g.ort.position+quer*2.2f+vorn*.8f+Vector3.up*1.6f;sk.leben.rede=szene=="talking"?1:szene=="listening"?2:0;}
    bildNr=n;sk.freiZeit=zeit;schmied?.Zeit(erst?0:dt);Gastwetter(g);g.Spiele(geht?"move":schlaegt?"action":"idle",zeit,erst?1:dt);if(heute!=null){f.k.zeit=zeit;KettenPose(heute,4,0,arbeiter,sk,-g.ort.forward,sk.pivot.lossyScale.y);sk.Anwenden();}kleid.Nachpose(traegt||schlaegt,false);form.Tick(dt,traegt||schlaegt,false);
    // Fuß am Boden: Ballen nahe dem tiefsten Stand darf in der Welt nicht wandern.
    for(int z=0;z<2;z++){int b=nr[z==0?"ball_l":"ball_r"];var p=sk.pivot.TransformPoint(sk.stelle[b]);bool u=sk.stelle[b].y<-.047f&&!erst;if(n>0&&u&&unten[z]){var w=p-alt[z];w.y=0;rutsch=Max(rutsch,w.magnitude);kontakt++;}alt[z]=p;unten[z]=u;}
    if(n<0){if(n%6==0)yield return null;continue;}
    var mitte=g.ort.position+Vector3.up*.93f;cam.fieldOfView=30;cam.transform.position=mitte+quer*3.9f+vorn*(geht?1.7f:.9f)+Vector3.up*.30f;cam.transform.LookAt(mitte);spiegel.Tick();meldung=null;meldungBis=0;f.ausgabe.Clear();
    Foto("film/"+was+"-"+n.ToString("D4")+".jpg",960,1080);if(n%25==12){cam.fieldOfView=17;var h=g.ort.position+Vector3.up*1.25f;cam.transform.LookAt(h);spiegel.Tick();Foto("nah/"+was+"-"+n.ToString("D4")+".jpg",900,900);}
    if(n%4==3)yield return null;
   }
   if(schmied!=null){handF=Max(handF,schmied.Griff);Soll(schmied.Schlaege>=3&&Abs(schmied.Spalt)<.004f&&schmied.Kopfabstand>=.08f,was+" | "+schmied.Schlaege+" Schläge, Bahn "+Z(schmied.Spalt*1000)+" mm über dem Werkstück, Hammerkopf mindestens "+Z(schmied.Kopfabstand*100)+" cm vom Kopf");schmied.Dispose();}
   if(neu)Soll(rutsch<.0025f&&handF<.012f,was+" | Fuß rutscht höchstens "+Z(rutsch*1000)+" mm je Bild ("+kontakt+" Bilder am Boden), Hand neben dem Griff "+Z(handF*1000)+" mm");else Log("BEWEGUNG | "+was+" | Fuß rutscht höchstens "+Z(rutsch*1000)+" mm je Bild ("+kontakt+")");
   sk.freiGang=sk.freiGanz=sk.freiOben=sk.freiOhne=null;sk.freiNach=null;if(heute!=null)Destroy(heute.werkzeug.o);if(kiste)Destroy(kiste);Freiruhe.Zeige=null;Freiruhe.Aus=false;form.Dispose();kleid.Dispose();g.Zeige(false);yield return null;
  }
  // --leute: jede freihändige Person mit verschränkten Armen, dazu Werkzeugträger beim Reden mit einer Hand. Vorn, schräg und seitlich.
  if(Flag("--leute"))foreach(var (id,beruf,was) in new[]{(KettenRegel.PForst,Berufstracht.Nachbar,"arme"),(KettenRegel.PKoehler,Berufstracht.Nachbar,"arme"),(KettenRegel.PHauer,Berufstracht.Lagermeister,"arme"),(KettenRegel.PHuette,Berufstracht.Nachbar,"arme"),(KettenRegel.PForst,Berufstracht.Nachbar,"reden"),(KettenRegel.PKoehler,Berufstracht.Nachbar,"reden"),(KettenRegel.PHauer,Berufstracht.Lagermeister,"reden"),(WirtPerson.Id,Berufstracht.Wirt,"reden"),(Fahrt.BaeckerPerson,Berufstracht.Baecker,"reden"),(Fahrt.FeldPerson,Berufstracht.Ackerbauer,"reden"),(Dorfpersonen.Bote,Berufstracht.Bote,"reden"),(Vorortkraft.Id,Berufstracht.Lagermeister,"reden"),(Dorfpersonen.Nachbar,Berufstracht.Nachbar,"reden")}){
   var wer=Dorfpersonen.Von(id);var g=GastImSpiel(3);g.ort.name="Freiruhe "+wer.name;var kleid=Berufstracht.Versuche(g,beruf,id==Dorfpersonen.Nachbar);g.ort.SetPositionAndRotation(f.g.Szene(a+d*3),Quaternion.Euler(0,-Fahrt.Winkel(d)*Rad2Deg+62,0));
   var form=new Dorfmann(g,kleid,wer);form.Formen();var sk=g.kopf.hof.r;Freiruhe.Zeige=was;float zeit=0,rutsch=0;var alt=new Vector3[2];
   for(int n=-60;n<50;n++){zeit+=dt;if(sk.leben!=null){sk.leben.partner=g.ort.position+quer*2.2f+vorn*.8f+Vector3.up*1.6f;sk.leben.rede=was=="reden"?1:0;}Gastwetter(g);g.Spiele("idle",zeit,n==-60?1:dt);kleid.Nachpose(false,false);form.Tick(dt,false,false);
    for(int z=0;z<2;z++){var p=sk.pivot.TransformPoint(sk.stelle[sk.mass.nr[z==0?"foot_l":"foot_r"]]+Vector3.up*sk.hoehe);if(n>0)rutsch=Max(rutsch,(p-alt[z]).magnitude);alt[z]=p;}
    if(n==20||n==45){var m=g.ort.position+Vector3.up*1.18f;int nr_=0;foreach(var weg in new[]{quer+vorn*.23f,quer*.6f+vorn,quer*.4f-vorn}){cam.fieldOfView=26;cam.transform.position=m+weg.normalized*3.1f+Vector3.up*.18f;cam.transform.LookAt(m);spiegel.Tick();meldung=null;f.ausgabe.Clear();Foto("nah/leute-"+wer.name+"-"+was+"-"+n+"-"+nr_+++".jpg",700,900);}}
    if(n%5==0)yield return null;}
   Soll(kleid.Darsteller.freiruhe.Gewicht>.99f&&rutsch<.0025f,wer.name+" "+was+" | Gewicht "+Z(kleid.Darsteller.freiruhe.Gewicht,2)+", Fuß wandert höchstens "+Z(rutsch*1000)+" mm je Bild");
   Freiruhe.Zeige=null;form.Dispose();kleid.Dispose();g.Zeige(false);yield return null;
  }
  Log("BEWEGUNG | Ende, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
