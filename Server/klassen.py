"""Klassen, Rollen und Wege als reine Daten. Gegenstück zu Spiel/Klassenwege.cs, Rollen.cs und Klassenkunst.cs.

Eine weitere Klasse ist ein weiterer Eintrag in KLASSEN, ein weiterer Weg ein weiterer Eintrag in `wege`.
Kein anderes Modul nennt eine Klasse beim Namen. Die Nummer eines Weges ist seine Stelle + 1 und steht in den
Daten der Figur: nur hinten anhängen. test_wege.py vergleicht die Zahlen mit dem Spiel.
"""
from __future__ import annotations
from dataclasses import dataclass

TANK, HEILER, NAH, FERN, MAGIE, STUETZE = ROLLEN = ("Tank", "Heiler", "Nah", "Fern", "Magie", "Stuetze")
ROLLENNAME = dict(zip(ROLLEN, ("Tank", "Heiler", "Schaden · Nah", "Schaden · Fern", "Schaden · Magie", "Unterstützung")))
PLATZ = {TANK:0, HEILER:1}  # Platz in der Fünfergruppe; alles andere ist 2 (Schaden)
PLATZNAME, PLATZSOLL = ("Tank", "Heiler", "Schaden"), (1, 1, 3)  # wie Rollenlehre.PlatzName und Soll

# Maß des Servers: 100 Leben. KRAFT steht dazu wie im Spiel auf Stufe 1 (28 Kraft bei 197 Leben).
LEBEN, KRAFT = 100, 14.
FOKUS, FLUSS, TREFFERFOKUS = 95., 9.11, 6.
BANNERWEITE, SPURDAUER = 12., 4.
AB_STUFE = 3  # Mit dieser Stufe gibt es im Spiel den ersten Talentpunkt, vorher keinen Weg.


@dataclass(frozen=True)
class Rollenkunst:
    name: str
    text: str
    fokus: float
    pause: float
    weite: float
    freund: bool = False
    bloesse: float = 0.
    schwaeche: float = 0.
    macht: float = 0.
    beistand: float = 0.
    fokus2: float = 0.
    dauer: float = 0.


@dataclass(frozen=True)
class Klassenkunst:
    """Künste 2 bis 5. art: kreis (um dich), ort (am Ziel), pfeile, schutz. `kraft` mal KRAFT ergibt den Schaden je Welle oder Pfeil."""
    name: str
    text: str
    art: str
    kraft: float = 0.
    radius: float = 0.
    verzug: float = .3
    wellen: int = 1
    takt: float = 0.
    winkel: tuple = ()
    durch: bool = False
    frost: bool = False  # hält auf und verlangsamt
    ruf: bool = False    # Faktor `ruf` des Weges gilt
    schutz: float = 0.
    huete: float = 0.    # so lange trifft dich nichts
    stoesse: tuple = ()  # statt `wellen`: je Welle (Sekunden, Kraft, Anteil des Radius)
    bremse: float = 0.   # so lange verlangsamt
    stoert: bool = False # unterbricht gewöhnliche Gegner
    fest: float = 0.     # hält gewöhnliche Gegner auf
    sog: bool = False    # zieht zur Mitte, wo Gegner laufen können
    naesst: bool = False # mit `nass` des Weges
    becken: bool = False # mit `becken` des Weges
    griff: float = 0.    # art ort: schlägt höchstens so weit vor dir ein
    hall: tuple = ()     # Nachhall: (Beginn in Sekunden, Radius, Kraft), siehe HALL
    schirm: tuple = ()   # Nachhall legt auf den Schild nach: (Anteil des Lebens, höchstens)
    tier: str = ""       # sprung: das Tier springt das Ziel an; ruf: die Wellen gehen vom Tier aus
    ohne_tier: float = 1.  # Anteil der Kraft, wenn die Figur einen Sprung selbst ausführen muss
    wurf: float = 0.     # so weit reicht sie dabei; 0 heißt Reichweite des Grundangriffs
    tierschild: float = 0. # Anteil des eigenen Schildes, den auch das Tier bekommt
    sprung: float = 0.   # art ort: springt aus dieser Entfernung hinter das Ziel
    neben: float = 1.    # Anteil der Kraft für alle außer dem Ziel
    qualm: tuple = ()    # art schutz: bremst Gegner in der Nähe: (Weite, Dauer)


@dataclass(frozen=True)
class Stand:
    """Klassenkraft von 0 bis 100 mit Ruhelage und zwei Marken.

    Mit `hub` pendelt sie: Steigende Künste wirken bei tiefem Stand stärker, fallende bei hohem.
    Mit `sammelt` lädt sie sich auf, und jede große Kunst verbraucht sie für einen oder zwei Nachhalle.
    Mit `schlag` verbraucht sie nichts: Sie sinkt ständig, und ab `tief` trägt jeder Schlag die Eigenart des Weges."""
    name: str
    text: str
    lagen: tuple       # tief, Mitte, hoch
    ruhe: float
    tief: float
    hoch: float
    ruecklauf: float   # je Sekunde zur Ruhelage, außerhalb des Kampfes
    hub: tuple = (0.,)*6  # Grundangriff, Klassenfähigkeit, Künste 2 bis 5
    kraft_tief: float = 1.
    kraft_hoch: float = 1.
    weite_hoch: float = 1.
    sammelt: dict | None = None  # treffer, dritter, faehigkeit, block, heilung; mit `schlag` auch kunst, getroffen
    schlag: float = 0.     # Sekunden von Schlag zu Schlag, für alle Figuren gleich
    fenster: float = 0.    # so weit daneben gilt eine Kunst noch als auf den Schlag ausgelöst
    kraft_schlag: float = 1.  # Vielfaches einer Kunst auf den Schlag
    sinken: tuple = ()     # je Sekunde im Kampf: (bis `tief`, darüber)
    grosse: tuple = ()     # Vielfaches der angreifenden Künste 2, 3 und 5: (unter `hoch`, ab `hoch`)
    verbrauch: float = 0.  # so viel kostet eine große Kunst ab `hoch`; statt des zweiten Wertes gilt dann Weg.kraft_hoch
    rest: float = 0.       # mit `verbrauch`: Bei 100 fällt der Stand hierauf zurück

    def lage(self, wert):
        return -1 if wert<=self.tief else 1 if wert>=self.hoch else 0


@dataclass(frozen=True)
class Weg:
    name: str
    rolle: str
    reihe: int
    text: str
    grund: float = 1.
    schutz: float = 1.
    frostkraft: float = 1.
    frostdauer: float = 1.
    ruf: float = 1.
    huellenheilung: float = 0.
    banner: float = 0.
    spur: float = 0.
    falle: bool = False
    vorstoss: bool = False
    fernblick: bool = False
    kuenste: tuple = ()  # eigene Künste statt der ersten Künste der Rolle
    kraft: float = 1.        # eigener Schaden aller Angriffe und Künste
    kraft_hoch: float = 0.   # statt des Wertes in `Stand`
    heilkraft: float = 1.
    ueberlauf: float = 0.    # Anteil, der bei hohem Stand auf einen zweiten Verletzten geht
    nass: float = 0.         # Zuschlag für eigene Treffer auf Durchnässte
    becken: bool = False
    wechsel: bool = False    # kippt der Stand, stärkt oder schwächt das
    rollenhub: tuple = (0., 0., 0., 0.)
    # Eigenart des Nachhalls
    hallkraft: float = 1.
    laeutert: float = 0.     # Zuschlag für eigene Treffer je Stufe
    hallschirm: tuple = ()   # (Anteil des Lebens je getroffenem Gegner, höchstens)
    hallheilung: float = 0.  # Anteil des Lebens für die Gruppe in der Nähe
    nachheilung: float = 0.  # Anteil einer Heilung, den der Nachhall wiederholt
    block: float = 0.        # statt `sammelt["block"]`
    # Eigenart jedes Schlages (Stand.schlag), der letzte Wert gilt ab der oberen Marke
    schlagmacht: tuple = ()    # die Gruppe trifft härter: (Weite, Dauer, Anteil, Anteil)
    schlagheilung: tuple = ()  # heilt die Gruppe: (Weite, Anteil des Lebens, Anteil)
    schlaghieb: tuple = ()     # trifft Gegner um dich: (Weite, Kraft, Kraft)
    gift: bool = False         # jeder Treffer vergiftet, siehe GIFT
    nebel: bool = False        # Schläge gehen ins Leere, siehe NEBEL
    # Tiergefährte (begleiter.py)
    tierkraft: float = 1.    # Vielfaches des Bisses
    tierschutz: float = 1.   # Anteil des Schadens, der beim Tier ankommt
    tierhaelt: bool = False  # Gebissene und Herausgeforderte greifen das Tier an
    bosshalt: float = 0.     # so lange binden selbst gewählte Künste einen Boss ans Tier; von selbst (Biss, Grollen, Tierruf) bindet es ihn nie
    tierschild: float = 0.   # statt des Wertes der Kunst
    rundheilung: tuple = ()  # Schutzkunst heilt dich, dein Tier und die Gruppe: (Anteil des Lebens, Weite)
    wellenheilung: tuple = ()  # ebenso jede Welle eines Tierrufs
    grollen: tuple = ()        # das Tier bindet von selbst: (alle s, höchstens, Weite, Dauer)
    wurf: tuple = ()           # Grundangriff jenseits der Handweite: (Weite, Anteil am Schaden des Stoßes). Leer: kein Wurf


@dataclass(frozen=True)
class Tierart:
    kennung: str
    name: str
    kraft: float     # Vielfaches von KRAFT je Biss
    pause: float     # von Biss zu Biss
    ansatz: float    # Ansatz bis Treffer
    leben: float     # Vielfaches von LEBEN
    lauf: float      # Meter je Sekunde
    weite: float
    sprung: float = 1.  # Vielfaches einer Kunst mit Sprung


@dataclass(frozen=True)
class Gefaehrte:
    """Eine Klasse mit Tier. Alle Anteile vom vollen Leben des Tieres."""
    arten: tuple
    leine: float            # so weit entfernt es sich von der Figur
    rueckzug: float         # darunter zieht es sich zurück
    wieder_da: float        # ab hier kämpft es wieder mit
    erholung: float         # je Sekunde, zurückgezogen im Kampf
    ohnmacht: float         # Sekunden
    erwacht: float          # Leben nach der Ohnmacht
    ruhe: float             # Erholung je Sekunde außerhalb des Kampfes
    allein: float = 1.        # eigener Grundangriff ohne kämpfendes Tier
    allein_schutz: float = 1. # Schaden an der Figur ohne kämpfendes Tier


@dataclass(frozen=True)
class Klasse:
    kennung: str
    name: str
    nr: int            # Bild der Nachricht „wirkung“: Grundform 0 Stab, 1 Bogen, 2 Nahkampf. Alte Programme kennen nur diese drei.
    grundrolle: str
    tracht: str
    waffe: str
    gewand: str
    startteile: tuple
    weite: float       # Grundangriff
    schaden: int
    pause: float
    ansatz: float      # Zeit bis zum Treffer
    faehigkeit: dict   # die eine Klassenfähigkeit der Taste 1
    kuenste: tuple     # Klassenkünste 2 bis 5
    wege: tuple
    stand: Stand | None = None
    schwall: float = 1.       # Vielfaches bei jedem dritten Grundangriff
    trefferfokus: float = 0.  # Zugabe zu TREFFERFOKUS
    gefaehrte: Gefaehrte | None = None


# Preise und Pausen der Künste 2 bis 5 gelten für alle Klassen (StreamingAssets/Spielraum/Buch.json).
KUNSTFOKUS, KUNSTPAUSE = (17, 26, 12, 32), (5., 6.8, 10., 20.)
TIERRUF = 6.            # Sekunden, die ein Tierruf Gegner an das Tier bindet, wenn der Weg das vorsieht
TIERRUFWEITE = 8.       # und so weit um das Tier
TIERBISS = .564         # Grundangriffe fallen am Server seltener: Krieger 2,35 statt 4,17 Kraft je Sekunde. Bisse, Schläge im Takt und Gift sind genauso umgerechnet.
HUELLE = 4.             # Sekunden, die eine Schutzkunst hält
TIERHUELLE = 6.         # ihr Anteil am Tier
FROST = (1.52, 2.71)    # aufgehalten, verlangsamt
FALLE = dict(name="Dornfalle", text="Eine Dornfalle hält den ersten Gegner fest, der sie berührt.", hoechstens=3,
             dauer=25., scharf=.5, weite=8., radius=.75, kraft=1.89*1.3, fest=(1.6, .7), langsam=3.)
VORSTOSS = dict(radius=1.5, kraft=1.1)
BECKEN = dict(radius=4., dauer=6., heilung=.008)     # Anteil des Lebens je Sekunde
UEBERLAUFWEITE, NASSDAUER = 9., 6.
WECHSEL = dict(macht=.05, schwaeche=.08, dauer=6., weite=12.)
HALL = dict(nach=.85, kraft=.35, weite=9., dauer=3., hass=1.5, stufen=3, laeuterung=7.)
GIFT = dict(kraft=.095, stufen=5, dauer=8., schub=2., schubdauer=4.)   # Kraft je Stufe und Sekunde, umgerechnet mit TIERBISS
# Anteil der Schläge, die ins Leere gehen, sonst und im Nebel. Ein Zähler statt Würfel, damit Pech nie eine Gruppe tötet.
NEBEL = dict(vorbei=(.1, .25), heilung=.01, hass=2.5, knapp=3., sonst=1.5, offen=2.5, huelle=4.)
KNAPP = .45             # Sekunden bis zum Einschlag: Wer so knapp ausweicht, füllt eine Klassenkraft mit `verbrauch` bis `hoch`
STOSSWEITE = 2.6        # so nah muss das Ziel nach einem Sprung noch sein
AUSWEICHEN = dict(weite=4.25, pause=1.75, huete=.371)

_HILF = "Hilft außerhalb des Kampfes einem gefallenen Gefährten auf. Bleib dabei stehen."
_RUHIG = "Senkt deine Bedrohung bei allen Gegnern um 60 %."
_K = Rollenkunst
_AUF = _K("Aufhelfen", _HILF, 0, 1, 2.6, True)
_RUHE = _K("Zurücknehmen", _RUHIG, 0, 20, 99)
KUNST = {
    TANK:(_K("Herausforderung", "Der Gegner greift 4 s lang nur dich an. Ein ahnungsloser Gegner kommt allein zu dir.", 0, 8, 14),
          _K("Bannruf", "Alle Gegner im Umkreis von 8 m greifen dich 4 s lang an.", 18, 18, 8),
          _K("Deckung", "Du nimmst 6 s lang die Hälfte des Schadens auf dich, den der gewählte Gefährte erleidet.", 14, 14, 14, True), _AUF),
    HEILER:(_K("Lichtstrom", "Heilt dich oder den gewählten Gefährten.", 20, 1.8, 16, True),
            _K("Schutzlicht", "Ein Schild fängt 8 s lang Schaden für das gewählte Ziel ab.", 22, 8, 16, True),
            _K("Reinigung", "Entfernt Glutmal, Schlammgift und Bannfluch.", 12, 5, 16, True),
            _K("Wiederbelebung", "Holt einen Gefallenen auch mitten im Kampf mit 45 % Leben zurück. Bleib dabei stehen.", 35, 40, 12, True)),
    NAH:(_K("Kehlstoß", "Unterbricht den angesagten Angriff eines nahen Gegners.", 8, 11, 3.2),
         _K("Beinhieb", "Der Gegner läuft 5 s lang nur halb so schnell und steht kurz still.", 12, 14, 3.2), _RUHE, _AUF),
    FERN:(_K("Störschuss", "Unterbricht den angesagten Angriff eines Gegners.", 10, 12, 14),
          _K("Bannpfeil", "Hält einen Gegner 2,5 s fest. Bosse werden nur langsamer.", 15, 16, 14), _RUHE, _AUF),
    MAGIE:(_K("Gegenzauber", "Unterbricht den angesagten Angriff eines Gegners.", 12, 11, 12),
           _K("Sternfessel", "Fesselt einen Gegner 6 s lang. Jeder Treffer löst die Fessel. Wirkt nicht auf Bosse.", 18, 18, 12), _RUHE, _AUF),
    STUETZE:(_K("Wunder Punkt", "Der Gegner erleidet 8 s lang 8 % mehr Schaden und trifft selbst 12 % schwächer.", 12, 14, 10,
                bloesse=.08, schwaeche=.12, dauer=8),
             _K("Bannerruf", "Du und Gefährten im Umkreis von 12 m treffen 8 s lang 10 % härter.", 20, 24, 12, macht=.1, dauer=8),
             _K("Zuspruch", "Du oder der gewählte Gefährte erleidet 5 s lang 20 % weniger Schaden und erhält 25 Fokus.", 12, 12, 14, True,
                beistand=.2, fokus2=25, dauer=5), _AUF)}

_Z = Klassenkunst
KLASSEN = {k.kennung:k for k in (
    Klasse("magie", "Magier", 0, MAGIE, "robe", "stab", "nebel", ("Nebelrobe", "Sternstab"), 9., 19, .81, .56,
           dict(name="Sturmfessel", schaden=30, pause=5., fessel=1.65, stoeren=.45),
           (_Z("Frostkreis", "Ein Frostkreis trifft Gegner um dich.", "kreis", 1.89, 3.88, frost=True),
            _Z("Sternenfall", "Lässt mehrere Sternsplitter am Ziel einschlagen.", "ort", 1.85, 2.25, .56, 3, .232, ruf=True),
            _Z("Schutzhülle", "Eine Schutzhülle fängt Schaden ab.", "schutz", schutz=.392),
            _Z("Nachtzeichen", "Entfesselt mehrere Wellen um dich.", "kreis", 1.75, 5.89, .3, 5, .377)),
           (Weg("Licht", HEILER, 2, "Die Schutzhülle heilt dich um 16 % deines Lebens. Der Frostkreis trifft 15 % schwächer.", huellenheilung=.16, frostkraft=.85),
            Weg("Frost", MAGIE, 1, "Der Frostkreis hält Gegner doppelt so lange auf. Der Sternenfall trifft 10 % schwächer.", frostdauer=2., ruf=.9),
            Weg("Glut", MAGIE, 0, "Der Sternenfall trifft 20 % härter. Die Schutzhülle hält 20 % weniger aus.", ruf=1.2, schutz=.8))),
    Klasse("bogen", "Bogenschütze", 1, FERN, "leder", "bogen", "hirsch", ("Hirschleder", "Mondbogen"), 13., 14, .59, .50,
           dict(name="Zwillingspfeil", schaden=31, pause=4., fern=(6., 9)),
           (_Z("Fächerpfeile", "Drei Pfeile fliegen in einem schmalen Fächer.", "pfeile", 1.89*.56, 13., .34, winkel=(-.13, 0., .13)),
            _Z("Durchschuss", "Ein kräftiger Pfeil durchdringt sein Ziel.", "pfeile", 1.85*1.35, 13., .34, winkel=(0.,), durch=True, ruf=True),
            _Z("Windschutz", "Ein kurzes Ausweichfenster und ein leichter Schutz bewahren dich.", "schutz", schutz=.18, huete=.38),
            _Z("Pfeilregen", "Fünf Pfeile bestreichen einen weiten Fächer.", "pfeile", 1.03, 13., .34, winkel=(-.24, -.12, 0., .12, .24), durch=True)),
           (Weg("Präzision", FERN, 0, "Pfeile treffen ab 7 m Entfernung 20 % härter, unter 3 m 10 % schwächer.", fernblick=True),
            Weg("Fallen", FERN, 1, "Statt Fächerpfeilen legst du eine Dornfalle, die einen Gegner festhält. Höchstens drei Fallen.", falle=True),
            Weg("Späher", STUETZE, 2, "Wen du triffst, der erleidet 4 s lang 5 % mehr Schaden. Grundangriffe treffen 12 % schwächer.", grund=.88, spur=.05, kuenste=(
                _K("Zielmarke", "Der Gegner erleidet 8 s lang 9 % mehr Schaden und trifft selbst 10 % schwächer.", 12, 13, 18, bloesse=.09, schwaeche=.1, dauer=8),
                _K("Rückenwind", "Du und Gefährten im Umkreis von 18 m treffen 8 s lang 8 % härter.", 18, 20, 18, macht=.08, dauer=8),
                _K("Rauchschleier", "Dich oder den gewählten Gefährten trifft 4 s lang ein Drittel weniger Schaden.", 14, 15, 18, True, beistand=.33, dauer=4))))),
    Klasse("krieger", "Krieger", 2, NAH, "platte", "klinge", "glut", ("Glutplatte", "Schwert und Schild"), 2.8, 27, .82, .30,
           dict(name="Eisenwacht", schaden=34, pause=5.5, wacht=2.5),
           (_Z("Rundhieb", "Ein Rundhieb trifft Gegner in deiner Nähe.", "kreis", 1.89*1.12, 3.88*.8),
            _Z("Brecherhieb", "Ein kräftiger Hieb erschüttert Gegner um dich.", "kreis", 1.85*1.4, 2.25*1.1, ruf=True),
            _Z("Schildwall", "Ein verstärkter Schildwall fängt Schaden ab.", "schutz", schutz=.48),
            _Z("Sturmkreis", "Ein schwerer Rundschlag drängt nahe Gegner zurück.", "kreis", 2.1, 3.8)),
           (Weg("Schildwacht", TANK, 0, "Schutz hält 30 % mehr aus. Grundangriffe treffen 10 % schwächer.", schutz=1.3, grund=.9),
            Weg("Vorstoß", NAH, 1, "Ausweichen stößt alle Gegner auf dem Weg. Schutz hält 20 % weniger aus.", schutz=.8, vorstoss=True),
            Weg("Bannerträger", STUETZE, 2, "Du und Gefährten im Umkreis von 12 m treffen 5 % härter. Eigene Grundangriffe treffen 12 % schwächer.", grund=.88, banner=.05))),
    # Spiel/Flutrufer.cs. Grundangriff und Reichweite stehen zum Magier wie im Spiel (3,10 zu 3,05 Kraft je Sekunde).
    # Ein Schlag hebt 18 statt 9, weil er am Server nur alle .94 statt .46 s fällt: Je Sekunde steigt das Wasser wie im Spiel.
    # Die Zeiten der Wellen enthalten .3 s Ansatz wie der Frostkreis.
    Klasse("flutrufer", "Flutrufer", 0, MAGIE, "robe", "stab", "nebel", ("Nebelrobe", "Schöpfstab"), 8.3, 17, .94, .56,
           dict(name="Unterströmung", schaden=31, pause=5., durch=.3, langsam=1.6),
           (_Z("Strudel", "Ein Strudel zieht Gegner zu dir, bremst sie und unterbricht schwache.", "kreis", 2.3, 3.88, stoesse=((.3, 2.3, 1.),),
               bremse=2.6, stoert=True, fest=.7, sog=True, becken=True),
            _Z("Sturzwelle", "Eine Welle bricht über dem Ziel und zieht sich dann zurück. Beides trifft.", "ort", 4.4, 2.5,
               stoesse=((.85, 4.4, 1.), (1.27, 2.4, 1.)), ruf=True, stoert=True, naesst=True),
            _Z("Wassermantel", "Ein Mantel aus Wasser fängt vier Sekunden lang Schaden ab.", "schutz", schutz=.37),
            _Z("Springflut", "Vier Wellen laufen von dir aus, jede weiter als die vorige.", "kreis", 2.6, 5.6,
               stoesse=((.36, 2.6, .55), (.72, 2.6, .7), (1.08, 2.6, .85), (1.44, 2.6, 1.)))),
           (Weg("Quell", HEILER, 0, "Der Strudel hinterlässt ein Quellbecken, das dich und Gefährten heilt. Bei Flut läuft deine Heilung auf einen zweiten Verletzten über. Eigener Schaden 15 % schwächer.",
                kraft=.85, heilkraft=.88, ueberlauf=.15, becken=True, rollenhub=(-12., -12., 0., 0.), kuenste=(
                _K("Klares Wasser", "Heilt dich oder den gewählten Gefährten und senkt den Flutstand.", 20, 1.8, 16, True),
                _K("Wasserhaut", "Ein Schild fängt 8 s lang Schaden für das gewählte Ziel ab.", 22, 8, 16, True),
                _K("Auswaschen", "Entfernt Glutmal, Schlammgift und Bannfluch.", 12, 5, 16, True),
                _K("Ans Ufer holen", "Holt einen Gefallenen auch mitten im Kampf mit 45 % Leben zurück. Bleib dabei stehen.", 35, 40, 12, True))),
            Weg("Sturzflut", MAGIE, 1, "Bei Flut brechen deine großen Künste noch 8 % härter. Die Sturzwelle durchnässt Gegner: Sie erleiden 6 s lang 8 % mehr von dir.",
                kraft_hoch=1.35, nass=.08, kuenste=(
                _K("Wasser im Atem", "Unterbricht den angesagten Angriff eines Gegners.", 12, 11, 12),
                _K("Tümpel", "Hält einen Gegner 6 s lang fest. Jeder Treffer löst ihn. Wirkt nicht auf Bosse.", 18, 18, 12),
                _K("Untertauchen", _RUHIG, 0, 20, 99), _AUF)),
            Weg("Gezeiten", STUETZE, 2, "Kippt das Wasser zur Flut, trifft die Gruppe 6 s lang 5 % härter. Kippt es zur Ebbe, treffen nahe Gegner 8 % schwächer. Eigene Grundangriffe treffen 22 % schwächer.",
                grund=.78, wechsel=True, rollenhub=(20., -20., -20., 0.), kuenste=(
                _K("Unterspülen", "Der Gegner erleidet 8 s lang 8 % mehr Schaden und trifft selbst 12 % schwächer.", 12, 14, 12, bloesse=.08, schwaeche=.12, dauer=8),
                _K("Auflaufendes Wasser", "Du und Gefährten im Umkreis von 14 m treffen 8 s lang 9 % härter.", 20, 24, 14, macht=.09, dauer=8),
                _K("Ablaufendes Wasser", "Du oder der gewählte Gefährte erleidet 5 s lang 20 % weniger Schaden und erhält 25 Fokus.", 12, 12, 16, True,
                   beistand=.2, fokus2=25, dauer=5), _AUF))),
           stand=Stand("Flutstand", "Schwarzwasser und Unterströmung heben das Wasser, alle anderen Künste und deine Heilung senken es. "
                       "Bei Ebbe treffen die hebenden Künste härter. Strudel, Sturzwelle und Springflut brauchen Flut: Ohne sie treffen sie ein Drittel schwächer.",
                       ("Ebbe", "Stillwasser", "Flut"), 50., 30., 80., 6., (18., 15., -30., -35., -12., -45.), 1.2, 1.25, 1.1, grosse=(.65, 1.06)),
           schwall=2.08/1.1, trefferfokus=1.5),
    # Spiel/Glockenhueter.cs. Grundangriff und Reichweite stehen zum Krieger wie im Spiel (4,12 zu 4,17 Kraft je Sekunde).
    # Ein Schlag bringt 18 und 31 statt 11 und 19 Klang, weil er am Server nur alle 1,07 statt ,66 s fällt.
    Klasse("glockenhueter", "Glockenhüter", 2, NAH, "platte", "klinge", "glut", ("Glutplatte", "Glockenhammer"), 2.95, 30, 1.07, .30,
           dict(name="Handglocke", schaden=19, pause=5., faecher=(3.4, 1.1), langsam=2.4, fest=.6, schirm=(.1, .3, 1.67)),
           (_Z("Glockenschlag", "Ein tiefer Schlag trifft alle um dich und unterbricht schwache Gegner.", "kreis", 2., 3.88*.95,
               stoesse=((.3, 2., 1.),), stoert=True, fest=.7, hall=(.3, 3.88*.95*1.12, 2.)),
            _Z("Hammerfall", "Der Hammer fällt schwer vor dir nieder, erschüttert den Boden und unterbricht.", "ort", 3.1, 2.3,
               stoesse=((.3, 3.1, 1.),), ruf=True, stoert=True, fest=.9, griff=2.4, hall=(.3, 2.3*1.12, 3.1)),
            _Z("Klangwand", "Eine Wand aus Klang fängt vier Sekunden lang Schaden ab.", "schutz", schutz=.44, hall=(0., 2.8, 1.6), schirm=(.09, .62)),
            _Z("Sturmgeläut", "Drei Schläge rollen von dir aus, jeder weiter als der vorige.", "kreis", 1.05, 3.1*1.6,
               stoesse=((.32, 1.05, 1/1.6), (.7, 1.05, 1.3/1.6), (1.08, 1.05, 1.)), hall=(.3+.76, 3.1*1.6, 1.05*1.9))),
           (Weg("Bollwerk", TANK, 0, "Jeder Gegner, den dein Nachhall trifft, stärkt deinen Schild und wendet sich dir zu. Blocks bringen fast doppelt so viel Klang. Grundangriffe treffen 10 % schwächer.",
                grund=.9, schutz=1.15, hallschirm=(.025, .3), block=9., kuenste=(
                _K("Anläuten", "Der Gegner greift 4 s lang nur dich an. Ein ahnungsloser Gegner kommt allein zu dir.", 0, 8, 14),
                _K("Sturmglocke", "Alle Gegner im Umkreis von 8 m greifen dich 4 s lang an.", 18, 18, 8),
                _K("Schulterschluss", "Du nimmst 6 s lang die Hälfte des Schadens auf dich, den der gewählte Gefährte erleidet.", 14, 14, 14, True), _AUF)),
            Weg("Segen", HEILER, 1, "Dein Nachhall heilt dich und Gefährten im Umkreis von 9 m um 4 % deines Lebens. Heilen bringt Klang. Grundangriffe treffen 15 % schwächer.",
                grund=.85, heilkraft=.9, hallheilung=.04, nachheilung=.35, kuenste=(
                _K("Heilklang", "Heilt dich oder den gewählten Gefährten. Ab 40 Klang heilt der Nachhall dasselbe Ziel noch einmal.", 20, 1.8, 16, True),
                _K("Schutzläuten", "Ein Schild fängt 8 s lang Schaden für das gewählte Ziel ab.", 22, 8, 16, True),
                _K("Klarer Ton", "Entfernt Glutmal, Schlammgift und Bannfluch.", 12, 5, 16, True),
                _K("Weckruf", "Holt einen Gefallenen auch mitten im Kampf mit 45 % Leben zurück. Bleib dabei stehen.", 35, 40, 12, True))),
            Weg("Läuterung", NAH, 2, "Dein Nachhall trifft 30 % härter und läutert: Der Gegner erleidet 7 s lang 4 % mehr von dir, bis zu dreimal. Grundangriffe treffen 17 % schwächer, Klangwand hält 15 % weniger aus.",
                grund=.83, schutz=.85, hallkraft=1.3, laeutert=.04, kuenste=(
                _K("Stielstoß", "Unterbricht den angesagten Angriff eines nahen Gegners.", 8, 11, 3.2),
                _K("Dröhnen", "Der Gegner läuft 5 s lang nur halb so schnell und steht kurz still.", 12, 14, 3.2),
                _K("Abdämpfen", _RUHIG, 0, 20, 99), _AUF))),
           stand=Stand("Klang", "Hammertreffer, Handglocke und Blocks sammeln Klang. Eine große Kunst verbraucht ihn: Ab 40 folgt ein Nachhall, ab 80 folgen zwei.",
                       ("Stumm", "Anklang", "Vollklang"), 0., 40., 80., 8., sammelt=dict(treffer=18., dritter=31., faehigkeit=15., block=5., heilung=7.)),
           schwall=3.45/2.35),
    # Spiel/Wildhueter.cs und WildhueterKampf.cs. Grundangriff und Taste 1 sind die der Grundform, wie im Spiel.
    # Bindung, Einklang, Zähmen und Vertrauen kennt der Server nicht; jedes Tier gilt als ganz vertraut.
    Klasse("wildhueter", "Wildhüter", 2, NAH, "platte", "klinge", "glut", ("Glutplatte", "Speer & Kräutertasche"), 2.8, 27, .82, .30,
           dict(name="Eisenwacht", schaden=34, pause=5.5, wacht=2.5),
           (_Z("Dornenranke", "Ranken brechen um dich hervor, unterbrechen und verlangsamen Gegner.", "kreis", 1.6, 3.88,
               stoesse=((.3, 1.6, 1.),), bremse=3., stoert=True, fest=1.1),
            _Z("Hetze", "Dein Tier springt das Ziel an und trifft hart. Ohne Tier wirfst du selbst.", "ort", 2.9, tier="sprung", ohne_tier=.85, wurf=14.),
            _Z("Rindenhaut", "Eine Rindenhaut fängt Schaden für dich und dein Tier ab.", "schutz", schutz=.36, tierschild=.5),
            _Z("Wildruf", "Dein Tier ruft die Wildnis: vier Wellen treffen Gegner um das Tier.", "kreis", .9, 4.2,
               stoesse=((.36, .9, 1.), (.78, .9, 1.), (1.2, .9, 1.), (1.62, .9, 1.)), tier="ruf")),
           (Weg("Bär", TANK, 0, "Dein Tier stellt sich vor dich und zieht Gegner auf sich. Es erleidet 45 % weniger Schaden. Eigene Grundangriffe treffen 25 % schwächer.",
                grund=.75, schutz=1.2, tierkraft=.7/.9, tierschutz=.55, tierhaelt=True, bosshalt=1., tierschild=.9, grollen=(5., 3, 7., 5.), kuenste=(
                _K("Bärenruf", "Der Gegner greift 4 s lang dich und dein Tier an. Einen Wächter hält dein Tier nur 1 s, danach greift er dich an. Ein ahnungsloser Gegner kommt allein.", 0, 8, 14),
                _K("Grollen", "Alle Gegner im Umkreis von 8 m greifen 4 s lang dich und dein Tier an. Einen Wächter hält dein Tier nur 1 s.", 18, 18, 8),
                _K("Breiter Rücken", "Du nimmst 6 s lang die Hälfte des Schadens auf dich, den der gewählte Gefährte erleidet.", 14, 14, 14, True), _AUF)),
            # Speerwurf auf Abstand (O137, im Einzelspiel WildhueterKampf.cs, WurfWeite und WurfKraft) ist vorbereitet, aber aus:
            # Die Zahl steht noch nicht fest. Einschalten: wurf=(11., Anteil) eintragen und den Text wie im Spiel ergänzen.
            Weg("Kräuter", HEILER, 1, "Die Rindenhaut heilt dich, dein Tier und Gefährten im Umkreis von 12 m um 3 % des Lebens. Eigene Grundangriffe treffen 25 % schwächer.",
                grund=.75, tierkraft=.8/.9, tierschutz=.85, rundheilung=(.03, 12.), wellenheilung=(.03, 12.), kuenste=(
                _K("Kräuterumschlag", "Heilt dich oder den gewählten Gefährten.", 20, 1.8, 16, True),
                _K("Schutzrinde", "Ein Schild fängt 8 s lang Schaden für das gewählte Ziel ab.", 22, 8, 16, True),
                _K("Bittertrank", "Entfernt Glutmal, Schlammgift und Bannfluch.", 12, 5, 16, True),
                _K("Lebenswurzel", "Holt einen Gefallenen auch mitten im Kampf mit 45 % Leben zurück. Bleib dabei stehen.", 35, 40, 12, True))),
            Weg("Wolf", NAH, 2, "Dein Tier jagt, was du angreifst, und trifft 50 % härter als vor der Spezialisierung. Eigene Grundangriffe treffen 28 % schwächer.",
                grund=.72, schutz=.9, tierkraft=1.35/.9, kuenste=(
                _K("Kehlbiss", "Unterbricht den angesagten Angriff eines nahen Gegners.", 8, 11, 3.2),
                _K("Fährtenschlinge", "Der Gegner läuft 5 s lang nur halb so schnell und steht kurz still.", 12, 14, 3.2),
                _K("Untertauchen", _RUHIG, 0, 20, 99), _AUF))),
           gefaehrte=Gefaehrte((Tierart("wolf", "Wolf", .9*TIERBISS, .95, .2, .85, 7.4, .97, 1.05),
                                Tierart("baer", "Braunbär", .9*1.25*TIERBISS, 1.35, .32, 1.5, 6.2, 1.17)),
                               leine=18., rueckzug=.22, wieder_da=.55, erholung=.03, ohnmacht=60., erwacht=.35, ruhe=1/90, allein=1.2, allein_schutz=.85)),
    # Spiel/Spielmann.cs. Grundangriff und Reichweite stehen zum Krieger wie im Spiel (3,94 zu 4,17 Kraft je Sekunde).
    # Ein Streich bringt 7,3 und 12,1 statt 4,5 und 7,5 Takt, weil er am Server nur alle ,97 statt ,6 s fällt.
    Klasse("spielmann", "Spielmann", 2, NAH, "platte", "klinge", "glut", ("Glutplatte", "Laute und Klinge"), 2.85, 26, .97, .30,
           dict(name="Schriller Ton", schaden=18, pause=5., faecher=(4.2, .8), langsam=2., schirm=(.08, .3, 1.67)),
           (_Z("Kreistanz", "Du drehst dich einmal im Kreis, triffst alle um dich und unterbrichst schwache Gegner.", "kreis", 1.95, 3.88*.95,
               stoesse=((.3, 1.95, 1.),), stoert=True, fest=.6),
            _Z("Ausfallschritt", "Ein tiefer Stoß trifft Gegner vor dir hart und unterbricht schwache.", "ort", 3., 2.,
               stoesse=((.3, 3., 1.),), ruf=True, stoert=True, fest=.8, griff=2.6),
            _Z("Schutzweise", "Eine ruhige Weise fängt vier Sekunden lang Schaden ab.", "schutz", schutz=.44),
            _Z("Großes Finale", "Drei Akkorde laufen von dir aus, jeder weiter als der vorige.", "kreis", 1.05, 3.*1.6,
               stoesse=((.32, 1.05, 1/1.6), (.72, 1.05, 1.3/1.6), (1.12, 1.05, 1.)))),
           (Weg("Taktgeber", STUETZE, 0, "Im Refrain treffen du und Gefährten im Umkreis von 14 m 5 % härter, beim Tusch 8 %. Eigene Grundangriffe treffen 8 % schwächer.",
                grund=.92, schlagmacht=(14., 1.5, .05, .08), kuenste=(
                _K("Spottvers", "Der Gegner erleidet 8 s lang 8 % mehr Schaden und trifft selbst 12 % schwächer.", 12, 14, 12, bloesse=.08, schwaeche=.12, dauer=8),
                _K("Marschlied", "Du und Gefährten im Umkreis von 14 m treffen 8 s lang 9 % härter.", 20, 24, 14, macht=.09, dauer=8),
                _K("Zuruf", "Du oder der gewählte Gefährte erleidet 5 s lang 20 % weniger Schaden und erhält 25 Fokus.", 12, 12, 14, True,
                   beistand=.2, fokus2=25, dauer=5), _AUF)),
            Weg("Trostlied", HEILER, 1, "Im Refrain heilt jeder Schlag dich und Gefährten im Umkreis von 9 m, beim Tusch stärker. Heilen hebt den Takt. Grundangriffe treffen 15 % schwächer.",
                grund=.85, heilkraft=.9, schlagheilung=(9., .008, .012), kuenste=(
                _K("Trostweise", "Heilt dich oder den gewählten Gefährten und hebt den Takt.", 20, 1.8, 16, True),
                _K("Schutzlied", "Ein Schild fängt 8 s lang Schaden für das gewählte Ziel ab.", 22, 8, 16, True),
                _K("Reine Stimme", "Entfernt Glutmal, Schlammgift und Bannfluch.", 12, 5, 16, True),
                _K("Weckruf", "Holt einen Gefallenen auch mitten im Kampf mit 45 % Leben zurück. Bleib dabei stehen.", 35, 40, 12, True))),
            Weg("Klingentanz", NAH, 2, "Im Refrain schneidet deine Klinge bei jedem Schlag alle Gegner dicht um dich, beim Tusch tiefer. Die Schutzweise hält 10 % weniger aus.",
                schutz=.9, schlaghieb=(2.7, .42, .68), kuenste=(
                _K("Dazwischenfahren", "Unterbricht den angesagten Angriff eines nahen Gegners.", 8, 11, 3.2),
                _K("Stolperschritt", "Der Gegner läuft 5 s lang nur halb so schnell und steht kurz still.", 12, 14, 3.2),
                _K("Pause", _RUHIG, 0, 20, 99), _AUF))),
           stand=Stand("Takt", "Treffer und Künste heben den Takt, er sinkt ständig. Auf den Schlag ausgelöst hebt eine Kunst ihn doppelt und trifft härter. "
                       "Ab 60 läuft der Refrain, ab 90 der Tusch.",
                       ("Auftakt", "Refrain", "Tusch"), 0., 60., 90., 14.,
                       sammelt=dict(treffer=7.3, dritter=12.1, kunst=12., getroffen=26., heilung=8.),
                       schlag=1.2, fenster=.2, kraft_schlag=1.15, sinken=(5., 14.)),
           schwall=3./2.05),
    # Spiel/Schattenklinge.cs. Grundangriff und Reichweite stehen zum Krieger wie im Spiel (3,75 zu 4,17 Kraft je Sekunde).
    # Ein Stich bringt 12,8 und 22,4 statt 8 und 14 Schatten, weil er am Server nur alle ,64 statt ,4 s fällt.
    Klasse("schattenklinge", "Schattenklinge", 2, NAH, "leder", "klinge", "hirsch", ("Hirschleder", "Zwillingsdolche"), 2.7, 15, .64, .20,
           dict(name="Nachsetzen", schaden=21, pause=5., satz=1.1, langsam=1.4),
           (_Z("Fächerschnitt", "Beide Klingen schneiden einmal rundum und unterbrechen schwache Gegner.", "kreis", 2.6, 3.88*.8,
               stoesse=((.3, 2.6, 1.),), stoert=True, fest=.7),
            _Z("Schattenstoß", "Du verschwindest und stichst dem Ziel in den Rücken. Unterbricht schwache Gegner.", "ort", 8., 1.5,
               stoesse=((.3, 8., 1.),), ruf=True, stoert=True, fest=.9, sprung=11.86, neben=.4),
            _Z("Rauchhülle", "Rauch fängt vier Sekunden lang Schaden ab und bremst nahe Gegner.", "schutz", schutz=.3, qualm=(3.4, 2.)),
            _Z("Klingensturm", "Fünf Schnitte rundum, während du dich weiterbewegst.", "kreis", 1.35, 2.9,
               stoesse=tuple((round(.31+.26*n, 2), 1.35, 1.) for n in range(5)))),
           (Weg("Hinterhalt", NAH, 0, "Aus dem Schatten treffen deine großen Künste 65 % statt 50 % härter.", kraft_hoch=1.65, kuenste=(
                _K("Knaufschlag", "Unterbricht den angesagten Angriff eines nahen Gegners.", 8, 11, 3.2),
                _K("Kniekehle", "Der Gegner läuft 5 s lang nur halb so schnell und steht kurz still.", 12, 14, 3.2),
                _K("Abtauchen", _RUHIG, 0, 20, 99), _AUF)),
            Weg("Gift", NAH, 1, "Deine Dolche vergiften, bis zu fünfmal. Trifft eine große Kunst aus dem Schatten, wirkt das Gift 4 s lang doppelt so schnell. Grundangriffe treffen 30 % schwächer.",
                grund=.7, gift=True, kuenste=(
                _K("Knaufschlag", "Unterbricht den angesagten Angriff eines nahen Gegners.", 8, 11, 3.2),
                _K("Kniekehle", "Der Gegner läuft 5 s lang nur halb so schnell und steht kurz still.", 12, 14, 3.2),
                _K("Abtauchen", _RUHIG, 0, 20, 99), _AUF)),
            Weg("Nebeltanz", TANK, 2, "Jeder zehnte Schlag geht ins Leere, im Nebel jeder vierte. Jeder davon bringt dir 1 % deines Lebens zurück. Nebel entsteht, wenn du einem Schlag ausweichst, eine große Kunst aus dem Schatten triffst oder die Rauchhülle wirkst. Grundangriffe treffen 26 % schwächer.",
                grund=.74, schutz=1.15, nebel=True, kuenste=(
                _K("Anlocken", "Der Gegner greift 4 s lang nur dich an. Ein ahnungsloser Gegner kommt allein zu dir.", 0, 8, 14),
                _K("Pfiff vom Dach", "Alle Gegner im Umkreis von 8 m greifen dich 4 s lang an.", 18, 18, 8),
                _K("Dazwischengehen", "Du nimmst 6 s lang die Hälfte des Schadens auf dich, den der gewählte Gefährte erleidet.", 14, 14, 14, True), _AUF))),
           stand=Stand("Schatten", "Dolchtreffer und Ausweichen sammeln Schatten. Zwischen 70 und 100 treffen Fächerschnitt, Schattenstoß und Klingensturm viel härter "
                       "und verbrauchen 40. Bei 100 wirst du gesehen und fällst auf 30 zurück.",
                       ("Im Licht", "Zwielicht", "Im Schatten"), 0., 35., 70., 10.,
                       sammelt=dict(treffer=12.8, dritter=22.4, faehigkeit=10., ausweichen=20., vorbei=6.),
                       grosse=(.8, 1.5), verbrauch=40., rest=30.),
           schwall=2.1/1.2),
)}
OHNE = Weg("", "", 0, "")


def weg(h):
    """Der gewählte Weg; ohne Wahl oder nach einem unbekannten Eintrag gelten neutrale Werte."""
    w = KLASSEN[h.rolle].wege
    return w[h.weg-1] if 1<=h.weg<=len(w) else OHNE


def rolle(h):
    return weg(h).rolle or KLASSEN[h.rolle].grundrolle


def platz(h):
    """Platz in der Fünfergruppe, den die Figur jetzt ausfüllt."""
    return PLATZ.get(rolle(h), 2)


def kuenste(h):
    eigen = weg(h).kuenste
    return eigen+KUNST[rolle(h)][len(eigen):]


assert all(len(k.wege)==3 and len(k.kuenste)==4 for k in KLASSEN.values())
