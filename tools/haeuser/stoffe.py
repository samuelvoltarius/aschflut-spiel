"""Schreibt stoffe.json (Materialliste im Format der Natur-Session). python stoffe.py"""
import json,os
Z=r'D:/Aschflut/Unity-hdrp/Modelle/haeuser'
f=lambda n,**k:dict(textur=n,name=n,art='fest',texturen=[f'{n}_c',f'{n}_n',f'{n}_m'],**k)
J={'haus_holz':f('haus_holz',relief=1.0),'haus_stein':f('haus_stein',relief=1.0),'haus_klein':f('haus_klein',relief=1.0,deckung=.4,doppelseitig=True,leuchten='haus_klein_e'),'haus_stadt':f('haus_stadt',relief=1.0),'haus_platz':f('haus_platz',relief=1.0),'haus_spuren':f('haus_spuren',relief=1.0,deckung=.45,leuchten='haus_spuren_e'),'haus_glas':f('haus_glas',relief=1.0,leuchten='haus_glas_e')}
T=os.listdir(Z+'/Texturen')
for s in J.values():
    s['dateien']=[next(t for t in T if t.rsplit('.',1)[0]==x) for x in s['texturen']+([s['leuchten']] if 'leuchten' in s else [])]
json.dump(J,open(Z+'/stoffe.json','w',encoding='utf-8'),ensure_ascii=False,indent=1);print('STOFFE',{k:v['dateien'] for k,v in J.items()})
