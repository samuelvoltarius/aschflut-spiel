using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // Prüft Materialwerte, Laub (trocken/nass), Wind, Rangfolge Laub vor Holz,
 // Baumsturz auf ein Pilgerhaus, Regenlöschung und Wettertrocknung ohne Szene.
 IEnumerator Brandstoffprobe(){
  var wl=Brandwert.Fuer(Brandart.Laub);var wh=Brandwert.Fuer(Brandart.Holz);
  var wd=Brandwert.Fuer(Brandart.Dach);var wm=Brandwert.Fuer(Brandart.Mauer);
  Check(wl.Zuendung<wh.Zuendung&&wh.Zuendung<wd.Zuendung&&wd.Zuendung<wm.Zuendung,"Zündwerte je Material");
  Check(wl.Ausbreitung>wh.Ausbreitung&&wh.Ausbreitung>wm.Ausbreitung,"Ausbreitung je Material");
  Check(wm.Bruch<wl.Bruch&&wl.Bruch<wh.Bruch&&wh.Bruch>wd.Bruch,"Bruchwerte je Material");
  Check(wh.Tempo<wl.Tempo&&wm.Tempo<wd.Tempo,"Abbrandtempo je Material");
  yield return null;

  // Trockenes Laub fängt Feuer, nasses Laub nicht bei gleicher Hitze.
  var brenn=new Brandstoff();
  brenn.SetzeWetter(0f,0f,.1f);
  var trocken=brenn.Pflanze(Brandart.Laub,new Vector2(0,0),.05f);
  var nass=brenn.Pflanze(Brandart.Laub,new Vector2(5,0),.8f);
  Check(brenn.Zuende(new Vector2(0,0),1f,1.2f)==1&&trocken.Brennt,"Trockenes Laub zündet");
  Check(brenn.Zuende(new Vector2(5,0),1f,1.2f)==0&&!nass.Brennt,"Nasses Laub zündet nicht bei gleicher Hitze");
  Check(Brandstoff.Zuendschwelle(nass)>Brandstoff.Zuendschwelle(trocken)*2f,"Nässe erhöht Zündschwelle");
  yield return null;

  // Nasses Laub trocknet im Trockenen und zündet danach.
  var trocknung=new Brandstoff();
  trocknung.SetzeWetter(0f,0f,.05f);
  var blatt=trocknung.Pflanze(Brandart.Laub,new Vector2(0,0),.85f);
  for(int i=0;i<160;i++)trocknung.Tick(.1f);
  Check(blatt.Feuchte<.2f&&!blatt.Brennt,"Nasses Laub trocknet im Trockenen");
  Check(trocknung.Zuende(blatt.Ort,1f,1.2f)==1&&blatt.Brennt,"Getrocknetes Laub zündet");

  // Regen löscht brennendes Laub.
  var regen=new Brandstoff();
  regen.SetzeWetter(1f,0f,.1f);
  var glut=regen.Pflanze(Brandart.Laub,new Vector2(0,0),.05f);
  regen.Zuende(glut.Ort,.5f,1.2f);Check(glut.Brennt,"Brand für Regenprobe");
  regen.SetzeWetter(1f,1f,.95f);
  for(int i=0;i<120&&glut.Brennt;i++)regen.Tick(.05f);
  Check(!glut.Brennt&&glut.Brand==0f,"Regen löscht Laub");
  yield return null;

  // Feuer breitet sich auf benachbartes Laub aus; nass deutlich später.
  int ZeitBisBrand(float feuchte){
   var s=new Brandstoff();
   s.SetzeWetter(0f,0f,.05f);
   var quelle=s.Pflanze(Brandart.Laub,new Vector2(0,0),.1f);
   var ziel=s.Pflanze(Brandart.Laub,new Vector2(1.6f,0),feuchte);
   s.Zuende(quelle.Ort,.4f,1.2f);
   for(int i=1;i<=600;i++){
    s.Tick(.05f);
    if(ziel.Brennt)return i;
   }
   return -1;
  }
  int trockenTakt=ZeitBisBrand(.05f),nassTakt=ZeitBisBrand(.85f);
  Check(trockenTakt>0&&trockenTakt<40,"Feuer breitet sich auf trockenes Laub aus");
  Check(nassTakt<0||nassTakt>trockenTakt*2,"Nasses Laub breitet sich deutlich langsamer aus");
  Log($"Brandstoff · Laub trocken {trockenTakt} Takte, nass {nassTakt} Takte");

  // Windrichtung: mit Rückenwind zündet das Ziel in Windrichtung zuerst.
  var wind=new Brandstoff();
  wind.SetzeWetter(3f,0f,.1f,0f,new Vector2(1,0));
  var qwind=wind.Pflanze(Brandart.Laub,new Vector2(0,0),.1f);
  var lee=wind.Pflanze(Brandart.Laub,new Vector2(1.6f,0),.1f);
  var luv=wind.Pflanze(Brandart.Laub,new Vector2(-1.6f,0),.1f);
  wind.Zuende(qwind.Ort,.4f,1.2f);
  int leeTakt=-1,luvTakt=-1;
  for(int i=1;i<=140&&(leeTakt<0||luvTakt<0);i++){
   wind.Tick(.05f);
   if(leeTakt<0&&lee.Brennt)leeTakt=i;
   if(luvTakt<0&&luv.Brennt)luvTakt=i;
  }
  Check(leeTakt>0&&(luvTakt<0||leeTakt<luvTakt),"Wind treibt Feuer nach Lee");
  Log($"Brandstoff · Wind Lee {leeTakt} Takte, Luv {luvTakt} Takte");
  yield return null;

  // Rangfolge: trockenes Laub zündet vor Holz gleicher Entfernung.
  var prio=new Brandstoff();
  prio.SetzeWetter(0f,0f,.1f);
  var pq=prio.Pflanze(Brandart.Laub,new Vector2(0,0),.1f);
  var plaub=prio.Pflanze(Brandart.Laub,new Vector2(1.2f,0),.1f);
  var pholz=prio.Pflanze(Brandart.Holz,new Vector2(-1.2f,0),.1f);
  prio.Zuende(pq.Ort,.4f,1.2f);
  for(int i=0;i<24;i++)prio.Tick(.05f);
  Check(plaub.Brennt&&!pholz.Brennt,"Laub hat Vorrang vor Holz");
  yield return null;

  // Brennender Baum fällt mit Wind auf ein Pilgerhaus und beschädigt es.
  Vector2 hausOrt=Fahrt.HausOrt[0];
  Vector2 baumOrt=hausOrt+Fahrt.HausVorn(0)*6f;
  Vector2 zuHaus=(hausOrt-baumOrt).normalized;
  int schaden=0;float kraft=0f;
  var baumbrand=new Brandstoff();
  baumbrand.HausSchaden=(a,b,k)=>{schaden++;kraft=k;};
  baumbrand.SetzeWetter(3f,0f,.12f,0f,zuHaus);
  var baum=baumbrand.PflanzeBaum(baumOrt,.1f,6.5f);
  Check(baumbrand.Zuende(baumOrt,.4f,6f)>=1&&baum.Brennt,"Baum zündet");
  for(int i=0;i<400&&!baum.Gefallen;i++)baumbrand.Tick(.05f);
  Check(baum.Gefallen&&baumbrand.BaeumeGefallen==1,"Brennender Baum fällt");
  Check(schaden>0&&kraft>1f&&baumbrand.HausGetroffen>0,"Fallender Baum beschädigt das Haus");
  Log($"Brandstoff · Baumsturz Schaden {schaden} · Kraft {kraft:F2} · HausGetroffen {baumbrand.HausGetroffen}");

  // Ferner Baum fällt, trifft aber kein Haus.
  int weitSchaden=0;
  var weit=new Brandstoff();
  weit.HausSchaden=(a,b,k)=>weitSchaden++;
  weit.SetzeWetter(1f,0f,.1f);
  var allein=weit.PflanzeBaum(new Vector2(120,120),.1f,4f);
  weit.Zuende(allein.Ort,.4f,6f);
  for(int i=0;i<300&&!allein.Gefallen;i++)weit.Tick(.05f);
  Check(allein.Gefallen&&weitSchaden==0&&weit.HausGetroffen==0,"Ferner Baum trifft kein Haus");

  // Hausbrand: Dach erreicht Vollbrand und meldet Schaden über den Rückruf.
  int hausSchaden=0;
  var hausbrand=new Brandstoff();
  hausbrand.HausSchaden=(a,b,k)=>hausSchaden++;
  hausbrand.SetzeWetter(1f,0f,.1f);
  var dach=hausbrand.Pflanze(Brandart.Dach,hausOrt,.05f,0);
  hausbrand.Zuende(dach.Ort,.5f,4f);
  Check(dach.Brennt,"Dach zündet");
  for(int i=0;i<240&&hausSchaden==0;i++)hausbrand.Tick(.05f);
  Check(hausSchaden>0&&hausbrand.HausGetroffen>0,"Brennendes Dach beschädigt das Haus");

  // Wetterwechsel: kurze Pause und dt=0 verändern nichts.
  var ruhig=new Brandstoff();
  ruhig.SetzeWetter(0f,0f,.3f);
  var rk=ruhig.Pflanze(Brandart.Laub,new Vector2(0,0),.3f);
  float f0=rk.Feuchte,h0=rk.Hitze,b0=rk.Brand;
  ruhig.Tick(0f);
  Check(rk.Feuchte==f0&&rk.Hitze==h0&&rk.Brand==b0,"Tick 0 verändert nichts");

  Log("Brandstoffprobe OK");
  Application.Quit(0);
 }
}
}
