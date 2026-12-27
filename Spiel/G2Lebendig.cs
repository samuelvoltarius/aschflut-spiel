using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Was nur die lebendigen Dorfleute brauchen (O44, O49): Alter, Filzhut, fallender Stab.
internal abstract partial class G2Berufstracht {
 GameObject liegt;float fallZeit,fallAb;Vector3 fallFuss,fallAchse;Quaternion fallStart;Vector3 fallOrt;
 // Vor Schreck öffnet sich die Hand. Der Stab fällt um und bleibt liegen, bis die Angst vorbei ist.
 protected bool Losgelassen=>sk.leben!=null&&sk.leben.Angst>.45f;
 void Altern(GameObject modell){
  foreach(var r in modell.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
   bool haut=r.name=="Gesicht_und_Haende";if(!haut&&r.name!="Brauen_Augenwinkel"||!r.sharedMesh.isReadable)continue;
   var m=Altersform.Altern(r.sharedMesh,FalkMund.Lage,Alter,true,haut?4:0);flaechen.Add(m);r.sharedMesh=m;
  }
 }
 void Stabfall(){
  if(!Losgelassen){if(liegt){Object.Destroy(liegt);liegt=null;}return;}
  if(!liegt){
   liegt=Object.Instantiate(werkzeug.gameObject,werkzeug.position,werkzeug.rotation);liegt.transform.localScale=werkzeug.lossyScale;liegt.SetActive(true);
   var o=liegt.transform;fallAb=t;fallStart=o.rotation;fallOrt=o.position;fallFuss=o.position-o.up*1.16f*o.localScale.y;fallAchse=Vector3.Cross(Vector3.up,(hof.figur.right+hof.figur.forward*.35f).normalized);
  }
  // Umkippender Stab: beschleunigt mit der Neigung, prellt einmal kurz.
  float s=Max(0,t-fallAb),w=Min(86,3+7*(float)System.Math.Cosh(Min(5,3.6f*s))-7);float nach=s-.92f;if(nach>0&&nach<.24f)w-=7*Sin(PI*nach/.24f);
  var q=Quaternion.AngleAxis(w,fallAchse);liegt.transform.SetPositionAndRotation(fallFuss+q*(fallOrt-fallFuss)+Vector3.up*.012f,q*fallStart);
 }
 // Weicher Filz mit eingedrückter Krone, vorn herabgezogen. Das Schweißband liegt am Schädel an.
 protected void Filzhut(){
  const int n=72;var hut=new Netz();
  void Band(float x,float z,float y,float rand,float kniff,int k,bool neu=false){
   hut.Ring(n,k,a=>{
    float s=Sin(a),c=Cos(a);
    float hoehe=(.016f*s*s-.020f*Max(0,c)-.004f*c+.0045f*Sin(a*2+.7f)+.003f*Sin(a*5+2.1f))*rand;
    float druck=kniff*(.016f*Exp(-s*s*9)*(c>0?1:.7f)); // Delle oben, vorn schärfer
    float eng=1-kniff*.12f*Exp(-Pow((Abs(s)-.62f)/.3f,2))*Max(0,c);
    return new Vector3(s*x*eng,y+hoehe-druck,c*z*eng);
   },neu);
  }
  Band(.074f,.090f,-.004f,0,0,1,true);Band(.110f,.131f,-.004f,.06f,0,1);
  Band(.140f,.160f,-.009f,.35f,0,1);Band(.172f,.190f,-.012f,.75f,0,1);Band(.194f,.211f,-.011f,1,0,1);
  Band(.198f,.215f,-.0085f,1,0,3);Band(.198f,.215f,-.0055f,1,0,3);Band(.194f,.211f,-.0035f,1,0,0);
  Band(.172f,.190f,-.0045f,.75f,0,0);Band(.145f,.165f,-.001f,.38f,0,0);Band(.122f,.143f,.004f,.12f,0,0);
  Band(.1135f,.1345f,.012f,.03f,0,0);Band(.1145f,.1355f,.013f,.03f,0,2);Band(.1140f,.1350f,.036f,.02f,.05f,2);Band(.1125f,.1335f,.037f,.02f,.05f,0);
  Band(.110f,.131f,.060f,.01f,.2f,0);Band(.106f,.127f,.082f,0,.45f,0);Band(.100f,.120f,.100f,0,.8f,0);Band(.089f,.108f,.113f,0,1.1f,0);
  Band(.072f,.090f,.120f,0,1.5f,0);Band(.050f,.064f,.121f,0,1.9f,0);Band(.026f,.034f,.119f,0,2.1f,0);
  hut.Abschluss(n,0,new Vector3(0,.119f-.026f,0));
  Hutsitz.Anpassen(hut.v,1.750f,.022f,.114f,.135f,.028f,Jorin,Bram);
  var o=Teil("Filzhut",sk.kopf,hut,Stoff("Filz",0x4A3F36),Stoff("Filz innen",0x33291F),Stoff("Hutband",0x2B1D14),Stoff("Hutkante",0x3A3029));
  var q=Quaternion.Inverse(sk.achsen[sk.kopf]);o.SetLocalPositionAndRotation(q*(new Vector3(0,1.750f,.022f)-Daten.V(sk.mass.rest,sk.kopf*3)),q*(Hutsitz.Alt?Quaternion.Euler(5,0,2.5f):Quaternion.identity));
 }
}
}
