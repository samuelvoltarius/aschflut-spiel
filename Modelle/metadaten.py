"""Schreibt die Importregeln (.meta) zu Resources/Dinge. Feste Kennungen, damit Unity nichts doppelt einliest."""
import os,hashlib,glob
W=os.path.dirname(os.path.dirname(os.path.abspath(__file__)));Z=os.path.join(W,'Resources','Dinge')
def bild(srgb,typ,klar,rand):return f"""TextureImporter:
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: {srgb}
    linearTexture: 0
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: {8 if not klar else 1}
    mipBias: 0
    wrapU: {rand}
    wrapV: {rand}
    wrapW: {rand}
  nPOTScale: 0
  alphaUsage: 1
  alphaIsTransparency: {klar}
  textureType: {typ}
  textureShape: 1
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 2
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
"""
def schreiben():
    n=0
    for p in glob.glob(Z+'/**/*',recursive=True):
        if not os.path.isfile(p) or p.endswith('.meta'):continue
        r=os.path.relpath(p,Z).replace(os.sep,'/');b=os.path.basename(p)
        kopf=f"fileFormatVersion: 2\nguid: {hashlib.md5(('aschflut/ding/'+r).encode()).hexdigest()}\n"
        k=("TextScriptImporter:\n  externalObjects: {}\n" if b.endswith('.bytes') else bild(1,0,1,1) if b=='bild.png' else bild(1,0,0,1) if b.startswith('farbe') else bild(0,1,0,1) if b.startswith('relief') else bild(0,0,0,1))
        open(p+'.meta','w',encoding='utf-8',newline='\n').write(kopf+k);n+=1
    print(n,'Importregeln');return n
if __name__=='__main__':schreiben()
