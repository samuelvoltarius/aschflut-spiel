"""Chat in der gemeinsamen Welt: Umgebung, Gruppe, Gilde, Flüstern. Dazu Ausblenden, Melden, Mengenbremse und ein Protokoll mit Frist.

Der Server bestimmt, wer eine Nachricht hört. Der Client schickt nur Kanal, Ziel und Text.
Das Protokoll hält fest, was gesagt wurde und wer es hörte. Es verschwindet nach der eingestellten Frist, Gemeldetes erst nach dem Vorgang.
"""
from __future__ import annotations
import json
import re
import unicodedata
from kern import Halt, abstand, pruefe, text, zahl
import besitz
from besitz import Buchung
from namen import _hart
from post import schrift

KANAELE = ("umgebung", "gruppe", "gilde", "fluestern")
WAHL = ("alle", "bekannte", "niemand")
GRUENDE = ("Beleidigung", "Belästigung", "Werbung", "Betrug", "Anderes")
LAENGE = 200
REICHWEITE = 25.       # Startwerte
VORRAT, NACHSCHUB = 5., 1/1.5   # Nachrichten auf einmal, danach je Sekunde
WIEDERHOLUNG = 20.
EMPFANG = 8.           # Höchstens so viele je Sekunde und Person: Der Dienst trennt Leitungen mit vollem Ausgang.
ANTWORTZEIT = 1800.    # So lange darf jemand antworten, den man selbst angeflüstert hat.
AUSBLENDEN_MAX = 200
UMFELD, UMFELDZEIT = 10, 900    # Zeilen vor einer gemeldeten Nachricht
# Name: (Voreinstellung, kleinster, größter Wert). Bewusst vorsichtig, die Leitung entscheidet.
REGELN = {"an":(1, 0, 1), "tage":(7, 1, 90), "kontakt":(0, 0, 1), "fremde":(0, 0, 1)}

SCHEMA = """
CREATE TABLE IF NOT EXISTS chat (
    id INTEGER PRIMARY KEY, zeit INTEGER NOT NULL, kanal TEXT NOT NULL, von INTEGER NOT NULL REFERENCES akteur(id), an TEXT NOT NULL, inhalt TEXT NOT NULL);
CREATE INDEX IF NOT EXISTS chatzeit ON chat(zeit);
CREATE TABLE IF NOT EXISTS chatmeldung (
    ticket INTEGER NOT NULL REFERENCES ticket(id), zeile INTEGER NOT NULL REFERENCES chat(id) ON DELETE CASCADE, anlass INTEGER NOT NULL, PRIMARY KEY(ticket,zeile));
CREATE INDEX IF NOT EXISTS chatgemeldet ON chatmeldung(zeile);
CREATE TABLE IF NOT EXISTS ausgeblendet (
    held INTEGER NOT NULL REFERENCES akteur(id), wen INTEGER NOT NULL REFERENCES akteur(id), PRIMARY KEY(held,wen));
CREATE INDEX IF NOT EXISTS ausgeblendetwen ON ausgeblendet(wen);
CREATE TABLE IF NOT EXISTS chatwahl (held INTEGER PRIMARY KEY REFERENCES akteur(id), fluestern TEXT NOT NULL CHECK(fluestern IN ('alle','bekannte','niemand')));
CREATE TABLE IF NOT EXISTS chatregel (name TEXT PRIMARY KEY, wert INTEGER NOT NULL);
CREATE INDEX IF NOT EXISTS zuordnungkonto ON zuordnung(konto);
"""
besitz.TABELLEN += ["ausgeblendet", "chatwahl", "chatregel"]

# Nur eindeutige Wörter. „Sau“, „Schwanz“ oder „dick“ sind im Gespräch über Tiere und Beute harmlos.
GROB = tuple(_hart(x) for x in ("Arschloch", "Hurensohn", "Wichser", "Missgeburt", "Schlampe", "Kinderficker", "Motherfuck", "Nigger", "Siegheil",
                                "Judensau", "Schwuchtel", "Asshole", "Fotze", "Faggot"))
GROBWORT = {_hart(x) for x in ("Fick", "Ficker", "Hure", "Nutte", "Kanake", "Nigga", "Cunt", "Whore", "Spast")}
KONTAKT = re.compile(r"https?:|www\.|\S@\S+\.\w|\b[\w-]+\.(?:de|com|net|org|at|ch|gg|io|me|tv|info|eu|ru|xyz|link|shop|app)\b|(?:\+|\b0)\d[\d\s/().-]{5,}\d", re.I)
NICHT_DA = "{} ist nicht zu erreichen. Flüstern geht mit Freunden, der eigenen Gruppe und mit allen, die es dir erlauben."


def einzeilig(s):
    """Eine Zeile ohne Steuerzeichen, Schreibrichtungswechsel und gestapelte Zeichen."""
    pruefe(type(s) is str, "Text erwartet.")
    s = schrift(" ".join(s.split()), LAENGE)
    folge = 0
    for c in s:
        folge = folge+1 if unicodedata.category(c) in ("Mn", "Me") else 0
        pruefe(folge<3, "Der Text enthält unzulässige Zeichen.")
    return s


def mildern(s):
    def wort(m):
        try:
            h = _hart(m[0])
        except Halt:
            return m[0]
        return "*"*len(m[0]) if h in GROBWORT or any(g in h for g in GROB) else m[0]
    return re.sub(r"[^\W_]+", wort, s)


class Chat:
    def __init__(self, w, post, verwaltung, eingriffe, tickets):
        self.w, self.post, self.v, self.e, self.t = w, post, verwaltung, eingriffe, tickets
        self.db = w.buch.db
        besitz.anlegen(self.db, SCHEMA)
        r = self.db.execute("SELECT wert FROM meta WHERE name='chatnr'").fetchone()
        # Nach einem Absturz fehlen höchstens die letzten Sekunden. Der Sprung verhindert, dass ihre Nummern neu vergeben werden.
        self.nr = r[0]+10000 if r else 0
        self.puffer = []     # Noch nicht im Protokoll, geht mit der nächsten Sicherung hinein.
        self.vorrat = {}     # Konto oder Figur -> (Rest, Zeitpunkt, letzter Text, wann)
        self.strom = {}      # Empfänger -> (Rest, Zeitpunkt)
        self.offen = {}      # (Figur, wem sie antworten darf) -> bis
        self.kennt = set()
        self.naechste = 0
        w.chat = self
        w.module.append(self)
        w.aktionen.update({k:self.befehl for k in ("chat", "chatLage", "chatWahl", "chatAusblenden", "chatMelden")})

    def figuren(self): return {}
    def beitritt(self, h): pass

    def abgang(self, h):
        self.kennt.discard(h.id)
        self.strom.pop(h.id, None)

    def stand(self, h):
        if h.id not in self.kennt:
            self.lage(h)

    def sichern(self):
        self._schreiben()
        self.puffer.clear()

    def _schreiben(self):
        self.db.executemany("INSERT OR IGNORE INTO chat VALUES(?,?,?,?,?,?)", self.puffer)
        if self.puffer:
            self.db.execute("INSERT OR REPLACE INTO meta(name,wert) VALUES('chatnr',?)", (self.nr,))

    def tick(self, dt):
        t = self.w.heute
        if t<self.naechste:
            return
        self.naechste = t+600
        self.vorrat = {k:v for k, v in self.vorrat.items() if v[1]>t-60}
        self.offen = {k:v for k, v in self.offen.items() if v>t}
        self.aufraeumen()

    def aufraeumen(self):
        """Nach der Frist weg, auch aus den freien Seiten der Datei. Gemeldetes bleibt, bis der Vorgang ebenso lange erledigt ist."""
        grenze = self.post.jetzt()-self.regel("tage")*86400
        self.db.execute("PRAGMA secure_delete=ON")
        with self.db:
            self.sichern()
            self.db.execute("""DELETE FROM chat WHERE zeit<? AND id NOT IN (SELECT m.zeile FROM chatmeldung m JOIN ticket t ON t.id=m.ticket
                               WHERE t.stand!='erledigt' OR t.geaendert>=?)""", (grenze, grenze))

    # Einstellungen
    def regel(self, name):
        r = self.db.execute("SELECT wert FROM chatregel WHERE name=?", (name,)).fetchone()
        return r[0] if r else REGELN[name][0]

    def regeln(self):
        return {k:self.regel(k) for k in REGELN}

    def regel_setzen(self, b, konto, rolle, name, wert, grund):
        self.v.darf("chatRegel", rolle)
        pruefe(type(name) is str and name in REGELN, "Diese Einstellung gibt es nicht.")
        zahl(wert, *REGELN[name][1:])
        grund = schrift(grund, 300)
        pruefe(len(grund)>=8, "Bitte den Grund so angeben, dass ihn später andere verstehen.")
        alt = self.regel(name)
        b.db.execute("INSERT OR REPLACE INTO chatregel VALUES(?,?)", (name, wert))
        self.e.protokollieren(konto, rolle, "web", "chatRegel", name, grund, f"{alt} zu {wert}")
        def fertig():
            self.naechste = 0
            for i in list(self.kennt):
                if i in self.w.held: self.lage(self.w.held[i])
        b.erledigt.append(fertig)
        return dict(name=name, alt=alt, neu=wert)

    def wahl(self, held):
        r = self.db.execute("SELECT fluestern FROM chatwahl WHERE held=?", (held,)).fetchone()
        return r[0] if r else "alle" if self.regel("fremde") else "bekannte"

    def lage(self, h):
        self.kennt.add(h.id)
        s = self.stumm(h.id)
        liste = [dict(id=i, name=self.name(i)) for i, in self.db.execute("SELECT wen FROM ausgeblendet WHERE held=? ORDER BY wen", (h.id,)).fetchall()]
        self.w.sag(h, "chatlage", an=bool(self.regel("an")), fluestern=self.wahl(h.id), ausgeblendet=liste, stumm=bool(s), stummBis=(s and s["bis"]) or 0,
                   stummGrund=s["grund"] if s else "", tage=self.regel("tage"), laenge=LAENGE, reichweite=REICHWEITE, gruende=list(GRUENDE), jetzt=self.post.jetzt())

    # Wer gehört zusammen?
    def name(self, held):
        return (self.w.held.get(held) or self.w.buch._konto(held)).name

    def kreis(self, held):
        """Alle Figuren derselben Person. Stummschaltung und Ausblenden lassen sich nicht mit der Zweitfigur umgehen."""
        k = self.t.konto_von(held)
        return [r[0] for r in self.db.execute("SELECT held FROM zuordnung WHERE konto=? ORDER BY held", (k,))] if k else [held]

    def stumm(self, held):
        return next((s for i in self.kreis(held) if (s := self.v.stumm(i))), None)

    def taub(self, von):
        """Figuren, deren Person eine Figur dieser Person ausgeblendet hat."""
        k = self.kreis(von)
        return {r[0] for r in self.db.execute(f"""SELECT DISTINCT coalesce(b.held,a.held) FROM ausgeblendet a LEFT JOIN zuordnung z ON z.held=a.held
                    LEFT JOIN zuordnung b ON b.konto=z.konto WHERE a.wen IN ({','.join('?'*len(k))})""", k)}

    def versteckt(self, von):
        """Umgekehrt: alle Figuren der Personen, die diese Person ausgeblendet hat."""
        k = self.kreis(von)
        return {j for r in self.db.execute(f"SELECT DISTINCT wen FROM ausgeblendet WHERE held IN ({','.join('?'*len(k))})", k).fetchall() for j in self.kreis(r[0])}

    def kennenlernen(self, a, b):
        """Beide dürfen sich eine Weile anflüstern."""
        self.offen[a, b] = self.offen[b, a] = self.w.heute+ANTWORTZEIT

    def bekannt(self, von, an):
        f = getattr(self.w, "freunde", None)
        return an in self.w.gruppen.partner.get(von, ()) or bool(f and f.sind(von, an)) or self.offen.get((von, an), 0)>self.w.heute

    # Mengen
    def bremse(self, h, inhalt):
        """Auch abgelehnte Nachrichten zählen, sonst ließen sich Namen und Anwesenheit durchprobieren."""
        t, k = self.w.heute, self.t.konto_von(h.id) or h.id
        rest, wann, letzter, zuletzt = self.vorrat.get(k, (VORRAT, t, None, 0.))
        rest = min(VORRAT, rest+(t-wann)*NACHSCHUB)
        self.vorrat[k] = (max(0., rest-1), t, letzter, zuletzt)
        pruefe(rest>=1, "Einen Augenblick. Das waren gerade viele Nachrichten.")
        gleich = inhalt.casefold()
        # Gemerkt wird der Text erst nach dem Senden. Nach einer Ablehnung darf man es mit demselben Text noch einmal versuchen.
        pruefe(gleich!=letzter or t-zuletzt>=WIEDERHOLUNG, "Das hast du gerade schon geschrieben.")

    def platz(self, held, immer=False):
        t = self.w.heute
        rest, wann = self.strom.get(held, (EMPFANG, t))
        rest = min(EMPFANG, rest+(t-wann)*EMPFANG)
        self.strom[held] = (max(0., rest-1) if immer or rest>=1 else rest, t)
        return immer or rest>=1

    # Befehle aus dem Spiel
    def befehl(self, h, d):
        typ = d["typ"]
        if typ=="chatLage":
            self.lage(h)
            return "Chat übermittelt."
        return {"chat":self.sagen, "chatWahl":self.waehlen, "chatAusblenden":self.ausblenden, "chatMelden":self.melden}[typ](h, d)

    def sagen(self, h, d):
        kanal, ziel = d.get("kanal"), d.get("an")
        pruefe(type(kanal) is str and kanal in KANAELE, "Diesen Kanal gibt es nicht.")
        pruefe(kanal=="fluestern" or ziel is None or ziel=="", "Ein Ziel gibt es nur beim Flüstern.")
        pruefe(self.regel("an"), "Der Chat ist gerade abgeschaltet.")
        inhalt = einzeilig(d.get("text"))
        s = self.stumm(h.id)
        pruefe(not s, "Du bist stummgeschaltet. Fragen dazu beantwortet ein Ticket."+(" Grund: "+s["grund"] if s else ""))
        self.bremse(h, inhalt)
        pruefe(self.regel("kontakt") or not KONTAKT.search(inhalt), "Links, Mailadressen und Telefonnummern gehen im Chat nicht.")
        taub, leitung = self.taub(h.id), False
        if kanal=="umgebung":
            an = [q.id for q in self.w.held.values() if q is not h and q.id not in taub and abstand(h, q)<=REICHWEITE and self.platz(q.id)]
        elif kanal=="gruppe":
            mit = self.w.gruppen.partner.get(h.id, ())
            pruefe(mit, "Du bist in keiner Gruppe.")
            an = [i for i in mit if i!=h.id and i not in taub]
            for i in an: self.platz(i, True)
        elif kanal=="gilde":
            mit = hasattr(self.w, "gilden") and self.w.gilden.hoerer(h.id)
            pruefe(type(mit) is list, "Du gehörst zu keiner Gilde.")
            an = [i for i in mit if i not in taub and self.platz(i)]
        else:
            i = self.post.empfaenger(ziel)
            pruefe(i!=h.id, "Mit dir selbst brauchst du nicht zu flüstern.")
            leitung = bool(self.e.dienst(h))  # Die Spielleitung erreicht jeden und ist als solche zu erkennen.
            wahl = self.wahl(i)
            # Abwesend, ausgeblendet und nicht erlaubt klingen gleich. Niemand erfährt so, wer ihn ausblendet.
            pruefe(i in self.w.held and i not in self.w.unsichtbar and
                   (leitung or i not in taub and wahl!="niemand" and (wahl=="alle" or self.bekannt(h.id, i))), NICHT_DA.format(self.name(i)))
            pruefe(self.platz(i, leitung), "Dort kommen gerade sehr viele Nachrichten an. Versuch es gleich noch einmal.")
            an = [i]
            self.offen[i, h.id] = self.w.heute+ANTWORTZEIT
        k = self.t.konto_von(h.id) or h.id
        self.vorrat[k] = (*self.vorrat[k][:2], inhalt.casefold(), self.w.heute)
        self.nr += 1
        self.puffer.append((self.nr, self.post.jetzt(), kanal, h.id, text(an), inhalt))
        paket = dict(id=self.nr, kanal=kanal, von=h.id, name=h.name, an=an[0] if kanal=="fluestern" else 0, anName=self.name(an[0]) if kanal=="fluestern" else "",
                     leitung=leitung, text=mildern(inhalt), zeit=self.post.jetzt())
        for i in (h.id, *an):
            self.w.sag(self.w.held[i], "chat", **paket)
        return "Gesendet."

    def _buchen(self, h, d, tat):
        with Buchung(self.w) as b:
            antwort = tat(b)
            nr = b.beleg(h.id, d["typ"], {}, nr=d["nr"])
            self.w.buch.quittieren(nr, [(h.id, d, antwort)], {})
        return antwort

    def waehlen(self, h, d):
        w = d.get("fluestern")
        pruefe(type(w) is str and w in WAHL, "Bitte wählen, wer dir flüstern darf.")
        def tat(b):
            b.db.execute("INSERT OR REPLACE INTO chatwahl VALUES(?,?)", (h.id, w))
            b.erledigt.append(lambda:self.lage(h))
            return "Gespeichert."
        return self._buchen(h, d, tat)

    def ausblenden(self, h, d):
        wen, an = zahl(d.get("figur")), d.get("an")
        pruefe(type(an) is bool, "Ausblenden oder wieder zeigen wählen.")
        def tat(b):
            if an:
                pruefe(b.db.execute("SELECT 1 FROM akteur WHERE id=? AND id NOT IN (SELECT held FROM entfernt)", (wen,)).fetchone(), "Diese Figur gibt es nicht.")
                pruefe(wen not in self.kreis(h.id), "Eigene Figuren lassen sich nicht ausblenden.")
                pruefe(b.db.execute("SELECT count(*) FROM ausgeblendet WHERE held=?", (h.id,)).fetchone()[0]<AUSBLENDEN_MAX, "Die Liste ist voll.")
                b.db.execute("INSERT OR IGNORE INTO ausgeblendet VALUES(?,?)", (h.id, wen))
            else:
                b.db.execute("DELETE FROM ausgeblendet WHERE held=? AND wen=?", (h.id, wen))
            b.erledigt.append(lambda:self.lage(h))
            if hasattr(self.w, "freunde"):
                self.w.freunde.zeigen(b, *self.kreis(wen))  # Für die andere Seite sieht es aus wie abgemeldet.
            return "Du liest von dieser Person nichts mehr." if an else "Du liest diese Person wieder."
        return self._buchen(h, d, tat)

    def melden(self, h, d):
        """Der Wortlaut kommt aus dem Protokoll des Servers. Wer meldet, kann nichts erfinden und nur melden, was bei ihm ankam."""
        i, grund = zahl(d.get("nachricht")), d.get("grund")
        pruefe(type(grund) is str and grund in GRUENDE, "Bitte wählen, was daran stört.")
        dazu = schrift(d.get("text", ""), 600, leer=True, zeilen=True)
        def tat(b):
            n = len(self.puffer)
            self._schreiben()
            b.erledigt.append(lambda:self.puffer.__delitem__(slice(n)))
            z = b.db.execute("SELECT * FROM chat WHERE id=?", (i,)).fetchone()
            pruefe(z and h.id in json.loads(z["an"]), "Diese Nachricht lässt sich nicht mehr melden.")
            pruefe(not b.db.execute("SELECT 1 FROM chatmeldung m JOIN ticket t ON t.id=m.ticket WHERE m.zeile=? AND m.anlass=1 AND t.held=?", (i, h.id)).fetchone(),
                   "Diese Nachricht hast du schon gemeldet.")
            name = self.name(z["von"])
            t = self.t.anlegen(b, None, h.id, "Spieler melden", name, f"Chatnachricht von {name} gemeldet. Grund: {grund}."+("\n"+dazu if dazu else ""), "Chat")
            umfeld = b.db.execute("""SELECT id FROM chat c WHERE id<? AND zeit>=? AND kanal=? AND (von=? OR EXISTS (SELECT 1 FROM json_each(c.an) WHERE value=?))
                                     AND (kanal!='fluestern' OR von=? OR EXISTS (SELECT 1 FROM json_each(c.an) WHERE value=?)) ORDER BY id DESC LIMIT ?""",
                                  (i, z["zeit"]-UMFELDZEIT, z["kanal"], h.id, h.id, z["von"], z["von"], UMFELD)).fetchall()
            b.db.executemany("INSERT INTO chatmeldung VALUES(?,?,?)", [(t, i, 1), *((t, r[0], 0) for r in umfeld)])
            b.erledigt.append(lambda:self.w.sag(h, "ticketNeu", id=t))
            return f"Gemeldet. Ticket {t} ist angelegt."
        return self._buchen(h, d, tat)

    # Für das Team
    def zeilen(self, sql, *werte):
        return [dict(id=z["id"], zeit=z["zeit"], kanal=z["kanal"], von=z["von"], name=self.name(z["von"]), text=z["inhalt"],
                     an=[dict(id=i, name=self.name(i)) for i in json.loads(z["an"])]) for z in self.db.execute(sql, werte).fetchall()]

    def zum_ticket(self, ticket):
        """Nur das Gemeldete und die Zeilen davor, ohne die Liste der Mithörenden."""
        anlass = {r[0] for r in self.db.execute("SELECT zeile FROM chatmeldung WHERE ticket=? AND anlass=1", (ticket,))}
        return [{k:z[k] for k in ("id", "zeit", "kanal", "von", "name", "text")}|dict(anlass=z["id"] in anlass) for z in
                self.zeilen("SELECT * FROM chat WHERE id IN (SELECT zeile FROM chatmeldung WHERE ticket=?) ORDER BY id", ticket)]

    def betrifft(self, ticket, konto):
        """Geht es in dem Ticket um eine Figur dieses Kontos? Dann sieht und bearbeitet es jemand anderes."""
        return bool(self.db.execute("""SELECT 1 FROM chatmeldung m JOIN chat c ON c.id=m.zeile JOIN zuordnung z ON z.held=c.von
                                       WHERE m.ticket=? AND m.anlass=1 AND z.konto=?""", (ticket, konto)).fetchone())

    def einsicht(self, konto, rolle, held, grund, ab=0):
        """Jeder Blick in fremde Gespräche steht mit Grund im Protokoll, auch der abgelehnte."""
        try:
            self.v.darf("chat", rolle)
            zahl(held); zahl(ab, 0)
            grund = schrift(grund, 300)
            pruefe(len(grund)>=8, "Bitte den Grund so angeben, dass ihn später andere verstehen.")
            pruefe(held not in self.v.meine(konto), "Die eigenen Gespräche prüft immer jemand anderes.")
            name = self.name(held)
        except Halt as e:
            self.e.abgelehnt(konto, rolle, "web", "chat", held if type(held) is int else "", grund, str(e))
            raise
        with self.db:
            self.sichern()
            self.e.protokollieren(konto, rolle, "web", "chat", str(held), grund, f"gelesen ab Zeile {ab}")
        return dict(held=held, name=name, ab=ab, tage=self.regel("tage"), zeilen=self.zeilen(
            "SELECT * FROM chat c WHERE von=? OR EXISTS (SELECT 1 FROM json_each(c.an) WHERE value=?) ORDER BY id DESC LIMIT 50 OFFSET ?", held, held, ab))

    def vergessen(self, b, ids):
        """Konto gelöscht: Was die Person schrieb, ist weg. Nur Gemeldetes bleibt bis zum Ende des Vorgangs."""
        n = len(self.puffer)
        self._schreiben()
        b.erledigt.append(lambda:self.puffer.__delitem__(slice(n)))
        for i in ids:
            b.db.execute("DELETE FROM chat WHERE von=? AND id NOT IN (SELECT zeile FROM chatmeldung)", (i,))
            b.db.execute("DELETE FROM ausgeblendet WHERE held=? OR wen=?", (i, i))
            b.db.execute("DELETE FROM chatwahl WHERE held=?", (i,))
