"""Zeigt alle Verwaltungsseiten in einem Browser ohne Fenster, breit und schmal, und meldet Auffälliges.

python -X utf8 tools/website/ansehen.py BILDERORDNER [--port 28840]
python -X utf8 tools/website/ansehen.py BILDERORDNER --start      nur Startseite, „Welt“ und „Klassen“, der Kopf an mehreren Stellen gescrollt

Legt dafür eine eigene Testwelt in einem Zwischenordner an (Zufallskennwörter, werden nie ausgegeben), startet Spielserver und
Website auf 127.0.0.1 und räumt danach beides wieder weg. Braucht playwright mit Chromium.
"""
import argparse
import asyncio
import base64
import hashlib
import hmac
import json
import shutil
import struct
import subprocess
import sys
import tempfile
import time
import urllib.request
from pathlib import Path

WURZEL = Path(__file__).resolve().parents[2]
sys.path[:0] = [str(WURZEL/"Website"), str(WURZEL/"Server")]

PRUEF = r'''()=>{const f=x=>{x/=255;return x<=.03928?x/12.92:((x+.055)/1.055)**2.4},L=c=>{const v=c.match(/[\d.]+/g).map(Number);return .2126*f(v[0])+.7152*f(v[1])+.0722*f(v[2])},r=[];
for(const e of document.querySelectorAll("a,button,input:not([type=hidden]),select,summary")){const b=e.getBoundingClientRect();if(b.width&&b.height<43&&!e.closest("p,dd,td,h2,.wahl")&&e.type!=="checkbox")r.push("zu flach "+(e.textContent||e.name).trim().slice(0,24)+" "+Math.round(b.height))}
for(const e of document.querySelectorAll("main *,footer *")){if(![...e.childNodes].some(n=>n.nodeType===3&&n.textContent.trim())||!e.offsetParent)continue;const c=getComputedStyle(e);let h=e,bg;
while(h&&(bg=getComputedStyle(h).backgroundColor,/rgba\(.*, 0\)/.test(bg)))h=h.parentElement;if(!h)bg="rgb(7,9,12)";const a=L(c.color),b=L(bg),k=(Math.max(a,b)+.05)/(Math.min(a,b)+.05);
if(k<4.5)r.push("Kontrast "+k.toFixed(1)+" "+e.textContent.trim().slice(0,20));if(parseFloat(c.fontSize)<14)r.push("Schrift "+c.fontSize+" "+e.textContent.trim().slice(0,20))}
if(document.querySelectorAll("h1").length!==1)r.push("h1 fehlt oder doppelt");
for(const e of document.querySelectorAll("input:not([type=hidden]),select,textarea"))if(!e.labels?.length)r.push("ohne Beschriftung "+e.name);
const ids=[...document.querySelectorAll("[id]")].map(e=>e.id);if(new Set(ids).size!==ids.length)r.push("doppelte id");
const q=document.documentElement.scrollWidth-innerWidth;if(q>0)r.push("quer "+q);return [...new Set(r)]}'''


def code(geheim):
    h = hmac.new(base64.b32decode(geheim), struct.pack(">Q", int(time.time())//30), hashlib.sha1).digest()
    o = h[-1]&15
    return "%06d"%((struct.unpack(">I", h[o:o+4])[0]&0x7fffffff)%10**6)


def welt(ordner):
    """Testwelt mit einer Siedlung kurz vor dem Leitungswechsel, einem Lager mit unzulässigem Namen und einer Gilde."""
    import testwelt
    testwelt.fuelle(ordner, True)
    from dienst import spielregeln
    from ortsregeln import FORT, TAG_ECHT
    from welt import Welt
    d = json.loads((ordner/"testkonten.json").read_text("utf8"))
    w = Welt(ordner/"welt.db", spielregeln)
    h = {n:w.neu(dict(typ="beitritt", version=1, ticket=d["tickets"][n]))[0] for n in ("Amelie", "Bruna", "Cassian", "Dorin")}
    def tu(wer, typ, **f):
        w.tun(h[wer], dict(typ=typ, nr=h[wer].nr+1, **f))
    for n, (x, z) in dict(Amelie=(-60., -40.), Bruna=(-60., -40.), Cassian=(-60., -40.), Dorin=(60., 120.)).items():
        h[n].x, h[n].z = x, z
    tu("Amelie", "gildeGruenden", name="Flutwacht")
    tu("Amelie", "gruenden", name="Birkenau")
    o = w.land.orte[h["Amelie"].ort]
    for n in ("Bruna", "Cassian"):
        tu("Amelie", "einladen", ziel=h[n].id)
        tu(n, "beitreten", ort=o.id)
    tu("Amelie", "ortRang", figur=h["Bruna"].id, rang="verwalter")
    w.land.boden_ab = 0.                      # Zwei Gründungen hintereinander brauchen sonst eine Pause.
    tu("Dorin", "gruenden", name="Erlengrund")
    w.land.orte[h["Dorin"].ort].name = "Aschflut"
    o.gestoppt = ["haus", "werkstatt"]
    o.gesehen[str(o.leitung)] = w.zeit-FORT-TAG_ECHT
    o.wechsel = dict(an=h["Bruna"].id, ab=w.zeit+3*TAG_ECHT)
    with w.buch.db:
        for x in w.land.orte.values():
            w.land.speichern(x)
        w.buch.db.executemany("INSERT INTO speicherprotokoll(zeit,dauer,buchungen,wartezeit) VALUES(?,?,?,?)",
                              [(int(time.time())-7200, 3.01, 15, 6.02), (int(time.time())-600, 1.4, 2, 1.44)])
    ids = {n:q.id for n, q in h.items()}
    w.pause()
    return d, ids


async def ansehen(basis, d, ids, ziel, nur=""):
    from playwright.async_api import async_playwright
    funde = []
    async with async_playwright() as pw:
        br = await pw.chromium.launch()
        async def rein(name):
            k = next(k for k in d["konten"] if k["mail"].startswith(name))
            c = await br.new_context()
            s = await c.new_page()
            await s.goto(basis+"/anmelden")
            await s.fill("[name=mail]", k["mail"])
            await s.fill("[name=kennwort]", k["kennwort"])
            await s.click("main form button:not(.wort)")
            if "geheim" in k:
                await s.fill("[name=code]", code(k["geheim"]))
                await s.click("main form button:not(.wort)")
            await s.wait_for_load_state()
            return s
        sp = await rein("spieler1")
        await sp.goto(basis+"/konto/meldungen")
        await sp.fill("#mtext", "Hinter dem Speicher im Dorf fehlt ein Stück Boden. Ich falle dort durch und komme nicht mehr hoch.")
        await sp.click("text=Ticket abschicken")
        await sp.wait_for_load_state()
        for rolle, seiten in dict(leitung=("", "/konten", "/figuren", f"/figuren/{ids['Amelie']}", f"/figuren/{ids['Dorin']}", "/orte", "/auktionen", "/meldungen", "/chat", "/dienst",
                                           "/neuigkeiten", "/protokoll", "/protokoll?von=welt", "KONTO", "TICKET"),
                                  moderation=("", "/orte", "/dienst"), support=("", "/figuren", "/meldungen")).items():
            s = await rein(rolle)
            wo = [""]
            s.on("console", lambda m:funde.append((wo[0], m.text)) if m.type in ("error", "warning") else None)
            s.on("pageerror", lambda e:funde.append((wo[0], str(e))))
            for i, u in enumerate(seiten):
                if u in ("KONTO", "TICKET"):
                    wo[0] = u
                    await s.goto(basis+"/verwaltung"+("/konten" if u=="KONTO" else "/meldungen"))
                    u = (await s.locator(f"main a[href^='/verwaltung/{'konten' if u=='KONTO' else 'meldungen'}/']").first.get_attribute("href")).removeprefix("/verwaltung")
                if nur and nur not in u:
                    continue
                name = f"{rolle}-{i:02d}"+("-"+u.split("?")[0].strip("/").split("/")[0] if u else "-lage")
                for art, b, hoehe in (("breit", 1280, 900), ("schmal", 390, 844), ("eng", 320, 640)):
                    wo[0] = f"{name} {art}"
                    await s.set_viewport_size(dict(width=b, height=hoehe))
                    r = await s.goto(basis+"/verwaltung"+u, wait_until="networkidle")
                    await s.evaluate("document.querySelectorAll('img[loading=lazy]').forEach(i=>i.loading='eager')")
                    if r.status!=200:
                        funde.append((wo[0], r.status))
                    funde += [(wo[0], x) for x in await s.evaluate(PRUEF)]
                    await s.evaluate("document.querySelectorAll('main details').forEach(d=>d.open=true)")
                    funde += [(wo[0]+" offen", x) for x in await s.evaluate(PRUEF)]
                    if art!="eng":
                        await s.wait_for_load_state("networkidle")
                        await s.screenshot(path=str(ziel/f"{name}-{art}.png"), full_page=True)
        await br.close()
    return funde


async def startseite(basis, ziel):
    from playwright.async_api import async_playwright
    funde = []
    async with async_playwright() as pw:
        br = await pw.chromium.launch()
        for name, b, h, mehr in (("riesig", 1920, 1080, {}), ("breit", 1440, 900, {}), ("mittel", 784, 900, {}), ("handy", 390, 844, dict(device_scale_factor=2)), ("eng", 320, 640, {}),
                                 ("ruhig", 390, 844, dict(reduced_motion="reduce")), ("ruhigbreit", 1440, 900, dict(reduced_motion="reduce")), ("ohnejs", 390, 844, dict(java_script_enabled=False))):
            c = await br.new_context(viewport=dict(width=b, height=h), **mehr)
            s = await c.new_page()
            s.on("console", lambda m, n=name:funde.append((n, m.text)) if m.type in ("error", "warning") else None)
            s.on("pageerror", lambda e, n=name:funde.append((n, str(e))))
            await s.goto(basis+"/", wait_until="networkidle")
            still = name.startswith("ruhig") or name=="ohnejs"
            for teil in (0,) if still else (0, .3, .65, 1):
                if teil:
                    await s.evaluate("t=>scrollTo({top:t*(document.querySelector('.flutnacht').offsetHeight-innerHeight),behavior:'instant'})", teil)
                    await s.wait_for_timeout(1200)
                await s.screenshot(path=str(ziel/f"start-{name}-{round(teil*100):03}.png"))
            if name!="ohnejs":
                funde += [(name, x) for x in await s.evaluate(PRUEF)]
            if name in ("breit", "handy"):
                await s.goto(basis+"/welt", wait_until="networkidle")
                await s.screenshot(path=str(ziel/f"welt-{name}.png"))
                await s.goto(basis+"/klassen", wait_until="networkidle")
                funde += [("klassen "+name, x) for x in await s.evaluate(PRUEF)]
                await s.screenshot(path=str(ziel/f"klassen-{name}.png"), full_page=True)
                await s.goto(basis+"/", wait_until="networkidle")
                await s.locator("#klassen").scroll_into_view_if_needed()
                await s.wait_for_timeout(800)
                await s.locator("#klassen").screenshot(path=str(ziel/f"startklassen-{name}.png"))
            await c.close()
        await br.close()
    return funde


def haupt():
    a = argparse.ArgumentParser()
    a.add_argument("ziel", type=Path)
    a.add_argument("--port", type=int, default=28840)
    a.add_argument("--nur", default="", help="nur Seiten, deren Adresse das enthält")
    a.add_argument("--start", action="store_true", help="nur Startseite, „Welt“ und „Klassen“")
    p = a.parse_args()
    p.ziel.mkdir(parents=True, exist_ok=True)
    ordner = Path(tempfile.mkdtemp(prefix="aschflut-ansicht-"))
    lauf = None
    try:
        d, ids = welt(ordner)
        with open(ordner/"lauf.log", "w") as log:
            lauf = subprocess.Popen([sys.executable, "-X", "utf8", "-B", str(WURZEL/"Website/start.py"), "--daten", str(ordner), "--port", str(p.port)], stdout=log, stderr=log)
        basis = f"http://127.0.0.1:{p.port}"
        for _ in range(90):
            try:
                urllib.request.urlopen(basis+"/hilfe", timeout=2)
                break
            except OSError:
                time.sleep(1)
        funde = asyncio.run(startseite(basis, p.ziel) if p.start else ansehen(basis, d, ids, p.ziel, p.nur))
        for f in dict.fromkeys(funde):
            print(*f)
        print("Auffälliges:", len(set(funde)))
    finally:
        if lauf and lauf.poll() is None:
            (ordner/"stopp").write_text("stopp")     # Der Spielserver beendet sich selbst, die Website danach hart.
            time.sleep(3)
            lauf.terminate()
            lauf.wait(20)
        shutil.rmtree(ordner, ignore_errors=True)


if __name__=="__main__":
    haupt()
