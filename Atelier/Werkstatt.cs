using System;
using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 int rolle,leiste,ansicht,lichtArt,essenz,stellung,stil;
 Gestalt gast;
 float sek,abschnitt,visier,neig,zoom,zoomZiel,zielWinkel,zielNeigung;
 Vector2 versatz,mausAlt;
 Vector3 zielAlt;
 bool kreisen,ziehen,schieben,auswahl,glatt;
 bool atelierEinstieg;
 float vorgabeZoom;
 string folge,folgendePose;
 bool aufsetzen;
 float boden;
 [Serializable] sealed class Anprobe {
   public int farbe,schnitt,haar;public int[] set;
   public Nahtstand naht=new Nahtstand();
   public Hautbild.Befund haut;
   public float tuell;
   public bool[] lagen;public bool ruecken;
   public void Merken(Spielerin h){
     naht.Merken(h);haut=h.hautbild.Stand();
     set=(int[])h.kombination.Clone();tuell=h.tuell;farbe=h.farbe;schnitt=h.schnitt;ruecken=h.ruecken;haar=h.frisur;lagen=new bool[11];
     for(int i=0;i<lagen.Length;i++)lagen[i]=h.Sichtbar(i);
   }
   public void Laden(Spielerin h,Camera cam){
     if(lagen==null)return;
     if(set!=null)Array.Copy(set,h.kombination,5);
     h.tuell=tuell;h.farbe=farbe;h.schnitt=schnitt;h.ruecken=ruecken;
     if(h.frisur!=haar)h.Frisieren(cam,haar);
     for(int i=0;i<6;i++)h.lagen[i]=lagen[i];
     h.brille=lagen[6];h.ring=lagen[7];h.armreif=lagen[8];h.amulet=lagen[9];h.ohrringe=lagen[10];naht.Laden(h);h.hautbild.Laden(haut);h.Anziehen();
   }
 }
 Anprobe[] ausstattung;
 static readonly string[] faecher={"Gesicht","Porträt","Figur","Hände","Füße","Profil","Rechte Hand","Linke Hand","Rücken","Schultern","Taille","Knie","Schuhe","Haare","Ohren"};
 static readonly float[] abstand={.234f,.668f,1.524f,.61f,.324f,.252f,.192f,.192f,.732f,.394f,.452f,.363f,.212f,.402f,.147f};
 static readonly string[] haltung={"Entspannt","Stand","Hand an Hüfte","Arme","Gewicht verlagern","Faust","Gehen","Laufen","Sprung","Mondflut","Tango","Schattenkampf","Zaubern","Sprechen","Lachen","Brille","Richten","Vorbeugen","Strecken"};
 static readonly string[] gesten={"atelier","ruhe","huft","arm","last","faust","gehen","laufen","sprung","mond","tango","studie","zauber","reden","lachen","brille","richten","beugen","strecken"};
 static readonly string[] arten={"hand","stab","bogen","klinge"};
 static readonly string[] stilanzeige={"Freihand","Zauberstab","Bogen","Schwert und Schild"};
 static string Bewegung(string key){
   switch(key){
     case "idle":return "Ruhe";case "move":return "Unterwegs";case "action":return "Aktion";
     case "react":return "Reaktion";case "greet":return "Grüßen";case "signal":return "Weg zeigen";case "flug":return "Fliegen";
     default:return key;
   }
 }
 static readonly string[] helfer={"Brille","Ringe","Armreifen","Halskette","Ohrringe"};
 static readonly string[] frisuren={"Halboffen","Hochgesteckt","Geflochten"};
 void ZumAtelier(int nr){
   Pflege.Umgebung=0;
   ausstattung=new[]{new Anprobe(),new Anprobe(),new Anprobe()};ort=Ort.Atelier;
   schrankZeigen=false;
   saal=new Saal(cam,strahlen);spiegel=saal.spiegel;StudioLicht(1.542f);
   versteckt=hilfe=still=langsam=auswahl=kreisen=false;
   ton.Ruhe();ton.Wechsel(0);leiste=lichtArt=essenz=0;ansicht=0;referenz=false;
   Modell(nr);
   atelierEinstieg=held!=null&&ansicht==0;
 }
 void Ablegen(){
   Abtrocknen();WaermeAus();
   if(gast!=null){gast.Zeige(false);gast.Dispose();gast=null;}
   if(held!=null){
    if(!SchrankSichern())ausstattung[held.id].Merken(held);
    spiegel.Vergiss(held);held.Dispose();held=null;
   }
 }
 void AtelierSchluss(){
   atelierFunken?.Dispose();atelierFunken=null;zuletzt=null;
   Ablegen();saal?.Dispose();saal=null;spiegel=null;film.atelier=false;film.belichtung=1;
   Shader.SetGlobalFloat("_Diagnose",0);Shader.SetGlobalFloat("_Studie",0);
 }
 void Modell(int nr){
   bool person=held!=null;
   Ablegen();auswahl=false;ton.Ruhe();ton.Wechsel(0);
   rolle=(nr+rollen.catalogue.Length)%rollen.catalogue.Length;
   stellung=stil=0;abschnitt=sek=0;folgendePose=null;aufsetzen=false;
   var f=rollen.catalogue[rolle];
   if(rolle>2)referenz=false;
   if(rolle>2&&ansicht>2)ansicht=2;
   if(rolle<3){
    if(Test){
       Check(Daten.Namen[f.hero]==f.name,"Identität "+f.name);
       Log($"Katalog {rolle} · {f.name} · Modell {f.hero}");
    }
    Besetze(f.hero,true);held.ort.rotation=Quaternion.Euler(0,180,0);
    SchrankLesen();
    ausstattung[held.id].Laden(held,cam);
    folge="atelier";held.Pose(folge,0,0,false,0);
    boden=Sohlen();saal.Tick(boden);
   }else{
    leiste=0;folge="idle";gast=Darsteller(rolle).Setze();
    gast.Schatten(spiegel);gast.kopf?.Binde(spiegel,true);
    gast.Spiele("idle",0);boden=0;saal.Tick(0);
    var b=gast.daten.satz;
    float k=1.86f/Max(.15f,b.width*.78f,b.height)*(f.elite?1.07f:1);
    gast.ort.localScale=Vector3.one*k;
    gast.ort.position=new Vector3(-b.center[0],.5f*b.height-b.center[1],b.center[2])*k;
    if(gast.daten.vogel)gast.ort.position=new Vector3(gast.ort.position.x,boden,gast.ort.position.z);
   }
   Ausschnitt(held==null?2:person?ansicht:0,true);
   if(referenz)Referenz(true,false);
 }
 void Ausschnitt(int nr,bool sofort=false){
   atelierEinstieg=false;
   if(referenz&&nr!=0&&nr!=1&&nr!=5)Referenz(false,false);
   ansicht=nr;versatz=Vector2.zero;kreisen=false;
   zielWinkel=nr==0?-.17f:nr==1?.297f:nr==5?-1.301f:nr==8?3.074f:nr==6?-.432f:nr==7?.436f:nr==4||nr==12?.775f:nr==14?-1.289f:.074f;
   zielNeigung=nr==0||nr==5?-.05f:nr==4||nr==12?.281f:nr==6||nr==7?.152f:nr==13?.193f:.032f;
   zoomZiel=held==null?(nr==2?1.69f:nr==1?1.095f:.732f):abstand[nr];
   if(held==null&&gast?.kopf!=null&&(nr==0||nr==1))
     zoomZiel=(nr==0?.288f:.675f)*gast.kopf.Faktor;
   vorgabeZoom=zoomZiel;
   if(sofort){zoom=zoomZiel;visier=zielWinkel;neig=zielNeigung;glatt=false;}
 }
 void SpielerPose(string f){
   zielPhase=-1;
   if(referenz&&f!="atelier")Referenz(false,false);
   if(held!=null&&folge=="brille"&&!referenz){
      if(f=="brille"){aufsetzen=!aufsetzen;folgendePose=null;}
      else {aufsetzen=true;folgendePose=f;}
      return;
   }
   if(f==folge&&f!="atelier"&&f!="idle")f=held==null?"idle":"atelier";
   if(held==null){
      folge=f;abschnitt=0;stellung=Max(0,Array.FindIndex(gast.daten.satz.clips,c=>c.name==f));return;
   }
   if(f=="brille"){
     if(!held.brille){held.brille=true;held.Anziehen();}
     aufsetzen=false;folgendePose=null;
   }
   if(folge=="reden"||folge=="lachen")ton.Ruhe();
   if(f=="reden")ton.Spreche(held.id==1?"lyra-1":"lyra-5",held.id==1?"Ich bin Lyra. Und du?":"Komm mit. Die Flut steigt.",Laut.Tonhoehe(held.id,false));
   if(f=="lachen")ton.Spreche("lyra-2","Das war knapp!",Laut.Tonhoehe(held.id,true));
   ton.Wechsel(f=="mond"?3:f=="tango"?4:0);
   folge=f;abschnitt=0;stellung=Max(0,Array.IndexOf(gesten,f));
   if(f=="zauber"){
     // Nur das unberührte Einstiegsbild wechselt auf die Figur. Gewählte Details bleiben stehen.
     if(atelierEinstieg&&ansicht==0&&Approximately(zoomZiel,vorgabeZoom)&&versatz.sqrMagnitude<.000001f)Ausschnitt(2);
     ZauberAusloeser();return;
   }
   if(Dehnung.Ist(f)){Ausschnitt(2);zoomZiel=f=="beugen"?1.562f:1.923f;zielWinkel=f=="beugen"?.863f:.102f;return;}
   if(Array.IndexOf(arten,f)>=0){Ausschnitt(2);vorgabeZoom=zoomZiel=f=="hand"?1.63f:1.885f;return;}
   if(ansicht==0||ansicht==5||ansicht==1){
     if(f=="sprung"||f=="gehen"||f=="laufen"||f=="mond"||f=="tango"||f=="studie"||Array.IndexOf(arten,f)>=0)Ausschnitt(2);
     else if(f=="faust"||f=="brille"||f=="arm")Ausschnitt(1);
   }
 }
 void Haltung(int d){
   if(Array.IndexOf(arten,folge)>=0){stil=(stil+d+arten.Length)%arten.Length;SpielerPose(arten[stil]);return;}
   int max=held==null?gast.daten.satz.clips.Length:gesten.Length;
   int n=(stellung+max+d)%max;SpielerPose(held!=null?gesten[n]:gast.daten.satz.clips[n].name);
 }
 void Schau(int n){schrankZeigen=rissKlick=vorgemerkt=false;leiste=leiste==n?0:n;auswahl=false;}
 void Umschalten(int n){
   if(n<6)held.lagen[n]=!held.lagen[n];
   if(n==6)held.brille=!held.brille;if(n==7)held.ring=!held.ring;
   if(n==8)held.armreif=!held.armreif;if(n==9){
     if(!held.amulet&&held.KragenDefekt){Hinweis("Kragen gerissen · neues Teststück wählen");return;}
     held.amulet=!held.amulet;
   }
   if(n==10)held.ohrringe=!held.ohrringe;held.umkleide.Wechsel();
   if(n==5)boden=Sohlen();
 }
 void Steuerung(out bool muskelTaste){
   muskelTaste=false;
   if(Gedrueckt(KeyCode.Escape)){
    if(hilfe)hilfe=false;
    else if(auswahl)auswahl=false;
    else if(versteckt)versteckt=false;
    else if(leiste>0)leiste=0;
    else if(referenz)Referenz(false);
    else if(folge!="atelier"&&folge!="idle")SpielerPose(held==null?"idle":"atelier");
    else Plan(ZurueckZurReise);
    return;
   }
   if(hilfe)return;
   if(Gedrueckt(KeyCode.PageDown)||pad.Neu(Steuergeraet.RB))Modell(rolle+1);
   if(Gedrueckt(KeyCode.PageUp)||pad.Neu(Steuergeraet.LB))Modell(rolle-1);
   for(int i=0;i<5;i++)if(Gedrueckt(KeyCode.Alpha1+i))Ausschnitt(i);
   if(Gedrueckt(KeyCode.R))kreisen=!kreisen;
   if(Gedrueckt(KeyCode.H))versteckt=!versteckt;
   if(Gedrueckt(KeyCode.L))LichtArt();
   if(Gedrueckt(KeyCode.Space))still=!still;
   if(Gedrueckt(KeyCode.Z))langsam=!langsam;
   if(Gedrueckt(KeyCode.Period)){still=true;Einzel=true;}
   if(Gedrueckt(KeyCode.LeftArrow))Haltung(-1);
   if(Gedrueckt(KeyCode.RightArrow))Haltung(1);
   if(Gedrueckt(KeyCode.Home))Ausschnitt(ansicht);
   if(Gedrueckt(KeyCode.F8))Aufnehmen();
   if(Gedrueckt(KeyCode.F9)&&Spiegel.Moeglich)RTX();
   if(held==null){
      if(gast?.kopf!=null&&Gedrueckt(KeyCode.F4))Schau(3);
      return;
   }
   if(Gedrueckt(KeyCode.F6))Referenz(!referenz);
   if(Gedrueckt(KeyCode.Alpha6))Ausschnitt(5);
   if(Gedrueckt(KeyCode.F2))Schau(1);
   if(Gedrueckt(KeyCode.F3))Schau(2);
   if(Gedrueckt(KeyCode.F4))Schau(3);
   if(Gedrueckt(KeyCode.I))Schau(4);
   muskelTaste=Gedrueckt(KeyCode.U);
   if(muskelTaste)Schau(5);
   if(Gedrueckt(KeyCode.G)){essenz=(essenz+1)%3;Shader.SetGlobalFloat("_Studie",essenz);}
   if(Gedrueckt(KeyCode.W)){held.wetter.wind=held.wetter.wind>2?.2f:7.6f;Melde("Wind   "+held.wetter.wind.ToString("0.0")+" m/s");}
   if(Gedrueckt(KeyCode.B)){held.rig.verfolgen=!held.rig.verfolgen;Melde(held.rig.verfolgen?"Blick folgt der Kamera":"Blick gelöst");}
   if(Gedrueckt(KeyCode.E))held.rig.ausdruck=(held.rig.ausdruck+1)%3;
   for(int i=0;i<tasten.Length;i++)if(Gedrueckt(tasten[i]))Aktion(i);
 }
 static readonly KeyCode[] tasten={KeyCode.S,KeyCode.A,KeyCode.P,KeyCode.J,KeyCode.D,KeyCode.V,KeyCode.N,KeyCode.T,KeyCode.K,KeyCode.C,KeyCode.X,KeyCode.O,KeyCode.Q};
 static readonly string[] aktionen={"Sprechen","Lachen","Brille","Sprung","Gehen","Laufen","Mondflut","Tango","Studie","Kampfstil","Faust","Ohrringe","Zaubern"};
 static readonly string[] zielPose={"reden","lachen","brille","sprung","gehen","laufen","mond","tango","studie","hand","faust","","zauber"};
 void Aktion(int i){
    if(i==11){Umschalten(10);return;}
    if(i==9){SpielerPose(Array.IndexOf(arten,folge)>=0?"atelier":arten[stil]);return;}
    SpielerPose(zielPose[i]);
 }
 void LichtArt(){
    lichtArt=(lichtArt+1)%3;
    StudioLicht(sek);
    if(lichtArt>0){
     licht.sonne.color=lichtArt==1?new Color(.97f,.945f,.95f):new Color(1,.74f,.553f);
     licht.sonne.intensity=lichtArt==1?3.04f:1.75f;
     licht.sonne.transform.rotation=Quaternion.LookRotation(lichtArt==1?new Vector3(.27f,-.5f,1):new Vector3(.95f,-.22f,.31f));
    }
    Melde(new[]{"Galerie","Tageslicht","Streiflicht"}[lichtArt]);
 }
 void AtelierKamera(float dt){
   if(!Test){
    if(!u.blockiert&&!u.benutzt&&!hilfe){
     if(Linksklick){ziehen=true;kreisen=false;}
     if(Rechtsklick||Input.GetMouseButtonDown(2))schieben=true;
     if(u.rad!=0||ziehen||schieben)atelierEinstieg=false;
     zoomZiel=Clamp(zoomZiel*Exp(-u.rad*.135f),.062f,4.87f);
    }
    ziehen&=Input.GetMouseButton(0);schieben&=Input.GetMouseButton(1)||Input.GetMouseButton(2);
    var delta=u.Maus-mausAlt;
    if(ziehen){zielWinkel+=delta.x*.0063f;zielNeigung=Clamp(zielNeigung+delta.y*.0048f,-1.35f,1.375f);}
    if(schieben){versatz.x-=delta.x*zoom*.00149f;versatz.y+=delta.y*zoom*.00149f;}
    mausAlt=u.Maus;
   }
   // Controller: rechter Stick dreht, Trigger zoomen
   if(pad.da&&!hilfe&&(!Test||padProbe)&&(pad.rechts!=default||pad.lt>.1f||pad.rt>.1f)){
    float pt=Min(dt,.05f);kreisen=false;atelierEinstieg=false;
    zielWinkel+=pad.rechts.x*2.2f*pt;zielNeigung=Clamp(zielNeigung-pad.rechts.y*1.5f*pt,-1.35f,1.375f);
    zoomZiel=Clamp(zoomZiel*Exp((pad.lt-pad.rt)*1.6f*pt),.062f,4.87f);
   }
   if(kreisen&&!still&&!hilfe)zielWinkel+=dt*.302f*tempo;
   float f=1-Exp(-dt*13.8f);
   float b=zoomZiel;
   float zauberRahmen=0;
   if(held!=null&&folge=="zauber"&&ansicht==2&&Approximately(b,vorgabeZoom)&&versatz.sqrMagnitude<.000001f){
      // Während der Vorbereitung nach oben öffnen. Das Mausradziel bleibt unangetastet.
      zauberRahmen=SmoothStep(0,1,InverseLerp(0,.42f,abschnitt))*
                    (1-SmoothStep(0,1,InverseLerp(zauberEnde-.64f,zauberEnde,abschnitt)));
      b=Lerp(b,1.98f,zauberRahmen);
   }
   if(folge=="sprung"&&ansicht==2){
      float a=SmoothStep(0,1,InverseLerp(.21f,.815f,abschnitt))*(1-SmoothStep(0,1,InverseLerp(1.284f,1.796f,Lastpfad.Quellzeit(abschnitt))));
      b*=1+.428f*a;
   }
   zoom=Lerp(zoom,b,f);
   visier+=DeltaAngle(visier*Rad2Deg,zielWinkel*Rad2Deg)*Deg2Rad*f;
   neig=Lerp(neig,zielNeigung,f);
   Vector3 aim;
   if(held==null){
     var z=gast.daten.satz;
     aim=gast.ort.position+new Vector3(z.center[0],z.center[1],-z.center[2])*gast.ort.localScale.x;
     aim.y+=(ansicht==0||ansicht==1?.18f:ansicht==4?-.24f:0)*z.height*gast.ort.localScale.x;
     if(gast.kopf!=null&&(ansicht==0||ansicht==1))aim=gast.kopf.Blickpunkt-Vector3.up*(ansicht==1?.244f:0)*gast.kopf.Faktor;
   }else{
    var r=held.rig;
    var forward=r.KopfQ*Vector3.forward;
    float side=Abs(forward.x*Cos(visier)+forward.z*Sin(visier));
    float lateral=SmoothStep(0,1,InverseLerp(.278f,.936f,side))*SmoothStep(0,1,InverseLerp(.165f,.26f,zoom));
    var hinge=new Vector3(0,1.71f,.062f-.059f*lateral);
    aim=r.Kopf+r.KopfQ*(hinge-Daten.V(r.mass.rest,r.kopf*3))*r.KopfMass;
    float blend=SmoothStep(0,1,InverseLerp(.944f,.215f,zoom));
    var axis=new Vector3(.031f,2.304f-.103f,-.029f)/1.326f;
    aim=Vector3.Lerp(axis,aim,blend)-Vector3.up*(blend*.07f*(aim.y-axis.y)+(ansicht==1?.339f:.004f)/1.326f);
    Vector3 Paar(string k)=>(r.Welt(k+"_l")+r.Welt(k+"_r"))*.5f;
    switch(ansicht){
     case 2:{
        float y=.879f+.175f*zauberRahmen;
        if(folge=="sprung"){
           float los=SmoothStep(0,1,InverseLerp(.325f,.74f,abschnitt));
           float ende=SmoothStep(0,1,InverseLerp(2.23f,2.947f,Lastpfad.Quellzeit(abschnitt)));
           y+=los*Lerp(.158f+.837f*r.hoehe+.036f*Max(0,held.lastpfad.hub),-.346f,SmoothStep(0,1,InverseLerp(1.337f,1.742f,Lastpfad.Quellzeit(abschnitt))))*(1-ende);
        }else if(Array.IndexOf(arten,folge)>=0)y+=.17f;
        else if(folge=="strecken")y+=.175f*held.dehnung.anteil;
        else if(folge=="beugen")y-=.219f*held.dehnung.anteil;
        aim=new Vector3(0,y,0);
        break;
     }
     case 3:aim=Paar("hand")-Vector3.up*.053f;break;
     case 4:aim=Paar("ball")+Vector3.up*.063f;break;
     case 6:aim=Vector3.Lerp(r.Welt("hand_r"),r.Welt("middle_02_r"),.66f);break;
     case 7:aim=Vector3.Lerp(r.Welt("hand_l"),r.Welt("middle_02_l"),.66f);break;
     case 8:aim=r.Welt("spine_02");break;
     case 9:aim=Paar("clavicle");break;
     case 10:aim=r.Welt("spine_01");break;
     case 11:aim=Paar("calf");break;
     case 12:aim=r.Welt("ball_r");break;
     case 13:aim=r.Kopf+Vector3.up*.036f;break;
     case 14:aim=r.Kopf+r.KopfQ*new Vector3(.077f,.01f,0);break;
    }
   }
   zielAlt=glatt?Vector3.Lerp(zielAlt,aim,1-Exp(-(ansicht>=3?34.5f:15.5f)*dt)):aim;
   glatt=true;
   var right=new Vector3(Cos(visier),0,Sin(visier));
   float offset=gestaltOffen?-.3f:leiste>0&&!versteckt?.103f:!versteckt&&held==null?-.201f:0;
   float anteil=InverseLerp(.68f,1.41f,zoom);
   var blickziel=zielAlt+right*(versatz.x+zoom*offset);
   float fov=Lerp(11.4f,29,anteil);
   // Kamera bleibt über dem Boden: Neigung so begrenzen, dass auch die Unterkante der Near-Plane (Near/cos(halbes Sichtfeld) unter der Kamera) über der Bodenfläche bleibt.
   float kameraAbstand=zoom/1.326f/Tan(fov*Deg2Rad*.5f);
   float nahEbene=Clamp(kameraAbstand*.168f,.023f,2.4f);
   float sockel=Max(boden,Sohlen()),grenze=sockel+.05f;
   float bodenHoehe=grenze+nahEbene/Cos(fov*Deg2Rad*.5f);
   // Ein beim Herauszoomen verschobenes Ziel kann beim Nahzoom unter dem Sockel liegen.
   // Zuerst die Neigung für ein erreichbares Ziel wählen, dann mit der endgültigen Bildachse schieben.
   float zielHoehe=Max(sockel,blickziel.y+Cos(neig)*versatz.y);
   neig=Max(neig,Asin(Clamp((bodenHoehe-zielHoehe)/Max(kameraAbstand,.001f),-1,1)));
   var up=new Vector3(-Sin(neig)*Sin(visier),Cos(neig),Sin(neig)*Cos(visier));
   if(versatz.y<0)versatz.y=Max(versatz.y,Min(0f,sockel-blickziel.y)/Max(.001f,up.y));
   PortraetBlick(blickziel+up*versatz.y,neig,visier,zoom/1.326f,fov);
   Sprungbild();
   // Auch die Sprungkorrektur kann das Auge versetzen. Die tiefste Ecke bestimmt die ganze Nahebene.
   var auge=cam.transform;
   float unten=auge.position.y;
   for(int y=0;y<=1;y++)for(int x=0;x<=1;x++)
      unten=Min(unten,cam.ViewportToWorldPoint(new Vector3(x,y,cam.nearClipPlane)).y);
   if(unten<grenze)auge.position+=Vector3.up*(grenze-unten);
 }
 // Bound the vertical composition using the actual joint positions. The
 // slider, closeups and manually dragged views must remain unrestricted.
 void Sprungbild(){
    if(ansicht!=2||folge!="sprung"||held==null||versatz.sqrMagnitude>.0001f||zoomZiel<1.42f&&!Flag("--sprungfilm"))return;
    var eye=cam.transform;var r=held.rig;
    float oben=-100,unten=100;
    float frustum=Tan(cam.fieldOfView*Deg2Rad*.5f)*(versteckt?.873f:.792f);
    void Rand(Vector3 punkt,float radius){
       var p=eye.InverseTransformPoint(punkt);
       oben=Max(oben,p.y+radius-p.z*frustum);
       unten=Min(unten,p.y-radius+p.z*frustum);
    }
    Rand(r.Kopf+Vector3.up*.067f,.107f);
    Rand(r.Welt("middle_03_l"),.032f);Rand(r.Welt("middle_03_r"),.032f);
    Rand(r.Welt("hand_l"),.068f);Rand(r.Welt("hand_r"),.068f);
    Rand(r.Welt("ball_l"),.06f);Rand(r.Welt("ball_r"),.06f);
    Rand(r.Welt("calf_l"),.081f);Rand(r.Welt("calf_r"),.081f);
    if(oben>unten){
        eye.position-=eye.forward*((oben-unten)*.5f/frustum);
        eye.position+=eye.up*((oben+unten)*.5f);
    }else eye.position+=eye.up*Clamp(0,oben,unten);
 }
 bool TextKnopf(string name,float x,float y,float a,float h=38,bool aktiv=false){
   bool hover=u.Bereich(x,y,a,h);bool click=u.Taste(x,y,a,h);
   if(aktiv||hover)u.Grund(x,y,a,h,Gold,hover?.136f:.07f);
   u.Wort(name,x+a*.5f,y+h*.49f,14,aktiv?Gold:hover?Elfen:Text,1,1,0,1,a-10);
   if(aktiv)u.Grund(x+10,y+h-1,a-20,1,Gold);
   return click;
 }
 void Werkstatt(float dt){
   bool muskelTaste=false;if(!gestaltOffen)Steuerung(out muskelTaste);else{GestaltSeite();if(ort!=Ort.Atelier||held==null)return;}
   if(!gestaltOffen&&!versteckt&&!hilfe)Seite(muskelTaste);
   if(!versteckt&&uiZeit<probeBis&&probeHinweis!=null)u.Wort(probeHinweis,u.w*.5f,u.h-109,16,Gold,1,1);
   if(hilfe)Tastenhilfe();
   Diagnose();AuswahlMaus();
   if(!versteckt&&!hilfe&&ton.text!=null){
    float m=u.w*.5f;
    u.Grund(m-206,u.h-145,412,45,Dunkel,.8f);
    u.Wort(ton.text,m,u.h-124,20,Elfen,4,1);
   }
   float t=hilfe||referenz?0:Einzel?1/60f:still?0:dt*tempo;
   if(zielPhase>0&&(folge=="sprung"||Dehnung.Ist(folge))&&t>0&&abschnitt+t>=zielPhase){
      t=Max(0,zielPhase-abschnitt);still=true;zielPhase=-1;
   }
   sek+=t;
   if(folge=="brille"){
     abschnitt=Clamp(abschnitt+(aufsetzen?-t:t),0,Fassung.Ende);
     if(aufsetzen&&abschnitt<=0){
       folge="";string naechste=folgendePose??"atelier";
       folgendePose=null;aufsetzen=false;SpielerPose(naechste);
     }
   }else abschnitt+=t;
   Shader.SetGlobalFloat("_Clock",sek);
   if(held!=null){
    var r=held.rig;
    bool once=folge=="sprung"||folge=="reden"||folge=="lachen"||folge=="brille"||folge=="zauber"||folge=="richten";
    if(once&&abschnitt>r.Clip(folge).Laenge)SpielerPose("atelier");
    bool sagt=folge=="reden"||folge=="lachen";
    if(sagt&&Einzel&&still&&t>0)ton.Einzelbild(t);
    r.tonzeit=sagt&&!Test?ton.Aufnahmezeit:-1;
    r.schau=DeltaAngle(-.17f*Rad2Deg,visier*Rad2Deg)*Deg2Rad;
    r.neigung=neig+.05f;
    held.klimaTempo=zeitstufe;
    if(referenz){
     r.Original(ReferenzNummer);r.Anwenden();held.strick.Tick(0,0);held.Stoffdaten();held.haar.Tick(0);
    }else if(folge=="zauber")ZauberPose(t);
    else held.Pose(folge,abschnitt,t,!once,.253f);
    held.gewebe.niveau=boden;gestaltFalk?.Tick();
   }else gast.Spiele(folge,abschnitt,t);
   ZauberTick(!referenz);
   if(!versteckt&&!hilfe&&folge=="zauber")u.Wort(ZauberAnzeige(),82,262,12,Gold,1);
   saal.Tick(boden,held,gast);
   AtelierKamera(dt);LastAnzeige();
   if(zauberPhase>=0)ZauberSchimmer(t);else Schimmer(t);
   Schauer(t);
   spiegel.Tick();
   if(held!=null&&LaborAktiv&&uiZeit>=naechstesMerken)SchrankSichern();
 }
 void Seite(bool muskelTaste){
   float w=u.w,h=u.h,x=51,y=42;
   bool gross=u.textSkala>1.001f;
   // Ruhiger Grund unter der Bedienspalte, breit genug für die zweite Aktionsspalte
   float grund=gross?510:352;u.Grund(0,0,grund,h,0x08070b,.80f);u.Verlauf(grund,0,150,h,0x08070b,.80f,0);u.Verlauf(0,0,w,118,0x050405,.65f,0,true);
   u.Verlauf(0,h-261,w,261,0x0b080c,0,.78f,true);
   u.Stern(x+20,y+18,20);
   u.Wort("ASCHFLUT",x+56,gross?36:y+10,21,Elfen,3,0,2.45f);
   u.Rubrik("Figurenatelier",x+56,gross?78:y+35,Gold,0,2.48f);
   if(u.Taste(x,gross?15:y-8,gross?404:231,gross?78:53))Plan(ZurueckZurReise);
   float rechts=w-49;
   // Größere Beschriftungen belegen zwei gleichwertige Zeilen.
   // Das Bedienfeld wächst mit den Glyphen. Jede Aktion bleibt einmalig.
   float ende=rechts;
   bool Kopfknopf(string name,float offset,float b,bool an=false,bool unten=false){
    float breite=gross?Max(b,Ceil(u.Breite(name,14,1))+20):b;
    if(gross)ende-=breite;
    float links=gross?ende:rechts-offset;
    if(gross)ende-=7;
    return TextKnopf(name,links,gross?(unten?66:18):y-4,breite,gross?43:38,an);
   }
   if(Kopfknopf("Zurück",85,85))Plan(ZurueckZurReise);
   if(Kopfknopf("F1   Hilfe",182,92))hilfe=true;
   if(Kopfknopf("H   Ausblenden",315,130))versteckt=true;
   if(Kopfknopf(still?"Weiter":"Pause",396,78,still))still=!still;
   if(Kopfknopf("Zeitlupe",495,94,langsam))langsam=!langsam;
   ende=rechts;
   if(Kopfknopf(ton.stumm?"Ton aus":"Ton an",584,82,false,true))ton.stumm=!ton.stumm;
   if(Kopfknopf(strahlen?"RTX an":"RTX aus",675,82,strahlen,true))RTX();
   if(Kopfknopf("F8   Foto",777,94,false,true))Aufnehmen();
   if(held!=null&&Kopfknopf(referenz?"F6   Weiter":"F6   Vergleich",925,140,referenz,true))Referenz(!referenz);
   var rolleDaten=rollen.catalogue[rolle];
   y=134;
   if(TextKnopf("<",x-12,y-19,32))Modell(rolle-1);
   float plus=gross?114:0;
   u.Wort(rolleDaten.name,x+29,y,23,Elfen,4,0,.12f,1,150+plus);
   u.Symbol(auswahl?"hoch":"runter",x+189+plus,y,6,Gold);
   u.Grund(x+28,y+(gross?27:21),174+plus,1,Linie,.67f);
   if(u.Taste(x+25,y-21,179+plus,45)){auswahl=!auswahl;leiste=0;}
   u.Wort((rolle+1).ToString("00")+"  /  "+rollen.catalogue.Length,x+222+plus,y,12,Gold,1);
   if(TextKnopf(">",x+(gross?452:292),y-19,32))Modell(rolle+1);
   y=201;u.Rubrik("Haltung",x,y);
   y+=37;
   if(TextKnopf("<",x-11,y-19,31))Haltung(-1);
   bool modus=Array.IndexOf(arten,folge)>=0;
   string pose=modus?stilanzeige[stil]:held!=null?haltung[stellung]:Bewegung(folge);
   u.Wort(pose,x+31,y,23,Elfen,4,0,.2f,1,gross?373:196);
   if(TextKnopf(">",x+(gross?416:222),y-19,31))Haltung(1);
   y+=51;u.Rubrik("Aktionen",x,y);
   if(held!=null){
    float spalte=gross?238:149,breite=gross?233:144,zeichen=gross?33:23;
    for(int i=0;i<aktionen.Length;i++){
      float tx=x+i%2*spalte,ty=y+(gross?39:34)+i/2*(gross?40:38);
      bool aktiv=i==9?modus:folge==zielPose[i];
      bool hover=u.Bereich(tx-3,ty-17,breite,36);
      if(aktiv||hover)u.Verlauf(tx-7,ty-17,breite-8,35,Gold,.175f,0);
      u.Rahmen(tx,ty-(gross?16:11),zeichen,zeichen,Gold,hover||aktiv?1:.53f);
      u.Wort(tasten[i].ToString(),tx+(gross?16:11),ty,12,Gold,1,1);
      u.Wort(i==2?(folge=="brille"&&!aufsetzen?"Aufsetzen":held.brille?"Abnehmen":"Brille"):aktionen[i],tx+zeichen+13,ty,15,aktiv?Gold:hover?Elfen:Text,1);
      if(u.Taste(tx-3,ty-17,breite,36)&&!Gedrueckt(KeyCode.Q))Aktion(i);
    }
    y+=gross?321:309;u.Rubrik("Werkzeuge",x,y);
    string[] tests={"F2    Anprobe","F3    Stofftest","F4    Labor","I       Zubehör","U     Muskeln"};
    for(int i=0;i<tests.Length;i++){
      float tx=x+i%2*spalte,ty=y+26+i/2*(gross?45:39);
      if(u.Knopf(tests[i],tx,ty,spalte-11,gross?38:33,leiste==i+1,true,1,13)&&(i!=4||!muskelTaste))Schau(i+1);
    }
   }else{
    for(int q=0;q<gast.daten.satz.clips.Length;q++){
      var cl=gast.daten.satz.clips[q];
      if(u.Knopf(Bewegung(cl.name),x,y+34+q*48,215,40,folge==cl.name))SpielerPose(cl.name);
    }
   }
   if(gast?.kopf!=null&&u.Knopf("F4    Labor",x,y+39+gast.daten.satz.clips.Length*48,215,36,leiste==3))Schau(3);
   if(held==null)u.Rubrik(rolleDaten.home??rolleDaten.category,x,h-172);
   if(gross){
    // Name und Auswahl stehen oben, darunter bleibt Platz für die aktiv
    // belegten Werkzeuge und die Rolle. Der gleiche Name ist kein zweites Mal nötig.
    u.Wort(rolleDaten.role,x,h-99,21,Text,4,0,0,1,Min(650,w*.44f));
    float l=x-12,mitte=h-46;
    bool Reiter(string name,bool offen){
     float b=Ceil(u.Breite(name,14,1))+22;float p=l;l+=b+6;
     return TextKnopf(name,p,mitte-21,b,42,offen);
    }
    for(int i=0;i<(held==null?3:5);i++)if(Reiter(faecher[i],ansicht==i))Ausschnitt(i);
    if(held!=null&&Reiter(ansicht>4?faecher[ansicht]:"Details  +",leiste==6||ansicht>4))Schau(6);
    if(Reiter("R   Rundblick",kreisen))kreisen=!kreisen;
    u.Wort("Ziehen zum Drehen",rechts,mitte-17,13,Grau,0,2,0,1,rechts-l-8);
    u.Wort("Mausrad zum Zoomen",rechts,mitte+17,13,Grau,0,2,0,1,rechts-l-8);
   }else{
   u.Wort(rolleDaten.name.ToUpperInvariant(),x-1,h-129,46,Elfen,2,0,2.8f,1,390);
   u.Wort(rolleDaten.role,x,h-90,21,Text,4);
   y=h-48;
   for(int i=0;i<(held==null?3:5);i++){
    if(TextKnopf(faecher[i],x-12+i*83,y-18,83,36,ansicht==i))Ausschnitt(i);
   }
   if(held!=null&&TextKnopf(ansicht>4?faecher[ansicht]:"Details  +",x+405,y-18,129,36,leiste==6||ansicht>4))Schau(6);
   if(TextKnopf("R   Rundblick",w-503,y-18,133,36,kreisen))kreisen=!kreisen;
   u.Wort("Ziehen zum Drehen       ·       Mausrad zum Zoomen",w-49,y,13,Grau,0,2);
   }
   if(auswahl)Rollenwahl();
   else if((leiste>0&&held!=null)||(leiste==3&&gast?.kopf!=null))TafelRechts();
 }
 void Rollenwahl(){
    float x=365,y=105,a=Min(924,u.w-x-52);
    u.Tafel(x,y,a,704);
    u.Rubrik("Besetzung",x+31,y+34);
    if(TextKnopf("Schließen",x+a-120,y+16,100))auswahl=false;
    for(int i=0;i<rollen.catalogue.Length;i++){
     float b=(a-56)/3;
     float f=x+28+i/12*b,g=y+71+i%12*50;
     var r=rollen.catalogue[i];
     if(u.Knopf((i+1).ToString("00")+"    "+r.name,f,g,b-10,41,i==rolle,true,4,18))Modell(i);
    }
 }
 void TafelRechts(){
   float x=u.w-415,y=102,b=367;
   string[] titel={"","Anprobe","Stofftest","Labor","Zubehör","Muskulatur","Kameradetails","Spielausrüstung"};
   u.Tafel(x,y,b,702,.964f);
   u.Rubrik(titel[leiste],x+24,y+31);
   bool speicherbar=held!=null&&(leiste==2||leiste==3);
   if(speicherbar&&TextKnopf(schrankZeigen?"Zurück":"Zustand",x+170,y+10,134,39,schrankZeigen)){
      schrankZeigen=!schrankZeigen;rissKlick=vorgemerkt=false;
   }
   if(TextKnopf("×",x+b-50,y+9,38))leiste=0;
   u.Grund(x+24,y+55,b-48,1,Linie,.6f);x+=24;y+=82;b-=48;
   if(schrankZeigen&&speicherbar){SchrankTafel(x,y,b);return;}
   if(leiste==7)Garnituren(x,y,b);
   else if(leiste==6){
     for(int i=5;i<faecher.Length;i++)if(u.Knopf(faecher[i],x,y+(i-5)*54,b,45,ansicht==i))Ausschnitt(i);
   }else if(leiste==4){
     for(int i=0;i<5;i++)if(u.Knopf(helfer[i]+(held.Sichtbar(6+i)?" ablegen":" anlegen"),x,y+i*58,b,45,held.Sichtbar(i+6)))Umschalten(i+6);
     bool gerissen=held.KragenDefekt;
     if(u.Knopf(gerissen?"Kragen gerissen":held.kragen?"Halsband öffnen":"Halsband schließen",x,y+290,b,45,held.kragen,!gerissen))held.Schliesse(!held.kragen);
     u.Absatz(gerissen?"Den gerissenen Kragen mit F3 und „Neues Teststück“ ersetzen.":held.lagen[0]||held.schnitt==2?"Das Halsband trägt die oberen Enden. Beim Öffnen lösen sich die Befestigungen.":"Dieser Schnitt hat eine eigene Befestigung. Die Halskette lässt sich separat ablegen.",x,y+427,b,14,Text,0,1.43f);
     if(u.Knopf("Alle anlegen",x,y+356,b))for(int j=6;j<11;j++)if(!held.Sichtbar(j))Umschalten(j);
   }else if(leiste==1){
     u.Rubrik("Frisur",x,y);
     for(int i=0;i<3;i++)if(u.Knopf(frisuren[i],x+i*(b+6)/3,y+22,(b-12)/3,38,held.frisur==i,true,1,12))held.Frisieren(cam,i);
     u.Rubrik("Gewand",x,y+86);
     var palette=new[]{"Obsidian","Mitternacht","Elfenbein","Granat","Smaragd","Nebel","Amethyst"};
     for(int i=0;i<7;i++){
       var c=(Color32)Spielerin.Farben[i];float l=x+19+i*46;
       u.Kreis(l,y+128,17,i==held.farbe?Gold:Grau,.9f);
       u.Scheibe(l,y+128,14,(c.r<<16)+(c.g<<8)+c.b);
       if(u.Taste(l-20,y+108,40,42)){held.kombination[0]=-1;held.farbe=i;held.Anziehen();}
     }
     u.Wort(held.kombination[0]<0?palette[held.farbe]:Wissen.Buch.sets[held.kombination[0]].pieces[0],x,y+167,22,Elfen,4,0,0,1,160);
     if(u.Knopf("Ausrüstung  >",x+b-148,y+152,148,34,false,true,1,13))leiste=7;
     u.Rubrik("Stofflagen",x,y+211);
     for(int i=0;i<6;i++)if(u.Knopf(Spielerin.lagenText[i],x+i%2*(b+8)/2,y+233+i/2*49,(b-8)/2,42,held.lagen[i]))Umschalten(i);
     held.tuell=.01f*u.Regler("Tuell","Dichte des Tülls",x,y+393,b,100*held.tuell,5,100," %");
     u.Rubrik("Dessous  ·  String",x,y+442);
     if(TextKnopf("<",x-3,y+458,36))ausstattung[held.id].naht.Wechsel(held,(held.schnitt+6)%7);
     u.Wort(Futter.Namen[held.schnitt],x+b/2,y+477,22,Elfen,4,1);
     if(TextKnopf(">",x+b-33,y+458,36))ausstattung[held.id].naht.Wechsel(held,(held.schnitt+1)%7);
     if(u.Knopf("Nur Dessous",x,y+504,b*.5f-3,36,!held.lagen[0]&&!held.lagen[1])){
       for(int j=0;j<6;j++)held.lagen[j]=false;
       held.umkleide.Wechsel();boden=Sohlen();
     }
     if(u.Knopf("Rückenkette",x+b*.5f+3,y+504,b*.5f-3,36,held.ruecken,!held.lagen[1])){held.ruecken=!held.ruecken;held.Anziehen();}
     if(u.Knopf("Zubehör",x,y+551,b*.5f-3,39))leiste=4;
     if(u.Knopf("Zurücksetzen",x+b*.5f+3,y+551,b*.5f-3,39,true)){
       ausstattung[held.id].naht=new Nahtstand();held.pflege.Neu();
       held.schnitt=1;held.tuell=.285f;held.ruecken=false;
       for(int i=0;i<6;i++)held.lagen[i]=true;
       held.brille=held.id==1;held.ring=held.amulet=held.ohrringe=held.armreif=true;
       Array.Fill(held.kombination,-1);held.farbe=held.id;held.Frisieren(cam,held.id);held.Anziehen();
     }
   }else Versuchsreihe(x,y,b);
 }
 partial void Versuchsreihe(float x,float y,float b);
 void Tastenhilfe(){
   float x=u.w/2-443,y=u.h/2-301;
   u.Grund(0,0,u.w,u.h,0x030204,.64f);u.Tafel(x,y,886,602);
   u.Wort("Figurenatelier",x+41,y+48,34,Elfen,4);
   if(TextKnopf("Schließen",x+735,y+29,117))hilfe=false;
   var texte=new[]{"Bild auf / ab|Figur wechseln","F2 / F3 / F4|Anprobe, Stofftest, Labor","1 bis 6|Ausschnitt und Profil","Pfeiltasten|Haltung wechseln","H|Anzeige","S / A|Sprechen, Lachen","P / O|Brille, Ohrringe","B / E|Blick, Mimik","Z / Leertaste|Zeitlupe, Pause","Punkt|Einzelbild","N / T|Mondflut, Tango","J / X|Sprung, Faust","D / V|Gehen, Laufen","K / C / Q|Studie, Kampfstil, Zaubern","I / U|Zubehör, Muskeln","W / L|Wind, Beleuchtung","R / Pos1|Rundblick, Kamera zurück","F9|Raytracing","F6 / F8|Vergleich, Foto","H / Pos1|Anzeige, Kamera zurück","Links ziehen|Drehen","Rechts ziehen|Verschieben","Mausrad|Zoom","Esc|Zurück"};
   for(int i=0;i<texte.Length;i++){
    var s=texte[i].Split('|');float left=x+44+(i/12)*418,yy=y+101+(i%12)*40;
    u.Wort(s[0],left,yy,15,Gold,1);u.Wort(s[1],left+134,yy,15,Text);
   }
 }
 IEnumerator Bedienprobe(){
  Bereit();
  Rahmen(.016f,1440,900);yield return null;Foto("Titel",1440,900);
  ZumAtelier(1);
  foreach(int i in new[]{1,0,2,3,30}){
    if(rolle!=i)Modell(i);
    Ausschnitt(i>=3?2:0,true);
    Rahmen(.016f,1440,900);yield return null;Foto("Auswahl"+i,1440,900);
    if(i>2)continue;
    Ausschnitt(2,true);leiste=1;
    Rahmen(.016f,1440,900);yield return null;Foto("Anprobe"+i,1440,900);
    leiste=0;
  }
  Modell(1);auswahl=true;Rahmen(.016f,1440,900);yield return null;Foto("Rollen",1440,900);
  ZumTitel();Rahmen(.016f,1440,900);yield return null;
  Log("Bedienprobe OK");Application.Quit(0);
 }
}
}
