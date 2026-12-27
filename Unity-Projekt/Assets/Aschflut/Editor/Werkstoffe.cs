using UnityEngine;
using UnityEditor;
public class Werkstoffe:AssetPostprocessor {
  void OnPreprocessTexture(){
    if(!assetPath.StartsWith("Assets/Aschflut/Resources/"))return;
    var imp=(TextureImporter)assetImporter;
    bool linear=assetPath.Contains("/Linear/"),ui=assetPath.Contains("/Art/"),hdr=assetPath.Contains("/Raum/");
    bool muster=assetPath.EndsWith("/guipure.png")||assetPath.EndsWith("/Nachtaster.png");
    imp.sRGBTexture=!linear&&!hdr&&!muster;imp.maxTextureSize=ui?4096:2048;
    imp.mipmapEnabled=true;imp.anisoLevel=muster?8:ui?2:6;
    if(muster)imp.filterMode=FilterMode.Trilinear;
    imp.textureCompression=ui?TextureImporterCompression.Uncompressed:TextureImporterCompression.CompressedHQ;
    imp.wrapMode=ui&&!muster?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
    imp.npotScale=TextureImporterNPOTScale.None;
    imp.alphaIsTransparency=ui&&!muster;
    if(assetPath.EndsWith("old_hall_1k.hdr")){
      imp.textureShape=TextureImporterShape.TextureCube;
      imp.generateCubemap=TextureImporterGenerateCubemap.AutoCubemap;
      var config=new TextureImporterSettings();imp.ReadTextureSettings(config);
      config.cubemapConvolution=TextureImporterCubemapConvolution.Specular;
      imp.SetTextureSettings(config);
      imp.textureCompression=TextureImporterCompression.Uncompressed;
      imp.filterMode=FilterMode.Trilinear;
    }
  }
  void OnPreprocessAudio(){
    if(!assetPath.StartsWith("Assets/Aschflut/Resources/Audio/"))return;
    var a=(AudioImporter)assetImporter;
    var s=a.defaultSampleSettings;
    s.loadType=assetPath.Contains("canto")?AudioClipLoadType.Streaming:AudioClipLoadType.CompressedInMemory;
    s.compressionFormat=AudioCompressionFormat.Vorbis;s.quality=.82f;
    a.defaultSampleSettings=s;
  }
  void OnPreprocessModel(){
    if(!assetPath.StartsWith("Assets/Aschflut/Modell/"))return;
    var a=(ModelImporter)assetImporter;
    a.importAnimation=false;a.isReadable=true;a.weldVertices=false;
    a.importBlendShapes=true;a.animationType=ModelImporterAnimationType.Generic;
    a.optimizeGameObjects=false;
  }
}
