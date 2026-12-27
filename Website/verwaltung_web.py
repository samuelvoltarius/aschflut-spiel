"""Verwaltungsseiten. Jeder Eingriff steht im Protokoll, auch der abgelehnte."""
from __future__ import annotations
import json
import time
from starlette.responses import JSONResponse
from starlette.routing import Route
from konten import ROLLEN, ROLLENNAME, Nein
from weltdienst import Ablehnung, Fern

ORTSRAENGE = {"bewohner":"Bewohner", "bau":"Bauleute", "verwalter":"Verwaltung", "leitung":"Leitung"}  # wie RANGNAME in ortsregeln.py
DAUERN = {"1":"1 Tag", "3":"3 Tage", "7":"7 Tage", "30":"30 Tage", "0":"unbefristet"}


def maskiert(m):
    a, _, b = m.partition("@")
    return a[:2]+"…@"+b


def wege():
    import app as A
    seite, Umleitung = A.seite, A.Umleitung

    def eingriff(was, brisant=False, name_im_protokoll=None):
        """Rahmen für alle Änderungen: Recht, Grund, bei Brisanz frischer Code, Protokoll vor und nach der Tat."""
        def deko(f):
            @seite
            async def lauf(p):
                p.verwaltung()
                await p.formular()
                name = p.req.path_params.get("was") or name_im_protokoll or was
                zurueck = A.innen(p.felder.get("zurueck"), "/verwaltung")
                grund = p.felder.get("grund", "").strip()[:300]
                ziel = str(p.req.path_params.get("nr") or p.req.path_params.get("id") or "")
                try:
                    if len(grund)<8:
                        raise Nein("Bitte den Grund so angeben, dass ihn später andere verstehen.")
                    if not p.k.darf(p.rolle, was):
                        raise Nein("Dafür fehlt dir das Recht.")
                    if brisant:
                        p.frisch()
                except Nein as e:
                    p.k.protokollieren(p.konto, p.rolle, name, ziel, grund, "abgelehnt: "+str(e))
                    return p.geh(zurueck, "schlecht", str(e))
                p.k.protokollieren(p.konto, p.rolle, name, ziel, grund, "begonnen")
                try:
                    text, zusatz = await f(p, grund)
                    p.k.protokollieren(p.konto, p.rolle, name, ziel, grund, ("erledigt "+zusatz).strip())
                    return p.geh(zurueck, "gut", text)
                except (Nein, Ablehnung) as e:
                    p.k.protokollieren(p.konto, p.rolle, name, ziel, grund, "abgelehnt: "+str(e))
                    return p.geh(zurueck, "schlecht", str(e))
                except Fern:
                    p.k.protokollieren(p.konto, p.rolle, name, ziel, grund, "ungeklärt: Spielserver nicht erreichbar")
                    raise
            return lauf
        return deko

    def ziel_konto(p, was=None):
        k = p.k.eins("SELECT * FROM konto WHERE id=?", p.req.path_params["id"])
        if not k:
            raise Umleitung("/fehler/nichts")
        if was:
            if k["id"]==p.konto:
                raise Nein("Am eigenen Konto nimmt immer jemand anderes Eingriffe vor.")
            z = p.k.rolle(k["id"])
            if z!="spieler" and p.rolle!="administration":
                raise Nein("Konten mit Verwaltungsrechten ändert nur die Administration.")
        return k

    def bis(p):
        t = p.felder.get("dauer")
        if t not in DAUERN:
            raise Nein("Bitte eine Dauer wählen.")
        return int(time.time())+int(t)*86400 if t!="0" else None

    def blatt(p):
        a = p.req.query_params.get("ab", "")
        return int(a) if a.isdigit() and len(a)<7 else 0

    @seite
    async def lage(p):
        p.verwaltung()
        try:
            innen = await p.welt("innen")
        except Fern:
            innen = None
        z = lambda q:p.k.eins(q)[0]
        return p.zeig("v_lage.html", innen=innen, zahlen=dict(
            konten=z("SELECT count(*) FROM konto WHERE bestaetigt=1"), offen=z("SELECT count(*) FROM konto WHERE bestaetigt=0"),
            gesperrt=z("SELECT count(*) FROM konto WHERE gesperrt=1"), sitzungen=z("SELECT count(*) FROM sitzung"),
            ), heil=p.k.protokoll_heil() if p.rolle=="administration" else None)

    @seite
    async def konten(p):
        p.verwaltung("konten")
        q, ab = p.req.query_params.get("q", "").strip()[:80], blatt(p)
        m = "%"+q.casefold().replace("\\", "\\\\").replace("%", "\\%").replace("_", "\\_")+"%"
        wo = "FROM konto k LEFT JOIN recht r ON r.konto=k.id WHERE k.mail LIKE ? ESCAPE '\\' OR k.id=?"
        voll = p.k.darf(p.rolle, "mail")
        if not voll and q:  # Ohne Mailrecht nur ganze Adressen finden, kein Durchprobieren.
            m = q.casefold().replace("\\", "\\\\").replace("%", "\\%").replace("_", "\\_")
        r = [dict(k, mail=k["mail"] if voll else maskiert(k["mail"]), rolle=k["rolle"] or "spieler") for k in
             p.k.alle(f"SELECT k.*,r.rolle {wo} ORDER BY k.angelegt DESC LIMIT 30 OFFSET ?", m, q, ab)]
        return p.zeig("v_konten.html", konten=r, q=q, ab=ab, voll=voll, gesamt=p.k.eins(f"SELECT count(*) {wo}", m, q)[0])

    @seite
    async def konto(p):
        p.verwaltung("konten")
        k = ziel_konto(p)
        try:
            figuren, tickets = await p.welt("adminKonto", zielkonto=k["id"]), await p.welt("adminKontotickets", zielkonto=k["id"])
        except Fern:
            figuren, tickets = None, []
        return p.zeig("v_konto.html", k=dict(k, mail=k["mail"] if p.k.darf(p.rolle, "mail") else maskiert(k["mail"])), zielrolle=p.k.rolle(k["id"]),
                      sitzungen=p.k.sitzungen(k["id"]), zwei=p.k.zwei_aktiv(k["id"]), figuren=figuren, dauern=DAUERN, rollen=ROLLEN, sperre=p.k.sperrtext(k),
                      tickets=tickets,
                      eintraege=p.k.alle("SELECT * FROM protokoll WHERE ziel=? ORDER BY id DESC LIMIT 20", k["id"]) if p.k.darf(p.rolle, "sperren") else [])

    @eingriff("sperren")
    async def sperren(p, grund):
        k, ende = ziel_konto(p, "sperren"), bis(p)
        # Erst das Spiel, dann die Website: Scheitert das Spiel, bleibt beides offen und der Eingriff kann wiederholt werden.
        await p.buche("admin", was="kontoSperren", zielkonto=k["id"], bis=ende, grund=grund)
        p.k.tu("UPDATE konto SET gesperrt=1,sperre_bis=?,sperre_grund=? WHERE id=?", ende, grund, k["id"])
        p.k.abmelden(k["id"])
        return "Das Konto ist gesperrt und überall abgemeldet.", "bis "+(A.zeitpunkt(ende) if ende else "unbefristet")

    @eingriff("sperren", name_im_protokoll="entsperren")
    async def entsperren(p, grund):
        k = ziel_konto(p, "sperren")
        await p.buche("admin", was="kontoEntsperren", zielkonto=k["id"], grund=grund)
        p.k.tu("UPDATE konto SET gesperrt=0,sperre_bis=NULL,sperre_grund=NULL WHERE id=?", k["id"])
        return "Das Konto ist wieder offen.", ""

    @eingriff("sitzungen")
    async def sitzungen(p, grund):
        k = ziel_konto(p, "sitzungen")
        await p.dienst_aus(k["id"], streng=True)
        n = p.k.abmelden(k["id"])
        return f"Abgemeldete Geräte: {n}.", f"{n} Geräte"

    @eingriff("reset")
    async def reset(p, grund):
        p.k.reset_senden(ziel_konto(p, "reset")["id"], p.basis)
        if p.testbetrieb:
            return "Es wird keine E-Mail verschickt. Der Link liegt als Textdatei im Ordner „briefe“ bei den Daten der Website.", ""
        return "Die Nachricht mit dem Link ist unterwegs. Das alte Kennwort gilt, bis ein neues festgelegt ist.", ""

    @eingriff("rollen", brisant=True)
    async def rolle(p, grund):
        k, neu = ziel_konto(p, "rollen"), p.felder.get("rolle", "")
        await p.dienst_aus(k["id"], streng=True)  # Erst im Spiel, sonst bliebe dort die alte Rolle stehen.
        alt = p.k.rolle_setzen(k["id"], neu, p.konto)
        return f"Neue Rolle: {ROLLENNAME[neu]}. Das Konto muss sich neu anmelden.", f"{alt} zu {neu}"

    @seite
    async def figuren(p):
        p.verwaltung("figuren")
        q, ab = p.req.query_params.get("q", "").strip()[:40], blatt(p)
        return p.zeig("v_figuren.html", q=q, ab=ab, **await p.welt("adminFiguren", q=q, ab=ab))

    @seite
    async def figur(p):
        p.verwaltung("figuren")
        try:
            f = await p.welt("adminFigur", held=p.req.path_params["nr"])
        except Ablehnung:
            raise Umleitung("/fehler/nichts") from None
        l = await p.welt("lage")
        return p.zeig("v_figur.html", f=f, dauern=DAUERN, orte=l["orte"])

    def figureingriff(was, text, brisant=False):
        @eingriff(was, brisant)
        async def tat(p, grund):
            f, d = p.felder, {}
            if was in ("figurSperren", "stumm"): d["bis"] = bis(p)
            if was=="umbenennen": d["name"] = f.get("name", "")
            if was=="versetzen": d["ziel"] = A.ganzzahl(f.get("ziel"), leer=0)
            if was=="korrektur":
                vz = -1 if f.get("richtung")=="weg" else 1
                n, art = A.ganzzahl(f.get("anzahl"), leer=0), f.get("sache", "")
                if art=="gold": d["gold"] = vz*n
                elif art.startswith("satz"):
                    if vz<0: raise Nein("Zum Entnehmen das Stück selbst auswählen.")
                    d |= dict(vorlage=art, guete=A.ganzzahl(f.get("guete"), leer=0), stufe=A.ganzzahl(f.get("stufe"), leer=1))
                elif art.startswith("nr-"): d["stueck"] = A.ganzzahl(art[3:])
                else: d |= dict(ware=art, menge=vz*n)
            r = await p.buche("admin", was=was, held=p.req.path_params["nr"], grund=grund, **d)
            return text, f"Beleg {r['beleg']}"
        return tat

    @seite
    async def orte(p):
        p.verwaltung("ortUmbenennen")
        return p.zeig("v_orte.html", raenge=ORTSRAENGE, orte=await p.welt("adminOrte"), gilden=await p.welt("adminGilden"))

    @eingriff("ortUmbenennen")
    async def ort_umbenennen(p, grund):
        r = await p.buche("admin", was="ortUmbenennen", ort=p.req.path_params["nr"], name=p.felder.get("name", ""), grund=grund)
        return f"„{r['alt']}“ heißt jetzt „{r['neu']}“. Die Leitung bekommt einen Brief mit deinem Grund.", f"Beleg {r['beleg']}"

    @eingriff("gildeUmbenennen")
    async def gilde_umbenennen(p, grund):
        r = await p.buche("admin", was="gildeUmbenennen", gilde=p.req.path_params["nr"], name=p.felder.get("name", ""), grund=grund)
        return f"„{r['alt']}“ heißt jetzt „{r['neu']}“. Die Leitung bekommt einen Brief mit deinem Grund.", f"Beleg {r['beleg']}"

    @seite
    async def auktionen(p):
        p.verwaltung("auktionen")
        return p.zeig("v_auktionen.html", ab=blatt(p), **await p.welt("adminAuktionen", ab=blatt(p)))

    @eingriff("auktionen")
    async def auktion(p, grund):
        was = {"anhalten":"auktionAnhalten", "fortsetzen":"auktionFortsetzen", "beenden":"auktionBeenden"}.get(p.req.path_params["was"])
        if not was: raise Nein("Unbekannter Eingriff.")
        r = await p.buche("admin", was=was, auktion=p.req.path_params["nr"], grund=grund)
        return {"auktionAnhalten":"Angehalten. Niemand kann bieten, die Restzeit bleibt erhalten.", "auktionFortsetzen":"Das Angebot läuft weiter.",
                "auktionBeenden":"Beendet. Ware und Gebot sind auf dem Weg zurück."}[was], f"Beleg {r['beleg']}"

    @seite
    async def meldungen(p):
        p.verwaltung("meldungen")
        alle = p.req.query_params.get("alle")=="1"
        return p.zeig("v_meldungen.html", alle=alle, ab=blatt(p), tickets=await p.welt("adminTickets", alle=alle, ab=blatt(p)))

    @seite
    async def meldung(p):
        p.verwaltung("meldungen")
        nr = p.req.path_params["nr"]
        if p.req.method=="POST":
            f = await p.formular()
            try:
                r = await p.buche("leitAntwort", ticket=nr, text=f.get("inhalt", ""), intern=f.get("intern")=="1", stand=f.get("stand", ""))
            except Ablehnung as e:
                return p.geh(p.req.url.path, "schlecht", str(e))
            return p.geh(p.req.url.path, "gut", "Gespeichert. Ein Brief ist unterwegs." if r["brief"] else "Gespeichert.")
        try:
            return p.zeig("v_meldung.html", m=await p.welt("adminTicket", ticket=nr))
        except Ablehnung:
            raise Umleitung("/fehler/nichts") from None

    @seite
    async def bild(p):
        p.verwaltung("meldungen")
        try:
            return A.bildantwort(await p.welt("ticketbild", ticket=p.req.path_params["nr"], team=True))
        except Ablehnung:
            raise Umleitung("/fehler/nichts") from None

    @seite
    async def chat(p):
        p.verwaltung("chat")
        return p.zeig("v_chat.html", regeln=await p.welt("chatregeln"), chat=None)

    @seite
    async def chat_lesen(p):
        """Antwortet direkt auf das Formular: Der Grund gehört nicht in die Adresse. Der Spielserver schreibt den Blick ins Protokoll."""
        p.verwaltung("chat")
        nr, f = p.req.path_params["nr"], await p.formular()
        try:
            grund = f.get("grund", "").strip()[:300]
            r = await p.welt("adminChat", held=nr, grund=grund, ab=A.ganzzahl(f.get("ab"), leer=0))
        except (Nein, Ablehnung) as e:
            return p.geh(f"/verwaltung/figuren/{nr}", "schlecht", str(e))
        return p.zeig("v_chat.html", chat=r, grund=grund)

    @eingriff("chatRegel")
    async def chatregel(p, grund):
        n = p.req.path_params["name"]
        r = await p.buche("chatRegel", name=n, wert=A.ganzzahl(p.felder.get("wert")), grund=grund)
        return "Gespeichert. Es gilt sofort.", f"{n}: {r['alt']} zu {r['neu']}"

    @seite
    async def dienst(p):
        p.verwaltung("dienst")
        return p.zeig("v_dienst.html", **await p.welt("dienstlage"))

    @eingriff("dienst", brisant=True)
    async def antreten(p, grund):
        r = await p.buche("dienstAn", held=A.ganzzahl(p.felder.get("held"), leer=0))
        return "Der Dienst läuft acht Stunden. Im Spiel öffnet sich die Verwaltung mit dieser Figur.", f"Figur {r['held']}"

    @seite
    async def abtreten(p):
        p.verwaltung("dienst")
        await p.formular()
        await p.dienst_aus(p.konto, streng=True)
        return p.geh("/verwaltung/dienst", "gut", "Der Dienst im Spiel ist beendet.")

    @eingriff("durchsage")
    async def durchsage(p, grund):
        r = await p.buche("admin", was="durchsage", grund=grund)
        return f"Angekommen bei {r['empfaenger']} Figuren im Spiel.", ""

    @seite
    async def namefrei(p):
        p.verwaltung("umbenennen")
        p.k.bremse("namefrei", p.konto, 240, 60)
        q = p.req.query_params
        f = dict(art="ort", ort=A.ganzzahl(q["ort"], leer=0)) if "ort" in q else dict(art="gilde") if "gilde" in q else {}
        return JSONResponse(await p.welt("namefrei", name=q.get("name", "")[:60], **f), headers={"Cache-Control":"no-store"})

    @seite
    async def neues(p):
        p.verwaltung("neuigkeiten")
        nr = p.req.query_params.get("nr", "")
        n = p.k.eins("SELECT * FROM neuigkeit WHERE id=?", int(nr)) if nr.isdigit() and len(nr)<9 else None
        if p.req.method=="POST":
            f = await p.formular()
            t, x, offen = f.get("titel", "").strip()[:120], f.get("inhalt", "").strip()[:12000], int(f.get("offen")=="1")
            i = int(f["nr"]) if f.get("nr", "").isdigit() else None
            if not t or not x:
                return p.geh("/verwaltung/neuigkeiten", "schlecht", "Überschrift und Text werden beide gebraucht.")
            if i: p.k.tu("UPDATE neuigkeit SET titel=?,inhalt=?,offen=? WHERE id=?", t, x, offen, i)
            else: i = p.k.tu("INSERT INTO neuigkeit(titel,inhalt,zeit,offen) VALUES(?,?,?,?)", t, x, p.k.jetzt(), offen).lastrowid
            p.k.protokollieren(p.konto, p.rolle, "neuigkeit", str(i), t, "sichtbar" if offen else "Entwurf")
            return p.geh("/verwaltung/neuigkeiten", "gut", "Veröffentlicht." if offen else "Als Entwurf gespeichert.")
        return p.zeig("v_neuigkeiten.html", n=n, neues=p.k.alle("SELECT * FROM neuigkeit ORDER BY id DESC LIMIT 60"))

    @seite
    async def protokoll(p):
        p.verwaltung("protokoll")
        ab, q = blatt(p), p.req.query_params.get("q", "").strip()[:60]
        if p.req.query_params.get("von")=="welt":
            w = await p.welt("adminProtokoll", q=q, ab=ab)
            mails = dict((r["id"], r["mail"]) for r in p.k.alle("SELECT id,mail FROM konto WHERE id IN (SELECT value FROM json_each(?))", json.dumps([e["konto"] for e in w["eintraege"]])))
            return p.zeig("v_protokoll.html", q=q, ab=ab, welt=True, gesamt=w["gesamt"], heil=w["heil"],
                          eintraege=[dict(e, wer=e["konto"], mail=mails.get(e["konto"])) for e in w["eintraege"]])
        wo = "FROM protokoll p LEFT JOIN konto k ON k.id=p.wer WHERE ?='' OR p.was=? OR p.ziel=? OR p.wer=?"
        return p.zeig("v_protokoll.html", q=q, ab=ab, welt=False, gesamt=p.k.eins(f"SELECT count(*) {wo}", q, q, q, q)[0], heil=p.k.protokoll_heil(),
                      eintraege=p.k.alle(f"SELECT p.*,k.mail {wo} ORDER BY p.id DESC LIMIT 50 OFFSET ?", q, q, q, q, ab))

    P, GP = ["POST"], ["GET", "POST"]
    V = "/verwaltung"
    return [Route(V, lage), Route(V+"/konten", konten), Route(V+"/konten/{id}", konto),
            Route(V+"/konten/{id}/sperren", sperren, methods=P), Route(V+"/konten/{id}/entsperren", entsperren, methods=P),
            Route(V+"/konten/{id}/sitzungen", sitzungen, methods=P), Route(V+"/konten/{id}/reset", reset, methods=P), Route(V+"/konten/{id}/rolle", rolle, methods=P),
            Route(V+"/figuren", figuren), Route(V+"/figuren/{nr:int}", figur),
            *[Route(V+"/figuren/{nr:int}/"+w, figureingriff(w, t, b), methods=P) for w, t, b in (
                ("figurSperren", "Die Figur ist gesperrt und wird aus dem Spiel abgemeldet.", False), ("figurEntsperren", "Die Figur ist wieder frei.", False),
                ("umbenennen", "Der neue Name gilt. Der alte ruht 30 Tage.", False), ("heimholen", "Die Figur steht wieder am Altar.", False),
                ("versetzen", "Die Figur ist versetzt.", False), ("stumm", "Die Figur ist stummgeschaltet. Tickets kann sie weiter schreiben.", False),
                ("stummEnde", "Die Figur darf wieder schreiben.", False), ("entfernen", "Die Figur ist entfernt und kann wiederhergestellt werden.", True),
                ("wiederherstellen", "Die Figur ist wieder da, mit ihrem heutigen Besitz.", True), ("korrektur", "Die Korrektur ist gebucht.", True))],
            Route(V+"/gilden/{nr:int}/umbenennen", gilde_umbenennen, methods=P),
            Route(V+"/orte", orte), Route(V+"/orte/{nr:int}/umbenennen", ort_umbenennen, methods=P),
            Route(V+"/auktionen", auktionen), Route(V+"/auktionen/{nr:int}/{was}", auktion, methods=P),
            Route(V+"/meldungen", meldungen), Route(V+"/meldungen/{nr:int}", meldung, methods=GP), Route(V+"/meldungen/{nr:int}/bild", bild),
            Route(V+"/chat", chat), Route(V+"/chat/{name}", chatregel, methods=P), Route(V+"/figuren/{nr:int}/chat", chat_lesen, methods=P),
            Route(V+"/dienst", dienst), Route(V+"/dienst/antreten", antreten, methods=P), Route(V+"/dienst/abtreten", abtreten, methods=P),
            Route(V+"/dienst/durchsage", durchsage, methods=P), Route(V+"/name", namefrei),
            Route(V+"/neuigkeiten", neues, methods=GP), Route(V+"/protokoll", protokoll)]
