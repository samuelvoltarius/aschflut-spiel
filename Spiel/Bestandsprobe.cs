using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// --bestandsprobe: Bestandstafel der Leute, die am Feuer lehren und dienen (O52, O182), so wie das Spiel sie zeigt.
// Die siebzehn Dorfleute mit eigener Tabelle stehen in --dorfgruppenprobe (mit und ohne --handwerker).
public partial class Fahrt {
 internal string Bestandsaussehen(NetzFigur n)=>SammelName(n);
 internal string Bestandsstufe(int id)=>!netzBilder.TryGetValue(id,out var e)?"fehlt":e.original?"voll":e.sammel!=null?"sammel":e.fern!=null?"ohne Gesicht":"leer";
}
public partial class Ablauf {
 // Abstand und Bildwinkel der gewöhnlichen Spielkamera.
 (float weit,float fov) Spielblick()=>(Vector3.Distance(cam.transform.position,held.ort.position+Vector3.up),cam.fieldOfView);
 void AnzeigenAus(){versteckt=true;foreach(var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))c.enabled=false;}
 static List<NetzFigur> Bestandsleute(bool nacht){
  var l=new List<NetzFigur>();void Dazu(string name,string form,string beruf,int id)=>l.Add(new NetzFigur{id=Fahrt.GefaehrtenId+id,name=name,form=form,art="bewohner",beruf=beruf,aktion="ruhe",hp=100,maxhp=100});
  for(int i=0;i<Klassentafel.Alle.Length;i++){var a=Klassentafel.Alle[i];if(!a.Fertig||a.Ausbilder==null)continue;if(nacht)Dazu(Dorfdienste.NachtName[i],Dorfdienste.NachtForm[i],a.Ausbilder.Beruf,110+i);else Dazu(a.Ausbilder.Name,a.Ausbilder.Form,a.Ausbilder.Beruf,91+i);}
  for(int i=0;i<Dorfdienste.Alle.Length;i++){var d=Dorfdienste.Alle[i];int w=nacht?1:0;Dazu(d.Name[w],d.Form[w],d.Beruf,130+2*i+w);}
  return l;
 }
 IEnumerator Bestandsprobe(){
  Bereit();ZumTitel();Rahmen(.01f,1440,900);yield return null;var de=CultureInfo.InvariantCulture;
  var f=new Fahrt(0,0,2,6088227);Einschiffen(f);yield return null;WetterZuruecksetzen();wetterModus=1;f.k.zeit=654;
  var hier=f.MarktPosition(0);hier=f.g.Nahe(hier,.35f,true,hier);f.p.ort=hier;f.Stopp();for(int i=0;i<40;i++){f.k.gegner.Clear();Bildgang(1/30f);yield return null;}
  var (weit,fov)=Spielblick();Log(string.Format(de,"BESTAND | Spielkamera {0:F1} m, Bildwinkel {1:F0} Grad",weit,fov));versteckt=true;
  const float Abstand=.92f;Vector2 mitte=hier,quer=Vector2.right;float gut=1e9f;var pfosten=new List<Vector2>();f.KarrenPfosten?.Invoke(pfosten.Add);
  for(int i=1;i<2600;i++){var q=hier+Fahrt.Richtung(i*2.39996f)*(.6f*Sqrt(i)+2);for(int r=0;r<16;r++){var d=Fahrt.Richtung(r*PI/8);var v=new Vector2(-d.y,d.x);bool frei=true;foreach(var x in pfosten){float l=Vector2.Dot(x-q,v);if(l>-2.5f&&l<11&&Abs(Vector2.Dot(x-q,d))<7.5f){frei=false;break;}}if(!frei)continue;float lo=1e9f,hi=-1e9f;
   for(int a=-8;a<=8&&frei;a++)for(int b=0;b<=9&&frei;b++){if(b>6&&Abs(a)>8-b*.7f)continue;var p=q+d*(a*.7f)+v*b;frei=f.BedarfPunktFrei(p,.34f);float h=f.g.Hoehe(p);lo=Min(lo,h);hi=Max(hi,h);}
   float w=(hi-lo)*30+(q-hier).magnitude*.3f;if(frei&&w<gut)for(int a=-6;a<=6&&frei;a++)for(int e=0;e<3&&frei;e++){var u=f.g.Szene(q+d*(a*.8f),.3f+.65f*e);frei=!Physics.Linecast(u,f.g.Szene(q+d*(a*.8f)+v*7,.3f+.65f*e))&&!Physics.CheckSphere(u,.2f);}if(frei&&w<gut){gut=w;mitte=q;quer=d;}}if(i%100==99)yield return null;}
  Check(gut<1e9f,"Freier Platz für zwölf");var vor=new Vector2(-quer.y,quer.x);for(int a=-7;a<=7;a++)for(int b=0;b<=9;b++)hain?.ArbeitsplatzFreistellen(mitte+quer*(a*.9f)+vor*b,1.1f);
  if(gefaehrtenFiguren.Length>0)GefaehrtenBildEnde();netzkoerperAn=true;f.NetzAuge=cam;f.NetzbildVorbereiten();
  foreach(var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))c.enabled=false;
  var hin=f.g.Szene(mitte+vor)-f.g.Szene(mitte);hin.y=0;hin.Normalize();Vector2 ich=mitte+vor*5;
  void Bild(string n,Vector3 ziel,float w,float winkel,float hoch,int b,int h){held.ort.gameObject.SetActive(false);cam.fieldOfView=winkel;cam.transform.position=ziel+hin*w+Vector3.up*hoch;cam.transform.LookAt(ziel);hain?.Sicht(cam);weltpflanzen?.Sicht(cam);spiegel.Tick();AnzeigenAus();meldung=null;meldungBis=0;f.ausgabe.Clear();Foto(n,b,h);held.ort.gameObject.SetActive(true);}
  foreach(bool nacht in new[]{false,true}){
   string t=nacht?"nacht":"tag";var l=Bestandsleute(nacht);var alle=l.ToArray();var gleich=new Dictionary<string,List<string>>();
   for(int i=0;i<alle.Length;i++){var p=mitte+quer*((i-(alle.Length-1)*.5f)*Abstand);alle[i].x=p.x;alle[i].z=p.y;alle[i].blick=Fahrt.Bewohnerblick(vor);string s=f.Bestandsaussehen(alle[i]);if(!gleich.TryGetValue(s,out var wer))gleich[s]=wer=new List<string>();wer.Add(alle[i].name);}
   foreach(var x in gleich)Log($"BESTAND | {t} | gleiches Aussehen {x.Key}: {string.Join(", ",x.Value)}");
   Log($"BESTAND | {t} | {alle.Length} Leute, {gleich.Count} verschiedene Aussehen");
   void Schritt(){f.k.zeit=654;f.k.gegner.Clear();f.k.gefahr=0;f.p.hp=Max(f.p.hp,100);f.p.ort=ich;f.Stopp();Bildgang(1/30f);f.NetzbildAktualisieren(alle,int.MinValue,1/30f);}
   int Ohne(){int n=0;foreach(var a in alle){string s=f.Bestandsstufe(a.id);if(s!="voll"&&s!="sammel")n++;}return n;}
   ich=mitte+vor*5;float an=Time.realtimeSinceStartup;int bilder=0;for(;bilder<2500&&(bilder<30||Ohne()>0);bilder++){Schritt();yield return null;if(bilder==60){string wer="";foreach(var a in alle)wer+=a.name+" "+f.Bestandsstufe(a.id)+", ";Log("BESTAND | "+t+" | nach 60 Bildern: "+wer);Bild(t+"-ankunft",f.g.Szene(mitte,.95f),10,25,.45f,2400,760);}}
   Log(string.Format(de,"BESTAND | {0} | alle mit Gesicht nach {1} Bildern und {2:F1} s, noch ohne: {3}",t,bilder,Time.realtimeSinceStartup-an,Ohne()));Check(Ohne()==0,"Leute ohne Gesicht: "+Ohne());
   for(int i=0;i<30;i++){Schritt();yield return null;}Bild(t+"-reihe",f.g.Szene(mitte,.95f),10,25,.45f,2400,760);
   // Rücken und Seite: Röcke und Umhänge müssen auch dort geschlossen sein. Alle nacheinander als voller Körper, von der Seite und von hinten.
   foreach(var (art,grad) in new[]{("hinten",180f),("seite",90f)}){
    foreach(var a in alle)a.blick=Fahrt.Bewohnerblick(vor)+grad;
    for(int i=0;i<alle.Length;i++){var o=new Vector2(alle[i].x,alle[i].z);ich=o+vor*2;for(int s=0;s<400&&(s<24||f.Bestandsstufe(alle[i].id)!="voll");s++){Schritt();yield return null;}Bild($"{t}-{art}-{i+1:00}-{alle[i].name}",f.g.Szene(o,.8f),4.2f,27,.55f,500,900);}
    ich=mitte+vor*30;for(int i=0;i<40;i++){Schritt();yield return null;}Bild(t+"-"+art+"-reihe",f.g.Szene(mitte,.95f),10,25,.45f,2400,760);
   }
   foreach(var a in alle)a.blick=Fahrt.Bewohnerblick(vor);ich=mitte+vor*5;for(int i=0;i<40;i++){Schritt();yield return null;}
   // Je Person: Der Spieler steht zwei Meter davor, wie beim Ansprechen.
   for(int i=0;i<alle.Length;i++){
    var o=new Vector2(alle[i].x,alle[i].z);ich=o+vor*2;for(int s=0;s<400&&(s<24||f.Bestandsstufe(alle[i].id)!="voll");s++){Schritt();yield return null;}
    Log($"BESTAND | {t} | {i+1:00} {alle[i].name} | Form {alle[i].form}, Beruf {alle[i].beruf}, Darstellung {f.Bestandsstufe(alle[i].id)}");
    if(i%4==0)Bild($"{t}-spielblick-{i/4+1}",f.g.Szene(mitte+quer*((Min(i+1.5f,alle.Length-1)-(alle.Length-1)*.5f)*Abstand),1),weit,fov,.5f,1920,1080);
    Bild($"{t}-ganz-{i+1:00}-{alle[i].name}",f.g.Szene(o,.95f),weit,2*Atan(1.12f/weit)*Rad2Deg,.35f,400,900);Bild($"{t}-kopf-{i+1:00}-{alle[i].name}",f.g.Szene(o,1.62f),1.5f,19,.03f,560,680);yield return null;
   }
   f.NetzbildLoeschen();f.NetzAuge=cam;f.NetzbildVorbereiten();yield return null;
  }
  netzkoerperAn=false;f.NetzbildLoeschen();versteckt=false;ZumTitel();yield return null;Log("Bestandsprobe OK");Application.Quit(0);
 }
}
}
