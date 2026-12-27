using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aschflut {
// D48/O63: Arbeitskopfbedeckungen der Mitspieler-Bewohner, je Beruf eine eigene Form (Muetzenform.cs).
// Reine Sichtdekoration: kein Collider, keine Mechanik. Lokale Basis auf Stirnmitte in Schädelachse: +Y oben, +Z zur Nase.
// Die Netze entstehen einmal je Beruf und Männerkopf und werden geteilt.
public sealed class Werkmuetze : IDisposable {
 public const int MaxDreiecke=26000;
 static readonly string[] SCHLUESSEL={"mueller","baecker","feld","schmied","heiler","fischer","bau","tischler","handel","schreiber","wirt","koch","wache","alchemist","imker","gerber"};
 const int WACHE=12;
 static readonly string[] TEILE={"Stoff","Besatz","Metall"};
 // Gedeckte, warm gebrochene Zunfttoene: Hauptstoff, Besatz/Naht, Metall.
 static readonly Color[][] FARBE={
  new[]{new Color(.63f,.59f,.49f),new Color(.56f,.45f,.28f),new Color(.62f,.52f,.33f)},
  new[]{new Color(.66f,.61f,.51f),new Color(.55f,.38f,.24f),new Color(.60f,.49f,.32f)},
  new[]{new Color(.47f,.39f,.24f),new Color(.31f,.33f,.21f),new Color(.50f,.44f,.31f)},
  new[]{new Color(.17f,.16f,.16f),new Color(.32f,.20f,.15f),new Color(.43f,.43f,.44f)},
  new[]{new Color(.34f,.38f,.27f),new Color(.45f,.34f,.22f),new Color(.56f,.47f,.30f)},
  new[]{new Color(.22f,.30f,.31f),new Color(.39f,.33f,.24f),new Color(.42f,.46f,.45f)},
  new[]{new Color(.24f,.20f,.16f),new Color(.36f,.25f,.16f),new Color(.46f,.44f,.39f)},
  new[]{new Color(.26f,.23f,.19f),new Color(.41f,.31f,.20f),new Color(.55f,.45f,.30f)},
  new[]{new Color(.25f,.22f,.27f),new Color(.50f,.32f,.21f),new Color(.62f,.47f,.27f)},
  new[]{new Color(.22f,.27f,.25f),new Color(.55f,.46f,.31f),new Color(.52f,.49f,.40f)},
  new[]{new Color(.44f,.27f,.22f),new Color(.62f,.55f,.42f),new Color(.58f,.46f,.28f)},
  new[]{new Color(.67f,.65f,.59f),new Color(.60f,.57f,.50f),new Color(.56f,.50f,.40f)},
  new[]{new Color(.36f,.32f,.27f),new Color(.26f,.18f,.12f),new Color(.40f,.38f,.34f)},
  new[]{new Color(.25f,.21f,.31f),new Color(.47f,.38f,.22f),new Color(.60f,.48f,.27f)},
  new[]{new Color(.52f,.43f,.25f),new Color(.58f,.55f,.45f),new Color(.48f,.42f,.30f)},
  new[]{new Color(.33f,.22f,.14f),new Color(.23f,.15f,.10f),new Color(.44f,.40f,.33f)}
 };
 static readonly int StueckID=Shader.PropertyToID("_Stueck"),FarbID=Shader.PropertyToID("_Color"),GlattID=Shader.PropertyToID("_Glossiness");
 static readonly Dictionary<int,Mesh[]> netze=new Dictionary<int,Mesh[]>();
 GameObject wurzel;
 public static IReadOnlyList<string> Berufe=>SCHLUESSEL;
 public string Beruf{get;private set;}
 public string Hutform{get;private set;}
 public GameObject Wurzel=>wurzel;
 public bool Entsorgt{get;private set;}
 public int DreieckeAnzahl{get;private set;}

 // kopf: 3 Falk, 4 Jorin, 5 Bram.
 public Werkmuetze(Transform eltern,string beruf,Material stoff,Material metall,int kopf){
  if(beruf==null)throw new ArgumentNullException(nameof(beruf));
  if(!stoff||!metall)throw new ArgumentNullException(nameof(stoff),"Werkmuetze: Material fehlt");
  int art=Array.IndexOf(SCHLUESSEL,beruf.Trim().ToLowerInvariant());
  if(art<0)throw new ArgumentException("Werkmuetze: unbekannter Beruf '"+beruf+"', erlaubt: "+string.Join(", ",SCHLUESSEL),nameof(beruf));
  Beruf=SCHLUESSEL[art];Hutform=Muetzenform.Namen[art];
  var teile=Netze(art,Mathf.Clamp(kopf,3,5));
  wurzel=new GameObject("Werkmuetze · "+Beruf);
  if(eltern){wurzel.transform.SetParent(eltern,false);wurzel.layer=eltern.gameObject.layer;}
  for(int s=0;s<teile.Length;s++){
   if(!teile[s])continue;
   var go=new GameObject(TEILE[s]);go.layer=wurzel.layer;go.transform.SetParent(wurzel.transform,false);
   go.AddComponent<MeshFilter>().sharedMesh=teile[s];var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=s==2||s==0&&art==WACHE?metall:stoff;
   // _Stueck 2: Gewebeart, Webmaß und Faltenschatten stehen im ersten UV-Satz.
   var block=new MaterialPropertyBlock();block.SetFloat(StueckID,2);block.SetColor(FarbID,FARBE[art][s]);
   if(s==0&&art==WACHE)block.SetFloat(GlattID,.46f);else if(s==0&&art==5||art==3&&s<2||art==15&&s<2)block.SetFloat(GlattID,.2f);
   mr.SetPropertyBlock(block);DreieckeAnzahl+=(int)teile[s].GetIndexCount(0)/3;
  }
 }
 static Mesh[] Netze(int art,int kopf){
  if(netze.TryGetValue(art*8+kopf,out var fertig)&&(fertig[0]))return fertig;
  var form=new Muetzenform(art,kopf);var aus=new Mesh[3];
  for(int s=0;s<3;s++){
   var q=form.teile[s];if(q.t.Count==0)continue;
   var m=new Mesh{name="Werkmuetze · "+Muetzenform.Namen[art]+" "+kopf+" · "+TEILE[s]};
   m.SetVertices(q.p);m.SetNormals(q.n);m.SetUVs(0,q.uv);m.SetTriangles(q.t,0,true);aus[s]=m;
  }
  return netze[art*8+kopf]=aus;
 }
 public void Dispose(){if(Entsorgt)return;Entsorgt=true;if(wurzel)Daten.Entferne(wurzel);wurzel=null;}

 // Prüfung ohne Szene: jede Form auf jedem Kopf vorhanden, endlich, geschlossen gewickelt, im Rahmen und unterscheidbar.
 public static string Pruefen(Material stoff){
  void Muss(bool ok,string t){if(!ok)throw new InvalidOperationException("Werkmuetze: "+t);}
  int min=int.MaxValue,max=0;
  for(int kopf=3;kopf<=5;kopf++){
   var maße=new List<Vector3>();
   foreach(string beruf in SCHLUESSEL){
    var w=new Werkmuetze(null,beruf,stoff,stoff,kopf);string b=beruf+" "+kopf;int n=w.DreieckeAnzahl;min=Mathf.Min(min,n);max=Mathf.Max(max,n);
    Muss(n>4000&&n<=MaxDreiecke,b+": Dreiecke "+n);Muss(w.wurzel.GetComponentsInChildren<Collider>(true).Length==0,b+": Collider");
    var huelle=new Bounds();bool erst=true;
    foreach(var mf in w.wurzel.GetComponentsInChildren<MeshFilter>()){
     var m=mf.sharedMesh;var p=m.vertices;var no=m.normals;
     for(int i=0;i<p.Length;i++){Muss(!float.IsNaN(p[i].x+p[i].y+p[i].z),b+": Punkt");Muss(Mathf.Abs(no[i].magnitude-1)<.06f,b+": Normale "+mf.name);}
     if(erst){huelle=m.bounds;erst=false;}else huelle.Encapsulate(m.bounds);
    }
    Muss(huelle.min.y>-.13f&&huelle.max.y<.24f&&huelle.size.x<.42f&&huelle.size.z<.46f,b+": Hülle "+huelle);
    foreach(var x in maße)Muss((x-huelle.size).magnitude>.003f,b+": gleicht einer anderen Form");maße.Add(huelle.size);
    w.Dispose();Muss(w.Entsorgt&&w.wurzel==null,b+": Dispose");
   }
  }
  return "Werkmuetze ok: "+SCHLUESSEL.Length+" Formen auf 3 Köpfen, Dreiecke "+min+".."+max;
 }
}
}
