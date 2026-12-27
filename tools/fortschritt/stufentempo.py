"""Rechnet das Stufentempo (O60): eine Tabelle für Einzelspiel und Server, sechs Spielweisen, Vorgabe 30 bis 40 h bis Stufe 20.

Aufruf: python -X utf8 tools/fortschritt/stufentempo.py [--abgleich]
GEMESSEN: Tempo des Prüfspielers aus `normaljagd`. ANNAHME: alles in MENSCH, dazu die Anteile in WEGE.
--abgleich vergleicht TABELLE und EP mit Spiel/Stufentempo.cs und Server/stufen.py. Rückgabe 1 bei verletzter Zielregel.
"""
import random, re, statistics as st, sys
from pathlib import Path

# Bedarf von Stufe L nach L+1. Die ersten drei Schritte füllen die erste Stunde, danach wächst jeder um rund 7 %.
TABELLE = (600, 1300, 2200, 4700, 5200, 5700, 6300, 6800, 7400, 8000, 8600, 9300, 10000, 10700, 11500, 12300, 13200, 14000, 15000)
ALT = tuple(85+42*l for l in range(1, 20))
EP = dict(Gegner=32, Schuetze=52, Elite=102, Boss=155,       # wie bisher, Magie.Besiegt
          Auftrag=550, Hauptauftrag=1100, Arbeit=75, Ort=150, Verlies=1100, VerliesNochmal=150)
VERLIESGRAD = (100, 130, 170)  # Prozent auf EP und Münzen: normal, heroisch, Herausforderung (O86)
# GEMESSEN (Server/test_muehle.py, Gleichgewicht.spiele, Fünfergruppe, 5 Läufe je Grad): Sekunden je Sieg, ein Neuanfang im schwersten Grad mitgezählt
GRADZEIT = (198.4, 250.8, 329.6)
# GEMESSEN: normaljagd FS14 mit dieser Tabelle, drei Figuren von Stufe 1 bis 4: Spielzeit s, Tötungen
BOT = ((496, 62), (589, 63), (579, 63))
ANGEBOT = 6.                   # GEMESSEN (wirtschaft, kettenjahr): 0,5 Kettenaufträge je Spieltag von 300 s. Botengang, Marktbedarf, Geleit kommen dazu, ungemessen
MENSCH = dict(anteil=.25,      # ANNAHME: ein Mensch schafft ein Viertel der Kämpfe des Prüfspielers (Umsehen, Wege, Tasche)
              auftraege=9., arbeiten=58., verliese=3., orte=14., streuung=.15)
WEGE = {   # ANNAHME: Anteile der Spielzeit
    "Jäger": dict(jagd=.80, auftrag=.15, entdecken=.05),
    "Gemischt": dict(jagd=.40, auftrag=.35, arbeit=.15, entdecken=.10),
    "Aufträge": dict(jagd=.10, auftrag=.80, entdecken=.10),
    "Handwerker": dict(jagd=.05, auftrag=.20, arbeit=.70, entdecken=.05),
    "Gruppe im Verlies": dict(jagd=.30, auftrag=.25, verlies=.40, entdecken=.05),
    "Nur töten": dict(jagd=1.),
}
ORTE = 32+17                   # Bruch 32 Bezirke, dazu Meer und Mühle; jeder zählt genau einmal
JE_KAMPF = .62*32+.27*52+.07*102+.04*155


# Gegnerstufe statt Flut: je Stufe Abstand 6 %, begrenzt. Eine Flut macht Gegner rund 3 Stufen stärker (Leben +48 % zu 16,8 %).
def stufenfaktor(gegner, spieler): return max(.2, min(1.3, 1+.06*(gegner-spieler)))


def kampfrate(): return st.mean(k/t*3600 for t, k in BOT)*MENSCH["anteil"]


def lauf(anteile, saat, bedarf=TABELLE, tempo=1.):
    w = random.Random(saat); t = 0.; stufe = 1; ep = 0.; orte = 0.; an = []; quelle = {}
    dt = 1/30
    while stufe < 20 and t < 400:
        def gut(was, n): quelle[was] = quelle.get(was, 0)+n; return n
        f = max(.3, w.gauss(1, MENSCH["streuung"]))*dt*tempo
        ep += gut("Kampf", anteile.get("jagd", 0)*f*kampfrate()*JE_KAMPF)
        ep += gut("Auftrag", min(anteile.get("auftrag", 0)*f*MENSCH["auftraege"], ANGEBOT*dt)*EP["Auftrag"])
        ep += gut("Arbeit", anteile.get("arbeit", 0)*f*MENSCH["arbeiten"]*EP["Arbeit"])
        ep += gut("Verlies", anteile.get("verlies", 0)*f*MENSCH["verliese"]*EP["Verlies"])
        n = min(ORTE-orte, anteile.get("entdecken", 0)*f*MENSCH["orte"]*(3 if t < 1 else 1)); orte += n
        ep += gut("Orte", n*EP["Ort"]); t += dt
        while stufe < 20 and ep >= bedarf[stufe-1]: ep -= bedarf[stufe-1]; stufe += 1; an.append(t)
    return an, quelle


def abgleich():
    wurzel = Path(__file__).resolve().parents[2]; schlecht = 0
    for datei in ("Spiel/Stufentempo.cs", "Server/stufen.py"):
        t = (wurzel/datei).read_text("utf-8")
        m = re.search(r"(?:Bedarf|BEDARF)\s*=\s*[({]([\d,\s]+)[)}]", t)
        gleich = bool(m) and tuple(int(x) for x in m[1].split(",") if x.strip()) == TABELLE
        g = re.search(r"\b(?:VerliesGrad|VERLIES_GRAD)\s*=\s*[({]([\d,\s]+)[)}]", t); gleich = gleich and bool(g) and tuple(int(x) for x in g[1].split(",")) == VERLIESGRAD
        werte = {k: re.search(r"\b"+k+r"\s*=\s*(\d+)", t) for k in EP}
        falsch = [k for k, v in werte.items() if not v or int(v[1]) != EP[k]]
        schlecht += (not gleich)+len(falsch); print(datei, "gleich" if gleich and not falsch else f"ABWEICHUNG Tabelle {gleich}, Werte {falsch}")
    return bool(schlecht)


def main():
    if "--abgleich" in sys.argv: return abgleich()
    fehler = []
    def soll(ok, was): print(("ok    " if ok else "FEHL  ")+was); ok or fehler.append(was)
    print(f"Bedarf bis 20: neu {sum(TABELLE)}, bisher {sum(ALT)} EP; Kämpfe je Stunde: Prüfspieler {kampfrate()/MENSCH['anteil']:.0f} (gemessen), Mensch {kampfrate():.0f} (Annahme); EP je Kampf {JE_KAMPF:.0f}")
    print(f"{'Spielweise':19}"+"".join(f"{'St.'+str(z):>7}" for z in (2, 3, 4, 5, 8, 10, 15, 20))+"   Anteile der EP")
    z20 = {}
    for n, a in WEGE.items():
        l = [lauf(a, 20261223+i) for i in range(12)]; m = [st.median(x[0][i] for x in l) for i in range(19)]; z20[n] = m
        g = sum(l[0][1].values())
        print(f"{n:19}"+"".join(f"{m[z-2]:7.1f}" for z in (2, 3, 4, 5, 8, 10, 15, 20))+"   "+", ".join(f"{k} {100*v/g:.0f} %" for k, v in l[0][1].items() if v))
    alt = lauf(WEGE["Gemischt"], 1, ALT)[0][-1]; print(f"Alte Tabelle, gemischt gespielt: Stufe 20 nach {alt:.1f} h")
    print()
    for n, m in z20.items(): soll(30 <= m[18] <= 40, f"{n}: Stufe 20 nach {m[18]:.1f} h (30 bis 40)")
    soll(all(m[2] <= 1.1 for m in z20.values()), f"drei Aufstiege in rund einer Stunde, spätestens nach {max(m[2] for m in z20.values()):.2f} h")
    soll(max(m[18] for m in z20.values()) <= 1.3*min(m[18] for m in z20.values()), "keine Spielweise mehr als 30 % langsamer als die schnellste")
    soll(z20["Nur töten"][18] >= .97*min(m[18] for m in z20.values()), "nur töten ist nicht der schnellste Weg")
    soll(all(b > a for a, b in zip(TABELLE, TABELLE[1:])), "jede Stufe braucht mehr als die vorige")
    ruf = MENSCH["verliese"]; je = []
    for anlauf in (0, 8):          # ANNAHME: Minuten Anlauf je Lauf, normal 20 min insgesamt; der Kampf wird länger wie gemessen
        for g in range(3):
            MENSCH["verliese"] = 60/(anlauf+(20-anlauf)*GRADZEIT[g]/GRADZEIT[0])*VERLIESGRAD[g]/100
            je.append((anlauf, g, MENSCH["verliese"]*EP["Verlies"], st.median(lauf(WEGE["Gruppe im Verlies"], 1+i)[0][-1] for i in range(12))))
    MENSCH["verliese"] = ruf
    for a, g, e, h in je: print(f"Verlies Grad {g}, {a} min Anlauf: {e:.0f} EP je Stunde, Stufe 20 nach {h:.1f} h")
    soll(all(je[i][2] < je[i+g][2] for i in (0, 3) for g in (1, 2)), "schwerere Grade lohnen je Stunde mehr als normal")
    soll(all(30 <= x[3] <= 40 for x in je), "jeder Grad bleibt bei 30 bis 40 h")
    n = WEGE["Gemischt"]["jagd"]*kampfrate()*z20["Gemischt"][18]
    print(f"Ohne Wiederkehr der Gegner: gemischt {n:.0f} Kämpfe bis 20, das wären {n/62:.0f} Fluten zu 62 Gegnern. Darum kehren gewöhnliche Gegner wieder.")
    print("EP je Gegner bei Abstand -10/-5/0/+3/+5 Stufen:", ", ".join(f"{stufenfaktor(10+d, 10):.2f}" for d in (-10, -5, 0, 3, 5)))
    print("Unsicherheit der Annahme: Stufe 20 nach", ", ".join(f"{lauf(WEGE['Gemischt'], 1, tempo=f)[0][-1]:.0f} h bei Tempo {f:g}" for f in (.8, 1.2)))
    print("\nErgebnis:", "alle Zielregeln erfüllt" if not fehler else f"{len(fehler)} verletzt"); return bool(fehler)


if __name__ == "__main__": sys.exit(main())
