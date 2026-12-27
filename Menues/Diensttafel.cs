using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Blatt „Ortsdienste“ über der Karte (Z57.2). Inhalt kommt aus Spiel/Ortsdienste.cs.
public partial class Ablauf {
 bool dienstAnsicht;
 void Diensttafel(float bx,float by,float breite,float hoehe){
    var f=fahrt;var liste=f.Ortsdienste();
    u.Tafel(bx,by,breite,hoehe,.985f);
    int blatt=u.Reiter(blattNamen,2,bx+20,by+9,466,36,15);if(blatt!=2){dienstAnsicht=false;rufBlatt=blatt==1;}
    u.Wort(f.Nachtzeit?"Es ist Nacht":"Es ist Tag",bx+breite-24,by+27,15,f.Nachtzeit?Wasser:Gold,1,2);
    float zh=(hoehe-56-40)/Max(1,liste.Count),knopf=150,links=bx+48,spalte=links+176;
    for(int i=0;i<liste.Count;i++){
       var d=liste[i];float y=by+56+i*zh,m=y+zh*.5f-2;
       u.Mulde(bx+20,y,breite-40,zh-5,.6f,Stil.Bronze,.25f);
       u.Raute(bx+34,m,5,d.offen?Wasser:Rot,1,d.offen);
       u.Wort(d.name,links,m,17,Elfen,4,0,0,1,168);
       bool heim=i==1&&f.HerbergeMoeglich;
       float rest=bx+breite-24-knopf-(heim?knopf+8:0)-spalte-10;
       u.Wort(d.wer+"   ·   "+d.stand,spalte,m,15,d.offen?Text:Grau,0,0,0,1,rest);
       if(heim&&u.Knopf(f.HerbergeAlsHeim?"Heimort":"Als Heimort",bx+breite-24-2*knopf-8,y+4,knopf-6,zh-13,f.HerbergeAlsHeim,true,1,13))f.HeimortWaehlen(!f.HerbergeAlsHeim);
       if(d.name=="Anschläge"){if(u.Knopf("Aufträge",bx+breite-24-knopf,y+4,knopf-6,zh-13,false,true,1,13))dienstAnsicht=false;}
       else if(u.Knopf("Zeigen",bx+breite-24-knopf,y+4,knopf-6,zh-13,false,d.ort.HasValue,1,13)){
          Kartenort(d.ort.Value,d.name);auftragsAnsicht=false;ton.Effekt("tap",.36f);
       }
    }
    u.Wort(TN(Bel.Auftraege)+" schließt das Blatt.",bx+breite-24,by+hoehe-18,14,Grau,1,2);
    u.Schutz(bx,by,breite,hoehe);
 }
 bool MarkeGewaehlt=>kartenWahl.HasValue&&fahrt.MarkeNahe(kartenWahl.Value,1.5f)>=0;
 // Marke am gewählten Ort setzen oder entfernen (Knopf oder Leertaste).
 void MarkenKnopf(float x,float y,float b,float h){
    bool taste=!auftragsAnsicht&&!u.benutzt&&!u.klick&&(Gedrueckt(KeyCode.Space)||Gedrueckt(KeyCode.JoystickButton2));
    if(u.Knopf(MarkeGewaehlt?"Marke entfernen":"Marke merken",x,y,b,h,MarkeGewaehlt,kartenWahl.HasValue,1,13)||taste){
       fahrt.MarkeUmschalten(kartenWahl.Value,out string text);Melde(text);ton.Effekt("tap",.36f);
       int i=fahrt.MarkeNahe(kartenWahl.Value,1.5f);if(i>=0)kartenName=fahrt.k.marken[i].name;
    }
 }
}
}
