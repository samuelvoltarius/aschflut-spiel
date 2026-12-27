namespace Aschflut {
// Ausbilderin der Flutrufer: Sodmeisterin Maren steht am Feuer der Zuflucht, neben sich den Brunneneimer.
// Sie erteilt die Einweisungen der Schritte 5 bis 7; für alle anderen hat sie einen Satz. Figur vorläufig aus den Dorfleuten.
// Platz, Ansprechen und Figur macht Klassenausbilder.cs.
public static class Flutausbilder {
 public const string Name="Sodmeisterin Maren";
 // Je Schritt des Lernwegs ein Satz, solange er offen ist.
 public static readonly string[] Schritt={
  "Schöpf nur, was die Flut liegen ließ. Wirf es auf einen Gegner, dann merkst du, wie schwer es ist.",
  "Wasser weicht aus, bevor es bricht. Mach es ihm nach, wenn dich jemand angeht.",
  "Wer ausholt, steht schlecht. Zieh ihm mit dem Strudel die Füße weg.",
  "Leg dir das Wasser um die Schultern, wenn du keinen Platz mehr hast. Es hält nicht lange, aber es hält.",
  "Es steigt, wenn du wirfst, und fällt, wenn du viel auf einmal verlangst. Warte, bis es hoch steht. Dreimal, dann hast du es im Gefühl.",
  "Such dir einen Gegner, vor dem andere weglaufen, und besieg ihn. Danach reden wir weiter.",
  "Drei Wege: heilen, brechen oder den Wechsel für die anderen halten. Nimm den, den du auch müde noch gehst."};
 public static readonly string[] Danach={
  "Man nennt uns Flutrufer, weil man Angst hat. Gerufen hat sie von uns noch keiner.",
  "Ich habe Brunnen gegraben. Nach der ersten Flut war einer davon schwarz, und irgendwer musste ihn ausschöpfen.",
  "Gegen die Flut selbst hilft es nur einen Augenblick. Manchmal reicht der, damit eine Tür zugeht."};
 public static readonly string[] Fremde={
  "Der Eimer bleibt stehen, bitte. Das Wasser darin ist schwarz, und ich brauche es noch.",
  "Das ist ein Handwerk. Ich habe es gelernt, und wer will, kann es auch lernen."};
}
}
