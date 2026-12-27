using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// --gewandlochprobe: Schaut an den Frauen am Feuer etwas durch Rock oder Strumpf? Gemessen am fertig bewegten Netz, ringsum, im Stand und im Gehen.
// Ein Bildpunkt zählt als Loch, wenn Haut, Innenteil oder eine andere Lage bis 8 cm vor dem Gewand liegt.
public partial class Fahrt {
 internal Spielerin Bestandsperson(int id)=>netzBilder.TryGetValue(id,out var e)?e.paket?.person:null;
}
public partial class Ablauf {
 const float LochRaster=.004f;const int LochBreit=200,LochHoch=260;
 static void LochMalen(Vector3[] v,int[] t,float[] tief,int[] wer,int nr){
  for(int i=0;i<t.Length;i+=3){
   var a=v[t[i]];var b=v[t[i+1]];var c=v[t[i+2]];float n=(b.x-a.x)*(c.y-a.y)-(c.x-a.x)*(b.y-a.y);if(Abs(n)<1e-9f)continue;
   int x0=Max(0,CeilToInt(Min(a.x,Min(b.x,c.x)))),x1=Min(LochBreit-1,FloorToInt(Max(a.x,Max(b.x,c.x)))),y0=Max(0,CeilToInt(Min(a.y,Min(b.y,c.y)))),y1=Min(LochHoch-1,FloorToInt(Max(a.y,Max(b.y,c.y))));
   for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
    float u=((b.x-x)*(c.y-y)-(c.x-x)*(b.y-y))/n,w=((c.x-x)*(a.y-y)-(a.x-x)*(c.y-y))/n,q=1-u-w;if(u<0||w<0||q<0)continue;
    float z=u*a.z+w*b.z+q*c.z;int k=y*LochBreit+x;if(z<tief[k]){tief[k]=z;if(wer!=null)wer[k]=nr;}
   }
  }
 }
 // Liefert je Lage die Zahl der Löcher; ort und tiefe nur fürs Protokoll.
 Dictionary<string,(int zahl,float tief,float unten,float oben)> Gewandloecher(Spielerin p){
  var aus=new Dictionary<string,(int,float,float,float)>();var namen=new List<string>();var netze=new List<(Vector3[] v,int[] t)>();var gewand=new List<(Vector3[] v,int[] t)>();
  var inv=Matrix4x4.TRS(p.ort.position,p.ort.rotation,Vector3.one).inverse;
  foreach(var r in p.ort.GetComponentsInChildren<Renderer>()){
   if(!r.enabled||r.forceRenderingOff)continue;Mesh m;bool eigen=false;
   if(r is SkinnedMeshRenderer s){if(!s.sharedMesh)continue;m=new Mesh();s.BakeMesh(m,true);eigen=true;}else{var f=r.GetComponent<MeshFilter>();m=f?f.sharedMesh:null;}
   if(!m||!m.isReadable){if(eigen)Destroy(m);continue;}
   var v=m.vertices;var t=new List<int>();for(int i=0;i<m.subMeshCount;i++)if(m.GetTopology(i)==MeshTopology.Triangles)t.AddRange(m.GetTriangles(i));
   // Hände und Unterarme dürfen vor dem Rock hängen; vom Innenteil zählt nur, was der Shader stehen lässt.
   if(r is SkinnedMeshRenderer h&&(r==p.rig.haut||r.name=="Innenteil")){
    var u1=new List<Vector3>();h.sharedMesh.GetUVs(1,u1);bool innen=r.name=="Innenteil";
    bool Weg(int i){if(innen)return i<u1.Count&&Abdeckung.Form(u1[i])<0;return i<u1.Count&&Abs(u1[i].x)>.262f;}
    int z=0;for(int i=0;i<t.Count;i+=3)if(!Weg(t[i])&&!Weg(t[i+1])&&!Weg(t[i+2])){t[z]=t[i];t[z+1]=t[i+1];t[z+2]=t[i+2];z+=3;}t.RemoveRange(z,t.Count-z);
   }
   var w=inv*r.transform.localToWorldMatrix;for(int i=0;i<v.Length;i++)v[i]=w.MultiplyPoint3x4(v[i]);if(eigen)Destroy(m);
   if(r.name=="Schneiderei")gewand.Add((v,t.ToArray()));else{namen.Add(r.name);netze.Add((v,t.ToArray()));}
  }
  if(gewand.Count==0)return null;
  for(int g=0;g<360;g+=30){
   var q=Quaternion.Euler(0,-g,0);Vector3[] Dreh(Vector3[] v){var o=new Vector3[v.Length];for(int i=0;i<v.Length;i++){var x=q*v[i];o[i]=new Vector3(x.x/LochRaster+LochBreit*.5f,(x.y-.08f)/LochRaster,x.z);}return o;}
   var tuch=new float[LochBreit*LochHoch];var vorn=new float[tuch.Length];var wer=new int[tuch.Length];Array.Fill(tuch,9);Array.Fill(vorn,9);
   foreach(var x in gewand)LochMalen(Dreh(x.v),x.t,tuch,null,0);for(int i=0;i<netze.Count;i++)LochMalen(Dreh(netze[i].v),netze[i].t,vorn,wer,i);
   for(int k=0;k<tuch.Length;k++){float d=tuch[k]-vorn[k];if(tuch[k]>8||d<=0||d>.08f)continue;string n=namen[wer[k]];float y=k/LochBreit*LochRaster+.08f;
    aus[n]=aus.TryGetValue(n,out var a)?(a.Item1+1,Max(a.Item2,d),Min(a.Item3,y),Max(a.Item4,y)):(1,d,y,y);}
  }
  return aus;
 }
 IEnumerator Gewandlochprobe(){
  Bereit();ZumTitel();Rahmen(.01f,1440,900);yield return null;var de=CultureInfo.InvariantCulture;
  var f=new Fahrt(0,0,2,6088227);Einschiffen(f);yield return null;f.k.zeit=654;var ich=f.g.Nahe(f.MarktPosition(0),.35f,true,f.MarktPosition(0));
  if(gefaehrtenFiguren.Length>0)GefaehrtenBildEnde();netzkoerperAn=true;f.NetzAuge=cam;f.NetzbildVorbereiten();int schlecht=0,gemessen=0;
  var alle=Bestandsleute(false);alle.AddRange(Bestandsleute(true));
  foreach(var n in alle){
   if(n.form!="w")continue;var o=ich+new Vector2(0,2);n.x=o.x;n.z=o.y;n.blick=0;var einer=new[]{n};
   void Schritt(){if(n.aktion=="lauf"){n.z+=.045f;if(n.z>o.y+3)n.z=o.y;}f.k.zeit=654;f.k.gegner.Clear();f.p.hp=Max(f.p.hp,100);f.p.ort=ich;f.Stopp();Bildgang(1/30f);f.NetzbildAktualisieren(einer,int.MinValue,1/30f);}
   n.aktion="ruhe";for(int i=0;i<900&&(i<40||f.Bestandsstufe(n.id)!="voll");i++){Schritt();yield return null;}
   var p=f.Bestandsperson(n.id);if(p==null){Log("LOCH | "+n.name+" | eigener Körper, hier nicht gemessen");continue;}
   gemessen++;
   for(int lage=0;lage<6;lage++){
    n.aktion=lage<2?"ruhe":"lauf";for(int i=0;i<(lage==2?30:lage<2?25:5);i++){Schritt();yield return null;}
    var l=Gewandloecher(p);if(l==null){Log("LOCH | "+n.name+" | ohne Gewand");schlecht++;break;}
    foreach(var x in l){bool leib=x.Key==p.rig.haut.name||x.Key==p.rig.beine.name||x.Key.StartsWith("Innen");
     if(leib&&x.Value.zahl>4)schlecht++;if(x.Value.zahl>4)Log(string.Format(de,"LOCH | {0} | {1} {2} | {3}{4}: {5} Punkte, bis {6:F0} mm davor, Höhe {7:F2} bis {8:F2} m",n.name,n.aktion,lage,leib?"LOCH ":"",x.Key,x.Value.zahl,x.Value.tief*1000,x.Value.unten,x.Value.oben));}
   }
   n.aktion="ruhe";
  }
  Log($"LOCH | {gemessen} Frauen gemessen, {schlecht} Löcher");Check(gemessen>0,"Frauen gemessen");Check(schlecht==0,"Körper vor dem Gewand: "+schlecht);
  netzkoerperAn=false;f.NetzbildLoeschen();ZumTitel();yield return null;Log("Gewandlochprobe OK");Application.Quit(0);
 }
}
}
