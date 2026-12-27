using UnityEngine;
using System.Collections;
using System.Linq;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Wappenprobe(){
   Bereit();ZumTitel();ZumAtelier(4);versteckt=true;
   using(var tafel=new Proben(346,346,4,3))
   using(var kai=new Proben(406,406,2,2)){
     int j=0;
     foreach(int id in new[]{4,5,8,18,11,19,14,20,23,33,26,34,29,35}){
        if(id!=4)Modell(id);
        var g=gast;var z=g.daten.satz;
        bool neu=id<6||rollen.catalogue[id].elite;
        var teile=g.knoten.Where(t=>t.name.StartsWith("Wappen · ")).ToList();
        Check(neu==g.daten.name.StartsWith("Wappen")&&neu==(teile.Count>=4),"Rolle "+id);
        Check(!spiegel.aktiv||g.netze.All(r=>spiegel.Registriert(r)&&r.sharedMaterial.IsKeywordEnabled("ASCH_DXR")),"Strahlen "+id);
        var ruehe=g.knoten.Select(t=>t.rotation).ToArray();
        int slot=j++;
        for(int k=0;k<2;k++){
           string clip=k==0?"idle":id<6?"signal":"action";
           SpielerPose(clip);abschnitt=k==0?.733f:1.291f;
           for(int i=0;i<5;i++)Bildgang(.076f);
           if(k==0&&id<6){
              Log($"Vogel {id} Fußhöhe {g.Fuss()*1000:F3} mm");
              Check(Abs(g.Fuss())<.0005f,"Bodenkontakt "+id);
           }
           var ziel=g.ort.TransformPoint(new Vector3(z.center[0],z.center[1],-z.center[2]));
           Blick(ziel,k==1?.41f:.19f,k==0?.43f:-.311f,2.34f*Max(z.height,z.width*(id<6&&k==1?1.445f:.983f))*g.ort.localScale.x);
           spiegel.Tick();yield return null;
           if(id<6)kai.Bild(cam,slot+2*k);else if(k==0)tafel.Bild(cam,slot-2);
           if((k==1&&neu)||(k==0&&id<6))Foto("Gast"+id+"_"+k,684,684);
        }
        int bewegt=g.knoten.Where((t,n)=>Quaternion.Angle(ruehe[n],t.rotation)>.1f&&teile.Contains(t)).Count();
        Check(!neu||bewegt>0,"Wappen bleibt stehen "+id);
        Log($"Zeichen {id} · {teile.Count} davon {bewegt} bewegt · {g.netze.Length} Netze");
     }
     tafel.Sichern("Paare");kai.Sichern("Kai");
   }
   ZumTitel();yield return null;
   if(!Flag("--kurz")){
    for(int kap=0;kap<2;kap++){
      var f=new Fahrt(1,0,kap,14398);Einschiffen(f);versteckt=true;
      foreach(var m in f.k.gegner.Where(m=>m.elite).ToArray()){
        int id=(kap==0?18:33)+m.k/3;
        f.p.ort=m.ort+new Vector2(1.384f,2.41f);m.winkel=.329f;
        spielZoom=13.93f;spielNeigung=.717f;spielWinkel=-.18f;
        InsBild(.114f,true);Effekte(.106f);Bildgang(0);
        Check(leute.TryGetValue(m,out var a)&&a.daten==Darsteller(id),"Welt "+id);
        yield return null;
        Foto("Welt"+id,1024,666);
      }
      ZumTitel();yield return null;
    }
   }
   Log("Wappenprobe OK");Application.Quit(0);
 }
}
}
