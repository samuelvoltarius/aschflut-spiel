"""Gilden: gründen, einladen, Ränge, Nachfolge, auflösen. Der Name geht durch dieselbe Prüfung wie Figurennamen und ist einmalig.

Eine Figur gehört höchstens einer Gilde an. Jede Gilde hat genau eine Leitung; geht sie ungeplant, rückt jemand nach.
"""
from __future__ import annotations
from kern import pruefe, zahl
import besitz

RAENGE = ("mitglied", "vertretung", "leitung")
HOECHSTENS = 100       # Startwerte
OFFENE = 30            # Einladungen je Gilde
FRIST = 7*86400
GRUENDUNGSPAUSE = 86400    # Sonst ließen sich mit einer Figur beliebig viele Namen belegen.

SCHEMA = """
CREATE TABLE IF NOT EXISTS gilde (id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT NOT NULL, seit INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS gildenmitglied (
    held INTEGER PRIMARY KEY REFERENCES akteur(id), gilde INTEGER NOT NULL REFERENCES gilde(id), rang INTEGER NOT NULL CHECK(rang BETWEEN 0 AND 2), seit INTEGER NOT NULL);
CREATE INDEX IF NOT EXISTS gildenliste ON gildenmitglied(gilde);
CREATE UNIQUE INDEX IF NOT EXISTS eine_gildenleitung ON gildenmitglied(gilde) WHERE rang=2;
CREATE TABLE IF NOT EXISTS gildenruf (
    gilde INTEGER NOT NULL REFERENCES gilde(id), held INTEGER NOT NULL REFERENCES akteur(id), von INTEGER NOT NULL REFERENCES akteur(id),
    bis INTEGER NOT NULL, offen INTEGER NOT NULL CHECK(offen IN (0,1)), PRIMARY KEY(gilde,held));
CREATE INDEX IF NOT EXISTS gildenrufheld ON gildenruf(held);
CREATE TABLE IF NOT EXISTS gildengruendung (held INTEGER PRIMARY KEY REFERENCES akteur(id), zeit INTEGER NOT NULL);
"""
besitz.TABELLEN += ["gilde", "gildenmitglied", "gildenruf", "gildengruendung"]


class Gilden:
    def __init__(self, w, post, verwaltung, chat, freunde):
        self.w, self.post, self.v, self.chat, self.f = w, post, verwaltung, chat, freunde
        self.db = w.buch.db
        besitz.anlegen(self.db, SCHEMA)
        self.kennt = set()
        self.sichtbar = set()
        self.naechste = self.putzen = 0
        w.gilden = self
        w.schild = dict(self.db.execute("SELECT m.held,g.name FROM gildenmitglied m JOIN gilde g ON g.id=m.gilde").fetchall())
        w.module.append(self)
        w.aktionen.update({k:self.befehl for k in ("gilde", "gildeGruenden", "gildeEinladen", "gildeAntwort", "gildeVerlassen", "gildeEntlassen", "gildeRang", "gildeAufloesen")})

    def figuren(self): return {}
    def beitritt(self, h): pass
    def sichern(self): pass
    def abgang(self, h): self.kennt.discard(h.id)

    def stand(self, h):
        if h.id not in self.kennt:
            self.lage(h)

    def tick(self, dt):
        t = self.w.heute
        if t<self.naechste:
            return
        self.naechste = t+2
        jetzt = {i for i in self.w.held if i not in self.w.unsichtbar and i in self.w.schild}
        for i in jetzt^self.sichtbar:
            m = self.mitglied(i)
            if m:
                weg = self.chat.versteckt(i)
                for j in self.liste(m["gilde"]):
                    if j!=i and j in self.kennt and j in self.w.held and j not in weg:
                        self.w.sag(self.w.held[j], "gildenmitglied", id=i, name=self.chat.name(i), da=i in jetzt)
        self.sichtbar = jetzt
        if t>=self.putzen:
            self.putzen = t+3600
            with besitz.Buchung(self.w) as b:
                b.db.execute("DELETE FROM gildenruf WHERE bis<=?", (self.post.jetzt(),))
                b.db.execute("DELETE FROM gildengruendung WHERE zeit<=?", (self.post.jetzt()-GRUENDUNGSPAUSE,))
                for i, in b.db.execute("SELECT held FROM gildenmitglied WHERE held IN (SELECT held FROM entfernt)").fetchall():
                    self.austreten(b, i)

    # Auskunft
    def mitglied(self, held):
        r = self.db.execute("SELECT m.*,g.name FROM gildenmitglied m JOIN gilde g ON g.id=m.gilde WHERE m.held=?", (held,)).fetchone()
        return dict(r) if r else None

    def liste(self, gilde):
        return [r[0] for r in self.db.execute("SELECT held FROM gildenmitglied WHERE gilde=? ORDER BY rang DESC,seit,held", (gilde,))]

    def hoerer(self, held):
        """Mitglieder im Spiel ohne die Figur selbst. Nichts, wenn sie zu keiner Gilde gehört."""
        m = self.mitglied(held)
        return m and [i for i in self.liste(m["gilde"]) if i!=held and i in self.w.held]

    def lage(self, h):
        self.kennt.add(h.id)
        m, t, taub, weg = self.mitglied(h.id), self.post.jetzt(), self.chat.taub(h.id), self.chat.versteckt(h.id)
        bild, offen = [], []
        if m:
            for i, rang in self.db.execute("SELECT held,rang FROM gildenmitglied WHERE gilde=? ORDER BY rang DESC,seit,held", (m["gilde"],)).fetchall():
                bild.append(dict(self.f.kurz(i), rang=RAENGE[rang], da=i==h.id or i in self.w.held and i not in self.w.unsichtbar and i not in taub))
            if m["rang"]:
                offen = [dict(id=i, name=self.chat.name(i)) for i, in self.db.execute("SELECT held FROM gildenruf WHERE gilde=? AND bis>? ORDER BY held", (m["gilde"], t)).fetchall()]
        rufe = [dict(gilde=g, name=n, von=v, vonName=self.chat.name(v)) for g, n, v in self.db.execute(
            "SELECT r.gilde,g.name,r.von FROM gildenruf r JOIN gilde g ON g.id=r.gilde WHERE r.held=? AND r.offen=1 AND r.bis>? ORDER BY r.bis DESC", (h.id, t)).fetchall() if v not in weg]
        self.w.sag(h, "gilde", id=m["gilde"] if m else 0, name=m["name"] if m else "", rang=RAENGE[m["rang"]] if m else "", hoechstens=HOECHSTENS,
                   mitglieder=bild, eingeladen=offen, einladungen=rufe, raenge=list(RAENGE))

    # Befehle aus dem Spiel
    def befehl(self, h, d):
        typ = d["typ"]
        if typ=="gilde":
            self.lage(h)
            return "Gilde übermittelt."
        if typ=="gildeEinladen":
            self.f.bremse(h)
        tat = {"gildeGruenden":self.gruenden, "gildeEinladen":self.einladen, "gildeAntwort":self.antworten, "gildeVerlassen":self.verlassen,
               "gildeEntlassen":self.entlassen, "gildeRang":self.rang, "gildeAufloesen":self.aufloesen}[typ]
        return self.chat._buchen(h, d, lambda b:tat(b, h, d))

    def zeigen(self, b, *wem):
        """Nach dem Festschreiben: Namensschilder und offene Listen auf den neuen Stand bringen."""
        def fertig():
            for i in dict.fromkeys(wem):
                m = self.mitglied(i)
                if m:
                    self.w.schild[i] = m["name"]
                else:
                    self.w.schild.pop(i, None)
                    self.sichtbar.discard(i)
                if i in self.kennt and i in self.w.held:
                    self.lage(self.w.held[i])
        b.erledigt.append(fertig)

    def mein(self, h, rang=0):
        m = self.mitglied(h.id)
        pruefe(m, "Du gehörst zu keiner Gilde.")
        pruefe(m["rang"]>=rang, "Das darf nur die Leitung." if rang==2 else "Das dürfen nur Leitung und Vertretung.")
        return m

    def ziel(self, m, held):
        z = self.mitglied(zahl(held))
        pruefe(z and z["gilde"]==m["gilde"], "Diese Figur gehört nicht zu deiner Gilde.")
        return z

    def gruenden(self, b, h, d):
        pruefe(not self.mitglied(h.id), "Du gehörst schon zu einer Gilde.")
        t, kreis = self.post.jetzt(), self.chat.kreis(h.id)
        frage = ",".join("?"*len(kreis))
        pruefe(not b.db.execute(f"SELECT 1 FROM gildengruendung WHERE held IN ({frage}) AND zeit>?", (*kreis, t-GRUENDUNGSPAUSE)).fetchone(),
               "Du hast vor Kurzem eine Gilde gegründet. Die nächste geht nach einem Tag.")
        g = b.db.execute("INSERT INTO gilde(name,seit) VALUES('',?)", (t,)).lastrowid
        name = self.v.namen.belegen(d.get("name"), g, "gilde")
        b.db.execute("UPDATE gilde SET name=? WHERE id=?", (name, g))
        b.db.execute("INSERT INTO gildenmitglied VALUES(?,?,2,?)", (h.id, g, t))
        b.db.execute("INSERT OR REPLACE INTO gildengruendung VALUES(?,?)", (h.id, t))
        self.zeigen(b, h.id)
        return f"Die Gilde {name} ist gegründet."

    def einladen(self, b, h, d):
        m, an, t = self.mein(h, 1), self.post.empfaenger(d.get("name")), self.post.jetzt()
        z = self.mitglied(an)
        pruefe(not z or z["gilde"]!=m["gilde"], "Diese Figur gehört schon zu deiner Gilde.")
        pruefe(not z, "Diese Figur gehört schon zu einer anderen Gilde.")
        # Auch nach einer Ablehnung: Wer einlädt, erfährt nur, dass die Einladung noch läuft.
        pruefe(not b.db.execute("SELECT 1 FROM gildenruf WHERE gilde=? AND held=? AND bis>?", (m["gilde"], an, t)).fetchone(), "Diese Figur ist schon eingeladen.")
        pruefe(len(self.liste(m["gilde"]))<HOECHSTENS, "Die Gilde ist voll.")
        pruefe(b.db.execute("SELECT count(*) FROM gildenruf WHERE gilde=? AND bis>?", (m["gilde"], t)).fetchone()[0]<OFFENE, "Zu viele offene Einladungen. Sie laufen nach sieben Tagen ab.")
        b.db.execute("INSERT OR REPLACE INTO gildenruf VALUES(?,?,?,?,1)", (m["gilde"], an, h.id, t+FRIST))
        self.zeigen(b, h.id, *(() if h.id in self.chat.versteckt(an) else (an,)))
        return f"Einladung an {self.chat.name(an)} verschickt."

    def antworten(self, b, h, d):
        g, ja, t = zahl(d.get("gilde")), d.get("ja"), self.post.jetzt()
        pruefe(type(ja) is bool, "Annehmen oder ablehnen wählen.")
        r = b.db.execute("SELECT g.name FROM gildenruf r JOIN gilde g ON g.id=r.gilde WHERE r.gilde=? AND r.held=? AND r.offen=1 AND r.bis>?", (g, h.id, t)).fetchone()
        pruefe(r, "Diese Einladung gibt es nicht mehr.")
        if not ja:
            b.db.execute("UPDATE gildenruf SET offen=0 WHERE gilde=? AND held=?", (g, h.id))
            self.zeigen(b, h.id)
            return "Abgelehnt. Die Gilde erfährt es nicht."
        pruefe(not self.mitglied(h.id), "Du gehörst schon zu einer Gilde.")
        alle = self.liste(g)
        pruefe(len(alle)<HOECHSTENS, "Die Gilde ist voll.")
        b.db.execute("INSERT INTO gildenmitglied VALUES(?,?,0,?)", (h.id, g, t))
        b.db.execute("DELETE FROM gildenruf WHERE gilde=? AND held=?", (g, h.id))
        self.zeigen(b, h.id, *alle)
        return f"Du gehörst jetzt zu {r[0]}."

    def austreten(self, b, held):
        """Aus jedem Grund. Ohne Leitung rückt die höchste und dienstälteste Figur nach, ohne Mitglieder endet die Gilde."""
        m = self.mitglied(held)
        if not m:
            return
        b.db.execute("DELETE FROM gildenmitglied WHERE held=?", (held,))
        rest = self.liste(m["gilde"])
        if not rest:
            self._ende(b, m["gilde"])
        elif m["rang"]==2:
            da = [i for i in rest if not b.db.execute("SELECT 1 FROM entfernt WHERE held=?", (i,)).fetchone()]
            b.db.execute("UPDATE gildenmitglied SET rang=2 WHERE held=?", ((da or rest)[0],))
        self.zeigen(b, held, *rest)

    def _ende(self, b, g):
        b.db.execute("DELETE FROM gildenruf WHERE gilde=?", (g,))
        b.db.execute("DELETE FROM gildenmitglied WHERE gilde=?", (g,))
        b.db.execute("DELETE FROM gilde WHERE id=?", (g,))
        self.v.namen.ruhen(g, "gilde")

    def verlassen(self, b, h, d):
        m = self.mein(h)
        pruefe(m["rang"]<2 or len(self.liste(m["gilde"]))==1, "Gib zuerst die Leitung ab oder löse die Gilde auf.")
        self.austreten(b, h.id)
        return f"Du hast {m['name']} verlassen."

    def entlassen(self, b, h, d):
        m = self.mein(h, 1)
        z = self.ziel(m, d.get("figur"))
        pruefe(z["rang"]<m["rang"], "Das geht nur bei Mitgliedern mit niedrigerem Rang.")
        self.austreten(b, z["held"])
        return f"{self.chat.name(z['held'])} gehört nicht mehr zur Gilde."

    def rang(self, b, h, d):
        m, neu = self.mein(h, 2), d.get("rang")
        z = self.ziel(m, d.get("figur"))
        pruefe(type(neu) is str and neu in RAENGE, "Diesen Rang gibt es nicht.")
        pruefe(z["held"]!=h.id, "Deinen eigenen Rang änderst du, indem du die Leitung abgibst.")
        n = RAENGE.index(neu)
        if n==2:
            b.db.execute("UPDATE gildenmitglied SET rang=1 WHERE held=?", (h.id,))
        b.db.execute("UPDATE gildenmitglied SET rang=? WHERE held=?", (n, z["held"]))
        self.zeigen(b, *self.liste(m["gilde"]))
        name = self.chat.name(z["held"])
        return (f"{name} leitet jetzt die Gilde.", f"{name} vertritt jetzt die Leitung.", f"{name} ist jetzt Mitglied.")[2-n]

    def aufloesen(self, b, h, d):
        m = self.mein(h, 2)
        pruefe(d.get("name")==m["name"], "Schreib zur Bestätigung den Namen der Gilde.")
        alle = self.liste(m["gilde"])
        self._ende(b, m["gilde"])
        self.zeigen(b, *alle)
        b.erledigt.append(lambda:[self.w.sag(self.w.held[i], "meldung", text=f"{m['name']} wurde aufgelöst.") for i in alle if i!=h.id and i in self.w.held])
        return f"{m['name']} ist aufgelöst."

    def vergessen(self, b, ids):
        for i in ids:
            self.austreten(b, i)
            b.db.execute("DELETE FROM gildenruf WHERE held=? OR von=?", (i, i))
            b.db.execute("DELETE FROM gildengruendung WHERE held=?", (i,))

    # Für das Team
    def leitung(self, gilde):
        r = self.db.execute("SELECT held FROM gildenmitglied WHERE gilde=? AND rang=2", (zahl(gilde),)).fetchone()
        pruefe(r, "Diese Gilde gibt es nicht.")
        return r[0]

    def uebersicht(self):
        return [dict(id=g, name=n, mitglieder=z, leitung=l, leitname=self.chat.name(l), konto=k) for g, n, z, l, k in self.db.execute(
            """SELECT g.id,g.name,(SELECT count(*) FROM gildenmitglied WHERE gilde=g.id),m.held,z.konto FROM gilde g
               JOIN gildenmitglied m ON m.gilde=g.id AND m.rang=2 LEFT JOIN zuordnung z ON z.held=m.held ORDER BY g.name COLLATE NOCASE""").fetchall()]

    def umbenennen(self, b, gilde, name, grund, wer):
        leitung = self.leitung(gilde)
        alt = self.mitglied(leitung)["name"]
        namen = self.v.namen
        namen.pruefen(name, "gilde", gilde)
        namen.ruhen(gilde, "gilde")
        neu = namen.belegen(name, gilde, "gilde")
        pruefe(neu!=alt, "So heißt die Gilde schon.")
        b.db.execute("UPDATE gilde SET name=? WHERE id=?", (neu, gilde))
        beleg = b.beleg(leitung, "verwaltung", dict(was="gildeUmbenennen", gilde=gilde, alt=alt, neu=neu, grund=grund, wer=wer))
        self.post.einwerfen(b, "brief", leitung, "Deine Gilde hat einen neuen Namen", f"„{alt}“ heißt jetzt „{neu}“. Grund: {grund}", vonname="Spielleitung", frist=30*86400)
        self.zeigen(b, *self.liste(gilde))
        return dict(was="gildeUmbenennen", gilde=gilde, alt=alt, neu=neu, beleg=beleg, name=neu)
