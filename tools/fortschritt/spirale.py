"""Rechnet die Ausrüstungsspirale (O37) durch: vier Spielweisen von Stufe 1 bis zum Endstand, mit festem Startwert.

Aufruf: python -X utf8 tools/fortschritt/spirale.py [--laeufe 60] [--csv ORDNER] [--abgleich]
Werte der Gegenstände, Fundraten, Splitter und Preise stammen aus dem Spiel (Quelle jeweils dahinter).
ANNAHMEN über das Tempo echter Spieler stehen in TEMPO und sind am Spiel nicht gemessen.
Rückgabe 1, wenn eine der Zielregeln verletzt ist. --abgleich vergleicht REGELN mit Spiel/Gegenstandsstufe.cs.
"""
import argparse, csv, math, random, re, statistics as st, sys
from concurrent.futures import ProcessPoolExecutor
from collections import Counter
from pathlib import Path

SAAT = 20261223
PLAETZE = 5                       # Gewand, Armreif, Stiefel, Amulett, Ring; dazu als sechster Platz das Relikt vom Boss
RANG = (36, 37, 22, 5)            # Beutearten.ErsatzErstelle, Ränge 1 bis 4
RANG_AB = (1, 1, 3, 6)            # Beutearten.RangMindestLevel
ZERLEGT = (1, 2, 4, 7, 13, 16)    # Fund.werte
UPPREIS = (5, 9, 16)              # Fund.Preis, dazu Rang-2

REGELN = dict(
    HoechstStufe=26,              # 20 aus der Welt, darüber nur mit Flutstahl und Glockenkern
    StaubJeRang=(0, 0, 1, 2, 3, 4),   # Staub beim Zerlegen
    StaubGrund=1, StaubTeiler=4,  # Staub je Schritt bis 20: Grund + Zielstufe/Teiler
    StaubOben=30,                 # Staub je Schritt über 20
    StahlStufen=(2, 2, 3, 3, 4, 4),   # Flutstahl für 21..26
    KernStufen=(0, 0, 0, 0, 0, 1),    # Glockenkern für 21..26
    Rueckstand=3,                 # ab so vielen Stufen Rückstand: ein Schritt kostet 1 Staub, Zerlegen gibt doppelt und mindestens 1
    StaubJeEisen=8,
    StahlEisen=1, StahlJagd=1, StahlSplitter=10, StahlBeruf=3, StahlMeister=8,   # ab dieser Schmiedstufe zwei Stück je Gang
    KernStahl=2, KernJagd=1, KernSplitter=20, KernBeruf=8,   # KernJagd: je eines der drei seltenen Jagdstoffe
    StahlLohn=15, KernLohn=60,    # so viel nimmt der Schmied, wenn die eigene Schmiedstufe nicht reicht
    BossStahl=1,                  # Weltboss, nur auf Höchststufe
    VerliesStahl=(2, 3, 4), VerliesHub=(1, 2, 3), VerliesLegende=(50, 65, 80),            # normal, heroisch, Herausforderung
    RaidStahl=4, RaidKern=2, RaidHub=4,
    SplitterTeiler=2,             # O79: auf Höchststufe gibt ein zerlegter Fund nur den halben Grundwert, die Verstärkung zählt ganz
)
# O79, Splitterlicht der Siedlung (Bereich wirtschaft): 40 Splitter für 30 Minuten Spielzeit, freiwillig, erst auf Stufe 20
LICHT = dict(preis=40, dauer=.5, rest=200)
TEMPO = dict(                     # ANNAHMEN je Stunde dieser Tätigkeit
    stunden20=35.,                # Vorgabe: 30 bis 40 Stunden bis Stufe 20
    # kaempfe wie in stufentempo.py: ein Viertel des gemessenen Prüfspielers
    kaempfe=102, elite=4, boss=1., jagdgold=35,
    auftraggold=70, auftragsplitter=15, auftragteil=.7,
    verlies=2., raid=.5, raidabstand=10.,     # ein Raid je 10 Spielstunden
    eisen=2.5, handwerkgold=110, auktionteil=.8,
)
FUNDRATE = .15                   # Magie.Besiegt, gewöhnliche Gegner (bis O60: .361 bei angenommenen 45 Kämpfen je Stunde)
EISEN, JAGD = 38, 30              # Warenbuch Grundpreis; Jagdstoff vorsichtig doppelt so teuer wie am Markt (5 bis 17)
# Anteile der Spielzeit; raid zählt erst auf Stufe 20
WEGE = {
    "Alleinspieler": dict(jagd=.65, auftrag=.30, handwerk=.05),
    "Gruppe":        dict(jagd=.35, auftrag=.20, verlies=.35, raid=.10),
    "Handwerker":    dict(jagd=.12, auftrag=.18, handwerk=.70),
    "Wiedereinsteiger": dict(jagd=.55, auftrag=.30, verlies=.10, handwerk=.05),
}


def einheit(rang, stufe):         # Fahrt.Wuerfle: Grundwert vor Zufall und Eigenschaft
    return 1.74+.54*rang+.418*(stufe-1)


def mittelwert(w):
    w = list(w); return sum(w)/len(w)


def gs(rang, stufe, up):          # Gegenstandsstufe im Spiel
    return math.floor(10*einheit(rang, stufe)*(1+.218*up)+.5)


class Lauf:
    def __init__(s, weg, saat, regeln=REGELN, stufe=1, teile=None, anteile=None):
        s.r, s.w = regeln, random.Random(saat)
        s.anteil = anteile or WEGE[weg]
        s.level, s.zeit, s.xp = stufe, 0., 0.
        s.teil = list(teile or [(0, 1, 0), None, (0, 1, 0), None, None, None])     # Rang, Stufe, Verstärkung
        s.hoechst = [t[1] if t else 0 for t in s.teil]
        s.gold, s.splitter, s.staub, s.stahl, s.kern, s.eisen = 40, 0, 0, 0, 0, 0.
        s.jagd = 0; s.beruf = 0.; s.raidzeit = 0.; s.offen = Counter(); s.verlauf = []
        s.erreicht = {}; s.herkunft = Counter(); s.licht = 0.

    def mittel(s): return mittelwert(gs(*t) if t else 0 for t in s.teil)
    def stufen(s): return mittelwert(t[1] if t else 0 for t in s.teil)
    def rueckstand(s): return s.level-mittelwert(min(20, h) for h in s.hoechst) >= s.r["Rueckstand"]

    def haeufig(s, was, rate):     # Bruchteile sammeln, kein Zufall in der Anzahl
        s.offen[was] += rate; n = int(s.offen[was]+1e-9); s.offen[was] -= n; return n

    def relikt(s):                 # jeder Boss gibt eins; besser ist nur die höhere Stufe
        neu, alt = (5, s.level, 0), s.teil[5]
        if alt is None or alt[1] < s.level: s.teil[5], weg = neu, alt; s.hoechst[5] = max(s.hoechst[5], s.level)
        else: weg = neu
        if weg: s.splitter += ZERLEGT[5]+3*weg[2]; s.staub += s.r["StaubJeRang"][5]

    def fund(s, rang=None, hub=0):
        if rang is None:
            g = [x if s.level >= ab else 0 for x, ab in zip(RANG, RANG_AB)]
            rang = 1+s.w.choices(range(4), g)[0]
        i, stufe = s.w.randrange(PLAETZE), s.level+(hub if s.level == 20 else 0)
        neu, alt = (rang, stufe, 0), s.teil[i]
        # verglichen wird bei gleicher Verstärkung, die ist billig nachzuholen; Rang zählt auch über die Zahl der Zeilen
        wert = lambda t: einheit(t[0], t[1])*(1+.669*((1, 2, 3, 3, 4, 4)[t[0]]-1))
        if alt is None or wert(neu) > wert(alt):
            s.teil[i] = neu; s.hoechst[i] = max(s.hoechst[i], stufe); weg = alt
        else: weg = neu
        if weg:
            g = ZERLEGT[weg[0]]; s.splitter += (max(1, g//s.r["SplitterTeiler"]) if s.level == 20 else g)+3*weg[2]
            n = s.r["StaubJeRang"][weg[0]]; s.staub += max(1, 2*n) if s.rueckstand() else n

    def kosten(s, i):
        rang, t, up = s.teil[i]; ziel = t+1
        if ziel > (s.r["HoechstStufe"] if s.level == 20 else s.level): return None
        if ziel <= 20: staub, stahl, kern = s.r["StaubGrund"]+ziel//s.r["StaubTeiler"], 0, 0
        else: staub, stahl, kern = s.r["StaubOben"], s.r["StahlStufen"][ziel-21], s.r["KernStufen"][ziel-21]
        if ziel <= s.hoechst[i]: stahl = kern = 0      # an diesem Platz schon einmal geschafft
        if s.rueckstand() and ziel <= 20: staub = 1
        return staub, stahl, kern

    def schmiede(s):
        while True:                # Verstärken +1 bis +3 mit Splittern, wie heute im Spiel
            k = [(UPPREIS[t[2]]+max(0, t[0]-2), i) for i, t in enumerate(s.teil) if t and t[2] < 3 and (t[2] < 1 or t[1] >= s.level-3)]
            if not k or min(k)[0] > s.splitter: break
            p, i = min(k); r, t, u = s.teil[i]; s.splitter -= p; s.teil[i] = (r, t, u+1)
        while True:                # Nachschmieden, niedrigste Stufe zuerst
            k = sorted((t[1], i) for i, t in enumerate(s.teil) if t and s.kosten(i))
            if not k: break
            i = k[0][1]; staub, stahl, kern = s.kosten(i)
            while s.staub < staub and s.eisenweg(): s.staub += s.r["StaubJeEisen"]
            while s.kern < kern and s.kernweg(): pass
            while s.stahl < stahl and s.stahlweg(): pass
            if s.staub < staub or s.stahl < stahl or s.kern < kern: break
            s.staub -= staub; s.stahl -= stahl; s.kern -= kern
            r, t, u = s.teil[i]; s.teil[i] = (r, t+1, u); s.hoechst[i] = max(s.hoechst[i], t+1)

    def eisenweg(s, n=1, rest=40):
        while s.eisen < n:
            if s.gold < EISEN+rest: return False
            s.gold -= EISEN; s.eisen += 1
        s.eisen -= n; return True

    def jagdweg(s, n, rest=40):
        while s.jagd < n:
            if s.gold < JAGD+rest: return False
            s.gold -= JAGD; s.jagd += 1
        s.jagd -= n; return True

    def stahlweg(s):
        r = s.r
        lohn = 0 if 1+s.beruf//20 >= r["StahlBeruf"] else r["StahlLohn"]
        if s.splitter < r["StahlSplitter"] or s.gold+EISEN*int(s.eisen)+JAGD*s.jagd < EISEN*r["StahlEisen"]+JAGD*r["StahlJagd"]+40+lohn: return False
        if not s.eisenweg(r["StahlEisen"]): return False
        if not s.jagdweg(r["StahlJagd"]): s.eisen += r["StahlEisen"]; return False
        s.gold -= lohn; s.splitter -= r["StahlSplitter"]; n = 2 if 1+s.beruf//20 >= r["StahlMeister"] else 1; s.stahl += n; s.beruf += 0 if lohn else 10; s.herkunft["Stahl Handwerk"] += n; return True

    def kernweg(s):
        r = s.r
        lohn = 0 if 1+s.beruf//20 >= r["KernBeruf"] else r["KernLohn"]
        if s.splitter < r["KernSplitter"] or s.gold < lohn+40: return False
        while s.stahl < r["KernStahl"]:
            if not s.stahlweg(): return False
        if s.splitter < r["KernSplitter"] or not s.jagdweg(3*r["KernJagd"], lohn+40): return False
        s.gold -= lohn; s.splitter -= r["KernSplitter"]; s.stahl -= r["KernStahl"]; s.kern += 1; s.beruf += 0 if lohn else 10; s.herkunft["Kern Handwerk"] += 1
        return True

    def schritt(s, dt=.25):
        T, a, h = TEMPO, dict(s.anteil), s.haeufig
        oben = s.level == 20
        if a.get("raid") and not oben: a["jagd"] = a.get("jagd", 0)+a.pop("raid")
        j = a.get("jagd", 0)*dt
        n, e, b = h("k", j*T["kaempfe"]), h("e", j*T["elite"]), h("b", j*T["boss"])
        s.splitter += sum(s.w.random() >= .5 for _ in range(n))+5*e+12*b        # Magie.Besiegt
        for _ in range(n):
            if s.w.random() < FUNDRATE: s.fund()
        for _ in range(e): s.fund(3)
        for _ in range(b):
            s.relikt(); s.fund(4); s.fund(3); s.jagd += 3
            if oben: s.stahl += s.r["BossStahl"]; s.herkunft["Stahl Weltboss"] += 1
        s.jagd += e; s.gold += h("jg", j*T["jagdgold"])
        x = a.get("auftrag", 0)*dt
        s.gold += h("ag", x*T["auftraggold"]); s.splitter += h("as", x*T["auftragsplitter"])
        for _ in range(h("at", x*T["auftragteil"])): s.fund(3)
        d = a.get("verlies", 0)*dt
        for _ in range(h("v", d*T["verlies"])):
            grad = 0 if s.stufen() < 22 else 1 if s.stufen() < 24 else 2
            s.fund(4 if s.w.random()*100 < s.r["VerliesLegende"][grad] else 3, s.r["VerliesHub"][grad]); s.gold += 12*(100, 130, 170)[grad]//100; s.splitter += 15
            if oben: s.stahl += s.r["VerliesStahl"][grad]; s.herkunft["Stahl Verlies"] += s.r["VerliesStahl"][grad]
        if a.get("raid") and oben and s.zeit-s.raidzeit >= T["raidabstand"]:
            s.raidzeit = s.zeit; s.fund(4, s.r["RaidHub"]); s.fund(4, s.r["RaidHub"])
            s.stahl += s.r["RaidStahl"]; s.kern += s.r["RaidKern"]; s.herkunft["Kern Raid"] += s.r["RaidKern"]
        w = a.get("handwerk", 0)*dt
        s.eisen += w*T["eisen"]; s.gold += h("hg", w*T["handwerkgold"]); s.beruf = min(380, s.beruf+w*20)
        for _ in range(h("ha", w*T["auktionteil"])): s.fund(3)      # eigenes Werkstück, Rang Episch
        s.schmiede()
        if oben and s.zeit >= s.licht and s.splitter > LICHT["rest"]: s.splitter -= LICHT["preis"]; s.licht = s.zeit+LICHT["dauer"]
        s.zeit += dt
        if s.level < 20:
            bedarf = [85+42*l for l in range(1, 20)]                # Chronik.Grenze, auf die Vorgabezeit gestreckt
            s.xp += sum(bedarf)/T["stunden20"]*dt
            while s.level < 20 and s.xp >= bedarf[s.level-1]: s.xp -= bedarf[s.level-1]; s.level += 1
        for z in (20, 22, 24, 26):
            if s.stufen() >= z: s.erreicht.setdefault(z, s.zeit)
        s.verlauf.append((s.zeit, s.level, s.mittel(), s.stufen(), s.gold, s.splitter, s.staub, s.stahl, s.kern))

    def laufe(s, stunden):
        while s.zeit < stunden: s.schritt()
        return s


def median(ls, f): return st.median(f(l) for l in ls)


def reihe(auftrag, laeufe):
    weg, stunden, k = auftrag; return [Lauf(weg, SAAT+i, **k).laufe(stunden) for i in range(laeufe)]


def abgleich():
    t = (Path(__file__).resolve().parents[2]/"Spiel/Gegenstandsstufe.cs").read_text("utf-8")
    schlecht = 0
    for k, v in REGELN.items():
        m = re.search(r"\b"+k+r"\s*=\s*(\{[^}]*\}|-?\d+)", t)
        ist = None if not m else tuple(int(x) for x in m[1][1:-1].split(",")) if m[1][0] == "{" else int(m[1])
        if ist != v: schlecht += 1; print(f"ABWEICHUNG {k}: Rechnung {v}, Spiel {ist}")
    print(f"Abgleich mit dem Spiel: {len(REGELN)-schlecht}/{len(REGELN)} Werte gleich")
    return schlecht


def main():
    p = argparse.ArgumentParser(); p.add_argument("--laeufe", type=int, default=60); p.add_argument("--csv"); p.add_argument("--abgleich", action="store_true")
    o = p.parse_args(); fehler = []
    if o.abgleich: return 1 if abgleich() else 0
    def soll(ok, was):
        print(("ok    " if ok else "FEHL  ")+was)
        if not ok: fehler.append(was)
    ENDE = 160
    # Wiedereinsteiger: Stufe 14, altes schlichtes und magisches Zeug von Stufe 6
    alt = [(1, 6, 0), (0, 5, 0), (1, 6, 1), None, (1, 4, 0), None]
    plan = {w: (w, ENDE, {}) for w in WEGE}
    plan["Wiedereinsteiger"] = ("Wiedereinsteiger", ENDE, dict(stufe=14, teile=alt))
    for n, r in (("Rückkehr mit Regel", 3), ("Rückkehr ohne Regel", 99)):
        plan[n] = ("Wiedereinsteiger", 6, dict(stufe=14, teile=alt, anteile=dict(auftrag=.7, handwerk=.3), regeln={**REGELN, "Rueckstand": r}))
    plan["nur jagd"] = ("Alleinspieler", ENDE, dict(anteile=dict(jagd=1.)))
    for x in ("handwerk", "verlies", "auftrag"): plan["mit "+x] = ("Alleinspieler", ENDE, dict(anteile={"jagd": .6, x: .4}))
    with ProcessPoolExecutor(4) as pool: alles = dict(zip(plan, pool.map(reihe, plan.values(), [o.laeufe]*len(plan))))
    alle = {w: alles[w] for w in WEGE}
    print(f"{'Weg':17}{'Std':>5}{'Stufe':>6}{'GS':>6}{'Teile':>7}{'Gold':>7}{'Splitter':>9}{'Staub':>7}{'Stahl':>6}{'Kern':>5}")
    for w, ls in alle.items():
        for z in (2, 5, 10, 20, 35, 50, 80, 120, 160):
            v = [st.median(l.verlauf[int(z*4)-1][k] for l in ls) for k in range(9)]
            print(f"{w:17}{z:5}{v[1]:6.0f}{v[2]:6.0f}{v[3]:7.1f}{v[4]:7.0f}{v[5]:9.0f}{v[6]:7.0f}{v[7]:6.0f}{v[8]:5.0f}")
    zeit = {w: {z: median(ls, lambda l: l.erreicht.get(z, 999)) for z in (20, 22, 24, 26)} for w, ls in alle.items()}
    print("\nStunden bis alle sechs Plätze im Mittel auf 20, 22, 24, 26 stehen (999 = nicht erreicht)")
    for w, z in zeit.items(): print(f"{w:17}", *(f"{x:7.1f}" for x in z.values()))
    print("Herkunft auf dem Weg, Mittel je Lauf:")
    for w, ls in alle.items():
        c = sum((l.herkunft for l in ls), Counter()); print(f"{w:17}", ", ".join(f"{k} {n/len(ls):.0f}" for k, n in sorted(c.items())))
    if o.csv:
        ziel = Path(o.csv); ziel.mkdir(parents=True, exist_ok=True)
        with open(ziel/"verlauf.csv", "w", newline="", encoding="utf-8") as f:
            c = csv.writer(f, delimiter=";"); c.writerow("weg stunde stufe gegenstandsstufe teilestufe gold splitter staub stahl kern".split())
            for w, ls in alle.items():
                for i in range(3, ENDE*4, 4): c.writerow([w]+[round(st.median(l.verlauf[i][k] for l in ls), 1) for k in range(9)])
    print()
    drei = ("Alleinspieler", "Gruppe", "Handwerker")
    for h in (10, 20, 35, 80):
        v = [median(alle[w], lambda l: l.verlauf[h*4-1][2]) for w in drei]
        soll(min(v) >= .85*max(v), f"nach {h} h liegen alle drei Wege höchstens 15 % auseinander ({', '.join(f'{x:.0f}' for x in v)})")
    soll(zeit["Handwerker"][26] <= 1.35*zeit["Gruppe"][26], f"Handwerk erreicht den Endstand ohne Raid in höchstens 135 % der Zeit ({zeit['Handwerker'][26]:.0f} zu {zeit['Gruppe'][26]:.0f} h)")
    soll(zeit["Gruppe"][26] <= 1.35*zeit["Handwerker"][26], "Handwerk ist nicht Pflicht: Gruppe höchstens 135 % der Handwerkszeit")
    soll(zeit["Alleinspieler"][26] <= 2*min(zeit[w][26] for w in drei), f"allein ohne Verlies und Raid höchstens doppelt so lang ({zeit['Alleinspieler'][26]:.0f} h)")
    soll(all(z[26] >= 45 for w, z in zeit.items() if w in drei), "Endstand nicht vor 10 Stunden auf Höchststufe")
    # Aufholen: Zeit, bis der Rückkehrer 90 % der gleichaltrigen Gruppe hat
    ziel = median(alle["Alleinspieler"], lambda l: next(v[2] for v in l.verlauf if v[1] == 14))
    auf = median(alle["Wiedereinsteiger"], lambda l: next(v[0] for v in l.verlauf if v[2] >= .9*ziel))
    soll(auf <= 4, f"Wiedereinsteiger (Stufe 14, Zeug von 6) nach {auf:.2f} h bei 90 % der Gleichaltrigen ({ziel:.0f})")
    # Der Bonus darf nicht das Einzige sein, was trägt, und muss doch wirken
    # Wer jagt, holt über Funde auf. Die Regel ist für Rückkehrer, die kaum Funde bekommen.
    s0, s1 = (mittelwert(l.verlauf[7][3] for l in alles[x]) for x in ("Rückkehr ohne Regel", "Rückkehr mit Regel"))
    soll(s1 >= s0+1.5, f"Aufholregel hilft ohne Jagd: Teile nach 2 h im Mittel Stufe {s1:.1f} statt {s0:.1f}")
    # Kein Weg ist nutzlos: jede Tätigkeit zusätzlich zur Jagd bringt schneller voran als nur Jagd
    nur = median(alles["nur jagd"], lambda l: l.erreicht.get(24, 999))
    for t in ("handwerk", "verlies", "auftrag"):
        z = median(alles["mit "+t], lambda l: l.erreicht.get(24, 999))
        soll(z <= 1.05*nur, f"{t} ist nicht nutzlos: 24 nach {z:.0f} h, nur Jagd {nur:.0f} h")
    # Abstand im Kampf auf Höchststufe: Teile auf 20 gegen Teile auf 26, beide +3
    def kampf(t): f = einheit(4, t)*1.654; return (28+19*3.59+f*2.1*1.669)*(197+19*21+f*9*1.669)
    soll(kampf(26)/kampf(20) <= 1.35, f"Endstand gegen frische Höchststufe: Kraft mal Leben +{100*(kampf(26)/kampf(20)-1):.0f} %")
    bedarf = 6*(REGELN["HoechstStufe"]-20)*REGELN["StaubOben"]
    for w in alle:
        m = median(alle[w], lambda l: max(v[6] for v in l.verlauf if v[3] < 25.9 or v[0] < 1))
        soll(m <= bedarf/2, f"{w}: Staubvorrat vor dem Endstand höchstens {m:.0f}, weniger als die Hälfte des Bedarfs von 20 auf 26 ({bedarf})")
    for w in drei:                 # O79: Splitter behalten auf Höchststufe einen Nutzen
        z = median(alle[w], lambda l: (l.verlauf[ENDE*4-1][5]-l.verlauf[80*4-1][5])/(ENDE-80))
        soll(z <= 25, f"{w}: Splittervorrat wächst nach 80 h höchstens 25 je Stunde ({z:.0f})")
    print("\nErgebnis:", "alle Zielregeln erfüllt" if not fehler else f"{len(fehler)} verletzt"); return bool(fehler)


if __name__ == "__main__": sys.exit(main())
