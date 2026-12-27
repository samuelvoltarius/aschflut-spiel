using System;
using UnityEngine;
using System.Runtime.InteropServices;
namespace Aschflut {
// Value arrays only. The plug-in keeps no pointers beyond the call. The reference path also runs on non-Windows editor platforms.
internal static class StoffKern {
 const string Name="AschGewebe";
 [StructLayout(LayoutKind.Sequential)] public struct B {
    public int i,j,k,l;public float a,b,c,d;
    public B(BoneWeight w){
      i=w.boneIndex0;j=w.boneIndex1;k=w.boneIndex2;l=w.boneIndex3;
      a=w.weight0;b=w.weight1;c=w.weight2;d=w.weight3;
    }
 }
 [StructLayout(LayoutKind.Sequential)] public struct Info {
   public int side,lace,count,N,limit;
   public float thickness,slip,memory,wet,stroke,arc,peak;
   public Vector3 delta,axis;
   public Matrix4x4 inv,rot;
 }
 [DllImport(Name)] static extern int AschGewebeVersion();
 [DllImport(Name,EntryPoint="AschForme")] static extern int Form(int start,int end,int bones,IntPtr m,IntPtr w,IntPtr p,IntPtr n,IntPtr pos,IntPtr normal);
 [DllImport(Name,EntryPoint="AschNormale")] static extern void Feld(int n,int faces,IntPtr tri,IntPtr rest,IntPtr p,IntPtr normal,IntPtr tmp);
 [DllImport(Name,EntryPoint="AschMaschen")] static extern int Netz(ref Info info,IntPtr pins,IntPtr drift,IntPtr keys,IntPtr tri,IntPtr p,IntPtr n,IntPtr pos,IntPtr normals);
 // Pin the contiguous spans only during the call. Marshalling each struct
 // individually here costs more than all skin matrices and chart queries.
 [ThreadStatic] static GCHandle[] handles;
 [ThreadStatic] static int count;
 static IntPtr Zeiger(Array a){
   handles??=new GCHandle[12];
   var h=GCHandle.Alloc(a,GCHandleType.Pinned);
   handles[count++]=h;
   return h.AddrOfPinnedObject();
 }
 static void Freigeben(){while(count>0)handles[--count].Free();}
 public static int AschForme(int start,int end,int bones,Matrix4x4[] m,B[] bind,Vector3[] basis,Vector3[] dir,Vector3[] points,Vector3[] normals){
    try{return Form(start,end,bones,Zeiger(m),Zeiger(bind),Zeiger(basis),Zeiger(dir),Zeiger(points),Zeiger(normals));}
    finally{Freigeben();}
 }
 public static void AschNormale(int n,int faces,int[] tri,Vector3[] rest,Vector3[] p,Vector3[] normal,Vector3[] tmp){
    try{Feld(n,faces,Zeiger(tri),Zeiger(rest),Zeiger(p),Zeiger(normal),Zeiger(tmp));}
    finally{Freigeben();}
 }
 public static int AschMaschen(ref Info info,Gestrick.Netz.Knoten[] knoten,float[] drift,int[] keys,BeinAtlas.Dreieck[] tris,
    Vector3[] p,Vector3[] n,Vector3[] position,Vector3[] richtung){
    try{return Netz(ref info,Zeiger(knoten),Zeiger(drift),Zeiger(keys),Zeiger(tris),Zeiger(p),Zeiger(n),Zeiger(position),Zeiger(richtung));}
    finally{Freigeben();}
 }
 [DllImport(Name)] static extern int AschKontakt(int len,IntPtr tri,IntPtr p,int count,IntPtr pin,IntPtr pos,ref Matrix4x4 mat,ref Matrix4x4 inv);
 public static int Kontakt(int[] flaeche,Vector3[] ort,Gestrick.Netz.Knoten[] knoten,Vector3[] stoff,Matrix4x4 mat,Matrix4x4 inv){
   try{return AschKontakt(flaeche.Length,Zeiger(flaeche),Zeiger(ort),knoten.Length,Zeiger(knoten),Zeiger(stoff),ref inv,ref mat);}
   finally{Freigeben();}
 }

 [DllImport(Name)] static extern int AschLasche(ref Info info,IntPtr pins,IntPtr drift,IntPtr keys,IntPtr tri,IntPtr p,IntPtr n,IntPtr pos);
 public static void Lasche(ref Info info,Gestrick.Netz.Knoten[] knoten,float[] drift,BeinAtlas atlas,Vector3[] pos){
    try{
       if(AschLasche(ref info,Zeiger(knoten),Zeiger(drift),Zeiger(atlas.keys),Zeiger(atlas.netz),Zeiger(atlas.ort),Zeiger(atlas.normal),Zeiger(pos))!=0)
         throw new InvalidOperationException("Bindung der Halter");
    }finally{Freigeben();}
 }
 [StructLayout(LayoutKind.Sequential)] internal struct Bett{
    public int n;public float dz,z0,s,hinten,vorn;
    public Vector3 offset;public Matrix4x4 mat;
 }
 [DllImport(Name)] static extern void AschAuflage(ref Bett b,IntPtr points,int count,IntPtr profil,IntPtr abstand);
 public static void Auflage(ref Bett b,Vector3[] points,float[] profil,float[] abstand){
    try{AschAuflage(ref b,Zeiger(points),points.Length,Zeiger(profil),Zeiger(abstand));}
    finally{Freigeben();}
 }
 [StructLayout(LayoutKind.Sequential)] struct Knie{
    public IntPtr m,w,rest,index,p,n,form,basis,ziel;
 }
 [DllImport(Name)] static extern void AschBeuge(ref Knie k,int end,ref BeinAtlas.Gelenk links,ref BeinAtlas.Gelenk rechts,int licht);
 public static void Beuge(BeinAtlas.Gelenk links,BeinAtlas.Gelenk rechts,bool licht,Matrix4x4[] m,B[] w,int[] index,BeinAtlas a,Vector3[] form,Vector3[] basis,Vector3[] ziel,bool spann=false){
    try{
       var k=new Knie{m=Zeiger(m),w=Zeiger(w),rest=Zeiger(a.rest),index=Zeiger(index),p=Zeiger(a.ort),n=Zeiger(a.normal),form=Zeiger(form),basis=Zeiger(basis),ziel=Zeiger(ziel)};
       AschBeuge(ref k,index.Length,ref links,ref rechts,licht?(spann?2:1):0);
    }finally{Freigeben();}
 }
 [DllImport(Name)] static extern void AschDehnen(int count,IntPtr links,IntPtr pts,IntPtr mass,IntPtr wet,IntPtr ice,float h2,float tension,int pass);
 public static void Dehnen(Gewebe.Bahn.Bindung[] band,Vector3[] p,float[] inv,float[] wet,float[] ice,float h2,float zug,int pass){
    try{AschDehnen(band.Length,Zeiger(band),Zeiger(p),Zeiger(inv),Zeiger(wet),Zeiger(ice),h2,zug,pass);}
    finally{Freigeben();}
 }
 [StructLayout(LayoutKind.Sequential)] internal struct Huelleninfo{
    public int nx,ny,kind;
    public float height,hip,kl,kr,fl,fr;
 }
 [DllImport(Name)] static extern void AschHuellen(ref Huelleninfo info,int k,IntPtr shapes,int n,IntPtr points,IntPtr mass);
 public static void Huellen(Huelleninfo info,int k,Gewebe.Kapsel[] shapes,Vector3[] p,float[] inv){
    try{AschHuellen(ref info,k,Zeiger(shapes),p.Length,Zeiger(p),Zeiger(inv));}
    finally{Freigeben();}
 }
 [DllImport(Name)] static extern void AschBeinkontakt(int start,int count,IntPtr pts,float dist,IntPtr grid,IntPtr next,IntPtr p,IntPtr n,IntPtr weights);
 public static void Beinkontakt(int start,Vector3[] pts,float dist,int[] grid,int[] next,Vector3[] p,Vector3[] n,float[] inv){
    try{AschBeinkontakt(start,pts.Length,Zeiger(pts),dist,Zeiger(grid),Zeiger(next),Zeiger(p),Zeiger(n),inv==null?IntPtr.Zero:Zeiger(inv));}
    finally{Freigeben();}
 }
 [DllImport(Name)] static extern void AschSaum(int n,IntPtr triangles,IntPtr skin,int count,IntPtr site,IntPtr pos,int width);
 public static void Saum(int[] flaeche,Vector3[] ort,Vector3[] haut,Vector3[] pos,int breite){
    try{AschSaum(flaeche.Length,Zeiger(flaeche),Zeiger(ort),haut.Length,Zeiger(haut),Zeiger(pos),breite);}
    finally{Freigeben();}
 }
 [DllImport(Name)] static extern int AschKappe(int points,IntPtr p,int planes,IntPtr n,int count,IntPtr rays,IntPtr outV,IntPtr outN,float thickness);
 public static void Kappe(Vector3[] p,Vector3[] n,Vector3[] d,Vector3[] v,Vector3[] norm,float thickness){
   try{
     if(AschKappe(p.Length,Zeiger(p),n.Length,Zeiger(n),d.Length,Zeiger(d),Zeiger(v),Zeiger(norm),thickness)!=0)throw new InvalidOperationException("Ungültige Stützebenen");
   }finally{Freigeben();}
 }
 [DllImport(Name)] static extern void AschSpann(int count,IntPtr ids,int size,IntPtr tri,int nPairs,IntPtr pairs,IntPtr rest,IntPtr p,IntPtr normal,IntPtr tmp,IntPtr next);
 public static void Spann(int[] ids,int[] tri,int[] pairs,Vector3[] rest,Vector3[] p,Vector3[] normal,Vector3[] tmp,Vector3[] next){
   try{AschSpann(ids.Length,Zeiger(ids),tri.Length,Zeiger(tri),pairs.Length,Zeiger(pairs),Zeiger(rest),Zeiger(p),Zeiger(normal),Zeiger(tmp),Zeiger(next));}
   finally{Freigeben();}
 }
 [DllImport(Name)] static extern void AschSprung(ref Knie k,int n,int breite,IntPtr ids,IntPtr maske,IntPtr stencil,float l,float r,IntPtr temp);
 public static void Sprung(Matrix4x4[] m,B[] w,int[] index,BeinAtlas a,Vector3[] ziel,int[] ids,float[] maske,int[] stencil,int breite,Vector2 kraft,Vector3[] temp){
   try{
      var k=new Knie{m=Zeiger(m),w=Zeiger(w),rest=Zeiger(a.rest),index=Zeiger(index),p=Zeiger(a.ort),ziel=Zeiger(ziel)};
      AschSprung(ref k,ids.Length,breite,Zeiger(ids),Zeiger(maske),Zeiger(stencil),kraft.x,kraft.y,Zeiger(temp));
   }finally{Freigeben();}
 }
 public static readonly bool an=Laden();
 static bool Laden(){
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"--stoffreferenz")>=0)return false;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
   try{
    if(AschGewebeVersion()==8004&&Marshal.SizeOf<Info>()==200&&Marshal.SizeOf<Gestrick.Netz.Knoten>()==24&&Marshal.SizeOf<BeinAtlas.Dreieck>()==36
       &&Marshal.SizeOf<Bett>()==100&&Marshal.SizeOf<BeinAtlas.Gelenk>()==44&&Marshal.SizeOf<Knie>()==9*IntPtr.Size
       &&Marshal.SizeOf<Gewebe.Bahn.Bindung>()==20&&Marshal.SizeOf<Huelleninfo>()==36&&Marshal.SizeOf<Gewebe.Kapsel>()==36){
      Ablauf.Log("Strick · Windows x64 8004");return true;
    }
   }catch(Exception e){Ablauf.Log("Strick · Referenzweg "+e.Message);}
#endif
   return false;
 }
}
}
