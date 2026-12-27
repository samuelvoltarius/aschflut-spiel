using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
public static class AtelierPruefung {
  public const string Root="Assets/Aschflut/";
  public const string Source=Root+"Modell/Lyra.fbx";
  public static void Check(){
    var imp=(ModelImporter)AssetImporter.GetAtPath(Source);
    imp.importAnimation=false;
    imp.animationType=ModelImporterAnimationType.Generic;
    imp.isReadable=true;imp.importBlendShapes=true;imp.optimizeGameObjects=false;imp.weldVertices=false;
    imp.SaveAndReimport();
    var lyra=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Source));
    try{
      var all=lyra.GetComponentsInChildren<Transform>(true);
      var rig=File.ReadAllLines(Root+"Modell/Gelenke.txt");
      var missing=rig.Where(id=>!all.Any(x=>x.name==id)).ToArray();
      var rr=lyra.GetComponentsInChildren<Renderer>(true);
      var ss=rr.OfType<SkinnedMeshRenderer>().OrderByDescending(x=>x.sharedMesh.blendShapeCount).ToArray();
      using(var file=new StreamWriter("Pruefung-Lyra.txt")){
        file.WriteLine("Fehlend "+string.Join(",",missing));
        foreach(var r in rr){
          var skin=r as SkinnedMeshRenderer;
          var mesh=skin?skin.sharedMesh:r.GetComponent<MeshFilter>().sharedMesh;
          file.WriteLine(r.name+" #"+mesh.vertexCount+" / "+mesh.blendShapeCount+" / "+string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"-"))+" / "+r.bounds.center.ToString("F4")+" "+r.bounds.size.ToString("F4"));
          if(mesh.blendShapeCount>0)file.WriteLine(string.Join("|",Enumerable.Range(0,mesh.blendShapeCount).Select(j=>mesh.GetBlendShapeName(j))));
        }
        foreach(var b in all.Where(b=>rig.Contains(b.name)))file.WriteLine(b.name+" "+b.position.ToString("F5")+" "+b.eulerAngles.ToString("F2"));
      }
      Debug.Log("[Aschflut] Blender "+ss.Length+" SkinnedMeshRenderer, "+rig.Length+" Gelenke, "+ss.First().sharedMesh.blendShapeCount+" Formen, "+missing.Length+" fehlen");
      if(missing.Length!=0||ss.First().sharedMesh.blendShapeCount<52||rig.Length<102) throw new InvalidDataException("Rig unvollständig");
    }finally{Object.DestroyImmediate(lyra);}
  }
}
