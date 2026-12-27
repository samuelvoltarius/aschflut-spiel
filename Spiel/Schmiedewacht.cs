using UnityEngine;
using System;
using System.Collections.Generic;
using System.Text;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 Schmiedewacht schmiedewacht;
 public string SchmiedeBefund=>schmiedewacht?.Befund??"Schmiedewacht: nicht aktiv";
}
// Leben in der Zuflucht: Vesper geht kleine Wege um ihren Platz am Schrein 8,
// der Schmied pendelt zeitgesteuert zwischen Feuer und Funkenamboss. Alles ist
// eine reine Funktion der Spielzeit, es läuft nur bei Fahrt.Takt-Schritten.
public sealed partial class Schmiedewacht:IDisposable {
 const float Gehtempo=1.746f,Marsch=1.25f,Anlauf=.35f,Hub=1.15f,Aufschlag=.66f,Hammermass=1.1f,Figurmass=1.215f,Schmiedmass=.838f;
 const int Schlaege=8;
 static readonly string[] Phasen={"Am Feuer","Geht zum Amboss","Wendet sich dem Amboss zu","Schmiedet","Prüft das Werkstück","Löscht ab und erholt sich","Geht zum Feuer zurück"};
 static readonly string[] AmbossNamen={"amboss","anvil"};
 static readonly string[] FeuerNamen={"schmiedeesse","feuerstelle","schmiedefeuer","kohlebecken","blasebalg","herdstelle"};
 static readonly string[] HammerNamen={"hammer"};
 static readonly string[] Fremd={"Blatt","Rinde","Krone","Nadel","Talgrund","Klippe","Gipfel","Farn","Saum","Getreide","Fahne"};
 // Stangenachse und Griffhaltung der Laterne, damit die Hand beim Hammer dieselbe Faust behält.
 static readonly Vector3 Achse=new Vector3(-.36015f,.37583f,1).normalized;
 static readonly Quaternion Fassung=Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(Achse,-Hofstaat.Punkt).normalized,-Vector3.ProjectOnPlane(Hofstaat.Punkt,Achse).normalized));
 static readonly Quaternion Lampenhand=Quaternion.Euler(-51,-39,0);
 readonly Fahrt f;readonly Gebiet g;readonly Raum welt;readonly Gestalt bau,rat;
 readonly Action<Gestalt> wetter;readonly Klang ton;readonly Lichtschrift funken;readonly Camera cam;
 readonly List<string> notizen=new List<string>();
 readonly List<Vector2> meiden=new List<Vector2>();
 // Ratgeberin
 readonly Skelett ratSk;readonly float ratSkala=1;
 readonly List<Vector2> rast=new List<Vector2>();
 Vector2 heim,ratOrt,ratRicht=Vector2.up;float ratEng;
 int ratZiel=-1,ratIdx=-1;
 float ratKurs,ratV,ratWarte,ratGang,ratAnteil;
 bool ratBereit;
 // Schmied
 Gestalt schmied;Skelett sk;Hofstaat hof;
 bool schmiedBereit,zeigt,nachgeprueft,hoeheGeschaetzt,lief;
 int handR,oberR,unterR,handL,oberL,unterL;
 Vector2 amboss,feuer,heiz,amb,ausw,schOrt,ausStelle;
 float ambossY,skala=1,kurs,schAnteil,lastZeit,zyklus,tGeh,laenge;
 float[] dauer;
 readonly List<Vector2> pfad=new List<Vector2>();
 float[] summe;
 string quelleAmboss="",quelleFeuer="";
 int zustand,lastHit=-1,aufschlaege;
 float zeitImZustand,letzterAufschlag=-1;
 Vector3 vorn=Vector3.forward,rechts=Vector3.right;
 Transform hammer;Mesh hammerNetz;Material hammerStoff;
 readonly List<GameObject> versteckt=new List<GameObject>();
 public Schmiedewacht(Fahrt f,Raum welt,Gestalt bau,Gestalt rat,Func<int,Gestalt> neu,Action<Gestalt> wetter,Klang ton,Lichtschrift funken,Camera cam){
   this.f=f;g=f.g;this.welt=welt;this.bau=bau;this.rat=rat;this.wetter=wetter;this.ton=ton;this.funken=funken;this.cam=cam;
   var hofRat=rat?.kopf?.hof;
   if(hofRat!=null){ratSk=hofRat.r;ratSkala=hofRat.figur.localScale.x;}
   else notizen.Add("Ratgeberin ohne Hofstaat-Skelett, bleibt am Platz");
   if(g.Bruch)SchmiedAufbau(neu);
   RatAufbau();
   Ablauf.Log(Befund);
 }
 static bool Hat(string s,string[] worte){
   if(string.IsNullOrEmpty(s))return false;
   foreach(var w in worte)if(s.IndexOf(w,StringComparison.OrdinalIgnoreCase)>=0)return true;
   return false;
 }
 List<Renderer> Suche(string[] worte,Vector2 um,float von,float bis){
   var liste=new List<Renderer>();
   foreach(var r in bau.ort.GetComponentsInChildren<Renderer>(true)){
     if(!r.gameObject.activeInHierarchy)continue;
     var m=r.sharedMaterial;
     if(!Hat(r.name,worte)&&!(m&&Hat(m.name,worte)))continue;
     var c=r.bounds.center;float d=Vector2.Distance(new Vector2(c.x,-c.z),um);
     if(d>=von&&d<=bis)liste.Add(r);
   }
   return liste;
 }
 static Renderer Naechster(List<Renderer> l,Vector2 um){
   Renderer best=null;float d=1e9f;
   foreach(var r in l){
     var c=r.bounds.center;float e=Vector2.Distance(new Vector2(c.x,-c.z),um);
     if(e<d){d=e;best=r;}
   }
   return best;
 }
 bool Strahl(Vector2 p,out float y){
   Physics.SyncTransforms();
   float boden=g.Hoehe(p);y=0;
   if(!Physics.Raycast(new Vector3(p.x,boden+3f,-p.y),Vector3.down,out var h,5f,1<<27,QueryTriggerInteraction.Ignore))return false;
   float hoch=h.point.y-boden;
   if(hoch<.3f||hoch>1.6f)return false;
   y=h.point.y;return true;
 }
 // ---------------------------------------------------------------- Schmied
 void SchmiedAufbau(Func<int,Gestalt> neu){
   if(g.shrines.Length<9){notizen.Add("Zu wenige Schreine für die Schmiede");return;}
   amboss=g.shrines[0].P;ambossY=g.Hoehe(amboss)+.85f;
   quelleAmboss="Schreinpunkt, Oberkante geschätzt";hoeheGeschaetzt=true;
   var treffer=Suche(AmbossNamen,amboss,0,2.4f);
   var netz=Naechster(treffer,amboss);
   if(netz!=null){
     var b=netz.bounds;
     if(b.size.y>.1f&&b.size.y<1.8f&&b.size.x<3.2f&&b.size.z<3.2f){
       amboss=new Vector2(b.center.x,-b.center.z);ambossY=b.max.y;hoeheGeschaetzt=false;
       quelleAmboss="Netz «"+netz.name+"»";
     }
   }
   if(hoeheGeschaetzt&&Strahl(amboss,out float y)){ambossY=y;hoeheGeschaetzt=false;quelleAmboss="Kollisionsstrahl am Schreinpunkt";}
   // Ein zweiter Hammer am Amboss würde neben dem in der Hand sichtbar bleiben.
   foreach(var r in Suche(HammerNamen,amboss,0,3.5f)){
     if(r.gameObject.activeSelf){r.gameObject.SetActive(false);versteckt.Add(r.gameObject);}
   }
   if(versteckt.Count>0)notizen.Add(versteckt.Count+" Hammer-Netz(e) am Amboss ausgeblendet");
   // Feuerstelle: erst ein benanntes Netz, sonst das nächste warme Licht.
   bool feuerGefunden=false;
   var esse=Naechster(Suche(FeuerNamen,amboss,1.3f,14f),amboss);
   if(esse!=null){
     var c=esse.bounds.center;feuer=new Vector2(c.x,-c.z);feuerGefunden=true;quelleFeuer="Netz «"+esse.name+"»";
   }else if(welt.satz.fires!=null){
     float nah=1e9f;
     foreach(var e in welt.satz.fires){
       if(!Ablauf.FeuerWirksam(e,bau))continue;
       var q=new Vector2(e.Ort.x,-e.Ort.z);float d=Vector2.Distance(q,amboss);
       if(d<1.4f||d>14f||d>=nah)continue;
       nah=d;feuer=q;feuerGefunden=true;quelleFeuer="Feuer bei "+q.x.ToString("F1")+" / "+q.y.ToString("F1");
     }
   }
   if(!feuerGefunden)notizen.Add("Keine Feuerstelle gefunden, Pendelpunkt frei gewählt");
   // Arbeitsplatz: hinter dem Amboss, von der Ankunft aus gesehen, ohne Schreine zu berühren.
   var weg=amboss-g.altar.P;weg=weg.sqrMagnitude>.01f?weg.normalized:Vector2.down;
   float stand=.31f*Hammermass+.36f*Figurmass*Schmiedmass;
   float beste=-1e9f;bool gefunden=false;
   for(int k=0;k<16;k++){
     var dir=Fahrt.Richtung(k*PI/8);var p=amboss+dir*stand;
     if(!g.Frei(p,.42f,true))continue;
     float wert=2*Vector2.Dot(dir,weg);bool ok=true;
     foreach(var s in g.shrines){
       if(s.id==0)continue;
       float dd=Vector2.Distance(p,s.P);
       if(dd<1.5f){ok=false;break;}
       if(dd<2.4f)wert-=2.4f-dd;
     }
     if(!ok)continue;
     if(feuerGefunden)wert-=.12f*Vector2.Distance(p,feuer);
     if(wert>beste){beste=wert;amb=p;gefunden=true;}
   }
   if(!gefunden){
     amb=g.Nahe(amboss+weg*stand,.42f,true,amboss);
     notizen.Add("Kein freier Standplatz am Amboss, nächster freier Punkt genutzt");
   }
   // Feuerplatz: Abstand zur Glut, damit niemand im Feuer steht.
   bool route=false;var weite=new List<Vector2>();
   Vector2 zumAmboss=feuerGefunden?(amb-feuer):(amb-amboss);
   zumAmboss=zumAmboss.sqrMagnitude>.01f?zumAmboss.normalized:weg;
   float[] ab={1.5f,1.8f,2.1f,1.25f,2.5f};float[] dreh={0,.7f,-.7f,1.4f,-1.4f};
   foreach(float dr in dreh){
     foreach(float a in ab){
       var dir=Rotiere(zumAmboss,dr);
       var p=(feuerGefunden?feuer:amb+Rotiere(zumAmboss,dr)*3.3f)+(feuerGefunden?dir*a:Vector2.zero);
       if(!g.Frei(p,.42f,true)||Vector2.Distance(p,amb)<2f||Nah(p,1.3f))continue;
       if(!g.suche.Finde(p,amb,f.Offen,weite))continue;
       heiz=p;route=true;break;
     }
     if(route)break;
   }
   if(!route){notizen.Add("Kein begehbarer Weg zwischen Feuer und Amboss, Schmied bleibt aus");return;}
   if(!feuerGefunden)feuer=heiz+(heiz-amb).normalized*1.4f;
   pfad.Clear();pfad.Add(heiz);
   foreach(var q in weite)if(Vector2.Distance(q,pfad[pfad.Count-1])>.05f)pfad.Add(q);
   if(Vector2.Distance(pfad[pfad.Count-1],amb)>.05f)pfad.Add(amb);else pfad[pfad.Count-1]=amb;
   summe=new float[pfad.Count];
   for(int i=1;i<pfad.Count;i++)summe[i]=summe[i-1]+Vector2.Distance(pfad[i],pfad[i-1]);
   laenge=Max(.01f,summe[pfad.Count-1]);
   tGeh=laenge/Marsch+Anlauf;
   dauer=new[]{5f,tGeh,.9f,Schlaege*Hub,3.4f,4.6f,tGeh};
   foreach(float d in dauer)zyklus+=d;
   linksZeit=Planzeiten(linksPlan);rechtsZeit=Planzeiten(rechtsPlan);
   meiden.Add(amb);meiden.Add(heiz);
   foreach(var q in pfad)meiden.Add(q);
   // Körper: eine zweite Hofstaat-Figur, Laterne und Strahlenträger bleiben ihr genommen.
   schmied=neu(3);hof=schmied.kopf?.hof;
   if(hof==null){
     notizen.Add("Gestalt ohne Hofstaat, Schmied bleibt aus");
     schmied.Zeige(false);schmied.Dispose();schmied=null;return;
   }
   // Die Vorlage ist die hohe Dochtwache (1,215). Die Schmiedin hat das Maß der übrigen Dorfleute (Dorfpersonen: 1,018).
   hof.figur.localScale*=Schmiedmass;
   sk=hof.r;skala=hof.figur.localScale.x;
   var nr=sk.mass.nr;
   if(!nr.TryGetValue("hand_r",out handR)||!nr.TryGetValue("upperarm_r",out oberR)||!nr.TryGetValue("lowerarm_r",out unterR)||
      !nr.TryGetValue("hand_l",out handL)||!nr.TryGetValue("upperarm_l",out oberL)||!nr.TryGetValue("lowerarm_l",out unterL)){
     notizen.Add("Armknochen fehlen im Skelett, Schmied bleibt aus");
     schmied.Zeige(false);schmied.Dispose();schmied=null;return;
   }
   HammerBauen();KuebelBauen();
   WerkhaltungAnlegen();ZangeAnlegen();
   schmied.Zeige(false);
   f.SchmiedArbeitsortFestlegen(heiz);schOrt=f.Schmied!=null?f.Schmied.Ort:heiz;
   schmiedBereit=true;
 }
 static Vector2 Rotiere(Vector2 v,float w){
   float s=Sin(w),c=Cos(w);return new Vector2(v.x*c-v.y*s,v.x*s+v.y*c);
 }
 bool Nah(Vector2 p,float r){
   foreach(var s in g.shrines)if(s.id!=0&&Vector2.Distance(p,s.P)<r)return true;
   return false;
 }
 void HammerBauen(){
   Material vorlage=null;float rang=-1;
   foreach(var m in welt.stoff){
     if(!m||Hat(m.name,Fremd)||!m.HasProperty("_Param")||!m.HasProperty("_Dye")||m.GetVector("_Dye").w<.99f)continue;
     float r=m.GetVector("_Param").x;
     if(Hat(m.name,new[]{"eisen","stahl","metall","amboss","schmied","iron","steel"}))r+=10;
     if(m.HasProperty("_MainTex")&&!m.GetTexture("_MainTex"))r+=2;
     if(r>rang){rang=r;vorlage=m;}
   }
   if(vorlage)hammerStoff=new Material(vorlage){name="Schmiedehammer"};
   else{
     hammerStoff=new Material(Daten.Effekt("Kammer")){name="Schmiedehammer"};
     hammerStoff.SetVector("_Dye",new Vector4(1,1,1,1));hammerStoff.SetVector("_Param",new Vector4(.6f,.5f,0,0));
     notizen.Add("Keine Weltvorlage für den Hammerstoff, Kammer-Standard");
   }
   hammerNetz=HammerNetz(Hammermass,.01077f*skala);
   var o=Daten.Gruppe("Schmiedehammer",schmied.ort);o.layer=28;
   o.AddComponent<MeshFilter>().sharedMesh=hammerNetz;
   var mr=o.AddComponent<MeshRenderer>();mr.sharedMaterial=hammerStoff;
   mr.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;mr.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
   mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
   hammer=o.transform;
 }
 // Ursprung im Griff, +Y zeigt zum Kopf, +Z ist die Schlagfläche.
 static Mesh HammerNetz(float s,float griffradius){
   var v=new List<Vector3>();var n=new List<Vector3>();var c=new List<Color32>();var ix=new List<int>();
   void Tri(Vector3 a,Vector3 b,Vector3 d,Vector3 nn,Color32 col){
     if(Vector3.Dot(Vector3.Cross(b-a,d-a),nn)<0){var t=b;b=d;d=t;}
     int i=v.Count;v.Add(a);v.Add(b);v.Add(d);
     for(int k=0;k<3;k++){n.Add(nn);c.Add(col);}
     ix.Add(i);ix.Add(i+1);ix.Add(i+2);
   }
   void Quad(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Vector3 nn,Color32 col){Tri(a,b,d,nn,col);Tri(a,d,e,nn,col);}
   void Flaeche(Vector3 mitte,Vector3 u,Vector3 w,Vector3 nn,Color32 col)=>Quad(mitte-u-w,mitte+u-w,mitte+u+w,mitte-u+w,nn,col);
   void Block(Vector3 m,Vector3 h,Color32 col){
     var X=new Vector3(h.x,0,0);var Y=new Vector3(0,h.y,0);var Z=new Vector3(0,0,h.z);
     Flaeche(m+X,Y,Z,Vector3.right,col);Flaeche(m-X,Y,Z,Vector3.left,col);
     Flaeche(m+Y,X,Z,Vector3.up,col);Flaeche(m-Y,X,Z,Vector3.down,col);
     Flaeche(m+Z,X,Y,Vector3.forward,col);Flaeche(m-Z,X,Y,Vector3.back,col);
   }
   void Stiel(float y0,float y1,float r,int seiten,Color32 col){
     for(int i=0;i<seiten;i++){
       float a0=2*PI*i/seiten,a1=2*PI*(i+1)/seiten;
       var p0=new Vector3(Cos(a0)*r,0,Sin(a0)*r);var p1=new Vector3(Cos(a1)*r,0,Sin(a1)*r);
       var nn=(p0+p1).normalized;
       Quad(p0+Vector3.up*y0,p1+Vector3.up*y0,p1+Vector3.up*y1,p0+Vector3.up*y1,nn,col);
       Tri(new Vector3(0,y1,0),p0+Vector3.up*y1,p1+Vector3.up*y1,Vector3.up,col);
       Tri(new Vector3(0,y0,0),p0+Vector3.up*y0,p1+Vector3.up*y0,Vector3.down,col);
     }
   }
   var holz=new Color32(118,82,52,255);var eisen=new Color32(54,56,62,255);var blank=new Color32(104,106,112,255);
   Stiel(-.07f*s,.50f*s,griffradius,16,holz);
   Block(new Vector3(0,Stielmass*s,0),new Vector3(.032f,.036f,.085f)*s,eisen);
   Block(new Vector3(0,Stielmass*s,Bahnmitte*s),new Vector3(.036f,.04f,Bahndicke)*s,blank);
   var netz=new Mesh{name="Schmiedehammer"};
   netz.SetVertices(v);netz.SetNormals(n);netz.SetColors(c);
   netz.SetUVs(0,new List<Vector2>(new Vector2[v.Count]));
   netz.SetTriangles(ix,0);netz.RecalculateBounds();
   return netz;
 }
 // Zeitplan: Index, Sekunden im Abschnitt.
 void Zeitplan(float phase,out int z,out float u){
   u=phase;
   for(z=0;z<dauer.Length-1;z++){
     if(u<dauer[z])return;
     u-=dauer[z];
   }
 }
 float Weg(float tau){
   if(tau<=0)return 0;
   if(tau>=tGeh)return laenge;
   if(tau<Anlauf)return .5f*Marsch*tau*tau/Anlauf;
   if(tau>tGeh-Anlauf){float r=tGeh-tau;return laenge-.5f*Marsch*r*r/Anlauf;}
   return .5f*Marsch*Anlauf+Marsch*(tau-Anlauf);
 }
 float Geschw(float tau){
   if(tau<=0||tau>=tGeh)return 0;
   if(tau<Anlauf)return Marsch*tau/Anlauf;
   if(tau>tGeh-Anlauf)return Marsch*(tGeh-tau)/Anlauf;
   return Marsch;
 }
 Vector2 Auf(float s,out Vector2 richtung){
   s=Clamp(s,0,laenge);int i=1;
   while(i<pfad.Count-1&&summe[i]<s)i++;
   float a=summe[i-1],b=summe[i];
   richtung=(pfad[i]-pfad[i-1]).normalized;
   return Vector2.Lerp(pfad[i-1],pfad[i],b>a?(s-a)/(b-a):0);
 }
 static float Kurve(float k){
   if(k<.46f)return Lerp(.22f,1,SmoothStep(0,1,k/.46f));
   if(k<.54f)return 1;
   // Die Platte bleibt über den Takt des Aufschlags und das folgende
   // 30-Hz-Bild flach auf der Bahn, auch bei ungünstiger Taktlage.
   if(k<Aufschlag){float x=(k-.54f)/(Aufschlag-.54f);return 1-x*x*(2-x);}
   const float loesen=Aufschlag+.036f;
   if(k<loesen)return 0;
   if(k<.82f){float x=(k-loesen)/(.82f-loesen);return .26f*(1-(1-x)*(1-x));}
   return Lerp(.26f,.22f,SmoothStep(0,1,(k-.82f)/.18f));
 }
 void Gewichte(int z,float u,out float wA,out float wP){
   wA=wP=0;
   if(z==2)wA=SmoothStep(0,1,u/dauer[2]);
   else if(z==3)wA=1;
   else if(z==4){
     float a=SmoothStep(0,1,u/.5f);
     wA=1-a;wP=a*(1-SmoothStep(0,1,(u-(dauer[4]-.6f))/.6f));
   }
 }
 static Vector3 Haft(Vector3 vorn,Vector3 rechts,float nick,float gier)=>
   vorn*(Cos(nick)*Cos(gier))+Vector3.up*Sin(nick)-rechts*(Cos(nick)*Sin(gier));
 // Ausweichen relativ zur Spielerin und zum Schmied: seitlich zur Blickrichtung, frei, erreichbar ohne Wandquerung, mit genug Abstand zu den Beinen.
 bool AusweichOk(Vector2 basis,Vector2 d)=>
   Vector2.Distance(basis+d,f.p.ort)>=.95f&&g.Frei(basis+d,.35f,true)&&g.Direkt(basis,basis+d,.35f,true);
 Vector2 Ausweichstelle(Vector2 basis,Vector2 vorw){
   // Gewählte Stelle behalten, solange sie gültig ist: kein Hin- und Herspringen.
   if(ausStelle.sqrMagnitude>.01f&&AusweichOk(basis,ausStelle))return ausStelle;
   var seitlich=new Vector2(vorw.y,-vorw.x);
   float[] winkel={90f,-90f,45f,-45f,135f,-135f,180f,0f};
   foreach(float r in new[]{1.1f,1.5f,2f}){
     foreach(float w in winkel){
       float a=w*Deg2Rad;
       var d=(seitlich*Sin(a)+vorw*Cos(a))*r;
       if(AusweichOk(basis,d)){ausStelle=d;return d;}
     }
   }
   ausStelle=Vector2.zero;
   return Vector2.zero;
 }
 Vector3 Lokal(Vector3 welt)=>hof.figur.InverseTransformPoint(welt)-Vector3.up*sk.hoehe;
 public void Schmied(float t,float dt){
   RatArbeit(f.k.zeit,dt);
   if(!schmiedBereit)return;
   var person=f.Schmied;bool gefuehrt=person!=null&&f.DorfFuehrt(SchmiedPerson.Id);bool unterwegs=gefuehrt||person!=null&&person.status>=1&&person.status<=3;
   if(Vector2.Distance(f.p.ort,unterwegs?person.Ort:amboss)>70f){if(zeigt){schmied.Zeige(false);zeigt=false;}return;}
   bool erst=!zeigt||dt>.4f;
   if(!zeigt){schmied.Zeige(true);zeigt=true;}
   if(!nachgeprueft&&t>1.5f){
     nachgeprueft=true;
     if(hoeheGeschaetzt&&Strahl(amboss,out float y)){ambossY=y;hoeheGeschaetzt=false;quelleAmboss="Kollisionsstrahl (nachgeprüft)";BahnWaehlen();}
     else if(!bahnFrei)BahnWaehlen();
   }
   if(unterwegs){
     schOrt=person.Ort;var bewegung=person.status==1||person.status==3;var richt=person.weg!=null&&person.wegIndex<person.weg.Count?person.weg[person.wegIndex]-schOrt:Vector2.zero;
     if(gefuehrt)bewegung=f.DorfGeht(SchmiedPerson.Id,out richt);
     if(richt.sqrMagnitude>.0001f)kurs=Fahrt.Winkel(richt);schmied.ort.SetPositionAndRotation(g.Szene(schOrt),Quaternion.Euler(0,-kurs*Rad2Deg,0));
     WerkhaltungPause();ZangeWeglegen();lief=true;if(hammer)hammer.gameObject.SetActive(false);schAnteil=bewegung?1:0;sk.gang="gehen";sk.laufAnteil=schAnteil;sk.laufZeit+=dt;wetter(schmied);schmied.Spiele(gefuehrt?f.DorfPose(SchmiedPerson.Id):bewegung?"move":"idle",t,erst?1:dt);if(!bewegung&&f.SiedlungsLiegepose(SchmiedPerson.Id,out var liegeOrt,out var liegeDrehung))schmied.ort.SetPositionAndRotation(liegeOrt,liegeDrehung);return;
   }
   if(hammer&&!hammer.gameObject.activeSelf)hammer.gameObject.SetActive(true);
   // Erneutes Beitreten nach dem Heimweg: Kurs, Ausweichen und Armhaltung frisch am Feuerplatz beginnen, kein Sprung aus der Gehpose.
   if(lief){lief=false;erst=true;ausStelle=Vector2.zero;zustand=-1;}
   bool halt=WerkHalt&&Ruhepunkt;schHalt=halt;float tw=person==null?Arbeitszeit(t,dt,erst):person.arbeitszeit;
   if(person!=null&&!halt&&dt>0&&dt<=.4f)tw+=dt;
   float zyk=Floor(tw/zyklus);
   Zeitplan(Repeat(tw,zyklus),out int z,out float u);
   Vector2 basis,tang=Vector2.zero;float gang,ziel,tempo=0;
   switch(z){
     case 0:basis=heiz;gang=0;ziel=Fahrt.Winkel(feuer-heiz);break;
     case 1:{float s=Weg(u);basis=Auf(s,out tang);tempo=Geschw(u);gang=s;ziel=Fahrt.Winkel(tang);break;}
     case 6:{float s=Weg(u);basis=Auf(laenge-s,out tang);tang=-tang;tempo=Geschw(u);gang=laenge+s;ziel=Fahrt.Winkel(tang);break;}
     default:basis=amb;gang=laenge;ziel=Fahrt.Winkel(amboss-amb);break;
   }
   gang+=zyk*2*laenge;
   tempo=HaltTempo(tempo);
   if(z!=zustand){zustand=z;lastHit=-1;}
   zeitImZustand=u;
   // Spielerin nicht überlappen: der Schmied weicht sichtbar aus, wenn jemand auf seinem Platz steht.
   var ab=basis-f.p.ort;float l=ab.magnitude;Vector2 weiche=Vector2.zero;
   if(l<1f){
     weiche=Ausweichstelle(basis,tang.sqrMagnitude>.01f?tang.normalized:Fahrt.Richtung(ziel));
   }else ausStelle=Vector2.zero;
   // Wartend wendet er sich der Spielerin zu, statt ins Leere zu starren.
   if(schHalt&&tempo<=.05f&&Vector2.Distance(f.p.ort,basis)<4f&&Vector2.Distance(f.p.ort,basis)>.3f)ziel=Fahrt.Winkel(f.p.ort-basis);
   if(erst){kurs=ziel;ausw=Vector2.zero;}
   else{
     ausw=Vector2.Lerp(ausw,weiche,1-Exp(-dt*8));
     // Mit der langen Zange in der Hand schon beim Abbremsen zur Esse
     // einschwenken. Die Füße bleiben auf der vorhandenen Strecke.
     if(z==6&&!schHalt&&u>tGeh-.50f){
       float blick=Fahrt.Winkel(feuer-heiz);
       ziel+=Fahrt.Abstand(ziel,blick)*SmoothStep(0,1,(u-tGeh+.50f)/.50f);
     }
     float wende=Fahrt.Abstand(kurs,ziel)*(1-Exp(-dt*(tempo>.05f?10:5)));
     if(z==6||z==0){
       // Aus der Kübelhaltung sanft andrehen. Am Feuer die begonnene
       // Wendung ohne erneutes Anfahren abschließen.
       float anlauf=z==6&&!schHalt?SmoothStep(0,1,u/.12f):1;
       float schritt=160f*Deg2Rad*Max(0,dt)*anlauf;
       wende=Clamp(wende,-schritt,schritt);
     }
     kurs=Fahrt.Abstand(0,kurs+wende);
   }
   schOrt=basis+ausw;
   if(person!=null)f.SchmiedArbeitsstand(schOrt,tw);
   var ort=g.Szene(schOrt);
   schmied.ort.SetPositionAndRotation(ort,Quaternion.Euler(0,-kurs*Rad2Deg,0));
   vorn=new Vector3(Sin(kurs),0,-Cos(kurs));rechts=new Vector3(-Cos(kurs),0,-Sin(kurs));
   schAnteil=Lerp(schAnteil,Clamp01(tempo/(.45f*Marsch)),erst?1:1-Exp(-dt*12));
   sk.gang="gehen";sk.laufAnteil=schAnteil;sk.laufZeit=gang/(Gehtempo*skala);
   wetter(schmied);
   werkFuss=ort;werkAktiv=true;erstesWerkbild=erst;
   schmied.Spiele(tempo>.05f?"move":"idle",t,erst?1:dt);
   schnitt?.Tick(dt,z==3&&!schHalt?1f:0f,schAnteil);
   if(z==5&&!erst&&!dampfGemacht&&kuehlTiefe>.8f&&Eingetaucht()){dampfGemacht=true;Dampf(t);}
   if(z==3&&!erst){
     int k=FloorToInt((u-Aufschlag*Hub)/Hub);
     if(k>lastHit){
       lastHit=k;
       if(u-(Aufschlag*Hub+k*Hub)<.35f&&ausw.sqrMagnitude<.25f)Funken(t);
     }
   }
 }
 void Arme(int z,float u,Vector3 fuss){
   float s=skala;
   Gewichte(z,u,out float wA,out float wP);
   if(!bahnFrei)wA=wP=0;
   float wC=1-wA-wP;
   var U=Vector3.up;
   var pa=new Vector3(amboss.x,ambossY,-amboss.y);
   float pendel=Sin(2*PI*sk.laufZeit/Max(.2f,sk.Clip("gehen").duration))*schAnteil;
   // Tragen: Hammer locker an der Seite, Kopf nach vorn unten.
   var gC=fuss+rechts*(.27f*s)+U*(.83f*s)+vorn*(.06f*s+.11f*s*pendel);
   var hC=(vorn*(.75f+.2f*pendel)-U*.5f+rechts*.1f).normalized;
   // Prüfen: Hammer vor der Brust, Kopf nach oben.
   var gP=fuss+rechts*(.14f*s)+U*(1.14f*s)+vorn*(.36f*s);
   var hP=(vorn*.35f+U*.9f-rechts*.25f).normalized;
   // Arbeit: Hammer fällt auf die Ambossmitte, Schlagfläche nach unten.
   float w=Kurve(z==3?Repeat(u,Hub)/Hub:0);
   // Überspringt ein grober Bildschritt den kurzen Kontakt, zeigen wir den
   // Aufschlag am ersten folgenden Takt. Keine neue Uhr oder verkürzte Hubzeit.
   if(z==3&&!erstesWerkbild){
    int i=FloorToInt((u-Aufschlag*Hub)/Hub);
    if(i>lastHit&&u-(Aufschlag+i)*Hub<.125f)w=0;
   }
   float nick=65f*w*Deg2Rad,gier=Lerp(schlagGier,6f,w)*Deg2Rad;
   var h0=Haft(vorn,rechts,0,schlagGier*Deg2Rad);
   pa+=arbeitsVersatz;
   float wK=Abkuehlen(z,u,out var kuehl);
   float wF=Feuerarbeit(z,u,fuss,s,out var feuerHand);
   var griffVersatz=U*((Bahnmitte+Bahndicke)*Hammermass)-h0*(Stielmass*Hammermass);
   var soll=pa+U*bahnHoehe;
   float beuge=AmEisen(z,u,wA);
   if(beuge>0)Arbeitshaltung(beuge,w,soll+griffVersatz,h0);
   else Feuerbeuge(wF,wK);
   var flaeche=Zangenarbeit(z,u,fuss,pa,wA,wF,feuerHand,wK,kuehl);
   var griffUnten=(z==3?flaeche:soll)+griffVersatz;
   // Den hochgeführten Hammer rechts neben dem Kopf halten.
   var gA=griffUnten+(U*.36f+rechts*.183f+vorn*.022f)*(w*s);
   var hA=Haft(vorn,rechts,nick,gier);
   var grip=gC*wC+gP*wP+gA*wA;
   var haft=(hC*wC+hP*wP+hA*wA).normalized;
   var hl=hof.figur.InverseTransformDirection(haft).normalized;
   var handDreh=Hammerhand(hl);
   Griffplan(rechtsPlan,rechtsZeit,z,u,out float rolle,out float lage);
   handDreh=Quaternion.AngleAxis(rolle,handDreh*Achse)*handDreh;
   var gelenk=Lokal(grip)-handDreh*Hofstaat.Punkt;
   sk.Kette(oberR,unterR,handR,gelenk,sk.stelle[oberR]+Ellbogen(1,lage),1);
   sk.DreheUm(handR,handDreh*Quaternion.Inverse(sk.drehung[handR]));
   // Hofstaat übernimmt die fertige Pose für Körper, Kopf und Kleidung.
   var pin=sk.stelle[handR]+sk.drehung[handR]*Hofstaat.Punkt+U*sk.hoehe;
   var bar=sk.drehung[handR]*Achse;
   var hw=hof.figur.TransformDirection(Vector3.Dot(bar,hl)>=0?bar:-bar).normalized;
   var seite=Vector3.Cross(rechts,hw);
   if(seite.sqrMagnitude<.01f)seite=vorn;
   hammer.SetPositionAndRotation(hof.figur.TransformPoint(pin),Quaternion.LookRotation(seite.normalized,hw));
 }
 void Funken(float t){
   if(!Schlagstelle(out var p))return;
   aufschlaege++;letzterAufschlag=t;
   float flug=(aufschlaege%3)-1;
   funken.Neu("uebung",p,0xff942b,.047f,.086f,p+Vector3.up*.048f+rechts*(.051f*flug)+vorn*.036f);
   var dv=p-cam.transform.position;
   float pan=Clamp(Vector3.Dot(cam.transform.right,dv.normalized)*.8f,-.8f,.8f);
   float fern=Vector2.Distance(f.p.ort,amboss);
   ton.Bruch("Amboss",Clamp01(1.1f/(1+.09f*fern)),1+.05f*Sin(aufschlaege*2.1f),pan);
 }
 // ------------------------------------------------------------ Ratgeberin
 void RatAufbau(){
   heim=g.shrines[8].P;ratOrt=heim;ratKurs=f.geselle.winkel;
   if(ratSk==null)return;
   for(int k=0;k<8&&rast.Count<3;k++){
     var p=heim+Fahrt.Richtung(k*PI/4+PI/8)*1.15f;
     if(!g.Frei(p,.42f,true)||!g.Direkt(heim,p,.4f,true)||Nah(p,1.1f)||Vector2.Distance(p,g.shrines[0].P)<1.2f)continue;
     bool frei=true;
     foreach(var q in meiden)if(Vector2.Distance(p,q)<1.6f){frei=false;break;}
     foreach(var q in rast)if(Vector2.Distance(p,q)<1.5f){frei=false;break;}
     if(frei)rast.Add(p);
   }
   if(rast.Count==0)notizen.Add("Kein freier Rastpunkt um Vesper, sie bleibt am Schrein");
 }
 bool Gespraech(Fahrt.Gastspiel r,float t){
   if(f.k.gefahr>0||f.p.hp<=0||Regen>.35f)return true;
   if(!string.IsNullOrEmpty(r.text)||r.art=="point"||r.art=="warn"||r.art=="care")return true;
   if((r.art=="greet"||r.art=="remember"||r.art=="thank"||r.art=="reward")&&t-r.start<4.2f)return true;
   return Vector2.Distance(f.p.ort,heim)<3.4f;
 }
 // Nach einer Szene beginnt ihr Rundgang wieder am Heimplatz, sonst springt sie beim Übergang ins Spiel.
 public Transform SchmiedOrt=>schmied?.ort;
 public void RatgeberinHeim()=>ratBereit=false;
 public void Ratgeberin(float t,float dt,ref Vector3 at,ref Quaternion rot,ref string art,ref float zeit){
   if(ratSk==null)return;
   var r=f.geselle;
   if(!ratBereit||dt>.5f){ratBereit=true;ratOrt=heim;ratKurs=r.winkel;ratZiel=-1;ratWarte=t+3;ratV=0;}
   bool halt=Gespraech(r,t);
   if(halt){ratZiel=-1;ratWarte=Max(ratWarte,t+5);}
   else if(ratZiel<0&&t>=ratWarte&&rast.Count>0&&(ratOrt-heim).sqrMagnitude<=.0004f){
      ratIdx=(ratIdx+1)%rast.Count;ratZiel=ratIdx;
   }
   var z=ratZiel<0?heim:rast[ratZiel];
   var d=z-ratOrt;float rest=d.magnitude;
   bool los=rest>.02f&&(halt||t>=ratWarte);
   // Steht der Schmied vor ihr, bleibt sie stehen und kehrt nach kurzer Zeit um, statt durch ihn zu gehen.
   if(los&&!halt&&schmiedBereit&&(schOrt-ratOrt).sqrMagnitude<.5f&&Vector2.Dot(schOrt-ratOrt,d)>0){los=false;ratEng+=dt;if(ratEng>2.5f&&ratZiel>=0){ratZiel=-1;ratEng=0;}}else ratEng=0;
   ratV=MoveTowards(ratV,los?(halt?1.1f:.85f):0,(los?2.2f:4f)*dt);
   float schritt=0;
   if(los&&ratV>.01f){
     ratRicht=d/rest;schritt=Min(rest,ratV*dt);ratOrt+=ratRicht*schritt;
     if(rest-schritt<=.02f){
       ratOrt=z;ratV=0;
       if(!halt&&rast.Count>0){
         if(ratZiel>=0)ratZiel=-1;
         else{ratIdx=(ratIdx+1)%rast.Count;ratZiel=ratIdx;}
       }
       ratWarte=t+(ratZiel<0?2.5f:4.6f+1.3f*ratIdx);
     }
   }
   bool geht=ratV>.05f;
   float blick=geht?Fahrt.Winkel(ratRicht):ratBlick.HasValue?ratBlick.Value:(ratOrt-heim).sqrMagnitude>.25f?Fahrt.Winkel(ratOrt-heim):r.winkel;
   ratKurs=Fahrt.Abstand(0,ratKurs+Fahrt.Abstand(ratKurs,blick)*(1-Exp(-dt*(geht?9:4.5f))));
   ratGang+=schritt/(Gehtempo*ratSkala);
   ratAnteil=Lerp(ratAnteil,geht?1:0,1-Exp(-dt*9));
   ratSk.gang="gehen";ratSk.laufAnteil=ratAnteil;ratSk.laufZeit=ratGang;
   at=g.Szene(ratOrt);rot=Quaternion.Euler(0,-ratKurs*Rad2Deg,0);
   if(geht){art="move";zeit=f.k.Bild;}
   else if(r.art=="listen"||(r.art=="greet"||r.art=="remember"||r.art=="thank"||r.art=="reward")&&t-r.start>4.2f&&string.IsNullOrEmpty(r.text))art="idle";
 }
 // ------------------------------------------------------------ Zugänge (nur lesend)
 public Gestalt RatGestalt=>rat;
 public Transform RatFigur=>rat?.ort;
 public bool RatBereit=>ratSk!=null;
 public bool RatGeht=>ratSk!=null&&ratV>.05f;
 public Vector2 RatWelt=>ratOrt;
 public Vector2 RatHeim=>heim;
 public int RatRastpunkte=>rast.Count;
 public Gestalt SchmiedGestalt=>schmied;
 public Transform SchmiedFigur=>schmied?.ort;
 public Transform HammerFigur=>hammer;
 public bool SchmiedAktiv=>schmiedBereit;
 public bool SchmiedSichtbar=>schmiedBereit&&zeigt;
 public bool SchmiedGeht=>schmiedBereit&&schAnteil>.05f;
 public Vector2 SchmiedWelt=>schOrt;
 public Vector2 AmbossWelt=>amboss;
 public int Hammerschlaege=>aufschlaege;
 public float FeuerHandGewicht=>feuerGewicht;
 public int Feuergaenge=>feuergaenge;
 public int SchmiedZustand=>schmiedBereit?zustand:-1;
 public string SchmiedPhase=>!schmiedBereit||zustand<0||zustand>=Phasen.Length?"aus":Phasen[zustand];
 // ------------------------------------------------------------ Diagnose
 public string Befund{get{
   var sb=new StringBuilder("Schmiedewacht · Diagnose (nur lesend)\n");
   sb.Append("Ratgeberin: ").Append(ratSk==null?"aus":(ratV>.05f?"geht":"steht")+" bei "+ratOrt.x.ToString("F2")+" / "+ratOrt.y.ToString("F2")+", "+rast.Count+" Rastpunkte, Abstand zum Schrein "+Vector2.Distance(ratOrt,heim).ToString("F2")+" m").Append('\n');
   if(schmiedBereit){
     sb.Append("Schmied: ").Append(zeigt?"sichtbar":"ausgeblendet").Append(" · Abschnitt «").Append(Phasen[zustand]).Append("» ").Append(zeitImZustand.ToString("F1")).Append(" s von ").Append(dauer[zustand].ToString("F1")).Append(" s, Zyklus ").Append(zyklus.ToString("F1")).Append(" s\n");
     sb.Append("Amboss: ").Append(amboss.x.ToString("F2")).Append(" / ").Append(amboss.y.ToString("F2")).Append(", Oberkante ").Append(ambossY.ToString("F2")).Append(" m (").Append(quelleAmboss).Append(")\n");
     sb.Append("Feuer: ").Append(feuer.x.ToString("F2")).Append(" / ").Append(feuer.y.ToString("F2")).Append(" (").Append(quelleFeuer==""?"frei gewählt":quelleFeuer).Append("), Feuerplatz ").Append(heiz.x.ToString("F2")).Append(" / ").Append(heiz.y.ToString("F2")).Append(", Standplatz ").Append(amb.x.ToString("F2")).Append(" / ").Append(amb.y.ToString("F2")).Append(", Weg ").Append(laenge.ToString("F1")).Append(" m über ").Append(pfad.Count).Append(" Punkte\n");
     sb.Append("Schläge: ").Append(aufschlaege).Append(", letzter bei ").Append(letzterAufschlag.ToString("F1")).Append(" s, Ausweichen ").Append(ausw.magnitude.ToString("F2")).Append(" m\n");
   }else sb.Append("Schmied: aus\n");
   sb.Append(WerkBefund);
   foreach(var n in notizen)sb.Append("Hinweis: ").Append(n).Append('\n');
   return sb.ToString();
 }}
 public void Dispose(){
   ZangeAblegen();WerkhaltungAblegen();
   WerkAufraeumen();
   foreach(var o in versteckt)if(o)o.SetActive(true);
   versteckt.Clear();
   schmiedBereit=false;
   if(hammer)Daten.Entferne(hammer.gameObject);
   Daten.Entferne(hammerNetz);Daten.Entferne(hammerStoff);
   if(schmied!=null){schmied.Zeige(false);schmied.Dispose();schmied=null;}
   if(ratSk!=null)ratSk.laufAnteil=0;
 }
}
}
