"""Feste Inhalte der Seiten. Nur, was es im Spiel gibt; Geplantes steht als geplant da."""
# Wege: (Name, Aufgabe, was er tut, Stand). Stand: "da" spielbar, "" in Arbeit, sonst spielbar und im Spiel noch unter diesem Namen.
KLASSEN = [
    dict(id="krieger", name="Krieger", waffe="Schwert und Schild",
         satz="Du hieltest den Weg frei, bis die anderen durch waren.",
         was="Nahkampf und Schutz. Hiebe und Blocks sammeln Wucht, fünf Wucht verstärken die nächste Kunst.",
         wege=[("Schildwacht", "Tank", "Dein Schutz hält mehr aus, deine Hiebe treffen schwächer.", "da"),
               ("Vorstoß", "Schaden", "Dein Ausweichen stößt Gegner aus dem Weg.", "da"),
               ("Bannerträger", "Unterstützung", "Wer nah bei dir steht, trifft härter.", "da")]),
    dict(id="bogen", name="Bogenschütze", waffe="Mondbogen",
         satz="Du schossest Feuerpfeile, damit sie den Weg fanden.",
         was="Fernkampf und Fallen. Fernschüsse sammeln Ruhe, fünf Ruhe stärken die nächste Kunst.",
         wege=[("Präzision", "Schaden", "Pfeile treffen auf Abstand härter, aus nächster Nähe schwächer.", "da"),
               ("Fallen", "Schaden und Kontrolle", "Eine Dornfalle hält einen Gegner fest.", "da"),
               ("Späher", "Unterstützung", "Wen du triffst, der erleidet kurz mehr Schaden.", "da")]),
    dict(id="magier", name="Magier", waffe="Sternstab",
         satz="Du hieltest ein Licht über dem Wasser.",
         was="Zauber aus mittlerer Entfernung. Stabtreffer sammeln Glut, fünf Glut verstärken den nächsten Zauber.",
         wege=[("Glut", "Schaden", "Der Sternenfall trifft härter, die Schutzhülle hält weniger aus.", "da"),
               ("Frost", "Schaden und Kontrolle", "Der Frostkreis hält Gegner doppelt so lange auf.", "da"),
               ("Licht", "Heiler", "Die Schutzhülle heilt dich, der Frostkreis trifft schwächer.", "da")]),
    # Texte aus dem Spiel: Spiel/Glockenhueter.cs, Wildhueter.cs, Flutrufer.cs, Schattenklinge.cs, Spielmann.cs und Netzklassen.cs.
    dict(id="glockenhueter", name="Glockenhüter", waffe="Glockenhammer",
         satz="Du hast geläutet, bis das Seil riss.",
         was="Langsame, schwere Schläge im Nahkampf. Hammertreffer sammeln Klang, mit genug Klang hallen deine großen Künste nach.",
         wege=[("Bollwerk", "Tank", "Dein Nachhall stärkt deinen Schild und zieht Gegner auf dich, deine Hiebe treffen schwächer.", "da"),
               ("Segen", "Heiler", "Dein Nachhall heilt dich und Gefährten in der Nähe.", "da"),
               ("Läuterung", "Schaden", "Dein Nachhall trifft härter, und der Gegner erleidet danach mehr von dir.", "da")]),
    dict(id="wildhueter", name="Wildhüter", waffe="Speer und Kräutertasche",
         satz="Du folgtest den Tieren bergauf und nahmst mit, wen du fandest.",
         was="Nahkampf mit dem Speer, ein Tier an deiner Seite. Treffer sammeln Bindung, fünf Bindung verstärken die nächste Kunst und dein Tier. In der gemeinsamen Welt rufst du Wolf oder Braunbär.",
         wege=[("Bär", "Tank", "Dein Tier stellt sich vor dich, zieht Gegner auf sich und hält mehr aus.", "da"),
               ("Kräuter", "Heiler", "Deine Rindenhaut heilt dich, dein Tier und Gefährten in der Nähe.", "da"),
               ("Wolf", "Schaden", "Dein Tier jagt, was du angreifst, und trifft härter.", "da")]),
    dict(id="flutrufer", name="Flutrufer", waffe="Schöpfstab",
         satz="Du hieltest das Wasser von einer Tür fern, gerade lange genug.",
         was="Wasserzauber aus mittlerer Entfernung. Schwarzwasser hebt deinen Flutstand, bei Flut treffen deine großen Künste härter.",
         wege=[("Quell", "Heiler", "Dein Strudel hinterlässt ein Quellbecken, das dich und Gefährten heilt.", "da"),
               ("Sturzflut", "Schaden", "Bei Flut brechen deine großen Künste noch härter, die Sturzwelle durchnässt Gegner.", "da"),
               ("Gezeiten", "Unterstützung", "Steigt das Wasser zur Flut, trifft die Gruppe härter. Fällt es zur Ebbe, treffen nahe Gegner schwächer.", "da")]),
    dict(id="schattenklinge", name="Schattenklinge", waffe="Zwillingsdolche",
         satz="Du liefst über die Dächer und schnittest die Boote los.",
         was="Schnelle Stiche im Nahkampf. Treffer und knappes Ausweichen sammeln Schatten, aus dem Schatten treffen deine großen Künste härter.",
         wege=[("Hinterhalt", "Schaden", "Aus dem Schatten treffen deine großen Künste noch härter.", "da"),
               ("Gift", "Schaden", "Deine Dolche vergiften. Nach einer großen Kunst aus dem Schatten wirkt das Gift schneller, deine Hiebe treffen schwächer.", "da"),
               ("Nebeltanz", "Tank", "Ein Teil der Schläge geht ins Leere, im Nebel mehr, und jeder davon heilt dich ein wenig. Deine Hiebe treffen schwächer.", "da")]),
    dict(id="spielmann", name="Spielmann", waffe="Laute und Klinge",
         satz="Du spieltest weiter, damit sie im Dunkeln die Richtung hörten.",
         was="Nahkampf im Takt. Wer dranbleibt, spielt sich in den Refrain, und Künste auf den Schlag wirken stärker.",
         wege=[("Taktgeber", "Unterstützung", "Im Refrain treffen du und Gefährten in der Nähe härter.", "da"),
               ("Trostlied", "Heiler", "Im Refrain heilt jeder Schlag dich und Gefährten in der Nähe, deine Hiebe treffen schwächer.", "da"),
               ("Klingentanz", "Schaden", "Im Refrain schneidet deine Klinge alle Gegner dicht um dich, die Schutzweise hält weniger aus.", "da")]),
]
VOELKER = [
    dict(name="Menschen", glaube="Sie vergessen am schnellsten und schreiben deshalb alles auf.", streit="Man wirft ihnen vor, zu nah am Wasser zu bauen."),
    dict(name="Zwerge", glaube="Sie gossen die Glocken. Der Guss war gut, jemand hat ihn verändert.", streit="Man wirft ihnen vor, ihr Wissen nicht herzugeben."),
    dict(name="Elfen", glaube="Sie hören die Flut zuerst.", streit="Man wirft ihnen vor, zu lange geschwiegen zu haben."),
]
VOELKER_IN_ARBEIT = [  # Doku/Geschichte/Handlungsbogen.md
    dict(name="Orks", glaube="Wen die Flut verschont, der schuldet den anderen alles.", heimat="Sie leben als Erzbrecher und Lastträger am Roten Kessel."),
    dict(name="Gratvolk", glaube="Groß und gehörnt. Sie ritzen den Stand jeder Flut in den Fels.", heimat="Sie wohnen in Steinhäusern hoch über dem Bruch."),
    dict(name="Flutgeborene", glaube="Die Flut zerstört nicht, sie behält. Also kann man etwas zurückholen.", heimat="Sie leben in Pfahlhäusern am Rand des Wassers. Feine aschgraue Linien zeichnen ihre Haut."),
]
HERKUNFT = [
    ("Aschenvolk", "Die Aschenleute vom Salzgrat hüten die Wachfeuer über dem Gezeitenkloster."),
    ("Gezeitenvolk", "Das Gezeitenvolk des Sonnenhafens liest Strom und Flut von den Molen."),
    ("Glockenhirten", "Die Glockenhirten treiben ihre Herden zwischen den Glocken des Bruchs."),
]
FLUT = [
    ("Ruhe", "Orte wachsen, Wege werden sicher, Vorräte und Dämme entstehen."),
    ("Vorzeichen", "Tiere ziehen fort, Glocken klingen falsch, das Wasser wird dunkel."),
    ("Flutnacht", "Wer vorgesorgt hat, verliert wenig. Wer nicht, verliert viel."),
    ("Danach", "Neue Gerufene erwachen, Verschluckte werden vermisst."),
]
ORTE = [("fernblick", "Über dem Bruch"), ("markt", "Schmiedewacht"), ("wald", "Im Wald")]
ZEITEN = [("tag", "Tag"), ("daemmerung", "Dämmerung"), ("nacht", "Nacht"), ("regen", "Regen")]
FRAGEN = [
    ("Wie verbinde ich meine Figur mit dem Konto?", "Lass dir im Spiel einen Kopplungscode geben. Er gilt zehn Minuten. Den Code trägst du hier unter „Mein Konto“ ein. Die Anzeige dafür fehlt im Spiel noch."),
    ("Was ist die Hauptfigur?", "Sie bezahlt im Auktionshaus, und ihre Post bekommt die Ware. Du kannst sie jederzeit wechseln. Laufende Gebote bleiben bei der Figur, die geboten hat."),
    ("Wo landet, was ich ersteigere?", "In der Post der Figur, die gekauft hat. Abholen kannst du es hier ins Lager oder im Spiel am Marktstand."),
    ("Bekomme ich mein Gebot zurück, wenn mich jemand überbietet?", "Ja, vollständig und sofort, per Post."),
    ("Kostet das echtes Geld?", "Nein. Das Auktionshaus kennt nur Münzen aus dem Spiel."),
    ("Warum kann ich gerade nichts verschieben?", "Kämpft deine Figur, tauscht sie gerade oder liegt sie am Boden, bleibt ihr Besitz, wo er ist. Spielt sie, braucht die Tasche einen Marktstand in der Nähe. Das Lager geht immer."),
    ("Zählen meine Solo-Spielstände?", "Nein. Solo und gemeinsame Welt sind getrennt. Aus einem Solo-Spielstand kommt nichts ins Auktionshaus."),
    ("Ich habe mein Kennwort vergessen.", "Unter „Anmelden“ findest du „Kennwort vergessen“. Der Link gilt 30 Minuten und genau einmal."),
]
FAECHER = ("Gewand", "Armreif", "Stiefel", "Amulett", "Ring")
GUETE = ("Schlicht", "Magisch", "Selten", "Episch", "Legendär", "Unikat")
STAND = {"offen":"läuft", "angehalten":"angehalten", "verkauft":"verkauft", "abgelaufen":"abgelaufen", "zurueckgezogen":"zurückgezogen", "zurückgezogen":"zurückgezogen", "beendet":"beendet"}
ORTNAME = {"tasche":"Tasche", "lager":"Lager", "angelegt":"angelegt"}
WAREN = {'holz': 'Holz', 'stein': 'Stein', 'korn': 'Korn', 'erz': 'Erz', 'trank': 'Trank', 'fell': 'Fell', 'honig': 'Honig', 'wachs': 'Wachs', 'leder': 'Leder'}
VORLAGEN = {
    'satz0_platz0':'Obsidiankorsage (Gewand)',
    'satz0_platz1':'Schmiedegold (Armreif)',
    'satz0_platz2':'Schwarzleder (Stiefel)',
    'satz0_platz3':'Funkenherz (Amulett)',
    'satz0_platz4':'Siegelring der Glut (Ring)',
    'satz1_platz0':'Nachtseide (Gewand)',
    'satz1_platz1':'Sturmreif (Armreif)',
    'satz1_platz2':'Donnerschritt (Stiefel)',
    'satz1_platz3':'Saphirstern (Amulett)',
    'satz1_platz4':'Ring der Loge (Ring)',
    'satz2_platz0':'Perlmuttgewand (Gewand)',
    'satz2_platz1':'Muschelgold (Armreif)',
    'satz2_platz2':'Gischtstiefel (Stiefel)',
    'satz2_platz3':'Träne der Flut (Amulett)',
    'satz2_platz4':'Perlenring (Ring)',
    'satz3_platz0':'Kleid der Leere (Gewand)',
    'satz3_platz1':'Nachtsplitter (Armreif)',
    'satz3_platz2':'Mondpfad (Stiefel)',
    'satz3_platz3':'Dunkles Auge (Amulett)',
    'satz3_platz4':'Ring der Finsternis (Ring)',
}  # Wie Server/besitz.py; test_website.py vergleicht beide.

KANAL = {"umgebung":"Umgebung", "gruppe":"Gruppe", "gilde":"Gilde", "fluestern":"Flüstern"}
# Name, Erklärung, Hinweis beim Ändern. Voreinstellungen und Grenzen: REGELN in Server/chat.py
CHATREGEL = {
    "an":("Chat eingeschaltet", "Umgebung, Gruppe, Gilde und Flüstern in der gemeinsamen Welt.", "Nein schaltet den Chat für alle sofort ab."),
    "tage":("Protokoll aufbewahren", "Danach werden Zeilen gelöscht. Gemeldete bleiben, bis das Ticket ebenso lange erledigt ist.", ""),
    "kontakt":("Links, Mailadressen und Telefonnummern erlaubt", "Nein schützt vor Werbung und davor, dass Fremde Kontaktdaten erfragen.", ""),
    "fremde":("Fremde dürfen flüstern, solange niemand etwas anderes einstellt", "Bei Nein flüstern nur Bekannte. Jede Figur kann das für sich ändern.", ""),
}
