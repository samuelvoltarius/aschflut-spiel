using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
public struct HoehlenBefund{
 public bool Ok,TypOk;
 public int Zellen,Erreichbar,Luecken,Ringe,Muender,Unerreicht,Sackgaenge;
 public float MinLichtraum,MaxGefaelle,MaxStufe,MinDeckenabstand,Reichweite,MaxTiefe;
 public string Text;
}
public sealed partial class Hoehlengang{
 // Static self-check on a grid over the whole area (no scene needed): every standable cell must be
 // reachable from the mouth, interior far from walls must be standable (no holes at junctions),
 // headroom for figure and shoulder camera, floor steepness and step between neighbours, ceiling under surface.
 // order targets per type: block 15-35 m; deep ~100 m with side chambers and dead ends; deepest >160 m with ring and second opening
 bool ZielOk(out int sack){
   var g=new int[kn.Count];foreach(var e in ka){g[e.a]++;g[e.b]++;}
   sack=0;for(int i=1;i<g.Length;i++)if(g[i]==1&&!kn[i].oeff)sack++;
   switch(Typ){
     case HoehlenTyp.Block:return Reichweite>=15f&&Reichweite<=35f&&Ringe==0&&Muender.Length==1&&sack>=2;
     case HoehlenTyp.Tief:return Reichweite>=90f&&Reichweite<=110f&&Ringe==0&&Muender.Length==1&&sack>=3;
     default:return Reichweite>160f&&Ringe>=1&&Muender.Length>=2&&sack>=1;
   }
 }
 public HoehlenBefund Pruefen(float zelle=.5f){
   float x0=Grenze.xMin;
   int nx=Mathf.CeilToInt(Grenze.width/zelle)+1,ny=Mathf.CeilToInt(Grenze.yMax/zelle)+1;
   var geh=new bool[nx*ny];var bod=new float[nx*ny];
   var b=new HoehlenBefund{MinLichtraum=1e9f,MinDeckenabstand=1e9f,Ringe=Ringe,Muender=Muender.Length,Reichweite=Reichweite,MaxTiefe=MaxTiefe};
   for(int j=0;j<ny;j++)for(int i=0;i<nx;i++){
     var q=new Vector2(x0+i*zelle,j*zelle);
     var o=Eval(q);int k=i+j*nx;bod[k]=o.Boden;
     if(o.Innen&&!o.Offen)b.MinDeckenabstand=Mathf.Min(b.MinDeckenabstand,o.Oberflaeche-o.Decke);
     if(BegehbarQ(q,Koerper)){
       geh[k]=true;b.Zellen++;
       b.MinLichtraum=Mathf.Min(b.MinLichtraum,o.Lichtraum);b.MaxGefaelle=Mathf.Max(b.MaxGefaelle,o.Gefaelle);
     }else if(o.Wandabstand>=1.2f&&Grenze.Contains(q))b.Luecken++;
   }
   // flood fill from the walkable cell next to the mouth
   int si=Mathf.RoundToInt(-x0/zelle),sj=Mathf.CeilToInt(1f/zelle),start=-1;
   for(int r=0;r<=8&&start<0;r++)for(int di=-r;di<=r&&start<0;di++){
     int ii=si+di,jj=sj+r;
     if(ii>=0&&ii<nx&&jj<ny&&geh[ii+jj*nx])start=ii+jj*nx;
   }
   var gesehen=new bool[nx*ny];var st=new Stack<int>();
   if(start>=0){st.Push(start);gesehen[start]=true;}
   while(st.Count>0){
     int k=st.Pop();b.Erreichbar++;
     int i=k%nx,j=k/nx;
     for(int n=0;n<4;n++){
       int ii=i+(n==0?1:n==1?-1:0),jj=j+(n==2?1:n==3?-1:0);
       if(ii<0||jj<0||ii>=nx||jj>=ny)continue;
       int m=ii+jj*nx;
       if(!geh[m]||gesehen[m])continue;
       b.MaxStufe=Mathf.Max(b.MaxStufe,Mathf.Abs(bod[m]-bod[k])/zelle);
       gesehen[m]=true;st.Push(m);
     }
   }
   // every graph node (chambers, dead ends, all mouths) must have a reached walkable cell next to it
   for(int n=0;n<kn.Count;n++){
     int ci=Mathf.RoundToInt((kn[n].p.x-x0)/zelle),cj=Mathf.RoundToInt(kn[n].p.y/zelle);bool nah=false;
     for(int dj=-1;dj<=1;dj++)for(int di=-1;di<=1;di++){
       int ii=ci+di,jj=cj+dj;
       if(ii>=0&&jj>=0&&ii<nx&&jj<ny&&gesehen[ii+jj*nx])nah=true;
     }
     if(!nah)b.Unerreicht++;
   }
   b.TypOk=ZielOk(out b.Sackgaenge);
   if(b.Zellen==0){b.MinLichtraum=0;b.MinDeckenabstand=0;}
   b.Ok=b.Zellen>0&&b.Erreichbar==b.Zellen&&b.Luecken==0&&b.Unerreicht==0&&b.TypOk&&b.MinLichtraum>=Kamera&&b.MaxGefaelle<=1f&&b.MaxStufe<=1f&&b.MinDeckenabstand>=-.001f;
   b.Text=Kennung+" "+Typ+" Seed "+Seed+": Zellen "+b.Zellen+" erreichbar "+b.Erreichbar+" Luecken "+b.Luecken
     +" Unerreicht "+b.Unerreicht+" Sackgaenge "+b.Sackgaenge+" Typziel "+(b.TypOk?"ok":"FEHLER")
     +" Ringe "+b.Ringe+" Muender "+b.Muender+" Lichtraum min "+b.MinLichtraum.ToString("F2")+" Gefaelle max "+b.MaxGefaelle.ToString("F2")
     +" Stufe max "+b.MaxStufe.ToString("F2")+" Decke unter Oberflaeche min "+b.MinDeckenabstand.ToString("F2")
     +" Reichweite "+b.Reichweite.ToString("F1")+" m Tiefe "+b.MaxTiefe.ToString("F1")+" m -> "+(b.Ok?"ok":"FEHLER");
   return b;
 }
}
}
