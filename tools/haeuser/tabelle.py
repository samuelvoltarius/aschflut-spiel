"""Teiletabelle für das Spiel: teile.json in Unity-Achsen (x rechts, y oben, z nach innen; außen ist -z). blender -b -P tabelle.py"""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from baukasten import *;import teile
u=lambda p:[round(float(p[0]),3),round(float(p[2]),3),round(float(p[1]),3)]
def ku(k):
    r=dict(art=k['art'],mitte=u(k['mitte']),mass=u(k['mass']))
    if abs(k['dreh'])>.01:r['dreh_y']=round(-k['dreh'],2)
    if k.get('neigung'):r['neigung_x']=round(-k['neigung'],2)
    if 'rampe' in k:x0,z0,x1,z1=k['rampe'];r=dict(art='rampe',von=[round(x0,3),z0,.49],bis=[round(x1,3),z1,.49],breite=.9)
    return r
def ku2(k):
    if 'rampe' not in k:return ku(k)
    x0,z0,x1,z1=k['rampe'];x,y,z,w=k['lage'];a=math.radians(w);f=lambda px,pz:[round(x+math.cos(a)*px-math.sin(a)*.49,3),round(z+pz,3),round(y+math.sin(a)*px+math.cos(a)*.49,3)];return dict(art='rampe',von=f(x0,z0),bis=f(x1,z1),breite=.9)
def eintrag(n,d,ordner):
    st,koll,_=laden(n);co=st[0].co;e=dict(name=n,gruppe=d['gruppe'],datei=f'{ordner}/{n}.fbx',nennmass=u(d['masse']),grenzen=dict(min=u(co.min(0)),max=u(co.max(0))),dreiecke=[len(q) for q in st],stoffe=[MAT[i] for i in sorted(set(st[0].mat.tolist()))],baustoffe=d['baustoffe'],kollision=[ku(k) for k in koll])
    if d['gruppe'] in teile.AN:e['anschluss']=[dict(ort=u(o),seite=s,passt=p.split()) for o,s,p in teile.AN[d['gruppe']](d)]
    if d.get('oeffnung'):a,c,z0,z1=d['oeffnung'];e['oeffnung']=dict(links=round(a,3),rechts=round(c,3),unten=z0,oben=z1)
    for k in('text','passt','beweglich','platz','wasser'):
        if d.get(k):e['hinweis' if k=='text' else k]=d[k]
    return e
if __name__=='__main__':
    import kleinteile,haeuser,spieler,dorf,markt,stadtteile,spurteile,stadt
    J=dict(version=1,raster=dict(feld=G,halbfeld=1.,geschoss=S,knoten=2*K,sockelhoehe=.6,dachschritt=[0,1.2,1.0],hausbreiten=[4,6,8]),
     achsen='Unity: x nach rechts (von außen gesehen), y nach oben, z ins Haus. Meter. Drehung in 90-Grad-Schritten um y, positiv im Uhrzeigersinn von oben.',
     detailstufen=dict(LOD0='bis 18 m',LOD1='18 bis 45 m',LOD2='ab 45 m',klein='Fensterläden, Geländer und Möbel ab 60 m weglassen'),
     baustoffe='Einheiten Material je Teil, Startwerte zum Abstimmen mit der Wirtschaft',teile=[eintrag(n,d,'Teile') for n,d in teile.TEILE.items()])
    if '--moebel' in sys.argv or os.path.exists(os.path.join(os.path.dirname(os.path.abspath(__file__)),'moebel.py')):
        import moebel;J['moebel']=[eintrag(n,d,'Moebel') for n,d in moebel.MOEBEL.items()]
    J['kleinteile']=[eintrag(n,d,'Kleinteile') for n,d in {**kleinteile.KLEIN,**markt.MARKT}.items()];J['haeuser']=[]
    for n,d in haeuser.HAEUSER.items():
        p=f'{ARBEIT}/haus-{n}.json'
        if not os.path.exists(p):continue
        q=json.load(open(p));bs={}
        for t in q['bauplan']:
            e={**teile.TEILE,**kleinteile.KLEIN,**markt.MARKT,**moebel.MOEBEL}[t['teil']]
            for k,v in e['baustoffe'].items():bs[k]=bs.get(k,0)+v
        J['haeuser'].append(dict(name=n,gruppe='haus',hinweis=d['text'],datei=f'Haeuser/{n}.fbx',netze={k:f'Haeuser/{n}-{k}.netz.bytes' for k in('huelle','innen','mitte','weit','fern')},boden_hoehe=q.get('hub',.6),grenzen=q['grenzen'],dreiecke=q['dreiecke'],baustoffe=bs,tueren=q['tueren'],lichter=q['licht'],fenster=q.get('fenster',[]),feuer=q.get('feuer',[]),kollision=[ku2(k) for k in q['koll']],bauplan=q['bauplan']))
    json.dump(J,open(ZIEL+'/teile.json','w',encoding='utf-8'),ensure_ascii=False,indent=1);print('TABELLE',len(J['teile']),'Teile',len(J.get('moebel',[])),'Möbel',len(J['kleinteile']),'Kleinteile',len(J['haeuser']),'Häuser',flush=True)
