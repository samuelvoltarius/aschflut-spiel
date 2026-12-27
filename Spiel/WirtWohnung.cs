using System.Collections.Generic;
using UnityEngine;
namespace Aschflut { public partial class Fahrt {
 bool WirtFussweg(WirtPerson w,Vector2 von,Vector2 ziel,Siedlungsbau haus,out List<Vector2> weg){
  weg=null;var sied=SiedlungId(w.siedlung);Siedlungsbau schank=null;if(sied?.bauten!=null)foreach(var b in sied.bauten)if(b!=null&&b.id==w.bau&&b.art==6)schank=b;if(schank==null)return SiedlungsFussweg(von,ziel,haus,out weg);
  bool Innen(Vector2 q)=>Mathf.Abs(q.x-schank.x)<2.05f&&Mathf.Abs(q.y-schank.z)<2.15f;
  bool a=Innen(von),bZiel=Innen(ziel);if(a==bZiel)return SiedlungsFussweg(von,ziel,haus,out weg);var draussen=schank.P+Vector2.up*3.1f;if(!g.Frei(draussen,.34f,Offen,true))return false;
  var innen=schank.P+Vector2.up*1.3f;
  if(a){if(!g.Direkt(von,innen,.34f,Offen)||!g.Direkt(innen,draussen,.34f,Offen)||!SiedlungsFussweg(draussen,ziel,haus,out var teil))return false;weg=new List<Vector2>{innen,draussen};weg.AddRange(teil);return true;}
  if(!g.Direkt(draussen,innen,.34f,Offen)||!g.Direkt(innen,ziel,.34f,Offen)||!SiedlungsFussweg(von,draussen,haus,out var rueck))return false;weg=rueck;weg.Add(draussen);weg.Add(innen);weg.Add(ziel);return true;
 }
 bool WirtWeg(WirtPerson w,Vector2 ziel,int status,out string grund){
  grund="";var haus=SiedlungsHaus(SiedlungId(w.siedlung),w.haus);if(!WirtFussweg(w,w.Ort,ziel,haus,out var pfad)){grund="Der Weg des Wirts ist blockiert.";return false;}
  w.weg=pfad;w.wegIndex=0;w.status=status;w.ruhe=0;w.stillstand=0;geaendert=true;return true;
 }
 public bool SiedlungsWirtEinzugStart(int id,int hausId,out string grund)=>SiedlungsWirtEinzugStartIntern(id,hausId,true,out grund);
 bool SiedlungsWirtEinzugStartIntern(int id,int hausId,bool ansprechen,out string grund){
  grund="";var w=Wirt;var sied=SiedlungId(id);var haus=SiedlungsHaus(sied,hausId);var profil=SiedlungsProfilFinden(id);
  if(w==null||w.haus!=0||w.siedlung!=id||sied==null||haus==null||profil==null||!SiedlungDarf(id,"held","einzug")){grund="Wirt, Haus oder Recht fehlt.";return false;}
  if(k.gefahr>0||p.hp<=0||(ansprechen&&(p.ort-w.Ort).sqrMagnitude>16)||SiedlungsBauGefahr(w.Ort)){grund="Den Wirt sicher persönlich ansprechen.";return false;}
  if(SiedlungsAntragReserviert(id,hausId,WirtPerson.Id)||profil.einzug!=null&&profil.einzug.haus==hausId){grund="Bett ist belegt oder beantragt.";return false;}if(profil.externe!=null)foreach(var x in profil.externe)if(x.haus==hausId||x.akteur==WirtPerson.Id){grund="Bett oder Person ist bereits reserviert.";return false;}
  var bett=Siedlungen.Bett(haus);bool wege=WirtFussweg(w,w.Ort,bett,haus,out var hin)&&WirtFussweg(w,bett,w.Ort,haus,out var rueck);
  var lage=SiedlungsLageErmitteln(id);if(lage==null){grund="Siedlungslage fehlt.";return false;}lage.wege=lage.wege&&wege;lage.erreichbareArbeit+=wege?1:0;lage.arbeitsplaetze++;
  if(!Siedlungsregeln.Einzug(lage,out grund,profil.vorgaben))return false;
  w.arbeitsX=w.x;w.arbeitsZ=w.z;w.haus=hausId;w.status=1;w.weg=hin;w.wegIndex=0;w.ruhe=0;if(profil.externe==null)profil.externe=new List<SiedlungsBewohnerExtern>();profil.externe.Add(new SiedlungsBewohnerExtern{akteur=WirtPerson.Id,arbeit=WirtPerson.ArbeitsId,haus=hausId});SiedlungsAntragErledigt(id,hausId,WirtPerson.Id);geaendert=true;grund="Der Wirt geht zu seinem reservierten Bett. Die Schankstube bleibt bis zu seiner Rückkehr geschlossen.";return true;
 }
 void WirtPersonTick(float dt){
  var w=Wirt;if(w==null||dt<=0||!g.Bruch||w.haus==0||DorfFuehrt(WirtPerson.Id))return;var haus=SiedlungsHaus(SiedlungId(w.siedlung),w.haus);if(haus==null)return;
  float phase=Mathf.Repeat(k.zeit/TalfaunaTal.TagLaenge+.25f,1f);bool nacht=phase>=.65f&&phase<.95f;
  if(w.status==2){w.ruhe=Mathf.Min(300,w.ruhe+dt);if(!nacht&&w.ruhe>=20&&!SiedlungsBauGefahr(w.Ort))WirtWeg(w,w.Arbeitsort,3,out _);return;}
  if(w.status==4){if(nacht&&!SiedlungsBauGefahr(w.Ort))WirtWeg(w,Siedlungen.Bett(haus),1,out _);return;}
  if(w.status!=1&&w.status!=3||SiedlungsBauGefahr(w.Ort))return;var ziel=w.status==1?Siedlungen.Bett(haus):w.Arbeitsort;
  while(w.wegIndex<w.weg.Count&&(w.Ort-w.weg[w.wegIndex]).sqrMagnitude<.04f)w.wegIndex++;
  if(w.wegIndex>=w.weg.Count){w.status=w.status==1?2:4;w.ruhe=0;geaendert=true;return;}
  var vor=w.Ort;var delta=w.weg[w.wegIndex]-vor;var neu=w.gebiet==g.id?DorfSchritt(WirtPerson.Id,vor,delta,1.3f*dt):g.Gehe(vor,delta.normalized*Mathf.Min(delta.magnitude,1.3f*dt),.34f,Offen,true);
  // Ein vorübergehend besetzter Weg bleibt erhalten. Nach dem Wegtreten sofort erneut versuchen.
  if(w.gebiet==g.id&&PlatzVorFuss(vor,neu,.34f,1.8f)){w.stillstand=dt;return;}
  w.x=neu.x;w.z=neu.y;
  if((neu-vor).sqrMagnitude<.000001f){w.stillstand+=dt;if(w.stillstand>=3){if(WirtFussweg(w,vor,ziel,haus,out var route)){w.weg=route;w.wegIndex=0;}w.stillstand=dt;}}else w.stillstand=0;geaendert=true;
 }
}}
