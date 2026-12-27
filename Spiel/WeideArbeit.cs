using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 const int WeideHolz=2,WeideEinlage=10,WeideLohn=5;bool weideAuto,weideNeuGestartet;
 public System.Func<Vector2,float,bool> WeideFeuerSicher;
 public bool WeideGefahrlos(Vector2 p,float radius)=>WeideFeuerSicher!=null?WeideFeuerSicher(p,radius):!g.Feuerfrei(p,radius);
 bool WeideOrtFrei(Vector2 q){
  if(Vector2.Distance(q,MarktPosition(0))<14||Vector2.Distance(q,g.altar.P)<14||!g.Frei(q,.8f,Offen,true)||!WeideGefahrlos(q,3f)||Wasserreise.Tiefe(g,q)>.04f||!Siedlungen.WirtschaftPlatzFrei(this,q,1.1f))return false;
  foreach(var strasse in g.roads)if(strasse.Breite(q)>-2.5f)return false;return true;
 }
 bool WeidePlatz(out Vector2 mitte){
  mitte=default;var d=Wirtschaft;if(d==null||!d.npcBereit||g.altar==null)return false;var basis=d.NpcOrt;
  for(int ring=7;ring<=60;ring++)for(int i=0;i<32;i++){
   float a=i*Mathf.PI/16;var q=basis+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*ring*.5f;if(!WeideOrtFrei(q))continue;
   var weg=new System.Collections.Generic.List<Vector2>();if(!g.suche.FindeBreit(basis,q,Offen,.34f,weg,WeideFussFrei)||weg.Count==0||(weg[weg.Count-1]-q).sqrMagnitude>.25f)continue;mitte=q;return true;
  }return false;
 }
 bool WeideKannEinrichten(){var d=Wirtschaft;var w=d?.buch;return w!=null&&d.weide==null&&d.npcBereit&&g.Bruch&&g.altar!=null&&p.hp>0&&k.gefahr<=0&&MarktOrt(0)&&(p.ort-MarktPosition(0)).sqrMagnitude<=64&&w.Frei("spieler","holz")>=WeideHolz&&Markt.muenzen>=WeideEinlage&&w.Geld("dorf.hof")<=Ortswirtschaft.MaxGeld-WeideEinlage&&(long)w.GeldEingelegt+WeideEinlage<=int.MaxValue;}
 bool WeideBuchenEinrichtung(Vector2 q,out string grund){
  grund="Weide braucht Ortswirtschaft, 2 Holz, 10 Münzen und einen sicheren freien Platz.";var d=Wirtschaft;var w=d?.buch;if(!WeideKannEinrichten()||!WeideOrtFrei(q))return false;
  // The initial village-owned animals are a one-time world endowment, not a player purchase.
  var neu=Weidewirtschaft.Neu("weide.glockenbruch.0",q.x,q.y,4,2,2,0,w.OrtDaten(0).Wasser>=Weidewirtschaft.WasserMin&&WeideNaturquelle(q),w.Takt);if(neu==null)return false;
  if(!w.SpielEinzahlung("dorf.hof",WeideEinlage,ref Markt.muenzen))return false;if(!w.Verbrauchen("spieler","holz",WeideHolz))throw new System.InvalidOperationException("Geprüftes Weideholz fehlt");
  d.weide=neu;d.weideEigentuemer="dorf.hof";d.weideMelkeimer=true;d.weideSpielerKraft=new Erschoepfung.Zustand();d.weideNpcKraft=new Erschoepfung.Zustand();WirtschaftNebenbetriebeVerbinden();geaendert=true;grund=neu.WasserNah?"Ortsweide mit natürlichem Wasserzugang eingerichtet.":"Ortsweide eingerichtet: keine natürliche Tränke, Brunnenwasser bringen.";return true;
 }
 public bool WeideEinrichten(out string grund){grund="Weide braucht Ortswirtschaft, 2 Holz, 10 Münzen und einen sicheren freien Platz.";return WeideKannEinrichten()&&WeidePlatz(out var q)&&WeideBuchenEinrichtung(q,out grund);}
 public System.Collections.IEnumerator WeideEinrichtenGestuft(System.Action<bool,string> fertig){
  if(!WeideKannEinrichten()){fertig(false,"Weide braucht 2 Holz, 10 Münzen und einen sicheren Standort.");yield break;}var d=Wirtschaft;var basis=d.NpcOrt;var zeit=System.Diagnostics.Stopwatch.StartNew();
  for(int ring=7;ring<=60;ring++)for(int i=0;i<32;i++){
   if(Wirtschaft!=d||!WeideKannEinrichten()||(d.NpcOrt-basis).sqrMagnitude>.04f){fertig(false,"Weidesuche abgebrochen; nichts wurde verbraucht.");yield break;}
   float a=i*Mathf.PI/16;var q=basis+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*ring*.5f;
   if(WeideOrtFrei(q)){
    System.Collections.Generic.List<Vector2> pfad=null;var suchlauf=BedarfWegGestuft(basis,q,weg=>pfad=weg);while(suchlauf.MoveNext())yield return null;
    if(Wirtschaft!=d||!WeideKannEinrichten()||(d.NpcOrt-basis).sqrMagnitude>.04f){fertig(false,"Weidesuche abgebrochen; nichts wurde verbraucht.");yield break;}
    if(pfad!=null&&pfad.Count>0&&(pfad[pfad.Count-1]-q).sqrMagnitude<=.25f){bool ok=WeideBuchenEinrichtung(q,out string grund);fertig(ok,grund);yield break;}
   }
   if(zeit.Elapsed.TotalMilliseconds>=2){yield return null;zeit.Restart();}
  }fertig(false,"Kein sicherer, erreichbarer Weideplatz außerhalb der Wege gefunden.");
 }
 Erschoepfung.Zustand WeideKraft(string id){var d=Wirtschaft;if(d==null)return null;if(id=="spieler")return d.weideSpielerKraft??(d.weideSpielerKraft=new Erschoepfung.Zustand());if(id=="dorf.feldkraft")return d.weideNpcKraft??(d.weideNpcKraft=new Erschoepfung.Zustand());return null;}
 bool WeideWerkzeug(string id,string werkzeug){
  var d=Wirtschaft;if(d==null)return false;if(d.weide==null){if(werkzeug!="eimer"||Siedlungen.AnzahlBauten(Siedlungen.FuerGebiet(s,g.id),1)<1)return false;return id=="spieler"?d.weideNpcWasser==0:id=="dorf.feldkraft"&&d.weideSpielerWasser==0&&WeideNpcVerfuegbar();}if(d.weideEigentuemer!="dorf.hof")return false;
  if(werkzeug=="melkeimer"&&(d.weideSpielerWasser>0||d.weideNpcWasser>0)||werkzeug=="eimer"&&(id=="spieler"?d.weideNpcWasser>0:d.weideSpielerWasser>0))return false;
  bool werkzeugDa=werkzeug=="sichel"?(id=="spieler"?d.sichel:id=="dorf.feldkraft"&&d.npcSichel):d.weideMelkeimer&&(werkzeug=="melkeimer"||werkzeug=="eimer"||werkzeug=="heugabel");if(!werkzeugDa)return false;
  if(id=="spieler")return true;return id=="dorf.feldkraft"&&WeideNpcVerfuegbar();
 }
 bool WeideNpcVerfuegbar(){var d=Wirtschaft;const string id="dorf.feldkraft";return d!=null&&d.npcBereit&&WirtschaftNpcSicher()&&(!PersonenGangAktiv||(FeldkraftGastgang.zweck==1||FeldkraftGastgang.zweck==3)&&FeldkraftGastgang.phase==2)&&!SiedlungsEinzugBeschaeftigt()&&!SiedlungsLiegepose("dorf.feldkraft",out _,out _)&&(AktuelleBaustelle==null||(AktuelleBaustelle.status!=1&&AktuelleBaustelle.status!=2&&AktuelleBaustelle.status!=5))&&(Bote==null||Bote.akteur!=id||Bote.phase==3);}
 bool WeideArbeitsplatz(Berufsvorgang v){var d=Wirtschaft;if(v==null||!g.Bruch||d==null||v.ortId!=d.id||v.rolle!="viehbauer")return false;if(v.aktion=="wasserholen")return WeideWasserArbeitsplatz(v);if(d.weide==null||d.weide.Pausiert)return false;if(v.aktion=="traenken"&&WeideEimer(v.akteur)<=0)return false;if(v.aktion=="melken"&&v.werkzeug=="melkeimer"){var pos=v.akteur=="spieler"?p.ort:d.NpcOrt;if(v.zielTier==0){v.zielTier=WeideMelkbaresTier(pos,Berufsstufe(v.akteur=="spieler"?"held":v.akteur,"viehbauer"),1.1f);if(v.zielTier>0)geaendert=true;}return v.zielTier>0&&WeideMelkNah(v.zielTier,pos);}return (v.aktion=="traenken"&&v.werkzeug=="eimer"||v.aktion=="fuettern"&&v.werkzeug=="heugabel"||v.aktion=="maehen"&&v.werkzeug=="sichel")&&(v.Anker-new Vector2(d.weide.X,d.weide.Z)).sqrMagnitude<=64&&g.Direkt(v.Anker,new Vector2(d.weide.X,d.weide.Z),.1f,Offen);}
 public bool WeideMelkenStart(bool npc,out string grund)=>WeideArbeitStart(npc,WdAktion.Melken,out grund);
 public bool WeideArbeitStart(bool npc,WdAktion art,out string grund){
  grund="Kein freier, ausgeruhter Akteur, Melkeimer oder melkbares Tier.";var d=Wirtschaft;var w=d?.buch;var herd=d?.weide;string id=npc?"dorf.feldkraft":"spieler";string aktion=art==WdAktion.Melken?"melken":art==WdAktion.Traenken?"traenken":art==WdAktion.Fuettern?"fuettern":art==WdAktion.Maehen?"maehen":"";string werkzeug=art==WdAktion.Melken?"melkeimer":art==WdAktion.Traenken?"eimer":art==WdAktion.Maehen?"sichel":"heugabel";
  if(art==WdAktion.Traenken&&!npc&&d?.wasserVorfall!=null&&d.wasserVorfall.status==2&&d.wasserVorfall.ziel==1){grund="Der übernommene Eimer ist für den Siedlungsspeicher zugesagt.";return false;}
  if(herd==null||herd.Pausiert||w==null||p.hp<=0||k.gefahr>0||aktion==""||!WeideWerkzeug(id,werkzeug)||art==WdAktion.Melken&&herd.MilchImEuter()<=0||art==WdAktion.Fuettern&&w.Frei("dorf.hof","heu")<=0||art==WdAktion.Maehen&&herd.HeuErnteMoeglich(Berufsstufe(npc?id:"held","viehbauer"))<=0||art==WdAktion.Traenken&&(WeideEimer(id)<=0||herd.TrogT>=herd.TrogMax)||w.ArbeitFrei(id)<1||Erschoepfung.PauseEmpfohlen(WeideKraft(id)))return false;
  var pos=npc?d.NpcOrt:p.ort;var ziel=new Vector2(herd.X,herd.Z);int stufe=Berufsstufe(npc?id:"held","viehbauer"),tier=0;
  if(npc&&!weideAuto&&(PersonenGangAktiv||(p.ort-pos).sqrMagnitude>16||!g.Direkt(p.ort,pos,.1f,Offen))||npc&&(!PersonenBuchbar||w.Geld("dorf.hof")<WeideLohn||w.Geld(id)>Ortswirtschaft.MaxGeld-WeideLohn))return false;
  if(art==WdAktion.Melken){tier=npc&&weideAuto?FeldkraftGastgang.tierId:WeideMelkbaresTier(pos,stufe,npc?64f:1.1f);if(tier<=0){grund="Geh seitlich zum Euter eines melkbaren Tiers.";return false;}if(npc&&!weideAuto&&!WeideMelkNah(tier,pos)&&!WeideMelkStand(tier,pos,out ziel)){grund="Kein sicherer Zugang zum Tier.";return false;}if(!npc&&!WeideMelkNah(tier,pos)){grund="Stell dich seitlich dicht zum Euter.";return false;}}
  if(npc&&!weideAuto&&((art==WdAktion.Melken&&!WeideMelkNah(tier,pos))||(art!=WdAktion.Melken&&(pos-ziel).sqrMagnitude>4))){if(AktuelleBerufsaktion!=null&&(AktuelleBerufsaktion.phase==1||AktuelleBerufsaktion.akteur==id&&AktuelleBerufsaktion.phase!=3&&!(AktuelleBerufsaktion.phase==2&&AktuelleBerufsaktion.rolle=="viehbauer")))return false;var gang=new Personengang{akteur=id,heimX=pos.x,heimZ=pos.y,zweck=1,weideAktion=(int)art,tierId=tier};if(!WeideGangWeg(gang,ziel,1)){grund="Kein sicherer Fußweg zur Weide.";return false;}s.personengang=gang;geaendert=true;grund="Die Feldkraft geht zum Tier.";return true;}
  if(art==WdAktion.Melken?!WeideMelkNah(tier,pos):(pos-ziel).sqrMagnitude>64)return false;
  bool ok=BerufsaktionStart(id,d.id,"viehbauer",aktion,werkzeug,pos,Weidewirtschaft.Dauer(art,stufe),tier);if(ok){if(!npc&&art==WdAktion.Melken){var tierOrt=WeideTierEuterOrt(tier);if(tierOrt.HasValue)p.winkel=Winkel(tierOrt.Value-pos);}grund="Weidearbeit begonnen; ihre Wirkung wird erst nach Abschluss gebucht.";}return ok;
 }
 bool WeideBuchen(Berufsvorgang v){
  var d=Wirtschaft;var w=d?.buch;var herd=d?.weide;if(w==null||(herd==null&&v.aktion!="wasserholen")||!WeideArbeitsplatz(v)||!WeideWerkzeug(v.akteur,v.werkzeug)||w.ArbeitFrei(v.akteur)<1)return false;
  bool npc=v.akteur=="dorf.feldkraft";if(v.akteur!="spieler"&&!npc)return false;if(npc&&(!PersonenBuchbar||w.Geld("dorf.hof")<WeideLohn||w.Geld(v.akteur)>Ortswirtschaft.MaxGeld-WeideLohn))return false;
  var art=v.aktion=="melken"?WdAktion.Melken:v.aktion=="traenken"?WdAktion.Traenken:v.aktion=="maehen"?WdAktion.Maehen:WdAktion.Fuettern;var a=new WdAkteur{Id=v.akteur,Rang=Berufsstufe(npc?v.akteur:"held","viehbauer"),Werkzeug=v.werkzeug,X=v.x,Z=v.z,TierId=v.zielTier};int menge;
  if(v.aktion=="wasserholen"){if(!WeideWasserBuchen(v))return false;menge=4;}else if(art==WdAktion.Traenken){if(!herd.TraenkenAusEimer(a,WeideEimer(v.akteur),out menge)||menge<=0)return false;if(npc){d.weideNpcWasser-=menge;if(d.weideNpcWasser==0)d.weideNpcWasserVorgang=0;}else d.weideSpielerWasser-=menge;d.weideWasserVerbraucht+=menge;WeideWasserHilfeGeliefert(v.akteur,menge,0);}else if(!herd.Aktion(a,art,out menge)||menge<=0)return false;
  bool lohn=npc?w.Helfen("dorf.hof",v.akteur,1,WeideLohn):w.Arbeiten(v.akteur,1);if(!lohn)throw new System.InvalidOperationException("Geprüfte Melkarbeit nicht buchbar");if(npc)PersonenNotiere("weidelohn",v.id,WeideLohn,v.aktion=="melken"?"milch":v.aktion=="maehen"?"heu":"",menge);return true;
 }

 bool WeideFussFrei(Vector2 q)=>g.Frei(q,.34f,Offen,true)&&Wasserreise.Tiefe(g,q)<.4f&&(WagenTiefe==null||WagenTiefe(q)<400f);
 bool WeideFussSegment(Vector2 a,Vector2 b){int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/.15f));for(int i=1;i<=n;i++)if(!WeideFussFrei(Vector2.Lerp(a,b,(float)i/n)))return false;return true;}
 bool WeideGangWeg(Personengang a,Vector2 ziel,int phase){var d=Wirtschaft;if(d==null)return false;var weg=new System.Collections.Generic.List<Vector2>();if(!g.suche.FindeBreit(d.NpcOrt,ziel,Offen,.34f,weg,WeideFussFrei)||weg.Count==0||(weg[weg.Count-1]-ziel).sqrMagnitude>.25f)return false;a.weg=weg;a.index=0;a.phase=phase;a.stillstand=0;geaendert=true;return true;}
 System.Collections.IEnumerator weideWegSuche;Personengang weideWegAkteur;System.Collections.Generic.List<Vector2> weideWegErgebnis;Vector2 weideWegStart;int weideWegPhase;float weideWegWarte;
 // A blocked water carrier replans in independent, bounded slices. Nothing is reserved before a valid route exists.
 int WeideWegNebenbei(Personengang a,Vector2 ziel,int phase,float dt){var d=Wirtschaft;if(d==null||a==null)return -1;if(weideWegAkteur!=a||weideWegPhase!=phase){weideWegSuche=null;weideWegAkteur=a;weideWegPhase=phase;weideWegWarte=0;}if(weideWegWarte>0){weideWegWarte=Mathf.Max(0,weideWegWarte-dt);return 0;}if(weideWegSuche==null){weideWegErgebnis=null;weideWegStart=d.NpcOrt;weideWegSuche=BedarfWegGestuft(weideWegStart,ziel,w=>weideWegErgebnis=w);}if(weideWegSuche.MoveNext())return 0;weideWegSuche=null;var weg=weideWegErgebnis;weideWegErgebnis=null;if(FeldkraftGastgang!=a||(d.NpcOrt-weideWegStart).sqrMagnitude>.04f||weg==null||weg.Count==0||(weg[weg.Count-1]-ziel).sqrMagnitude>.25f){weideWegWarte=1;return -1;}a.weg=weg;a.index=0;a.phase=phase;a.stillstand=0;geaendert=true;return 1;}
 void WeideWegSucheLoesen(Personengang a){if(weideWegAkteur==a){weideWegSuche=null;weideWegAkteur=null;weideWegErgebnis=null;weideWegWarte=0;}}
 void WeideGangTick(Personengang a,float dt){var d=Wirtschaft;if(d==null||dt<=0||((a.zweck!=3&&a.zweck!=4)&&d.weide==null)||SiedlungsBauGefahr(d.NpcOrt))return;
  if(a.phase==2){
   if(a.zweck==4){if(!a.versucht){a.versucht=true;a.gekauft=SiedlungsWasserNpcBuchen(a,out string text);a.grund=text;geaendert=true;}int rueck=WeideWegNebenbei(a,a.Heim,3,dt);if(rueck<0)a.grund="Rückweg vom Speicher blockiert";return;}
   if(a.zweck==3){if(!a.versucht){a.versucht=true;weideAuto=true;bool ok=WeideWasserHolen(true,out string text);weideAuto=false;a.gekauft=ok;a.grund=text;geaendert=true;if(ok){weideNeuGestartet=true;return;}}var arbeit=AktuelleBerufsaktion;if(a.gekauft&&arbeit!=null&&arbeit.akteur=="dorf.feldkraft"&&arbeit.aktion=="wasserholen"&&arbeit.phase==1)return;int rueck=WeideWegNebenbei(a,a.Heim,3,dt);if(rueck<0){a.grund="Rückweg vom Brunnen blockiert";WeideWasserStau(a,3);}return;}
   if(a.zweck==2){WeideNpcMilchAbholen();if(!a.versucht){a.versucht=true;a.gekauft=WeideTierBuchen("dorf.feldkraft",a.tierId,a.tierVerkauf,out string text);a.grund=text;geaendert=true;}if(a.stillstand>0){a.stillstand=Mathf.Max(0,a.stillstand-dt);return;}if(!WeideGangWeg(a,a.Heim,3)){a.grund="Rückweg von der Weide blockiert";a.stillstand=3;}return;}
   if(!a.versucht){a.versucht=true;weideAuto=true;bool ok=WeideArbeitStart(true,(WdAktion)a.weideAktion,out string grund);weideAuto=false;a.gekauft=ok;a.grund=grund;geaendert=true;if(ok){weideNeuGestartet=true;return;}}
   var v=AktuelleBerufsaktion;if(a.gekauft&&v!=null&&v.akteur=="dorf.feldkraft"&&v.phase==1&&(v.aktion=="melken"||v.aktion=="fuettern"||v.aktion=="traenken"||v.aktion=="maehen"))return;
   WeideNpcMilchAbholen();if(a.stillstand>0){a.stillstand=Mathf.Max(0,a.stillstand-dt);return;}if(!WeideGangWeg(a,a.Heim,3)){a.grund="Rückweg von der Weide blockiert";a.stillstand=3;}return;
  }
  if(a.phase!=1&&a.phase!=3)return;while(a.index<a.weg.Count&&(d.NpcOrt-a.weg[a.index]).sqrMagnitude<(a.phase==1&&a.weideAktion==(int)WdAktion.Melken&&a.tierId>0?.0025f:.04f))a.index++;
  if(a.index>=a.weg.Count){a.phase=a.phase==1?2:4;geaendert=true;return;}
  var ziel=a.weg[a.index];var vor=d.NpcOrt;var delta=ziel-vor;var neu=g.Gehe(vor,delta.normalized*Mathf.Min(delta.magnitude,1.3f*dt),.34f,Offen,true);if(!WeideFussSegment(vor,neu))neu=vor;d.npcX=neu.x;d.npcZ=neu.y;
  if((neu-vor).sqrMagnitude<.000001f){a.stillstand+=dt;WeideWasserStau(a,dt);if(a.stillstand>=3){var ende=a.phase==1&&(a.zweck==3||a.zweck==4)&&a.weg.Count>0?a.weg[a.weg.Count-1]:a.phase==1&&a.weideAktion==(int)WdAktion.Melken&&a.tierId>0&&WeideMelkStand(a.tierId,d.NpcOrt,out var melkhilfe)?melkhilfe:a.phase==1?new Vector2(d.weide.X,d.weide.Z):a.Heim;bool wasserweg=a.zweck==3||a.zweck==4||a.zweck==1&&a.weideAktion==(int)WdAktion.Traenken;if(wasserweg)WeideWegNebenbei(a,ende,a.phase,dt);else{WeideGangWeg(a,ende,a.phase);a.stillstand=0;}}}else{a.stillstand=0;WeideWegSucheLoesen(a);WeideWasserStauGeloest(a);}geaendert=true;
 }
 bool WeideStartTickUeberspringen(Berufsvorgang v){if(!weideNeuGestartet)return false;weideNeuGestartet=false;return v!=null&&v.akteur=="dorf.feldkraft"&&(v.aktion=="melken"||v.aktion=="fuettern"||v.aktion=="traenken"||v.aktion=="maehen"||v.aktion=="wasserholen");}
 void WeideBelasten(Berufsvorgang v,float dt){var z=WeideKraft(v.akteur);if(z!=null)Erschoepfung.Schritt(z,dt,1.15f,.25f,0,0,18,false,false);}
 void WeideRuhe(float dt){var d=Wirtschaft;if(d?.buch==null||dt<=0)return;var v=AktuelleBerufsaktion;bool aktiv=v!=null&&v.phase==1&&(v.aktion=="melken"||v.aktion=="fuettern"||v.aktion=="traenken"||v.aktion=="maehen"||v.aktion=="wasserholen");if(d.weideSpielerKraft!=null&&(!aktiv||v.akteur!="spieler"))Erschoepfung.Schritt(d.weideSpielerKraft,dt,p.unterwegs?.7f:0,0,0,0,18,false,false);if(d.weideNpcKraft!=null&&(!aktiv||v.akteur!="dorf.feldkraft"))Erschoepfung.Schritt(d.weideNpcKraft,dt,(Bote!=null&&Bote.akteur=="dorf.feldkraft"&&Bote.phase!=3||PersonenGangAktiv&&FeldkraftGastgang.zweck!=0&&(FeldkraftGastgang.phase==1||FeldkraftGastgang.phase==3))?.7f:0,0,0,0,18,false,false);}
}}
