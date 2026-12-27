using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using UnityEngine.Rendering;
namespace Aschflut {
public sealed partial class Niederschlag {
 GameObject quelle;
 Mesh relief;
 Material messing;
 Transform schaft,fussring,kelch;
 Lichtschrift lodern;
 public bool Sichtbar=>quelle&&quelle.activeSelf;
 void Ofen(){
    quelle=Daten.Gruppe("Feuerschale · Palast");
    messing=new Material(Daten.Effekt("Bronze"));
    relief=new Mesh{name="Getriebene Schale"};
    var punkt=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
    const int n=96;
    float zuletzt=0;int ring=-1;
    void Stufe(float y,float r,float gold=0,float welle=0,float zacken=0){
       int b=punkt.Count;
       for(int i=0;i<n;i++){
         float a=i*PI*2/n;
         float k=r+welle*Cos(18*a);
         float v=y+zacken*Pow(Max(0,Cos(a*12)),2);
         punkt.Add(new Vector3(Cos(a)*k,v,Sin(a)*k));
         uv.Add(new Vector2(gold,zuletzt));
         if(ring<0)continue;
         int j=(i+1)%n;
         ix.Add(ring+i);ix.Add(b+i);ix.Add(ring+j);
         ix.Add(ring+j);ix.Add(b+i);ix.Add(b+j);
       }
       ring=b;zuletzt+=.01f;
    }
    void Schema(Transform t,Mesh m){
      m.SetVertices(punkt);m.SetUVs(0,uv);m.SetTriangles(ix,0);m.RecalculateNormals();
      t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
      var bild=t.gameObject.AddComponent<MeshRenderer>();bild.sharedMaterial=messing;
      bild.shadowCastingMode=ShadowCastingMode.Off;bild.receiveShadows=false;bild.lightProbeUsage=LightProbeUsage.Off;
      punkt.Clear();uv.Clear();ix.Clear();ring=-1;
    }
    kelch=Daten.Gruppe("Kelch",quelle.transform).transform;
    Stufe(-.178f,.024f);Stufe(-.171f,.046f,.92f);Stufe(-.166f,.046f,.96f);Stufe(-.161f,.034f);
    Stufe(-.15f,.031f);Stufe(-.14f,.041f,.16f);Stufe(-.133f,.063f,.88f);
    Stufe(-.129f,.068f,1);Stufe(-.123f,.066f);
    Stufe(-.119f,.079f,0,.0022f);Stufe(-.096f,.121f,.44f,.0038f);
    Stufe(-.073f,.144f,.068f,.0028f);Stufe(-.048f,.158f,0,.0013f);
    Stufe(-.047f,.164f,1);Stufe(-.043f,.166f,1);Stufe(-.038f,.164f,.91f);
    Stufe(-.035f,.156f,.06f);Stufe(-.023f,.159f,.419f);
    Stufe(-.016f,.169f,1,0,.0165f);Stufe(-.010f,.17f,1,0,.0165f);
    Stufe(-.008f,.157f,.38f,0,.0165f);Stufe(-.033f,.149f);
    Stufe(-.039f,.146f,2);Stufe(-.02f,.075f,2,.002f);Stufe(-.018f,.001f,2);
    Schema(kelch,relief);
    schaft=Daten.Gruppe("Säule",quelle.transform).transform;
    Stufe(-1,.03f);Stufe(-.957f,.034f,.5f);Stufe(-.949f,.033f,.91f);
    Stufe(-.923f,.019f,.23f,.0016f);Stufe(-.124f,.018f,.04f,.0026f);
    Stufe(-.098f,.033f,.96f);Stufe(-.089f,.036f,1);Stufe(-.057f,.029f,.08f);
    Stufe(0,.026f,.32f);Schema(schaft,stab=new Mesh{name="Säule"});
    fussring=Daten.Gruppe("Fuß",quelle.transform).transform;
    Stufe(0,.141f);Stufe(.013f,.14f,.64f);Stufe(.016f,.145f,1);
    Stufe(.023f,.132f,.33f);Stufe(.026f,.112f);Stufe(.043f,.087f,0,.0027f);
    Stufe(.05f,.064f,.96f);Stufe(.053f,.061f,1);Stufe(.066f,.036f);
    Stufe(.079f,.022f,.92f);Schema(fussring,sockel=new Mesh{name="Plinthe"});
    lodern=new Lichtschrift();
 }
 Mesh stab,sockel;
 public void Flamme(Camera kamera,float s,Wetter w){
    if(w.hitze<=.001f){
       if(quelle){quelle.SetActive(false);lodern.Leeren();}
       return;
    }
    if(!quelle)Ofen();
    quelle.SetActive(true);quelle.transform.position=Glutort;
    float hoehe=Glutort.y-fuss;
    float m=Min(s,Max(.29f,(w.abstand-.13f)/.22f)*s,hoehe/.29f);
    float h=Max(.006f,hoehe-.154f*m);
    kelch.localScale=Vector3.one*m;
    schaft.localScale=new Vector3(m,h,m);
    schaft.localPosition=Vector3.down*(m*.144f);
    fussring.localPosition=Vector3.down*hoehe;
    fussring.localScale=Vector3.one*m;
    float q=w.hitze;
    lodern.Beginn(kamera);
    for(int i=0;i<11;i++){
       var a=i*2.39996323f;
       float r=.0361f*Sqrt(i);
       var b=new Vector3(Cos(a)*r,-.017f,Sin(a)*r);
       float flicker=1+.168f*Sin(13.137f*Uhr+i*3.47f)+.115f*Cos(18.5f*Uhr+i);
       float gross=(.495f-2.41f*r)*(.35f+.72f*q)*flicker;
       lodern.Zuengeln(Glutort+b*m,gross*m,(.49f+.66f*q)*.339f,a,w.wind);
    }
    for(int j=0;j<20;j++){
       float age=Repeat(Uhr*(.724f+.0381f*j)+j*.57523f,1);
       float a=j*6.4f+age*2;
       var b=new Vector3(.087f*Cos(a)+age*age*(.034f+.021f*w.wind),age*(.492f+.121f*Sin(j)),.082f*Sin(j*21+age));
       lodern.Punkt(Glutort+b*m,.0087f*m,0xff842a,q*2.74f*Sin(PI*age));
    }
    lodern.Punkt(Glutort+Vector3.up*(m*.061f),m*.533f,0xff7431,.211f*q);
    lodern.Ende();
 }
 partial void SchaleWeg(){
    lodern?.Dispose();
    if(quelle){quelle.SetActive(false);Daten.Entferne(quelle);Daten.Entferne(messing);
        Daten.Entferne(relief);Daten.Entferne(sockel);Daten.Entferne(stab);}
 }
}
public partial class Ablauf {
 readonly Vector4[] studioOrt=new Vector4[24],studioKraft=new Vector4[24];
 void WaermeAus(){
   Shader.SetGlobalInt("_Amount",4);
   Shader.SetGlobalVector("_Kohlen",Vector4.zero);
 }
 partial void Schaustelle(Vector3 wo,float mass,Wetter w){
    tropfen.Flamme(cam,mass,w);
    if(w.hitze<=.001f){WaermeAus();return;}
    studioOrt[4]=wo+Vector3.up*(.116f*mass);
    studioOrt[4].w=.093f/(mass*mass);
    float t=tropfen.Uhr;
    float q=w.hitze*(1+.064f*Sin(9.86f*t)+.047f*Cos(13.68f*t));
    studioKraft[4]=new Vector4(2.277f,.719f,.213f,0)*q*mass*mass;
    Shader.SetGlobalVectorArray("_Point",studioOrt);Shader.SetGlobalVectorArray("_Power",studioKraft);
    Shader.SetGlobalInt("_Amount",5);
    Shader.SetGlobalVector("_Kohlen",new Vector4(wo.x,wo.z,mass,q));
 }
}
}
