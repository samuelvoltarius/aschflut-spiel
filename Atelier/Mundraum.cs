using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Sampled in recording time, independent of the age of an animation or a scene.
// The consonant seals and jaw opening are separate from emotional expression.
internal readonly struct Laut {
   readonly float[] spur;readonly int a,b;readonly float u;
   public const int Spalten=11;
   static readonly Dictionary<string,float[]> saetze=new Dictionary<string,float[]>();
   static Laut(){
      Lies("Lautspur.bin",5);
      if(File.Exists(Mass.Pfad("Lautspur-eigen.bin")))Lies("Lautspur-eigen.bin",1); // Stimmen eigener Figuren, tools/charakter/lautspur.py
   }
   static void Lies(string datei,int mindestens){
      using var bin=new BinaryReader(File.OpenRead(Mass.Pfad(datei)));
      var n=bin.ReadInt32();
      if(n<mindestens||n>25000||bin.ReadInt32()!=Spalten||bin.ReadInt32()!=100)throw new InvalidDataException("Sprachmerkmale");
      for(int i=0;i<n;i++){
         var name=Encoding.UTF8.GetString(bin.ReadBytes(bin.ReadByte()));int zeilen=bin.ReadInt32();
         if(zeilen<1||zeilen>90000)throw new InvalidDataException("Dauer der Tonspur");
         var f=new float[Spalten*zeilen];var bytes=bin.ReadBytes(4*f.Length);
         Buffer.BlockCopy(bytes,0,f,0,4*f.Length);
         saetze.Add(name,f);
      }
      if(bin.BaseStream.Position!=bin.BaseStream.Length)throw new InvalidDataException("Sprachdaten");
   }
   public static int Anzahl=>saetze.Count;
   public bool Sprache=>spur!=null;
   public Laut(string name,float zeit){
      this=default;
      if(name==null||zeit<0||!saetze.TryGetValue(name,out var f))return;
      float i=zeit*100;
      if(i>=f.Length/Spalten)return;
      spur=f;a=FloorToInt(i)*Spalten;b=Min(a+Spalten,f.Length-Spalten);u=i-Floor(i);
   }
   public float this[int k]=>spur==null?0:LerpUnclamped(spur[a+k],spur[b+k],u);
   public void Lippen(float[] f,float anteil,bool lachen){
      if(!Sprache||anteil<=0)return;
      float froh=(f[1]+f[12])*.5f,zu=this[3],luft=this[10];
      f[7]=Lerp(f[7],.914f*this[0]+(lachen?.09f:.028f)*froh*(1-zu*1.871f),anteil);
      f[9]=Lerp(f[9],this[5]*.848f+.13f*froh,anteil);
      f[10]=Lerp(f[10],.069f*this[2],anteil);
      f[13]=Lerp(f[13],zu,anteil);
      f[14]=Lerp(f[14],this[1]+.048f*froh,anteil);
      f[15]=Lerp(f[15],this[2],anteil);
      f[16]=Lerp(f[16],this[4],anteil);
      f[17]=Lerp(f[17],.067f*f[3]+.144f*luft+.198f*froh,anteil);
      float r=1-anteil*(.278f*this[2]+.32f*zu);
      f[1]*=r;f[12]*=r;
   }
   public static float Tonhoehe(int id,bool lachen)=>id==0?(lachen?.91f:.937f):id==2?(lachen?1.043f:1.068f):1;
   public static string Aufnahme(int id,bool lachen)=>lachen?"lyra-2":id==1?"lyra-1":"lyra-5";
 }
 internal static class Mundraum {
   // Four additive targets in the bind pose. The tongue is weighted to
   // the mandible. Its root trails the jaw and its tip lifts independently.
   // Preserve the original index order, UV sets, bind poses and bone weights.
   public const int Formen=5;
   public static void Zunge(Mesh mesh,Vector3[] basis,Vector3[] modell,Matrix4x4 mat){
      if(mesh.blendShapeCount==Formen)return;
      if(mesh.blendShapeCount!=0)throw new InvalidDataException("Unerwartete Zungenformen");
      var rueck=mat.inverse;
      int n=basis.Length;var hub=new Vector3[Formen][];
      for(int i=0;i<Formen;i++)hub[i]=new Vector3[n];
      float vorn=float.MinValue,hinten=float.MaxValue,oben=float.MinValue,unten=float.MaxValue;
      foreach(var p in modell){vorn=Max(vorn,p.z);hinten=Min(hinten,p.z);oben=Max(oben,p.y);unten=Min(unten,p.y);}
      float mitte=.5f*(oben+unten);
      for(int j=0;j<n;j++){
         var p=modell[j];
         float v=InverseLerp(hinten,vorn,p.z),x=p.x*1000;
         float r=(p.y-mitte)/Max(.001f,oben-unten)*2;
         float s=SmoothStep(0,1,InverseLerp(.50f,1,v));
         float spitze=s*Exp(-x*x/222);
         float blatt=Exp(-19*(v-.61f)*(v-.61f)-x*x/394);
         float ruecken=Exp(-10*(v-.23f)*(v-.23f)-x*x/468);
         float rinne=Exp(-x*x/13)*Max(0,r);
         // The initial sphere lay inside the dental arc. Keep an actual
         // gap on the lingual side of the lower incisors at full extension.
         p.z-=.00436f+.000004f*x*x-.0023f*(v-.7f);
         p.y+=.001f*(.92f*(.5f-v)+.71f*r-.44f*rinne);
         p.x*=.917f-.078f*s;
         basis[j]=rueck.MultiplyPoint3x4(p);
         Vector3 delta(float a,float b,float c)=>rueck.MultiplyVector(new Vector3(a,b,c)*.001f);
         hub[0][j]=delta(-.054f*x*spitze,8.35f*spitze,(.733f-.66f*r)*spitze);
         hub[1][j]=delta(-.029f*x*blatt,4.06f*blatt-.82f*rinne,.37f*blatt);
         hub[2][j]=delta(-.028f*x*ruecken,5.25f*ruecken,-2.14f*(.29f+.71f*ruecken));
         hub[3][j]=delta(.031f*x,1.12f*blatt-1.42f*rinne,.19f*blatt);
         hub[4][j]=delta(0,2.25f*(1-v)+1.9f*spitze,-.44f*v);
      }
      mesh.vertices=basis;mesh.RecalculateNormals();
      var refn=mesh.normals;var temp=new Vector3[n];
      var norm=new Vector3[Formen][];
      for(int i=0;i<Formen;i++){
         for(int j=0;j<n;j++)temp[j]=basis[j]+hub[i][j];
         mesh.vertices=temp;mesh.RecalculateNormals();
         var m=norm[i]=mesh.normals;
         for(int j=0;j<n;j++)m[j]-=refn[j];
      }
      mesh.vertices=basis;mesh.normals=refn;
      var titel=new[]{"Spitze","Blatt","Rücken","Mittelrinne","Nachführung"};
      for(int j=0;j<Formen;j++)mesh.AddBlendShapeFrame("Zunge · "+titel[j],100,hub[j],norm[j],null);
   }
   public static void Stellen(SkinnedMeshRenderer z,Laut ton,float offen,float gewicht=1){
      if(!z)return;
      void Anteil(int k,float v)=>z.SetBlendShapeWeight(k,100*Clamp01(v));
      Anteil(0,ton[6]*gewicht);Anteil(1,ton[7]*gewicht);Anteil(2,ton[8]*gewicht);
      Anteil(3,ton[9]*gewicht);Anteil(4,offen);
   }
 }
 public sealed partial class Skelett {
    internal SkinnedMeshRenderer zunge;
    internal float tonzeit=-1;
    internal Laut laut;
    internal float sprechanteil;
    internal int schauspielerin;
    void FormenSprache(bool lachen,float mix){
       float n=tonzeit<0?t*Laut.Tonhoehe(schauspielerin,lachen):tonzeit;
       laut=new Laut(Laut.Aufnahme(schauspielerin,lachen),n);
       sprechanteil=SmoothStep(0,1,InverseLerp(0,.068f,t))*SmoothStep(0,1,InverseLerp(lachen?1.911f:2.194f,lachen?1.78f:2.029f,n));
       float alt=formen[7];laut.Lippen(formen,sprechanteil,lachen);
       int k=mass.nr["mandible"];
       drehung[k]*=Quaternion.AngleAxis((formen[7]-alt)*.114f*Rad2Deg,Vector3.right);
       if(!lachen){
          float interesse=verfolgen?1-SmoothStep(0,1,InverseLerp(.86f,1.47f,Abs(schau))):0;
          float y=Clamp(neigung,-.38f,.51f)*Rad2Deg*interesse;
          float x=Clamp(schau,-.51f,.51f)*Rad2Deg*interesse;
          var d=Quaternion.Euler(-2.87f-.47f*y,-.549f*x,1.152f*Sin(t*2.7f));
          DreheUm(mass.nr["neck_01"],Quaternion.SlerpUnclamped(Quaternion.identity,d,mix*.38f));
          DreheUm(kopf,Quaternion.SlerpUnclamped(Quaternion.identity,d,mix*.62f));
          werte[3]=Lerp(werte[3],.000072f*x,mix*interesse*.82f);
          werte[4]=Lerp(werte[4],.000041f*y,mix*interesse*.79f);
       }
    }
 }
}
