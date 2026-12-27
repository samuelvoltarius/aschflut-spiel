"""Baut Kellerwasser.shader und die zwei Shader des Mühlenausgangs als kleines Unity-Paket für Versuche (nach dem Muster von tools/flutshader.py von foto-sprung).
kellerpaket.py            Paket nach Pruefung/haeuser-arbeit/kellerwasser.paket; im Spiel mit --kellershader PFAD laden (Buehne/Kellerwasser.cs).
Eigenes Projekt Unity-kellershader. Startet nur, wenn platz.py frei meldet, und wartet nicht. Das Paket ersetzt keinen Unity-Bau."""
import sys,shutil,subprocess,time,re
from pathlib import Path
Q=Path(__file__).resolve().parents[2];Z=Q.parents[3];U=Z/'Unity-kellershader';ziel=Z/'Pruefung/haeuser-arbeit/kellerwasser.paket'
if subprocess.run([sys.executable,'-X','utf8',str(Z/'Werkzeug/platz.py'),'--erstes']).returncode:sys.exit('kein Platz')
if not U.exists():
    (U/'Assets/Editor').mkdir(parents=True);shutil.copytree(Z/'Unity-foto/ProjectSettings',U/'ProjectSettings');(U/'Packages').mkdir()
    (U/'Packages/manifest.json').write_text('{"dependencies":{"com.unity.modules.assetbundle":"1.0.0"}}')
(U/'Assets/Editor/Paket.cs').write_text('''using UnityEditor;using UnityEngine;using System.IO;
public static class Paket{public static void Bauen(){Directory.CreateDirectory("Aus");
 var m=BuildPipeline.BuildAssetBundles("Aus",new[]{new AssetBundleBuild{assetBundleName="kellerwasser",assetNames=Directory.GetFiles("Assets/Shader","*.shader")}},BuildAssetBundleOptions.ForceRebuildAssetBundle,BuildTarget.StandaloneWindows64);
 Debug.Log("PAKET "+(m!=null?"fertig":"gescheitert"));EditorApplication.Exit(m!=null?0:3);}}
''','utf-8')
sh=U/'Assets/Shader';sh.mkdir(exist_ok=True)
for a in [Q/f'Resources/Shader/{n}.shader' for n in ('Kellerwasser','Ausgangsblick','Ausgangsstrahl')]+list((Q/'Resources/Shader').glob('*.cginc')):shutil.copyfile(a,sh/a.name)
log=Z/'Pruefung/haeuser-arbeit/kellerpaket.log';t=time.time()
c=subprocess.run([r'C:\Program Files\Unity\Hub\Editor\6000.6.4f1\Editor\Unity.exe','-batchmode','-nographics','-projectPath',str(U),'-executeMethod','Paket.Bauen','-logFile',str(log)],timeout=1500).returncode
z=log.read_text('utf-8',errors='replace').splitlines();print('Code',c,round(time.time()-t),'s')
print('\n'.join(dict.fromkeys(l[:300] for l in z if re.search(r'Shader error|Shader warning|error CS|Exception|^PAKET',l))))
if c or any('Shader error' in l for l in z):sys.exit('PAKET UNBRAUCHBAR')
shutil.copyfile(U/'Aus/kellerwasser',ziel);print(ziel,ziel.stat().st_size//1000,'kB')
