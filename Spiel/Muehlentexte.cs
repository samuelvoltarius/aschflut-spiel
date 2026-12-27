namespace Aschflut {
// Müller Odo und die Erinnerungsstücke in der gemeinsamen Welt (O84). Nur Texte und ihre Auswahl, keine Buchung.
// Odo kommt für die ganze Welt genau einmal zurück. Wer die Mühle später zum ersten Mal schafft, hört unten nur noch seine Stimme
// aus der Flutnacht. So rettet niemand jemanden, den andere schon herausgeholt haben, und niemand verpasst etwas.
public static class Muehlentexte {
 public const string Name="Müller Odo";
 // Tafel am Eingang, solange die Mühle in dieser Welt noch nie bezwungen wurde. Odo steht dann nicht da.
 public const string Vermisst="Müller Odo ist seit der Flutnacht nicht zurück. Nachts hört man es hinter dem Mahlwerk rufen.";
 // Beim ersten Sieg der ganzen Welt, an die Gruppe im Raum.
 public const string Gerettet="Hinter dem Mahlwerk ruft jemand: Müller Odo lebt. Er wartet oben am Eingang.";
 // Beim ersten eigenen Sieg, wenn Odo schon oben ist.
 public const string Nachhall="Hinter dem Mahlwerk ruft es um Hilfe. Es ist Odos Stimme aus der Flutnacht. Als das Rad wieder läuft, verstummt sie.";
 // An alle in der Welt, einmal.
 public const string Kunde="Müller Odo ist zurück. Eine Gruppe hat ihn aus der Versunkenen Mühle geholt.";
 static readonly string[] vorher={
  "Mich haben sie schon herausgeholt. Meine Stimme ist noch unten. Erschrick nicht, wenn sie dich ruft.",
  "Oben ist heller Tag, und unten hört die Flutnacht nicht auf. Wer hineingeht, erlebt sie von vorn.",
  "Geh nicht allein hinein. Einer muss das Rad halten, und einer muss auf ihn aufpassen."};
 static readonly string[] beute={
  "Unten steht das Wasser schon wieder. Ich höre es am Rad.",
  "Ich habe gezählt, wie oft das Rad in jener Nacht stehen blieb. Dreimal. Beim dritten Mal war es nicht das Wasser."};
 static readonly string[] fertig={
  "Für heute gibt die alte Mühle nichts mehr her. Setz dich, wenn du magst. Hier ist es trocken.",
  "Danke, dass du unten warst. Seit das Rad wieder läuft, schlafe ich."};
 // siege = eigene Siege über alle Grade, beuteFrei = heute noch volle Beute (muehleTafel.beuteFrei), satz = fortlaufende Nummer.
 public static string Rede(int siege,bool beuteFrei,int satz){var r=siege<=0?vorher:beuteFrei?beute:fertig;return Name+": "+r[(satz%r.Length+r.Length)%r.Length];}
 // Satz im Raum nach dem Sieg; null = es gibt nichts Neues zu sagen.
 public static string Sieg(int siegeVorher,bool odoWarZurueck)=>!odoWarZurueck?Gerettet:siegeVorher<=0?Nachhall:null;
 // Erinnerungsstück aus der Truhe: je Figur und Grad beim ersten Sieg, danach im Mühlenfenster nachzulesen.
 public static string Fund(int grad,int siegeVorherImGrad)=>siegeVorherImGrad>0||grad<0||grad>=Fahrt.Erinnerungstext.Length?null:"Du erinnerst dich: "+Fahrt.Erinnerungstext[grad];
 public static string Nachlesen(int grad,int siegeImGrad)=>siegeImGrad>0&&grad>=0&&grad<Fahrt.Erinnerungstext.Length?Fahrt.Erinnerungstext[grad]:"Sie liegt in der Truhe. Jeder Grad bewahrt eine andere.";
}
}
