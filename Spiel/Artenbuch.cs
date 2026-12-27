using System;
using System.Collections.Generic;
namespace Aschflut {
public enum ArtenGruppe { Pflanze, Pilz, Tier }
public enum ArtenStand { Ungeprueft, Entwurf, ModellInArbeit, ModellGeprueft }
// Ein Katalogeintrag ist weder eine Spielinstanz noch der Nachweis eines Assets.
public sealed class ArtenEintrag {
 public readonly string Id,Name,Latein,Standort,Anmerkung;
 public readonly ArtenGruppe Gruppe;public readonly bool Fiktiv;
 public readonly ArtenStand Buchstand,Modellstand;
 public readonly int ModellTyp,ModellVariante;
 public readonly float FeuchteMin,FeuchteMax,LichtMin,FelsMax,HoehenMax,SkalaMin,SkalaMax;
 public ArtenEintrag(string id,string name,string latein,ArtenGruppe gruppe,string standort,bool fiktiv=false,string anmerkung="",int modelltyp=-1,int variante=0,float feuchtemin=0,float feuchtemax=1,float lichtmin=0,float felsmax=1,float hoehenmax=1,float skalamin=.35f,float skalamax=.7f){
  Id=id;Name=name;Latein=latein;Gruppe=gruppe;Standort=standort;Fiktiv=fiktiv;Anmerkung=anmerkung;Buchstand=ArtenStand.Entwurf;Modellstand=modelltyp>=0?ArtenStand.ModellInArbeit:ArtenStand.Ungeprueft;ModellTyp=modelltyp;ModellVariante=variante;FeuchteMin=feuchtemin;FeuchteMax=feuchtemax;LichtMin=lichtmin;FelsMax=felsmax;HoehenMax=hoehenmax;SkalaMin=skalamin;SkalaMax=skalamax;
 }
}
public static class Artenbuch {
 // Standortbezeichnungen sind Entwurfsdaten, keine automatische Zielwahl.
 static readonly ArtenEintrag[] daten={
  new ArtenEintrag("pflanze.hylocomium_splendens","Etagenmoos","Hylocomium splendens",ArtenGruppe.Pflanze,"wald,schattig,frisch",false,"Vertreter für Feder-/Astmoos; Vorlage noch nicht zugeordnet."),
  new ArtenEintrag("pflanze.oxalis_acetosella","Waldsauerklee","Oxalis acetosella",ArtenGruppe.Pflanze,"wald,schattig,frisch"),
  new ArtenEintrag("pflanze.dryopteris_filix_mas","Wurmfarn","Dryopteris filix-mas",ArtenGruppe.Pflanze,"wald,schattig,frisch,schutt",modelltyp:3,feuchtemin:.38f,felsmax:.70f,hoehenmax:.72f,skalamin:.55f,skalamax:1.05f),
  new ArtenEintrag("pflanze.vaccinium_myrtillus","Heidelbeere","Vaccinium myrtillus",ArtenGruppe.Pflanze,"wald,licht,kalkarm"),
  new ArtenEintrag("pilz.trametes_versicolor","Schmetterlingstramete","Trametes versicolor",ArtenGruppe.Pilz,"laubholz,totholz"),
  new ArtenEintrag("pflanze.picea_abies","Fichte","Picea abies",ArtenGruppe.Pflanze,"wald,jungwuchs,totholz",modelltyp:0,feuchtemin:.32f,felsmax:.76f,hoehenmax:.95f),
  new ArtenEintrag("pflanze.larix_decidua","Lärche","Larix decidua",ArtenGruppe.Pflanze,"berg,licht"),
  new ArtenEintrag("pflanze.pinus_mugo","Bergkiefer","Pinus mugo",ArtenGruppe.Pflanze,"berg,steinig"),
  new ArtenEintrag("pflanze.sorbus_aucuparia","Vogelbeere","Sorbus aucuparia",ArtenGruppe.Pflanze,"wald,licht,berg",modelltyp:1,variante:1,feuchtemin:.28f,lichtmin:.35f,felsmax:.72f,hoehenmax:.85f),
  new ArtenEintrag("pflanze.festuca_pumila","Alpenschwingel","Festuca pumila",ArtenGruppe.Pflanze,"berg,trocken,steinig",false,"Stellvertretender alpiner Schwingel; Bestimmung noch offen."),
  new ArtenEintrag("pflanze.thymus_serpyllum","Sand-Thymian","Thymus serpyllum",ArtenGruppe.Pflanze,"licht,trocken"),
  new ArtenEintrag("pflanze.sempervivum_tectorum","Dach-Hauswurz","Sempervivum tectorum",ArtenGruppe.Pflanze,"fels,trocken",false,"Stellvertretender Hauswurz-Entwurf; Standortprüfung offen."),
  new ArtenEintrag("pflanze.salix_alba","Silberweide","Salix alba",ArtenGruppe.Pflanze,"ufer,feucht"),
  new ArtenEintrag("pflanze.phragmites_australis","Schilf","Phragmites australis",ArtenGruppe.Pflanze,"ufer,nass"),
  new ArtenEintrag("pflanze.caltha_palustris","Sumpfdotterblume","Caltha palustris",ArtenGruppe.Pflanze,"ufer,nass"),
  new ArtenEintrag("pflanze.carex","Segge","Carex",ArtenGruppe.Pflanze,"ufer,feucht",false,"Gattung; konkrete Art offen."),
  new ArtenEintrag("pflanze.nymphaea_alba","Weiße Seerose","Nymphaea alba",ArtenGruppe.Pflanze,"stillwasser"),
  new ArtenEintrag("pflanze.alnus_glutinosa","Schwarzerle","Alnus glutinosa",ArtenGruppe.Pflanze,"ufer,nass"),
  new ArtenEintrag("tier.lepus_europaeus","Feldhase","Lepus europaeus",ArtenGruppe.Tier,"offenland,saum"),
  new ArtenEintrag("tier.capreolus_capreolus","Reh","Capreolus capreolus",ArtenGruppe.Tier,"wald,saum"),
  new ArtenEintrag("tier.cervus_elaphus","Rothirsch","Cervus elaphus",ArtenGruppe.Tier,"wald,lichtung"),
  new ArtenEintrag("tier.rupicapra_rupicapra","Gämse","Rupicapra rupicapra",ArtenGruppe.Tier,"berg,fels"),
  new ArtenEintrag("tier.canis_lupus","Wolf","Canis lupus",ArtenGruppe.Tier,"wald,offenland"),
  new ArtenEintrag("tier.ursus_arctos","Braunbär","Ursus arctos",ArtenGruppe.Tier,"wald,berg"),
  new ArtenEintrag("tier.vulpes_vulpes","Fuchs","Vulpes vulpes",ArtenGruppe.Tier,"wald,offenland"),
  new ArtenEintrag("tier.sus_scrofa","Wildschwein","Sus scrofa",ArtenGruppe.Tier,"wald,feucht"),
  new ArtenEintrag("tier.corvus_corax","Kolkrabe","Corvus corax",ArtenGruppe.Tier,"wald,berg"),
  new ArtenEintrag("tier.garrulus_glandarius","Eichelhäher","Garrulus glandarius",ArtenGruppe.Tier,"wald"),
  new ArtenEintrag("tier.dendrocopos_major","Buntspecht","Dendrocopos major",ArtenGruppe.Tier,"wald,totholz"),
  new ArtenEintrag("tier.alcedo_atthis","Eisvogel","Alcedo atthis",ArtenGruppe.Tier,"ufer,fliesswasser"),
  new ArtenEintrag("tier.ardea_cinerea","Graureiher","Ardea cinerea",ArtenGruppe.Tier,"ufer,gewaesser"),
  new ArtenEintrag("tier.strix_aluco","Waldkauz","Strix aluco",ArtenGruppe.Tier,"wald,altholz"),
  new ArtenEintrag("tier.bombus_terrestris","Dunkle Erdhummel","Bombus terrestris",ArtenGruppe.Tier,"blueten,saum"),
  new ArtenEintrag("tier.bergfalter","Bergfalter","",ArtenGruppe.Tier,"berg,blueten",true,"Fiktive vorhandene Art; Modellzuordnung offen."),
  new ArtenEintrag("tier.calopteryx","Prachtlibelle","Calopteryx",ArtenGruppe.Tier,"ufer,fliesswasser",false,"Gattung; konkrete Art offen."),
  new ArtenEintrag("tier.lucanus_cervus","Hirschkäfer","Lucanus cervus",ArtenGruppe.Tier,"wald,laubholz,totholz"),
  new ArtenEintrag("tier.rana_temporaria","Grasfrosch","Rana temporaria",ArtenGruppe.Tier,"feucht,gewaesser"),
  new ArtenEintrag("tier.salmo_trutta_fario","Bachforelle","Salmo trutta fario",ArtenGruppe.Tier,"fliesswasser,kuehl"),
  new ArtenEintrag("pflanze.ceratophyllum_demersum","Raues Hornblatt","Ceratophyllum demersum",ArtenGruppe.Pflanze,"wasser,stillwasser"),
  new ArtenEintrag("pflanze.ranunculus_fluitans","Flutender Wasser-Hahnenfuß","Ranunculus fluitans",ArtenGruppe.Pflanze,"wasser,fliesswasser"),
  new ArtenEintrag("pflanze.fontinalis_antipyretica","Gewöhnliches Quellmoos","Fontinalis antipyretica",ArtenGruppe.Pflanze,"wasser,fliesswasser"),
  new ArtenEintrag("tier.cottus_gobio","Groppe","Cottus gobio",ArtenGruppe.Tier,"wasser,fliesswasser,kies"),
  new ArtenEintrag("tier.gammarus_pulex","Bachflohkrebs","Gammarus pulex",ArtenGruppe.Tier,"wasser,fliesswasser,laub"),
  new ArtenEintrag("tier.scardinius_erythrophthalmus","Rotfeder","Scardinius erythrophthalmus",ArtenGruppe.Tier,"wasser,stillwasser,ufer,pflanzenreich",false,"Prozedurales Spielmodell; keine biologische Bestimmung."),
  new ArtenEintrag("pflanze.asplenium_scolopendrium","Hirschzungenfarn","Asplenium scolopendrium",ArtenGruppe.Pflanze,"hoehlenmund,kalk,feucht"),
  new ArtenEintrag("pflanze.schistostega_pennata","Leuchtmoos","Schistostega pennata",ArtenGruppe.Pflanze,"schattig,feucht,kalkarm,regengeschuetzt"),
  new ArtenEintrag("pilz.holzmyzel","Pilzmyzel am Holz","",ArtenGruppe.Pilz,"holz,feucht",false,"Sammelgruppe; keine bestimmte Pilzart."),
  new ArtenEintrag("tier.meta_menardi","Große Höhlenspinne","Meta menardi",ArtenGruppe.Tier,"hoehlenwand,feucht"),
  new ArtenEintrag("tier.myotis_myotis","Großes Mausohr","Myotis myotis",ArtenGruppe.Tier,"hoehle,quartier,frostfrei"),
  new ArtenEintrag("tier.niphargus","Höhlenflohkrebs","Niphargus",ArtenGruppe.Tier,"grundwasser,hoehle",false,"Gattung; konkrete Art offen.")
 };
 static readonly Dictionary<string,ArtenEintrag> index=Index();
 static Dictionary<string,ArtenEintrag> Index(){var d=new Dictionary<string,ArtenEintrag>(StringComparer.Ordinal);foreach(var a in daten)d.Add(a.Id,a);return d;}
 public static int Anzahl=>daten.Length;
 public static ArtenEintrag Eintrag(int i)=>daten[i];
 public static bool Suche(string id,out ArtenEintrag eintrag){if(id==null){eintrag=null;return false;}return index.TryGetValue(id,out eintrag);}
}
}
