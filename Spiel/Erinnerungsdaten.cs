using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Eigene Geschichte („Die Gerufenen“, Ebene 1), erster Abschnitt je Volk und Herkunft: Spur, Ort, der Verlorene, Entscheidung.
// Nur Daten; den Ablauf macht Erinnerungsweg.cs. Neues Volk oder neue Herkunft: hier ein Eintrag, sonst nichts.
// Regeln für neue Texte:
// - Viele Spieler erleben dieselbe Geschichte. Der verlorene Mensch war deshalb für viele da (Fährmann, Hirte, Lehrmeisterin),
//   nie Bruder, Mutter oder „dein“ Gefährte. Es bleibt offen, ob und wer ihn später zurückbringt.
// - Fundstücke sieht nur der Finder. Kein Text behauptet, der Ort oder die Leute hätten sich für alle verändert.
// - Wer die Glocken verändert hat und was die Flut treibt, beantworten erst die Raids.
public sealed class Erinnerungsschritt {
 public string ziel,aktion,text,person;public int zone=-1;public Vector2 versatz;public string nurNachts;
 public int stoff=-1,menge,splitter;
 public Erinnerungsschritt Nachts(string beiTag){nurNachts=beiTag;return this;}
 public Erinnerungsschritt Gabe(int art,int zahl,int sonst){stoff=art;menge=zahl;splitter=sonst;return this;}
}
public sealed class Erinnerungsauftrag {
 public readonly string titel,anfang;public readonly Erinnerungsschritt[] schritte;
 public bool wahl; // Zwei Schritte zur Wahl, einer genügt; beide geben denselben Lohn.
 public Erinnerungsauftrag(string titel,string anfang,params Erinnerungsschritt[] schritte){this.titel=titel;this.anfang=anfang;this.schritte=schritte;}
}
public sealed class Erinnerungsgeschichte {
 public readonly string verloren;public readonly Erinnerungsauftrag[] auftraege;
 public Erinnerungsgeschichte(string verloren,params Erinnerungsauftrag[] auftraege){this.verloren=verloren;this.auftraege=auftraege;}
}
public static class Erinnerungsdaten {
 public const string Schmied=SchmiedPerson.Id,Vesper=Fahrt.VesperPerson;
 // Nur Schmied und Vesper: Wirt und Bäcker gibt es erst, wenn der Spieler Schankstube und Backplatz gebaut hat.
 // Person: Grundform und „mit …“
 public static readonly Dictionary<string,(string wer,string mit)> Leute=new Dictionary<string,(string,string)>{{Schmied,("Der Schmied","dem Schmied")},{Vesper,("Vesper","Vesper")}};
 static Erinnerungsschritt O(string ziel,string aktion,int zone,float x,float z,string text)=>new Erinnerungsschritt{ziel=ziel,aktion=aktion,zone=zone,versatz=new Vector2(x,z),text=text};
 static Erinnerungsschritt R(string person,string text,string ziel=null)=>new Erinnerungsschritt{person=person,ziel=ziel??"Sprich mit "+Leute[person].mit,text=text};
 static Erinnerungsauftrag Wahl(string titel,string anfang,Erinnerungsschritt a,Erinnerungsschritt b)=>new Erinnerungsauftrag(titel,anfang,a,b){wahl=true};
 public static Erinnerungsgeschichte Fuer(int volk,int herkunft)=>Alle.TryGetValue((volk,herkunft),out var g)?g:null;

 public static readonly Dictionary<(int volk,int herkunft),Erinnerungsgeschichte> Alle=new Dictionary<(int,int),Erinnerungsgeschichte>{
  // ---------------------------------------------------------------- Aschenvolk
  {(0,0),new Erinnerungsgeschichte("Marte, die Feuerwärtin",
   new Erinnerungsauftrag("Der freie Platz","Du kamst fremd ans Feuer, und jemand rief dich herein. Wer das war, fehlt dir.",
    R(Schmied,"Ist dir das auch aufgefallen? Am Feuer bleibt immer ein Platz frei. Wir rücken zusammen, jeden Abend, und keiner weiß, für wen."),
    O("Sieh dich an der Brandspur um","Aufheben",15,4,-4,"Ein Holzbecher, am Rand verkohlt. Deine Hand kennt ihn. Am ersten Abend war heiße Milch darin.")),
   new Erinnerungsauftrag("Die lange Bank","Den Becher gab dir jemand. Drüben im Köhlerlager stand früher ein großes Feuer.",
    O("Such die alte Feuerstelle im Köhlerlager","Ansehen",7,-5,4,"Die Bank ist aus lauter Stücken gemacht. Jedes Mal, wenn jemand dazukam, wurde sie ein wenig länger. Das letzte Stück ist deines.")),
   new Erinnerungsauftrag("Na komm, Fremder","Jemand hat die Bank verlängert, immer wieder. Vielleicht hörst du die Stimme, wenn es still ist.",
    O("Lausche nachts im Kohlenwald","Lauschen",1,6,5,"„Na komm, Fremder, hier ist noch Platz.“ Marte. So hieß sie, die Feuerwärtin. Sie hat jeden hereingerufen, nicht nur dich.").Nachts("Bei Tag rauscht hier nur das Laub. Komm wieder, wenn es dunkel ist."),
    R(Vesper,"Marte? Der Name sagt mir nichts. Aber ich stelle jeden Abend einen Becher zu viel hin. Ich dachte immer, ich zähle falsch.")),
   Wahl("Noch ein Platz","Du weißt jetzt, wer fehlt. Niemand sonst erinnert sich.",
    R(Schmied,"Marte also. Gut, dass du es sagst. Ein leerer Platz ist leichter auszuhalten, wenn er einen Namen hat.","Erzähl dem Schmied von Marte"),
    O("Stell den Becher ans Lagerfeuer und sag nichts","Becher hinstellen",0,6.5f,6.5f,"Du stellst den Becher dorthin, wo es warm ist. Mehr musst du heute niemandem erklären.")))},
  {(1,0),new Erinnerungsgeschichte("Borgast, der Schürmeister",
   new Erinnerungsauftrag("Ruß unter den Nägeln","Deine Sippe schürte die Feuer am Salzgrat. In der Flutnacht brannte eines weiter, und niemand war mehr da.",
    R(Schmied,"Du hältst die Zange wie jemand, der es gelernt hat. So greift man nur, wenn man lange an großen Feuern stand. Am Rußkamm lagen welche."),
    O("Such am Rußkamm nach den alten Feuern","Aufheben",20,3,2,"Ein Schürhaken, kürzer als üblich. Für Zwergenhände gemacht. In den Griff sind Kerben geschnitten, eine für jede Nachtwache.")),
   new Erinnerungsauftrag("Das Feuer, das blieb","Jemand hat Nachtwachen gezählt. Von der Aschenkanzel sieht man zum Salzgrat hinüber.",
    O("Schau von der Aschenkanzel zum Salzgrat","Hinübersehen",21,3,-3,"Dort drüben brannte es noch, als alles andere dunkel war. Ein Feuer brennt nicht von allein weiter. Jemand hat nachgelegt.")),
   new Erinnerungsauftrag("Nachlegen","Einer ist geblieben, damit das Feuer nicht ausging. Vielleicht fällt dir der Name ein, wenn du tust, was er tat.",
    O("Leg nachts am Kohlenmeiler nach","Nachlegen",22,0,-7,"Funken steigen auf. „Erst nachlegen, dann reden“, brummt es in deinem Kopf. Borgast. Der Schürmeister. Er hat jedem im Lager das Feuermachen beigebracht.").Nachts("Ein Wachfeuer schürt man bei Nacht. Komm wieder, wenn es dunkel ist.").Gabe(0,1,3),
    R(Vesper,"Ein Feuer in der Flutnacht? Ja, ich habe eines gesehen, vom Ufer aus. Einige fanden daran die Richtung. Ich wusste nie, wem ich danken soll.")),
   Wahl("Wer nachlegt","Borgast blieb am Feuer, damit andere den Weg fanden.",
    R(Schmied,"Borgast. Den Namen merke ich mir. Und den Satz auch: erst nachlegen, dann reden. Der könnte von mir sein.","Erzähl dem Schmied von Borgast"),
    O("Schneide an der Brandspur still eine Kerbe in den Schürhaken","Kerbe schneiden",15,-4,-4,"Eine Kerbe mehr, für seine letzte Wache. Der Haken bleibt bei dir. Wer ihn hält, weiß, was zu tun ist.")))},
  {(2,0),new Erinnerungsgeschichte("Siral, der drüben das Licht hob",
   new Erinnerungsauftrag("Eines zu wenig","Jede Nacht zähltest du die Feuer am anderen Ufer. Eines erlosch, bevor die Flut kam.",
    R(Vesper,"Du zählst noch immer, nicht wahr? Ich sehe es an deinen Lippen. Am Wehr hattet ihr einen guten Platz zum Hinüberschauen."),
    O("Such am versunkenen Wehr deinen alten Platz","Hinsetzen",8,-8,3,"Der Stein ist glatt gesessen. In den Moder sind Striche geritzt, Nacht für Nacht. Beim letzten bricht die Reihe ab.")),
   new Erinnerungsauftrag("Das andere Ufer","Du kennst das Feuer nur aus der Ferne. Diesmal gehst du hinüber.",
    O("Such auf der Reiherinsel die Feuerstelle","Ansehen",24,3,4,"Eine kleine Laterne mit einem Griff aus Schilf. Jemand hob sie jede Nacht zweimal hoch. Und du hobst deine.")),
   new Erinnerungsauftrag("Zweimal hoch","Zwei Leute, die sich nie begegnet sind, haben sich jede Nacht gegrüßt.",
    O("Heb nachts am Bogenlicht die Laterne, zweimal","Laterne heben",11,6,-4,"Einmal. Zweimal. Drüben bleibt es dunkel. Aber der Name ist wieder da: Siral. Er grüßte jeden, der am Wasser wachte.").Nachts("Am hellen Tag sieht niemand eine Laterne. Komm wieder, wenn es dunkel ist."),
    R(Schmied,"Siral? Kenne ich nicht. Aber manche hier heben ihre Laterne zweimal, bevor sie heimgehen. Frag sie, warum, und sie zucken mit den Schultern.")),
   Wahl("Ein Licht für drüben","Sein Feuer ging zuerst aus. Du hast es gesehen und konntest es nicht deuten.",
    R(Vesper,"Danke, dass du es mir sagst. Ein Licht, das ausgeht, ist auch eine Nachricht. Das nächste Mal lesen wir sie zusammen.","Erzähl Vesper von Siral"),
    O("Lass die Laterne an der Scherbenfurt stehen","Laterne abstellen",17,4,3,"Du stellst sie so hin, dass man sie vom anderen Ufer sehen kann. Erklären musst du sie niemandem.")))},
  // ---------------------------------------------------------------- Gezeitenvolk
  {(0,1),new Erinnerungsgeschichte("Henk, der Fährmann",
   new Erinnerungsauftrag("Die leere Seite","Du schriebst jeden auf, der über das Wasser ging. Eine Seite ist leer.",
    R(Vesper,"Deine Schrift kenne ich. Auf den alten Fahrgastlisten hat jemand genau so geschrieben. Bis zur letzten Überfahrt, dann kommt nichts mehr."),
    O("Such an der alten Bootsstelle im Schilfhain","Aufheben",25,-4,-3,"Eine Fahrgastliste, vom Wasser gewellt. Deine Schrift. Vorn steht jeder Name. Nur oben, bei „Fährmann“, ist das Papier leer.")),
   new Erinnerungsauftrag("Wer das Ruder hielt","Du hast alle Fahrgäste aufgeschrieben und den vergessen, der sie fuhr.",
    O("Untersuche den Anleger am Nebelsteg","Ansehen",23,2,4,"Am Pfosten ist das Holz blank gerieben, dort, wo er das Seil hielt. Daneben zwei Kerben. Eine in seiner Höhe, eine in deiner, wenn du geschrieben hast.")),
   new Erinnerungsauftrag("Alle an Bord","Er wartete immer, bis auch der Letzte saß. Das weißt du auf einmal wieder.",
    O("Ruf nachts an der Scherbenfurt nach der Fähre","Hinüberrufen",17,-4,-3,"„Hol über!“ Das Wasser schluckt den Ruf. Und dann, leise in dir: „Henk fährt keinen Meter, solange noch einer am Ufer steht.“ Henk. Der Fährmann.").Nachts("Am Tag ruft hier jeder. Komm wieder, wenn es dunkel und still ist."),
    R(Schmied,"Henk … Der Name klingt gut, auch wenn ich kein Gesicht dazu finde. Viele kamen in jener Nacht trocken herüber. Jemand muss gerudert haben.")),
   Wahl("Die erste Zeile","Du hast wieder eine Feder. Und eine leere Zeile.",
    R(Vesper,"Schreib ihn hier hinein, ganz nach oben. Ein Fährmann gehört an den Anfang der Liste, nicht ans Ende.","Trag Henk bei Vesper in die Liste ein"),
    O("Schreib den Namen am Nebelsteg in deine eigene Liste","Schreiben",23,-3,-2,"Fährmann: Henk. Du lässt die Tinte trocknen und steckst die Liste ein. Jetzt fehlt keiner mehr darauf.")))},
  {(1,1),new Erinnerungsgeschichte("Tilda, die Steinsetzerin",
   new Erinnerungsauftrag("Das fremde Zeichen","Jeder Stein der Mole trägt das Zeichen deiner Sippe. Einer trägt ein fremdes.",
    R(Schmied,"Ein Steinzeichen? Zeig her. Das hat keine Zwergenhand geschlagen, der Schlag ist zu weich. Aber sauber. Sehr sauber."),
    O("Vergleiche es am alten Bogen hinter den Pfählen","Vergleichen",16,9.5f,15,"Auch hier, tief unten: dasselbe fremde Zeichen. Der Stein sitzt besser als alle um ihn herum.")),
   new Erinnerungsauftrag("Wer hier mitgebaut hat","Jemand von außen durfte bei euch Steine setzen. Das kam sonst nie vor.",
    O("Such am Stauwerk nach dem Werkzeug","Aufheben",26,4,-4,"Ein Zwergenhammer mit verlängertem Stiel. Jemand hat ihn für längere Arme umgebaut. Das war ein Geschenk der Sippe.")),
   new Erinnerungsauftrag("Der letzte Stein","Der Hammer liegt dir fremd in der Hand. Sie war größer als du und hat doch bei euch gelernt.",
    O("Setz am versunkenen Wehr einen Stein","Stein setzen",8,5,-6,"Klopfen, lauschen, noch einmal klopfen. „Ein Stein sitzt, wenn er schweigt.“ Das hat Tilda gesagt. Sie hat es jedem beigebracht, der fragte, Sippe oder nicht.").Gabe(4,1,3),
    R(Vesper,"Weißt du, dass die Stufe vor meiner Tür nie wackelt? Wer sie gesetzt hat, weiß ich nicht mehr. Unten ist so ein kleines Zeichen drin.")),
   Wahl("Ein Zeichen mehr","Tilda gehörte nicht zur Sippe. Ihre Steine halten trotzdem.",
    R(Schmied,"Tilda. Wenn ich das nächste Mal so einen Stein sehe, weiß ich wenigstens, vor wem ich den Hut ziehe.","Erzähl dem Schmied von Tilda"),
    O("Schlag am Nebelsteg ihr Zeichen neben das deine","Zeichen schlagen",23,-3,3,"Zwei Zeichen auf einem kleinen Stein. Du steckst ihn ein. Der hier ist nur für dich.")))},
  {(2,1),new Erinnerungsgeschichte("Nerin, die auf dich hörte",
   new Erinnerungsauftrag("Niemand drehte sich um","Du hörtest die Flut, lange bevor sie kam. Du hast gewarnt. Niemand drehte sich um.",
    R(Schmied,"Du warst das, die Stimme vor der Flut? Ich hab sie gehört. Und weitergehämmert. Das geht mir bis heute nach."),
    O("Geh an den Moosstufen den Weg noch einmal","Umsehen",14,6,5,"Hier bist du gelaufen und hast gerufen. Im Moos sind zwei Fußspuren. Eine ist von dir. Die andere läuft neben dir her.")),
   new Erinnerungsauftrag("Die zweite Spur","Jemand ist mitgelaufen. Du warst nicht so allein, wie du dachtest.",
    O("Folge der Spur zur Reiherinsel","Aufheben",24,4,-3,"Ein Muschelhorn, der Rand abgestoßen. Jemand hat hineingeblasen, so fest es ging. Wer nicht auf dich hörte, hörte vielleicht darauf.")),
   new Erinnerungsauftrag("Zwei Stimmen","Du hast gerufen, und jemand hat geblasen. Das Horn liegt gut in der Hand.",
    O("Blas nachts am Nebelsteg ins Muschelhorn","Hineinblasen",23,-2,4,"Ein tiefer, rauer Ton. Und dahinter, außer Atem: „Ich glaub dir. Lauf du links, ich lauf rechts.“ Nerin. Sie hat jedem geglaubt, der Angst hatte.").Nachts("Am Tag geht der Ton im Treiben unter. Komm wieder, wenn es dunkel ist."),
    R(Vesper,"Ein Horn, ja! Davon bin ich aufgewacht. Ich dachte all die Zeit, ich hätte es geträumt.")),
   Wahl("Ich glaub dir","Eine hat sich doch umgedreht. Das ändert die ganze Erinnerung.",
    R(Schmied,"Nerin. Dann waren es zwei Stimmen, und ich hab keine davon ernst genommen. Das nächste Mal lege ich den Hammer weg. Versprochen.","Erzähl dem Schmied von Nerin"),
    O("Leg das Muschelhorn an der Scherbenfurt ins Wasser und nimm es wieder heraus","Abwaschen",17,4,-4,"Das Wasser spült den Sand heraus. Der Ton ist jetzt klar. Du behältst das Horn. Vielleicht braucht es bald wieder jemand.")))},
  // ---------------------------------------------------------------- Glockenhirten
  {(0,2),new Erinnerungsgeschichte("Anselm, der Hirte",
   new Erinnerungsauftrag("Alle Namen bis auf einen","Du kanntest jedes Tier beim Namen. Nur den Hirten, der neben dir ging, nicht mehr.",
    R(Schmied,"Einer von euch Hirten hat bei mir noch einen Mantel hängen. Ich wollte ihn längst weggeben. Hab ich aber nie. Komisch, oder?"),
    O("Such an der Hundewacht nach dem alten Lager","Ansehen",13,-4,4,"Zwei Schlafplätze im Gras, dazwischen Platz für einen Hund. An einem Ast hängt eine Hirtenflöte. Deine ist es nicht.")),
   new Erinnerungsauftrag("Der Weg der Herde","Ihr seid immer denselben Weg gegangen. Deine Füße wissen ihn noch.",
    O("Geh zum Rastplatz im Wisperhain","Rasten",3,-6,-6,"Hier habt ihr die Tiere gezählt. Du laut, der andere leise mit. Wenn du dich verzählt hast, hat er gehustet.")),
   new Erinnerungsauftrag("Das Lied am Abend","Jeden Abend ein Lied, dann kam die Herde von selbst. Die Flöte hast du noch.",
    O("Spiel nachts an den alten Pfählen","Flöte spielen",16,-7.5f,2,"Drei Töne, dann noch einer. Im Dunkeln hebt etwas den Kopf. Anselm. Er hat jedes verlorene Tier gesucht, auch wenn es nicht seines war.").Nachts("Das ist ein Abendlied. Komm wieder, wenn es dunkel ist."),
    R(Vesper,"Diese drei Töne kenne ich. In der Flutnacht zogen sie den Hang hinauf, und die Tiere hinterher. Und die Leute den Tieren nach.")),
   Wahl("Ein Tier mehr gezählt","Beim Zählen hast du ihn immer vergessen. Er hat nie etwas gesagt.",
    R(Schmied,"Anselm heißt er also. Dann hängt der Mantel hier genau richtig. Er kann ihn sich holen, wann er mag.","Erzähl dem Schmied von Anselm"),
    O("Zähl im Wisperhain noch einmal, diesmal mit ihm","Zählen",3,5,-6,"Du zählst leise durch. Am Ende sagst du: „Und Anselm.“ Jetzt stimmt es.")))},
  {(1,2),new Erinnerungsgeschichte("Hilke, die Gießmeisterin",
   new Erinnerungsauftrag("Unter hundert erkannt","Deine Sippe goss die Glocken im Bruch. Eine davon war deine. Sie klingt jetzt falsch.",
    O("Leg bei der Flutglocke das Ohr ans Erz","Lauschen",0,-11.5f,-4,"Der Ton ist zu tief und kippt am Ende weg. Das kommt nicht vom Alter. Da fehlt Metall."),
    R(Schmied,"Da fehlt Metall? Dann hat jemand gefeilt. Von innen, sonst hättest du es gesehen. Das macht man nicht aus Versehen.")),
   new Erinnerungsauftrag("Die Gussform","Der Guss war gut, da bist du sicher. Beim Schwarzen Hammer habt ihr die Formen aufgehoben.",
    O("Such am Schwarzen Hammer nach der Form","Ansehen",9,5,5,"Ein Stück der Form liegt noch da, innen glatt wie Glas. Am Rand ein Daumenabdruck im Lehm. So hat die Meisterin jede gute Form gezeichnet.")),
   new Erinnerungsauftrag("Der richtige Ton","Die Meisterin hat den Ton jeder Glocke vorgesungen, bevor gegossen wurde.",
    O("Sing nachts bei der Flutglocke den alten Ton","Singen",0,-12,-2,"Du triffst ihn beim zweiten Mal. „Höher, du Brummbär“, lacht es in deiner Erinnerung. Hilke. Bei ihr hat jeder im Bruch das Gießen gelernt.").Nachts("Am Tag ist es hier zu laut für einen einzelnen Ton. Komm wieder, wenn es dunkel ist."),
    R(Vesper,"Diesen Ton habe ich lange nicht gehört. So klang es früher, wenn die Glocke jemanden heimrief. Heute klingt es, als würde sie zögern.")),
   Wahl("Was am Guss lag","Die Glocke wurde verändert. Wer es war, weißt du nicht. Am Guss lag es nicht.",
    R(Schmied,"Dann ist Hilkes Arbeit in Ordnung, und das sollen die Leute ruhig wissen. Wer da gefeilt hat, den finden wir noch.","Sag dem Schmied, dass Hilkes Guss gut war"),
    O("Drück am Bogenlicht deinen Daumen in frischen Lehm","Daumen eindrücken",11,-6,6,"Ein Abdruck, wie sie es gemacht hat. Du behältst für dich, was du gehört hast, bis du mehr weißt.")))},
  {(2,2),new Erinnerungsgeschichte("Veit, der Glöckner",
   new Erinnerungsauftrag("Du hast nichts gesagt","Eines Abends klang eine Glocke falsch. Nur du hast es gehört. Du hast nichts gesagt.",
    O("Stell dich bei der Flutglocke an deinen alten Platz","Hinstellen",0,-11.5f,-4,"Hier hast du gestanden. Der Ton war einen Hauch zu tief. Und da war noch jemand. Er hat dich angesehen und gewartet."),
    R(Schmied,"Einen Hauch zu tief? Und das hast du gehört? Dann hör lieber auf deine Ohren als auf deinen Mut. Der kommt schon nach.")),
   new Erinnerungsauftrag("Die Frage","Jemand hat dich damals etwas gefragt. An der Windmühle seid ihr abends oft vorbeigekommen.",
    O("Such an der Windmühle nach einer Spur","Aufheben",10,-6,-5,"Ein Paar Ohrenschützer aus Filz, wie Glöckner sie tragen. Darin ein Zettel, zweimal gefaltet: „Hast du es auch gehört?“")),
   new Erinnerungsauftrag("Die Antwort","Er hat gefragt, und du hast den Kopf geschüttelt. Du kannst es ihm noch immer sagen.",
    O("Sag es nachts am Bogenlicht laut","Laut sagen",11,6,6,"„Ja. Ich habe es auch gehört.“ Es ist gar nicht schwer. Veit. Der Glöckner. Er hat jeden gefragt, bevor er allein hinaufging, um nachzusehen.").Nachts("Am Tag käme es dir nicht über die Lippen. Komm wieder, wenn es dunkel ist."),
    R(Schmied,"Veit? Nein. Aber ich wache jede Nacht zur selben Stunde auf und warte, dass es läutet. Dabei läutet da schon lange nichts mehr.")),
   Wahl("Beim nächsten falschen Ton","Du kannst es nicht ungeschehen machen. Du kannst es beim nächsten Mal anders machen.",
    R(Vesper,"Das war lange allein zu tragen. Danke. Wenn du wieder etwas hörst, komm zu mir. Auch wenn du dir nicht sicher bist.","Erzähl Vesper, was du damals gehört hast"),
    O("Schreib bei der Flutglocke deine Antwort auf den Zettel","Antwort schreiben",0,-12,-2,"„Ja.“ Mehr passt nicht auf das Papier. Du faltest es zweimal und steckst es wieder ein.")))},
 };
}
}
