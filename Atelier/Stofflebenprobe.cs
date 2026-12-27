using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
// D04: Ermüdung und Trefferlage, Knotengüte, dauerhafte Verkürzung, fehlendes Material, Unterbrechung,
// Zwischenstand, Speichern und Laden mitten im Knoten. Der Innenteil bleibt bei jedem Schaden gleich.
public partial class Ablauf {
 IEnumerator Stofflebenprobe(){
   Bereit();ZumTitel();
   foreach(int nr in Arg("--profil")!=null?new[]{int.Parse(Arg("--profil"))}:new[]{1,0,2}){
     var f=new Fahrt(nr,0,nr==2?1:0,411528);f.s.stil=nr==2?3:nr;Einschiffen(f);versteckt=true;Bildgang();
     var h=held;var p=h.pflege;p.automatik=false;p.Neu();System.Array.Fill(h.lagen,true);h.Anziehen();
     int innenIndizes=0;var innen=h.abdeckung.innen;for(int i=0;i<innen.sharedMesh.subMeshCount;i++)innenIndizes+=(int)innen.sharedMesh.GetIndexCount(i);int innenPunkte=innen.sharedMesh.vertexCount;
     void Innen(string wo){int n=0;for(int i=0;i<innen.sharedMesh.subMeshCount;i++)n+=(int)innen.sharedMesh.GetIndexCount(i);
       Check(innen.enabled&&innen.gameObject.activeInHierarchy&&n==innenIndizes&&innen.sharedMesh.vertexCount==innenPunkte,"Innenteil verändert "+wo);}
     // Trefferlage: Höhe und Seite bestimmen genau ein Teil.
     var vorn=new Vector3(0,0,1);var hinten=new Vector3(0,0,-1);
     Vector3 Seite(int s)=>new Vector3(s==0?-1:1,0,.1f);
     Check(p.Getroffen(vorn,1.45f,0)==Pflege.Ziel.Schulter&&p.Getroffen(Seite(1),1.45f,1)==Pflege.Ziel.Arm&&p.Getroffen(Seite(0),1.15f,0)==Pflege.Ziel.Aermel&&p.Getroffen(vorn,.7f,0)==Pflege.Ziel.Vorn&&p.Getroffen(hinten,.7f,1)==Pflege.Ziel.Hinten,"Trefferlage");
     h.lagen[3]=false;h.Anziehen();Check(p.Getroffen(Seite(1),1.45f,1)==Pflege.Ziel.Schulter,"Lage unter dem Schleier");
     h.lagen[1]=false;h.Anziehen();Check(p.Getroffen(vorn,.7f,0)==Pflege.Ziel.Nichts,"Treffer ohne Stoff");Check(!p.Stofftreffer(vorn,.7f,0,5),"Schaden ohne Stoff");
     System.Array.Fill(h.lagen,true);h.Anziehen();
     // Leichte Treffer ermüden nur; nass reißt es früher, gefroren am frühesten.
     int Bis(float nass,float eis){
       p.Neu();foreach(var z in h.klima.teile){z.stoff.aussen=z.stoff.innen=0;z.eis=0;}
       foreach(var z in h.klima.teile){z.stoff.Add(nass,.5f);z.eis=eis;}
       int n=0;while(n<60){n++;if(p.Stofftreffer(vorn,1.45f,1,.25f))break;Innen("Treffer");}
       for(int i=0;i<8;i++)Check(p.baender[i].offen==(i==1),"Falsches Band "+i);
       foreach(var b in h.gewebe.bahnen)Check(b.spalte<0,"Fremde Bahn beschädigt "+b.name);
       return n;
     }
     int trocken=Bis(0,0),feucht=Bis(1,0),frost=Bis(1,1);
     Check(trocken>feucht&&feucht>frost&&frost>1,"Nässe und Eis "+trocken+" "+feucht+" "+frost);
     yield return null;
     p.Neu();foreach(var z in h.klima.teile){z.stoff.aussen=z.stoff.innen=0;z.eis=0;}
     for(int i=0;i<40&&h.gewebe.bahnen[0].spalte<0;i++)p.Stofftreffer(vorn,.7f,0,.4f);
     Check(h.gewebe.bahnen[0].spalte>=0&&!p.baender[0].offen&&!p.baender[1].offen,"Nur getroffene Lage reißt");Innen("Schärpe");
     // Erst vorn, dann hinten: zwei Trennstellen am selben Träger, nach jeder bleibt alles stetig.
     p.Neu();Check(p.BandAb(Pflege.Typ.Schulter,1,.66f)&&p.BandAb(Pflege.Typ.Schulter,1,.32f),"Zweite Trennstelle");
     Check(p.baender[1].offen&&p.baender[1].Zweifach,"Zwei Trennstellen fehlen");Innen("Träger");
     for(int i=0;i<30;i++)Bildgang(1/30f);yield return null;
     // Reparieren, wieder reißen: jeder Knoten kostet Länge und Güte, nach vier Knoten fehlt Material.
     p.Neu();float laenge=0,guete=2;int knoten=0;var band=p.baender[1];string verlauf="";
     bool Binde(float bis=99){
       if(!p.Beginne(Pflege.Typ.Schulter,1))return false;
       for(int i=0;i<900&&p.Beschaeftigt;i++){held.Pose("ruhe",0,1/25f,true,.2f);if(p.t>=bis)return true;}
       return band.knoten;
     }
     for(int k=0;k<Pflege.MaxKnoten;k++){
       if(k==0)Check(p.BandAb(Pflege.Typ.Schulter,1,.5f),"Reißen");else{for(int i=0;i<60&&band.knoten;i++)p.Stofftreffer(vorn,1.45f,1,.6f);Check(band.offen&&!band.knoten,"Knoten reißt nicht auf "+k);}
       Check(Binde(),"Knoten "+k+" "+p.hinweis);yield return null;
       Check(band.flicken==k+1&&band.guete<=guete+.02f,"Güte steigt trotz Flicken "+band.guete+" "+guete);
       Check(band.Kuerzung>laenge,"Keine Verkürzung");laenge=band.Kuerzung;guete=band.guete;knoten++;verlauf+=$" {band.guete:F2}/{band.Kuerzung:F2}";
     }
     for(int i=0;i<60&&band.knoten;i++)p.Stofftreffer(vorn,1.45f,1,.6f);
     Check(!band.knoten&&!p.Beginne(Pflege.Typ.Schulter,1)&&p.hinweis.Contains("Material"),"Fünfter Knoten ohne Material");
     // Unterbrechung hebt den Zwischenstand auf und beschleunigt den Rest, macht den Knoten aber schlechter.
     p.Neu();p.BandAb(Pflege.Typ.Schulter,1,.5f);Check(Binde(2.4f),"Halber Knoten");p.Abbruch();
     Check(band.fort>1.2f&&band.stoerung==1&&!band.knoten&&band.offen,"Zwischenstand "+band.fort);yield return null;
     // Speichern mitten im Knoten, als Text und zurück: Stand, Güte, Ermüdung, Flicken bleiben.
     band.mued=.31f;band.flicken=2;var n1=new Nahtstand();n1.Merken(h);string text=JsonUtility.ToJson(n1);
     float fort=band.fort;p.Neu();Check(band.fort==0&&band.flicken==0,"Neu setzt nicht zurück");
     JsonUtility.FromJson<Nahtstand>(text).Laden(h);band=p.baender[1];
     Check(band.offen&&!band.knoten&&Abs(band.fort-fort)<1e-4f&&band.flicken==2&&Abs(band.mued-.31f)<1e-4f&&band.stoerung==1,"Laden beim Knoten");
     Check(Binde()&&band.flicken==3,"Weiterbinden nach dem Laden");float gestoert=band.guete;yield return null;
     // Auch während der Handbewegung gespeichert (Spielstand zählt nie die Handhaltung).
     p.Neu();p.BandAb(Pflege.Typ.Schulter,1,.5f);Check(Binde(2.0f)&&p.Beschaeftigt,"Knoten läuft");n1=new Nahtstand();n1.Merken(h);
     Check(n1.baender[1].fort>1.2f&&!n1.baender[1].knoten,"Laufender Knoten nicht gemerkt");p.Abbruch();
     // Altstand ohne die neuen Felder: vorhandener Knoten gilt als ordentlich.
     p.Neu();p.BandAb(Pflege.Typ.Schulter,1,.5f);Check(Binde(),"Altstand");n1=new Nahtstand();n1.Merken(h);for(int i=0;i<8;i++){n1.baender[i].guete=0;n1.baender[i].flicken=0;}
     n1.Laden(h);Check(p.baender[1].knoten&&p.baender[1].guete>=.6f&&p.baender[1].flicken==1,"Altstand");
     // Ein schlechter Knoten löst sich unter Last, ein guter hält deutlich länger.
     float Halt(float g){var b=p.baender[1];b.knoten=true;b.offen=true;b.guete=g;b.rutsch=0;h.klima.aufwand=1;float t=0;while(t<900&&b.knoten){p.Ermuedung(.5f);t+=.5f;}return t;}
     float schlecht=Halt(.15f),gut=Halt(.95f);Check(schlecht<gut*.4f,"Knotenhalt "+schlecht+" "+gut);h.klima.aufwand=0;
     // Grundkleid ohne gefundenes Gewand: Schaden übersteht Speichern und Laden der Reise.
     p.Neu();p.BandAb(Pflege.Typ.Schulter,0,.4f);p.baender[0].mued=.27f;
     int slot=f.s.aktiv[0];f.s.aktiv[0]=0;Einkleiden();
     h=held;p=h.pflege;p.Neu();p.BandAb(Pflege.Typ.Schulter,0,.4f);p.baender[0].mued=.27f;
     Check(gewand==null&&Speichern(),"Grundkleid speichern");Check(!string.IsNullOrEmpty(f.s.stoffOhne),"Grundkleid ohne Stand");
     ZumTitel();yield return null;var geladen=Spielstand.Lade(nr,out var fehler);Check(geladen!=null,fehler);
     Einschiffen(new Fahrt(nr,0,nr==2?1:0,stand:geladen));versteckt=true;Bildgang();
     Check(held.pflege.baender[0].offen&&Abs(held.pflege.baender[0].mued-.27f)<.02f,"Grundkleid nach dem Laden heil");
     Log($"Stoffleben {nr} · Treffer bis Riss trocken/nass/gefroren {trocken}/{feucht}/{frost} · Knoten Güte/Kürzung{verlauf} · nach Störung {gestoert:F2} · Halt schlecht {schlecht:F0} s, gut {gut:F0} s · Innenteil {innenPunkte} Punkte unverändert");
     ZumTitel();yield return null;
   }
   Log("Stofflebenprobe OK");Application.Quit(0);
 }
}
}
