using UnityEditor;
using UnityEngine;
public sealed class FalkImport : AssetPostprocessor {
 public override int GetPostprocessOrder()=>100; // nach Werkstoffe, das sonst alles auf sRGB stellt
 void OnPreprocessTexture(){
  if(!assetPath.StartsWith("Assets/Aschflut/Resources/Besetzung/Falk/",System.StringComparison.Ordinal))return;
  var t=(TextureImporter)assetImporter;
  t.textureType=TextureImporterType.Default;
  t.sRGBTexture=assetPath.EndsWith("Farbe.png",System.StringComparison.Ordinal); // Relief und Glanz sind linear kodiert (Mittelwert 127)
  t.alphaSource=TextureImporterAlphaSource.None;
  t.mipmapEnabled=true;t.isReadable=false;t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Trilinear;t.anisoLevel=4;
  t.maxTextureSize=4096;t.textureCompression=TextureImporterCompression.CompressedHQ;
 }
 void OnPreprocessModel(){
  if(assetPath!="Assets/Aschflut/Resources/Besetzung/VierteFigur.fbx")return;
  var t=(ModelImporter)assetImporter;
  t.isReadable=true; // Zunftstoff und berufsbildkontrolle lesen Punkte und Indizes
  t.importBlendShapes=true;t.importBlendShapeNormals=ModelImporterNormals.Import;
  t.generateSecondaryUV=false;t.swapUVChannels=false;t.importNormals=ModelImporterNormals.Import;t.meshCompression=ModelImporterMeshCompression.Off;
 }
}
