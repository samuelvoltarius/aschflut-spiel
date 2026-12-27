using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Kameraunabhängiger, reproduzierbarer Bestand je Geländekachel. Auswahl und
// vorhandene Vorlagen kommen ausschließlich aus dem gemeinsamen Artenbuch.
public sealed class WeltPflanzen {
 struct Pflanze {public int art;public Vector3 ort;public float skala;public Matrix4x4 matrix;public bool frei;}
 readonly List<Vector2> ausmasse=new List<Vector2>();float maxAussenRand;
 float FreiRand(int art,float skala,Matrix4x4 matrix){var a=ausmasse[art];var up=matrix.MultiplyVector(Vector3.up);return .15f+a.x*skala+a.y*Mathf.Sqrt(up.x*up.x+up.z*up.z);}
 sealed class Zelle {public Vector3 mitte;public readonly List<Pflanze> pflanzen=new List<Pflanze>();}
 struct Sichtbar { public Matrix4x4 matrix;public float d; }
 readonly List<List<Sichtbar>> imBild=new List<List<Sichtbar>>();
 readonly List<Vector3> artGrenzen=new List<Vector3>(),artBaender=new List<Vector3>();
 float reichweite,letztesFov=.69f;
 Vector2 letztesAuge;
 // Größte reale Art in Shader-Metern, geteilt durch den aktuellen Blickfaktor.
 // Kameraversatz wird nur für die Ladeweite des Bodens addiert.
 internal float Ladeweite(Vector2 p)=>reichweite/letztesFov+Mathf.Min(40f,(p-letztesAuge).magnitude);
 readonly Dictionary<long,Zelle> zellen=new Dictionary<long,Zelle>();
 readonly List<ArtenEintrag> arten=new List<ArtenEintrag>();
 readonly Hain hain;readonly Weltmodell welt;readonly Strassenbau strasse;readonly int seed;readonly Plane[] ebenen=new Plane[6];readonly Matrix4x4[] stapel=new Matrix4x4[480];
 public int Bestand {get{int n=0;foreach(var z in zellen.Values)n+=z.pflanzen.Count;return n;}}
 public struct Standort {public string Id;public Vector3 Ort;public float Skala;}
 public void Proben(List<Standort> ziel){ziel.Clear();foreach(var z in zellen.Values)foreach(var p in z.pflanzen)ziel.Add(new Standort{Id=arten[p.art].Id,Ort=p.ort,Skala=p.skala});}
 public WeltPflanzen(Weltmodell welt,Hain hain,int seed,Strassenbau strasse=null){
  this.welt=welt;this.hain=hain;this.seed=seed;this.strasse=strasse;hain.FreiGeaendert+=Neubewerten;
  for(int i=0;i<Artenbuch.Anzahl;i++){
   var a=Artenbuch.Eintrag(i);
   if(a.ModellTyp<0||!hain.AussenGrenzen(a.Id,out var grenzen,out var band)||!hain.AussenAusmass(a.Id,out var mass))continue;
   arten.Add(a);ausmasse.Add(mass);artGrenzen.Add(grenzen);artBaender.Add(band);
   imBild.Add(new List<Sichtbar>(128));
   maxAussenRand=Mathf.Max(maxAussenRand,.15f+a.SkalaMax*(mass.x+.16f*mass.y));
   float norm=Mathf.Clamp(.57f+.43f*a.SkalaMax,.811f,1.18f);
   reichweite=Mathf.Max(reichweite,(grenzen.z+.02f)*norm);
  }
 }
 static long Key(int x,int z)=>((long)x<<32)|(uint)z;
 uint Hash(int x,int z,int nr){unchecked{uint v=(uint)(x*73856093)^(uint)(z*19349663)^(uint)(nr*83492791)^(uint)seed;v^=v>>16;v*=0x7feb352d;v^=v>>15;return v;}}
 float Los(int x,int z,int nr)=>(Hash(x,z,nr)&65535)/65535f;
 public void Entferne(int x,int z)=>zellen.Remove(Key(x,z));
 // Nur Zellen im Kartenrechteck (x, z) werden neu bewertet; Pflanzen bleiben erhalten.
 void Neubewerten(Vector2 min,Vector2 max){
  foreach(var z in zellen.Values){
   float cx=z.mitte.x,cz=-z.mitte.z,extra=Mathf.Max(0,maxAussenRand-Freistellung.Umkreisrand);if(cx+16+extra<min.x||cx-16-extra>max.x||cz+16+extra<min.y||cz-16-extra>max.y)continue;
   for(int i=0;i<z.pflanzen.Count;i++){var p=z.pflanzen[i];bool f=hain.FreiAn(new Vector2(p.ort.x,-p.ort.z),FreiRand(p.art,p.skala,p.matrix));if(f==p.frei)continue;p.frei=f;z.pflanzen[i]=p;}
  }
 }
 public void Setze(int x,int z){
  long key=Key(x,z);if(zellen.ContainsKey(key))return;
  float x0=-208+x*32,z0=-240+z*32;var zelle=new Zelle{mitte=new Vector3(x0+16,0,-z0-16)};
  zellen.Add(key,zelle);if(arten.Count==0)return;
  int gruppen=2+(int)(Hash(x,z,1)%2);
  for(int g=0;g<gruppen;g++){
   float cx=x0+2+28*Los(x,z,10+g*31),cz=z0+2+28*Los(x,z,11+g*31);
   var stand=welt.GrundOrt(cx,cz);if(!stand.Gueltig||stand.Wasser)continue;
   var passend=new List<int>();
   for(int a=0;a<arten.Count;a++){var art=arten[a];if(stand.Feuchte>=art.FeuchteMin&&stand.Feuchte<=art.FeuchteMax&&stand.Licht>=art.LichtMin&&stand.SubstratFels<=art.FelsMax&&stand.Hoehenlage<=art.HoehenMax)passend.Add(a);}
   if(passend.Count==0)continue;int auswahl=passend[(int)(Hash(x,z,12+g*31)%(uint)passend.Count)];
   int menge=3+(int)(Hash(x,z,13+g*31)%5);
   for(int j=0;j<menge;j++){
    float phi=2*Mathf.PI*Los(x,z,20+g*100+j*3),radius=5*Mathf.Sqrt(Los(x,z,21+g*100+j*3));
    float px=cx+Mathf.Cos(phi)*radius,pz=cz+Mathf.Sin(phi)*radius;
    if(px<x0||px>=x0+32||pz<z0||pz>=z0+32)continue;
    // Freier Eintritt am bislang einzigen geprüften Ausgang.
    if(px<260&&px>200&&Mathf.Abs(pz-93)<7||strasse!=null&&strasse.Abstand(new Vector2(px,pz),out _)<5||!StauVorort.Baufrei(new Vector2(px,pz),3))continue;
    var ort=welt.GrundOrt(px,pz);var art=arten[auswahl];
    if(!ort.Gueltig||ort.Wasser||ort.Feuchte<art.FeuchteMin||ort.Feuchte>art.FeuchteMax||ort.Licht<art.LichtMin||ort.SubstratFels>art.FelsMax||ort.Hoehenlage>art.HoehenMax)continue;
    float dx=(float)(welt.GrundOrt(px+.5,pz).Hoehe-welt.GrundOrt(px-.5,pz).Hoehe),dz=(float)(welt.GrundOrt(px,pz+.5).Hoehe-welt.GrundOrt(px,pz-.5).Hoehe);
    if(dx*dx+dz*dz>.72f*.72f)continue;
    float sk=Mathf.Lerp(art.SkalaMin,art.SkalaMax,Los(x,z,22+g*100+j*3));var pos=new Vector3(px,(float)ort.Hoehe-.02f,-pz);
    var normal=new Vector3(-dx,1,dz).normalized;var tilt=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(Vector3.up,normal),.22f);
    var rot=tilt*Quaternion.Euler(0,360*Los(x,z,23+g*100+j*3),0);
    zelle.pflanzen.Add(new Pflanze{art=auswahl,ort=pos,skala=sk,matrix=Matrix4x4.TRS(pos,rot,Vector3.one*sk),frei=hain.FreiAn(new Vector2(px,pz),FreiRand(auswahl,sk,Matrix4x4.TRS(pos,rot,Vector3.one*sk)))});
   }
  }
  // Farne nur im Schutz eines tatsächlich erzeugten, nahen Nadelbaums;
  // unbewiesene Nachbarzellen zählen nicht als Schatten.
  for(int i=zelle.pflanzen.Count-1;i>=0;i--){
   var f=zelle.pflanzen[i];if(arten[f.art].ModellTyp!=3)continue;bool schutz=false;
   foreach(var b in zelle.pflanzen)if(arten[b.art].ModellTyp==0&&(b.ort-f.ort).sqrMagnitude<144){schutz=true;break;}
   if(!schutz)zelle.pflanzen.RemoveAt(i);
  }
 }
 public void Sicht(Camera cam){
  if(!cam||(cam.cullingMask&(1<<27))==0)return;
  GeometryUtility.CalculateFrustumPlanes(cam,ebenen);var auge=cam.transform.position;
  float fov=Mathf.Clamp(Mathf.Tan(.5f*Mathf.Deg2Rad*cam.fieldOfView)/.447f,.69f,1.22f);
  letztesAuge=new Vector2(auge.x,-auge.z);letztesFov=fov;
  float grenze=reichweite/fov+22.63f; // Halbe Diagonale der 32-m-Zelle.
  foreach(var liste in imBild)liste.Clear();
  foreach(var z in zellen.Values){
   var mitte=z.mitte;mitte.y=auge.y;
   if((mitte-auge).sqrMagnitude>grenze*grenze)continue;
   foreach(var p in z.pflanzen){
    if(p.frei)continue;
    int ai=p.art;float c=Mathf.Clamp(.57f+.43f*p.skala,.811f,1.18f);
    float d=Vector3.Distance(p.ort+Vector3.up*(ausmasse[ai].y*.47f*p.skala),auge)*fov/c;
    if(d>artGrenzen[ai].z+.02f)continue;
    bool sichtbar=true;foreach(var e in ebenen)if(e.GetDistanceToPoint(p.ort)<-12){sichtbar=false;break;}
    if(sichtbar)imBild[ai].Add(new Sichtbar{matrix=p.matrix,d=d});
   }
  }
  for(int ai=0;ai<arten.Count;ai++){
   var art=arten[ai];var grenzen=artGrenzen[ai];var band=artBaender[ai];
   for(int lod=0;lod<3;lod++)for(int weich=0;weich<2;weich++){
    int count=0;
    foreach(var p in imBild[ai]){
     float d=p.d;
     if(weich==1){if(lod==0&&d>grenzen.x+band.x+.02f||lod==1&&(d<grenzen.x-band.x-.02f||d>grenzen.y+band.y+.02f)||lod==2&&d<grenzen.y-band.y-.02f)continue;}
     else{int ziel=d<grenzen.x?0:d<grenzen.y?1:2;if(ziel!=lod)continue;}
     stapel[count++]=p.matrix;if(count==stapel.Length){hain.AussenDarstellen(art.Id,lod,stapel,count,cam,weich==1);count=0;}
    }
    if(count>0)hain.AussenDarstellen(art.Id,lod,stapel,count,cam,weich==1);
   }
  }
 }
}
}
