using System;
namespace Aschflut {
// Pure local rules. Counts are verified by the game adapter; these methods
// never create residents, beds, goods, ownership or paths.
[Serializable] public sealed class SiedlungsLage {
 public int bewohner,belegteBetten,betten,nahrung,verbrauchProTag,arbeitsplaetze,erreichbareArbeit,freieGrundstuecke;
 public bool wasser,sicher,wege,markt,pruefungOffen,wasserVorratPruefen;public int wasserVorrat;
}
[Serializable] public sealed class SiedlungsEntwicklungsstand {public int grad,guteTage,schlechteTage;}
[Serializable] public sealed class SiedlungsVorgaben {
 public int einzugTage=2,dorfBewohner=2,marktBewohner=4,stadtBewohner=6,marktNahrungstage=3,stadtNahrungstage=4,aufstiegTage=3,abstiegTage=2;
 public bool Gueltig()=>einzugTage>=1&&einzugTage<=30&&dorfBewohner>=1&&dorfBewohner<=marktBewohner&&marktBewohner<=stadtBewohner&&stadtBewohner<=1000&&marktNahrungstage>=einzugTage&&marktNahrungstage<=stadtNahrungstage&&stadtNahrungstage<=30&&aufstiegTage>=1&&aufstiegTage<=30&&abstiegTage>=1&&abstiegTage<=30;
}
public static class Siedlungsregeln {
 public static bool Einzug(SiedlungsLage l,out string grund,SiedlungsVorgaben v=null){
  v=v??new SiedlungsVorgaben();if(!v.Gueltig()){grund="Ungültige Siedlungsvorgaben.";return false;}
  if(l==null){grund="Siedlung fehlt.";return false;}
  if(l.pruefungOffen){grund="Bewohner oder Arbeitsplatz nicht bestätigt.";return false;}
  if(l.bewohner<0||l.bewohner>1000||l.belegteBetten<0||l.betten<0||l.nahrung<0||l.verbrauchProTag<0||l.verbrauchProTag>100000||l.arbeitsplaetze<0||l.erreichbareArbeit<0||l.freieGrundstuecke<0){grund="Ungültige Siedlungsdaten.";return false;}
  if(l.betten<=l.belegteBetten){grund="Kein freies Bett.";return false;}
  if(l.wasserVorratPruefen&&(l.wasserVorrat<0||(long)l.wasserVorrat<(long)v.einzugTage*(l.bewohner+1))){grund="Wasser für "+v.einzugTage+" Tage fehlt.";return false;}
  if(!l.wasser||!l.sicher||!l.wege){grund="Wasser, Sicherheit oder Weg fehlen.";return false;}
  if(l.erreichbareArbeit<=l.bewohner){grund="Keine erreichbare Arbeit.";return false;}
  long kopf=(long)l.bewohner+1;if(l.verbrauchProTag<1||(long)l.nahrung<(long)v.einzugTage*kopf*l.verbrauchProTag){grund="Nahrung für "+v.einzugTage+" Tage fehlt.";return false;}
  grund="";return true;
 }
 public static int Zielgrad(SiedlungsLage l,SiedlungsVorgaben v=null){
  v=v??new SiedlungsVorgaben();if(!v.Gueltig())return 0;
  if(l==null||l.pruefungOffen||l.bewohner<0||l.bewohner>1000||l.verbrauchProTag>100000||!l.sicher||!l.wasser||!l.wege||l.bewohner<=0||l.belegteBetten<l.bewohner||l.erreichbareArbeit<l.bewohner||l.verbrauchProTag<1||(long)l.nahrung<(long)v.einzugTage*l.bewohner*l.verbrauchProTag)return 0;
  int g=0;if(l.bewohner>=v.dorfBewohner&&l.betten>=v.dorfBewohner&&l.arbeitsplaetze>=1)g=1;
  if(g==1&&l.bewohner>=v.marktBewohner&&l.betten>=v.marktBewohner&&l.markt&&(long)l.nahrung>=(long)v.marktNahrungstage*l.bewohner*l.verbrauchProTag)g=2;
  if(g==2&&l.bewohner>=v.stadtBewohner&&l.betten>=v.stadtBewohner&&l.arbeitsplaetze>=2&&l.freieGrundstuecke>=1&&(long)l.nahrung>=(long)v.stadtNahrungstage*l.bewohner*l.verbrauchProTag)g=3;
  return g;
 }
 // Hysteresis: sustained evidence, not a single good or bad tick.
 public static void Tag(SiedlungsEntwicklungsstand s,SiedlungsLage l,SiedlungsVorgaben v=null){
  v=v??new SiedlungsVorgaben();if(s==null||!v.Gueltig())return;int ziel=Zielgrad(l,v);if(ziel>s.grad){s.schlechteTage=0;if(++s.guteTage>=v.aufstiegTage){s.grad++;s.guteTage=0;}}
  else if(ziel<s.grad){s.guteTage=0;if(++s.schlechteTage>=v.abstiegTage){s.grad--;s.schlechteTage=0;}}
  else{s.guteTage=0;s.schlechteTage=0;}
 }
}
}
