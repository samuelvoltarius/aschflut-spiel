using System;
namespace Aschflut {
public partial class Ablauf {
 // In der lokalen Unity-Prüfung aufrufbar. Keine Verbindung und keine Kontodateien.
 internal static void NetzstandGegenprobe(){
  const string json="{\"typ\":\"stand\",\"id\":42,\"gebiet\":\"39:39\",\"wassergebiet\":\"39:39\","+
   "\"weltzeit\":2250000000,\"wetter\":\"regen\",\"bestand\":[{\"ware\":\"holz\",\"menge\":2}],"+
   "\"begleitung\":[{\"art\":\"auftrag\",\"id\":7,\"gebiet\":\"39:39\",\"rest\":3000000000}]}";
  var s=NetzStandLesen(json,42);
  if(s==null||s.weltzeit!=2250000000L||s.gebiet!="39:39"||s.wassergebiet!="39:39"||s.wetter!="regen"||
     s.begleitung==null||s.begleitung.Length!=1||s.begleitung[0].rest!=3000000000L||
     s.begleitung[0].id!=7||s.begleitung[0].art!="auftrag"||s.begleitung[0].gebiet!=s.gebiet||
     s.bestand==null||s.bestand.Length!=1||s.bestand[0].menge!=2||!NetzZeitstand(s).Contains("12:00"))
      throw new InvalidOperationException("Reisestand unvollständig");
  if(NetzStandLesen(json,43)!=null||NetzStandLesen(json.Replace("\"id\":7","\"id\":0"),42)!=null)
      throw new InvalidOperationException("Fremde Figur oder unzulässige Begleitung übernommen");
  if(string.Join(",",NetzLagerWaren)!="holz,stein,korn,gold,fell"||NetzMarktHoechstpreis!=10000||
     string.Join(",",NetzWaren)!="holz,stein,korn,erz,trank,fell,honig,wachs,leder")
      throw new InvalidOperationException("Andere Lager- oder Marktregeln");
  for(int id=0;id<6;id++){
   var n=new NetzFigur{figurenId=id,form=id>=3?"m":"w"};
   if(NetzMerkfigur(n)!=id)throw new InvalidOperationException("F7 hat das Profil verändert");
  }
 }
}
}
