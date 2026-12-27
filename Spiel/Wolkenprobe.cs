using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 [System.Serializable]class Probenwert{public float[] daten;}
 static float[] AlleFelder(Klima k){
   var f=new float[6*Klima.N];int n=0;
   foreach(var z in k.teile)foreach(var a in new[]{z.haut,z.futter,z.stoff}){f[n++]=a.innen;f[n++]=a.aussen;}
   return f;
 }
 IEnumerator Wolkenprobe(){
    Bereit();ZumTitel();Rahmen(.01f,1440,900);
    yield return null;
    foreach(int kap in new[]{0,1}){
       Taufe(false);Rahmen(.017f,1440,900);yield return null;Waehle(kap);kapitelWahl=kap;stilwahl=0;
       Eintritt(false);if(fenster=="intro")Fortfahren();versteckt=true;
       var f=fahrt;var g=f.g;u.Anfang(1440,900,true);
       var w=held.wetter;var k=held.klima;
       var start=f.p.ort;
       Check(g.id==kap&&w.regen==0&&auflage!=null,"Anfang");
       Vector2 frei=start,dach=start,ort=start;
       float schutz=0,maxHitze=0;int offen=0,bedeckt=0;
       int flaeche=0;
       if(kap==0)foreach(var e in welt.satz.fires)if(Abs(e.size-1.32f)<.001f)
           Check(!g.Frei(new Vector2(e.x,e.z),.314f,true),"Ofen ohne Kollision");
       if(g.Meer){
          int anker=0;
          foreach(var i in bau.teile)if(welt.satz.objects[i].kind==6)anker++;
          Check(anker==5,"Zahl der Boote");
          float anschlag=99,hub=0;
          for(int n=0;n<45;n++){
             bau.Sicht(g.Szene(start),cam.transform.position,true,r=>false,false,.016f,n);
             foreach(var i in bau.teile){
               var boot=welt.satz.objects[i];
               if(boot.kind!=6)continue;
               var tr=bau.knoten[i];
               Check(Abs(tr.position.y-Gebiet.Pegel(n))<=.06401f,"Boot schwebt");
               hub=Max(hub,Abs(tr.position.y-boot.v[1]));
               for(int j=-9;j<=9;j++){
                  float u=(j+9)/18f;
                  float r=.786f*Pow(Max(0,Sin(PI*u)),.71f)+.067f;
                  foreach(float seite in new[]{-r,0,r}){
                     var c=tr.TransformPoint(new Vector3(seite,.611f,4.75f*(u-.5f)));
                     anschlag=Min(anschlag,-g.Breite(new Vector2(c.x,-c.z)));
                  }
               }
             }
          }
          Log($"Anker {anker} · kleinster Abstand zur Spielfläche {anschlag:F3} · Hub {hub:F3}");
          Check(anschlag>.02f&&hub>1.31f,"Boote am Ufer");
       }
       // Search within authored, walkable regions. A wall is not shelter.
       for(float x=g.min.x;x<g.max.x;x+=.29f)for(float z=g.min.y;z<g.max.y;z+=.29f){
         var p=new Vector2(x,z);
         var pos=g.Szene(p,1.894f*groesse);
         float top=auflage.Oben(x,-z);
         if(top>pos.y)flaeche++;
         if(!g.Frei(p,.35f,f.Offen))continue;
         float n=auflage.Offen(pos,.139f*groesse);
         if(n>.99f){
           if(offen==0||(p-start).sqrMagnitude<(frei-start).sqrMagnitude)frei=p;
           offen++;
         }else{
           if(1-n>schutz||(1-n==schutz&&g.feld.Luft(p)>g.feld.Luft(dach))){schutz=1-n;dach=p;}if(n<.01f)bedeckt++;
         }
         if(!g.Meer){
            held.ort.position=g.Szene(p,-Auftritt.Grund*groesse);
            Witterung(held.ort,pos,w);
            float q=w.hitze/(.39f+w.abstand*w.abstand)/(1+4.8f*Pow(Max(0,w.hoehe-1.79f),2));
            if(q>maxHitze){maxHitze=q;ort=p;}
         }
       }
       Log($"Gebiet {kap} · Offen {offen} · Höhen {flaeche} · begehbar unter Dach {bedeckt} · beste Deckung {schutz:P0} bei {dach} · Wärme {maxHitze:F3} bei {ort}");
       void Sim(float dt,bool direkt=false){InsBild(dt,direkt);Effekte(dt);}
       void Setze(Vector2 p){
          f.p.ort=p;held.ort.position=g.Szene(p,-Auftritt.Grund*groesse);
          Sim(.25f,true);
       }
       Check(flaeche>0&&offen>100,"Raster");
       float t=g.Meer?56:35;
       f.k.zeit=t;Setze(frei);
       spielZoom=8.81f;spielNeigung=.366f;spielWinkel=-.23f;
       k.Reset();Sim(.25f,true);
       for(int i=0;i<111;i++){
          f.k.zeit+=.032f;Sim(.032f);
          if(i%13==0)yield return null;
       }
       yield return null;Foto("Schauer"+kap,1280,800);
       float a=k.regen;
       Log($"Außen {kap} · {freieLuft:P0} · Regen {w.regen:F3} · Feuchte {a:F3} · Tropfen {tropfen.Anzahl} · Dachtreffer {tropfen.Dachtreffer} · NPC {ratgeber.kopf?.klima.regen:F3}");
       Check(w.regen>.61f&&a>.1f&&tropfen.Anzahl>200,"Schauer fehlt");
       if(Flag("--wechsel")){
          var alt=f.s.Getragen(0);
          var neu=f.Wuerfle(0,3,2);f.s.besitz.Add(neu);
          float schopf=k.haar,haut=k.haut,basis=k.futter,stoff=k.stoff;
          float last=k.last;float t0=w.regen;
          var band=held.pflege.baender[0];
          band.Schneiden(.437f);
          Check(band.offen&&f.Trage(neu),"Ausrüstungswechsel");
          Einkleiden();w=held.wetter;
          Check(!band.offen&&k.stoff==0&&k.haar==schopf&&k.haut==haut&&k.futter==basis&&w.regen==t0,"Der Wechsel änderte die Figur");
          k.Schritt(1.37f,w,0);k.Aktualisiere();
          float nass=k.stoff,neuHaut=k.haut,neuHaar=k.haar,innen=k.futter;
          Check(k.last!=last&&nass>0&&Abs(nass-stoff)>.02f&&f.Trage(alt),"Kleidung nass");
          Einkleiden();w=held.wetter;
          Check(band.offen&&k.stoff==stoff&&k.haar==neuHaar&&k.haut==neuHaut&&k.futter==innen&&w.regen==t0,"Zustand beim Rückwechsel");
          Log($"Wechsel {kap} · Regen {t0:F3} · Altes Gewand {stoff:P2} · neues {nass:P2} · Haar {schopf:P2} zu {neuHaar:P2} · Haut {haut:P2} zu {neuHaut:P2} · Naht offen");
          band.Neu();a=k.regen;
       }
       if(kap==0)Check(ratgeber.kopf!=null&&ratgeber.kopf.klima.regen>0,"Vesper im Schauer");
       string feuchte=JsonUtility.ToJson(new Probenwert{daten=AlleFelder(k)});
       ulong hash=tropfen.Zustand();int revision=k.revision;
       for(int j=0;j<7;j++)Sim(0);
       Check(tropfen.Zustand()==hash&&k.revision==revision,"Pause im Spiel");
       Check(Speichern(),"Nass speichern");
       var s=Spielstand.Lade(f.s.hero,out string fehler);
       Check(s!=null&&s.Getragen(0)!=null&&!string.IsNullOrEmpty(s.Getragen(0).stoff),"Kleidung speichern "+fehler);
       k.Reset();JsonUtility.FromJson<Nahtstand>(s.Getragen(0).stoff).Laden(held);
       Check(Abs(k.regen-a)<1e-4f&&feuchte==JsonUtility.ToJson(new Probenwert{daten=AlleFelder(k)}),"Gespeicherte Feuchte");Log("864 gespeicherte Feuchtewerte stimmen in "+kap+" überein");
       w=held.wetter;
       if(schutz>.03f){
          Setze(dach);k.Reset();f.k.zeit=t;
          for(int i=0;i<111;i++){f.k.zeit+=.032f;Sim(.032f);if(i%13==0)yield return null;}
          yield return null;Foto("Deckung"+kap,1024,726);
          Log($"Unter Dach {kap} · Offen {freieLuft:P0} · Regen {w.regen:F3} · Feuchte {k.regen:F3} · {tropfen.Dachtreffer} Dachtreffer");
          Check(k.regen<a&&Abs(freieLuft-(1-schutz))<.001f&&tropfen.Dachtreffer>0,"Deckung");
       }
       if(g.Meer&&Flag("--wechsel")){
          k.Reset();f.ausgabe.Clear();f.k.zeichen.Clear();f.k.zeit=3;
          f.p.hueter=1;
          foreach(bool hit in new[]{false,true}){
            var v=new Zeichen{ort=f.p.ort+new Vector2(hit?0:4,-1.2f),form="line",art="ray",winkel=0,breit=1.04f,lang=4,
              c=0x44e7e1,dauer=.001f,schaden=.1f,flut=true};
            f.k.zeichen.Add(v);f.Tick(Fahrt.Takt);
            int wasser=0;
            foreach(var e in f.ausgabe)if(e.art=="gischt"){Folgeimpuls(e);wasser++;}
            f.ausgabe.Clear();
            float unten=0,oben=0;
            for(int j=0;j<Klima.N;j++){
               var cell=k.teile[j];
               if(j<4*12)unten+=cell.stoff.voll+cell.haut.voll;
               if(j>=9*12)oben+=cell.stoff.voll+cell.haut.voll+cell.futter.voll;
            }
            Check((hit?wasser==1&&unten>3:wasser==0&&unten==0)&&oben==0&&k.schweiss==0,"Hochwasser");
            Log($"Gischt · Treffer {hit} · Zufluss {wasser} · unten {unten:F3} · oben {oben:F3}");
          }
          for(int i=0;i<5;i++)Sim(.018f);
          yield return null;Foto("Gischt",1250,830);
       }
       f.k.zeit=1;
       if(kap==0){
          k.Reset(.89f);Setze(ort);
          for(int i=0;i<10;i++){f.k.zeit+=.038f;Sim(.038f);}
          Check(quelleId>=0&&w.hitze>0&&w.regen==0,"Umweltwärme");
          var b=welt.satz.fires[quelleId];
          var h0=held.ort.InverseTransformPoint(b.Ort+Vector3.up*(.35f*b.size));
          float yaw=DeltaAngle(180,held.ort.eulerAngles.y);
          k.Schritt(9,w,0,yaw);k.Aktualisiere();
          int nr=0;
          for(int i=1;i<Klima.N;i++)if(k.teile[i].einfall>k.teile[nr].einfall)nr=i;
          float d=Abs(DeltaAngle((nr%12+.5f)*30,-Atan2(h0.x,h0.z)*Rad2Deg));
          Log($"Feuer {quelleId} · {h0} · heißester Sektor {nr%12}, Abweichung {d:F1}°, Höhe {(nr/12+.5f)*1.86f/12:F2} m · {k.hitze:F3}");
          Check(d<=15.01f&&Abs((nr/12+.5f)*1.86f/12-Clamp(h0.y,.0775f,1.7825f))<.08f,"Richtung der Wärme");
          var binding=welt.satz.fires[quelleId].halter-1;
          int sichtbar=0,aus=0;
          for(int j=0;j<12;j++){
             spielWinkel=j*PI/6;
             Sim(.034f,true);
             if(binding<0||bau.knoten[binding].gameObject.activeInHierarchy){
                if(sichtbar++==1){yield return null;Foto("Ofen",1120,750);}
             }else{
                Check(glut.verdeckt>0,"Flamme vor ausgeblendetem Ofen");
                if(aus++==0){yield return null;Foto("Ausgeblendet",1120,750);}
             }
          }
          Log($"Abblendung {sichtbar} sichtbar und {aus} verdeckt");
          Check(sichtbar>0&&aus>0,"Sichttest Ofen");
       }
       ZumTitel();Rahmen(.018f,1440,900);yield return null;
       Check(tropfen==null&&auflage==null,"Szenenwechsel");
    }
    Log("Wolkenprobe OK");Application.Quit(0);
 }
}
}
