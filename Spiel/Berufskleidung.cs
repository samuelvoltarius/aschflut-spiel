namespace Aschflut {
public partial class Fahrt {
 public static readonly string[] BerufskleidBerufe={"ackerbauer","mueller","baecker"};
 public static readonly string[] BerufskleidNamen={"Ackerbauerkittel","Müllerschürze","Bäckerschürze"};
 // A real Fund, paid from the same existing tailoring resource as a bag.
 // Making it requires tailoring; wearing it requires the named profession.
 public Fund BerufskleidFertigen(int auswahl,int stufe,out string grund){
  grund="Unbekanntes Arbeitsgewand.";
  if(auswahl<0||auswahl>=BerufskleidBerufe.Length||stufe<1||stufe>2)return null;
  if(g==null||!g.Bruch||!Daheim||probe||p.hp<=0||k.gefahr>0){grund="Arbeitsgewand nur sicher in der Zuflucht nähen.";return null;}
  if(!BerufKann("held","schneider",stufe,out grund)){grund="Schneider · "+grund;return null;}
  int preis=stufe==1?6:10;if(s.splitter<preis){grund="Es fehlen "+preis+" Splitter.";return null;}
  if(s.Tasche>=s.TaschenKapazitaet){grund="Tasche voll.";return null;}
  if(s.folge<=0||s.folge==int.MaxValue||s.berufsfolge==int.MaxValue){grund="Keine freie Gegenstands- oder Vorgangsnummer.";return null;}
  int vorgang=BerufVorgangReservieren();if(vorgang==0){grund="Keine freie Vorgangsnummer.";return null;}
  var a=Wuerfle(0,0,auswahl, -1,1);a.name=BerufskleidNamen[auswahl]+" · Berufsstufe "+stufe;
  a.arbeitsBeruf=BerufskleidBerufe[auswahl];a.mindestStufe=stufe;a.rollenMaske=0;
  s.splitter-=preis;s.besitz.Add(a);BerufLernenEinmal("held","schneider",10,vorgang);geaendert=true;
  Anstoss("craft",p.ort,id:a.id);grund="Genäht: "+a.name+"; +10 Schneider-Erfahrung.";return a;
 }
}
}
