using System;
using UnityEngine;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // Measure the animated garment against an independent bake of the visible
 // body. Store only a local crop of the surface, and do not alter visibility.
 IEnumerator Stegprobe(){
    Bereit();if(ort!=Ort.Atelier)ZumAtelier(0);
    int n=int.TryParse(Arg("--schritte","12"),out var v)?Clamp(v,3,121):12;
    versteckt=true;
    foreach(int q in new[]{0,1,2}){
       if(rolle!=q)Modell(q);
       bool hals=Flag("--collier");
       for(int k=0;k<6;k++)held.lagen[k]=hals;
       bool kette=hals||Flag("--kette");held.ruecken=kette&&!hals;held.amulet=true;
       if(Flag("--weltmass"))held.ort.localScale=Vector3.one*groesse;
       held.Anziehen();Ausschnitt(2,true);
       var r=held.rig.haut;var m=r.sharedMesh;
       var rest=new List<Vector3>();m.GetUVs(4,rest);
       var ids=Enumerable.Range(0,m.vertexCount).Where(i=>hals?Abs(rest[i].x)<.146f&&rest[i].y>1.31f&&rest[i].y<1.6f&&rest[i].z>.001f:Abs(rest[i].x)<.202f&&rest[i].y>(kette?.839f:.638f)&&rest[i].y<1.135f&&(!kette||rest[i].z<-.022f)).ToArray();
       var rev=new int[m.vertexCount];Array.Fill(rev,-1);for(int j=0;j<ids.Length;j++)rev[ids[j]]=j;
       var t=m.triangles;var tri=new List<int>();
       for(int j=0;j<t.Length;j+=3){
         int a=rev[t[j]],b=rev[t[j+1]],c=rev[t[j+2]];
         if(a>=0&&b>=0&&c>=0){tri.Add(a);tri.Add(b);tri.Add(c);}
       }
       var kopie=new Mesh();var vp=new List<Vector3>();
       float dehnung=0,weg=0;var kette1=hals?held.futter.collier:held.futter.kette;
       using(var f=new BinaryWriter(File.Create(Path.Combine(report,(kette?"Kette":"Schritt")+q+".dat")))){
         f.Write(ids.Length);f.Write(tri.Count/3);f.Write(n);foreach(int i in tri)f.Write(i);
         var o=kette?kette1.Messung:held.futter.mitte.Messung;
         if(kette){
           var kt=o.triangles;var extra=hals?kette1.Schmuck.triangles:Array.Empty<int>();
           f.Write((kt.Length+extra.Length)/3);foreach(int i in kt)f.Write(i);
           foreach(int i in extra)f.Write(i+o.vertexCount);
         }
         f.Write(o.vertexCount+(hals?kette1.Schmuck.vertexCount:0));
         void V(Vector3 p){f.Write(p.x);f.Write(p.y);f.Write(p.z);}
         foreach(int i in ids)V(rest[i]);
         var moves=new[]{"atelier","gehen","laufen","sprung","mond","tango","richten","studie"};
         foreach(var move in moves){
            float len=move=="atelier"?4:held.rig.Clip(move).duration;
            bool loop=move!="sprung"&&move!="richten";
            if(move!="atelier")held.rig.Wechsel(move,0);
            if(kette){held.schnitt=Array.IndexOf(moves,move)%7;held.Anziehen();}
            for(int i=0;i<n;i++){
               float sec=len*i/(n-(loop?0:1));
               held.Pose(move,sec,.03333f,loop,0);
               if(kette){
                 Check(kette1.An,"Kette fehlt");dehnung=Max(dehnung,kette1.dehnung);weg=Max(weg,Abs(kette1.schwingen));
                 if(i==n/2||move=="atelier"&&i==0){
                    var focus=held.ort.TransformPoint(kette1.Punkt(12));
                    if(hals){
                       Check(kette1.SteinBild.enabled&&!held.typ["Medaillon"].enabled&&!held.typ["Halskette.r"].enabled,"Doppelter Schmuck");
                       Check(Vector3.Distance(kette1.Punkt(0),kette1.Aufhaengung(0))<.00108f&&Vector3.Distance(kette1.Punkt(24),kette1.Aufhaengung(1))<.00108f,"Ösen schweben");
                       PortraetBlick(focus,.21f,i==0?-.325f:.036f,(i==0?.089f:.159f)*held.ort.lossyScale.x);
                    }else{
                    if(move=="atelier"&&i==0)focus.y+=.028f;
                    PortraetBlick(focus,-.07f,i==0?3.7f:3.137f,(i==0?.236f:.327f)*held.ort.lossyScale.x);
                    }
                    spiegel.Tick();yield return null;Foto("Kette"+q+move+(i==0?"Nah":""),816,507);
                    var pos=kette1.Punkt(26);
                    held.Pose(move,sec,0,loop,0);
                    Check(pos==kette1.Punkt(26),"Kette in der Pause");
                 }
               }
               r.BakeMesh(kopie,true);
               var mat=held.ort.worldToLocalMatrix*r.transform.localToWorldMatrix;
               kopie.GetVertices(vp);
               foreach(int j in ids)V(mat.MultiplyPoint3x4(vp[j]));
               o.GetVertices(vp);
               foreach(var p in vp)V(p);
               if(hals){
                  kette1.Schmuck.GetVertices(vp);
                  var links=held.ort.worldToLocalMatrix*kette1.SteinBild.transform.localToWorldMatrix;
                  foreach(var j in vp)V(links.MultiplyPoint3x4(j));
               }
               if(i%8==0)yield return null;
            }
         }
       }
       if(kette){
           Log($"Kette {q} · größte lokale Dehnung {dehnung:P2}, Auslenkung {weg*1000:F2} mm");
           if(hals)held.amulet=false;else held.lagen[1]=true;held.Anziehen();
           Check(!kette1.An,"Schmuck trotz anderer Lage");
           if(hals)Check(!kette1.SteinBild.enabled,"Stein verwaist");
           held.ruecken=false;
       }
       Destroy(kopie);
       Log($"Sitzprüfung {q} · {8*n} Stellungen · {ids.Length} Körperpunkte · {tri.Count/3} Dreiecke");
       if(Flag("--kurz"))break;
    }
    ZumTitel();Log("Stegprobe OK");Application.Quit(0);
 }
}
}
