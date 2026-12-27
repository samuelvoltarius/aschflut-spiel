using System.Collections;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // Aufruf: in Pruefen() "--herkunftsreise" auf Herkunftsreiseprobe() abbilden (Ablauf.cs gehört nicht zu diesem Zweig).
 // Echte Aktionen (Interaktion, Besiegt, Schmiede, Nehme, Trank), Laden aus dem Profil, kein Dateischreiben.
 IEnumerator Herkunftsreiseprobe(){
   Bereit();ZumTitel();yield return null;
   int[] zonen={22,14,16};
   int[] lohn={0,3,4};
   bool Gleich(int[] a,int[] b){for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return a.Length==b.Length;}
   void Dort(Fahrt g,int zone){g.p.ort=g.g.zones[zone].P;g.k.gefahr=0;g.p.hp=g.fx.hp;g.p.trankzeit=0;}

   for(int volk=0;volk<3;volk++)for(int weg=1;weg<=2;weg++){
     string tag="Volk "+volk+" Weg "+weg+": ";
     var f=new Fahrt(0,0,2,158800+volk*10+weg);
     var s=f.s;s.herkunft=volk;f.Werte(true);
     Check(f.g.Bruch&&f.g.zones.Length>zonen[volk],tag+"Glockenbruch mit Zielort");
     var z=Herkunftsweg.Zustand(f);
     // Fern vom Ort: weder Anzeige noch Beginn.
     f.p.ort=f.g.altar.P;f.k.gefahr=0;
     var vb=(int[])s.vorrat.Clone();
     Check(!Herkunftsweg.AktionText(f,out string text)&&z.stufe==0,tag+"Ferne ohne Anzeige");
     Check(Herkunftsweg.Hinweis(f).Contains(Herkunft.Namen[volk]),tag+"Menühinweis nennt das Volk");
     // Bloßes Vorbeilaufen am Ort ändert nichts.
     Dort(f,zonen[volk]);
     Check(Herkunftsweg.AktionText(f,out text)&&z.stufe==0&&z.spur==0,tag+"Anzeige am Ort ohne Fortschritt");
     // Beginn mit E, genau einmal.
     Check(f.Interaktion()&&z.stufe==1&&z.volk==volk&&!z.lohn&&Gleich(vb,s.vorrat),tag+"Beginn am Ort");
     Check(f.Interaktion()&&z.stufe==1&&z.spur==0&&Gleich(vb,s.vorrat),tag+"Zweites E ohne Voraussetzung");
     Check(Herkunftsweg.Hinweis(f).Contains("Weg 1"),tag+"Menühinweis nennt Voraussetzung");
     // Unterbrechung: Profil in den Speicher und zurück.
     var f1=new Fahrt(0,0,2,stand:JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(s)));
     Check(Herkunftsweg.Zustand(f1).stufe==1&&Herkunftsweg.Zustand(f1).volk==volk,tag+"Fortsetzen nach Beginn");
     f=f1;s=f.s;z=Herkunftsweg.Zustand(f);
     // Voraussetzung über echte Aktionen.
     if(weg==1&&volk==1){
       Dort(f,0);f.p.ort=f.g.shrines[1].P;f.p.traenke=0;
       Check(f.Interaktion()&&f.p.traenke==3&&(z.spur&1)!=0,tag+"Quellstein füllt und zählt");
     }else if(weg==1){
       int art=volk==0?0:2;Wache m=null;
       foreach(var st in f.g.spawn)if(m==null&&st.k<9&&st.k/3==art&&!st.elite)m=f.Stelle(st.k,st.P,st.zone);
       Check(m!=null,tag+"Zieltier vorhanden");
       Dort(f,zonen[volk]);
       Check(z.spur==0,tag+"Lebendes Tier zählt nicht");
       m.hp=0;f.Besiegt(m);
       Check((z.spur&1)!=0,tag+"Sieg zählt");
     }else if(volk==0){
       f.p.ort=f.g.altar.P;f.k.gefahr=0;
       var a=f.Wuerfle();s.besitz.Add(a);s.splitter=40;
       Check(f.Schmiede(a)&&a.up==1&&(z.spur&2)!=0,tag+"Ambossfunke");
     }else if(volk==1){
       var l=f.Fall(f.p.ort,slot:-1,rank:2);
       Check(f.Nehme(l)&&(z.spur&2)!=0,tag+"Fund aufgenommen");
     }else{
       f.p.hp=f.fx.hp*.5f;f.p.traenke=2;
       Check(f.Trank()&&(z.spur&2)!=0,tag+"Wegzehrung");
     }
     Check(z.stufe==1&&!z.lohn,tag+"Voraussetzung zahlt noch nicht");
     // Fortsetzen mitten im Auftrag behält die Voraussetzung.
     var f2=new Fahrt(0,0,2,stand:JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s)));
     var z2=Herkunftsweg.Zustand(f2);
     Check(z2.stufe==1&&z2.spur==z.spur&&!z2.lohn,tag+"Fortsetzen mit Voraussetzung");
     f=f2;s=f.s;z=z2;
     // Abschluss am Ort, Lohn genau einmal, Wiederholung ohne Wirkung.
     Dort(f,zonen[volk]);
     var vor=(int[])s.vorrat.Clone();int anz=s.besitz.Count;
     Check(f.Interaktion()&&z.stufe==2&&z.lohn&&z.weg==weg,tag+"Abschluss");
     Check(s.vorrat[lohn[volk]]==vor[lohn[volk]]+1&&s.besitz.Count==anz,tag+"Lohn genau einmal");
     var nach=(int[])s.vorrat.Clone();
     for(int i=0;i<3;i++)Check(f.Interaktion()&&Gleich(nach,s.vorrat),tag+"Wiederholung zahlt nicht");
     Check(!Herkunftsweg.AktionText(f,out text),tag+"Erledigt ohne Anzeige");
     Check(Herkunftsweg.Hinweis(f).Contains("Erledigt"),tag+"Menühinweis erledigt");
     // Erledigter Stand bleibt nach Laden erledigt, kein zweiter Lohn.
     var f3=new Fahrt(0,0,2,stand:JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s)));
     var z3=Herkunftsweg.Zustand(f3);
     Check(z3.stufe==2&&z3.lohn&&z3.weg==weg,tag+"Erledigt nach Laden");
     Dort(f3,zonen[volk]);var v3=(int[])f3.s.vorrat.Clone();
     Check(f3.Interaktion()&&Gleich(v3,f3.s.vorrat),tag+"Kein zweiter Lohn nach Laden");
     yield return null;
   }

   // Profile ohne Herkunft werden nie angesprochen und nie verändert.
   var alt=new Fahrt(0,0,2,158899);
   Check(alt.s.herkunft==-1&&Herkunftsweg.Hinweis(alt)==null,"Altprofil ohne Herkunft");
   var avb=(int[])alt.s.vorrat.Clone();
   for(int i=0;i<3;i++){
     Dort(alt,zonen[i]);
     Check(!Herkunftsweg.AktionText(alt,out string leer),"Altprofil ohne Anzeige "+i);
     alt.Interaktion();
   }
   Check(alt.herkunftsweg.volk==-1&&alt.herkunftsweg.stufe==0&&alt.herkunftsweg.spur==0&&!alt.herkunftsweg.lohn&&Gleich(avb,alt.s.vorrat),"Altprofil unverändert");
   var ohneFeld=JsonUtility.FromJson<Chronik>("{\"hero\":0,\"herkunft\":-1}");
   Check(ohneFeld.herkunftsweg!=null&&ohneFeld.herkunftsweg.volk==-1&&ohneFeld.herkunftsweg.stufe==0,"Stand ohne Herkunftsfeld lesbar");
   // An den alten Pfählen ist der Boden in ganzer Reichweite festgetreten: dort wächst nichts, E gehört immer dem Weg.
   {
     var fest=new Fahrt(0,0,2,158851);var mitte=fest.g.zones[16].P;
     fest.UferArtNahe=(q,id,weite)=>id==KraeuterArt.Schilf.Id;
     bool frei=false;
     for(float dx=-4;dx<=4;dx+=.5f)for(float dy=-4;dy<=4;dy+=.5f){
       var q=new Vector2(dx,dy);if(q.magnitude>4.2f)continue;
       fest.p.ort=mitte+q;fest.k.gefahr=0;frei|=fest.KraeuterVorrang();
     }
     Check(!frei,"Pfähle: festgetretener Boden trägt kein Kraut");
   }
   // Nähe und Priorität am Kohlenmeiler, wo am Rand geerntet werden kann: Beginn und Abschluss gehen vor Kraut,
   // Kraut geht vor dem bloßen Hinweis und nach Ende, Beute in Reichweite geht immer vor beidem.
   {
     var pf=new Fahrt(0,0,2,158850);pf.s.herkunft=0;pf.Werte(true);
     var mitte=pf.g.zones[22].P;bool krautDa=false,gestellt=false;
     // Erst zählt, was dort wirklich wächst. Sonst meldet die Probe eine Pflanze, wie es im Spiel die gezeichnete Landschaft tut.
     for(int lauf=0;lauf<2&&!krautDa;lauf++){
       if(lauf==1){gestellt=true;pf.UferArtNahe=(q,id,weite)=>id==KraeuterArt.Schilf.Id;}
       for(float dx=-4;dx<=4&&!krautDa;dx+=.25f)for(float dy=-4;dy<=4&&!krautDa;dy+=.25f){
         var q=new Vector2(dx,dy);if(q.magnitude>4||q.magnitude<.5f)continue;
         pf.p.ort=mitte+q;pf.k.gefahr=0;pf.p.hp=pf.fx.hp;
         krautDa=pf.Nah()<0&&pf.KraeuterVorrang();
       }
     }
     Check(krautDa,"Meiler: Kraut in Reichweite des Weges ist erntbar");
     Debug.Log($"[Aschflut] Herkunftsreiseprobe: Kraut am Kohlenmeiler {(pf.p.ort-mitte).magnitude:F2} m neben dem Ort, {(gestellt?"von der Probe gestellt":"natürlich gewachsen")}");
     {
       var pz=Herkunftsweg.Zustand(pf);
       var punkt=pf.p.ort;var kv=(int[])pf.Kraeuter.vorrat.Clone();
       Check(Herkunftsweg.AktionText(pf,out string pt)&&pz.stufe==0,"Meiler: Beginn wird angezeigt");
       Check(pf.Interaktion()&&pz.stufe==1&&!pf.KraeuterAktiv,"Meiler: Beginn geht vor Kraut");
       Check(!Herkunftsweg.AktionText(pf,out pt),"Meiler: ohne Voraussetzung gehört E dem Kraut");
       Check(pf.Interaktion()&&pf.KraeuterAktiv&&pz.stufe==1&&pz.spur==0,"Meiler: Kraut vor Hinweis");
       Check(pf.Interaktion()&&!pf.KraeuterAktiv&&pz.stufe==1&&pz.spur==0,"Meiler: E bricht die Ernte ab");
       Check(Gleich(kv,pf.Kraeuter.vorrat),"Meiler: Abbruch nimmt nichts");
       // Beute in Reichweite geht vor Kraut und Hinweis und löst keinen Fortschritt aus.
       int besitz=pf.s.besitz.Count;
       var beute=pf.Fall(punkt,slot:-1,rank:1,radius:.5f);
       Check(pf.Nah()>=Fahrt.ErstesTeil&&!Herkunftsweg.AktionText(pf,out pt),"Meiler: Beute in Reichweite vorn");
       Check(pf.Interaktion()&&pf.s.besitz.Count==besitz+1&&!pf.KraeuterAktiv&&pz.stufe==1&&pz.spur==0,"Meiler: Beute geht vor Kraut");
       // Weg 1: echtes Glutwesen, dann Abschluss am Ort trotz Kraut.
       Wache tier=null;
       foreach(var st in pf.g.spawn)if(tier==null&&st.k<9&&st.k/3==0&&!st.elite)tier=pf.Stelle(st.k,st.P,st.zone);
       Check(tier!=null,"Meiler: Glutwesen vorhanden");
       tier.hp=0;pf.Besiegt(tier);pf.p.ort=punkt;pf.k.gefahr=0;pf.k.beute.Clear();
       Check(pz.spur==1&&Herkunftsweg.AktionText(pf,out pt),"Meiler: Voraussetzung zeigt Abschluss trotz Kraut");
       int[] vor=(int[])pf.s.vorrat.Clone();
       Check(pf.Interaktion()&&pz.stufe==2&&pz.lohn&&pf.s.vorrat[0]==vor[0]+1&&!pf.KraeuterAktiv,"Meiler: Abschluss geht vor Kraut");
       // Nach Ende gehört E wieder dem Kraut; erst ohne Kraut käme der Fertigtext.
       var nach=(int[])pf.s.vorrat.Clone();
       Check(!Herkunftsweg.AktionText(pf,out pt),"Meiler: nach Ende keine Anzeige");
       Check(pf.Interaktion()&&pf.KraeuterAktiv&&Gleich(nach,pf.s.vorrat)&&pz.stufe==2,"Meiler: nach Ende Kraut vor Fertigtext");
       Check(pf.Interaktion()&&!pf.KraeuterAktiv&&Gleich(nach,pf.s.vorrat),"Meiler: nach Ende bricht E die Ernte ab");
       besitz=pf.s.besitz.Count;
       pf.Fall(punkt,slot:-1,rank:1,radius:.5f);
       Check(pf.Interaktion()&&pf.s.besitz.Count==besitz+1&&!pf.KraeuterAktiv&&Gleich(nach,pf.s.vorrat),"Meiler: nach Ende Beute vor Kraut");
       Check(Gleich(kv,pf.Kraeuter.vorrat),"Meiler: Kraut unverändert");
       Debug.Log("[Aschflut] Herkunftsreiseprobe: Vorrang zwischen Weg, Kraut und Beute geprüft");
     }
   }
   Herkunftsweg.Pruefen();
   yield return null;
   Application.Quit(0);
 }
}
}
