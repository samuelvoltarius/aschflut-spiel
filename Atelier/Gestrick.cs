using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using System.Collections.Generic;
using System;
namespace Aschflut {
// Elastic welt. Index 0 is the wearer's left, 1 the right. Material position
// evolves independently in twenty sectors. Project back onto the moving
// chart after changing height, instead of translating a rigid tube.
public sealed class Gestrick:IDisposable {
 public readonly Spielerin person;
 public readonly BeinAtlas atlas;
 internal readonly SkinnedMeshRenderer naegel;
 readonly Mesh nagellack=new Mesh();
 internal readonly List<Vector3> zehen=new List<Vector3>();
 void Nagelform(){
    naegel.BakeMesh(nagellack,true);nagellack.GetVertices(zehen);
    var mat=person.ort.worldToLocalMatrix*naegel.transform.localToWorldMatrix;
    for(int i=0;i<zehen.Count;i++)zehen[i]=mat.MultiplyPoint3x4(zehen[i]);
 }
 public readonly Bund[] seiten;
 public readonly Dictionary<SkinnedMeshRenderer,Netz> stoff=new Dictionary<SkinnedMeshRenderer,Netz>();
 static float Sanft(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
 public Gestrick(Spielerin h){
   person=h;atlas=new BeinAtlas(h);naegel=(SkinnedMeshRenderer)h.typ["Nägel"];nagellack.MarkDynamic();
   seiten=new[]{new Bund(this,0),new Bund(this,1)};
 }
 public static readonly bool Spur=Ablauf.Flag("--profiling");
 readonly double[] abschnitte=new double[10];long start;int anzahl;
 public void Zaehle(int i=0){
    if(!Spur)return;
    long zeit=System.Diagnostics.Stopwatch.GetTimestamp();
    if(i>0)abschnitte[i-1]+=(zeit-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
    start=zeit;
    if(i==10&&++anzahl%24==0){
      Ablauf.Log("Textilzeit ms · "+string.Join(" / ",Array.ConvertAll(abschnitte,x=>(x/24).ToString("F2"))));
      Array.Clear(abschnitte,0,abschnitte.Length);
    }
 }
 static readonly bool parallel=Environment.ProcessorCount>=4&&!Ablauf.Flag("--seriell");
 public void Tick(float dt,float arbeit){
    try{Beginnen(dt,arbeit);}finally{Abschliessen();}
 }
 public void Beginnen(float dt,float arbeit){
   Zaehle();
   bool aus=person.lagen[4];long z=Figurzeit.Los();if(aus)Nagelform();z=Figurzeit.Bis("E Strick Naegel backen",z);
   atlas.Tick(aus||person.lagen[1]||person.lagen[2]||person.lagen[3]);
   z=Figurzeit.Bis("E Strick Beinatlas",z);Zaehle(1);foreach(var b in seiten)b.Tick(dt,arbeit,aus);Figurzeit.Bis("E Strick Bund",z);
   if(aus)foreach(var b in seiten)b.Baender();
 }
 public void Abschliessen(){
   Zaehle();
   Exception erstes=null;
   foreach(var b in seiten){
     try{b.strumpf.Warten();}catch(Exception e){erstes??=e;}
     Zaehle(8);
     try{b.spitze.Warten();}catch(Exception e){erstes??=e;}
     Zaehle(9);
   }
   Zaehle(10);
   if(erstes!=null)throw erstes;
 }
 public void Sicht(){foreach(var o in stoff.Values)o.ausgabe.enabled=o.r.enabled;}
 public void Dispose(){foreach(var f in stoff.Values)f.Dispose();atlas.Dispose();Daten.Entferne(nagellack);}
 public sealed class Bund {
   const int N=20;
   public readonly int seite;
   public readonly string code;
   public readonly Netz spitze,strumpf,vorn,seiteClip;
   readonly Gestrick g;
   readonly Spielerin h;
   public readonly float[] weg=new float[N],tempo=new float[N],ziel=new float[N],start=new float[N];
   bool zieht;
   float sensor,last,lose,stoss;
   public float nass,gleiten,falten,zug,griff,streichen,bogen=.574f,spitzeFalte,hoehe,hautReibung=1;
   public Vector3 delta,naht;
   public int luecken;
   public Bund(Gestrick g,int id){
     this.g=g;h=g.person;seite=id;
     code=id==0?"l":"r";
     strumpf=new Netz(this,g,"Strumpf.",false);
     spitze=new Netz(this,g,"Spitzenband.",true);
     vorn=new Netz(this,g,"Vorderer Halter.",false,true);
     seiteClip=new Netz(this,g,"Seitlicher Halter.",false,true);
     Reset();
   }
   public void Reset(){
     Array.Clear(weg,0,N);Array.Clear(tempo,0,N);zieht=false;
     sensor=float.NaN;last=lose=stoss=gleiten=falten=zug=griff=streichen=spitzeFalte=hoehe=0;
     delta=naht=default;
   }
   public void Rutschen(float kraft=1){
     stoss=Max(stoss,kraft);lose=Max(lose,.217f*kraft);
   }
   public float Versatz(float u){
     float f=Repeat(u,1)*N;int j=FloorToInt(f);
     return LerpUnclamped(weg[j%N],weg[(j+1)%N],f-j);
   }
   public bool Punkt(float u,out Vector3 p){
     if(!g.atlas.Suche(seite,u,.862f-Versatz(u),out p,out var n))return false;
     p+=n*.00315f;return true;
   }
   void Simulation(float dt,float arbeit){
     var w=h.wetter.Strick;float y=h.rig.Lokal("thigh_"+code).y+h.rig.hoehe;
     float v=float.IsNaN(sensor)||dt>.092f?0:(y-sensor)/dt;
     float load=dt>.092f?0:Clamp((v-last)/dt,-16,26);
     sensor=y;last=v;
     nass=h.klima.teile[5*Klima.Breite+(seite==0?1:10)].stoff.voll;
     float halter=h.lagen[1]?2:0;
     if(griff>.33f&&!zieht)Array.Copy(weg,start,N);
     zieht=griff>.33f;
     int steps=Clamp(CeilToInt(dt*120-.00001f),1,24);float ds=Min(.2f,dt)/steps;
     for(int k=0;k<steps;k++){
       for(int i=0;i<N;i++){
         float phi=(i/(float)N-.5f)*(2*PI),seiteA=Sin(phi);
         float halt=halter*Pow(Max(0,Cos(phi-.135f)),6);
         float reibung=((lose>0?2.54f:12.68f)+halt*1.57f-arbeit*1.12f)*(1+.25f*nass)*(.88f+.12f*hautReibung)*w.reibung;
         float spann=(weg[(i+1)%N]+weg[(i+N-1)%N]-2*weg[i])*810*w.spannung/(.49f+.51f*w.dicke);
         float a=9.81f+.21f*load+spann-(72+halt*57)*weg[i];
         if(stoss>0)a+=stoss*(.112f+.051f*seiteA)/ds;
         if(zieht&&zug>0){
           float delay=.13f*(1-Cos(phi-.51f));
           float progress=Sanft(.005f+delay,.965f,zug);
           float rest=(.00124f+.0021f*(1-halt*.31f)+.0019f*seiteA*seiteA)*(1+.3f*nass);
           float pos=Lerp(start[i],Min(start[i],rest),progress);
           float speed=Clamp((pos-weg[i])*18,-.071f,.004f);
           a=(speed-tempo[i])*65+speed*(22+halt*6)+reibung*(float)Math.Tanh(speed*289);
         }
         float next=tempo[i]+a*ds;
         ziel[i]=Sign(next)*Max(0,Abs(next)-reibung*ds*(Abs(tempo[i])>.015f?.89f:1))*Exp(-ds*(22+halt*6));
       }
       for(int i=0;i<N;i++){
         float z=weg[i]+ziel[i]*ds;weg[i]=Clamp(z,0,.057f);tempo[i]=z==weg[i]?ziel[i]:0;
       }
       stoss=0;lose=Max(0,lose-ds);
     }
     gleiten=0;
     foreach(float d in weg){gleiten+=d/N;hoehe=Max(hoehe,d);}
     float mem=gleiten*(1-.27f*streichen);
     falten+=(mem-falten)*(1-Exp(-dt*(mem>falten?15:3.37f/(1+nass))));
   }
   public void Tick(float dt,float arbeit,bool sichtbar){
      strumpf.ausgabe.enabled=spitze.ausgabe.enabled=sichtbar;
      vorn.ausgabe.enabled=seiteClip.ausgabe.enabled=sichtbar&&h.lagen[1];
      if(!sichtbar){if(gleiten>0||griff>0)Reset();return;}
      if(dt>0)Simulation(dt,arbeit);
      delta=default;luecken=0;
      h.pflege?.Greife(this);
      if(griff>.001f&&Punkt(bogen,out naht)){
        var r=h.rig;var finger=.5f*(r.Lokal("index_03_"+code)+r.Lokal("thumb_03_"+code))+Vector3.up*r.hoehe;
        if(h.pflege!=null&&h.pflege.job==Pflege.Typ.Bund&&h.pflege.seite==seite)finger=h.pflege.Griff(seite);
        delta=Vector3.ClampMagnitude(finger-naht,.028f)*griff;
      }
      g.Zaehle(2);strumpf.Setzen();g.Zaehle(3);
   }
   public void Baender(){
      spitze.Setzen();g.Zaehle(4);
      if(vorn.ausgabe.enabled){vorn.Setzen();seiteClip.Setzen();g.Zaehle(5);}
   }
 }
 public sealed class Netz:IDisposable {
   public readonly SkinnedMeshRenderer r;
   public readonly MeshRenderer ausgabe;
   public readonly Mesh form;
   readonly List<Vector3> rv=new List<Vector3>();
   readonly List<Vector3> position,richtung;
   readonly Vector3[] punkte,normalen;
   internal Vector3[] Kontaktpunkte=>punkte;
   readonly Bund band;
   readonly Gestrick g;
   readonly bool rand,halter;
   readonly float[] dicke;
   readonly Fusskappe socke;
   public struct Knoten {public int nr,id;public float u,y,anteil,mix;}
   readonly Knoten[] pins;
   static readonly Dictionary<Mesh,Knoten[]> refs=new Dictionary<Mesh,Knoten[]>();
   public Netz(Bund b,Gestrick g,string key,bool istRand,bool istHalter=false){
     halter=istHalter;
     this.g=g;band=b;rand=istRand;
     r=(SkinnedMeshRenderer)g.person.typ[key+b.code];
     var m=r.sharedMesh;m.GetUVs(1,rv);r.forceRenderingOff=true;g.stoff.Add(r,this);
     var obj=Daten.Gruppe("Passform "+r.name,r.transform);
     form=new Mesh{name="Strick "+r.name};form.MarkDynamic();
     if(!halter&&!rand)socke=new Fusskappe(g,b.seite,r,m,rv,form);
     punkte=new Vector3[rv.Count];normalen=new Vector3[rv.Count];
     position=new List<Vector3>(rv.Count);richtung=new List<Vector3>(rv.Count);
     obj.AddComponent<MeshFilter>().sharedMesh=form;ausgabe=obj.AddComponent<MeshRenderer>();
     ausgabe.sharedMaterials=r.sharedMaterials;ausgabe.shadowCastingMode=ShadowCastingMode.Off;
     ausgabe.lightProbeUsage=LightProbeUsage.Off;ausgabe.reflectionProbeUsage=ReflectionProbeUsage.Off;
     if(halter){
       dicke=new float[rv.Count];
       for(int i=0;i<m.subMeshCount;i++){
         float lage=ausgabe.sharedMaterials[i].name=="leather"?.00472f:.00677f;
         foreach(int k in m.GetIndices(i))dicke[k]=lage;
       }
       // Unter dem Halter liegt das Innenteil: gleicher Hub wie beim Netz selbst.
       if(Abdeckung.Hub(m) is float[] hub)for(int k=0;k<dicke.Length;k++)dicke[k]+=hub[k];
       pins=new Knoten[rv.Count];
       for(int k=0;k<rv.Count;k++){
         var p=rv[k];pins[k]=new Knoten{u=BeinAtlas.U(p),y=p.y,anteil=Sanft(.066f,.094f,Abs(p.x))*Sanft(1.088f,.989f,p.y),mix=dicke[k]};
       }
       return;
     }
     if(!refs.TryGetValue(m,out var nodes)){
       var table=new List<Knoten>();int misses=0;
       for(int i=0;i<(socke?.beginn??rv.Count);i++){
         var p=rv[i];
         int num=rand?-1:g.atlas.Nah(p);
         if(num<0&&!rand)misses++;
         table.Add(new Knoten{nr=i,id=num,u=BeinAtlas.U(p),y=p.y,anteil=rand?1:Sanft(.621f,.792f,p.y),mix=1});
       }
       refs[m]=nodes=table.ToArray();
       if(Ablauf.Test)Ablauf.Log($"Maschen {r.name} · {table.Count} / {misses} ohne Bindung");
     }
     pins=nodes;
   }
   void HalterAnlegen(Matrix4x4 mat,BeinAtlas atlas){
     // The tabs keep their own embossed thickness. Interpolate the slip
     // from the moving welt to zero at the belt, in material space.
     var inv=mat.inverse;
     if(StoffKern.an){
       var state=new StoffKern.Info{side=band.seite,count=rv.Count,N=20,arc=band.bogen,delta=band.delta,inv=mat,rot=inv};
       position.CopyTo(punkte);StoffKern.Lasche(ref state,pins,band.weg,atlas,punkte);
       form.SetVertices(punkte);form.SetUVs(1,rv);form.RecalculateNormals();form.RecalculateBounds();
       return;
     }
     for(int k=0;k<rv.Count;k++){
       Vector3 p=rv[k];float u=BeinAtlas.U(p);
       float dy=band.Versatz(u)*Sanft(1.071f,.868f,p.y);
       if(!atlas.Suche(band.seite,u,p.y-dy,out var pt,out var n))continue;
       float anteil=Sanft(.066f,.094f,Abs(p.x))*Sanft(1.088f,.989f,p.y);
       Vector3 v=inv.MultiplyPoint3x4(position[k]),w=v-pt;
       float d=Vector3.Dot(w,n),ersatz=dicke[k];
       float slide=.161f*Sanft(.017f,.0002f,dy);
       Vector3 q=pt+slide*(w-d*n)+(ersatz+Clamp(d-ersatz,-.00015f,.00044f))*n;
       var transfer=Sanft(.063f,.006f,Abs(BeinAtlas.Kurz(u-band.bogen)))*Sanft(.966f,.868f,p.y);
       q+=transfer*(band.delta-n*Min(0,Vector3.Dot(band.delta,n)));
       position[k]=mat.MultiplyPoint3x4(Vector3.LerpUnclamped(v,q,anteil));
     }
     form.SetVertices(position);form.SetUVs(1,rv);form.RecalculateNormals();form.RecalculateBounds();
   }
   // Only the pinned numeric arrays go to the CPU pool. Read Unity
   // transforms here, then join in this same frame before updating meshes.
   StoffKern.Info zustand;
   Matrix4x4 invers;
   bool pruefe,offen;
   Exception fehler;
   int luecken;
   readonly System.Threading.AutoResetEvent bereit=new System.Threading.AutoResetEvent(false);
   static readonly System.Threading.WaitCallback arbeite=obj=>((Netz)obj).Rechne();
   void Rechne(){
     try{
       var atlas=g.atlas;
       luecken=StoffKern.AschMaschen(ref zustand,pins,band.weg,atlas.keys,atlas.netz,atlas.ort,atlas.normal,punkte,normalen);
       if(luecken<0)throw new InvalidOperationException("Abweichende Gewebegröße");
       socke?.Spannen(punkte,normalen);
       if(pruefe)StoffKern.Kontakt(atlas.patella[zustand.side],atlas.ort,pins,punkte,zustand.inv,invers);
     }catch(Exception e){fehler=e;}
     finally{bereit.Set();}
   }
   internal void Warten(){
     if(!offen)return;
     bereit.WaitOne();offen=false;
     if(fehler!=null)throw new InvalidOperationException("Strickberechnung",fehler);
     band.luecken+=luecken;band.spitzeFalte=Max(band.spitzeFalte,zustand.peak);
     form.SetVertices(punkte,0,punkte.Length,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
     form.SetNormals(normalen);form.SetUVs(1,rv);form.RecalculateBounds();
   }
   public void Setzen(){
     if(socke==null||!StoffKern.an){
       if(socke==null)r.BakeMesh(form,true);
       form.GetVertices(position);form.GetNormals(richtung);
       while(richtung.Count<position.Count)richtung.Add(Vector3.up);
     }
     var mat=r.transform.worldToLocalMatrix*g.person.ort.localToWorldMatrix;
     g.Zaehle(6);if(halter){HalterAnlegen(mat,g.atlas);g.Zaehle(7);return;}
     var nm=mat.inverse.transpose;
     var atlas=g.atlas;var id=band.seite;float sideSign=id==0?1:-1;
     float stoff=Clamp(g.person.wetter.Strick.dicke,.4f,1.93f);
     socke?.Bereit(mat,stoff);
     bool slip=band.gleiten>.000009f||band.falten>.000027f||band.griff>.001f;
     Vector3 axis=Vector3.up;
     if(slip){
       var rig=g.person.rig;
       axis=(rig.Lokal("thigh_"+band.code)-rig.Lokal("calf_"+band.code)).normalized;
     }
     if(StoffKern.an){
       var state=new StoffKern.Info{
         side=id,lace=rand?1:0,count=pins.Length,N=20,limit=punkte.Length,
         thickness=stoff,slip=slip?1:0,memory=band.falten,wet=band.nass,
         stroke=band.streichen,arc=band.bogen,peak=band.spitzeFalte,
         delta=band.delta,axis=axis,inv=mat,rot=nm
       };
       if(socke==null){position.CopyTo(punkte);richtung.CopyTo(normalen);}
       zustand=state;
       pruefe=false;
       if(!rand){
         var rg=g.person.rig;
         Vector3 m=rg.Lokal("calf_"+band.code),u=rg.Lokal("thigh_"+band.code)-m,v=rg.Lokal("foot_"+band.code)-m;
         pruefe=Vector3.Dot(u.normalized,v.normalized)>-.911f;
         if(pruefe)invers=mat.inverse;
       }
       fehler=null;
       if(parallel&&System.Threading.ThreadPool.QueueUserWorkItem(arbeite,this)){offen=true;return;}
       Rechne();offen=true;Warten();
       return;
     }
     foreach(var q in pins){
       float d=slip&&q.anteil>0?band.Versatz(q.u)*q.anteil:0;
       Vector3 p,n;
       if(q.id<0||d>.000003f){
         if(!atlas.Suche(id,q.u,q.y-d,out p,out n)){
           band.luecken++;
           if(q.id<0)continue;
           p=atlas.ort[q.id];n=atlas.normal[q.id];
         }
       }else{p=atlas.ort[q.id];n=atlas.normal[q.id];}
       float mass=rand?.00305f:.00082f;
       float distance=mass*(.59f+.41f*stoff);
       float tug=0;Vector3 normal=n;
       if(slip&&q.anteil>0){
         float offset=.697f+.256f*(q.y-.66f)+.016f*Sin(q.u*4*PI+sideSign*.58f);
         float slack=Max(d,band.falten*q.anteil*.73f);
         float gather=Sanft(.0004f,.043f,slack)*Exp(-Pow(q.y-offset,2)/.0027f)
           *(1-.39f*band.nass)*(1-.28f*band.streichen*Sanft(.077f,.024f,Abs(BeinAtlas.Kurz(q.u-.62f))));
         float wave=(q.y-d*.76f)*181+2.68f*Sin(4*PI*q.u+sideSign*.41f)+.89f*Sin(22*q.u+43*q.y);
         float fold=.5f+.5f*Cos(wave);
         float lift=(rand?.00131f:.00042f+.00483f*fold*fold)*gather;
         distance+=lift;band.spitzeFalte=Max(band.spitzeFalte,lift);
         if(!rand)normal=(n+axis*(.89f*Sin(wave)*fold*gather)).normalized;
         tug=Sanft(.063f,.006f,Abs(BeinAtlas.Kurz(q.u-band.bogen)))*Sanft(.786f,.855f,q.y);
       }
       var z=p+n*distance+tug*(band.delta-n*Min(0,Vector3.Dot(band.delta,n)));
       int k=q.nr;
       position[k]=Vector3.LerpUnclamped(position[k],mat.MultiplyPoint3x4(z),q.mix);
       richtung[k]=Vector3.LerpUnclamped(richtung[k],nm.MultiplyVector(normal).normalized,q.mix);
     }
     if(socke!=null){
        position.CopyTo(punkte);richtung.CopyTo(normalen);socke.Spannen(punkte,normalen);
        form.vertices=punkte;form.normals=normalen;
     }else{form.SetVertices(position);form.SetNormals(richtung);}
     form.SetUVs(1,rv);form.RecalculateBounds();
   }
   public void Dispose(){
     Warten();bereit.Dispose();
     if(r)r.forceRenderingOff=false;
     if(ausgabe)Daten.Entferne(ausgabe.gameObject);
     Daten.Entferne(form);
   }
 }
}
}
