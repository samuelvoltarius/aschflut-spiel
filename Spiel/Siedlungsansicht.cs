using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Visual overlay: existing built-in meshes and the loaded world's materials; no map mutation.
public sealed class Siedlungsansicht:IDisposable {
 readonly Fahrt f;readonly Raum welt;readonly Transform root;readonly Func<Siedlungsbau,Transform,GameObject> grosshaus;
 readonly Dictionary<int,GameObject> bauten=new Dictionary<int,GameObject>();
 readonly List<GameObject> bauplaetze=new List<GameObject>();
 readonly Dictionary<int,Mesh> formen=new Dictionary<int,Mesh>();
 int stand=-1;
 public Action SichtGeaendert;public IEnumerable<GameObject> SichtBauten=>bauten.Values;
 public Siedlungsansicht(Fahrt fahrt,Raum raum,Func<Siedlungsbau,Transform,GameObject> haus=null){f=fahrt;welt=raum;grosshaus=haus;root=Daten.Gruppe("Siedlung · Bauten").transform;Aktualisieren();}
 Material Stoff(params string[] namen){
   foreach(var n in namen)foreach(var m in welt.stoff)if(m&&m.name==n)return m;
   return welt.stoff.Length>0?welt.stoff[0]:null;
 }
 Mesh Form(PrimitiveType typ){
   int key=(int)typ;if(formen.TryGetValue(key,out var m))return m;
   var tmp=GameObject.CreatePrimitive(typ);tmp.SetActive(false);
   m=UnityEngine.Object.Instantiate(tmp.GetComponent<MeshFilter>().sharedMesh);
   var c=new Color32[m.vertexCount];for(int i=0;i<c.Length;i++)c[i]=new Color32(255,255,255,255);m.colors32=c;
   formen[key]=m;Daten.Entferne(tmp);return m;
 }
 void Teil(Transform parent,string name,PrimitiveType typ,Vector3 position,Vector3 skala,Material stoff,float dreh=0){
   var o=Daten.Gruppe(name,parent);o.layer=27;o.transform.localPosition=position;o.transform.localRotation=Quaternion.Euler(0,0,dreh);o.transform.localScale=skala;
   o.AddComponent<MeshFilter>().sharedMesh=Form(typ);o.AddComponent<MeshRenderer>().sharedMaterial=stoff;
 }
 void RaumKollision(Transform t,float y,bool holzstapel=false){
   void Wand(string name,Vector3 mitte,Vector3 mass){var o=Daten.Gruppe(name,t);o.layer=27;o.transform.localPosition=mitte+Vector3.up*y;var k=o.AddComponent<BoxCollider>();k.size=mass;}
   float wx=holzstapel?2f:2.1f,wz=holzstapel?2.1f:2.2f,h=holzstapel?2.72f:2.4f;
   Wand("Boden-Kollision",new Vector3(0,-.05f,0),new Vector3(4.2f,.10f,4.4f));
   Wand("Wand links",new Vector3(-wx,h*.5f,0),new Vector3(.16f,h,2*wz));Wand("Wand rechts",new Vector3(wx,h*.5f,0),new Vector3(.16f,h,2*wz));
   Wand("Wand hinten",new Vector3(0,h*.5f,wz),new Vector3(2*wx,h,.16f));float segment=wx-.5f,zentrum=(wx+.5f)*.5f;
   Wand("Türseite links",new Vector3(-zentrum,h*.5f,-wz),new Vector3(segment,h,.16f));Wand("Türseite rechts",new Vector3(zentrum,h*.5f,-wz),new Vector3(segment,h,.16f));
   Wand("Türsturz",new Vector3(0,(2.1f+h)*.5f,-wz),new Vector3(1f,h-2.1f,.16f));
   if(holzstapel){Wand("Holzstapel-Kollision",new Vector3(2.33f,.4f,.65f),new Vector3(.42f,.8f,1.36f));Wand("Geöffneter Türflügel",new Vector3(.585f,1.04f,-2.68f),new Vector3(.055f,2.04f,.88f));}
 }
 void RampeKollision(Transform t,Siedlungsbau b){
   float boden=f.g.SoloHausBoden(b);for(int i=0;i<8;i++){
     float z0=-2.18f-i*.28f,z1=-2.18f-(i+1)*.28f,oben=f.g.SoloHausStufe(b,i);
     var o=Daten.Gruppe("Treppenstufe-Kollision "+i,t);o.layer=27;o.transform.localPosition=new Vector3(0,oben-boden-.045f,(z0+z1)*.5f-.025f);var k=o.AddComponent<BoxCollider>();k.size=new Vector3(1.08f,.09f,.33f);
   }
   float ende=f.g.SoloHausStufe(b,8),dy=ende-boden,laenge=Mathf.Sqrt(2.24f*2.24f+dy*dy);
   foreach(float x in new[]{-.59f,.59f}){var o=Daten.Gruppe("Treppenwange-Kollision",t);o.layer=27;o.transform.localPosition=new Vector3(x,dy*.5f-.10f,-3.3f);o.transform.localRotation=Quaternion.Euler(Mathf.Atan2(dy,2.24f)*Mathf.Rad2Deg,0,0);var k=o.AddComponent<BoxCollider>();k.size=new Vector3(.12f,.16f,laenge);}
 }
 GameObject Baue(Siedlungsbau b,Transform eigenerRoot=null){
   if(b.art==7&&grosshaus!=null){var g=grosshaus(b,eigenerRoot?eigenerRoot:root);if(g!=null){g.layer=27;RaumKollision(g.transform,0,true);RampeKollision(g.transform,b);if(!eigenerRoot)bauten[b.id]=g;return g;}}
   var o=Daten.Gruppe("Siedlung · "+Siedlungen.BauName(b.art)+" #"+b.id,eigenerRoot?eigenerRoot:root);o.layer=27;
   var t=o.transform;t.position=b.art==6?new Vector3(b.x,f.g.GrundHoehe(b.P),-b.z):f.g.Szene(b.P);if(!eigenerRoot)bauten[b.id]=o;
   Material stein=Stoff("Quader","Granit"),holz=Stoff("Balken","Steg"),dach=Stoff("Ziegel","Schiefer","Dach"),metall=Stoff("Eisen","Kupfer"),tuch=Stoff("Blau","Leinen");
   float grund=b.art==6?f.g.GrundHoehe(b.P):f.g.Hoehe(b.P),hoch=0;
   Vector2[] stuetzen=b.art==5?new[]{new Vector2(-1.1f,0),new Vector2(1.1f,0)}:
     b.art==6?new[]{new Vector2(-1.8f,-1.9f),new Vector2(-1.8f,1.9f),new Vector2(1.8f,-1.9f),new Vector2(1.8f,1.9f)}:
     new[]{new Vector2(-.45f,-.45f),new Vector2(-.45f,.45f),new Vector2(.45f,-.45f),new Vector2(.45f,.45f)};
   foreach(var q in stuetzen)hoch=Mathf.Max(hoch,(b.art==6?f.g.GrundHoehe(b.P+new Vector2(q.x,-q.y)):f.g.Hoehe(b.P+new Vector2(q.x,-q.y)))-grund);
   foreach(var q in stuetzen){
     float tiefe=(b.art==6?f.g.GrundHoehe(b.P+new Vector2(q.x,-q.y)):f.g.Hoehe(b.P+new Vector2(q.x,-q.y)))-grund;float h=Mathf.Max(.08f,hoch-tiefe+.12f);
     Teil(t,"Fundament",PrimitiveType.Cube,new Vector3(q.x,tiefe+h*.5f,q.y),new Vector3(.28f,h,.28f),stein);
   }
   float y=b.art==6?f.g.SoloHausBoden(b)-grund:hoch+.14f;
   if(b.art==6)RaumKollision(t,y);
   void Box(string n,Vector3 p,Vector3 s,Material m,float a=0)=>Teil(t,n,PrimitiveType.Cube,p+Vector3.up*y,s,m,a);
   void Zyl(string n,Vector3 p,Vector3 s,Material m)=>Teil(t,n,PrimitiveType.Cylinder,p+Vector3.up*y,s,m);
   switch(b.art){
    case 0: // Wohnhaus: door, walls and pitched roof
      Box("Hauswand links",new Vector3(-.65f,.8f,0),new Vector3(.11f,1.6f,1.2f),stein);
      Box("Hauswand rechts",new Vector3(.65f,.8f,0),new Vector3(.11f,1.6f,1.2f),stein);
      Box("Hauswand hinten",new Vector3(0,.8f,.60f),new Vector3(1.3f,1.6f,.11f),stein);
      Box("Türpfosten links",new Vector3(-.555f,.8f,-.60f),new Vector3(.19f,1.6f,.11f),stein);
      Box("Türpfosten rechts",new Vector3(.555f,.8f,-.60f),new Vector3(.19f,1.6f,.11f),stein);
      Box("Türsturz",new Vector3(0,1.36f,-.60f),new Vector3(.92f,.48f,.11f),stein);
      Box("Bettgestell",new Vector3(0,.15f,0),new Vector3(.52f,.22f,.92f),holz);
      Box("Bett · Lager",new Vector3(0,.29f,0),new Vector3(.46f,.10f,.83f),tuch);
      Box("Dach links",new Vector3(-.34f,1.72f,0),new Vector3(.85f,.12f,1.42f),dach,25);
      Box("Dach rechts",new Vector3(.34f,1.72f,0),new Vector3(.85f,.12f,1.42f),dach,-25);break;
    case 1: // Brunnen
      Zyl("Brunnenring",new Vector3(0,.32f,0),new Vector3(1.05f,.32f,1.05f),stein);
      foreach(float x in new[]{-.48f,.48f})Box("Brunnenpfosten",new Vector3(x,1f,0),new Vector3(.1f,1.65f,.1f),holz);
      Box("Brunnendach",new Vector3(0,1.85f,0),new Vector3(1.25f,.12f,.8f),dach);break;
    case 2: // Speicher
      Box("Speicher",new Vector3(0,.7f,0),new Vector3(1.45f,1.4f,1.25f),holz);
      Box("Lagertür",new Vector3(0,.55f,-.64f),new Vector3(.5f,1,.04f),metall);
      Box("Speicherdach",new Vector3(0,1.48f,0),new Vector3(1.6f,.14f,1.4f),dach);break;
    case 3: // Werkstatt
      foreach(float x in new[]{-.62f,.62f})foreach(float z in new[]{-.55f,.55f})Box("Stütze",new Vector3(x,.85f,z),new Vector3(.1f,1.7f,.1f),holz);
      Box("Werkdach",new Vector3(0,1.75f,0),new Vector3(1.5f,.14f,1.35f),dach);
      Box("Werkbank",new Vector3(0,.6f,0),new Vector3(1.05f,.13f,.65f),holz);
      Box("Amboss",new Vector3(0,.76f,0),new Vector3(.38f,.2f,.25f),metall);break;
    case 4: // Marktstand
      foreach(float x in new[]{-.65f,.65f})Box("Marktpfosten",new Vector3(x,1f,0),new Vector3(.1f,2,.1f),holz);
      Box("Marktdach",new Vector3(0,2.02f,0),new Vector3(1.65f,.12f,1.15f),tuch);
      Box("Theke",new Vector3(0,.75f,0),new Vector3(1.4f,.12f,.7f),holz);
      Box("Ware",new Vector3(.15f,.93f,0),new Vector3(.35f,.25f,.3f),stein);break;
    case 6: // 4,2 × 4,4 m, ein Meter breiter, 2,1 m hoher Eingang
      Box("Schankboden",new Vector3(0,-.05f,0),new Vector3(4.2f,.1f,4.4f),holz);
      float endHoehe=f.g.GrundHoehe(b.P+Vector2.up*3.4f)-grund;float dy=endHoehe-y;float rampLaenge=Mathf.Sqrt(1.2f*1.2f+dy*dy);
      var rampe=GameObject.CreatePrimitive(PrimitiveType.Cube);rampe.name="Schankstube · Zugangsrampe";rampe.layer=27;rampe.transform.SetParent(t,false);rampe.transform.localPosition=new Vector3(0,(y+endHoehe)*.5f-.04f,-2.8f);rampe.transform.localRotation=Quaternion.Euler(Mathf.Atan2(dy,1.2f)*Mathf.Rad2Deg,0,0);rampe.transform.localScale=new Vector3(1f,.08f,rampLaenge);rampe.GetComponent<MeshRenderer>().sharedMaterial=holz;

      Box("Schankwand links",new Vector3(-2.1f,1.2f,0),new Vector3(.11f,2.4f,4.4f),holz);
      Box("Schankwand rechts",new Vector3(2.1f,1.2f,0),new Vector3(.11f,2.4f,4.4f),holz);
      Box("Schankwand hinten",new Vector3(0,1.2f,2.2f),new Vector3(4.2f,2.4f,.11f),holz);
      Box("Eingang links",new Vector3(-1.3f,1.2f,-2.2f),new Vector3(1.6f,2.4f,.11f),holz);
      Box("Eingang rechts",new Vector3(1.3f,1.2f,-2.2f),new Vector3(1.6f,2.4f,.11f),holz);
      Box("Eingangssturz",new Vector3(0,2.25f,-2.2f),new Vector3(1f,.3f,.11f),holz);
      Box("Schanktisch",new Vector3(.9f,.65f,.8f),new Vector3(1.1f,.12f,.55f),holz);
      Box("Schankdach",new Vector3(0,2.5f,0),new Vector3(4.35f,.12f,4.55f),dach);break;
    case 5: // Tor: visibly open between posts
      foreach(float x in new[]{-1.10f,1.10f})Box("Torpfosten",new Vector3(x,1f,0),new Vector3(.24f,2,.24f),stein);
      Box("Torsturz",new Vector3(0,2.05f,0),new Vector3(2.46f,.18f,.28f),holz);break;
   }
   return o;
 }
 public GameObject BaueAussen(Siedlungsbau bau,Transform parent)=>Baue(bau,parent);
 public void Aktualisieren(){
   var sied=Siedlungen.FuerGebiet(f.s,f.g.id);var projekt=f.AktuelleBaustelle;bool aktiv=projekt!=null&&sied!=null&&projekt.siedlung==sied.id&&(projekt.status==1||projekt.status==2);int neuer=sied==null?0:1+sied.stufe*100+Siedlungen.Anzahl(sied)+(aktiv?1000+projekt.id*10000:0);
   if(neuer==stand)return;stand=neuer;
   foreach(var o in bauten.Values)Daten.Entferne(o);bauten.Clear();
   foreach(var o in bauplaetze)Daten.Entferne(o);bauplaetze.Clear();
   if(sied!=null){
     var grund=Daten.Gruppe("Siedlung · Grundstein",root);grund.layer=27;grund.transform.position=f.g.Szene(sied.P);bauten[0]=grund;
     Teil(grund.transform,"Grundstein",PrimitiveType.Cube,new Vector3(0,.3f,0),new Vector3(.38f,.6f,.38f),Stoff("Granit","Quader"));
   }
   if(sied?.bauten!=null)foreach(var b in sied.bauten)if(b!=null)Baue(b);
   if(aktiv){
     var marke=Daten.Gruppe("Siedlung · Baustelle",root);marke.layer=27;marke.transform.position=f.g.Szene(projekt.Platz);bauplaetze.Add(marke);
     var holz=Stoff("Balken","Steg");
     Teil(marke.transform,"Bauholz 1",PrimitiveType.Cube,new Vector3(-.2f,.12f,0),new Vector3(.3f,.24f,1.05f),holz);
     Teil(marke.transform,"Bauholz 2",PrimitiveType.Cube,new Vector3(.2f,.12f,0),new Vector3(.3f,.24f,1.05f),holz);
   }
   if(sied!=null&&sied.stufe==1&&sied.plaetze!=null&&Siedlungen.Anzahl(sied)<3){
     foreach(var q in sied.plaetze){
       if(q==null)continue;bool belegt=false;
       if(sied.bauten!=null)foreach(var b in sied.bauten)if(b!=null&&(b.P-q.P).sqrMagnitude<.04f)belegt=true;
       if(belegt)continue;
       var marke=Daten.Gruppe("Siedlung · freier Bauplatz",root);marke.layer=27;marke.transform.position=f.g.Szene(q.P);bauplaetze.Add(marke);
       Teil(marke.transform,"Bauplatz",PrimitiveType.Cube,new Vector3(0,.35f,0),new Vector3(.14f,.7f,.14f),Stoff("Balken","Steg"));
     }
   }
   SichtGeaendert?.Invoke();
 }
 public int Anzahl=>Mathf.Max(0,bauten.Count-1);
 public bool Messung(int id,out Vector3 ursprung,out Bounds huelle){
   ursprung=default;huelle=default;
   if(!bauten.TryGetValue(id,out var o)||!o)return false;
   ursprung=o.transform.position;var renderer=o.GetComponentsInChildren<Renderer>();
   if(renderer.Length==0)return false;huelle=renderer[0].bounds;
   for(int i=1;i<renderer.Length;i++)huelle.Encapsulate(renderer[i].bounds);
   return true;
 }
 public void Dispose(){if(root)Daten.Entferne(root.gameObject);foreach(var m in formen.Values)Daten.Entferne(m);formen.Clear();bauten.Clear();bauplaetze.Clear();SichtGeaendert?.Invoke();SichtGeaendert=null;}
}
}
