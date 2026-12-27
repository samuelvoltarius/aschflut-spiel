using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Teil der Gegnerprobe: Oberarten (G1), eigene Töne und Haltungen in Kloster und Meer (O23).
public partial class Ablauf {
 void GpArten(Kampfmessung m){
  string text="";bool gut=true;int fangbar=0;
  for(int g=0;g<4;g++){
   var f=new Fahrt(0,0,g,6088227);gut&=f.g.monsters.Length==Oberarten.Arten&&f.g.elites.Length==Oberarten.Anfuehrer&&f.g.id==g;int n=0;
   for(int k=0;k<Oberarten.Arten;k++)for(int e=0;e<(k<9?2:1);e++){
    var z=f.Stelle(k,f.g.zones[1].P,1,e==1);var a=f.OberartVon(z);bool fang=f.Fangbar(z);
    gut&=(int)a>=0&&(int)a<Oberarten.Name.Length&&(!fang||a==Oberart.Tier&&z.Boss<0);if(fang&&e==0)n++;
    z.ruf=true;gut&=!f.Fangbar(z);z.ruf=false;z.hp=0;gut&=!f.Fangbar(z);
   }
   fangbar+=n;text+=(g>0?", ":"")+"Gebiet "+g+": "+n;
  }
  m.Fall(gut&&fangbar==16,"Jeder Gegner hat genau eine Oberart; fangbar sind nur Tiere, nie Bosse, Gerufene oder Gefallene","fangbare Arten "+text);
  gut=true;text="";var werte=new List<float[]>();
  for(int i=0;i<3;i++)for(int j=0;j<2;j++){
   var d=Gegnerrufe.Rechne(i,j==1);float spitze=0,summe=0;foreach(float x in d){spitze=Max(spitze,Abs(x));summe+=x*x;}
   gut&=Abs(spitze-.8f)<.01f&&Abs(d[0])<.01f&&Abs(d[d.Length-1])<.02f;werte.Add(d);text+=(text==""?"":", ")+Gegnerrufe.Anlass[i]+(j==1?" Gehäuse ":" Kehle ")+(d.Length/(float)Gegnerrufe.Rate).ToString("F2")+" s/"+Sqrt(summe/d.Length).ToString("F2");
  }
  for(int a=0;a<werte.Count;a++)for(int b=a+1;b<werte.Count;b++){int n=Min(werte[a].Length,werte[b].Length);float ab=0,aa=0,bb=0;for(int i=0;i<n;i++){ab+=werte[a][i]*werte[b][i];aa+=werte[a][i]*werte[a][i];bb+=werte[b][i]*werte[b][i];}gut&=Abs(ab)/Sqrt(aa*bb)<.5f;}
  m.Fall(gut,"Horchen, Flucht und Aufgeben haben je zwei eigene, unterscheidbare Töne ohne Knacken",text);
  for(int i=0;i<3;i++)for(int j=0;j<2;j++)TonSchreiben(Path.Combine(report,"Ton_"+Gegnerrufe.Anlass[i]+(j==1?"_Gehaeuse":"_Kehle")+".wav"),werte[i*2+j]);
 }
 static void TonSchreiben(string pfad,float[] d){
  using var w=new BinaryWriter(File.Create(pfad));void T(string s){foreach(char c in s)w.Write((byte)c);}
  T("RIFF");w.Write(36+d.Length*2);T("WAVEfmt ");w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(Gegnerrufe.Rate);w.Write(Gegnerrufe.Rate*2);w.Write((short)2);w.Write((short)16);T("data");w.Write(d.Length*2);
  foreach(float x in d)w.Write((short)(Clamp(x,-1,1)*32000));
 }
 IEnumerator GpFremdePosen(Kampfmessung m){
  string[] lage={"Neutral","Ruhen","Fressen","Horchen","Flucht","Aufgeben"};int L=lage.Length;const int B=360,H=280;
  for(int gebiet=0;gebiet<2;gebiet++){
   var f=new Fahrt(0,0,gebiet,6088227);f.s.level=5;Einschiffen(f);yield return null;string vorher=fenster;fenster="";still=standbild=false;var n=new Kampfmessung(f);
   var kam=new GameObject("Artenkamera").AddComponent<Camera>();kam.CopyFrom(cam);kam.enabled=false;kam.fieldOfView=24;var rt=new RenderTexture(B,H,24);kam.targetTexture=rt;
   var bogen=new Texture2D(B*L,H*9,TextureFormat.RGB24,false);string schwach="";int rufe=0;
   for(int k=0;k<9;k++){
    Vector3[] grundOrt=null;Quaternion[] grundDreh=null;
    for(int l=0;l<L;l++){
     n.Frisch(0);var z=n.Gegner(k,4.5f);var platz=z.ort;z.los=77;z.id=900001;f.k.zeit=40;
     for(int i=0;i<24;i++){
      z.ort=platz;z.winkel=PI*.5f;z.bewegt=false;z.starr=0;z.warten=1e6f;z.alarm=0;z.ergeben=l==5;z.gnade=0;z.flucht=l==4?2:0;z.verdacht=l==3?2:0;z.reizort=platz;z.tat=l==1?Tat.Ruhen:l==2?Tat.Fressen:Tat.Keine;z.tatzeit=9;z.tatziel=platz;f.p.hueter=9;f.p.ort=platz-Vector2.up*9;f.k.zeit=40;
      leute.TryGetValue(z,out var a);if(a==null){Bildgang(Fahrt.Takt);leute.TryGetValue(z,out a);if(a==null)continue;}
      a.ort.SetPositionAndRotation(f.g.Szene(platz),Quaternion.Euler(0,-z.winkel*Rad2Deg,0));a.Spiele("idle",1.1f,1);a.Haltung(Gegnerlage(f,z),1.1f,.08f);
     }
     if(!leute.TryGetValue(z,out var g)){schwach+=" "+f.g.monsters[k].name+" fehlt (Fenster „"+vorher+"“, still "+still+", Leben "+z.hp+", Abstand "+Vector2.Distance(z.ort,f.p.ort).ToString("F1")+", Gegner "+f.k.gegner.Count+")";break;}
     var teile=g.ort.GetComponentsInChildren<Transform>();if(l==0){grundOrt=System.Array.ConvertAll(teile,q=>g.ort.InverseTransformPoint(q.position));grundDreh=System.Array.ConvertAll(teile,q=>q.localRotation);}
     else{float w=0;for(int j=0;j<teile.Length;j++)w=Max(w,Quaternion.Angle(grundDreh[j],teile[j].localRotation)+Vector3.Distance(grundOrt[j],g.ort.InverseTransformPoint(teile[j].position))*30);float neig=g.Kopfneigung;if(l==3?neig<.03f:neig>-.03f)schwach+=" "+f.g.monsters[k].name+"/"+lage[l]+" Neigung falsch "+neig.ToString("F2");if(w<6)schwach+=" "+f.g.monsters[k].name+"/"+lage[l]+" "+w.ToString("F1");}
     foreach(var a in leute)if(a.Key!=z)a.Value.Zeige(false);
     var mitte=f.g.Szene(platz,z.hoch*.45f);float weite=z.hoch*1.7f+2.2f;kam.transform.position=mitte+new Vector3(.55f*weite,.42f*weite,1.45f*weite);kam.transform.LookAt(mitte);kam.Render();
     RenderTexture.active=rt;bogen.ReadPixels(new Rect(0,0,B,H),l*B,(8-k)*H);RenderTexture.active=null;
    }
    // Der Ruf selbst: ein Geräusch in Hörweite löst ihn über den normalen Weg aus.
    n.Frisch(0);var q2=n.Gegner(k,gebiet==2?9:5);f.p.ort=q2.ort-Vector2.up*14;q2.alarm=0;q2.verdacht=0;f.p.hueter=9;f.Geraeusch(q2.ort+Vector2.right*2,8);f.Tick(Fahrt.Takt);if(f.ausgabe.Exists(x=>x.art=="horch"&&x.id==q2.id))rufe++;f.ausgabe.Clear();yield return null;
   }
   bogen.Apply();File.WriteAllBytes(Path.Combine(report,"Posen_Gebiet"+gebiet+".png"),bogen.EncodeToPNG());Destroy(kam.gameObject);rt.Release();
   m.Fall(schwach==""&&rufe==9,(gebiet==0?"Kloster":"Meer")+": eigene Haltungen und Horchruf je Art",schwach==""?"9 Arten, 5 Lagen, Horchrufe "+rufe:"zu schwach:"+schwach+", Horchrufe "+rufe);
  }
 }
}
}
