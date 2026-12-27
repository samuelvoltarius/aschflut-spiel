using System;
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// A continuous bias strip with a real underside. Anchor to the animated
// surface on the neutral pattern, never to the world or the leg silhouette.
public sealed class Zwickel:IDisposable {
 const int U=10,V=54,R=U+1;
 // Vordere Platte: Raster x-Breite × y von der Brücke bis knapp unter den Bund des gewählten Schnitts.
 // Die Oberkante folgt der Bundlinie (spiegelt LueckeBund für die Front z≥.06), damit die Platte
 // weder unter dem Bund endet noch als Lasche über dem Bund sichtbar wird.
 const int PU=12,PV=24,PR=PU+1,PN=(PV+1)*PR,BN=(V+1)*R,Schnitte=7;
 const float PlatteUnten=.88f,PlatteAbstand=.0014f,PlatteSaum=.0027f,PlatteBogen=.0024f;
 static float PlatteHalb(float v)=>Lerp(.024f,.05f,SmoothStep(0,1,v));
 static float Bund(int schnitt,float x){
   float seite=SmoothStep(0,1,InverseLerp(.018f,.19f,x));
   float waist=.970f+.083f*seite;
   if(schnitt==4)waist-=.011f;
   if(schnitt==3)waist+=.013f*(1f-seite);
   if(schnitt==5)waist+=.007f;
   return waist;
 }
 static float PlatteX(int i,int u)=>PlatteHalb(i/(float)PV)*(u*2f/PU-1f);
 static float PlatteY(int schnitt,int i,int u){
   float aussen=Abs(PlatteHalb(1f)*(u*2f/PU-1f));
   return Lerp(PlatteUnten,Bund(schnitt,aussen)-PlatteSaum,i/(float)PV);
 }
 readonly Vector3[] pHaut=new Vector3[PN],gesamt=new Vector3[BN+PN];
 internal readonly MeshRenderer ausgabe;
 readonly Mesh form;
 readonly Vector3[] haut=new Vector3[(V+1)*R];
 readonly Vector3[] pos=new Vector3[(V+1)*R];
 readonly Vector3[] richtung=new Vector3[V+1],glatt=new Vector3[V+1],plattN=new Vector3[PN];

 internal Mesh Messung=>form;
 Naht naht;
 Vector3[] huelle; int nahtSchnitt=-1; float nahtWinkel=float.NaN;
 readonly Spielerin h;
 readonly Mesh quelle;
 static Naht[] vorlagen=new Naht[3*Schnitte];
 // Das vordere Ende der Bahn lag bei .187 rad (Oberkante y≈.948) und ließ unter dem Bund
 // (Mitte y≈.97) einen Streifen ohne Futter; mit -.06 rad reicht die Haut-Projektion bis unter den Bund.
 internal const float AltWinkel=.187f,NeuWinkel=-.06f;
 sealed class Naht {
  public Vector3[] feld=new Vector3[(V+1)*R];
  public Stoffanker.Heft[] stich=new Stoffanker.Heft[(V+1)*R];
  public Vector3[] pFeld=new Vector3[PN];
  public Stoffanker.Heft[] pStich=new Stoffanker.Heft[PN];
  public readonly int[] ordnung,flaeche;
  public Naht(Mesh src,float anfang,int schnitt){
    var r=new List<Vector3>();src.GetUVs(1,r);
    var index=src.triangles;
    var nah=new List<int>();
    // Nach Dreiecksgrenzen statt nur nach dem ersten Eckpunkt auswählen: große oder
    // verschobene Dreiecke am Bauchrand liefern sonst keine Treffer und die Platte
    // fiele auf Ersatzstiche mit zu kleiner Fronttiefe zurück.
    for(int k=0;k<index.Length;k+=3){
      Vector3 a=r[index[k]],b=r[index[k+1]],c=r[index[k+2]];
      float x0=Min(a.x,Min(b.x,c.x)),x1=Max(a.x,Max(b.x,c.x));
      float y0=Min(a.y,Min(b.y,c.y)),y1=Max(a.y,Max(b.y,c.y));
      if(x1<-.11f||x0>.11f||y1<.78f||y0>1.035f)continue;
      nah.Add(k);
    }
    var neu=new List<int>();var dreiecke=new List<int>();
    var umkehr=new int[r.Count];Array.Fill(umkehr,-1);
    foreach(int k in nah)for(int j=k;j<k+3;j++){
       int i=index[j];
       if(umkehr[i]<0){umkehr[i]=neu.Count;neu.Add(i);}
       dreiecke.Add(umkehr[i]);
    }
    ordnung=neu.ToArray();flaeche=dreiecke.ToArray();
    int fehlt=0;
    for(int i=0;i<=V;i++){
      float winkel=Lerp(anfang,PI-.044f,i/(float)V);
      Vector3 d=new Vector3(0,-Sin(winkel),Cos(winkel));
      float breite=.0116f+.019f*SmoothStep(0,1,InverseLerp(.98f,.15f,winkel))-.0025f*SmoothStep(0,1,InverseLerp(1.7f,2.54f,winkel));
      for(int u=0;u<=U;u++){
        int id=i*R+u;
        Vector3 o=new Vector3(breite*(u*2f/U-1),.967f,-.009f);
        float ab=.21f;
        foreach(int k in nah){
          int ia=index[k],ib=index[k+1],ic=index[k+2];
          Vector3 a=r[ia],pb=r[ib],pc=r[ic],e=pb-a,f=pc-a,t=o-a;
          if(o.x<Min(a.x,Min(pb.x,pc.x))-.001f||o.x>Max(a.x,Max(pb.x,pc.x))+.001f)continue;
          var n=Vector3.Cross(d,f);
          float det=Vector3.Dot(n,e);
          if(Abs(det)<1e-12f)continue;
          float b=Vector3.Dot(n,t)/det;
          if(b<-.00001f||b>1.00001f)continue;
          var z=Vector3.Cross(t,e);
          float c=Vector3.Dot(z,d)/det;
          if(c<-.00001f||b+c>1.00001f)continue;
          float y=Vector3.Dot(z,f)/det;
          if(y<.022f||y>=ab)continue;
          ab=y;stich[id]=new Stoffanker.Heft{j=ia,k=ib,l=ic,b=b,c=c};
        }
        if(ab>.208f){
          fehlt++;ab=.09f;
          float best=999;
          for(int k=0;k<r.Count;k++){
             float dst=(r[k]-o-ab*d).sqrMagnitude;
             if(dst<best){best=dst;stich[id]=new Stoffanker.Heft{j=k,k=k,l=k};}
          }
        }
        feld[id]=o+d*ab;
      }
    }
    // Vordere Platte zwischen Bund und Steg: jeder Punkt ist ein Strahl in Blickrichtung (+z) auf die
    // echte Bauchhaut, damit die Frontprojektion (x,y) lückenlos dem Raster der Platte entspricht und
    // nicht von den Winkelschritten der Bahn abhängt. Außenste Trefferfläche, nur Vorderseite.
    for(int i=0;i<=PV;i++)for(int u=0;u<=PU;u++){
      int id=i*PR+u;
      var o=new Vector3(PlatteX(i,u),PlatteY(schnitt,i,u),-.05f);
      float best=-1;
      foreach(int k in nah){
        int ia=index[k],ib=index[k+1],ic=index[k+2];
        Vector3 a=r[ia],pb=r[ib],pc=r[ic],e=pb-a,f=pc-a,t=o-a;
        // Nur die Tiefensumme zählt, nicht der erste Eckpunkt: Randdreiecke mit einem
        // hinteren Eckpunkt dürfen die Front nicht auslassen.
        if(Max(a.z,Max(pb.z,pc.z))<=.03f)continue;
        float x0=Min(a.x,Min(pb.x,pc.x)),x1=Max(a.x,Max(pb.x,pc.x));
        float y0=Min(a.y,Min(pb.y,pc.y)),y1=Max(a.y,Max(pb.y,pc.y));
        if(o.x<x0-.002f||o.x>x1+.002f||o.y<y0-.002f||o.y>y1+.002f)continue;
        var n=Vector3.Cross(Vector3.forward,f);
        float det=Vector3.Dot(n,e);
        if(Abs(det)<1e-12f)continue;
        float b=Vector3.Dot(n,t)/det;
        if(b<-.00001f||b>1.00001f)continue;
        var z=Vector3.Cross(t,e);
        float c=Vector3.Dot(z,Vector3.forward)/det;
        if(c<-.00001f||b+c>1.00001f)continue;
        float s=Vector3.Dot(z,f)/det;
        if(s<.03f||s>.35f||s<=best)continue;
        best=s;pStich[id]=new Stoffanker.Heft{j=ia,k=ib,l=ic,b=b,c=c};
      }
      if(best<0){
        fehlt++;best=.14f;
        float nah2=999;
        for(int k=0;k<r.Count;k++){
           if(r[k].z<=.045f)continue;
           float dst=(r[k]-o-best*Vector3.forward).sqrMagnitude;
           if(dst<nah2){nah2=dst;pStich[id]=new Stoffanker.Heft{j=k,k=k,l=k};}
        }
      }
      pFeld[id]=o+Vector3.forward*best;
    }
    if(Ablauf.Test)Ablauf.Log($"Zwickel {feld.Length} Stiche · Platte {pFeld.Length} Stiche · Ersatz {fehlt}");
  }
 }
 public Zwickel(Spielerin h,Mesh quelle){
    this.h=h;
    this.quelle=quelle;
    var obj=Daten.Gruppe("Durchgehende Mittelnaht",h.ort);
    form=new Mesh{name="Zwickel"};form.MarkDynamic();
    obj.AddComponent<MeshFilter>().sharedMesh=form;
    ausgabe=obj.AddComponent<MeshRenderer>();ausgabe.enabled=false;
    ausgabe.sharedMaterial=h.MaterialFuer("zwickel");
    ausgabe.shadowCastingMode=ShadowCastingMode.Off;
    ausgabe.lightProbeUsage=LightProbeUsage.Off;ausgabe.reflectionProbeUsage=ReflectionProbeUsage.Off;
    int[] tri=new int[U*V*6+PU*PV*6];var uv=new Vector2[BN+PN];
    int t=0;
    for(int i=0;i<=V;i++)for(int j=0;j<=U;j++){
       int a=i*R+j;uv[a]=new Vector2(j/(float)U,i/(float)V);
       if(i==V||j==U)continue;
       tri[t++]=a;tri[t++]=a+R;tri[t++]=a+1;
       tri[t++]=a+R;tri[t++]=a+R+1;tri[t++]=a+1;
    }
    // Platte: Gewebemitte der Seide (u .25–.75), kein Schlauchrand.
    for(int i=0;i<=PV;i++)for(int j=0;j<=PU;j++){
       int a=BN+i*PR+j;uv[a]=new Vector2(.25f+.5f*j/PU,1f+i/(float)PV);
       if(i==PV||j==PU)continue;
       tri[t++]=a;tri[t++]=a+1;tri[t++]=a+PR;
       tri[t++]=a+PR;tri[t++]=a+1;tri[t++]=a+PR+1;
    }
    form.vertices=gesamt;form.uv=uv;form.triangles=tri;
    Waehle(h.schnitt,NeuWinkel);
 }
 void Waehle(int schnitt,float winkel){
    schnitt=Clamp(schnitt,0,Schnitte-1);
    if(naht!=null&&nahtSchnitt==schnitt&&nahtWinkel==winkel)return;
    // Nur der kalibrierte Winkel gehört in den Cache; Messwinkel bleiben flüchtig.
    naht=winkel==NeuWinkel?(vorlagen[h.id*Schnitte+schnitt]??=new Naht(quelle,winkel,schnitt)):new Naht(quelle,winkel,schnitt);
    huelle=new Vector3[naht.ordnung.Length];
    nahtSchnitt=schnitt;nahtWinkel=winkel;
    if(form!=null)UV1();
  }
  void UV1(){
   var l=new Vector3[BN+PN];
   Array.Copy(naht.feld,l,BN);Array.Copy(naht.pFeld,0,l,BN,PN);
   form.SetUVs(1,l);
 }
 // Nur für die Bandmessung (Vorher/Nachher): baut diese Bahn mit anderem Anfangswinkel neu, ohne Cache.
 internal void Anfang(float winkel){
   Waehle(h.schnitt,winkel);
   UV1();
 }
 public void Tick(Stoffanker anker){
   ausgabe.enabled=Sichtbar;
   if(!ausgabe.enabled)return;
    Waehle(h.schnitt,nahtWinkel);
   for(int a=0;a<pos.Length;a++)haut[a]=anker.Ort(naht.stich[a]);
   // Use one unchanged copy of the contact surface for both sides.
   // The centre tangent controls the pull direction, never the maximum
   // permissible height of the fabric above the hip.
   // Eine Richtung je Reihe: gleiche Seite wie die Nachbarreihe, über drei
   // Reihen geglättet, damit weder Kippen noch Entartung eine Lücke öffnen.
   for(int i=0;i<=V;i++){
     int m=i*R+U/2;
     var laengs=haut[Min(m+R,pos.Length-1-U/2)]-haut[Max(m-R,U/2)];
     var quer=haut[m+3]-haut[m-3];
     // Reihe i läuft vorn abwärts um den Steg nach hinten: laengs×quer zeigt außen.
     var r=Vector3.Cross(laengs,quer);
     if(!(r.sqrMagnitude>1e-14f))r=i>0?richtung[i-1]:Vector3.forward;
     r.Normalize();
     if(i==0?Vector3.Dot(r,Vector3.forward)<0:Vector3.Dot(r,richtung[i-1])<0)r=-r;
     richtung[i]=r;
   }
   for(int i=0;i<=V;i++){
     var g=richtung[i]*2f+richtung[Max(i-1,0)]+richtung[Min(i+1,V)];
     glatt[i]=g.sqrMagnitude>1e-14f?g.normalized:richtung[i];
   }
   for(int i=0;i<=V;i++){
     var n=glatt[i];
     float saum=SmoothStep(0,1,InverseLerp(0,6,Min(i,V-i)));
     for(int u=0;u<=U;u++){
       int a=i*R+u;
       float weit=Abs(2f*u/U-1);
       float luft=Lerp(.00092f,.00206f+.00018f*weit*weit,saum);
       // Bridge hollows. A curved panel may pull away from a concavity.
       // It must never be driven into a convex surface to flatten it.
       int s=Min(Min(u,U-u),3);
       float bogen=0;
       if(s>0)bogen=Max(0,Vector3.Dot((haut[a-s]+haut[a+s])*.5f-haut[a],n)*.74f);
       pos[a]=haut[a]+n*(luft+Min(bogen,.0026f));
     }
   }
   if(StoffKern.an){
      for(int i=0;i<huelle.Length;i++)huelle[i]=anker.Punkt(naht.ordnung[i]);
      StoffKern.Saum(naht.flaeche,huelle,haut,pos,R);
   }
   // Platte: Seite u→+x, Reihe i→+y der Ruhelage; quer×laengs zeigt auf der Vorderseite (+z) nach außen.
   for(int a=0;a<PN;a++)pHaut[a]=anker.Ort(naht.pStich[a]);
   for(int i=0;i<=PV;i++)for(int u=0;u<=PU;u++){
     int a=i*PR+u;
     var quer=pHaut[i*PR+Min(u+1,PU)]-pHaut[i*PR+Max(u-1,0)];
     var laengs=pHaut[Min(i+1,PV)*PR+u]-pHaut[Max(i-1,0)*PR+u];
     var n=Vector3.Cross(quer,laengs);
     if(n.sqrMagnitude>1e-14f){
       n.Normalize();
       var vorbild=u>0?plattN[a-1]:i>0?plattN[a-PR]:Vector3.forward;
       if(Vector3.Dot(n,vorbild)<0)n=-n;
     }else if(u>0)n=plattN[a-1];
     else if(i>0)n=plattN[a-PR];
     else n=richtung[0];
     plattN[a]=n;
     float bogen=0;
      if(u>0&&u<PU){
        var d=(pHaut[a-1]+pHaut[a+1])*.5f-pHaut[a];
        bogen=Max(bogen,Vector3.Dot(d,n)*.74f);
      }
      if(i>0&&i<PV){
        var d=(pHaut[a-PR]+pHaut[a+PR])*.5f-pHaut[a];
        bogen=Max(bogen,Vector3.Dot(d,n)*.74f);
      }
      gesamt[BN+a]=pHaut[a]+n*(PlatteAbstand+Clamp(bogen,0f,PlatteBogen));
   }
   Array.Copy(pos,gesamt,BN);
   form.vertices=gesamt;form.RecalculateNormals();form.RecalculateBounds();
 }
 // Unter dem getragenen Unterteil (Schärpe, lagen[1]) liegt keine Wäsche; Auswahl und Schnitt bleiben unberührt.
 bool Sichtbar=>h.futter.unten&&!h.lagen[1];
 public void Sicht(){if(!Sichtbar)ausgabe.enabled=false;}
 public void Dispose(){
   if(ausgabe)Daten.Entferne(ausgabe.gameObject);
   Daten.Entferne(form);
 }
}
}
