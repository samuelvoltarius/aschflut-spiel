using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // Beuteprobe: gestufte Vorzeichen, Ausweichkonter, artreine Ausbeute,
 // Revierabstände und Fährte im Glockenbruch. Die Werkbankrezepte bleiben unberührt.
 IEnumerator Beuteprobe(){
   Bereit();ZumTitel();Bildgang();
   int nr=Clamp(int.Parse(Arg("--person","0")),0,2);
   Check(Test,"Nur im Prüfordner");
   yield return Beleg("BeuteTitel");
   Prueftaste(KeyCode.Return);Bildgang();
   Check(ort==Ort.Wahl&&bruchDemo,"Demoeintrag");
   Prueftaste((KeyCode)((int)KeyCode.Alpha1+nr));
   Check(kapitelWahl==2&&schwester==nr,"Demoauswahl");
   Prueftaste(KeyCode.Return);yield return Beleg("BeuteStart");
   var f=fahrt;
   Check(f!=null&&f.g.Bruch&&f.g.bosses.Length==3,"Demo spielbereit");

   Wache M(int k,bool elite=false)=>new Wache{k=k,elite=elite,hp=1,max=1};

   // Vorzeichen: je Art und Stufe verschieden, Tiername enthalten
   var stufe0=new string[3];var stufe1=new string[3];var stufe2=new string[3];
   for(int art=0;art<3;art++){
     stufe0[art]=f.Jagdvorzeichen(M(art*3));
     stufe1[art]=f.Jagdvorzeichen(M(art*3,true));
     stufe2[art]=f.Jagdvorzeichen(M(9+art));
     Check(!string.IsNullOrEmpty(stufe0[art])&&!string.IsNullOrEmpty(stufe1[art])&&!string.IsNullOrEmpty(stufe2[art]),"Vorzeichen fehlt "+art);
     Check(stufe0[art]!=stufe1[art]&&stufe1[art]!=stufe2[art]&&stufe0[art]!=stufe2[art],"Vorzeichen nicht gestuft "+art);
     Check(stufe0[art].Contains(f.g.monsters[art*3].name),"Tiername im Vorzeichen "+art);
     Check(stufe2[art].Contains(f.g.bosses[art].name),"Bossname im Vorzeichen "+art);
   }
   for(int art=1;art<3;art++)
     Check(stufe0[art]!=stufe0[art-1]&&stufe2[art]!=stufe2[art-1],"Arten ununterscheidbar "+art);

   // Konter: Ausweichen öffnet gewöhnliche Tiere, nie Bosse
   f.p.schub=0;
   Check(!f.Jagdkonter(M(0),f.p.ort,2f),"Ohne Ausweichen kein Konter");
   f.p.schub=1;
   Check(f.Jagdkonter(M(0),f.p.ort,2f),"Ausweichen öffnet Deckung");
   Check(!f.Jagdkonter(M(9),f.p.ort,2f),"Bosse ohne Konter");
   f.p.schub=0;

   // Ausbeute: artrein, gestuft, unveränderte Mengen
   for(int art=0;art<3;art++){
     var gn=f.Jagdausbeute(M(art*3));
     var ge=f.Jagdausbeute(M(art*3,true));
     var gb=f.Jagdausbeute(M(9+art));
     Check(gn[2*art]==1&&Array.FindAll(gn,v=>v>0).Length==1,"Normale Beute "+art);
     Check(ge[2*art]==1&&ge[2*art+1]==1&&Array.FindAll(ge,v=>v>0).Length==2,"Elitebeute "+art);
     Check(gb[2*art]==2&&gb[2*art+1]==3&&Array.FindAll(gb,v=>v>0).Length==2,"Bossbeute "+art);
   }

   // Reviere: erste Arena nicht am Altar, Arenen überlappen nicht
   Check(f.JagdarenaAbstand(0)>9.48f,"Erste Arena zu nah am Altar");
   for(int a=0;a<3;a++)for(int b=a+1;b<3;b++){
     float d=f.JagdarenaAbstand(a,b);
     float r=f.g.zones[f.g.bosses[a].zone].r+f.g.zones[f.g.bosses[b].zone].r;
     Check(d>r,"Arenen überlappen "+a+"/"+b);
   }

   // Fährte: nächstes lebendes Tier wird gefunden
   var spur=f.Jagdfaehrte(out float entfernung);
   Check(spur!=null&&entfernung>=0&&entfernung<float.MaxValue,"Fährte fehlt");
   Check(!spur.ruf&&spur.hp>0,"Fährte zeigt lebendes Tier");

   // Sicherung bleibt gültig
   Spielstand.Teste(f.s,f.s.hero);
   Check(f.s.vorrat.Length==6,"Sicherung intakt");
   Log("Beuteprobe OK "+nr);Application.Quit(0);
 }
}
}
