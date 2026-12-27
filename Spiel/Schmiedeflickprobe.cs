using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// --schmiedflickprobe: Auftrag bei der Schmiedin mit echtem Eisen, Vorrang, Nacht, fehlendes Material und Laden (O141).
public partial class Ablauf {
 IEnumerator Schmiedeflickprobe(){
  int fehler=0;void Soll(bool ok,string t){if(!ok)fehler++;Log((ok?"SCHMIEDFLICK | ok | ":"ABWEICHUNG | SCHMIEDFLICK | ")+t);}
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);f.DorfWetter=()=>new Vector4(0,16,0,1);
  void Schritt(float dt){f.k.gegner.Clear();f.k.gefahr=0;f.p.hueter=1;f.Tick(dt);}
  for(int i=0;i<9000&&!f.SchmiedFlicktDa;i++){Schritt(.1f);if(i%200==0)yield return null;}
  Soll(f.SchmiedFlicktDa,"Schmiedin und Schmiedehof sind da");if(!f.SchmiedFlicktDa){Application.Quit(2);yield break;}
  var w=f.Wirtschaft.buch;const string hof=KettenRegel.Schmiedehof;var a=f.Dorfkette.leute[4];var st=f.FlickStelle("schmied");Soll(st!=null&&st.Name=="die Schmiedin"&&!st.Laeuft,"Andockstelle für das Fenster");
  Vector2 fern=f.p.ort,werk=f.Dorfkette.Platz(4);void Hin()=>f.p.ort=f.g.Nahe(werk,.38f,true,werk);
  IEnumerator Bis(Func<bool> ende,int takte){for(int i=0;i<takte&&!ende();i++){Schritt(.1f);if(i%200==0)yield return null;}}
  Fund Metall(){for(int i=0;i<400;i++){var q=f.Wuerfle(1,2,-1,-1,5);q.rollenMaske=0;q.start=0;if(f.FlickpreisVon(q).beruf=="schmied"){f.s.besitz.Add(q);f.Trage(q);return q;}}return null;}

  // 1 Rüstung und Waffe, sie arbeitet gerade an etwas anderem
  f.s.stil=2;f.s.level=10;var stueck=Metall();Soll(stueck!=null&&f.s.Getragen(1)==stueck,"Armreif aus Metall getragen");if(stueck==null){Application.Quit(2);yield break;}
  stueck.verschleiss=.8f;f.Waffe.verschleiss=.7f;w.Mitbringen(hof,"eisen",6);w.Mitbringen(hof,"holz",4);f.Markt.muenzen=300;
  yield return Bis(()=>a.tat==KettenTat.Werken,20000);Soll(a.tat==KettenTat.Werken&&a.rezept!="flicken","Sie arbeitet an eigener Ware: "+a.rezept);string vorher=a.rezept;
  Soll(!st.Beauftragen(f.FlickStuecke("schmied"),out string t),"Aus der Ferne nimmt sie nichts an: "+t);Hin();
  var was=f.FlickStuecke("schmied");var r=f.FlickRechnen(was);int preis=r.lohn+f.FlickMaterialpreis(r);Soll(was.Count==2&&r.ware.ContainsKey("eisen")&&r.ware["eisen"]==2,"Zwei Stücke, zwei Eisen: "+f.FlickSatz(r,preis));
  Soll(st.Fehlt(r)==null,"Material ist da");bool ja=st.Beauftragen(was,out t);Log("SCHMIEDFLICK | Annahme: "+t);
  Soll(ja&&f.Markt.muenzen==300-preis&&w.Geld("kette.treuhand")>=preis,"Bezahlt, Geld liegt beim Treuhänder");Soll(t.Contains("zur Seite"),"Sie legt es zur Seite");Soll(a.rezept==vorher,"Angefangenes geht vor");
  Soll(!st.Beauftragen(was,out _),"Kein zweiter Auftrag nebenher");
  var mitten=new Fahrt(0,0,2,stand:JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s)));Soll(mitten.SchmiedAuftrag.da&&mitten.SchmiedAuftrag.funde.Count==1&&mitten.SchmiedAuftrag.waffen.Count==1,"Auftrag übersteht das Laden");
  yield return Bis(()=>f.SchmiedFlickt,60000);Soll(f.SchmiedFlickt,"Sie arbeitet an den Sachen: "+a.grund);int eisen=w.Bestand(hof,"eisen"),verbraucht=w.Verbraucht("eisen");
  // Im Bild: Sie hat das Stück des Spielers in der Zange, mit Hammer und Funken. Die Regeln stehen solange, nur das Bild läuft.
  f.p.ort=f.g.Nahe(werk,.38f,true,werk+new Vector2(0,3));var anfang=a.fortschritt;var gesehen=new bool[3];
  for(int art=2;art>=1;art--){
   a.fortschritt=art==2?0:a.dauer*.7f;int bilder=0;
   for(int i=0;i<2400&&bilder<3;i++){
    f.k.gefahr=0;f.k.gegner.Clear();f.p.hueter=1;f.k.zeit+=1/30f;InsBild(1/30f);Effekte(1/30f);if(i%4==0)yield return null;if(schmiedewacht==null||schmiedewacht.WerkArt!=art||schmiedewacht.SchmiedZustand!=3||i%23!=0)continue;gesehen[art]=true;
    var am=schmiedewacht.Werkort;var weg=am-schmiedewacht.SchmiedOrt.position;weg.y=0;weg.Normalize();var quer=Vector3.Cross(Vector3.up,weg);cam.nearClipPlane=.05f;cam.transform.position=am+(bilder==0?weg*1.9f+Vector3.up*.8f:bilder==1?weg*.35f+quer*.75f+Vector3.up*.6f:weg*.45f-quer*.6f+Vector3.up*.55f);cam.transform.LookAt(am+Vector3.up*(bilder==0?.2f:0));cam.fieldOfView=bilder==0?46:36;Effekte(.0001f);u.Anfang(1440,900,true);Foto("Flicken-"+(art==1?"Klinge":"Blech")+bilder,1200,1000);bilder++;
   }
  }
  a.fortschritt=anfang;Hin();Soll(gesehen[1]&&gesehen[2],"Blech und Klinge liegen sichtbar auf dem Amboss: "+gesehen[2]+", "+gesehen[1]);
  yield return Bis(()=>st.Fertig,60000);Soll(st.Fertig&&!f.SchmiedAuftrag.behelf,"Fertig");Soll(w.Verbraucht("eisen")-verbraucht==2,"Zwei Eisen verbraucht: "+(w.Verbraucht("eisen")-verbraucht)+", Lager vorher "+eisen);
  Soll(stueck.Tausendstel==200&&f.Waffe.Tausendstel==300,"Bis zum Abholen unverändert");Hin();ja=st.Abholen(out t);Log("SCHMIEDFLICK | Abholen: "+t);
  Soll(ja&&stueck.Tausendstel==1000&&f.Waffe.Tausendstel==1000&&f.Markt.muenzen==300-preis&&!st.Laeuft,"Beides heil, kein zweites Mal bezahlt");Soll(w.Bilanz()==null,"Buch stimmt");

  // 2 Nachts an der Schmiede ablegen
  yield return Bis(()=>f.DorfNacht&&f.DorfStunde>=22,60000);stueck.verschleiss=.3f;Hin();ja=st.Beauftragen(f.FlickStuecke("schmied"),out t);Log("SCHMIEDFLICK | Nachts: "+t);Soll(ja&&t.Contains("morgen früh"),"Nachts nimmt sie an und legt es hin");
  for(int i=0;i<50;i++)Schritt(.1f);Soll(!f.SchmiedFlickt,"Nachts wird nicht gearbeitet");yield return Bis(()=>st.Fertig,60000);Soll(st.Fertig&&!f.DorfNacht,"Am Tag darauf fertig");Hin();st.Abholen(out _);Soll(stueck.Tausendstel==1000,"Wieder heil");

  // 3 Bogen ohne Sehne: Wartezeit nennen, nach drei Tagen notdürftig und Geld zurück
  f.s.stil=1;f.Waffe.verschleiss=.8f;int sehne=w.Bestand(hof,"sehne");if(sehne>0)w.Verbrauchen(hof,"sehne",sehne);f.Markt.muenzen=300;Hin();was=f.FlickStuecke("schmied");r=f.FlickRechnen(was);preis=r.lohn+f.FlickMaterialpreis(r);
  Soll(r.ware.ContainsKey("holz")&&r.ware.ContainsKey("sehne")&&!r.ware.ContainsKey("eisen"),"Bogen braucht Holz und Sehne: "+Fahrt.FlickWaren(r));string fehlt=st.Fehlt(r);Soll(fehlt!=null&&fehlt.Contains("drei Tage"),"Fenster nennt Mangel und Wartezeit: "+fehlt);
  ja=st.Beauftragen(was,out t);Log("SCHMIEDFLICK | Ohne Sehne: "+t);Soll(ja&&t.Contains("drei Tage"),"Sie sagt, was fehlt und wie lange");
  void Leer(){foreach(var q in new[]{hof,KettenRegel.Forst}){int n=w.Frei(q,"sehne");if(n>0)w.Verbrauchen(q,"sehne",n);}}
  int ab=w.Takt;bool andere=false;for(int i=0;i<200000&&!st.Fertig;i++){Leer();Schritt(.1f);if(a.tat==KettenTat.Werken&&a.rezept!="flicken")andere=true;if(i%200==0)yield return null;}
  Soll(st.Fertig&&f.SchmiedAuftrag.behelf&&w.Takt-ab>=72,"Nach drei Tagen notdürftig, Stunden "+(w.Takt-ab));Log("SCHMIEDFLICK | Eigene Arbeit in der Wartezeit: "+(andere?"ja":"nein"));
  Hin();ja=st.Abholen(out t);Log("SCHMIEDFLICK | Notdürftig: "+t);Soll(ja&&f.Waffe.Tausendstel==600&&f.Markt.muenzen==300-r.lohn/2,"Halb gerichtet, Rest zurück: Zustand "+f.Waffe.Tausendstel+", Münzen "+f.Markt.muenzen);Soll(w.Bilanz()==null,"Buch stimmt am Ende");

  // 4 Selbst flicken: nur am Amboss, höchstens so gut wie das Können
  const string ich=Fahrt.FischSpieler;int Eisen()=>w.Frei(ich,"eisen");int Lehre(){foreach(var q in f.s.berufskenntnisse)if(q.akteur=="held"&&q.berufId=="schmied")return q.xp;return 0;}
  f.BerufLernen("held","schmied",Mathf.Max(0,20-Lehre()));Soll(f.Berufsstufe("held","schmied")==2,"Schmied der Stufe 2");Soll(w.Mitbringen(ich,"eisen",9),"Eigenes Eisen: "+Eisen());stueck.verschleiss=.8f;
  int fe=Eisen(),lehre=Lehre();f.p.ort=fern;Soll(!f.FlickenSelbst(stueck,out t)&&Eisen()==fe&&stueck.Tausendstel==200,"Fern vom Amboss geht es nicht: "+t);Hin();
  ja=f.FlickenSelbst(stueck,out t);Soll(ja&&stueck.Tausendstel==700&&Eisen()<fe&&Lehre()>lehre,"Stufe 2 kommt bis 70 %: "+stueck.Tausendstel+", Eisen "+fe+" auf "+Eisen()+" "+t);
  fe=Eisen();lehre=Lehre();ja=f.FlickenSelbst(stueck,out t);Soll(!ja&&stueck.Tausendstel==700&&Eisen()==fe&&Lehre()==lehre,"Zweites Mal kostet und lehrt nichts: "+t);
  f.BerufLernen("held","schmied",Mathf.Max(0,80-Lehre()));Soll(f.Berufsstufe("held","schmied")==5&&f.FlickenSelbst(stueck,out t)&&stueck.Tausendstel==1000,"Stufe 5 macht heil: "+stueck.Tausendstel+" "+t);Soll(w.Bilanz()==null,"Buch stimmt nach eigener Arbeit");

  // 5 Alte und kaputte Stände
  var alt=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));alt.schmiedkunde=null;var x=new Fahrt(0,0,2,stand:alt);Soll(!x.SchmiedAuftrag.da,"Alter Stand ohne Auftrag");
  alt=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));alt.schmiedkunde="{defekt";x=new Fahrt(0,0,2,stand:alt);Soll(!x.SchmiedFlicktDa&&x.s.schmiedkunde=="{defekt","Unlesbarer Text bleibt unangetastet");
  f.p.ort=fern;Log("SCHMIEDFLICK | Ende, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
