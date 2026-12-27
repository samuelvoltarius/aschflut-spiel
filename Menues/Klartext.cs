using System.Text.RegularExpressions;
namespace Aschflut {
// Interne Kennungen in Worte übersetzen. Alles, was ein Spieler liest, geht im Zweifel hier durch.
public static class Klartext {
 static readonly Regex kennung=new Regex(@"(^|[\s(„:])[a-zäöüß]{2,}(\.[a-z0-9äöüß]+)*(\.|_)[a-z0-9äöüß]+(_[a-z0-9äöüß]+)*",RegexOptions.CultureInvariant);
 // „tier.corvus_corax“, „holz_alt“: ja. „z.B.“, „3.2“, Satzende und Netzadressen: nein.
 public static bool HatKennung(string t){
  if(string.IsNullOrEmpty(t)||t.IndexOf('.')<0&&t.IndexOf('_')<0)return false;
  var m=kennung.Match(t);return m.Success&&t.IndexOf("://",System.StringComparison.Ordinal)<0&&!m.Value.Trim().StartsWith("www.",System.StringComparison.Ordinal)&&!m.Value.EndsWith(".de",System.StringComparison.Ordinal)&&!m.Value.EndsWith(".at",System.StringComparison.Ordinal)&&!m.Value.EndsWith(".com",System.StringComparison.Ordinal);
 }
 static string Gross(string s)=>string.IsNullOrEmpty(s)?s:char.ToUpper(s[0])+s.Substring(1);
 // Ware aus dem Spiel oder vom Server
 public static string Ware(string id)=>string.IsNullOrEmpty(id)?"":HatKennung(id)?"Unbekannte Ware":Gross(Fahrt.KetteWort(id));
 // Klasse vom Server: Kennung oder schon der Name
 public static string Klasse(string id){
  if(string.IsNullOrEmpty(id))return "Ohne Klasse";
  foreach(var a in Klassentafel.Alle)if(a.Kennung==id)return a.Name==""?"Ohne Klasse":a.Name;
  return Gross(id);
 }
 // Person: unbekannte Schlüssel nie zeigen
 public static string Person(string id){
  if(string.IsNullOrEmpty(id))return "";
  string n=Fahrt.KetteName(id);if(n!=id){int i=n.IndexOf(' ');return i>0?n.Substring(i+1):n;}
  return HatKennung(id)?"Jemand":id;
 }
 // Grund, warum ein Hauer im Stollen pausiert
 public static string Berg(GrubenGrund g,string text){
  switch(g){
   case GrubenGrund.UnbekannterAkteur:case GrubenGrund.UnbekannteFront:case GrubenGrund.UngueltigesZiel:return "Auftrag nicht mehr gültig";
   case GrubenGrund.FrontBelegt:return "An dieser Stelle arbeitet schon jemand";
   case GrubenGrund.AkteurBelegt:return "Arbeitet schon an anderer Stelle";
   case GrubenGrund.KeineGenehmigung:return "Hier darf noch nicht gegraben werden";
   case GrubenGrund.ZuWeit:return "Zu weit entfernt";
   case GrubenGrund.Planende:return "Die geplante Strecke ist fertig";
   case GrubenGrund.StuetzungFehlt:return "Stützen fehlen";
   case GrubenGrund.NichtGestuetzt:return "Der Abzweig ist nicht gestützt";
   case GrubenGrund.KeinHolz:return "Stützholz fehlt";
   case GrubenGrund.Erschoepft:return "Braucht eine Rast";
   case GrubenGrund.Naesse:return "Zu nass, erst abpumpen";
   case GrubenGrund.Ueberflutet:return "Überflutet, nur Pumpen möglich";
   case GrubenGrund.Leer:return "Abschnitt ist erschöpft";
   case GrubenGrund.Flaechenkonflikt:case GrubenGrund.Sperrflaeche:return "Die Fläche ist belegt";
   case GrubenGrund.Ueberdeckung:return "Zu wenig Gestein darüber";
   case GrubenGrund.ZuSteil:return "Zu steil";
   case GrubenGrund.Winkel:return "Der Winkel passt nicht";
   case GrubenGrund.KnotenAbstand:return "Zu nah an einem anderen Abzweig";
   case GrubenGrund.NichtAmMundloch:return "Geht nur am Stolleneingang";
  }
  return string.IsNullOrEmpty(text)?"Pause":Gross(text);
 }
}
}
