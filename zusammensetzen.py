"""Legt aus Unity-Projekt und Quellcode ein fertiges Unity-Projekt im Ordner Bauprojekt an. Aufruf: python zusammensetzen.py"""
import shutil
from pathlib import Path
W=Path(__file__).resolve().parent;Z=W/'Bauprojekt'
shutil.copytree(W/'Unity-Projekt',Z,dirs_exist_ok=True)
for o in ('Atelier','Buehne','Menues','Spiel','Resources'):shutil.copytree(W/o,Z/'Assets/Aschflut'/o,dirs_exist_ok=True)
shutil.copy2(W/'Ablauf.cs',Z/'Assets/Aschflut/Ablauf.cs')
shutil.copytree(W/'StreamingAssets',Z/'Assets/StreamingAssets',dirs_exist_ok=True)
print('Fertig:',Z)
