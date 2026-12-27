using UnityEngine;
using System.Collections;
using System.Diagnostics;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 static bool Endlich(Matrix4x4 m){
    for(int i=0;i<16;i++)if(float.IsNaN(m[i])||float.IsInfinity(m[i]))return false;
    return true;
 }
 // Gleiche Formel wie Kammer.shader (Bruch): Anteil Dunst bei Entfernung d und Höhe y.
 static float DunstAnteil(float d,float y){
    float h=1-SmoothStep(0,1,InverseLerp(1,21,y));
    float farD=Max(0,d-6);
    float air=1-Pow(2,-farD*(.0051f+.0102f*.275f*h+.000022f*farD));
    if(y>35)air*=1-.281f*SmoothStep(0,1,InverseLerp(35,75,y));
    return air;
 }
 IEnumerator Sichtfahrt(){
    Bereit();ZumTitel();Rahmen(.01f,1440,900);
    yield return null;
    var uhr=Stopwatch.StartNew();
    int hero=Clamp(int.Parse(Arg("--person","0")),0,2);
    var f=new Fahrt(hero,0,2);
    Einschiffen(f);versteckt=true;
    Check(f.g.Bruch&&hain!=null,"Sichtfahrt braucht den Bruch mit Bewuchs");
    float breite=f.g.max.x-f.g.min.x,tiefe=f.g.max.y-f.g.min.y;
    Log($"Sichtfahrt Laden {uhr.Elapsed.TotalSeconds:F2}s · Karte {breite:F0} × {tiefe:F0} m · Kamera fern {cam.farClipPlane:F0} m");
    Check(cam.farClipPlane>=Sqrt(breite*breite+tiefe*tiefe)*.9f||cam.farClipPlane>=500,"Kamera schneidet die Karte zu früh ab");
    yield return null;
    // höchster Punkt der Karte, an dem die Silhouette geprüft wird
    var gipfel=f.g.altar.P;float gipfelH=-1e9f;
    for(float x=f.g.min.x+4;x<f.g.max.x-4;x+=8)for(float y=f.g.min.y+4;y<f.g.max.y-4;y+=8){
       float h=f.g.Hoehe(new Vector2(x,y));
       if(h>gipfelH){gipfelH=h;gipfel=new Vector2(x,y);}
    }
    Log($"Sichtfahrt Gipfel {gipfel} · {gipfelH:F1} m");
    var lage=0;float maxSprung=0,maxMs=0;int zuegeMax=0,bilder=0;
    int letzteSumme=-1;
    void Messen(string wo){
       var m=cam.projectionMatrix;
       Check(Endlich(m)&&Endlich(cam.worldToCameraMatrix),"Matrix nicht endlich · "+wo);
       var p=cam.transform.position;
       Check(!float.IsNaN(p.x+p.y+p.z)&&!float.IsInfinity(p.x+p.y+p.z),"Kamera nicht endlich · "+wo);
       var ebenen=GeometryUtility.CalculateFrustumPlanes(cam);
       foreach(var e in ebenen)Check(Endlich(Matrix4x4.TRS(e.normal,Quaternion.identity,Vector3.one))&&!float.IsNaN(e.distance),"Frustum nicht endlich · "+wo);
       Check(cam.fieldOfView>20&&cam.fieldOfView<80,"Blickwinkel unplausibel · "+wo);
       int summe=hain.Nah+hain.Mittel+hain.Fern;
       if(letzteSumme>=0){
          int sprung=Abs(summe-letzteSumme);
          maxSprung=Max(maxSprung,(float)sprung/Max(200,Max(summe,letzteSumme)));
       }
       letzteSumme=summe;zuegeMax=Max(zuegeMax,hain.Zuege);
       if(lage++%3==0)Log($"Sicht {wo} · Zellen {hain.Zellen}/{hain.ZellenGesamt} · {hain.Nah}/{hain.Mittel}/{hain.Fern} · Wiese {hain.Wiesennah}/{hain.Wiesenzellen} · Züge {hain.Zuege}");
    }
    void Schritt(Vector2 ziel,float dt,float neigung){
       var d=ziel-f.p.ort;float len=d.magnitude;
       if(len>.01f){
          var r=d/len;
          f.p.ort=f.g.Nahe(f.p.ort+r*Min(len,6.5f*dt),.35f,true,f.p.ort);
          float yaw=Atan2(-r.x,-r.y);
          f.p.winkel=yaw+PI;
          if(Schulter){spielWinkel=yaw;spielNeigung=neigung;}
       }
       f.k.zeit+=dt;
       var t=Stopwatch.StartNew();
       InsBild(dt);Effekte(dt);hain.Sicht(cam);
       maxMs=Max(maxMs,(float)t.Elapsed.TotalMilliseconds);bilder++;
    }
    void Ruhig(Vector2 p,float yaw,float neigung){
       f.p.ort=f.g.Nahe(p,.35f,true,p);f.k.anker=f.g.Bezirk(f.p.ort);
       f.p.winkel=yaw+PI;StartKamera();spielWinkel=yaw;spielNeigung=neigung;
       InsBild(.27f,true);Effekte(.016f);Rahmen(0,1440,900);
    }
    // Anlauf aus der Mitte zum Westrand und zurück, warm bewegt
    var start=f.g.altar.P;
    Ruhig(start,0,.15f);
    yield return null;
    var rand=new Vector2(f.g.min.x+16,start.y);
    var gegenrand=new Vector2(f.g.max.x-16,start.y);
    for(int ablauf=0;ablauf<2;ablauf++){
       var ziel=ablauf==0?rand:gegenrand;
       for(int j=0;j<120;j++){
          Schritt(ziel,1f/30f,.12f);yield return null;
          Messen("Fahrt"+ablauf+" "+j);
          if(j==40||j==110)Foto("Sichtfahrt"+ablauf+"_"+j,1440,900);
       }
       Log($"Sichtfahrt Abschnitt {ablauf} · Kamera {cam.transform.position} · Spieler {f.p.ort}");
    }
    // Rückzug zur Mitte
    for(int j=0;j<80;j++){Schritt(start,1f/30f,.12f);yield return null;Messen("Rueckzug "+j);}
    Foto("SichtfahrtRueckzug",1440,900);
    Check(maxSprung<.62f,$"Baumvolumen springt zwischen Bildern ({maxSprung:P0})");
    // Gipfelsilhouette: Blick vom fernen Rand, Höhe und Dunst prüfen
    var weg=start-gipfel;if(weg.sqrMagnitude<1)weg=Vector2.up;
    var standort=f.g.Nahe(gipfel+weg.normalized*Min(300f,Max(120f,weg.magnitude)),.35f,true,start);
    float yawGipfel=Atan2(-(gipfel-standort).x,-(gipfel-standort).y);
    Ruhig(standort,yawGipfel,.02f);yield return null;
    for(int j=0;j<6;j++){Schritt(standort,1f/30f,.02f);yield return null;}
    var spitze=f.g.Szene(gipfel,0);
    var vp=cam.WorldToViewportPoint(spitze);
    float dist=Vector3.Distance(cam.transform.position,spitze);
    float dunst=DunstAnteil(dist,spitze.y);
    Log($"Sichtfahrt Gipfel Abstand {dist:F0} m · Dunst {dunst:P0} · Bild ({vp.x:F2}, {vp.y:F2}) z {vp.z:F0}");
    Check(Schulter,"Gipfelblick in der Schulteransicht");
    Check(dist<cam.farClipPlane-4,"Gipfel jenseits der Fernebene");
    Check(dunst<.985f,"Gipfel im Dunst unsichtbar");
    Foto("SichtfahrtGipfel",1440,900);
    // Wechsel Schulter ↔ Übersicht in Bewegung
    bool hud=versteckt;
    for(int w=0;w<4;w++){
       Wechselblick();
       for(int j=0;j<8;j++){Schritt(start+new Vector2(j*.4f,0),1f/30f,.12f);yield return null;Messen("Modus "+(Schulter?"Schulter":"Uebersicht")+" "+w+"/"+j);}
       Foto("SichtfahrtModus"+w,1440,900);
    }
    if(!Schulter)Wechselblick();
    Check(Schulter,"Rückkehr zur Schulter");
    Check(versteckt==hud&&versteckt,"HUD bleibt verborgen");
    // Kampfsicht: Tiere im Nahbereich bleiben sichtbar
    foreach(var m in f.k.gegner){
       if(m.hp<=0)continue;
       var q=m.ort+new Vector2(-1.033f,7.37f);
       Ruhig(f.g.Nahe(q,.34f,true,q),Atan2(-(m.ort-q).x,-(m.ort-q).y),.1f);
       yield return null;
       for(int j=0;j<4;j++){Schritt(f.p.ort,1f/30f,.1f);yield return null;}
       if(tiere.TryGetValue(m,out var tier)){
          Check(tier.ort.gameObject.activeSelf,"Tier im Nahbereich unsichtbar");
          var tp=cam.WorldToViewportPoint(f.g.Szene(m.ort,m.hoch*.5f));
          Log($"Sichtfahrt Tier {m.id} · Bild ({tp.x:F2}, {tp.y:F2}) z {tp.z:F1}");
          Check(tp.z>0&&tp.z<cam.farClipPlane,"Tier außerhalb der Tiefe");
       }
       Foto("SichtfahrtKampf",1440,900);
       break;
    }
    Log($"Sichtfahrt Werte · {bilder} Bilder · größter Sprung {maxSprung:P1} · längster Zug {maxMs:F1} ms · max. Züge {zuegeMax}");
    Log("Sichtfahrt OK");Application.Quit(0);
 }
}
}
