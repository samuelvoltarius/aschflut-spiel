using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Fahrt {
 public static readonly string[] Jagdstoffe={"Glutschuppe","Schmelzherz","Nebelfeder","Gischtperle","Sichelhorn","Kronensplitter"};
 public static readonly string[] JagdSlots={"Gewand","Armreif","Stiefel"};
 public static int JagdSerie(int rezept)=>rezept/3;
 public static int JagdSlot(int rezept)=>rezept%3;
 public static int JagdSet(int serie)=>serie==2?3:serie==1?2:0;
 public static int JagdStoff(int rezept,int art){
   int serie=JagdSerie(rezept),slot=JagdSlot(rezept);
   if(art==2*serie)return 2+slot;
   if(art==2*serie+1)return slot==2?2:1;
   return 0;
 }
 public int Jagdbedarf(int rezept,int art)=>JagdStoff(rezept,art);
 public bool JagdHat(int rezept){
   for(int i=0;i<6;i++)if(s.vorrat[i]<JagdStoff(rezept,i))return false;
   return true;
 }
 public string JagdQuelle(int art){
   int serie=art/2;
   if(art%2==0)return g.monsters[3*serie].name+", "+g.monsters[3*serie+1].name+", "+g.monsters[3*serie+2].name;
   return g.bosses[serie].name+" oder "+g.elites[serie]+" (Elite)";
 }
 public string JagdKosten(int rezept){
   int serie=JagdSerie(rezept);
   return JagdStoff(rezept,2*serie)+" × "+Jagdstoffe[2*serie]+"   ·   "+JagdStoff(rezept,2*serie+1)+" × "+Jagdstoffe[2*serie+1];
 }
 public string JagdName(int rezept){
   int serie=JagdSerie(rezept);
   return g.bosses[serie].name+" · "+JagdSlots[JagdSlot(rezept)];
 }
 public static int JagdBerufsstufe(int rezept)=>rezept>=0&&rezept<9?(JagdSlot(rezept)==2?2:1):0;
 public bool JagdGrund(int rezept,out string grund){
   grund="Ungültiges Rezept.";if(rezept<0||rezept>8)return false;
   if(g==null||!g.Bruch||!Daheim){grund="Nur an der Schmiede in der Wacht.";return false;}
   if(probe||k.gefahr>0||p.hp<=0){grund="Erst die Gefahr beenden.";return false;}
   if(!BerufKann("held","schmied",JagdBerufsstufe(rezept),out grund)){grund="Schmied · "+grund+" Fertige zuerst einfachere Jagdstücke.";return false;}
   if(s.Tasche>=s.TaschenKapazitaet){grund="Tasche voll.";return false;}
   if(!JagdHat(rezept)){grund="Es fehlen Werkstoffe der Jagd.";return false;}
   if(s.berufsfolge==int.MaxValue){grund="Keine freie Herstellungsnummer.";return false;}
   grund="Alle Zutaten liegen bereit.";return true;
 }
 public bool JagdKann(int rezept)=>JagdGrund(rezept,out _);
 public Fund Jagdzeigen(int rezept){
   if(rezept<0||rezept>8)return null;
   int serie=JagdSerie(rezept),slot=JagdSlot(rezept);
   int saat=s.seed,folge=s.folge;
   Fund a=null;
   try{a=Wuerfle(slot,4,JagdSet(serie));}
   finally{s.seed=saat;s.folge=folge;}
   if(a!=null){a.schmuck=rezept+1;a.name=JagdName(rezept);}
   return a;
 }
 public Fund Jagdschmiede(int rezept){
   if(!JagdKann(rezept))return null;
   int serie=JagdSerie(rezept),slot=JagdSlot(rezept);
   var a=Wuerfle(slot,4,JagdSet(serie));
   if(a==null)return null;
   int vorgang=BerufVorgangReservieren();if(vorgang==0)return null;
   a.schmuck=rezept+1;a.name=JagdName(rezept);
   for(int i=0;i<6;i++)s.vorrat[i]-=JagdStoff(rezept,i);
   BerufLernenEinmal("held","schmied",10,vorgang);
   s.besitz.Add(a);s.gefunden[a.rank]++;s.wunsch=rezept;geaendert=true;
   Anstoss("item",p.ort,w.Farbe(a.rank),a.id);
   return a;
 }
 void JagdBeute(int id){
   if(g==null||!g.Bruch||k==null)return;
   var m=k.Wacht(id);
    if(m==null||m.hp>0||m.ruf||IstGeleitAngreifer(m)||m.gebucht)return;
    m.gebucht=true; // ein Sieg bucht nur einmal, auch bei doppelter Meldung oder nach dem Laden
    var gabe=Jagdausbeute(m);
    for(int i=0;i<6;i++)JagdGabe(i,gabe[i]);
  }
 void JagdGabe(int art,int n){
   if(art<0||art>=6||n<=0)return;
   s.vorrat[art]=Min(9999,s.vorrat[art]+n);geaendert=true;
 }
}
}
