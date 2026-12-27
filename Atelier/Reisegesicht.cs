namespace Aschflut {
// Der Profilplatz bleibt unabhängig von Kampfstil und Herkunft. Die drei
// Reisenden benutzen dieselben Gelenke, aber eigene Gesichter und Spielstände.
public static class Reisegesicht {
 public static string Id(int p)=>p==3?VierteFigurRig.FigurenId:p==4?"mensch.maennlich.02":p==5?"mensch.maennlich.03":null;
 public static int Profil(string id)=>id==VierteFigurRig.FigurenId?3:id=="mensch.maennlich.02"?4:id=="mensch.maennlich.03"?5:-1;
 public static string Name(int p)=>p==4?"Jorin":p==5?"Bram":"Falk";
 public static string Chronik(int p)=>p==4?"Jorin kannte die Furten am Stauwerk schon als Fährmann. Seit die letzte Fähre ausblieb, sucht er nach ihren Spuren.":p==5?"Bram hat die alte Brücke mit eigenen Händen errichtet. Er weiß, wo der Fluss noch einen Pfeiler trägt.":"Falk folgte den Glocken über den Pass. Im Tal sucht er das Banner seiner verschollenen Gefährten.";
 public static int Beruf(string t)=>t=="mueller"||t=="schmied"||t=="handel"?5:t=="schreiber"||t=="tischler"||t=="feld"||t=="fischer"?4:3;
}
}
