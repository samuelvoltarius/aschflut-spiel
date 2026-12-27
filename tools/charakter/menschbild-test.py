"""Prüft Spiel/Menschbild.cs ohne Unity und schreibt tools/charakter/menschregler.json (Liste für Blender und Server).

python -X utf8 tools/charakter/menschbild-test.py MANAGED [SPIELSTAND.json ...]
MANAGED: Ordner Aschflut_Data/Managed eines Baus, nur gelesen. Die Spielstände werden nur gelesen.
"""
import json,shutil,subprocess,sys,tempfile
from pathlib import Path
Q=Path(__file__).resolve().parents[2];Z=next(p for p in [*Q.parents,*Path(sys.argv[1]).resolve().parents] if (p/'Werkzeug/bau.py').is_file())
sys.path[:0]=[str(Z/'Werkzeug'),str(Q/'Server')]
import bau,gestalt
def main():
    managed=Path(sys.argv[1]).resolve();t=Path(tempfile.mkdtemp(prefix='menschbild-'))
    try:
        ok,n,f=bau.bau(Q,t)
        if not ok:print('\n'.join(f[:10]));return 1
        zeilen=[]
        def suche(d,wo):
            if isinstance(d,dict):
                if isinstance(d.get('inhalt'),str):suche(json.loads(d['inhalt']),wo);return
                if isinstance(d.get('hero'),int) and 'besitz' in d:zeilen.append({'wo':wo,'hero':d['hero'],'id':d.get('figurenId') or None,'gestalt':d.get('gestalt')})
                for v in d.values():suche(v,wo)
            elif isinstance(d,list):
                for v in d:suche(v,wo)
        for p in sys.argv[2:]:
            try:suche(json.loads(Path(p).read_text('utf-8-sig')),Path(p).name)
            except ValueError:print('kein JSON:',p)
        (t/'staende.txt').write_text('\n'.join(json.dumps(z,ensure_ascii=False) for z in zeilen),'utf-8')
        R=bau.SDK/'shared/Microsoft.NETCore.App';R=sorted(R.iterdir())[-1]
        for d in managed.glob('UnityEngine*.dll'):shutil.copy(d,t)
        verweise=[p for p in R.glob('*.dll') if p.name.startswith(('System','netstandard','mscorlib','Microsoft.CSharp')) and 'Native' not in p.name]+[t/'Assembly-CSharp.dll',t/'UnityEngine.CoreModule.dll']
        rsp=t/'t.rsp';rsp.write_text('\n'.join(['-nologo','-langversion:latest',f'-out:"{t/"t.dll"}"',f'"{Path(__file__).with_name("menschbild-test.cs.txt")}"']+[f'-r:"{v}"' for v in verweise]),'utf-8')
        dn=str(bau.SDK/'dotnet.exe');csc=sorted((bau.SDK/'sdk').iterdir())[-1]/'Roslyn/bincore/csc.dll'
        p=subprocess.run([dn,str(csc),'-noconfig','-nostdlib','@'+str(rsp)],capture_output=True,encoding='utf-8',errors='replace')
        if p.returncode:print(p.stdout[-3000:]);return 1
        (t/'t.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':R.name}}}))
        neu=t/'liste.json';p=subprocess.run([dn,str(t/'t.dll'),str(t/'staende.txt'),str(neu)],capture_output=True,encoding='utf-8',errors='replace');print(p.stdout+p.stderr)
        if p.returncode:return 1
        # Der Server kennt dieselben Grenzen.
        d=json.loads(neu.read_text('utf-8'));w={a['kennung'].lower():len(a['werte']) for a in d['auswahl']}
        for k,v in gestalt.AUSWAHL.items():assert w[k]==v,('Server',k,w[k],v)
        m={a['kennung'].lower():a for a in d['werte']}
        for k,(lo,hi) in gestalt.MASSE.items():assert (m[k]['von'],m[k]['bis'])==(lo,hi),('Server',k)
        ziel=Path(__file__).with_name('menschregler.json');alt=ziel.read_text('utf-8') if ziel.is_file() else None
        ziel.write_text(neu.read_text('utf-8'),'utf-8',newline='\n');print('Server stimmt überein. Liste','neu geschrieben' if alt!=neu.read_text('utf-8') else 'unverändert');return 0
    finally:shutil.rmtree(t,ignore_errors=True)
if __name__=='__main__':sys.exit(main())
