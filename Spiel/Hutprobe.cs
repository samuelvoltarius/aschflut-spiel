using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // O48: Kopfbedeckungen gegen Kopfgelenk, Schädelfläche und Haar. Alle Werte im Raum des Huts, in Millimetern.
 // --hutfilm schreibt zusätzlich Einzelbilder für ein kurzes Video.
 static readonly (string name,int beruf,string hut)[] rollen0={("Feldkraft",Berufstracht.Ackerbauer,"Erntehut"),("Baecker",Berufstracht.Baecker,"Backhaube"),("Lagermeister",Berufstracht.Lagermeister,"Wollkappe"),("Haendler",-1,"Hutkrempe")};
 IEnumerator Hutprobe(){
  int fehler=0,geprueft=0;var c=CultureInfo.InvariantCulture;bool film=Flag("--hutfilm");
  void Info(string t)=>Log("HUT | "+t);
  void Soll(bool ok,string t){geprueft++;if(ok)Info("ok | "+t);else{fehler++;Log("ABWEICHUNG | HUT | "+t);}}
  string Mm(float x)=>(x*1000).ToString("F1",c);
  Bereit();ton.stumm=true;
  var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);
  f.DorfWetter=()=>new Vector4(0,16,0,1);
  if(Flag("--hutzwilling")){yield return Hutzwilling(f,platz0(f),Info,Soll);Info("Ende "+geprueft+" Prüfungen, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);yield break;}
  if(Flag("--volkhut")){yield return Volkhutprobe(f,Info,Soll);Info("Ende "+geprueft+" Prüfungen, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);yield break;}
  if(Flag("--haubenschein")){yield return Haubenschein(f,Info);Info("Ende Haubenschein");Application.Quit(0);yield break;}
  if(Flag("--kopfmass")){yield return Kopfmass(Info);Application.Quit(0);yield break;}
  if(Flag("--muetzen")){yield return Muetzenprobe(f,Info,Soll);Info("Ende "+geprueft+" Prüfungen, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);yield break;}
  if(Flag("--hutvideo")){yield return Hutvideo(f,rollen0);Info("Video fertig");Application.Quit(0);yield break;}
  if(Flag("--hutdorf")){yield return Hutdorf(f,Info,Soll);Info("Ende "+geprueft+" Prüfungen, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);yield break;}
  var platz=f.g.Nahe(f.p.ort+new Vector2(6,5),1.2f,true,f.p.ort);
  var rollen=rollen0;
  var bild=new Mesh();
  foreach(var rolle in rollen){
   var g=GastImSpiel(3);g.ort.name="Hutprobe "+rolle.name;g.Zeige(true);
   var tracht=rolle.beruf>=0?Berufstracht.Versuche(g,rolle.beruf):null;var handel=rolle.beruf<0?Haendlerbild.Versuche(g):null;
   if(tracht==null&&handel==null){Soll(false,rolle.name+" ohne Darstellung");g.Dispose();continue;}
   var hut=g.ort.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.EndsWith(rolle.hut));
   if(!hut){Soll(false,rolle.name+" ohne "+rolle.hut);continue;}
   var netze=g.ort.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>r.enabled&&(r.name=="Gesicht_und_Haende"||r.name=="Haar_Kurzschnitt")).ToArray();
   var knochen=new Dictionary<string,Transform>();foreach(var n in netze)foreach(var b in n.bones)if(b&&(b.name=="head"||b.name=="neck_01"))knochen[b.name]=b;
   // Außenwand des Huts je Höhe und Winkel, aus dem Netz selbst.
   var hm=hut.GetComponent<MeshFilter>().sharedMesh;var ho=hm.vertices;var ht=hm.triangles;var hv=new List<Vector3>();
   for(int q=0;q<ht.Length;q+=3)for(int a=0;a<=4;a++)for(int b=0;a+b<=4;b++)hv.Add((ho[ht[q]]*a+ho[ht[q+1]]*b+ho[ht[q+2]]*(4-a-b))/4f);
   const int HOCH=9,RUND=24;var wand=new float[HOCH,RUND];
   foreach(var p in hv){if(p.y<.022f)continue;int h=Mathf.Clamp((int)((p.y-.022f)/.013f),0,HOCH-1),w=(int)(Mathf.Repeat(Mathf.Atan2(p.x,p.z)/(2*Mathf.PI),1)*RUND)%RUND;wand[h,w]=Mathf.Max(wand[h,w],new Vector2(p.x,p.z).magnitude);}
   for(int h=1;h<HOCH;h++)for(int w=0;w<RUND;w++)if(wand[h,w]<=0)wand[h,w]=wand[h-1,w]*.93f;
   var ruhe=new Dictionary<SkinnedMeshRenderer,(int[] id,Vector3[] p)>();
   var gewicht=new Dictionary<SkinnedMeshRenderer,string>();
   float gier=40;Vector2 ort=platz;float t=0;int nr=0;
   void Schritt(string verb,float dt,float tempo,float dreh,float kopf){
    t+=dt*tempo;gier+=dreh*dt;var vor=new Vector2(Mathf.Sin(gier*Mathf.Deg2Rad),-Mathf.Cos(gier*Mathf.Deg2Rad));if(verb=="move"&&film)ort+=vor*(.0f*dt);
    g.ort.SetPositionAndRotation(f.g.Szene(ort),Quaternion.Euler(0,gier,0));Gastwetter(g);g.Spiele(verb,t,dt);
    if(kopf!=0){var sk=g.kopf.hof.r;sk.DreheUm(sk.mass.nr["neck_01"],Quaternion.Euler(kopf*.25f,kopf,0));}
    tracht?.Nachpose(false,false);handel?.Nachpose(null,false,false,dt);
   }
   Schritt("idle",1,1,0,0);
   Vector3[] Punkte(SkinnedMeshRenderer r){r.BakeMesh(bild,true);var v=bild.vertices;var m=hut.worldToLocalMatrix*r.transform.localToWorldMatrix;for(int i=0;i<v.Length;i++)v[i]=m.MultiplyPoint3x4(v[i]);return v;}
   foreach(var r in netze){
    var v=Punkte(r);var ids=Enumerable.Range(0,v.Length).Where(i=>v[i].y>-.02f&&v[i].y<.2f&&new Vector2(v[i].x,v[i].z).magnitude<.2f).ToArray();
    ruhe[r]=(ids,ids.Select(i=>v[i]).ToArray());
    var bw=r.sharedMesh.boneWeights;var summe=new Dictionary<string,float>();if(bw.Length==v.Length)foreach(int i in ids){void A(int b,float x){if(x>0){string n=r.bones[b].name;summe.TryGetValue(n,out float y);summe[n]=y+x;}}A(bw[i].boneIndex0,bw[i].weight0);A(bw[i].boneIndex1,bw[i].weight1);A(bw[i].boneIndex2,bw[i].weight2);A(bw[i].boneIndex3,bw[i].weight3);}
    Info(rolle.name+" | "+r.name+" | Punkte unter dem Hut "+ids.Length+" | Gewichte "+string.Join(", ",summe.OrderByDescending(x=>x.Value).Take(5).Select(x=>x.Key+" "+(100*x.Value/Mathf.Max(1,ids.Length)).ToString("F1",c)+"%")));
   }
   var ab=new Vector3(0,0,0);
   foreach(var fall in new (string name,string verb,float tempo,float dreh,float kopf)[]{("Stehen","idle",1,0,0),("Gehen","move",1,0,0),("Laufen","move",1.8f,0,0),("Drehen","move",1,200,0),("Kopfwendung","idle",1,0,38),("Schreck","react",1,0,0)}){
    var weg=new Dictionary<string,float>();float raus=0;int rausN=0,bilder=0;float gelenk=0,luft=0;Vector3 kopf0=Vector3.zero;Quaternion dreh0=default;
    for(int i=0;i<90;i++){
     Schritt(fall.verb,.033f,fall.tempo,fall.dreh*Mathf.Sin(i*.07f),fall.kopf*Mathf.Sin(i*.105f));
     if(knochen.TryGetValue("head",out var k)){var p=hut.InverseTransformPoint(k.position);var q=Quaternion.Inverse(hut.rotation)*k.rotation;if(i==0){kopf0=p;dreh0=q;}else gelenk=Mathf.Max(gelenk,(p-kopf0).magnitude+Quaternion.Angle(q,dreh0)*Mathf.Deg2Rad*.12f);}
     if(i%30==0)foreach(var r in netze){
      var v=Punkte(r);var (ids,p0)=ruhe[r];float max=0;for(int j=0;j<ids.Length;j++){var p=v[ids[j]];max=Mathf.Max(max,(p-p0[j]).magnitude);
       if(p.y<.022f||p.y>.022f+.013f*HOCH)continue;int h=Mathf.Clamp((int)((p.y-.022f)/.013f),0,HOCH-1),w=(int)(Mathf.Repeat(Mathf.Atan2(p.x,p.z)/(2*Mathf.PI),1)*RUND)%RUND;float d=new Vector2(p.x,p.z).magnitude-wand[h,w];if(d>.001f){rausN++;raus=Mathf.Max(raus,d);}}
      weg.TryGetValue(r.name,out float alt);weg[r.name]=Mathf.Max(alt,max);bilder++;}
     if(film&&fall.name!="Schreck"){var q=hut.position;Blick(q+Vector3.down*.10f,.06f,(180-40)*Mathf.Deg2Rad+.9f,1.25f);Foto("Film_"+rolle.name+"_"+(nr++).ToString("D4"),720,720);}
     if(i%6==0)yield return null;
    }
    float wegMax=weg.Count>0?weg.Values.Max():9;
    Soll(gelenk<.0005f&&wegMax<.002f,rolle.name+" "+fall.name+" | Gelenk gegen Hut "+Mm(gelenk)+" mm | "+string.Join(" | ",weg.Select(x=>x.Key+" "+Mm(x.Value)+" mm")));
    if(raus>.001f)Info(rolle.name+" "+fall.name+" | durch die Hutwand bis "+Mm(raus)+" mm, Punkte je Bild "+(rausN/Mathf.Max(1,bilder)));
   }
   for(int s=0;s<3;s++){Schritt("idle",1,1,0,0);Blick(hut.position+Vector3.down*.08f,.08f,s*2.1f,1.3f);yield return null;Foto("Hut_"+rolle.name+"_"+s,900,900);}
   tracht?.Dispose();handel?.Dispose();g.Zeige(false);
  }
  Info("Ende "+geprueft+" Prüfungen, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
 // Derselbe Ablauf wie im Spiel: Dorftakt, Figuren, dann das Bild. Misst je Bild Hut gegen Kopfknochen des
 // sichtbaren Netzes und die Neigung des Kopfs gegen Brust und Welt.
 IEnumerator Hutdorf(Fahrt f,Action<string> Info,Action<bool,string> Soll){
  var c=CultureInfo.InvariantCulture;Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.DorfProbeUhr(7);
  Vector2 Bei()=>f.Wirtschaft.NpcOrt;f.p.ort=f.g.Nahe(Bei()+new Vector2(3,2),.4f,true,Bei());
  float Nick(Quaternion q)=>Mathf.DeltaAngle(0,q.eulerAngles.x);
  float dt=Flag("--grob")?.12f:.033f;int nr=0;float hoch=0;string vorVerb="";int wechsel=0,gang=0;var nick=new List<float>();Vector3 lage=Vector3.zero;Quaternion dreh=default;bool da=false;
  for(int i=0;i<900&&gang<150;i++){
   if((f.p.ort-Bei()).sqrMagnitude>30)f.p.ort=f.g.Nahe(Bei()+new Vector2(3,2),.4f,true,Bei());f.p.hueter=1;
   f.Tick(dt);InsBild(dt,true);Mitspieler(dt);if(i%3==0)yield return null;
   if(feldkraft==null)continue;var sk=feldkraft.kopf.hof.r;var hut=feldkraft.ort.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.EndsWith("Erntehut"));if(!hut){Soll(false,"Erntehut fehlt");break;}
   var netz=feldkraft.ort.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name=="Haar_Kurzschnitt");var kopf=netz.bones.First(b=>b.name=="head");
   var p=hut.InverseTransformPoint(kopf.position);var q=Quaternion.Inverse(hut.rotation)*kopf.rotation;if(!da){da=true;lage=p;dreh=q;}
   hoch=Mathf.Max(hoch,(p-lage).magnitude+Quaternion.Angle(dreh,q)*Mathf.Deg2Rad*.12f);
   string verb=f.DorfPose("dorf.feldkraft");if(verb!=vorVerb){wechsel++;vorVerb=verb;}
   if(verb!="move")continue;gang++;
   float kopfN=Nick(sk.drehung[sk.kopf]),brust=Nick(sk.drehung[sk.mass.nr["spine_03"]]),nacken=Nick(sk.drehung[sk.mass.nr["neck_01"]]);nick.Add(kopfN);
   if(gang<=60)Info("Bild "+gang+" | Kopf "+kopfN.ToString("F1",c)+" | Nacken "+nacken.ToString("F1",c)+" | Brust "+brust.ToString("F1",c)+" | Höhe "+(sk.stelle[sk.kopf].y+sk.hoehe).ToString("F3",c)+" | Gang "+f.k.zeit.ToString("F2",c));
   if(Flag("--hutfilm")){var h=hut.position;Blick(h+Vector3.down*.12f,.05f,feldkraft.ort.eulerAngles.y*-Mathf.Deg2Rad+.5f,1.9f);Foto("Dorf_"+(nr++).ToString("D4"),720,720);}
  }
  Soll(hoch<.0005f,"Dorfbetrieb: Hut gegen sichtbaren Kopfknochen "+(hoch*1000).ToString("F2",c)+" mm");
  if(nick.Count>0)Info("Kopfneigung im Gang "+nick.Min().ToString("F1",c)+" bis "+nick.Max().ToString("F1",c)+" Grad | Posenwechsel "+wechsel);
  var s=feldkraft.kopf.hof.r;
  foreach(var clip in new[]{"gehen","ruhe","stab"}){float lo=99,hi=-99,sprung=0,vor=0;for(int i=0;i<=120;i++){s.Probe(clip,i/30f,0,true,0);float n=Nick(s.drehung[s.kopf]);lo=Mathf.Min(lo,n);hi=Mathf.Max(hi,n);if(i>0)sprung=Mathf.Max(sprung,Mathf.Abs(n-vor));vor=n;}Info("Clip "+clip+" | Dauer "+s.Clip(clip).duration.ToString("F2",c)+" s | Kopf "+lo.ToString("F1",c)+" bis "+hi.ToString("F1",c)+" Grad | je 1/30 s bis "+sprung.ToString("F1",c));}
 }

 static Vector2 platz0(Fahrt f)=>f.g.Nahe(f.p.ort+new Vector2(6,5),1.2f,true,f.p.ort);
 // Der Hut ist ein starres Teil, Kopf und Haar sind verformte Netze. Haben beide im fertigen Bild denselben
 // Zeitpunkt? Gemessen wird am gezeichneten Bild, nicht an den Gelenken.
 IEnumerator Hutzwilling(Fahrt f,Vector2 platz,Action<string> Info,Action<bool,string> Soll){
  var c=CultureInfo.InvariantCulture;const int B=384;
  var g=GastImSpiel(3);g.Zeige(true);var tracht=Berufstracht.Versuche(g,Berufstracht.Ackerbauer);
  var hut=g.ort.GetComponentsInChildren<Transform>(true).First(t=>t.name.EndsWith("Erntehut"));
  var haar=g.ort.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name=="Haar_Kurzschnitt");var kopf=haar.bones.First(b=>b.name=="head");
  float t=0;var ort=f.g.Szene(platz);
  void Schritt(float dt){t+=dt;g.ort.SetPositionAndRotation(ort,Quaternion.identity);g.Spiele("move",t,dt);tracht.Nachpose(false,false);}
  Schritt(1);
  var netz=hut.GetComponent<MeshFilter>().sharedMesh;
  // Rot: eine Kugel fest am Hut, zum Messen über den Kopf gehoben. Grün: das echte Haarnetz der Figur mit seinen Formen.
  Material Farbe(Color x){var m=new Material(Shader.Find("Hidden/Internal-Colored"));m.SetColor("_Color",x);m.SetInt("_ZWrite",1);m.SetInt("_Cull",0);return m;}
  var rot=Farbe(Color.red);var gruen=Farbe(Color.green);
  var starr=new GameObject("Hut starr");starr.layer=31;starr.transform.SetParent(hut,false);starr.transform.localPosition=netz.bounds.center+Vector3.up*.35f;starr.transform.localScale=Vector3.one*.2f;var kugel=GameObject.CreatePrimitive(PrimitiveType.Sphere);starr.AddComponent<MeshFilter>().sharedMesh=kugel.GetComponent<MeshFilter>().sharedMesh;Destroy(kugel);starr.AddComponent<MeshRenderer>().sharedMaterial=rot;
  var zr=haar;zr.gameObject.layer=31;zr.sharedMaterials=Enumerable.Repeat(gruen,zr.sharedMesh.subMeshCount).ToArray();
  Info("Haarnetz | Formen "+zr.sharedMesh.blendShapeCount+" | Knochen "+zr.bones.Length+" | Punkte "+zr.sharedMesh.vertexCount);
  var netzTemp=new Mesh();
  var o=new GameObject("Messkamera");var k=o.AddComponent<Camera>();k.enabled=false;k.cullingMask=1<<31;k.clearFlags=CameraClearFlags.SolidColor;k.backgroundColor=Color.black;k.orthographic=true;k.orthographicSize=.6f;k.nearClipPlane=.1f;k.farClipPlane=10;
  var rt=new RenderTexture(B,B,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);k.targetTexture=rt;var bild=new Texture2D(B,B,TextureFormat.RGB24,false,true);
  o.transform.SetPositionAndRotation(hut.position+new Vector3(3,.17f,0),Quaternion.Euler(0,-90,0));
  // Schwerpunkte beider Farben im Bild gegen die Gelenklage dieses und der beiden letzten Schritte.
  var netzMitte=hut.GetComponent<MeshFilter>().sharedMesh.bounds.center;var spur=new List<(Vector2 rot,Vector2 gruen)>();
  zr.BakeMesh(netzTemp,true);var haarMitte=kopf.InverseTransformPoint(zr.transform.TransformPoint(netzTemp.bounds.center));
  Vector2 Bildort(Vector3 w){var q=o.transform.InverseTransformPoint(w);return new Vector2(q.x,q.y)*1000;}
  void Merken()=>spur.Add((Bildort(hut.TransformPoint(netzMitte+new Vector3(0,.35f,0))),Bildort(kopf.TransformPoint(haarMitte))));
  bool Lesen(out Vector2 r,out Vector2 gr){
   var alt=RenderTexture.active;RenderTexture.active=rt;bild.ReadPixels(new Rect(0,0,B,B),0,0);RenderTexture.active=alt;var px=bild.GetPixels32();Vector2 a=Vector2.zero,b=Vector2.zero;int na=0,nb=0;
   for(int i=0;i<px.Length;i++){if(px[i].r>100){a+=new Vector2(i%B,i/B);na++;}else if(px[i].g>100){b+=new Vector2(i%B,i/B);nb++;}}
   r=a/Mathf.Max(1,na)*(1200f/B);gr=b/Mathf.Max(1,nb)*(1200f/B);return na>50&&nb>50;
  }
  // Ohne Fenster zeichnet Unity eingeschaltete Kameras nicht. Für den Spieltakt deshalb genau dort zeichnen, wo es
  // im Spiel geschieht: nach der Berechnung aller verformten Netze am Ende des Bildes.
  bool imTakt=false;var schleife=UnityEngine.LowLevel.PlayerLoop.GetCurrentPlayerLoop();var alteSchleife=schleife;
  var teile=(UnityEngine.LowLevel.PlayerLoopSystem[])schleife.subSystemList.Clone();
  for(int i=0;i<teile.Length;i++){if(teile[i].type!=typeof(UnityEngine.PlayerLoop.PostLateUpdate))continue;var l=teile[i].subSystemList.ToList();
   int j=l.FindIndex(x=>x.type==typeof(UnityEngine.PlayerLoop.PostLateUpdate.UpdateAllSkinnedMeshes));Check(j>=0,"Stelle nach den verformten Netzen");
   l.Insert(j+1,new UnityEngine.LowLevel.PlayerLoopSystem{type=typeof(Ablauf),updateDelegate=()=>{if(imTakt&&k)k.Render();}});teile[i].subSystemList=l.ToArray();}
  schleife.subSystemList=teile;UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(schleife);
  foreach(var (art,takt,neu,weg) in new[]{("Aufnahme ohne Fenster",false,false,1.3f),("Aufnahme wie im Video",false,false,1.3f),("Aufnahme mit Neuberechnung",false,true,0f),("Aufnahme mit Neuberechnung im Gehen",false,true,1.3f),("Spieltakt im Stand",true,false,0f),("Spieltakt im Gehen",true,false,1.3f)}){
   zr.forceMatrixRecalculationPerRender=neu;var start=ort;spur.Clear();
   var rots=new List<Vector2>();var gruens=new List<Vector2>();yield return null;
   for(int i=0;i<90;i++){
    ort=start+new Vector3(0,0,weg*.25f*Mathf.Sin(i*.033f*4));Schritt(.033f);Merken();
    if(takt){imTakt=true;yield return null;imTakt=false;}else{k.Render();}
    if(!Lesen(out var x,out var y)){spur.RemoveAt(spur.Count-1);continue;}rots.Add(x);gruens.Add(y);
    // Mit Fenster zeichnet das Spiel zwischen den Aufnahmen selbst ein Bild.
    if(!takt&&i%8==7){imTakt=art!="Aufnahme ohne Fenster";yield return null;imTakt=false;}
   }
   ort=start;string Text(List<Vector2> ist,bool g2){
    string aus="";for(int v=0;v<3;v++){var diff=new List<Vector2>();for(int i=3;i<ist.Count;i++){var w=spur[i-v];diff.Add(ist[i]-(g2?w.gruen:w.rot));}var m=diff.Aggregate(Vector2.zero,(p,q)=>p+q)/Mathf.Max(1,diff.Count);aus+=(v==0?"dieser Schritt ":v==1?", einer davor ":", zwei davor ")+diff.Max(d=>(d-m).magnitude).ToString("F1",c);}return aus;}
   float gegen=0;{var d=new List<Vector2>();for(int i=3;i<rots.Count;i++)d.Add((gruens[i]-rots[i])-(spur[i].gruen-spur[i].rot));var m=d.Aggregate(Vector2.zero,(p,q)=>p+q)/Mathf.Max(1,d.Count);gegen=d.Count>0?d.Max(x=>(x-m).magnitude):999;}
   Info(art+" | Hut (mm): "+Text(rots,false)+" | Kopfnetz (mm): "+Text(gruens,true)+" | Bilder "+rots.Count);
   string satz=art+" | Kopfnetz gegen Hut höchstens "+gegen.ToString("F1",c)+" mm";if(art=="Aufnahme wie im Video"||art=="Aufnahme ohne Fenster")Info(satz);else Soll(gegen<4,satz);
  }
  UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(alteSchleife);
  tracht.Dispose();
 }

 // Kurzes Video aus der Nähe, 15 Bilder je Sekunde, sechs Aufnahmen je Unity-Bild wie im Vorspann.
 IEnumerator Hutvideo(Fahrt f,(string name,int beruf,string hut)[] rollen){
  versteckt=true;Vector2 start=f.g.Nahe(f.p.ort+new Vector2(3,4),1.2f,true,f.p.ort),weg=Vector2.right;float weit=-1;
  for(int i=0;i<16;i++){var r=new Vector2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8));float w=0;while(w<7&&f.g.Frei(start+r*w,.7f,true,true))w+=.25f;if(w>weit){weit=w;weg=r;}}
  foreach(var rolle in rollen){
   var g=GastImSpiel(3);g.Zeige(true);var tracht=rolle.beruf>=0?Berufstracht.Versuche(g,rolle.beruf):null;var handel=rolle.beruf<0?Haendlerbild.Versuche(g):null;
   var hut=g.ort.GetComponentsInChildren<Transform>(true).First(t=>t.name.EndsWith(rolle.hut));
   for(int fassung=0;fassung<2;fassung++){
    hautAlt=fassung==0;float t=0;
    for(int i=-3;i<48;i++){
     float dt=i<0?1:1/15f;t+=dt;float dreh=i<30?0:Mathf.Sin((i-30)/18f*2*Mathf.PI);var ort=start+weg*Mathf.Min(weit-.5f,1.3f*Mathf.Clamp(i,0,30)/15f);
     g.ort.SetPositionAndRotation(f.g.Szene(ort),Quaternion.Euler(0,-Fahrt.Winkel(weg)*Mathf.Rad2Deg,0));Gastwetter(g);g.Spiele(i<30?"move":"idle",t,dt);
     if(i>=30)g.kopf.hof.r.DreheUm(g.kopf.hof.r.mass.nr["neck_01"],Quaternion.Euler(0,35*dreh,0));
     tracht?.Nachpose(false,false);handel?.Nachpose(null,false,false,dt);
     // Kamera folgt dem gleichmäßigen Weg, nicht dem Hut.
     var mitte=f.g.Szene(ort)+Vector3.up*1.58f;Blick(mitte,.07f,Mathf.Atan2(weg.x,-weg.y)+Mathf.PI+.7f,2.0f);
     if(i<0){yield return null;continue;}
     Foto((fassung==0?"vorher_":"nachher_")+rolle.name+"_"+i.ToString("D3"),720,720);if(i%6==5)yield return null;
    }
   }
   hautAlt=false;tracht?.Dispose();handel?.Dispose();g.Zeige(false);yield return null;
  }
 }

 // Kopf und Haar der drei Männer im Raum der Mütze: größter Abstand von der Achse je Höhe und Winkel, in Zehntelmillimetern.
 // Vorlage für die Tafel in Mützenform.cs.
 IEnumerator Kopfmass(Action<string> Info){
  InsBild(.016f,true);var falk=new FalkBild(held);if(held.haar!=null)held.haar.pruefmaske=0;if(held.flaum!=null)held.flaum.aktiv=false;var r=held.rig;var netz=new Mesh();
  foreach(int profil in new[]{3,4,5}){
   falk.Profil(profil);held.Pose("ruhe",.5f,1);falk.Tick();yield return null;
   var bind=Quaternion.Inverse(r.achsen[r.kopf]);var sitz=Daten.Gruppe("Stirnring",r.gelenke[r.kopf]).transform;sitz.localRotation=bind;
   sitz.localPosition=bind*(new Vector3(0,1.749f,.043f)-Daten.V(r.mass.rest,r.kopf*3));
   foreach(var teil in falk.Darstellung.GetComponentsInChildren<SkinnedMeshRenderer>().Where(x=>x.name=="Haar_Kurzschnitt"||x.name=="Gesicht_und_Haende")){
    teil.BakeMesh(netz,true);var m=sitz.worldToLocalMatrix*teil.transform.localToWorldMatrix;var v=netz.vertices.Select(x=>m.MultiplyPoint3x4(x)).ToArray();
    var tri=netz.triangles;const int W=24,Z=20;var wand=new float[Z,W];float oben=0;
    for(int t=0;t<tri.Length;t+=3)for(int a=0;a<=3;a++)for(int b=0;a+b<=3;b++){var p=(v[tri[t]]*a+v[tri[t+1]]*b+v[tri[t+2]]*(3-a-b))/3f;if(new Vector2(p.x,p.z).magnitude>.2f||p.y<-.08f)continue;oben=Mathf.Max(oben,p.y);
     int h=Mathf.FloorToInt((p.y+.08f)/.012f);if(h<0||h>=Z)continue;int w=Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(p.x,p.z)/(2*Mathf.PI),1)*W)%W;wand[h,w]=Mathf.Max(wand[h,w],new Vector2(p.x,p.z).magnitude);}
    Info("MASS "+profil+" "+teil.name+" oben "+(int)(oben*1e4f));
    for(int h=0;h<Z;h++)Info("MASS "+profil+" "+teil.name+" y "+(int)((-.08f+h*.012f)*1000)+" : "+string.Join(" ",Enumerable.Range(0,W).Select(w=>(int)(wand[h,w]*1e4f))));
   }
   Destroy(sitz.gameObject);
  }
  falk.Dispose();
 }
 // Die Mützen der Mitspieler-Bewohner auf allen drei Männerköpfen: sitzt der Hut am sichtbaren Kopf, bleibt Haar darunter?
 IEnumerator Muetzenprobe(Fahrt f,Action<string> Info,Action<bool,string> Soll){
  var c=CultureInfo.InvariantCulture;InsBild(.016f,true);var falk=new FalkBild(held);if(held.haar!=null)held.haar.pruefmaske=0;if(held.flaum!=null)held.flaum.aktiv=false;var r=held.rig;var netz=new Mesh();
  var stoff=f.Auslagenstoff();var metall=f.Auslagenmetall();
  Info(Werkmuetze.Pruefen(stoff));
  foreach(int profil in new[]{3,4,5}){
   falk.Profil(profil);
   foreach(string beruf in Werkmuetze.Berufe){
    var bind=Quaternion.Inverse(r.achsen[r.kopf]);var sitz=Daten.Gruppe("Stirnring",r.gelenke[r.kopf]).transform;sitz.localRotation=bind;
    sitz.localPosition=bind*(new Vector3(0,1.749f,.043f)-Daten.V(r.mass.rest,r.kopf*3));
    var hut=new Werkmuetze(sitz,beruf,stoff,metall,profil);
    var haar=falk.Darstellung.GetComponentsInChildren<SkinnedMeshRenderer>().First(x=>x.name=="Haar_Kurzschnitt");var kopf=haar.bones.First(b=>b.name=="head");
    Vector3 p0=default;Quaternion q0=default;float weg=0;
    for(int i=0;i<60;i++){held.Pose("gehen",i*.04f,.04f);r.DreheUm(r.mass.nr["neck_01"],Quaternion.Euler(0,30*Mathf.Sin(i*.2f),0));r.Anwenden();falk.Tick();
     var p=sitz.InverseTransformPoint(kopf.position);var q=Quaternion.Inverse(sitz.rotation)*kopf.rotation;if(i==0){p0=p;q0=q;}weg=Mathf.Max(weg,(p-p0).magnitude+Quaternion.Angle(q,q0)*Mathf.Deg2Rad*.12f);}
    // Hutwand als größter Radius je Höhe und Winkel, oben der Scheitel.
    const int W=24;const float H=.012f;var wand=new Dictionary<int,float>();float oben=0;
    foreach(var mf in sitz.GetComponentsInChildren<MeshFilter>()){var m=sitz.worldToLocalMatrix*mf.transform.localToWorldMatrix;var v=mf.sharedMesh.vertices;var tri=mf.sharedMesh.triangles;
     for(int t=0;t<tri.Length;t+=3)for(int a=0;a<=4;a++)for(int b=0;a+b<=4;b++){var p=m.MultiplyPoint3x4((v[tri[t]]*a+v[tri[t+1]]*b+v[tri[t+2]]*(4-a-b))/4f);oben=Mathf.Max(oben,p.y);int k=Mathf.FloorToInt(p.y/H)*W+(int)(Mathf.Repeat(Mathf.Atan2(p.x,p.z)/(2*Mathf.PI),1)*W)%W;wand.TryGetValue(k,out float alt);wand[k]=Mathf.Max(alt,new Vector2(p.x,p.z).magnitude);}}
    haar.BakeMesh(netz,true);var hm=sitz.worldToLocalMatrix*haar.transform.localToWorldMatrix;int raus=0,alle=0;float max=0;
    foreach(var x in netz.vertices){var p=hm.MultiplyPoint3x4(x);if(p.y<.02f)continue;alle++;float d=p.y>oben?p.y-oben:0;int k=Mathf.FloorToInt(p.y/H)*W+(int)(Mathf.Repeat(Mathf.Atan2(p.x,p.z)/(2*Mathf.PI),1)*W)%W;if(d<=0&&wand.TryGetValue(k,out float w))d=new Vector2(p.x,p.z).magnitude-w;if(d>.002f){raus++;max=Mathf.Max(max,d);}}
    Soll(weg<.0005f&&raus==0,Reisegesicht.Name(profil)+" · "+hut.Hutform+" | Kopfknochen gegen Hut "+(weg*1000).ToString("F2",c)+" mm | Haar außerhalb "+raus+" von "+alle+", bis "+(max*1000).ToString("F1",c)+" mm");
    var mitte=sitz.position+Vector3.down*.08f;for(int s=0;s<(profil==3?3:1);s++){Blick(mitte,.10f,s*2.1f+.55f,1.25f);Foto("Muetze_"+profil+"_"+hut.Hutform+"_"+s,560,560);}
    hut.Dispose();Destroy(sitz.gameObject);yield return null;
   }
  }
  falk.Dispose();
 }

 // Völker, Kopfgrößen und Bärte unter jeder Mützenform. Die Umformung geschieht erst beim Zeichnen (Formfeld),
 // deshalb laufen Haar und Hut hier durch dieselbe Abbildung wie im Bild.
 IEnumerator Volkhutprobe(Fahrt f,Action<string> Info,Action<bool,string> Soll){
  var c=CultureInfo.InvariantCulture;InsBild(.016f,true);var falk=new FalkBild(held);if(held.haar!=null)held.haar.pruefmaske=0;if(held.flaum!=null)held.flaum.aktiv=false;var r=held.rig;var netz=new Mesh();
  var stoff=f.Auslagenstoff();var metall=f.Auslagenmetall();
  foreach(int profil in new[]{3,4,5})foreach(string beruf in Werkmuetze.Berufe){
   falk.Profil(profil);
   var bind=Quaternion.Inverse(r.achsen[r.kopf]);var sitz=Daten.Gruppe("Stirnring",r.gelenke[r.kopf]).transform;sitz.localRotation=bind;
   sitz.localPosition=bind*(new Vector3(0,1.749f,.043f)-Daten.V(r.mass.rest,r.kopf*3));
   var hut=new Werkmuetze(sitz,beruf,stoff,metall,profil);
   var haar=falk.Darstellung.GetComponentsInChildren<SkinnedMeshRenderer>().First(x=>x.name=="Haar_Kurzschnitt");
   for(int volk=0;volk<3;volk++)foreach(int gross in new[]{-1,0,1}){
    if(gross==0&&volk==0)continue;
    var g=new Eigenfigur{version=Eigenfigur.Version,volk=volk,bart=1+volk};g.Setze((int)Figurform.F.Kopf,gross);
    held.Gestalten(g,cam);if(held.haar!=null)held.haar.pruefmaske=0;falk.Gestalten(g);held.Pose("ruhe",.5f,1);falk.Tick();var form=held.form;form.Berechne();
    var rein=held.ort.worldToLocalMatrix;
    haar.BakeMesh(netz,true);var hv=netz.vertices;var hm=rein*haar.transform.localToWorldMatrix;
    var haarP=new List<Vector3>();for(int i=0;i<hv.Length;i+=7){var q=hm.MultiplyPoint3x4(hv[i]);if(sitz.InverseTransformPoint(held.ort.TransformPoint(q)).y>.0f)haarP.Add(form.Lokal(q));}
    // Hut im Bild: Jagdmetall formt jeden Punkt mit (Formfeld.cginc). Zum Vergleich derselbe Hut starr, nur am Kopfgelenk verschoben.
    var fuss=rein.MultiplyPoint3x4(sitz.position);var ziel=form.Lokal(fuss);var dreh=Quaternion.Inverse(rein.rotation*sitz.rotation);
    string text="";bool gut=false;
    foreach(bool starr in new[]{false,true}){
     const float mass=1;
     const int W=24;const float H=.012f;var wand=new Dictionary<int,float>();float oben=0;
     foreach(var mf in sitz.GetComponentsInChildren<MeshFilter>()){var m=rein*mf.transform.localToWorldMatrix;var v=mf.sharedMesh.vertices;var tri=mf.sharedMesh.triangles;
      for(int i=0;i<v.Length;i++){var q=m.MultiplyPoint3x4(v[i]);v[i]=dreh*(starr?q-fuss:form.Lokal(q)-ziel);}
      void Wand(Vector3 p){oben=Mathf.Max(oben,p.y);int k=Mathf.FloorToInt(p.y/H)*W+(int)(Mathf.Repeat(Mathf.Atan2(p.x,p.z)/(2*Mathf.PI),1)*W)%W;wand.TryGetValue(k,out float alt);wand[k]=Mathf.Max(alt,new Vector2(p.x,p.z).magnitude);}
      foreach(var p in v)Wand(p);for(int t=0;t<tri.Length;t+=3)Wand((v[tri[t]]+v[tri[t+1]]+v[tri[t+2]])/3);}
     int raus=0,alle=0;float max=0;
     foreach(var x in haarP){var p=dreh*(x-ziel)/mass;if(p.y<.02f)continue;alle++;float d=p.y>oben?p.y-oben:0;int k=Mathf.FloorToInt(p.y/H)*W+(int)(Mathf.Repeat(Mathf.Atan2(p.x,p.z)/(2*Mathf.PI),1)*W)%W;if(d<=0&&wand.TryGetValue(k,out float w))d=new Vector2(p.x,p.z).magnitude-w;if(d>.002f){raus++;max=Mathf.Max(max,d);}}
     bool ok=raus<=alle*.002f;if(!starr)gut=ok;
     text+=" | "+(starr?"starr wäre ":"mitgeformt ")+raus+" von "+alle+", bis "+(max*1000).ToString("F1",c)+" mm";
    }
    Soll(gut,Reisegesicht.Name(profil)+" · "+hut.Hutform+" · "+Figurform.VolkNamen[volk]+" · Kopf "+gross+" ("+form.mass.kopf.ToString("F3",c)+")"+text);
    if(volk>0&&gross==0&&(profil==3||beruf=="schmied")){var kopf=form.Punkt(sitz.position);Blick(kopf+Vector3.down*.06f,.08f,.7f,1.5f);yield return null;Foto("Volk_"+profil+"_"+hut.Hutform+"_"+Figurform.VolkNamen[volk]+"_"+gross,480,480);}
   }
   held.Gestalten(null,cam);if(held.haar!=null)held.haar.pruefmaske=0;hut.Dispose();Destroy(sitz.gameObject);yield return null;
  }
  falk.Dispose();
 }
 // Woher kommt der helle Schein um die weiße Backhaube: vom Stoffwert oder vom Leuchthof des Films?
 IEnumerator Haubenschein(Fahrt f,Action<string> Info){
  var c=CultureInfo.InvariantCulture;var g=GastImSpiel(3);g.Zeige(true);var tracht=Berufstracht.Versuche(g,Berufstracht.Baecker);var film=cam.GetComponent<Film>();
  var ort=f.g.Szene(platz0(f));g.ort.SetPositionAndRotation(ort,Quaternion.Euler(0,40,0));Gastwetter(g);g.Spiele("idle",1,1);tracht.Nachpose(false,false);
  var hut=g.ort.GetComponentsInChildren<Transform>(true).First(t=>t.name.EndsWith("Backhaube"));
  var stoffe=g.ort.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Where(m=>m&&m.HasProperty("_Farbe")).Distinct().Select(m=>(m,x:m.GetColor("_Farbe"))).Where(t=>t.x.maxColorComponent>.42f).ToArray();
  foreach(var (m,x) in stoffe)Info("heller Stoff "+m.name+" | linear "+x.r.ToString("F2",c)+" "+x.g.ToString("F2",c)+" "+x.b.ToString("F2",c));
  Info("Belichtung "+film.belichtung.ToString("F2",c)+" | Leuchthof an "+film.glanz);bool alt=film.glanz;
  foreach(float mass in new[]{1f,.85f,.72f,.6f})foreach(bool hof in new[]{true,false}){
   foreach(var (m,x) in stoffe)m.SetColor("_Farbe",new Color(x.r*mass,x.g*mass,x.b*mass,x.a));
   for(int s=0;s<2;s++){Blick(hut.position+Vector3.down*.16f,.08f,s*2.1f+.6f,1.7f);film.glanz=hof;yield return null;Foto("Schein_"+(int)(mass*100)+"_"+(hof?"mit":"ohne")+"_"+s,720,720);}
  }
  film.glanz=alt;
 }
}
}
