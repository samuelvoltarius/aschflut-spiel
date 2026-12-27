"""Spiel/Weltleitung.cs gegen den echten Dienst (O94), ohne Spiel und ohne Bild.

Die Datei wird mit dem Übersetzer aus Unity gebaut und läuft in dessen Mono, also mit denselben Netzklassen wie im Spiel.
Fehlt Unity auf dem Rechner, werden die Fälle übersprungen. Zwischen Spiel und Dienst sitzt eine Leitung, die gezielt stört.
"""
import asyncio
import glob
import json
import os
from pathlib import Path
import socket
import subprocess
import tempfile
import time
import unittest

from dienst import Dienst
from kern import Halt
import test_weltzustand as basis
from welt import Welt

SPIEL = Path(__file__).resolve().parent.parent/"Spiel"
MONO = sorted(glob.glob(os.environ.get("PROGRAMFILES", "")+"/Unity/Hub/Editor/*/Editor/Data/MonoBleedingEdge"))

# Das Wenige, was Weltleitung von Unity braucht.
ERSATZ = r"""
using System;using System.Web.Script.Serialization;using System.Linq;using System.Reflection;using System.Collections;using System.Collections.Generic;using System.Threading;using System.Threading.Tasks;
namespace UnityEngine{
 public static class Debug{public static void LogException(Exception e){Console.WriteLine("ausnahme "+e);}}
 public static class Mathf{public static float Sqrt(float x)=>(float)Math.Sqrt(x);public static float Repeat(float a,float b)=>a-(float)Math.Floor(a/b)*b;public static int RoundToInt(float x)=>(int)Math.Round(x);}
 public static class JsonUtility{
  static readonly JavaScriptSerializer j=new JavaScriptSerializer{MaxJsonLength=1<<24};
  static object Raus(object o){if(o==null||o is string||o.GetType().IsPrimitive)return o;if(o is Array a)return a.Cast<object>().Select(Raus).ToArray();
   var d=new Dictionary<string,object>();foreach(var f in o.GetType().GetFields(BindingFlags.Public|BindingFlags.Instance))d[f.Name]=Raus(f.GetValue(o))??(f.FieldType==typeof(string)?"":null);return d;}
  static object Rein(object v,Type t){if(v==null)return null;
   if(t.IsArray){var l=((IEnumerable)v).Cast<object>().ToArray();var a=Array.CreateInstance(t.GetElementType(),l.Length);for(int i=0;i<l.Length;i++)a.SetValue(Rein(l[i],t.GetElementType()),i);return a;}
   if(v is Dictionary<string,object> d){var o=Activator.CreateInstance(t,true);foreach(var f in t.GetFields(BindingFlags.Public|BindingFlags.Instance))if(d.TryGetValue(f.Name,out var x))f.SetValue(o,Rein(x,f.FieldType));return o;}
   return Convert.ChangeType(v,t,System.Globalization.CultureInfo.InvariantCulture);}
  public static string ToJson(object o)=>j.Serialize(Raus(o));
  public static T FromJson<T>(string s){try{return (T)Rein(j.DeserializeObject(s),typeof(T));}catch(InvalidOperationException e){throw new ArgumentException(e.Message);}}
 }}
namespace Aschflut{
 [Serializable] public class Eigenfigur{public string name;public object form;public bool Leer=>true;public bool FormLeer=>true;public string Fehler()=>null;public Eigenfigur Kopie()=>this;}
 // Die echte Liste hängt an Klassentafel und Oberfläche; diese Prüfung meldet nur die Magie an.
 static class Netzklassen{public static bool Gilt(string k)=>k=="magie";}
 static class Pruefling{
  static void Sag(string s){Console.WriteLine(s);Console.Out.Flush();}
  static void Main(string[] a){
   Console.OutputEncoding=new System.Text.UTF8Encoding(false);
   var l=new Weltleitung{Raffung=float.Parse(a[2],System.Globalization.CultureInfo.InvariantCulture)};int last=int.Parse(a[3]),gerafft=int.Parse(a[4]);bool aus=false;
   int proben=0;bool reihe=true;string sicht="";var befehle=new System.Collections.Concurrent.ConcurrentQueue<string>();
   l.Meldung+=s=>{if(s.Contains("\"fehler\""))Sag("meldung "+s);if(s.Contains("\"probe\"")){reihe&=s.Contains("\"n\":"+proben+"}");proben++;if(s.Contains("\"letzte\":true"))Sag("proben "+proben+(reihe?" in Reihe":" lückenhaft"));}};
   // Je Zeile ein Befehl: „halt MS“ hält das Spiel an, „grenze N“ senkt die Obergrenze des Eingangs. Ende der Eingabe beendet.
   new Thread(()=>{string z;while((z=Console.In.ReadLine())!=null)befehle.Enqueue(z);aus=true;}){IsBackground=true}.Start();
   l.Start(int.Parse(a[0]),a[1],"magie","w",a.Length>5?a[5]:"");
   if(last>0){Thread.Sleep(80);var ende=DateTime.UtcNow.AddSeconds(last);for(int i=0;i<400;i++)Task.Run(()=>{while(DateTime.UtcNow<ende)Thread.SpinWait(2000);});}
   int versuch=0;bool drin=false;string auskunft="";
   while(!aus){
    if(befehle.TryDequeue(out var befehl)){var t=befehl.Split(' ');Sag(befehl);if(t[0]=="halt")Thread.Sleep(int.Parse(t[1]));else Netzeingang.MaxNachrichten=int.Parse(t[1]);}
    l.Ticken();
    if(l.Bereit){string jetzt=string.Join(",",l.Figuren.Select(f=>f.id).OrderBy(i=>i));if(jetzt!=sicht)Sag("sicht "+(sicht=jetzt));}
    if(l.Auskunft!=auskunft){auskunft=l.Auskunft;if(auskunft!="")Sag("auskunft "+auskunft);}
    if(l.Versuch!=versuch){versuch=l.Versuch;if(gerafft>0&&versuch>gerafft)l.Raffung=1;if(versuch>0)Sag("versuch "+versuch);}
    if(l.Bereit!=drin){drin=l.Bereit;Sag(drin?"drin "+l.Selbst+" "+l.Ticket+" "+l.Stand:"getrennt");if(drin)l.Senden("{\"typ\":\"stand\"}");}
    if(l.Fehler!=null){Sag("fehler "+l.Fehler);break;}
    Thread.Sleep(10);
   }
   l.Dispose();Sag("zu");
  }}}
"""


class Stoerer:
    """Leitung zwischen Spiel und Dienst. `plan` nennt je Verbindung, was geschieht; danach geht alles durch."""
    def __init__(self, ziel, *plan):
        self.ziel, self.plan, self.zeiten, self.offen = ziel, list(plan), [], []

    async def __aenter__(self):
        self.server = await asyncio.start_server(self.neu, "127.0.0.1", 0)
        self.port = self.server.sockets[0].getsockname()[1]
        return self

    async def __aexit__(self, *_):
        self.server.close()
        self.kappen()

    def kappen(self):
        for w in self.offen: w.transport.abort()
        self.offen.clear()

    async def neu(self, r, w):
        self.zeiten.append(time.monotonic())
        self.offen.append(w)
        art = self.plan.pop(0) if self.plan else "durch"
        if art=="stumm": return
        if art=="spaet": await asyncio.sleep(3)     # stark belegter Rechner
        if art=="zu":
            w.transport.abort()
            return
        zr, zw = await asyncio.open_connection("127.0.0.1", self.ziel)
        self.offen.append(zw)
        async def hin(a, b, zaehlt):
            n = 0
            try:
                while d := await a.read(65536):
                    n += 1
                    # Der Dienst hat die Figur schon angelegt, das Spiel erfährt es nicht mehr.
                    if zaehlt and art=="antwortWeg" and n==2: break
                    b.write(d)
                    await b.drain()
            except OSError: pass
            a_, b_ = w.transport, zw.transport
            a_.abort(); b_.abort()
        await asyncio.gather(hin(r, zw, False), hin(zr, w, True))


@unittest.skipUnless(MONO, "Ohne Unity kein Mono mit denselben Netzklassen.")
class Netzleitung(unittest.IsolatedAsyncioTestCase):
    @classmethod
    def setUpClass(cls):
        cls.ordner = tempfile.TemporaryDirectory()
        cls.addClassCleanup(cls.ordner.cleanup)
        o = Path(cls.ordner.name)
        (o/"Ersatz.cs").write_text(ERSATZ, encoding="utf-8")
        cls.mono = MONO[-1]+"/bin/mono.exe"
        cls.exe = o/"leitung.exe"
        e = subprocess.run([cls.mono, MONO[-1]+"/lib/mono/4.5/csc.exe", "-nologo", "-langversion:latest", "-nowarn:0649", "-r:System.Web.Extensions.dll",
                            "-out:"+str(cls.exe), str(o/"Ersatz.cs"), str(SPIEL/"Weltleitung.cs"), str(SPIEL/"Netzeingang.cs"), str(SPIEL/"NetzFigur.cs"), str(SPIEL/"Netzraum.cs")], capture_output=True, timeout=120)
        if e.returncode: raise AssertionError(e.stdout.decode("utf-8", "replace"))

    async def asyncSetUp(self):
        asyncio.get_running_loop().slow_callback_duration = 60
        with socket.create_server(("127.0.0.1", 0)) as frei: self.port = frei.getsockname()[1]
        await self.auf()

    async def auf(self, grenze=32):
        self.w = Welt(Path(self.ordner.name)/(self._testMethodName+".db"), basis.regeln)
        self.d = Dienst(self.w, grenze)
        self.lauf = asyncio.create_task(self.d.laufen(self.port))
        while not self.d.zyklen:
            await asyncio.sleep(.02)
            if self.lauf.done(): self.lauf.result()

    async def zu(self):
        self.d.stop.set()
        await self.lauf

    async def asyncTearDown(self):
        if not self.lauf.done(): await self.zu()

    async def spiel(self, port, name="Mirane", raffung=1, last=0, ticket="", gerafft=0):
        """`gerafft`: Nur so viele Versuche laufen gerafft, 0 = alle. Der Dienst rafft nie, ein echter Versuch braucht deshalb die echte Frist."""
        p = await asyncio.create_subprocess_exec(self.mono, str(self.exe), str(port), name, str(raffung), str(last), str(gerafft), *([ticket] if ticket else []),
                                                 stdin=subprocess.PIPE, stdout=subprocess.PIPE)
        p.zeilen = []
        self.addAsyncCleanup(self.schluss, p)
        return p

    async def schluss(self, p):
        if p.returncode is None:
            p.stdin.close()
            try: await asyncio.wait_for(p.communicate(), 8)
            except asyncio.TimeoutError:
                p.kill()
                raise AssertionError("Das Spiel endet nicht, solange die Leitung offen ist.")

    async def bis(self, p, wort, frist=30):
        async def lies():
            while z := (await p.stdout.readline()).decode("utf-8").strip():
                p.zeilen.append(z)
                if z.startswith(wort): return z
            raise AssertionError(f"Ohne „{wort}“ beendet: {p.zeilen}")
        try: return await asyncio.wait_for(lies(), frist)
        except asyncio.TimeoutError: raise AssertionError(f"„{wort}“ kam nicht: {p.zeilen}") from None

    def figuren(self):
        return self.w.buch.db.execute("SELECT count(*) FROM akteur").fetchone()[0]

    def versuche(self, p):
        return sum(z.startswith("versuch ") for z in p.zeilen)

    async def test_beitritt_ohne_stoerung(self):
        p = await self.spiel(self.port)
        await self.bis(p, "drin")
        self.assertEqual((self.versuche(p), self.figuren()), (1, 1))

    async def test_voller_aufgabenvorrat(self):
        """So brach es im Spiel ab: Die Verbindung steht, aber acht Sekunden lang kommt nichts zum Senden."""
        p = await self.spiel(self.port, last=8)
        await self.bis(p, "drin", 60)
        self.assertEqual(self.figuren(), 1)
        self.assertFalse([z for z in p.zeilen if z.startswith("fehler")])

    async def test_neuer_versuch_nach_abbruch(self):
        async with Stoerer(self.port, "zu", "zu") as s:
            p = await self.spiel(s.port)
            await self.bis(p, "drin")
            self.assertEqual((self.versuche(p), self.figuren()), (3, 1))
            a, b = (y-x for x, y in zip(s.zeiten, s.zeiten[1:]))
            self.assertGreater(a, .75)
            self.assertGreater(b, 1.55)
            self.assertTrue(any("Die Welt antwortet noch nicht. Neuer Versuch in" in z for z in p.zeilen), p.zeilen)

    async def test_stummer_server_haelt_niemanden_fest(self):
        async with Stoerer(self.port, "stumm") as s:
            p = await self.spiel(s.port, raffung=6, gerafft=1)
            await self.bis(p, "drin")
            self.assertEqual((self.versuche(p), self.figuren()), (2, 1))

    async def test_spaete_antwort_ist_kein_neuer_versuch(self):
        """O138: Drei Sekunden sind bei zwölf Sekunden Frist noch kein Grund aufzugeben."""
        async with Stoerer(self.port, "stumm", "spaet") as s:
            p = await self.spiel(s.port, raffung=6, gerafft=1)
            await self.bis(p, "drin")
            self.assertEqual((self.versuche(p), self.figuren()), (2, 1))

    async def test_aufgegebene_versuche_geben_keine_zweite_figur(self):
        """Gibt das Spiel zu früh auf, darf trotzdem nur eine Figur entstehen."""
        async with Stoerer(self.port, *["spaet"]*3) as s:
            p = await self.spiel(s.port, raffung=6)
            await self.bis(p, "drin")
            self.assertGreater(self.versuche(p), 1)
            self.assertEqual((self.figuren(), len(self.w.held)), (1, 1))

    async def test_verlorene_antwort_gibt_keine_zweite_figur(self):
        async with Stoerer(self.port, "antwortWeg") as s:
            p = await self.spiel(s.port)
            z = (await self.bis(p, "drin")).split()
            self.assertEqual((self.versuche(p), self.figuren(), len(self.w.held)), (2, 1, 1))
            self.assertEqual(int(z[1]), next(iter(self.w.held)))

    async def test_unterbrechung_im_spiel(self):
        async with Stoerer(self.port) as s:
            p = await self.spiel(s.port)
            erst = (await self.bis(p, "drin")).split()
            await asyncio.sleep(.3)
            s.kappen()
            await self.bis(p, "auskunft Verbindung unterbrochen. Neuer Versuch")
            dann = (await self.bis(p, "drin")).split()
            self.assertEqual(erst[1:3], dann[1:3])
            self.assertGreaterEqual(int(dann[3]), 1)     # Die Befehlsnummern laufen weiter.
            self.assertEqual((self.figuren(), len(self.w.held)), (1, 1))

    async def test_neustart_des_servers(self):
        p = await self.spiel(self.port, raffung=2)
        erst = (await self.bis(p, "drin")).split()
        await self.zu()
        await self.bis(p, "getrennt")
        await asyncio.sleep(3)
        await self.auf()
        self.assertEqual((await self.bis(p, "drin")).split()[1:3], erst[1:3])
        self.assertEqual(self.figuren(), 1)

    async def test_dauerhaft_weg_endet_verstaendlich(self):
        async with Stoerer(self.port, *["zu"]*99) as s:
            p = await self.spiel(s.port, raffung=8)
            await self.bis(p, "fehler", 60)
            await asyncio.sleep(1)
            self.assertEqual((self.versuche(p), len(s.zeiten)), (7, 7))
            self.assertIn("auskunft Die Welt ist gerade nicht erreichbar. Bitte später noch einmal versuchen.", p.zeilen)

    async def test_absage_klopft_nicht_weiter_an(self):
        async with Stoerer(self.port) as s:
            await self.bis(await self.spiel(s.port), "drin")
            p = await self.spiel(s.port)
            self.assertEqual(await self.bis(p, "fehler"), "fehler Name bereits vergeben.")
            await asyncio.sleep(1.5)
            self.assertEqual((len(s.zeiten), self.figuren()), (2, 1))
            self.assertEqual(sum(z.startswith("meldung") for z in p.zeilen), 1)

    async def test_volle_welt(self):
        await self.zu()
        await self.auf(0)
        async with Stoerer(self.port) as s:
            p = await self.spiel(s.port)
            await self.bis(p, "fehler")
            self.assertIn("auskunft Die Welt ist gerade voll.", p.zeilen)
            self.assertEqual(len(s.zeiten), 1)

    async def stehen(self, *befehle, meldungen):
        """Das Spiel steht 3 s. Gleich zu Beginn geht Dagna, danach kommen viele Meldungen."""
        dagna = self.w.neu(dict(typ="beitritt", version=1, name="Dagna", rolle="magie", form="w"))[0]
        p = await self.spiel(self.port)
        selbst = int((await self.bis(p, "drin")).split()[1])
        self.assertIn(str(dagna.id), (await self.bis(p, "sicht")).split()[1].split(","))
        h = self.w.held[selbst]
        p.stdin.write("".join(b+"\n" for b in (*befehle, "halt 3000")).encode())
        await self.bis(p, "halt")
        self.w.weg(dagna)
        await asyncio.sleep(.5)
        for i in range(meldungen):
            self.w.sag(h, "probe", letzte=i==meldungen-1, n=i)
            if i%50==49: await asyncio.sleep(.1)
        return p, selbst, dagna.id

    async def test_stockendes_spiel_verliert_nichts(self):
        """O166: Früher verfielen bei 256 Wartenden die ältesten, auch wer gegangen war. Der blieb als Geist stehen."""
        p, selbst, dagna = await self.stehen(meldungen=600)
        self.assertEqual(await self.bis(p, "proben"), "proben 600 in Reihe")
        await asyncio.sleep(.3)
        sicht = [z for z in p.zeilen if z.startswith("sicht")][-1].split()[1].split(",")
        self.assertIn(str(selbst), sicht)
        self.assertNotIn(str(dagna), sicht)
        self.assertEqual(self.versuche(p), 1)

    async def test_voller_eingang_verbindet_neu(self):
        """An der harten Grenze wird nichts still weggelassen: neu verbinden, ganzer Stand."""
        p, selbst, dagna = await self.stehen("grenze 40", meldungen=100)
        await self.bis(p, "getrennt")
        ab = len(p.zeilen)
        self.assertEqual(int((await self.bis(p, "drin")).split()[1]), selbst)
        # Unter Last steht der neue Stand manchmal eine Zeile vor „drin“, beides kommt im selben Blick.
        sicht = next((z for z in p.zeilen[ab:] if z.startswith("sicht")), None) or await self.bis(p, "sicht")
        self.assertNotIn(str(dagna), sicht.split()[1].split(","))
        self.assertEqual((self.figuren(), len(self.w.held)), (2, 1))

    async def test_beenden_waehrend_die_leitung_haengt(self):
        async with Stoerer(self.port, "stumm") as s:
            for port, wort in ((s.port, "versuch 1"), (self.port, "drin")):
                p = await self.spiel(port)
                await self.bis(p, wort)
                await asyncio.sleep(.3)
                t = time.monotonic()
                p.stdin.close()
                await asyncio.wait_for(p.wait(), 8)
                self.assertLess(time.monotonic()-t, 3)


class Antrag(unittest.TestCase):
    """Die Einmal-Kennung am Server, auch gegen Missbrauch."""
    A = "a"*43

    def setUp(self):
        self.w = Welt(":memory:", basis.regeln)
        self.addCleanup(self.w.pause)

    def neu(self, name, antrag=None, **k):
        return self.w.neu(dict(typ="beitritt", version=1, name=name, rolle="magie", form="w", **({} if antrag is None else {"antrag":antrag}), **k))

    def test_derselbe_antrag_oeffnet_dieselbe_figur(self):
        h, t = self.neu("Mirane", self.A)
        self.assertEqual(t, self.A)
        with self.assertRaisesRegex(Halt, "bereits verbunden"): self.neu("Mirane", self.A)
        self.assertIs(self.w.held[h.id], h)
        self.w.weg(h)
        self.assertEqual(self.neu("Mirane", self.A)[0].id, h.id)
        self.w.weg(self.w.held[h.id])
        self.assertEqual(self.neu("", ticket=t)[0].id, h.id)

    def test_fremder_antrag_hilft_nicht(self):
        self.neu("Mirane", self.A)
        with self.assertRaisesRegex(Halt, "vergeben"): self.neu("Mirane", "b"*43)
        with self.assertRaisesRegex(Halt, "vergeben"): self.neu("Mirane")
        with self.assertRaisesRegex(Halt, "Ungültige"): self.neu("Dagna", self.A)
        for x in ("kurz", "ä"*43, "a"*44, 5, ["a"]):
            with self.assertRaisesRegex(Halt, "Ungültige"): self.neu("Dagna", x)
        self.assertEqual(self.w.buch.db.execute("SELECT count(*) FROM akteur").fetchone()[0], 1)

    def test_alte_programme_ohne_kennung(self):
        a, b = self.neu("Mirane")[1], self.neu("Dagna", "")[1]
        self.assertEqual((len(a), len(b), a==b), (43, 43, False))


if __name__=="__main__":
    unittest.main()
