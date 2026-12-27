using UnityEngine;
namespace Aschflut {
// Was in der Charaktererstellung wählbar ist. Nur Spielbares steht hier; Neues kommt hinten dazu, denn die Stelle in
// Voelker und die Nummer stil einer Klasse stehen in den Spielständen. Seiten, Entwurf und Listen lesen nur diese Tabellen.
public sealed class Volkswahl {
 public string name,text;public Vector2 ort;public float blick;public int licht; // Schauplatz: knöcheltief am Teich im Glockenbruch (Suche: --erstellorte), Kamera über dem Wasser, licht: 0 Klar, 1 Tag, 2 Abend, 3 Nacht
 public string[] frauen,maenner;public Color glut=new Color(.83f,.42f,.12f); // Farbe der Funken am Ufer
}
public sealed class Klassenwahl {
 public int stil;public string name,rolle,profil; // stil: Nummer im Spielstand und in Fahrt.Stile; ohne profil keine feste Klasse
 public int ruestung=-1;                          // Satz in ReiseSetNamen, -1 = keiner
 public bool Fest=>profil!=null;
}
public static class Erstellwahl {
 public static readonly Volkswahl[] Voelker={
  new Volkswahl{name="Mensch",ort=new Vector2(83.32f,68.23f),blick=-1.483f,licht=1,text="Zähe Hände, an jede Arbeit gewöhnt. Menschen haben jede Küste dieser Welt besiedelt und fügen sich überall ein.",
   frauen=new[]{"Mirane","Hedda","Sorwen","Talja","Ilvi","Brenna","Kaja","Runa","Marit","Elska"},maenner=new[]{"Joren","Aldwin","Henrik","Tamo","Varik","Leif","Corvin","Emmo","Rasmus","Ivar"}},
  new Volkswahl{name="Zwerg",ort=new Vector2(79.65f,70.32f),blick=2.880f,licht=1,text="Breite Hände mit festem Griff. Zwerge sind kleiner als Menschen, stehen tief und sind schwerer umzuwerfen, als sie aussehen.",
   frauen=new[]{"Dagna","Hilka","Borrun","Grete","Orla","Thyra","Murda","Ketla"},maenner=new[]{"Borgrim","Dunn","Hargo","Orrik","Thrain","Grombart","Kelmut","Brokk"}},
  new Volkswahl{name="Elf",ort=new Vector2(72.20f,70.58f),blick=1.833f,licht=1,text="Schmale Hände mit langen Fingern. Elfen sind hochgewachsen, haben spitze Ohren, bewegen sich ruhig und hören weit.",
   frauen=new[]{"Aelith","Nimue","Sylwen","Ithra","Lioriel","Vaelis","Elowen","Caladh"},maenner=new[]{"Aeris","Ithil","Faelan","Sorel","Theron","Lioran","Vael","Eryndor"}}};
 // Reihenfolge der Anzeige; „Freie Hand“ bleibt die letzte Karte, auch wenn neue Klassen höhere Nummern bekommen.
 public static readonly Klassenwahl[] Klassen={
  new Klassenwahl{stil=0,name="Magier",rolle="Zauber aus mittlerer Entfernung",profil=Ausruestungsprofile.Magie,ruestung=0},
  new Klassenwahl{stil=1,name="Bogenschütze",rolle="Fernkampf und Fallen",profil=Ausruestungsprofile.Bogen,ruestung=1},
  new Klassenwahl{stil=2,name="Krieger",rolle="Nahkampf und Schutz",profil=Ausruestungsprofile.Krieger,ruestung=2},
  new Klassenwahl{stil=3,name="Freie Hand",rolle="Ohne feste Klasse"}};
 public static Volkswahl Volk(int i)=>Voelker[i>=0&&i<Voelker.Length?i:0];
 public static Klassenwahl Klasse(int stil){foreach(var k in Klassen)if(k.stil==stil)return k;return null;}
 public static string Klassenname(int stil)=>Klasse(stil)?.name??"Freie Hand";
 // Spielweisen einer Klasse als Aufzählung, gleich ob zwei oder drei Wege.
 public static string Wege(int stil){
  int n=Klassentafel.Wege(stil);string s="";
  for(int i=0;i<n;i++)s+=(i==0?"":i==n-1?" oder ":", ")+Klassentafel.Name(stil,Klassentafel.AnStelle(stil,i));return s;
 }
 // Alle Tabellen, die je Volk oder Klasse einen Eintrag brauchen. null = stimmig.
 public static string Luecke(){
  int v=Voelker.Length;
  if(Figurform.VolkNamen.Length!=v||Herkunft.ArtAnzahl!=v||Herkunft.Arten.Length!=v)return "Volk fehlt in Figurform oder Herkunft";
  for(int a=0;a<v;a++)for(int h=0;h<Herkunft.Anzahl;h++)if(Herkunft.Geschichte(a,h,0).Length==0||Herkunft.Begegnung(a,h).Length==0)return "Herkunftstext für "+Voelker[a].name;
  foreach(var k in Klassen){
   if(k.stil<0||k.stil>=Fahrt.Stile.Length||k.stil>=Fahrt.Stellungen.Length||Herkunft.Geschichte(0,0,k.stil).Length==0)return "Waffe, Haltung oder Text für "+k.name;
   if(k.Fest&&(k.stil>=Klassenlehre.Kraftname.Length||k.stil>=Klassenlehre.Text.GetLength(0)||Wege(k.stil).Length==0))return "Klassenlehre für "+k.name;
  }
  return null;
 }
}
}
