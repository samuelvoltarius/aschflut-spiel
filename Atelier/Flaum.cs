using System;
using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
namespace Aschflut {
// Original triangular root links expanded into 20 expression displacements per fibre.
// Both parts live in head space. A hair keeps its relative shape as its root moves.
public sealed class Flaum : IDisposable {
 const int Anteile=4;
 readonly Material mat;
 readonly GraphicsBuffer[] feld=new GraphicsBuffer[Anteile];
 readonly MaterialPropertyBlock[] werte=new MaterialPropertyBlock[Anteile];
 readonly Vector4[] gesicht=new Vector4[5];
 readonly int[] anzahl=new int[Anteile],schritte=new int[Anteile];
 public bool aktiv=true;
 public Flaum(Spielerin h):this(h.id){}
 // form: Lage der Punkte am eigenen Kopf (Gelenkraum); ton: eigene Farbe der Brauen.
 public Flaum(int welche,Func<Vector3[],Vector3[]> form=null,Color? ton=null){
   mat=new Material(Daten.Effekt("Flaum")){name="Porträtfasern"};
   using(var leser=new BinaryReader(File.OpenRead(Mass.Pfad("Flaum"+welche+".bin")))){
    // Each group contains one linear delta for every root after the Teint records.
    int basis=Kopfform.Datenfeld(welche).Length-6*(int)(new FileInfo(Mass.Pfad("Teint"+welche+".bin")).Length/32);
    int rest=basis/3;
    for(int j=0;j<2;j++){
     int n=anzahl[j]=leser.ReadInt32(),k=schritte[j]=leser.ReadInt32();
     if(n<100||n>50000||k!=(j==0?8:4))throw new InvalidDataException("Schicht "+j);
     int m=n*(k+21);
     var raw=new Vector3[m];
     byte[] b=leser.ReadBytes(12*m);
     if(b.Length!=12*m)throw new EndOfStreamException();
     var data=new float[m*3];
     Buffer.BlockCopy(b,0,data,0,b.Length);
     for(int i=0;i<m;i++)raw[i]=Daten.V(data,i*3);
     Kopfform.Faserwurzeln(raw,welche,rest,n,k);rest-=n;
     for(int i=0;i<n;i++){int a=i*(k+21);if(ton.HasValue&&j==0)raw[a]=new Vector3(ton.Value.r,ton.Value.g,ton.Value.b);}
     if(form!=null){var fuss=new Vector3[n];for(int i=0;i<n;i++)fuss[i]=raw[i*(k+21)+1];var ziel=form(fuss);for(int i=0;i<n;i++)for(int o=1;o<=k;o++)raw[i*(k+21)+o]+=ziel[i]-fuss[i];}
     var puff=feld[j]=new GraphicsBuffer(GraphicsBuffer.Target.Structured,m,12);puff.SetData(raw);
     var p=werte[j]=new MaterialPropertyBlock();
     p.SetBuffer("_Fasern",puff);p.SetInt("_Knoten",k);p.SetFloat("_Deckung",j==0?.402f:.079f);
    }
    if(rest!=0)throw new InvalidDataException("Unzugeordnete Gesichtshaare");
    for(int j=2;j<4;j++){
     int n=anzahl[j]=leser.ReadInt32(),k=schritte[j]=leser.ReadInt32();
     if(n!=(j==2?2:166)||k!=(j==2?69:7))throw new InvalidDataException("Lidtopologie");
     var raw=new Vector4[n*k*3];
     for(int i=0;i<raw.Length;i++)raw[i]=new Vector4(leser.ReadSingle(),leser.ReadSingle(),leser.ReadSingle(),leser.ReadSingle());
     if(form!=null){
      var q=new Vector3[raw.Length];for(int i=0;i<q.Length;i++)q[i]=i%3==0?(Vector3)raw[i]:(Vector3)raw[i-i%3]+(Vector3)raw[i];q=form(q);
      for(int i=0;i<q.Length;i++){var d=i%3==0?q[i]:q[i]-q[i-i%3];raw[i]=new Vector4(d.x,d.y,d.z,raw[i].w);}
     }
     var puff=feld[j]=new GraphicsBuffer(GraphicsBuffer.Target.Structured,raw.Length,16);
     puff.SetData(raw);
     var p=werte[j]=new MaterialPropertyBlock();
     p.SetBuffer("_Pfad",puff);p.SetInt("_Knoten",k);
    }
    if(leser.BaseStream.Position!=leser.BaseStream.Length)throw new InvalidDataException("Zusätzliche Haargruppe");
   }
   if(Ablauf.Test)Ablauf.Log($"Feine Haare {welche} · {anzahl[0]} Brauen und Wimpern · {anzahl[1]} Flaum");
 }
 public void Zeichne(Spielerin h,CommandBuffer plan,float feldhoehe){
   if(feldhoehe>3.74f||h.muskeln.zeigen)return;
   Zeichne(h.rig,plan,feldhoehe,h.rig.KopfMass);
 }
 public void Zeichne(Skelett r,CommandBuffer plan,float feldhoehe,float faktor){
   if(feldhoehe>3.74f||!Messstufen.An("flaum"))return;
   var f=r.formen;
   for(int i=0;i<5;i++)gesicht[i]=new Vector4(f[i*4],f[i*4+1],f[i*4+2],f[i*4+3]);
   var matrix=Matrix4x4.TRS(r.Kopf,r.KopfQ,r.pivot.lossyScale*faktor);
   for(int j=2;j<4;j++){
     var p=werte[j];p.SetVector("_Lid",new Vector4(f[0],f[6],faktor*r.pivot.lossyScale.x,0));p.SetMatrix("_Sitz",matrix);
     plan.DrawProcedural(Matrix4x4.identity,mat,1,MeshTopology.Triangles,(schritte[j]-1)*6,anzahl[j],p);
   }
   if(!aktiv)return;
   for(int j=0;j<2;j++){
     float ziel=j==0?2.88f:1.04f;
     if(feldhoehe>=ziel)continue;
     var p=werte[j];
     p.SetFloat("_Anteil",1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(ziel*.44f,ziel,feldhoehe)));
     p.SetVectorArray("_Mimik",gesicht);p.SetMatrix("_Sitz",matrix);
     plan.DrawProcedural(Matrix4x4.identity,mat,0,MeshTopology.Triangles,(schritte[j]/2-1)*6,anzahl[j],p);
   }
 }
 internal void Form(float an)=>mat.SetFloat("_Form",an);
 public void Dispose(){
   foreach(var p in feld)p?.Dispose();
   Daten.Entferne(mat);
 }
}
}
