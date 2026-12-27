using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// A bird belongs to a net, not to the unrelated mirror puzzle. Saved birds
// resume at their destination instead of replaying the escape on load.
public sealed class Schwarm:IDisposable {
 public readonly Gestalt[] voegel=new Gestalt[3];
 readonly float[] alter=new float[3];
 readonly bool[] befreit=new bool[3];
 readonly Vector3[] bahn=new Vector3[3];
 readonly Topografie boden;
 static Quaternion Sitz(int i)=>Quaternion.Euler(0,i==0?45:i==1?-45:135,0);
 public Schwarm(Fahrt f,Func<int,Gestalt> gast,Topografie h){
    boden=h;
    for(int i=0;i<3;i++){
       var a=voegel[i]=gast(5);a.ort.localScale=Vector3.one*(i==0?.884f:i==1?.859f:.87f);
       befreit[i]=f.k.offen[10+i];
       alter[i]=befreit[i]?9:0;
       var q=f.g.Szene(f.g.shrines[10+i].P,.121f);
       a.ort.SetPositionAndRotation(q,Sitz(i));
       bahn[i]=q;
    }
 }
 static float Weich(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 public void Tick(Fahrt f,float dt){
   for(int i=0;i<3;i++){
     var a=voegel[i];int nr=10+i;float t=f.k.Bild;
     var stand=f.g.Szene(f.g.shrines[nr].P,.121f);
     bool kommt=f.k.offen[nr];
     if(!kommt){
        befreit[i]=false;alter[i]=0;bahn[i]=stand;
        a.ort.SetPositionAndRotation(stand,Sitz(i));
        a.Spiele("idle",t+i,dt);continue;
     }
     if(!befreit[i]){alter[i]=0;befreit[i]=true;}
     float zeit=alter[i]+=dt;
     var q=f.e.preis>=0?f.p.ort:f.g.shrines[8].P;
     float x=t*.693f-i*.849f, radius=2.52f+.58f*i;
     var kreis=f.g.Szene(q,3.19f+Sin(x*1.464f)*.387f-.206f*i)+new Vector3(Sin(x)*radius,0,-Cos(x)*radius);
     float tempo=Clamp(Vector3.Distance(stand,kreis)/8.3f,2.4f,7.36f);
     float ab=Weich(.108f,tempo,zeit);
     float hoch=Weich(0,.587f,zeit);
     Vector3 ziel=Vector3.Lerp(stand,kreis,ab);
     ziel.y=Lerp(stand.y,kreis.y,hoch)+Sin(PI*ab)*2.12f;
     Vector3 dir=ziel-bahn[i];dir.y=0;
     if(dir.sqrMagnitude<.000001f)dir=new Vector3(Cos(x),0,Sin(x));
     var vor=dir.normalized;
     if(hoch>.005f){
        float oben=-20;
        for(int j=0;j<7;j++){
           Vector3 p=ziel+vor*(.45f*j);
           float k=Max(boden.Oben(p.x,p.z),Max(boden.Oben(p.x+.32f,p.z+.22f),boden.Oben(p.x-.32f,p.z-.22f)));
           oben=Max(oben,k+.704f-.13f*j);
        }
        ziel.y=Max(ziel.y,Lerp(stand.y,oben,hoch));
     }
     float w=zeit>8&&dt>.17f?1:1-Exp(-dt*5.96f);
     var p0=bahn[i];
     var pos=Vector3.MoveTowards(p0,ziel,Min(Vector3.Distance(p0,ziel)*w,dt*13.8f));
     if(zeit>8&&dt>.17f)pos=ziel;
     if(ab>.01f)pos.y=Max(pos.y,boden.Oben(pos.x,pos.z)+.49f);
     var dreh=Quaternion.LookRotation(-vor,Vector3.up)*Quaternion.Euler(-3.1f*Sin(hoch*PI),0,-16.3f*ab);
     a.ort.SetPositionAndRotation(pos,Quaternion.Slerp(a.ort.rotation,dreh,1-Exp(-dt*7.7f)));
     bahn[i]=pos;
     a.Spiele("flug",t+i*.387f,dt);
   }
 }
 public void Dispose(){
    foreach(var g in voegel)if(g!=null){g.Zeige(false);g.Dispose();}
 }
}
}
