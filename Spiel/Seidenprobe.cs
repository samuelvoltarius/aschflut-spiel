using System.Collections;
using System.Globalization;
using System.Linq;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // O55: Gehen, Anhalten, Stehen. Wie weit steht der untere Rand der oberen Seidenbahnen vom Leib ab?
 // Beide Fassungen im selben Lauf. Bilder nur als ganze Figur.
 IEnumerator Seidenprobe(){
  var c=CultureInfo.InvariantCulture;int fehler=0;Bereit();ton.stumm=true;versteckt=true;
  void Info(string t)=>Log("SEIDE | "+t);
  int profil=int.Parse(Arg("--profil","0"),c);const float dt=1/24f;
  if(Flag("--anlauf")){yield return Seidenanlauf(profil,Info);yield break;}
  if(Flag("--waten")){yield return Watprobe(profil,Info);yield break;}
  if(Flag("--schwimmen")){yield return Schwimmstoffprobe(profil,Info);yield break;}
  if(Flag("--reiten")){yield return Reitstoffprobe(profil,Info);yield break;}
  if(Flag("--posen")){yield return Seidenposen(profil,Info);yield break;}
  float standVorher=0;foreach(bool alt in new[]{true,false}){
   Seidenbahn.ungehalten=alt;string name=alt?"vorher":"nachher";
   var f=new Fahrt(profil,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.g.altar.P;Einschiffen(f);f.DorfWetter=()=>new Vector4(0,16,0,1);
   var start=f.g.Nahe(f.p.ort+new Vector2(3,4),1.2f,true,f.p.ort);Vector2 weg=Vector2.right;float weit=-1;
   for(int i=0;i<16;i++){var r=new Vector2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8));float w=0;while(w<6&&f.g.Frei(start+r*w,.7f,true,true))w+=.25f;if(w>weit){weit=w;weg=r;}}
   f.p.ort=start;f.p.winkel=f.p.richtung=Fahrt.Winkel(weg);InsBild(.016f,true);for(int i=0;i<30;i++){InsBild(dt);if(i%10==9)yield return null;}
   Info(name+" | Profil "+profil+" | obere Bahnen sichtbar "+held.abdeckung.bahnen.Take(2).Count(b=>b.Aktiv));
   float ging=0;var fall=new float[4];var rand=new float[11];var ende=rand;var spalt=new[]{-1f,-1f,-1f};int drunter=0,wann=0,spitzeBild=-1,spitzeSpalte=0;float spitze=0;string spitzeText="";
   for(int i=0;i<130;i++){
    bool geht=i*dt<2.2f&&ging<weit-.6f;var a=f.p.ort;f.k.gegner.Clear();f.Reisetick(dt,geht?weg:default,true,false,false,f.p.ort,0);ging+=Vector2.Distance(a,f.p.ort);InsBild(dt);
    var sp=new float[11];foreach(var b in held.abdeckung.bahnen.Take(2))b.Klaffen(held.gewebe,sp);float klafft=sp.Take(7).Max();for(int q=0;q<11;q++)rand[q]=Mathf.Max(rand[q],sp[q]);if(i==129)ende=sp;
    // Den schlimmsten Augenblick der Mitte festhalten, die festen Zeitpunkte treffen ihn selten. Das letzte Bild gilt.
    float mitte=sp.Take(5).Max();if(mitte>spitze){spitze=mitte;spitzeBild=i;spitzeSpalte=System.Array.IndexOf(sp,mitte)+1;
     var je=held.abdeckung.bahnen.Take(2).Select(b=>{var x=new float[11];b.Klaffen(held.gewebe,x);return x[spitzeSpalte-1];}).ToArray();int h=je[1]>je[0]?1:0;
     spitzeText=" (Hälfte "+h+", vor dem Zuschnitt "+Mm(held.abdeckung.bahnen[h].VorZuschnitt(spitzeSpalte-1))+", Brustkorb "+held.abdeckung.bahnen[0].Neigung.ToString("F0",c)+" Grad)";
     if(!alt&&mitte>.10f)for(int s=0;s<4;s++){ProbenBlick(f,f.g.Szene(f.p.ort)+Vector3.up*.95f,.05f,Mathf.Atan2(weg.x,-weg.y)+s*Mathf.PI/2+.45f,3.4f);Foto("Seide_"+name+"_spitze_"+s,560,820);}}
    int tief=held.abdeckung.bahnen.Take(2).Sum(b=>b.Dahinter(held.gewebe));if(tief>drunter){drunter=tief;wann=i;}
    // Innere Kanten beider Hälften: positiv heißt offen, negativ überlappt.
    var pa=held.abdeckung.bahnen[0].Punkte;var pb=held.abdeckung.bahnen[1].Punkte;float offen=-1;for(int k=11*7;k<pa.Length;k+=11)offen=Mathf.Max(offen,Mathf.Sign(pa[k+10].x-pa[k].x)*(pa[k].x-pb[k].x));spalt[i<53?0:i<127?1:2]=Mathf.Max(spalt[i<53?0:i<127?1:2],offen);
    int teil=geht?0:i*dt<3.2f?1:i*dt<4.4f?2:3;fall[teil]=Mathf.Max(fall[teil],klafft);
    if(i==20||i==44||i==56||i==60||i==66||i==128)for(int s=0;s<3;s++){ProbenBlick(f,f.g.Szene(f.p.ort)+Vector3.up*.95f,.05f,Mathf.Atan2(weg.x,-weg.y)+s*Mathf.PI/2+.45f,3.4f,Info);Foto("Seide_"+name+"_"+i.ToString("D3")+"_"+s,560,820);}
    if(i%6==5)yield return null;
   }
   string text=name+" | größter Abstand vom Leib (mm): Gehen "+Mm(fall[0])+" | Anhalten "+Mm(fall[1])+" | danach "+Mm(fall[2])+" | Stehen "+Mm(fall[3]);
   string Mm(float x)=>(x*1000).ToString("F0",c);
   Info(name+" | je Spalte innen nach außen, ganzer Lauf: "+string.Join(" ",rand.Select(Mm))+" | im Stand: "+string.Join(" ",ende.Select(Mm)));
   Info(name+" | Spalt zwischen den Hälften (mm, minus = überlappt): Gehen "+Mm(spalt[0])+" | Anhalten "+Mm(spalt[1])+" | Stand "+Mm(spalt[2]));
   Info(name+" | gezeichnete Punkte hinter dem Innenteil, schlimmstes Bild "+wann+": "+drunter+" | Brustkorb gegen Ruhe "+held.abdeckung.bahnen[0].Neigung.ToString("F0",c)+" Grad");
   // Im Stand hängt das Tuch von der Brust und liegt an der Taille nicht auf. Geprüft wird, was darüber hinausgeht.
   float ueber=0;for(int q=0;q<5;q++)ueber=Mathf.Max(ueber,rand[q]-ende[q]);text+=" | Mitte über dem Stand "+Mm(ueber)+" | Spitze der Mitte "+Mm(spitze)+" in Bild "+spitzeBild+", Spalte "+spitzeSpalte+spitzeText;
   if(alt)standVorher=ende.Take(5).Max();
   // Mitte über dem Stand: 60 mm im Sitz vor O55 (85f118b7 bis dd9a0ae9), 30 mm mit --o55 (27450aec).
   float grenze=Seidenbahn.angemessen?.03f:.06f;text+=" | Grenze "+Mm(grenze)+(Seidenbahn.angemessen?" (O55)":" (vor O55)");
   bool ok=alt||ueber<grenze&&drunter==0&&spalt.Max()<.012f&&ende.Take(5).Max()<=standVorher+.001f;if(!ok)fehler++;Log((ok?"":"ABWEICHUNG | ")+"SEIDE | "+text);
  }
  Seidenbahn.ungehalten=false;Info("Ende Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
 // O91: Stehen, umdrehen und losrennen. Wie weit schlägt die vordere Rockbahn zur Seite aus? Beide Fassungen, drei Bildraten.
 IEnumerator Seidenanlauf(int profil,System.Action<string> Info){
  var c=CultureInfo.InvariantCulture;int fehler=0;
  foreach(int rate in new[]{30,60,12})foreach(bool alt in new[]{true,false}){
   Gewebe.frontFrei=alt;float dt=1f/rate;string name=alt?"vorher":"nachher";
   var f=new Fahrt(profil,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.g.altar.P;Einschiffen(f);f.DorfWetter=()=>new Vector4(0,16,0,1);
   var start=f.g.Nahe(f.p.ort+new Vector2(3,4),1.2f,true,f.p.ort);Vector2 weg=Vector2.right;float weit=-1;
   for(int i=0;i<16;i++){var r=new Vector2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8));float w=0;while(w<8&&f.g.Frei(start+r*w,.7f,true,true))w+=.25f;if(w>weit){weit=w;weg=r;}}
   f.p.ort=start;f.p.winkel=f.p.richtung=Fahrt.Winkel(-weg);InsBild(.016f,true);for(int i=0;i<rate;i++){InsBild(dt);if(i%10==9)yield return null;}
   var bahn=held.gewebe.bahnen.First(b=>b.front);float ruhig=bahn.Ausschlag(),lauf=0,wann=0,ging=0;int bild=0;var zeiten=new[]{.15f,.3f,.45f,.6f,.9f};
   for(int i=0;i*dt<1.4f;i++){
    var a=f.p.ort;f.k.gegner.Clear();f.Reisetick(dt,ging<weit-.6f?weg:default,true,false,false,f.p.ort,0);ging+=Vector2.Distance(a,f.p.ort);InsBild(dt);
    float aus=bahn.Ausschlag();if(aus>lauf){lauf=aus;wann=i*dt;}
    if(rate==30&&bild<zeiten.Length&&(i+1)*dt>=zeiten[bild]){for(int s=0;s<2;s++){ProbenBlick(f,f.g.Szene(f.p.ort)+Vector3.up*.95f,.05f,Mathf.Atan2(weg.x,-weg.y)+s*Mathf.PI/2+.15f,3.4f,Info);Foto("Anlauf_"+name+"_"+bild+"_"+s,560,820);}bild++;}
    if(i%6==5)yield return null;
   }
   // Ein Prüfwert ist nur gültig, wenn sie wirklich gelaufen ist und die Bahn getragen wird.
   bool ok=ging>1.2f&&bahn.aktiv&&(alt||lauf<=.20f);if(!ok)fehler++;
   Log((ok?"":"ABWEICHUNG | ")+"SEIDE | Anlauf "+name+" | "+rate+" Bilder je s | gelaufen "+ging.ToString("F1",c)+" m | seitlich (mm): Stand "+(ruhig*1000).ToString("F0",c)+" | Anlauf "+(lauf*1000).ToString("F0",c)+" bei "+wann.ToString("F2",c)+" s");
  }
  Gewebe.frontFrei=false;Info("Ende Anlauf Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
 // Jede Bewegung der Figur, alt gegen neu bei 30, neu auch bei 12 und 60 Bildern je Sekunde (Drittel: --posteil 1..3): liegt die obere Seide irgendwo hinter dem Innenteil, wie weit klaffen die Hälften?
 IEnumerator Seidenposen(int profil,System.Action<string> Info){
  var c=CultureInfo.InvariantCulture;var f=new Fahrt(profil,0,2);f.k.gegner.Clear();f.p.ort=f.g.altar.P;Einschiffen(f);f.DorfWetter=()=>new Vector4(0,16,0,1);InsBild(.016f,true);yield return null;
  int schlecht=0,amKoerper=0,besser=0,alle=0;var signal=Shader.Find("Sprites/Default");var farbe=signal?new Material(signal){color=new Color(.1f,1,.2f,1)}:null;if(!signal)Info("kein Signalstoff, Bildbeleg fehlt");var clips=held.rig.mass.clips.Select(x=>x.name).Distinct().OrderBy(x=>x).ToArray();int teil=int.Parse(Arg("--posteil","0"),c);if(teil>0)clips=clips.Where((x,i)=>i%3==teil-1).ToArray();string nur=Arg("--pose","");if(nur!="")clips=clips.Where(x=>nur.Split(',').Contains(x)).ToArray();Info("Bewegungen "+clips.Length);var zeile=new System.Collections.Generic.List<(int t,string s)>();
  foreach(string clip in clips){
   var alt=new int[2];var weit=new float[2];int alle30=0,schlimm=0;var leib=new int[2];float weitAlle=0,wann=0;
   foreach(var (dt,fassung) in new[]{(1/30f,0),(1/30f,1),(1/12f,1),(1/60f,1)}){
    Seidenbahn.ungehalten=fassung==0;held.Pose("ruhe",0,1);for(int i=0;i<8;i++)held.Pose("ruhe",i*dt,dt);
    float lang=Mathf.Min(1.6f,held.rig.Clip(clip).Laenge+.3f);
    for(float t=0;t<lang;t+=dt){held.Pose(clip,t,dt);
     int hinten=held.abdeckung.bahnen.Take(2).Sum(b=>b.Dahinter(held.gewebe));bool vergleich=dt>.03f&&dt<.04f;
     int amLeib=held.abdeckung.bahnen.Take(2).Sum(b=>b.Dahinter(held.gewebe,true));if(vergleich||fassung==1)leib[fassung]=Mathf.Max(leib[fassung],amLeib);
     if(vergleich&&fassung==1&&hinten>=schlimm){schlimm=hinten;wann=t;}if(vergleich)alt[fassung]=Mathf.Max(alt[fassung],hinten);if(fassung==1)alle30=Mathf.Max(alle30,hinten);
     if(held.abdeckung.bahnen[0].Aktiv){var pa=held.abdeckung.bahnen[0].Punkte;var pb=held.abdeckung.bahnen[1].Punkte;for(int k=11*7;k<pa.Length;k+=11){float w=Mathf.Sign(pa[k+10].x-pa[k].x)*(pa[k].x-pb[k].x);if(vergleich)weit[fassung]=Mathf.Max(weit[fassung],w);if(fassung==1)weitAlle=Mathf.Max(weitAlle,w);}}}
   }
   // Der schlimmste Augenblick als ganze Figur, alt und neu.
   // Zweites Bild je Ansicht: Seide in Signalgrün. Wo das Innenteil dunkel durchkommt, liegt sie wirklich dahinter.
   if(alle30>0||leib[1]>0)foreach(bool frueher in new[]{true,false}){
    Seidenbahn.ungehalten=frueher;held.Pose("ruhe",0,1);for(int i=0;i<8;i++)held.Pose("ruhe",i/30f,1/30f);for(float t=0;t<=wann+.001f;t+=1/30f)held.Pose(clip,t,1/30f);
    var mitte=held.ort.TransformPoint(held.rig.Lokal("pelvis")+Vector3.up*held.rig.hoehe);var brust=held.ort.rotation*held.rig.drehung[held.rig.mass.nr["spine_03"]]*Vector3.forward;float vorn=Mathf.Atan2(brust.x,-brust.z);var oben=held.abdeckung.bahnen.Take(2).ToArray();
    for(int s=0;s<3;s++)for(int z=0;z<(farbe?2:1);z++){
     var stoffe=oben.Select(b=>b.ausgabe.sharedMaterial).ToArray();if(z==1)foreach(var b in oben)b.ausgabe.sharedMaterial=farbe;
     Blick(mitte,.05f,vorn+(s-1)*.9f,3.4f);Foto("Pose_"+clip+"_"+(frueher?"vorher":"nachher")+"_"+s+(z==1?"_signal":""),560,820);
     for(int b=0;b<oben.Length;b++)oben[b].ausgabe.sharedMaterial=stoffe[b];
    }
    yield return null;
   }
   alle++;if(alle30>0)schlecht++;if(leib[1]>0)amKoerper++;if(alt[1]<=alt[0]&&weit[1]<=weit[0]+.004f)besser++;
   zeile.Add((alle30,clip+" hinter dem Innenteil am Leib "+leib[0]+" -> "+leib[1]+" | in Blickrichtung "+alt[0]+" -> "+alt[1]+" | Spalt "+(weit[0]*1000).ToString("F0",c)+" -> "+(weit[1]*1000).ToString("F0",c)+" mm | alle Bildraten: dahinter "+alle30+", Spalt "+(weitAlle*1000).ToString("F0",c)+" mm"));if(alle%5==0)Info("fertig "+alle);yield return null;
  }
  foreach(var z in zeile.OrderByDescending(x=>x.t).Take(30))Info("Pose | "+z.s);
  Seidenbahn.ungehalten=false;Info("Posen "+alle+" | mit Seide hinter dem Innenteil: in Blickrichtung "+schlecht+", am Leib "+amKoerper+" | nirgends schlechter als vorher "+besser);
  bool ok=besser==alle;Log((ok?"":"ABWEICHUNG | ")+"SEIDE | Ende Posen");Application.Quit(ok?0:2);
 }
}
}
