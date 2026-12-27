using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 bool Schulter=>fahrt!=null&&!fahrt.probe&&!fahrt.s.uebersicht;
 int sperrziel;
 bool mausGefasst;
 float schwenk,keineSicht,abstandZiel;
 float empfindlich=1;
 float seiteKamera=1;
 float blickMisch=1,blickFov;
 Vector3 blickOrt;
 Quaternion blickDrehung=Quaternion.identity;
 Vector2 kamerastufe;
 bool yUmkehren;
 void FangMaus(bool an){
    if(Test)return;
    an&=Application.isFocused;
    var ziel=an?CursorLockMode.Locked:CursorLockMode.None;
    if(mausGefasst==an&&Cursor.lockState==ziel)return;
    mausGefasst=an;Cursor.lockState=ziel;Cursor.visible=!an;
    kampfKlick=false;mausPause=an;
 }
 bool mausPause;
 // Probe shots and input use the same coordinates. Heading 0 faces the north of the map.
 static Vector2 Relativ(float x,float y,float a)=>new Vector2(Cos(a)*x+Sin(a)*y,-Sin(a)*x+Cos(a)*y);
 void Wechselblick(){
    var f=fahrt;
    if(f==null||f.probe)return;
    Vector3 altOrt=cam.transform.position;Quaternion altDrehung=cam.transform.rotation;float altFov=cam.fieldOfView;
    f.s.uebersicht=!f.s.uebersicht;f.geaendert=true;f.Stopp();kampfKlick=false;markiert=0;
    StartKamera();Szenenblick(0,true);
    blickOrt=altOrt;blickDrehung=altDrehung;blickFov=altFov;blickMisch=standbild||bewegungAus?1:0;
    if(blickMisch<1)cam.transform.SetPositionAndRotation(altOrt,altDrehung);if(blickMisch<1)cam.fieldOfView=altFov;
    Melde(Schulter?"Schulterblick   ·   Mausrad für Abstand":"Übersicht   ·   V für Schulterblick");
 }
 void BlickUebergang(float dt,bool direkt){
    if(blickMisch>=1)return;
    if(direkt){blickMisch=1;return;}
    blickMisch=Min(1,blickMisch+Max(0,dt)*5.2f);
    float s=SmoothStep(0,1,blickMisch);
    cam.transform.SetPositionAndRotation(Vector3.Lerp(blickOrt,cam.transform.position,s),
       Quaternion.Slerp(blickDrehung,cam.transform.rotation,s));
    cam.fieldOfView=Lerp(blickFov,cam.fieldOfView,s);
 }
 // Only world solids on layer 27 can pull the camera forward. The surface of
 // the pass is already available in a continuous height field at 25 cm pitch.
 float FreieLaenge(Vector3 von,Vector3 diff){
    float len=diff.magnitude;
    if(len<.001f)return 0;
    var dir=diff/len;
    const float r=.185f;
    if(Physics.SphereCast(von,r,dir,out var hit,len,1<<27,QueryTriggerInteraction.Ignore))
       len=Max(.14f,hit.distance-.072f);
    var g=fahrt.g;
    if(g.karst!=null)len=g.karst.KameraLaenge(von,dir,len);
    for(float a=.12f;a<len+.1499f;a+=.15f){
       float d=Min(a,len);var p=von+dir*d;
       if(p.y<g.HoeheSpieler(new Vector2(p.x,-p.z))+r+.088f){
          len=Max(.14f,d-.16f);break;
       }
       if(a>=len)break;
    }
    return len;
 }
 Wache Suchziel(bool binden){
    var f=fahrt;
    Wache beste=null;
    var vor=Relativ(0,-1,spielWinkel);
    float wert=100;
    // Favor the target under the reticle, retaining close threats below it.
    foreach(var m in f.k.gegner){
       if(m.hp<=0)continue;
       var q=m.ort-f.p.ort;float d=q.magnitude;
       if(d>(binden?24:15)+m.r||d<.01f)continue;
       float dot=Vector2.Dot(vor,q)/d;
       if(dot<(binden?.16f:d<2.8f?.27f:.65f))continue;
       var t=cam.WorldToViewportPoint(f.g.Szene(m.ort,m.hoch*.48f));
       float ex=Abs(t.x-.5f)*cam.aspect,ey=Abs(t.y-.495f);
       if(t.z<=0||!binden&&ex>.109f+.87f*m.r/t.z+.085f*Clamp01(3-d))continue;
       float score=ex*.88f+ey*.28f+d*.012f+(1-dot)*.27f-(m.id==markiert?.046f:0);
       if(score>=wert||!f.Sicht(f.p.ort,m.ort))continue;
       beste=m;wert=score;
    }
    return beste;
 }
 Wache PruefeFokus(float dt){
    if(sperrziel==0)return null;
    var f=fahrt;var m=f.k.Wacht(sperrziel);
    if(m!=null&&m.hp>0&&(m.ort-f.p.ort).sqrMagnitude<29*29){
       keineSicht=f.Sicht(f.p.ort,m.ort)?0:keineSicht+dt;
       if(keineSicht<.65f)return m;
    }
    sperrziel=0;keineSicht=0;return null;
 }
 void Festhalten(){
    if(sperrziel!=0){sperrziel=0;return;}
    sperrziel=Suchziel(true)?.id??0;keineSicht=0;
    if(sperrziel==0)Melde("Kein Ziel vor dir",1.3f);
 }
 void Jagdblick(float dt,bool direkt){
    var f=fahrt;var m=PruefeFokus(dt);
    float mass=groesse;
    // Beim Sprung folgt die Kamera nur zur Hälfte der Höhe, die Heldin bleibt im Bild und das Bild ruhig.
    var mitte=f.g.SzeneSpieler(f.p.ort,Lerp(1.22f*Lerp(1,held?.form?.Hoehe??1,.8f),.30f,f.Wasser.Mischung)*mass+hubKamera*.5f+f.Wasser.Hub+(f.Reitet?1.05f:0));
    bool sprung=direkt||(spielMitte-mitte).sqrMagnitude>10*10;
    float duel=m==null?0:1;
    schwenk=sprung?duel:Lerp(schwenk,duel,1-Exp(-dt*7.5f));
    float zielweite=spielZoom*schulterAbstand+(f.Reitet?1.5f:0);
    if(m!=null){
       var d=m.ort-f.p.ort;
       abstandZiel=Lerp(abstandZiel,d.magnitude,sprung?1:1-Exp(-dt*12.7f));
       float ziel=Fahrt.Winkel(d)+PI;
       float da=Fahrt.Abstand(spielWinkel,ziel);
       spielWinkel+=sprung?da:Clamp(da*(1-Exp(-dt*9.5f)),-dt*5.7f,dt*5.7f);
       float h=f.g.Hoehe(m.ort)+Min(m.hoch*.53f,2.38f)-mitte.y;
       float t=Clamp(Atan2(-h,Max(3,d.magnitude))*.67f+.144f,-.27f,.52f);
       spielNeigung=Lerp(spielNeigung,t,sprung?1:1-Exp(-dt*6.7f));
       zielweite+=mass*Clamp(.12f*d.magnitude+.34f*m.hoch,.69f,2.72f);
    }
    float e=sprung?1:1-Exp(-dt*24);
    var teil=Vector3.Lerp(spielMitte,mitte,e);
    teil.y=Lerp(spielMitte.y,mitte.y,sprung?1:1-Exp(-dt*13));
    spielMitte=teil;
    // Sweep from the true chest, including sideways boom, lag and recoil.
    var seit=new Vector3(Cos(spielWinkel),0,Sin(spielWinkel));
    var weg=new Vector3(Sin(spielWinkel)*Cos(spielNeigung),Sin(spielNeigung),-Cos(spielWinkel)*Cos(spielNeigung));
    float dx=mass*Lerp(.694f,Clamp(.542f*zielweite/mass,1.8f,3.54f),schwenk)*seiteKamera;
    // A swimmer stays in the centre as heading changes, not behind the shoulder boom.
    dx*=1f-f.Wasser.Mischung;
    var fokus=spielMitte+seit*dx+Kamerabewegung();
    var voll=fokus+weg*zielweite-mitte;
    var laenge=FreieLaenge(mitte,voll);
    // When the whole shoulder boom points into masonry, test a fan around
    // the same aim point. Move the camera, not the player's move/aim axes.
    float frei=laenge/Max(.01f,voll.magnitude);
    Vector2 altversatz=kamerastufe;
    Vector2 wahl=Vector2.zero;
    if(frei<.744f){
       float best=laenge;
       for(int i=0;i<12;i++){
          float side=(i%2==0?1:-1)*(.245f+.244f*(i/4));
          float up=(i%4>1?.535f:.12f)+(i>=8?.12f:0);
          var v=voll+(seit*side+Vector3.up*up)*zielweite;
          float ratio=FreieLaenge(mitte,v)/Max(.001f,v.magnitude);
          float score=zielweite*ratio-zielweite*(.118f*Abs(side)+.16f*up)-.275f*(altversatz-new Vector2(side,up)).magnitude;
          if(score>best){best=score;wahl=new Vector2(side,up);}
       }
    }
    kamerastufe=sprung?wahl:Vector2.Lerp(kamerastufe,wahl,1-Exp(-dt*(frei<.6f?20f:6.4f)));
    var versatz=(seit*kamerastufe.x+Vector3.up*kamerastufe.y)*zielweite;
    if(kamerastufe.sqrMagnitude>.00001f){
       voll+=versatz;
       laenge=FreieLaenge(mitte,voll);
    }
    float erlaubt=zielweite*Clamp01(laenge/Max(.01f,voll.magnitude));
    spielWeite=sprung||erlaubt<spielWeite?erlaubt:Lerp(spielWeite,erlaubt,1-Exp(-dt*5.64f));
    float bruch=Clamp01(spielWeite/Max(.01f,zielweite));
    var pos=mitte+voll*bruch;
    if(f.Wasser.Tauchtiefe>.25f){
       // Wo unter der Kamera genug Wassertiefe bleibt, folge der Heldin unter
       // die Oberfläche und halte den Sicherheitsabstand zum echten Boden.
       float grund=f.g.HoeheSpieler(new Vector2(pos.x,-pos.z))+.22f;
       float pegel=Wasserreise.Stand(f.g,f.p.ort);
       if(grund<pegel-.14f){
          pos.y=Max(grund,Min(pos.y,pegel-.14f));
          var verbindung=pos-mitte;float freiUnter=FreieLaenge(mitte,verbindung);
          if(verbindung.sqrMagnitude>.0001f)pos=mitte+verbindung.normalized*Min(freiUnter,verbindung.magnitude);
       }
    }
    cam.fieldOfView=48.2f+schwenk*5.7f+12.6f*(1-SmoothStep(0,1,InverseLerp(.87f,2.8f,spielWeite/mass)))+sichtZusatz;
    float einlenken=schwenk*Atan2(Abs(dx)*bruch,Max(.83f,zielweite*bruch+.466f*abstandZiel));
    var richtung=Quaternion.AngleAxis(-seiteKamera*einlenken*Rad2Deg,Vector3.up)*-weg;
    if(kamerastufe.sqrMagnitude>.00001f)richtung=(richtung*Max(2.55f,spielWeite+1.93f)-versatz*bruch).normalized;
    if(f.Wasser.Mischung>.001f&&(mitte-pos).sqrMagnitude>.01f)
       richtung=Vector3.Slerp(richtung,(mitte-pos).normalized,f.Wasser.Mischung).normalized;
    cam.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(richtung));
 }
 Vector2 ReitSteuerung(float x,float y){
    PadKamera(true);
    if(!Test&&mausGefasst&&!mausPause){
       spielWinkel=Fahrt.Abstand(0,spielWinkel-Input.GetAxisRaw("Mouse X")*.0324f*empfindlich);
       spielNeigung=Clamp(spielNeigung-Input.GetAxisRaw("Mouse Y")*.0225f*empfindlich*(yUmkehren?-1:1),-.546f,.93f);
    }
    return Relativ(x,y,spielWinkel);
 }
 Vector2 SteuereJagd(float x,float y){
    var f=fahrt;
    if(PadNeu(PB.Zielfest))Festhalten();if(sperrziel==0)PadKamera(true);
    if(!Test&&mausGefasst&&!mausPause){
       spielZoom=Clamp(spielZoom*Exp(-.112f*u.rad),2.72f*groesse,6.82f*groesse);
       if(Input.GetMouseButtonDown(2))Festhalten();
       if(sperrziel==0){
          spielWinkel=Fahrt.Abstand(0,spielWinkel-Input.GetAxisRaw("Mouse X")*.0324f*empfindlich);
          spielNeigung=Clamp(spielNeigung-Input.GetAxisRaw("Mouse Y")*.0225f*empfindlich*(yUmkehren?-1:1),-.546f,.93f);
       }
    }
    if(Gedrueckt(KeyCode.X))seiteKamera*=-1;
    var lauf=Relativ(x,y,spielWinkel);
    var z=f.k.Wacht(sperrziel)??Suchziel(false);
    markiert=z?.id??0;
    if(z!=null)zielOrt=z.ort;
    else{
       var ray=cam.ViewportPointToRay(new Vector3(.5f,.5f,0));
       var vor=Relativ(0,-1,spielWinkel);
       zielOrt=f.p.ort+vor*10.1f;
       for(float d=spielWeite+1.3f;d<spielWeite+13.78f;d+=.22f){
          var a=ray.GetPoint(d);var p=new Vector2(a.x,-a.z);
          if(a.y>f.g.HoeheZiel(p,f.p.ort))continue;
          if(Vector2.Dot(p-f.p.ort,vor)>1.16f)zielOrt=p;
          break;
       }
    }
    kampfKlick=mausGefasst&&!mausPause;
    Rollentasten();
    for(int i=0;i<4;i++)if(!f.Wasser.Schwimmt&&Gedrueckt((KeyCode)((int)KeyCode.Alpha1+i)))f.Wirke(i+2,zielOrt,nummer:markiert);
    if(!f.Wasser.Schwimmt&&AusweichenGedrueckt&&!f.Sprung.InLuft)f.Wirke(6,zielOrt,lauf.sqrMagnitude>0?(Vector2?)lauf:Relativ(0,-1,spielWinkel));
    return lauf;
 }
}
}
