using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // Verbindet die Wegsuche des Gespanns mit dem, was wirklich gezeichnet wird: Netze der Welt,
 // Findlinge, Stämme und Totholz, Arbeitsgeräte der Werkstätten und Pfosten der Wegtafeln.
 readonly Collider[] karrenTreffer=new Collider[16];
 void KarrenraumAufbauen(Fahrt f){
  if(!f.g.Bruch)return;
  var staemme=new System.Collections.Generic.List<Vector3>();hain?.Stammkreise(staemme);f.g.InselStaemme(staemme);festStand=0;festZeit=0;f.KarrenScheibenLeeren();hain?.KarrenScheiben(f.KarrenScheibeDazu);
  // Kleinteile am Hof ohne Physikkörper, Orte am gezeichneten Netz gemessen: zwei Säcke, ein Pfosten, die Jägertasche.
  // Für den Wagen zählt der Umriss, für Menschen zusätzlich deren Breite.
  void Kleinteil(Vector2 q,float r){f.KarrenScheibeDazu(q,r,false);f.KarrenScheibeDazu(q,r+.30f,true,true);}
  Kleinteil(new Vector2(3.45f,50.7f),.28f);Kleinteil(new Vector2(2.5f,56.1f),.28f);Kleinteil(new Vector2(3.6f,48f),.12f);
  if(f.g.shrines!=null&&f.g.shrines.Length>5)Kleinteil(f.g.shrines[5].P,.40f);
  if(f.Wirtschaft!=null){
   f.KarrenScheibeDazu(f.Wirtschaft.Platz(1),.90f,false,true);
   var ofen=f.Wirtschaft.Platz(2);foreach(float x in new[]{-.45f,0,.45f}){f.KarrenScheibeDazu(ofen+new Vector2(x,.05f),.60f,false,true);f.KarrenScheibeDazu(ofen+new Vector2(x,.88f),.24f,false);}
   // Umriss des Ofens mit Schulterbreite, nur für Menschen: 24 cm um die Kante. Mehr versperrt den Durchgang vor dem Ofen, dort begegnen sich Köhler, Bauer und Bäcker.
   for(int i=0;i<9;i++)for(int k=0;k<7;k++)if(i==0||i==8||k==0||k==6)f.KarrenScheibeDazu(ofen+new Vector2(-.725f+.18125f*i,-.5f+.1667f*k),.305f,false,true,true);
   var feld=f.Wirtschaft.Platz(0);foreach(float x in new[]{-.7f,0,.7f})f.KarrenScheibeDazu(feld+new Vector2(x,0),.78f,false);f.KetteHindernisse();f.SchneiderHindernis();
  }
  f.PersonSicht=id=>schmiedewacht==null?null:id==Fahrt.VesperPerson?schmiedewacht.RatWelt:id==SchmiedPerson.Id&&schmiedewacht.SchmiedAktiv&&schmiedewacht.SchmiedSichtbar&&f.SchmiedBildStimmt(schmiedewacht.SchmiedWelt)?schmiedewacht.SchmiedWelt:(Vector2?)null;
  f.KarrenPfosten=dazu=>wegtafeln?.Pfosten(dazu);
  f.FussKoerper=q=>{
   if(weltstream!=null&&!weltstream.Geladen(q))return null; // nicht geladen heißt unbekannt, nicht versperrt
   int n=Physics.OverlapBoxNonAlloc(f.g.Szene(q)+Vector3.up*.75f,new Vector3(.15f,.45f,.15f),karrenTreffer,Quaternion.identity,1<<27,QueryTriggerInteraction.Ignore);
   for(int i=0;i<n;i++)if(karrenTreffer[i].name!="Pfosten")return true;return false;
  };
  f.KarrenKachel32=WeltStream.WagenKachel;f.KarrenKachelTeil=(q,ganz)=>weltstream?.WagenKachelTeil(q,ganz);
  f.KarrenKoerper=(q,halb)=>{
   if(weltstream!=null&&!weltstream.Geladen(q)){if(weltstream.SichereWagenKachel(q))Physics.SyncTransforms();if(!weltstream.Geladen(q))return true;}
   int n=Physics.OverlapBoxNonAlloc(f.g.Szene(q)+Vector3.up*.82f,new Vector3(halb,.60f,halb),karrenTreffer,Quaternion.identity,1<<27,QueryTriggerInteraction.Ignore);
   for(int i=0;i<n;i++)if(karrenTreffer[i].name!="Pfosten")return true;return false;
  };
 }
}
public sealed partial class Hain {
 public void KarrenScheiben(System.Action<Vector2,float,bool,bool> dazu){
  if(felder==null)return;
  foreach(var feld in felder)foreach(var b in feld.gruppe){
   if(b.gefaellt||b.frei)continue;int typ=b.art.typ;var p=new Vector2(b.p.x,-b.p.z);
   if(typ==0||typ==1||typ==6)dazu(p,Mathf.Clamp(b.art.r,.12f,.6f)*b.faktor,false,false);
   else if(typ==5||typ==7){
    // Findlinge und Totholz sind länglich: eine Reihe Scheiben entlang der langen Seite des Netzes.
    // Steine unter vier Zentimetern sperren nicht, werden aber wie Bewuchs nach Möglichkeit umfahren.
    if(b.art.hoch*b.faktor<=.02f||b.art.zeichen[0].Length==0)continue;var box=b.art.zeichen[0][0].mesh.bounds;foreach(var g in b.art.zeichen[0])box.Encapsulate(g.mesh.bounds);
    bool niedrig=b.art.hoch*b.faktor<=.04f;float rand=typ==5?.065f:.445f,x=Mathf.Max(.1f,box.extents.x-rand),z=Mathf.Max(.1f,box.extents.z-rand);bool quer=x>z;float lang=quer?x:z,kurz=(quer?z:x)*b.faktor+(typ==5?.13f:.09f);
    float weit=Mathf.Max(0,lang*b.faktor-kurz);int n=Mathf.CeilToInt(weit/Mathf.Max(.1f,kurz*.6f));
    for(int i=-n;i<=n;i++){var q=b.m.MultiplyPoint3x4(new Vector3(box.center.x,0,box.center.z)+(quer?Vector3.right:Vector3.forward)*(n==0?0:weit/b.faktor*i/n));dazu(new Vector2(q.x,-q.z),kurz,niedrig,b.art.hoch*b.faktor>.25f);}
   }
   else if(b.art.hoch*b.faktor>.35f)dazu(p,b.art.breite*b.faktor*.7f,true,false);
  }
 }
 public string KarrenArten(){var t="";foreach(var a in arten)t+="typ "+a.typ+" r "+a.r.ToString("F2")+" breit "+a.breite.ToString("F2")+" hoch "+a.hoch.ToString("F2")+" | ";return t;}
}
}
