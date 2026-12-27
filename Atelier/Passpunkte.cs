using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // Messung ohne Eingriff: Futter.Anker (Sitz) gegen die Eichpunkte der Brust in
 // Sichtschutz.cginc (SchutzDeckung). Die Shader-Datei bleibt maßgeblich; diese
 // Kopie dient nur dem Vergleich und wird in der Probe nie zurückgeschrieben.
 static readonly Vector2[] schutzEich={new Vector2(.1149f,1.3699f),new Vector2(.1150f,1.3650f),new Vector2(.1076f,1.3733f)};
 // Stoffarten, die lageRelativ() mit _Einsatz auswerten (Haut, Futter, Beine, Tüll).
 static readonly int[] einsatzArten={0,1,2,21,33};
 static int PassNaechster(IReadOnlyList<Vector3> uv,Vector3 p,out float abstand){
   int best=-1;float ab=float.MaxValue;
   for(int i=0;i<uv.Count;i++){
      float f=(uv[i]-p).sqrMagnitude;
      if(f<ab){ab=f;best=i;}
   }
   abstand=Sqrt(ab);return best;
 }
 static bool PassGleich(Vector4 a,Vector4 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z&&a.w==b.w;
 // Index und Abstand je Fläche und Bezugspunkt, flach: (Fläche*4+Punkt)*2.
 static List<float> PassWerte(Stoffanker[] flaechen,Vector3[] bezug){
   var w=new List<float>();
   foreach(var f in flaechen)foreach(var p in bezug){w.Add(PassNaechster(f.Muster,p,out float d));w.Add(d);}
   return w;
 }
 static bool PassGleich(List<float> a,List<float> b){
   if(a.Count!=b.Count)return false;
   for(int i=0;i<a.Count;i++)if(a[i]!=b[i])return false;
   return true;
 }
 // Welche Materialien der Hautfläche zeichnen diesen Eckpunkt wirklich.
 static string PassUntergruppe(SkinnedMeshRenderer r,int index){
   var netz=r.sharedMesh;var mat=r.sharedMaterials;string s="";
   for(int m=0;m<netz.subMeshCount&&m<mat.Length;m++)
      if(Array.IndexOf(netz.GetIndices(m),index)>=0)s+=(s==""?"":"+")+mat[m].name;
   return s==""?"-":s;
 }
 // Alle Figur-Materialien unter der Figur: Selektor _Id, Registrierung in stoff,
 // _Einsatz/_Passmass. Ein fehlender _Einsatz (y<1) schaltet lageRelativ() auf den
 // festen Ersatz 1,335 m um, also rund 3,5 cm unter dem Eichpunkt.
 List<string> PassMaterial(Spielerin h,Vector4 einsatz,Vector4 mass,string kopf,bool melden){
   var fehler=new List<string>();var gesehen=new HashSet<Material>();
   foreach(var r in h.figur.GetComponentsInChildren<Renderer>(true))foreach(var m in r.sharedMaterials){
      if(!m||!gesehen.Add(m)||m.shader==null||m.shader.name!="Aschflut/Figur")continue;
      // Fehlende Selektoren sind ein Befund und kein Grund zum Überspringen; _Art und _Id sind Int wie bei SetInt.
      if(!m.HasInt("_Art")||!m.HasInt("_Id")){
         fehler.Add($"{m.name}: Selektor fehlt (_Art {m.HasInt("_Art")} · _Id {m.HasInt("_Id")})");
         continue;
      }
      int art=m.GetInt("_Art"),sel=m.GetInt("_Id");
      bool hatEinsatz=m.HasProperty("_Einsatz")&&m.HasProperty("_Passmass");
      // Nur Stoffarten aus einsatzArten werten _Einsatz aus; für alle anderen ist das Fehlen kein Befund.
      if(!hatEinsatz&&Array.IndexOf(einsatzArten,art)<0){
         if(melden)Log($"{kopf} · Material {m.name} · Art {art} · _Id {sel} · ohne _Einsatz (nicht ausgewertet)");
         if(sel!=h.id)fehler.Add($"Falscher Selektor _Id {sel} statt {h.id} in {m.name}");
         continue;
      }
      if(!hatEinsatz){
         fehler.Add($"{m.name}: Art {art} braucht _Einsatz/_Passmass, Eigenschaft fehlt");
         continue;
      }
      var e=m.GetVector("_Einsatz");var pm=m.GetVector("_Passmass");
      bool registriert=h.stoff.TryGetValue(m.name,out var reg)&&reg==m;
      bool braucht=Array.IndexOf(einsatzArten,art)>=0;
      bool gesetzt=e.y>=1&&e.w>=1;
      if(melden)Log($"{kopf} · Material {m.name} · Art {art} · _Id {sel} · registriert {registriert} · _Einsatz {e.x:F5}/{e.y:F5}/{e.z:F5}/{e.w:F5} · _Passmass {pm.x:F5}/{pm.y:F5}/{pm.z:F5} · wirksam {(gesetzt?"Sitz":"Ersatz 1,335 m")}{(braucht?"":" (nicht ausgewertet)")}");
      if(sel!=h.id)fehler.Add($"Falscher Selektor _Id {sel} statt {h.id} in {m.name}");
      if(!registriert)fehler.Add($"Material {m.name} nicht in Spielerin.stoff");
      if(!braucht)continue;
      if(!gesetzt)fehler.Add($"{m.name}: _Einsatz fehlt, Ersatz 1,335 m wirksam");
      else if(!PassGleich(e,einsatz)||!PassGleich(pm,mass))fehler.Add($"{m.name}: _Einsatz/_Passmass weicht vom Futter.Anker ab");
   }
   return fehler;
 }
 IEnumerator Passpunkte(){
    Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
    versteckt=true;
    // Alle drei Figuren bleiben bekleidet; nur Schnitt, Pose und Lagen der Tüllprobe wechseln.
    foreach(int q in new[]{1,0,2}){
       if(rolle!=q)Modell(q);
       var h=held;h.schaden.reaktion=false;h.pflege.automatik=false;
       h.schnitt=1;h.farbe=1;h.ruecken=false;
       var fu=h.futter;
       foreach(bool innen in new[]{false,true}){
          if(innen)Faserprobe(true);else{h.Anziehen();Ausschnitt(1,true);}
          for(int i=0;i<8;i++)Rahmen(.032f,1440,900);
          yield return null;
          string lagen="";foreach(bool an in h.lagen)lagen+=an?"1":"0";
          string kopf=$"Passpunkte {q} {Daten.Namen[h.id]} {(innen?"Innenlage":"Ausstattung")}";
          Log($"{kopf} · Lagen {lagen} · Schnitt {h.schnitt} · Tüll {h.tuell:F3} · Futter oben {fu.oben} unten {fu.unten} · Netz {fu.netz.enabled} · Innenteil {h.abdeckung.innen.enabled}");
          Vector3 l=fu.Anker(0),r=fu.Anker(1);
          var einsatz=new Vector4(Abs(l.x),l.y,Abs(r.x),r.y);var mass=new Vector4(l.z,r.z,Futter.Radius,0);
          var eich=schutzEich[h.id];
          // Bezug 0/2: Futter.Sitz links/rechts, 1/3: Eichpunkt der Brust mit derselben Tiefe.
          var bezug=new[]{l,new Vector3(eich.x,eich.y,l.z),r,new Vector3(-eich.x,eich.y,r.z)};
          var altmm=new[]{new Vector3(114.9f,1336.5f,187.1f),new Vector3(115,1331.4f,192.1f),new Vector3(107.8f,1344.1f,179.2f)}[h.id]*.001f;
          for(int s=0;s<2;s++){
             var sitz=bezug[s*2];var punkt=bezug[s*2+1];
             // Vorzeichenbehaftet: Seite 0 bei +x, Seite 1 bei -x, jeweils auf 0,1 mm genau.
             Check(Abs(sitz.x-punkt.x)<.0001f&&Abs(sitz.y-punkt.y)<.0001f,$"Passpunkte: Sitz weicht vom freigegebenen Eichpunkt ab (x {(sitz.x-punkt.x)*1000:F2} y {(sitz.y-punkt.y)*1000:F2} mm) · Seite {s}");
             Check((s==0?sitz.x>0:sitz.x<0)&&sitz.z>.12f,"Passpunkte: Sitz auf falscher Seite oder ohne Tiefe · Seite "+s);
             Log($"{kopf} · Seite {s} · Anker {sitz.x:F5}/{sitz.y:F5}/{sitz.z:F5} · Eichpunkt {punkt.x:F5}/{punkt.y:F5} · Sitz minus Eich x {(Abs(sitz.x)-Abs(punkt.x))*1000:F2} y {(sitz.y-punkt.y)*1000:F2} mm · Tüllprobe-Referenz minus Sitz y {(altmm.y-sitz.y)*1000:F2} mm · Radius {Futter.Radius*1000:F1} mm · Tiefe {sitz.z:F5}");
          }
          Log($"{kopf} · _Einsatz {einsatz.x:F5}/{einsatz.y:F5}/{einsatz.z:F5}/{einsatz.w:F5} · _Passmass {mass.x:F5}/{mass.y:F5}/{mass.z:F5}");
          var fehler=PassMaterial(h,einsatz,mass,kopf,true);
          foreach(var f in fehler)Log($"{kopf} · BEFUND {f}");
          Check(fehler.Count==0,"Passpunkte: Material, Selektor oder Einsatz");
          using(var haut=new Stoffanker(h,h.rig.haut))
          using(var teil=new Stoffanker(h,h.abdeckung.innen)){
             var net=h.pflege.innenhaut;
             var flaechen=new[]{haut,net,teil};var namen=new[]{"Haut","Futter","Innenteil"};
             void Lesen(){fu.Kopie();haut.Lese();net.Lese();teil.Lese();}
             Lesen();
             var basis=PassWerte(flaechen,bezug);
             var index=new int[3,4];
             for(int a=0;a<3;a++)for(int p=0;p<4;p++){
                index[a,p]=(int)basis[(a*4+p)*2];
                Log($"{kopf} · {namen[a]} · {(p%2==0?"Sitz":"Eich")} {p/2} · UV1-Index {index[a,p]} bei {flaechen[a].Muster[index[a,p]].x:F5}/{flaechen[a].Muster[index[a,p]].y:F5}/{flaechen[a].Muster[index[a,p]].z:F5} · nächster Abstand {basis[(a*4+p)*2+1]*1000:F2} mm{(a==0?" · Material "+PassUntergruppe(h.rig.haut,index[a,p]):"")}");
             }
             for(int p=0;p<4;p++){
                var uv=haut.Muster[index[0,p]];
                Check((net.Muster[index[1,p]]-uv).sqrMagnitude<1e-10f&&(teil.Muster[index[2,p]]-uv).sqrMagnitude<1e-10f,"Passpunkte: UV1-Index weicht zwischen Haut, Futter und Innenteil ab");
             }
             float ruheLuecke=(haut.Punkt(index[0,0])-haut.Punkt(index[0,1])).magnitude;
             Log($"{kopf} · Abstand Sitz-Eich links in der Ausgangspose {ruheLuecke*1000:F2} mm");
             // Misst einen Takt: Abweichung Haut/Futter an den vier Punkten und Lücke Sitz/Eich.
             (float abweichung,float luecke) Takt(string was){
                Lesen();
                Check(fu.Anker(0)==l&&fu.Anker(1)==r,"Passpunkte: Futter.Anker hat sich bewegt · "+was);
                Check(PassGleich(PassWerte(flaechen,bezug),basis),"Passpunkte: UV1-Index oder Abstand verändert · "+was);
                var f2=PassMaterial(h,einsatz,mass,kopf,false);
                Check(f2.Count==0,"Passpunkte: "+(f2.Count>0?f2[0]:"")+" · "+was);
                Check(fu.oben==!h.lagen[0]&&fu.unten==!h.lagen[1]&&fu.netz.enabled==(fu.oben||fu.unten),"Passpunkte: Unterwäsche unter getragenem Kleid · "+was);
                Check(!innen||(fu.netz.enabled&&fu.oben&&fu.unten),"Passpunkte: Innenlage ohne Unterwäsche · "+was);
                Check(innen||(!fu.netz.enabled&&!fu.mitte.ausgabe.enabled),"Passpunkte: Unterwäsche unter Ausstattung · "+was);
                Check(h.stoff["lining"].GetFloat("_ZWrite")>.99f,"Passpunkte: deckende Grundlage fehlt · "+was);
                float ab=0;
                for(int p=0;p<4;p++)ab=Max(ab,(haut.Punkt(index[0,p])-net.Punkt(index[1,p])).magnitude);
                Check(ab<.0015f,$"Passpunkte: Haut und Futter laufen auseinander ({ab*1000:F2} mm) · "+was);
                return (ab,(net.Punkt(index[1,0])-net.Punkt(index[1,1])).magnitude);
             }
             foreach(string key in new[]{"atelier","gehen","laufen"}){
                float maxAb=0,lo=1000,hi=0;
                for(int t=0;t<12;t++){
                   h.Pose(key,t*.1f,.05f,true,0);
                   yield return null;
                   var m=Takt(key+" "+t);
                   maxAb=Max(maxAb,m.abweichung);lo=Min(lo,m.luecke);hi=Max(hi,m.luecke);
                }
                Log($"{kopf} · Pose {key} · 12 Takte · Haut gegen Futter max {maxAb*1000:F3} mm · Abstand Sitz-Eich links posiert {lo*1000:F2} – {hi*1000:F2} mm · Werte stabil");
             }
             foreach(int k in new[]{1,3,6,0,2,4,5}){
                h.schnitt=k;h.tuell=.285f;h.Anziehen();
                h.Pose("atelier",0,.05f,true,0);
                yield return null;
                var m=Takt("Schnitt "+k);
                Log($"{kopf} · Schnitt {k} · Lagen {fu.netz.sharedMaterial.GetVector("_Lagen")} · Haut gegen Futter {m.abweichung*1000:F3} mm · Abstand Sitz-Eich links {m.luecke*1000:F2} mm · Werte stabil");
             }
             h.schnitt=1;h.tuell=.285f;h.Anziehen();
             h.Pose("atelier",0,.05f,true,0);
             yield return null;
             Takt("Ausgang");
          }
       }
    }
    ZumTitel();Log("Passpunkte beendet");Application.Quit(0);
 }
}
}
