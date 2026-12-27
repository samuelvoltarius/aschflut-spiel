using System.Collections.Generic;using UnityEngine;using UnityEngine.SceneManagement;
namespace Aschflut {public partial class Ablauf {
 static int sichtSzenenNr;Scene sichtSzene;PhysicsScene sichtPhysik;readonly List<GameObject> sichtSolo=new List<GameObject>();
 void NetzSichtSzene(){if(sichtSzene.IsValid()&&sichtSzene.isLoaded)return;sichtSzene=SceneManager.CreateScene("Aschflut Sichtlinie "+(++sichtSzenenNr),new CreateSceneParameters(LocalPhysicsMode.Physics3D));sichtPhysik=sichtSzene.GetPhysicsScene();}
 static bool NetzSichtNetz(string name){return name=="Netzhaus · Stein"||name=="Netzhaus · Putz"||name=="Netzhaus · Holz"||name=="Netzhaus · Holztragwerk"||name=="Netzhaus · Dach"||name=="Netzhaus · Schindeln"||name=="Netzhaus · Läden"||name=="Netzhaus · Werkstattplanken"||name=="Netzhaus · Werkstattholz"||name=="Netzhaus · Werkstatttragwerk"||name=="Netzhaus · Werkstattdach"||name=="Netzhaus · Werkstattschindeln"||name=="Netzhaus · Werkstattläden";}
 GameObject NetzSichtBau(GameObject bau,int art){if(!bau||art!=0&&art!=2&&art!=3)return null;NetzSichtSzene();
  var root=new GameObject("Sichtgeometrie");root.hideFlags=HideFlags.HideAndDontSave;SceneManager.MoveGameObjectToScene(root,sichtSzene);root.transform.SetPositionAndRotation(bau.transform.position,bau.transform.rotation);root.transform.localScale=bau.transform.lossyScale;int n=0;
  foreach(var mf in bau.GetComponentsInChildren<MeshFilter>()){if(!NetzSichtNetz(mf.name)||!mf.sharedMesh||!mf.sharedMesh.isReadable)continue;var o=new GameObject("Sichtkörper");o.hideFlags=HideFlags.HideAndDontSave;o.transform.SetParent(root.transform,false);o.transform.SetPositionAndRotation(mf.transform.position,mf.transform.rotation);o.transform.localScale=mf.transform.lossyScale;var c=o.AddComponent<MeshCollider>();c.sharedMesh=mf.sharedMesh;n++;}
  if(n==0){UnityEngine.Object.Destroy(root);return null;}Physics.SyncTransforms();return root;
 }
 void NetzSichtSoloErneuern(){foreach(var o in sichtSolo)NetzSichtWeg(o);sichtSolo.Clear();if(siedlungsansicht==null)return;foreach(var bau in siedlungsansicht.SichtBauten){if(!bau||bau.name.Contains("Grundstein"))continue;NetzSichtSzene();var root=new GameObject("Sichtgeometrie Solo");root.hideFlags=HideFlags.HideAndDontSave;SceneManager.MoveGameObjectToScene(root,sichtSzene);int count=0;foreach(var mf in bau.GetComponentsInChildren<MeshFilter>()){if(!mf.sharedMesh||!mf.sharedMesh.isReadable)continue;var o=new GameObject("Sichtkörper Solo");o.hideFlags=HideFlags.HideAndDontSave;o.transform.SetParent(root.transform,false);o.transform.SetPositionAndRotation(mf.transform.position,mf.transform.rotation);o.transform.localScale=mf.transform.lossyScale;o.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;count++;}if(count>0)sichtSolo.Add(root);else UnityEngine.Object.Destroy(root);}Physics.SyncTransforms();}
 void NetzSichtWeg(GameObject o){if(o){o.SetActive(false);UnityEngine.Object.Destroy(o);}}
 void NetzSichtLeeren(){sichtSolo.Clear();foreach(var b in netzBauten.Values)b.sichtKoerper=null;netzBauHain=null;if(sichtSzene.IsValid()&&sichtSzene.isLoaded)SceneManager.UnloadSceneAsync(sichtSzene);sichtSzene=default;sichtPhysik=default;}
 bool WeltBeschriftungSichtbar(Vector3 ziel){if(!cam||fahrt==null||fahrt.g==null)return false;Vector3 start=cam.transform.position,delta=ziel-start;float laenge=delta.magnitude;if(laenge<.12f)return true;var richtung=delta/laenge;float abstand=Mathf.Max(0,laenge-.12f);start+=richtung*.025f;abstand-=.025f;if(abstand<=0)return true;
  if(sichtPhysik.IsValid()&&sichtPhysik.Raycast(start,richtung,out _,abstand,~0,QueryTriggerInteraction.Ignore))return false;
  if(Physics.Raycast(start,richtung,out _,abstand,1<<27,QueryTriggerInteraction.Ignore))return false;
  if(hain!=null&&hain.FelsVerdeckt(start,start+richtung*abstand))return false;
  int schritte=Mathf.Min(96,Mathf.CeilToInt(abstand/1.5f));for(int i=1;i<schritte;i++){var p=start+richtung*(abstand*i/schritte);if(p.y<fahrt.g.Hoehe(new Vector2(p.x,-p.z))-.06f)return false;}
  return true;
 }
}}
