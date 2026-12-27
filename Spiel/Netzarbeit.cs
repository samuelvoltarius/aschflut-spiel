using UnityEngine;
namespace Aschflut {
// Z82: Netz auswerfen, warten und einholen. Reine Anzeige, abgeleitet aus Bootszeit und Netzzustand;
// Fang, Dauer und Buchung bleiben in Fischerboot und Fischdienst. Alle Punkte im Bootsraum (Bug -Z, Steuerbord +X).
public sealed partial class FischerbootDarstellung {
 internal const float Wurfdauer=2.8f,Holdauer=2.8f;
 // 1 = beide Hände am Netz, 0 = an den Riemen
 internal float Netzanteil{get;private set;}
 internal bool HoltEin=>holBeginn>=0;
 static readonly Vector3 Buendel=new Vector3(.355f,.1425f,-.85f),Bord=new Vector3(.655f,.352f,-.58f);
 float netzUhr=-1,holBeginn=-1,netzDraussen,netzZug,netzRuhe;bool netzVorher;
 readonly Transform[] leine=new Transform[2];
 void NetzTakt(){
  bool im=boot.NetzImWasser;float t=boot.Zeit;
  if(netzUhr<0||t<netzUhr||t-netzUhr>1f){holBeginn=-1;Netzanteil=im?1:0;}
  else{
   if(netzVorher&&!im&&boot.AktiverAkteur>=0)holBeginn=t;
   // Wer sofort losrudert, legt das Netz weg.
   if(holBeginn>=0&&(t-holBeginn>=Holdauer||boot.Geschwindigkeit>.12f))holBeginn=-1;
   Netzanteil=Mathf.MoveTowards(Netzanteil,im||holBeginn>=0?1:0,(t-netzUhr)/.45f);
  }
  float wurf=im?Mathf.Clamp01((t-boot.Zustand.netz.ausgebrachtZeit)/Wurfdauer):0,holen=holBeginn>=0?Mathf.Clamp01((t-holBeginn)/Holdauer):0;
  netzDraussen=im?Mathf.SmoothStep(0,1,wurf):holBeginn>=0?1-Mathf.SmoothStep(0,1,holen):0;
  // Drei Züge Hand über Hand, beim Einholen gegenläufig.
  float runde=im?wurf*3:-holen*3;netzZug=.5f-.5f*Mathf.Cos(2*Mathf.PI*runde);
  netzRuhe=im?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.9f,1.12f,(t-boot.Zustand.netz.ausgebrachtZeit)/Wurfdauer)):0;
  netzUhr=t;netzVorher=im;
 }
 // i = 0 linke, 1 rechte Hand
 internal Vector3 NetzHand(int i){
  Vector3 arbeit,ruhe;
  if(i==1){arbeit=Vector3.Lerp(Buendel+new Vector3(-.02f,.12f,.08f),Bord,netzZug);ruhe=Bord;}
  else{arbeit=Vector3.Lerp(new Vector3(.24f,.27f,-.60f),new Vector3(.50f,.365f,-.50f),1-netzZug);ruhe=new Vector3(-.165f,.375f,-.46f);}
  arbeit.y+=.05f*Mathf.Sin(Mathf.PI*netzZug);
  return wurzel.transform.TransformPoint(Vector3.Lerp(arbeit,ruhe,netzRuhe));
 }
 // Oberkörper zur Netzseite: Drehung und Neigung in Grad
 internal float Netzdrehung=>Netzanteil*Mathf.Lerp(26,9,netzRuhe);
 internal float Netzneigung=>Netzanteil*Mathf.Lerp(9+5*netzZug,2,netzRuhe);
 void NetzZeigen(float stand){
  bool im=boot.NetzImWasser||holBeginn>=0;
  if(gerolltesNetz){
   bool da=netzDraussen<.96f;if(gerolltesNetz.activeSelf!=da)gerolltesNetz.SetActive(da);
   float m=Mathf.Lerp(1,.42f,netzDraussen);gerolltesNetz.transform.localPosition=Buendel;gerolltesNetz.transform.localRotation=Quaternion.Euler(0,90,0);gerolltesNetz.transform.localScale=new Vector3(Mathf.Lerp(1,.7f,netzDraussen),m,m);
  }
  if(netzWelt){
   var ng=boot.GewaesserJetzt;bool da=im&&netzDraussen>.03f&&!ng.land;if(netzWelt.activeSelf!=da)netzWelt.SetActive(da);
   if(da){
    // Neben dem Rumpf, nicht darunter: das Netz hängt längs an der Steuerbordseite.
    var p=wurzel.transform.TransformPoint(new Vector3(1.16f+.10f*netzDraussen,0,-.45f));p.y=stand+.01f+Mathf.Sin(boot.Zeit*1.7f)*.012f;
    netzWelt.transform.SetPositionAndRotation(p,Quaternion.Euler(0,-boot.Kurs*Mathf.Rad2Deg+90,0));
    netzWelt.transform.localScale=new Vector3(Mathf.Max(.06f,netzDraussen),Mathf.Lerp(.35f,1,netzDraussen),1);
   }
  }
  bool faden=im&&netzDraussen>.03f;
  if(faden&&!leine[0])for(int i=0;i<2;i++)leine[i]=Teil("Netzleine "+(i+1),PrimitiveType.Cylinder,wurzel.transform,Vector3.zero,Vector3.one*.01f,korbStoff).transform;
  for(int i=0;i<2;i++)if(leine[i]&&leine[i].gameObject.activeSelf!=faden)leine[i].gameObject.SetActive(faden);
  if(faden){
   var kante=wurzel.transform.TransformPoint(new Vector3(.70f,.318f,-.54f));
   Spannen(leine[0],NetzHand(1),kante);Spannen(leine[1],kante,netzWelt.transform.TransformPoint(new Vector3(0,.012f,0)));
  }
 }
 // Z82.4: Derselbe Korb steht im Boot, hängt in der Hand oder steht am Ufer. Punkt = Mitte des Bügels.
 internal const float Buegel=.318f;
 internal Vector3 KorbBuegel=>wurzel.transform.TransformPoint((korbWeg?korbHeim:korb.transform.localPosition)+Vector3.up*Buegel);
 Vector3 korbHeim;bool korbWeg;
 internal void KorbTragen(Vector3 buegel,Quaternion q,bool voll){
  if(!korb)return;if(!korbWeg){korbHeim=korb.transform.localPosition;korbWeg=true;}
  korb.transform.SetPositionAndRotation(buegel-q*Vector3.up*Buegel,q);
  if(korbFuellung&&korbFuellung.activeSelf!=voll)korbFuellung.SetActive(voll);
  if(voll)korbFuellung.transform.localPosition=Vector3.up*.140f;
 }
 internal void KorbInsBoot(){if(!korbWeg||!korb)return;korb.transform.localPosition=korbHeim;korb.transform.localRotation=Quaternion.identity;korbWeg=false;}
 static void Spannen(Transform t,Vector3 a,Vector3 b){
  var d=b-a;float l=d.magnitude;if(l<.001f)return;
  t.SetPositionAndRotation((a+b)*.5f,Quaternion.FromToRotation(Vector3.up,d/l));t.localScale=new Vector3(.011f,l*.5f,.011f);
 }
}
}
