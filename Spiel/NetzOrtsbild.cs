using UnityEngine;
namespace Aschflut {public partial class Ablauf {
 static int NetzOrtRangWert(string rang){switch(rang){case "lager":case "siedlung":return 0;case "dorf":return 1;case "markt":return 2;case "stadt":return 3;default:return -1;}}
 GameObject NetzOrtSchmuck(GameObject bau,int art,Vector2 punkt,int winkel,float boden,string rang,int ort=0,bool wappen=false){
  int stufe=NetzOrtRangWert(rang);if(!bau||stufe<0)return null;
  if(!wappen&&(stufe<1||art!=1&&art!=4||art==4&&stufe<2))return null;
  var mass=NetzGebaeudeMass(art);var q=Quaternion.Euler(0,winkel,0);float max=float.NegativeInfinity;
  for(int ix=-2;ix<=2;ix++)for(int iz=-2;iz<=2;iz++){var d=q*new Vector3(ix*mass.x*.25f,0,iz*mass.y*.25f);max=Mathf.Max(max,fahrt.g.Hoehe(punkt+new Vector2(d.x,-d.z)));}
  float f=Mathf.Max(0,max-boden+.05f);var root=Daten.Gruppe("Ortsfortschritt",bau.transform);var bestand=root.AddComponent<NetzhausDetail>();
  if(wappen&&(art==0||art==3)){
   var m=NetzHausKopie(bestand,null,"Zunft · Nussbaum",new Color(.32f,.21f,.134f),rauh:.88f);
   var legierung=NetzHausKopie(bestand,null,"Zunft · Messing",new Color(.68f,.47f,.22f),rauh:.47f);
   // Der obere Haken sitzt im vorspringenden, quer laufenden Riegel (Fassade −Z).
   root.transform.localPosition=new Vector3(0,f+2.782f,-mass.y*.5f-.0405f);
   root.transform.localRotation=Quaternion.Euler(0,180,0);
   bestand.siegel=new Ortssiegel(root.transform,stufe,ort,m,legierung);
   bestand.siegelPhase=(ort%17)*.386f;
   return root;
  }
  var holz=new NetzHausNetz(.7f);var papier=new NetzHausNetz(.7f);var tuch=new NetzHausNetz(.7f);var akzent=new NetzHausNetz(.7f);
  if(art==1){
   // Aushangtafel am vorhandenen Brunnengerüst, komplett innerhalb des Radius.
   holz.Kasten(new Vector3(0,f+2.10f,-.48f),new Vector3(1.05f,.52f,.075f),NetzGrau(220));
   foreach(float x in new[]{-.33f,0f,.33f})papier.Kasten(new Vector3(x,f+2.10f,-.522f),new Vector3(.26f,.34f,.012f),NetzGrau(230));
   foreach(float x in new[]{-.45f,.45f})holz.Kasten(new Vector3(x,f+2.10f,-.526f),new Vector3(.035f,.49f,.02f),NetzGrau(200));
  }else{
   // Textile Wimpelkette an der vorhandenen Marktfront, vollständig über Kopfhöhe.
   holz.Kasten(new Vector3(0,f+2.46f,1.20f),new Vector3(3.0f,.04f,.04f),NetzGrau(220));
   for(int i=0;i<7;i++){float x=-1.20f+i*.40f;var n=i%2==0?tuch:akzent;n.Dreieck(new Vector3(x-.13f,f+2.45f,1.23f),new Vector3(x+.13f,f+2.45f,1.23f),new Vector3(x,f+2.18f,1.23f),Vector3.forward,NetzGrau(235));n.Dreieck(new Vector3(x-.13f,f+2.45f,1.225f),new Vector3(x+.13f,f+2.45f,1.225f),new Vector3(x,f+2.18f,1.225f),Vector3.back,NetzGrau(235));}
   if(stufe>=3){
    // Stadtwimpel sitzt auf bestehender Dachkonstruktion; keine neue Leuchtquelle.
    holz.Kasten(new Vector3(0,f+3.46f,0),new Vector3(.07f,.80f,.07f),NetzGrau(215));
    tuch.Quad(new Vector3(.04f,f+3.77f,0),new Vector3(.63f,f+3.72f,0),new Vector3(.54f,f+3.40f,0),new Vector3(.04f,f+3.43f,0),Vector3.forward,NetzGrau(240));
    tuch.Quad(new Vector3(.04f,f+3.77f,-.005f),new Vector3(.63f,f+3.72f,-.005f),new Vector3(.54f,f+3.40f,-.005f),new Vector3(.04f,f+3.43f,-.005f),Vector3.back,NetzGrau(240));
    akzent.Kasten(new Vector3(.28f,f+3.57f,-.01f),new Vector3(.07f,.16f,.02f),NetzGrau(245));
   }
  }
  var mh=NetzHausKopie(bestand,null,"Ort · Holz",new Color(.31f,.20f,.12f),rauh:.93f);var mp=NetzHausKopie(bestand,null,"Ort · Papier",new Color(.72f,.66f,.50f),rauh:.97f);var mt=NetzHausKopie(bestand,null,"Ort · Tuch",new Color(.32f,.18f,.12f),rauh:.94f);var ma=NetzHausKopie(bestand,null,"Ort · Zeichen",new Color(.61f,.48f,.23f),rauh:.94f);
  NetzHausWurf(bestand,root.transform,"Ort · Holz",holz,mh);NetzHausWurf(bestand,root.transform,"Ort · Aushänge",papier,mp);NetzHausWurf(bestand,root.transform,"Ort · Tuch",tuch,mt);NetzHausWurf(bestand,root.transform,"Ort · Zeichen",akzent,ma);return root;
 }
}}
