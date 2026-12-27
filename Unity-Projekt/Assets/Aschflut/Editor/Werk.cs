using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using System.IO;
using System.Linq;
using System;
public static class Werk {
 const string Stamm="Assets/Aschflut/";
 const string Datei=Stamm+"Szenen/Aschflut.unity";
 static void Ruesten(){
  foreach(string muster in new[]{Stamm+"Resources/Art/guipure.png",Stamm+"Resources/Art/Nachtaster.png"}){
  var spitze=AssetImporter.GetAtPath(muster) as TextureImporter;
  if(spitze!=null&&(spitze.wrapMode!=TextureWrapMode.Repeat||spitze.sRGBTexture))
    AssetDatabase.ImportAsset(muster,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
  var lace=AssetDatabase.LoadAssetAtPath<Texture2D>(muster);
  if(!lace||lace.wrapMode!=TextureWrapMode.Repeat)throw new InvalidDataException("Stoffmaske nicht kachelbar");
  if((AssetImporter.GetAtPath(muster) as TextureImporter).sRGBTexture||lace.mipmapCount<2)throw new InvalidDataException(muster);
  }
  const string hall=Stamm+"Resources/Raum/old_hall_1k.hdr";
  if(!AssetDatabase.LoadAssetAtPath<Cubemap>(hall))AssetDatabase.ImportAsset(hall,ImportAssetOptions.ForceUpdate);
  if(!AssetDatabase.LoadAssetAtPath<Cubemap>(hall))throw new InvalidDataException("Spiegelung im Saal");
  var build=BuildTarget.StandaloneWindows64;
  PlayerSettings.companyName="Palais Voltarius";
  PlayerSettings.productName="Aschflut";PlayerSettings.bundleVersion="0.9.1";
  PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
  PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=900;
  PlayerSettings.resizableWindow=true;
  PlayerSettings.runInBackground=false;
  PlayerSettings.allowFullscreenSwitch=true;
  PlayerSettings.usePlayerLog=true;
  PlayerSettings.colorSpace=ColorSpace.Linear;
  PlayerSettings.enableFrameTimingStats=true;
  PlayerSettings.SetUseDefaultGraphicsAPIs(build,false);
  PlayerSettings.SetGraphicsAPIs(build,new[]{GraphicsDeviceType.Direct3D11,GraphicsDeviceType.Direct3D12});
  PlayerSettings.meshDeformation=MeshDeformation.GPUBatched; // O169: Verformung auf der Karte
  PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
  PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone,ManagedStrippingLevel.Disabled);
  QualitySettings.antiAliasing=2;
  foreach(GraphicsTier tier in Enum.GetValues(typeof(GraphicsTier))){
    var settings=UnityEditor.Rendering.EditorGraphicsSettings.GetTierSettings(NamedBuildTarget.Standalone,tier);
    if(!settings.hdr||settings.hdrMode!=CameraHDRMode.FP16){
     settings.hdr=true;settings.hdrMode=CameraHDRMode.FP16;
     UnityEditor.Rendering.EditorGraphicsSettings.SetTierSettings(NamedBuildTarget.Standalone,tier,settings);
    }
  }
  Vorpruefung();
  foreach(string name in Aschflut.Daten.Namen){
   string path=Stamm+"Modell/"+name+".fbx";
   var file=AssetDatabase.LoadAssetAtPath<GameObject>(path);
   if(!file)throw new FileNotFoundException(path);
   string target=Stamm+"Resources/Besetzung/"+name+".prefab";
   var bones=file.GetComponentsInChildren<Transform>(true);
   var renderers=file.GetComponentsInChildren<SkinnedMeshRenderer>(true);
   var skin=renderers.OrderByDescending(x=>x.sharedMesh.blendShapeCount).First();
   int missing=File.ReadAllLines(Stamm+"Modell/Gelenke.txt").Count(k=>!bones.Any(t=>t.name==k));
   Debug.Log("[Aschflut] "+name+" Formen "+skin.sharedMesh.blendShapeCount+" Gelenkausfall "+missing);
   if(missing>0||skin.sharedMesh.blendShapeCount<52)throw new InvalidDataException(name);
   int id=Array.IndexOf(Aschflut.Daten.Namen,name);
   string[] quellen={path,Formlicht.Pfad(id),Stamm+"Editor/Formlicht.cs"};
   if(!File.Exists(target)||quellen.Any(q=>File.GetLastWriteTimeUtc(target)<File.GetLastWriteTimeUtc(q))||!File.Exists(Stamm+"Formen/"+name+"-Haut.asset")){
    var inst=(GameObject)PrefabUtility.InstantiatePrefab(file);
    Formlicht.Ruesten(inst,id);
    PrefabUtility.SaveAsPrefabAsset(inst,target);
    UnityEngine.Object.DestroyImmediate(inst);
   }
  }
  foreach(var id in AssetDatabase.FindAssets("t:Shader",new[]{Stamm+"Resources/Shader"})){
   var shader=AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(id));
   if(shader&&ShaderUtil.ShaderHasError(shader))throw new Exception(shader.name+" "+string.Join(" | ",ShaderUtil.GetShaderMessages(shader).Select(x=>x.message)));
  }
  if(!File.Exists(Datei)){
   var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   var runtime=new GameObject("Aschflut");
   runtime.AddComponent<Aschflut.Ablauf>();
   if(!EditorSceneManager.SaveScene(scene,Datei))throw new Exception(Datei);
  }
  EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Datei,true)};
  AssetDatabase.SaveAssets();
 }
 // Unity laesst unter Last einzelne Zwischendaten "empty or corrupted" zurueck und baut trotzdem weiter:
 // dem Spiel fehlen dann Koerpernetze. Darum vorab jedes Modell laden und bei Bedarf neu einlesen (23.12.2026).
 static void Vorpruefung(){
  int neu=0,alle=0;var pfade=AssetDatabase.FindAssets("t:Model",new[]{"Assets"}).Select(AssetDatabase.GUIDToAssetPath).Distinct().ToArray();
  foreach(string p in pfade){
   alle++;
   for(int v=0;!Ganz(p);v++){
    if(v==3)throw new InvalidDataException("Modell bleibt beschaedigt: "+p);
    Debug.Log("[Aschflut] Vorpruefung liest neu ein: "+p);neu++;
    AssetDatabase.ImportAsset(p,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
   }
  }
  Debug.Log("[Aschflut] Vorpruefung fertig, Modelle "+alle+", neu eingelesen "+neu);
 }
 static bool Ganz(string p){
  var g=AssetDatabase.LoadAssetAtPath<GameObject>(p);if(!g)return false;
  return g.GetComponentsInChildren<SkinnedMeshRenderer>(true).All(r=>r.sharedMesh&&r.sharedMesh.vertexCount>0)
   &&g.GetComponentsInChildren<MeshFilter>(true).All(r=>r.sharedMesh&&r.sharedMesh.vertexCount>0);
 }
 [MenuItem("Aschflut/Szene vorbereiten")]
 public static void Szene(){Ruesten();EditorSceneManager.OpenScene(Datei);}
 [MenuItem("Aschflut/Windows bauen")]
 public static void Bauen(){
  Ruesten();
  string ziel=Environment.GetEnvironmentVariable("ASCHFLUT_ZIEL")??"../qa/Unity-Spiel";
  Directory.CreateDirectory(ziel);
  var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
    scenes=new[]{Datei},locationPathName=Path.GetFullPath(Path.Combine(ziel,"Aschflut.exe")),
    target=BuildTarget.StandaloneWindows64,options=BuildOptions.CompressWithLz4});
  var r=report.summary;
  Debug.Log("[Aschflut] Windows "+r.result+" "+r.totalSize+" Bytes / "+r.totalTime+" / "+r.totalErrors+" Fehler");
  if(r.result!=BuildResult.Succeeded)throw new Exception("Windows-Build fehlgeschlagen");
 }
}