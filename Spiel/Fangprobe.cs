using System.Collections;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Fangprobe(){
    Bereit();ZumTitel();ZumAtelier(4);versteckt=true;
    foreach(int id in new[]{4,5}){
       if(id==5)Modell(5);
       float fuss=0,fluegel=100;int n=0;
       foreach(var clip in gast.daten.satz.clips)for(int j=0;j<clip.count*2;j++){
          gast.Spiele(clip.name,j*clip.duration/(clip.count*2),1/48f);
          fluegel=Min(fluegel,gast.sitz.Fluegel());n++;
          if(clip.name=="idle")fuss=Max(fuss,Abs(gast.Fuss()));
       }
       Log($"Flügel {id} · Boden {fluegel*1000:F3} · Zehen {fuss*1000:F3} mm · Proben {n}");
       Check(fluegel>-.0002&&fuss<.0005,"Flügel am Boden "+id);
    }
    ZumTitel();yield return null;
    for(int id=0;id<2;id++){
      var f=new Fahrt(0,0,id,157721);Einschiffen(f);versteckt=true;
      var objs=welt.satz.objects;
      int Teil(int kind,int nr)=>System.Array.FindIndex(objs,x=>x.kind==kind&&x.key==nr);
      int k=0;
      using(var b=new Proben(420,354,3,3)){
        for(int i=0;i<3;i++){
           int nr=10+i;var q=f.g.shrines[nr].P;
           f.p.ort=f.g.Nahe(q+new Vector2(1.11f,1.108f),.362f,f.Offen,q);
           f.k.zeit+=.25f;
           InsBild(.25f,true);
           int idx=Teil(id==1?8:10,nr);Check(idx>0,"Netz/Blüte "+nr);
           var netz=bau.knoten[idx];var ort=f.g.Szene(q,.46f);
           if(id==1)Check(netz.gameObject.activeSelf&&!f.g.Frei(q,.34f,true),"Sperre fehlt");
           else{
              Check(netz.localScale.x<.4f,"schon offen");
              foreach(var m in f.k.gegner)Check((m.ort-q).magnitude>=m.r+.5f,"Gegner in der Blüte");
           }
           for(int frame=0;frame<3;frame++){
              if(frame==1)Check(f.Interaktion(nr),"Öffnen "+nr);
              for(int j=0;j<(frame==0?1:frame==1?14:28);j++){
                 const float dt=.033333f;f.k.zeit+=dt;
                 if(id==1)schwarm.Tick(f,dt);
                 bau.Sicht(ort,ort+new Vector3(.3f,1,-2),id==1,Truhe,f.Offen,dt,f.k.zeit,f.e.ringe);
              }
              var ziel=ort;
              if(id==1&&frame>0)ziel=schwarm.voegel[i].ort.position+Vector3.up*.558f;
              Blick(ziel,.363f,-.275f,frame>0&&id==1?4.5f:3.47f);
              bau.Sicht(ziel,cam.transform.position,id==1,Truhe,f.Offen,0,f.k.zeit,f.e.ringe);
              licht.Tick(f.k.zeit,ziel);spiegel.Tick();yield return null;
              b.Bild(cam,k++);
           }
           if(id==1){
              Check(!netz.gameObject.activeSelf&&f.g.Frei(q,.34f,true),"Kontakt zurückgeblieben");
              for(int j=0;j<3;j++)Check(bau.knoten[Teil(8,j+10)].gameObject.activeSelf==(j>i),"Falsches Netz");
           }else Check(netz.localScale.x>1.167f,"Blüte "+i);
           Check(!f.Interaktion(nr)&&f.e.samen==i+1,"Doppelt");
        }
        b.Sichern(id==0?"Salzlilien":"Freiheit");
      }
      Check(Speichern(),"Speichern");ZumTitel();yield return null;
      var s=Spielstand.Lade(0,out var fehler);Check(s!=null,fehler);
      f=new Fahrt(0,0,id,stand:s);Einschiffen(f);versteckt=true;
      Check(f.e.geloest[1]&&!f.k.offen[13],"Laden "+id);
      for(int j=0;j<3;j++){
         int nr=10+j;
         if(id==0)Check(bau.knoten[Teil(10,nr)].localScale.x>1.19f,"Lilie geschlossen");
         else{
           Check(f.g.Frei(f.g.shrines[nr].P,.34f,true)&&!bau.knoten[Teil(8,nr)].gameObject.activeSelf,"Befreit "+j);
           var g=schwarm.voegel[j];
           Check(g.ort.gameObject.activeSelf&&Vector3.Distance(f.g.Szene(f.g.shrines[8].P),g.ort.position)<7.8f,"Rückkehr");
         }
      }
      if(id==1){
        var ziel=f.g.Szene(f.g.shrines[8].P,2.1f);
        f.p.ort=f.g.shrines[8].P+Vector2.right*1.27f;
        InsBild(.16f,true);Blick(ziel,.296f,.43f,10.72f);spiegel.Tick();yield return null;
        Foto("Zurueck",1328,804);
      }
      Log("Fangstand "+id+" · 3/3 erhalten · kein Sturmlicht erforderlich");
      ZumTitel();yield return null;
    }
    Log("Fangprobe OK");Application.Quit(0);
 }
}
}
