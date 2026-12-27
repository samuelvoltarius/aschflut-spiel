"""Wartet vor einem Blender-Start, solange die Messpause gilt (Z/Werkzeug/messpause.py).
Zwischen zwei Messläufen fehlt MESSPAUSE.txt kurz: erst weiter, wenn sie 65 s lang weg ist."""
import sys,time
sys.path.insert(0,'D:/Aschflut/Werkzeug')
import messpause
def frisch():
    """Im Notizordner hat sich gerade etwas geändert, vielleicht ist die Datei eben erst verschwunden."""
    try:return 0<=time.time()-messpause.DATEI.parent.stat().st_mtime<65
    except OSError:return False
gemeldet=False;frei=None
while True:
    if messpause.aktiv():
        frei=None
        if not gemeldet:print('Messpause, warte',file=sys.stderr,flush=True);gemeldet=True
    else:
        if not gemeldet and not frisch():break
        frei=frei or time.time()
        if time.time()-frei>=65:break
    time.sleep(5)
