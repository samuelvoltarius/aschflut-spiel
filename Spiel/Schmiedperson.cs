using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// This is the existing Schmiedewacht performer, not an additional NPC.
[Serializable] public sealed class SchmiedPerson {
 public const string Id="glockenbruch.schmied",Beruf="schmied",ArbeitsId="wirtschaft.schmied";
 public float x,z,arbeitsX,arbeitsZ,arbeitszeit,ruhe,stillstand;public int siedlung,haus,status,wegIndex;
 // 0 employed but homeless, 1 walking home, 2 resting, 3 walking to work, 4 working
 public List<Vector2> weg;
 public Vector2 Ort=>new Vector2(x,z);public Vector2 Arbeitsort=>new Vector2(arbeitsX,arbeitsZ);
}
public partial class Fahrt {
 public SchmiedPerson Schmied=>s.schmiedperson;
 public void SchmiedArbeitsortFestlegen(Vector2 arbeitsort){
  if(!g.Bruch)return;if(s.schmiedperson==null){s.schmiedperson=new SchmiedPerson{x=arbeitsort.x,z=arbeitsort.y,arbeitsX=arbeitsort.x,arbeitsZ=arbeitsort.y};geaendert=true;}
 }
 public void SchmiedArbeitsstand(Vector2 ort,float arbeitszeit){var m=Schmied;if(m==null||m.status!=0&&m.status!=4||DorfFuehrt(SchmiedPerson.Id))return;m.x=ort.x;m.z=ort.y;m.arbeitszeit=arbeitszeit;geaendert=true;}
 bool SchmiedWeg(SchmiedPerson m,Vector2 ziel,int status,out string grund){
  grund="";var haus=SiedlungsHaus(SiedlungId(m.siedlung),m.haus);if(!SiedlungsFussweg(m.Ort,ziel,haus,out var pfad)){grund="Der Weg des Schmieds ist blockiert.";return false;}
  m.weg=pfad;m.wegIndex=0;m.status=status;m.ruhe=0;m.stillstand=0;geaendert=true;return true;
 }
 public bool SiedlungsSchmiedEinzugStart(int id,int hausId,out string grund)=>SiedlungsSchmiedEinzugStartIntern(id,hausId,true,out grund);
 bool SiedlungsSchmiedEinzugStartIntern(int id,int hausId,bool ansprechen,out string grund){
  grund="";var m=Schmied;var sied=SiedlungId(id);var haus=SiedlungsHaus(sied,hausId);var profil=SiedlungsProfilFinden(id);
  if(m==null||m.haus!=0||DorfFuehrt(SchmiedPerson.Id)||sied==null||haus==null||profil==null||!SiedlungDarf(id,"held","einzug")){grund="Schmied, Haus oder Recht fehlt.";return false;}
  if(k.gefahr>0||p.hp<=0||(ansprechen&&(p.ort-m.Ort).sqrMagnitude>16)||SiedlungsBauGefahr(m.Ort)){grund="Den Schmied sicher persönlich ansprechen.";return false;}
  if(SiedlungsAntragReserviert(id,hausId,SchmiedPerson.Id)||profil.einzug!=null&&profil.einzug.haus==hausId){grund="Bett ist belegt oder beantragt.";return false;}if(profil.externe!=null)foreach(var x in profil.externe)if(x.haus==hausId||x.akteur==SchmiedPerson.Id){grund="Bett oder Person ist bereits reserviert.";return false;}
  var bett=Siedlungen.Bett(haus);bool wege=SiedlungsFussweg(m.Ort,bett,haus,out var hin)&&SiedlungsFussweg(bett,m.Arbeitsort,haus,out var rueck);
  var lage=SiedlungsLageErmitteln(id);if(lage==null){grund="Siedlungslage fehlt.";return false;}lage.wege=lage.wege&&wege;lage.erreichbareArbeit+=wege?1:0;lage.arbeitsplaetze++;
  if(!Siedlungsregeln.Einzug(lage,out grund,profil.vorgaben))return false;
  m.haus=hausId;m.siedlung=id;m.status=1;m.weg=hin;m.wegIndex=0;m.ruhe=0;if(profil.externe==null)profil.externe=new List<SiedlungsBewohnerExtern>();profil.externe.Add(new SiedlungsBewohnerExtern{akteur=SchmiedPerson.Id,arbeit=SchmiedPerson.ArbeitsId,haus=hausId});SiedlungsAntragErledigt(id,hausId,SchmiedPerson.Id);geaendert=true;grund="Der Schmied geht zu seinem reservierten Bett.";return true;
 }
 void SchmiedPersonTick(float dt){
  var m=Schmied;if(m==null||dt<=0||!g.Bruch||m.haus==0||DorfFuehrt(SchmiedPerson.Id))return;var sied=SiedlungId(m.siedlung);var haus=SiedlungsHaus(sied,m.haus);if(haus==null)return;
  float phase=Mathf.Repeat(k.zeit/TalfaunaTal.TagLaenge+.25f,1f);bool nacht=phase>=.65f&&phase<.95f;
  if(m.status==2){m.ruhe=Mathf.Min(300,m.ruhe+dt);if(!nacht&&m.ruhe>=20&&!SiedlungsBauGefahr(m.Ort))SchmiedWeg(m,m.Arbeitsort,3,out _);return;}
  if(m.status==4){if(nacht&&!SiedlungsBauGefahr(m.Ort))SchmiedWeg(m,Siedlungen.Bett(haus),1,out _);return;}
  if(m.status!=1&&m.status!=3||SiedlungsBauGefahr(m.Ort))return;
  var ziel=m.status==1?Siedlungen.Bett(haus):m.Arbeitsort;while(m.wegIndex<m.weg.Count&&(m.Ort-m.weg[m.wegIndex]).sqrMagnitude<.04f)m.wegIndex++;
  if(m.wegIndex>=m.weg.Count){m.status=m.status==1?2:4;m.ruhe=0;if(m.status==4)m.arbeitszeit=0;geaendert=true;return;}
  var vor=m.Ort;var delta=m.weg[m.wegIndex]-vor;var neu=DorfSchritt(SchmiedPerson.Id,vor,delta,1.3f*dt);m.x=neu.x;m.z=neu.y;
  if((neu-vor).sqrMagnitude<.000001f){m.stillstand+=dt;if(m.stillstand>=3){if(SiedlungsFussweg(vor,ziel,haus,out var route)){m.weg=route;m.wegIndex=0;}m.stillstand=0;}}else m.stillstand=0;geaendert=true;
 }
}
}
