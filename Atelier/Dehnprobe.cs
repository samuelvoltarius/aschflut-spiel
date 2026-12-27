using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Dehnprobe(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
   foreach(int q in Flag("--alle")?new[]{1,0,2}:new[]{1}){
      if(rolle!=q)Modell(q);
      var h=held;var d=h.dehnung;var r=h.rig;
      h.wetter.Normal();h.pflege.Neu();h.pflege.automatik=false;
      h.klima.Reset();h.schaden.reaktion=false;
      for(int i=0;i<6;i++)h.lagen[i]=true;
      h.Anziehen();Ausschnitt(2,true);
      dehnAnsicht=still=langsam=versteckt=false;leiste=0;SpielerPose("atelier");
      for(int i=0;i<8;i++)Bildgang(.04f);
      Prueftaste(KeyCode.F4);Klicke(1330,232);
      Check(leiste==3&&labor==Kraefte,"Kräfte fehlt");
      Klicke(1256,781);Check(dehnAnsicht,"Bewegungsproben fehlt");
      Klicke(1113,283);Check(folge=="beugen","Vorbeugen fehlt");
      Klicke(1291,567);
      for(int j=0;j<68&&!still;j++){Bildgang(.04166f);if(Flag("--echt")||j%10==0)yield return null;}
      Check(still&&Abs(abschnitt-Dehnung.Ankunft)<.001f,"Halten");
      yield return Beleg("Zehengriff"+q);
      var vor=r.stelle[r.kopf];var fr=r.stelle[r.mass.nr["middle_03_l"]];
      Bildgang(.021f);
      Check(Vector3.Distance(r.stelle[r.kopf],vor)<.00065f&&Vector3.Distance(r.stelle[r.mass.nr["middle_03_l"]],fr)<.00065f,"Drift in Pause");
      Klicke(1202,606);Check(still&&abschnitt>Dehnung.Ankunft,"Einzelschritt fehlt");
      Klicke(1300,281);Klicke(1110,362);
      Check(folge=="strecken"&&d.bein==-1,"Standbein wählen");
      versteckt=true;Bildgang(0);
      for(int ii=0;ii<2;ii++){
         if(ii==1){Umschalten(5);Umschalten(4);if(!Flag("--lang")){Umschalten(3);Umschalten(2);Umschalten(1);}}
         using(var tafel=new Proben(360,468,4,2)){
            int id=0;
            foreach(string k in new[]{"beugen","strecken"}){
               var liste=k=="beugen"?new[]{.5f,.99f,1.58f,2.4f}:new[]{2.35f,2.37f,2.39f,2.41f};
               var beine=new[]{0,-1,1,1};
               var richtungen=new[]{0,90,-90,180};
               float alt=0;
               for(int row=0;row<4;row++){
                  if(k=="strecken"){
                     alt=0;d.bein=beine[row];d.richtung=richtungen[row];
                  }
                  float bis=liste[row];
                  for(float t=alt;t<bis;){
                     float dt=Min(1f/25,bis-t);t+=dt;
                     h.Pose(k,t,dt,true,.224f);
                     if(Flag("--echt")||RoundToInt(t*25)%15==0)yield return null;
                  }
                  alt=bis;
                  var top=r.stelle[r.kopf];var f0=h.tritt.Spielraum(0);var f1=h.tritt.Spielraum(1);
                  float dist=0;
                  foreach(var j in r.mass.folge){
                     var a=r.mass.parent[j];
                     if(a<0||j==r.becken)continue;
                     float mm=(r.stelle[j]-r.stelle[a]).magnitude;
                     Check(!float.IsNaN(mm)&&mm<1,"Ungültiges Gelenk "+j);
                     dist=Max(dist,mm);
                  }
                  if(h.lagen[1])for(int j=0;j<2;j++){
                     var m=h.hueftketten.Messung(j);
                     Log($"Kette {q}/{j} · {Daten.Namen[h.id]} · {ii}/{id} · Länge {m.x*1000:F2} · Abweichung {m.y*1000:F2} · Anker {m.z*1000:F2} · Fall {m.w*1000:F2}");
                     Check(m.z<.0002f&&Abs(m.x-.648f)<.001f&&m.y<.00032f,"Hüftkette abgelöst");
                  }
                  Log($"Zopf {h.haar.wahl} · Kopf {h.haar.Neigung:F2} · Neigung {h.haar.Schwanz:F2} · Spitzenwinkel {h.haar.Seitneigung:F2}");
                  h.haar.PruefeZopf(k=="beugen"&&row==3);
                  Log($"Dehnen {q} · {Daten.Namen[h.id]} · {ii}/{id} · {k} · Abstand {1000*d.abstand[0]:F2}/{1000*d.abstand[1]:F2} · Boden {1000*f0:F2}/{1000*f1:F2} · Kopf {top:F3} · Mitte {h.lastpfad.mitte:F3} · links {h.lastpfad.links:F1} rechts {h.lastpfad.rechts:F1}");
                  if(k=="strecken"&&d.bein!=0)Check((d.bein<0?f1:f0)>.101f&&(d.bein<0?f0:f1)<.01f,"Falscher Fuß");
                  if(k=="beugen"&&row==3)Check(Min(d.abstand[0],d.abstand[1])>=0&&Max(d.abstand[0],d.abstand[1])<.0026f,"Fuß nicht erreicht");
                  float ziel=k=="strecken"?1.046f:Lerp(.894f,.565f,d.anteil);
                  float winkel=k=="strecken"?(row==3?1.24f:.12f):row==3&&ii==1?.29f:1.47f;
                  yield return null;
                  spiegel.Tick();PortraetBlick(h.ort.TransformPoint(new Vector3(0,ziel,.044f)),.063f,winkel,k=="strecken"?1.855f:1.556f-.485f*d.anteil);
                  tafel.Bild(cam,id++);
                  if(k=="beugen"&&row==3){
                     var back=new Mesh();
                     foreach(var piece in h.teile){
                        if(!piece.enabled||!(piece is SkinnedMeshRenderer netz))continue;
                        netz.BakeMesh(back,true);
                        var mat=h.ort.worldToLocalMatrix*netz.transform.localToWorldMatrix;
                        var tief=new Vector3(0,0,-.22f);
                        foreach(var p in back.vertices){
                           var e=mat.MultiplyPoint3x4(p);
                           if(e.y>.39f&&e.z<tief.z)tief=e;
                        }
                        if(tief.z<-.22f)Log($"Ausleger {netz.name} · Ort {tief:F3}");
                     }
                     Daten.Entferne(back);
                     using(var detail=new Proben(453,462,3,1)){
                        for(int j=0;j<3;j++){
                           PortraetBlick(h.ort.TransformPoint(new Vector3(0,.103f,.14f)),.255f,.044f+.609f*j,.377f);
                           detail.Bild(cam,j);
                        }
                        detail.Sichern("Finger"+q+"_"+ii);
                     }
                  }
               }
            }
            tafel.Sichern("Dehnen"+q+"_"+ii);
         }
      }
   }
   ZumTitel();Log("Dehnprobe beendet");Application.Quit(0);
 }
}
}
