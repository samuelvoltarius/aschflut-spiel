using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
using System.Diagnostics;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Passbild(){
    Bereit();ZumTitel();Rahmen(.01f,1440,900);
    yield return null;
    var uhr=Stopwatch.StartNew();
    int hero=Clamp(int.Parse(Arg("--person","0")),0,2);
    var f=new Fahrt(hero,0,2);
    Einschiffen(f);versteckt=true;
    Log($"Laden {uhr.Elapsed.TotalSeconds:F2}s · {f.k.gegner.Count} Tiere · Breite {f.g.max.x-f.g.min.x}");
    yield return null;
    void Stand(string name,Vector2 p,float yaw=0,float neigung=.164f,int wer=0,bool hud=false){
       f.p.ort=f.g.Nahe(p,.35f,true,p);
       f.k.anker=f.g.Bezirk(f.p.ort);
       f.p.winkel=yaw+PI;
       StartKamera();spielWinkel=yaw;spielNeigung=neigung;
       sperrziel=wer;
       versteckt=!hud;InsBild(.27f,true);Effekte(.016f);
       Rahmen(0,1440,900);
       Foto(name,1440,900);
       Log($"Pflanzen {name} · {hain.Zellen}/{hain.ZellenGesamt} Zellen · {hain.Nah} nah / {hain.Mittel} mittel / {hain.Fern} fern von {hain.Gesamt}, {hain.Zuege} Züge, Wiese {hain.Wiesennah} / {hain.Wiesenzellen}");
       Log($"{name} · {f.p.ort} · Kamera {cam.transform.position} · Abstand {spielWeite:F2} m");
    }
    Stand("Wacht",f.g.altar.P);
    Check(Schulter&&spielWeite>2.65f&&cam.transform.forward.z>.9f,"Schulterblick am Start");
    Check(Speichern(),"Bruch speichern");Check(Spielstand.Lade(hero,out _,true)?.gebiet==2,"Bruch laden");
    yield return null;
    Stand("Start",f.g.altar.P,hud:true);
    if(Flag("--vogelflug")){
       yield return null;
       Stand("Drei",new Vector2(0,53.42f),-.022f,.218f);
       yield return null;
       f.p.ort=f.g.altar.P;StartKamera();InsBild(.19f,true);Effekte(.016f);
       Vector3 zielh=f.g.Szene(new Vector2(3.35f,44.22f),.27f);
       cam.fieldOfView=39;
       cam.transform.SetPositionAndRotation(zielh+new Vector3(-2.39f,.66f,-1.89f),Quaternion.LookRotation(new Vector3(2.39f,-.66f,1.89f)));
       Foto("Hasen",1440,900);
       yield return null;
       StartKamera();InsBild(.19f,true);
       for(int j=0;j<93;j++){
         float dt=1f/30f;
         f.p.ort=f.g.altar.P+new Vector2(0,-Clamp((j-10)*.088f,0f,5.25f));
         f.k.zeit+=dt;
         InsBild(dt);Effekte(dt);
         Vector3 ziel=f.g.Szene(new Vector2(.84f,54.49f),j<29?.28f:.93f);
         cam.fieldOfView=43;
         cam.transform.SetPositionAndRotation(ziel+new Vector3(2.94f,1.203f,1.251f),Quaternion.LookRotation(new Vector3(-2.94f,-1.203f,-1.251f)));
         yield return null;
         if(j>=27){Blick(f.g.Szene(f.p.ort+new Vector2(0,-2.62f),1.26f),.122f,0f,5.1f);}
         if(j==0||j==13||j==27||j==41||j==62||j==88)Foto("Raben"+j,1224,765);
       }
       Log("Rabenflug OK");Application.Quit(0);yield break;
    }
    if(Flag("--ruestrunde")){
       versteckt=true;
       foreach(int j in new[]{0,1,2}){
          Fund Teil(int s)=>new Fund{schmuck=3*j+1+s,up=j};
          jagdruestung.Anlegen(Teil(0),Teil(1),Teil(2));
          float yaw=f.p.winkel;
          float y=.105f;
          foreach(int v in new[]{0,1,2,3}){
             if(v==0||v==2){spielZoom=3.12f;spielNeigung=y;spielWinkel=yaw+PI+.065f;}
             else{spielZoom=3.37f;spielNeigung=.142f;spielWinkel=yaw+.214f;}
             f.p.winkel=v<2?yaw:yaw+.64f;InsBild(v==0?.031f:.126f,true);Effekte(.016f);
             Rahmen(0,1440,900);
             yield return null;
             Foto("Satz"+hero+"-"+j+"-"+v,1440,900);
          }
          f.p.winkel=yaw;
       }
       Log("Rüstbilder OK");Application.Quit(0);yield break;
    }
    if(Flag("--schnell")){Log("Passbild OK");Application.Quit(0);yield break;}
    yield return null;
    Stand("Panorama",new Vector2(0,43.6f),0,.085f);
    yield return null;
    Stand("Osten",new Vector2(13.45f,50.2f),-.802f,.12f);
    yield return null;
    Stand("Westen",new Vector2(-16.7f,53.42f),.8f,.14f);
    yield return null;
    Stand("Tor",new Vector2(0,-14.26f),0,.078f);
    foreach(var m in f.k.gegner)if(m.Boss>=0){
       yield return null;
       var q=m.ort+new Vector2(-1.033f,7.37f);
       m.winkel=Fahrt.Winkel(q-m.ort);
       Stand("Tier"+m.Boss,q,-.139f,.109f,m.id);
       yield return null;
       float alt=f.p.winkel;
       f.p.ort=f.g.Nahe(m.ort+new Vector2(4.414f,4.413f),.34f,true,q);
       f.p.winkel=Fahrt.Winkel(m.ort-f.p.ort);InsBild(.144f,true);Effekte(.016f);
       Blick(f.g.Szene(m.ort,m.hoch*.487f),.08f,-.572f,2.1f*m.hoch+1.24f);
       Foto("Nah"+m.Boss,1440,900);f.p.winkel=alt;
    }
    yield return null;
    Stand("Warte",new Vector2(-8.1f,-59.5f),-.46f,.1f);
    yield return null;
    Stand("Schmiede",new Vector2(-1.57f,55.86f),.703f,.177f);
    yield return null;
    Stand("Lager",new Vector2(0,45.68f),PI,.18f);
    yield return null;
    Wechselblick();StandbildPass(f);
    Wechselblick();Check(Schulter,"Rückkehr zur Schulter");
    uhr.Restart();
    for(int i=0;i<60;i++){Rahmen(.01666667f,1440,900);hain?.Sicht(cam);yield return null;}
    Log($"Wacht {uhr.Elapsed.TotalMilliseconds/60:N2} ms je Frame");
    Log("Passbild OK");Application.Quit(0);
 }
 void StandbildPass(Fahrt f){
    Check(!Schulter,"Übersicht optional");InsBild(.24f,true);Rahmen(0,1440,900);Foto("Uebersicht",1440,900);
 }
}
}
