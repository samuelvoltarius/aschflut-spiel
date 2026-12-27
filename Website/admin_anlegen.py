"""Legt das erste Konto mit Administration an. Das Kennwort tippst du selbst, es erscheint nirgends.

python Website/admin_anlegen.py
"""
import argparse
import getpass
import secrets
import sys
from pathlib import Path
HIER = Path(__file__).resolve().parent
sys.path.insert(0, str(HIER))
from konten import Konten, Nein, kennwort_pruefen, mail_pruefen, verschluesseln  # noqa: E402

a = argparse.ArgumentParser()
a.add_argument("--daten", type=Path, default=HIER/"daten")
k = Konten(a.parse_args().daten)
if k.eins("SELECT 1 FROM recht WHERE rolle='administration'"):
    sys.exit("Es gibt schon ein Konto mit Administration. Weitere Rechte vergibt es auf der Website unter Verwaltung, Konten.")
try:
    mail = mail_pruefen(input("E-Mail: "))
    da = k.eins("SELECT id FROM konto WHERE mail=?", mail)
    if da:
        sys.exit("Diese Adresse hat schon ein Konto. Bitte eine andere nehmen.")
    eins = kennwort_pruefen(getpass.getpass("Kennwort (bleibt unsichtbar): "), mail)
    if eins!=getpass.getpass("Noch einmal: "):
        sys.exit("Die beiden Eingaben sind verschieden. Es wurde nichts angelegt.")
except Nein as e:
    sys.exit(str(e))
i = secrets.token_hex(16)
wert = verschluesseln(eins)
with k.block():
    k.db.execute("INSERT INTO konto(id,mail,kennwort,bestaetigt,angelegt) VALUES(?,?,?,1,?)", (i, mail, wert, k.jetzt()))
    k.db.execute("INSERT INTO recht VALUES(?,'administration',?,'befehl')", (i, k.jetzt()))
k.protokollieren("befehl", "administration", "erstesAdminkonto", i, "Angelegt am Rechner des Betreibers", "erledigt")
print("Angelegt. Melde dich auf der Website an. Dort richtest du zuerst die zweite Stufe ein, vorher bleibt die Verwaltung zu.")
