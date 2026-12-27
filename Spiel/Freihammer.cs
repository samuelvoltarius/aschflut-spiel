using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // O162: Schmieden mit der freien Bewegung „hammering“ (tools/menschen/uebertragen.py, haemmern): Hammer rechts, Stange in der linken Faust,
 // Amboss aus dem Schmiedehaus. Ein Schlag je Durchlauf, Ton und Funken fallen auf das Bild, in dem die Bahn das Werkstück berührt.
 sealed class Freihammer:IDisposable {
  public const string Clip="frei_hammering";const float Kopf=.27f,Bahn=.055f,Platte=.886f,Dicke=.028f,Treffer=15f/48;
  static readonly Vector3 Schlag=new Vector3(.02f,.92f,.60f),Stange=new Vector3(.42f,-.035f,.90f).normalized; // wie in uebertragen.py
  readonly Skelett r;readonly Gestalt g;readonly Action<string,Vector3,Transform> teil;readonly Action<Vector3> schlagt;
  readonly GameObject hammer,amboss,stab;readonly Vector3[] op=new Vector3[2];readonly Quaternion[] oq=new Quaternion[2];
  readonly float dauer;readonly float jorin,bram;bool fest;float uhr,hub;
  public int Schlaege;public bool Trifft;public float Spalt=9,Kopfabstand=9,Griff;public Vector3 Ort;
  public Freihammer(Skelett r,Gestalt g,float jorin,float bram,Vector3 boden,Func<string,Holzbau,GameObject> ding,Material eisen,Action<Vector3> schlagt){
   this.r=r;this.g=g;this.jorin=jorin;this.bram=bram;this.schlagt=schlagt;dauer=r.mass.nachName[Clip].duration;r.freiGanz=Clip;
   var h=new Holzbau(5);h.Rundholz(new Vector3(0,-.07f,0),new Vector3(0,.29f,0),.0125f,.014f);h.Bohle(new Vector3(0,Kopf,-Bahn),new Vector3(0,Kopf,Bahn),.042f,.042f,Vector3.up,3,3);hammer=ding("Hammer",h);hammer.transform.SetParent(g.kopf.hof.figur,false);
   var w=new Holzbau(6);w.Bohle(new Vector3(0,0,-.44f),new Vector3(0,0,.02f),Dicke,Dicke,Vector3.up,3,3);w.Bohle(new Vector3(0,0,.02f),new Vector3(0,0,.12f),Dicke,Dicke,Vector3.up,2,2);stab=ding("Werkstück",w);
   var glut=Werkstattnetze.Stoff("Glut",new Color(1.6f,.42f,.06f),3);stab.GetComponent<MeshRenderer>().sharedMaterials=new[]{eisen,eisen,glut,eisen,eisen};
   amboss=Daten.Gruppe("Amboss",null);amboss.layer=28;var netze=new[]{new NetzHausNetz(.5f,true),new NetzHausNetz(1.7f),new NetzHausNetz(1.7f),new NetzHausNetz(2.07f)};SchmiedeAmboss(netze[0],netze[1],netze[2],netze[3],0);
   var stoffe=new[]{Werkstattnetze.Stoff("Ambossstock",new Color(.34f,.23f,.13f),0),Werkstattnetze.Stoff("Ambosseisen",new Color(.13f,.13f,.14f),3),Werkstattnetze.Stoff("Ambossbahn",new Color(.36f,.37f,.39f),3),Werkstattnetze.Stoff("Zunder",new Color(.07f,.06f,.05f),3)};
   for(int i=0;i<4;i++){if(netze[i].Leer)continue;var o=Daten.Gruppe("Amboss "+i,amboss.transform);o.layer=28;o.AddComponent<MeshFilter>().sharedMesh=netze[i].Fertig("Amboss "+i);o.AddComponent<MeshRenderer>().sharedMaterial=stoffe[i];o.transform.localPosition=new Vector3(-1.18f,0,-.55f);}
   uhr=0;boden_=boden;r.freiNach=Nach;
  }
  readonly Vector3 boden_;
  // Vor Spiele(): Zeit weiterführen. Überschreitet sie den Treffer, zeigt dieses Bild genau den Treffer.
  public void Zeit(float dt){float vor=Repeat(uhr,dauer)/dauer;uhr+=dt;float nach=Repeat(uhr,dauer)/dauer;Trifft=dt>0&&vor<Treffer&&nach>=Treffer;r.freiZeit=Trifft?Floor(uhr/dauer)*dauer+Treffer*dauer:uhr;}
  void Faust(int i,out Vector3 mitte,out Quaternion lage){
   string e=i==0?"_r":"_l";var nr=r.mass.nr;int H=nr["hand"+e];var a=(r.stelle[nr["index_01"+e]]-r.stelle[nr["pinky_01"+e]]).normalized;var l=Vector3.ProjectOnPlane(r.stelle[nr["middle_01"+e]]-r.stelle[H],a).normalized;
   mitte=(r.stelle[nr["middle_01"+e]]+r.stelle[nr["middle_02"+e]]+r.stelle[nr["middle_03"+e]]+r.stelle[nr["thumb_02"+e]])*.25f;lage=Quaternion.LookRotation(l,a);
  }
  void Nach(){
   r.FreiSetzen(Clip,r.freiZeit);var nr=r.mass.nr;var h=Vector3.up*r.hoehe;
   if(!fest)for(int i=0;i<2;i++){int H=nr[i==0?"hand_r":"hand_l"];Faust(i,out var m,out var q);var inv=Quaternion.Inverse(r.drehung[H]);op[i]=inv*(m-r.stelle[H]);oq[i]=inv*q;}
   var ziel=r.pivot.TransformPoint(Schlag+h);float soll=boden_.y+Platte+Dicke;hub=(soll-ziel.y)/r.pivot.lossyScale.y;ziel.y=soll;
   if(!fest){amboss.transform.SetPositionAndRotation(new Vector3(ziel.x,boden_.y,ziel.z),Quaternion.Euler(0,r.pivot.eulerAngles.y,0));fest=true;}
   Ort=ziel;
   // Die Schlaghöhe gilt für das Grundmaß; je Person rücken beide Hände um den Unterschied zum Amboss nach.
   Griff=0;for(int i=0;i<2;i++){string e=i==0?"_r":"_l";int H=nr["hand"+e];var q=r.drehung[H];var p=r.stelle[H]+Vector3.up*hub;r.Kette(nr["upperarm"+e],nr["lowerarm"+e],H,p,r.stelle[nr["lowerarm"+e]],1);r.DreheUm(H,q*Quaternion.Inverse(r.drehung[H]));Griff=Max(Griff,(r.stelle[H]-p).magnitude);}
   int R=nr["hand_r"];hammer.transform.localPosition=r.stelle[R]+r.drehung[R]*op[0]+h;hammer.transform.localRotation=r.drehung[R]*oq[0];
   // Die Stange liegt still: vom Schlagort zurück durch die linke Faust.
   var dir=r.pivot.TransformDirection(Stange).normalized;stab.transform.SetPositionAndRotation(ziel-Vector3.up*Dicke*.5f,Quaternion.LookRotation(dir,Vector3.up));
   Messen();if(Trifft){Schlaege++;schlagt?.Invoke(ziel);}
  }
  void Messen(){
   var t=hammer.transform;float tief=9;for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)tief=Min(tief,t.TransformPoint(new Vector3(x*.021f,Kopf+y*.021f,Bahn)).y);
   if(Trifft)Spalt=tief-Ort.y;
   // Abstand Hammerkopf zu Haut und Haar über die gemessene Kopfhülle.
   var rest=Daten.V(r.mass.rest,3*r.kopf);var m=Muetzenform.Kopfmitte+new Vector3(0,1.749f,.043f);float nah=9;
   for(int i=0;i<36;i++)for(int k=-4;k<=8;k++){float th=i*PI/18,ph=k*PI/17;float l=Muetzenform.Huelle(3,th,ph)*(1-(jorin+bram)*.01f)+Muetzenform.Huelle(4,th,ph)*jorin*.01f+Muetzenform.Huelle(5,th,ph)*bram*.01f;
    var p=m+l*new Vector3(Sin(th)*Cos(ph),Sin(ph),Cos(th)*Cos(ph));var w=r.pivot.TransformPoint(r.stelle[r.kopf]+r.drehung[r.kopf]*(p-rest)+Vector3.up*r.hoehe);var q=t.InverseTransformPoint(w)-new Vector3(0,Kopf,0);
    var aus=new Vector3(Max(0,Abs(q.x)-.021f),Max(0,Abs(q.y)-.021f),Max(0,Abs(q.z)-Bahn));nah=Min(nah,t.TransformVector(aus).magnitude);}
   Kopfabstand=Min(Kopfabstand,nah);
  }
  public void Dispose(){r.freiGanz=null;r.freiNach=null;foreach(var o in new[]{hammer,amboss,stab})if(o)UnityEngine.Object.Destroy(o);}
 }
}
}
