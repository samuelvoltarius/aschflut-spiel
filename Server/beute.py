"""Beute nach dem Kampf (Z64): eigener Anteil für alle Beteiligten, Einzelstücke gelost oder nach Bedarf verteilt.

Wer berechtigt ist, steht beim Fall des Gegners fest und liegt dauerhaft in SQLite. Abmelden, Neustart oder das
Verlassen der Gruppe ändert daran nichts. Ein Einzelstück entsteht erst mit seiner Zuteilung, in derselben
Buchung, die das Los schließt: Es kann deshalb weder doppelt vorkommen noch zwischen zwei Besitzern verschwinden.
Was nicht in die Tasche passt, wartet mit sichtbarer Frist bei der Post und zieht danach ins Lager.
"""
from __future__ import annotations
import random
import time
from kern import TRAGLAST, WAREN, ladung, pruefe, zahl
import besitz
import stufen
from schmiede import Schmiede
from besitz import Buchung, LAGERLAST, LAGERPLAETZE, SELTENHEIT, TASCHENPLAETZE, VORLAGEN, WARENNAME, anzahl, bezeichnung, lagerlast

ANTEIL = 6             # so viel Schaden, Heilung oder Schutz braucht ein eigener Anteil
REICHWEITE = 18.
GOLD, XP = 4, stufen.EP["Gegner"]
FORT = 300             # Sekunden Weltzeit: Wer im Kampf die Verbindung verliert, behält seinen Anteil
WAHLZEIT = 120
ABHOLZEIT = 7*86400
VERLIES_EP, NOCHMAL_EP, AUFTRAG_EP = stufen.EP["Verlies"], stufen.EP["VerliesNochmal"], stufen.EP["Auftrag"]
VOLLE_SIEGE = 3         # so viele Siege je Kalendertag geben volle EP
VERLIES_GOLD = 12   # Grad normal; heroisch und Herausforderung nach stufen.VERLIES_GRAD (O86).
CHANCE, SPAETESTENS = .10, 15   # Einzelstück je Gegner; nach 14 Nieten sicher
REGELN = ("persoenlich", "bedarf")
WAHL = ("bedarf", "zweitbedarf", "verzicht")
RANG = {"bedarf":0, "zweitbedarf":1, None:2, "verzicht":3}   # ohne Antwort vor ausdrücklichem Verzicht

SCHEMA = """
CREATE TABLE IF NOT EXISTS beutelos (
    id INTEGER PRIMARY KEY AUTOINCREMENT, vorlage TEXT NOT NULL,
    guete INTEGER NOT NULL CHECK(guete BETWEEN 0 AND 5), stufe INTEGER NOT NULL,
    quelle TEXT NOT NULL, frist INTEGER NOT NULL,
    gewinner INTEGER REFERENCES akteur(id), stueck INTEGER REFERENCES stueck(id),
    fertig INTEGER NOT NULL DEFAULT 0 CHECK(fertig IN (0,1)));
CREATE INDEX IF NOT EXISTS beuteoffen ON beutelos(fertig,frist);
CREATE TABLE IF NOT EXISTS beutestimme (
    los INTEGER NOT NULL REFERENCES beutelos(id), held INTEGER NOT NULL REFERENCES akteur(id),
    wurf INTEGER NOT NULL, wahl TEXT CHECK(wahl IN ('bedarf','zweitbedarf','verzicht')), PRIMARY KEY(los,held));
CREATE TABLE IF NOT EXISTS beutepech (gegner INTEGER PRIMARY KEY, nieten INTEGER NOT NULL);
"""
besitz.TABELLEN += ["beutelos", "beutestimme", "beutepech"]


def wert(guete, stufe):
    """Wie Spirale.Einheit im Spiel (Spiel/Gegenstandsstufe.cs)."""
    return 1.74+.54*guete+.418*(stufe-1)


class Beute:
    def __init__(self, w, kampf):
        self.w, self.kampf = w, kampf
        self.db = w.buch.db
        self.uhr = time.time
        self.zufall = random.SystemRandom()
        self.fort = {}      # Figur -> (Weltzeit, x, z) beim Verlust der Verbindung mitten im Kampf
        self.naechste = 0.
        besitz.anlegen(self.db)
        besitz.anlegen(self.db, SCHEMA)
        w.beute = self
        self.schmiede = Schmiede(w)
        w.module.append(self)
        w.aktionen.update(beuteWahl=self.waehlen, gruppeBeute=self.regel)

    def figuren(self): return {}
    def sichern(self): pass

    def jetzt(self):
        post = getattr(self.w, "post", None)
        return post.jetzt() if post else int(self.uhr())

    # ---- Wer gehört dazu?
    def neustart(self):
        """Nach einem Neustart ist jede Verbindung weg. Offene Beiträge gelten wie eine Unterbrechung gerade eben."""
        for m in self.kampf.menge.values():
            for i in m.beitraege:
                self.fort[int(i)] = (self.w.zeit, m.x, m.z)

    def beitritt(self, h):
        self.fort.pop(h.id, None)

    def abgang(self, h):
        if any(str(h.id) in m.beitraege for m in self.kampf.menge.values()):
            self.fort[h.id] = (self.w.zeit, h.x, h.z)

    def berechtigt(self, v):
        r = []
        for i, k in v.beitraege.items():
            i = int(i)
            f = self.w.held.get(i)
            if k<ANTEIL:
                continue
            if f is not None:
                if f.duel:
                    continue
                x, z = f.x, f.z
            else:
                zeit, x, z = self.fort.get(i, (None, 0, 0))
                if zeit is None or self.w.zeit-zeit>FORT*1_000_000 or self.entfernt(i):
                    continue
            if (x-v.x)**2+(z-v.z)**2<=REICHWEITE**2:
                r.append(i)
        return sorted(r)

    def entfernt(self, i):
        return bool(self.db.execute("SELECT 1 FROM entfernt WHERE held=?", (i,)).fetchone())

    # ---- Der Gegner fällt. Alles in einer Buchung.
    def jagd(self, h, v, anfrage, antwort):
        mit = self.berechtigt(v)
        v.beitraege.clear()
        meldungen, los = {}, None
        ep, gold = XP*v.art.mal, GOLD*v.art.mal
        try:
            with Buchung(self.w) as b:
                self.kampf.sichern()
                for i in mit:
                    k = b.held(i)
                    vorher = k.stufe
                    k.gold += gold
                    k.xp += ep
                    k.stufe = self.kampf.stufe(k.xp)
                    f = self.w.held.get(i)
                    if f is not None:
                        b.erledigt.append(lambda f=f, k=k:(setattr(f, "xp", k.xp), setattr(f, "stufe", k.stufe)))
                    meldungen[i] = f"Gemeinsame Jagd. {ep} EP, {gold} Münzen und 1 Erz."
                    if not self.geben(b, i, waren=[("erz", 1)]):
                        meldungen[i] += " Tasche voll: Das Erz liegt sieben Tage bei der Post."
                    if v.art.stark==2:
                        meldungen[i] += self.schmiede.leittier(b, i, v.id, self.jetzt()//86400, vorher)
                if mit:
                    los = self.fund(b, v, mit, meldungen)
                    geschichte = getattr(self.w, "geschichte", None)
                    for i, t in (geschichte.sieg(b, v, mit) if geschichte else {}).items():
                        meldungen[i] += t
                # Fallen und Künste mit mehreren Treffern haben keinen eigenen Befehl je Gegner; der Beleg zählt dann abwärts.
                nr = b.beleg(h.id, "jagd", dict(ziel=v.id, runde=v.runde, teilnehmer=mit, los=los), meldungen, nr=anfrage and anfrage["nr"])
                if anfrage:
                    self.w.buch.quittieren(nr, [(h.id, anfrage, antwort)], {})
        except Exception:
            # Der Gegner ist im Speicher schon gefallen. Wie bei Welt.buchen: nichts davon nachträglich schreiben.
            self.w.gesperrt = True
            raise
        self.w.aenderung.add(h.id)
        for i, t in meldungen.items():
            if i in self.w.held:
                self.w.sag(self.w.held[i], "meldung", text=t)
        for i in mit:
            self.zeigen(i)

    def lernen(self, b, i, ep):
        """EP in einer Buchung. Angemeldete Figuren sehen sie erst nach dem Festschreiben."""
        k, f = b.held(i), self.w.held.get(i)
        k.xp += ep
        k.stufe = self.kampf.stufe(k.xp)
        if f is not None:
            b.erledigt.append(lambda:(setattr(f, "xp", k.xp), setattr(f, "stufe", k.stufe)))

    def verlies(self, b, i, grad, tag):
        """Lohn eines Siegs im Verlies für eine Figur. Volle EP für die ersten Siege des Kalendertags, Stück und volle Münzen nur beim ersten."""
        alt = b.db.execute("SELECT tag,siege FROM muehlentag WHERE held=?", (i,)).fetchone()
        siege = 1 if alt is None or alt[0]<tag else alt[1]+1
        voll = siege==1
        k = b.held(i)
        ep, gold = VERLIES_EP if siege<=VOLLE_SIEGE else NOCHMAL_EP, VERLIES_GOLD if voll else GOLD
        b.db.execute("INSERT INTO muehlentag VALUES(?,?,?) ON CONFLICT(held) DO UPDATE SET tag=max(tag,excluded.tag),siege=excluded.siege", (i, tag, siege))
        ep, gold, erz = stufen.verlies(grad, ep), stufen.verlies(grad, gold), stufen.VERLIES_ERZ[grad]
        vorher = k.stufe      # Das Stück richtet sich nach der Stufe, mit der gekämpft wurde.
        k.gold += gold
        self.lernen(b, i, ep)
        platz = self.geben(b, i, waren=[("erz", erz)])
        t = f"Die Mühle ist bezwungen. {ep} EP, {gold} Münzen und {erz} Erz."
        if voll:
            vorlage = self.zufall.choice(sorted(VORLAGEN))
            guete, teilestufe = stufen.verlies_stueck(grad, vorher, self.zufall.random())
            stueck = b.db.execute("INSERT INTO stueck(vorlage,guete,stufe,besitzer,ort) VALUES(?,?,?,?,'post')", (vorlage, guete, teilestufe, i)).lastrowid
            self.schmiede.erreicht(b, i, vorlage, teilestufe)
            platz = self.geben(b, i, stueck=stueck) and platz
            t += f" Dazu: {bezeichnung(vorlage)} ({SELTENHEIT[guete]})."
        else:
            t += " Das Stück und die vollen Münzen gibt es einmal am Tag."
        if siege<=VOLLE_SIEGE:
            t += self.schmiede.verlies(b, i, grad, vorher)
        return t+("" if platz else " Was nicht in die Tasche passte, liegt sieben Tage bei der Post.")

    def geben(self, b, i, *, waren=(), stueck=None):
        """In die Tasche, sonst zur Post. Sagt, ob alles in die Tasche passte."""
        passt = ladung(b.held(i).beutel)+sum(WAREN[w]*n for w, n in waren)<=TRAGLAST
        if stueck is not None:
            passt = passt and anzahl(b.db, i, "tasche")<TASCHENPLAETZE
        post = getattr(self.w, "post", None)
        if passt:
            for w, n in waren:
                b.ware(i, "tasche", w, n)
            if stueck is not None:
                b.legen(stueck, i, "tasche")
        elif post:
            post.einwerfen(b, "beute", i, "Deine Beute", "Deine Tasche war voll. Nach Ablauf der Frist liegt alles in deinem Lager.",
                           waren=waren, stuecke=() if stueck is None else (stueck,), frist=ABHOLZEIT)
        else:
            for w, n in waren:
                b.ware(i, "lager", w, n)
            if stueck is not None:
                b.legen(stueck, i, "lager")
        return passt

    # ---- Einzelstück
    def fund(self, b, v, mit, meldungen):
        r = b.db.execute("SELECT nieten FROM beutepech WHERE gegner=?", (v.id,)).fetchone()
        nieten = r[0] if r else 0
        faellt = nieten+1>=SPAETESTENS or self.zufall.random()<CHANCE
        b.db.execute("INSERT INTO beutepech VALUES(?,?) ON CONFLICT(gegner) DO UPDATE SET nieten=excluded.nieten",
                     (v.id, 0 if faellt else nieten+1))
        if not faellt:
            return None
        guete = self.zufall.choices((1, 2, 3), (60, 32, 8))[0]
        # Erst wird unter allen Beteiligten gelost. Hat die Gruppe der gelosten Figur vorher „nach Bedarf“ vereinbart,
        # entscheidet diese Gruppe unter ihren Beteiligten. So verliert niemand außerhalb der Gruppe seine Aussicht.
        i = self.zufall.choice(mit)
        g = getattr(self.w, "gruppen", None)
        kreis = [i]
        if g and g.regel.get(i)=="bedarf":
            kreis = [j for j in mit if j==i or j in g.partner.get(i, ())]
        los = b.db.execute("INSERT INTO beutelos(vorlage,guete,stufe,quelle,frist) VALUES(?,?,?,?,?)",
                           (self.zufall.choice(sorted(VORLAGEN)), guete, max(1, v.stufe), f"gegner {v.id} runde {v.runde}",
                            self.jetzt()+WAHLZEIT)).lastrowid
        # Die Würfe fallen jetzt und bleiben bis zum Ende verborgen. Späteres Verbinden würfelt nicht neu.
        b.db.executemany("INSERT INTO beutestimme(los,held,wurf) VALUES(?,?,?)",
                         zip([los]*len(kreis), kreis, self.zufall.sample(range(1, 101), len(kreis))))
        if len(kreis)==1:
            self.zuteilen(b, los, meldungen)
        return los

    def zuteilen(self, b, los, meldungen):
        """Schließt das Los und legt das Stück genau einmal an."""
        l = b.db.execute("SELECT * FROM beutelos WHERE id=? AND fertig=0", (los,)).fetchone()
        pruefe(l, "Dieses Los ist schon entschieden.")
        alle = [s for s in b.db.execute("SELECT * FROM beutestimme WHERE los=?", (los,)).fetchall() if not self.entfernt(s["held"])]
        if not alle:
            b.db.execute("UPDATE beutelos SET fertig=1 WHERE id=?", (los,))
            return None
        s = min(alle, key=lambda s:(RANG[s["wahl"]], -s["wurf"]))
        i = s["held"]
        stueck = b.db.execute("INSERT INTO stueck(vorlage,guete,stufe,besitzer,ort) VALUES(?,?,?,?,'post')",
                              (l["vorlage"], l["guete"], l["stufe"], i)).lastrowid
        b.db.execute("UPDATE beutelos SET fertig=1,gewinner=?,stueck=? WHERE id=?", (i, stueck, los))
        self.schmiede.erreicht(b, i, l["vorlage"], l["stufe"])
        platz = self.geben(b, i, stueck=stueck)
        name = f"{bezeichnung(l['vorlage'])} ({SELTENHEIT[l['guete']]})"
        for x in alle:
            j = x["held"]
            if j==i:
                t = f"Du erhältst: {name}."+("" if platz else " Tasche voll: Das Stück liegt sieben Tage bei der Post.")
            else:
                t = f"{name} geht an {b.held(i).name}. Wurf {s['wurf']}, deiner {x['wurf']}."
            meldungen[j] = (meldungen[j]+" " if j in meldungen else "")+t
        return i

    def abschliessen(self, b, los):
        """Eigener Beleg für die Zuteilung, unabhängig vom letzten Befehl."""
        m = {}
        i = self.zuteilen(b, los, m)
        if i is not None:
            b.beleg(i, "beute", dict(los=los), m)
            b.erledigt.append(lambda:[(self.w.sag(self.w.held[j], "meldung", text=t), self.w.sag(self.w.held[j], "beuteende", los=los))
                                      for j, t in m.items() if j in self.w.held])

    # ---- Befehle
    def darf_bedarf(self, held, l):
        """Bedarf nur, wenn das Stück besser ist als alles Eigene für denselben Platz."""
        fach = VORLAGEN[l["vorlage"]][1]
        return not any(VORLAGEN[s["vorlage"]][1]==fach and wert(s["guete"], s["stufe"])>=wert(l["guete"], l["stufe"])-1e-9
                       for s in self.db.execute("SELECT vorlage,guete,stufe FROM stueck WHERE besitzer=? AND ort!='entnommen'", (held,)))

    def waehlen(self, h, d):
        los, wahl = zahl(d.get("los")), d.get("wahl")
        pruefe(type(wahl) is str and wahl in WAHL, "Bedarf, Zweitbedarf oder Verzicht wählen.")
        with Buchung(self.w) as b:
            l = b.db.execute("""SELECT l.*,s.wahl FROM beutelos l JOIN beutestimme s ON s.los=l.id
                                WHERE l.id=? AND s.held=? AND l.fertig=0 AND l.frist>?""", (los, h.id, self.jetzt())).fetchone()
            pruefe(l, "Dieses Los ist schon entschieden.")
            pruefe(l["wahl"] is None, "Deine Wahl steht schon fest.")
            pruefe(wahl!="bedarf" or self.darf_bedarf(h.id, l), "Du hast für diesen Platz schon etwas Gleichwertiges. Wähle Zweitbedarf oder Verzicht.")
            b.db.execute("UPDATE beutestimme SET wahl=? WHERE los=? AND held=?", (wahl, los, h.id))
            antwort = {"bedarf":"Bedarf angemeldet.", "zweitbedarf":"Zweitbedarf angemeldet.", "verzicht":"Verzichtet."}[wahl]
            nr = b.beleg(h.id, "beuteWahl", dict(los=los, wahl=wahl), nr=d["nr"])
            self.w.buch.quittieren(nr, [(h.id, d, antwort)], {})
            if not b.db.execute("SELECT 1 FROM beutestimme WHERE los=? AND wahl IS NULL", (los,)).fetchone():
                self.abschliessen(b, los)
        return antwort

    def regel(self, h, d):
        """Die Leitung vereinbart vorab, wie Einzelstücke verteilt werden. Nie mitten im Kampf."""
        art, g = d.get("art"), self.w.gruppen
        pruefe(type(art) is str and art in REGELN, "Persönliche Beute oder nach Bedarf wählen.")
        mit = g.partner.get(h.id, ())
        pruefe(mit, "Du bist in keiner Gruppe.")
        pruefe(mit[0]==h.id, "Nur die Gruppenleitung legt die Verteilung fest.")
        pruefe(not any(str(i) in m.beitraege for i in mit for m in self.kampf.menge.values()), "Erst den Kampf beenden, dann die Verteilung ändern.")
        for i in mit:
            g.regel[i] = art
            g.stand(self.w.held[i])
            self.w.sag(self.w.held[i], "meldung", text="Einzelstücke werden in der Gruppe "+("nach Bedarf verteilt." if art=="bedarf" else "persönlich verlost."))
        return "Verteilung festgelegt."

    # ---- Anzeige und Fristen
    def zeigen(self, held):
        h = self.w.held.get(held)
        if h is None:
            return
        for l in self.db.execute("""SELECT l.*,s.wahl FROM beutelos l JOIN beutestimme s ON s.los=l.id
                                    WHERE s.held=? AND l.fertig=0 AND l.frist>? ORDER BY l.id""", (held, self.jetzt())).fetchall():
            name, fach, _ = VORLAGEN[l["vorlage"]]
            self.w.sag(h, "beute", los=l["id"], vorlage=l["vorlage"], name=name, fach=besitz.FAECHER[fach], guete=l["guete"],
                       seltenheit=SELTENHEIT[l["guete"]], stufe=l["stufe"], rest=l["frist"]-self.jetzt(), wahl=l["wahl"] or "",
                       bedarf=self.darf_bedarf(held, l))

    def stand(self, h):
        self.zeigen(h.id)

    def tick(self, dt):
        if self.w.heute<self.naechste:
            return
        self.naechste = self.w.heute+1.
        self.faellig()

    def faellig(self):
        for i, in self.db.execute("SELECT id FROM beutelos WHERE fertig=0 AND frist<=? ORDER BY id LIMIT 50", (self.jetzt(),)).fetchall():
            with Buchung(self.w) as b:
                self.abschliessen(b, i)

    def einlagern(self, b, s):
        """Abholfrist vorbei: ins Lager, soweit es passt. Sonst wartet die Sendung weiter, verloren geht nichts."""
        i, held = s["id"], s["an"]
        waren = b.db.execute("SELECT ware,menge FROM anhang WHERE sendung=?", (i,)).fetchall()
        stuecke = [r[0] for r in b.db.execute("SELECT id FROM stueck WHERE ort='post' AND bezug=?", (i,))]
        if (lagerlast(b.db, held)+sum(WAREN[w]*n for w, n in waren)>LAGERLAST or anzahl(b.db, held, "lager")+len(stuecke)>LAGERPLAETZE):
            b.db.execute("UPDATE sendung SET frist=? WHERE id=?", (self.jetzt()+ABHOLZEIT, i))
            return False
        for w, n in waren:
            b.ware(held, "lager", w, n)
        for x in stuecke:
            b.legen(x, held, "lager")
        b.db.execute("UPDATE sendung SET abgeholt=1,gelesen=1,weg=1 WHERE id=?", (i,))
        teile = [f"{n} {WARENNAME[w]}" for w, n in waren]+[bezeichnung(b.db.execute("SELECT vorlage FROM stueck WHERE id=?", (x,)).fetchone()[0]) for x in stuecke]
        b.beleg(held, "beutefrist", dict(sendung=i, waren=[list(x) for x in waren], stuecke=stuecke), {held:"Aus der Post ins Lager: "+", ".join(teile)+"."})
        return True
