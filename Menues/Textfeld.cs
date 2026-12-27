using System.Collections.Generic;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Eingabefeld für Fenster: ein- oder mehrzeilig, Schreibmarke mit Pfeilen, Pos1, Ende und Maus, Einfügen mit Strg+V.
// Solange ein Feld aktiv ist, ruhen alle Kurztasten und der Fokus (FeldAktiv). Esc, B oder ein Klick daneben beendet die Eingabe.
public partial class Ablauf {
 string feld="",feldProbe;int feldMarke,feldOben;bool feldFokus;float feldTakt;KeyCode feldHalt;
 bool FeldAktiv=>feld!="";
 void FeldEnde(){if(feld=="")return;feld="";if(feldFokus)u.fokusAn=true;feldFokus=false;}
 static string FeldRein(string s,bool zeilen){
   var b=new StringBuilder();
   foreach(char c in s.Replace("\r\n","\n").Replace('\r','\n').Replace('\t',' ')){
     if(c=='\n'){b.Append(zeilen?'\n':' ');continue;}
     var art=char.GetUnicodeCategory(c);
     // Steuer-, Format- und Ersatzzeichen lehnt der Server ab, die Schriften haben dafür auch keine Zeichen.
     if(art==System.Globalization.UnicodeCategory.Control||art==System.Globalization.UnicodeCategory.Format||art==System.Globalization.UnicodeCategory.Surrogate||art==System.Globalization.UnicodeCategory.PrivateUse||art==System.Globalization.UnicodeCategory.OtherNotAssigned)continue;
     b.Append(c);
   }
   return b.ToString();
 }
 // x = erstes Zeichen, y = Anzahl der Zeichen einer Zeile. weit[i] ist die Breite des Zeichens i.
 List<Vector2Int> FeldZeilen(string t,float b,int size,float[] weit){
   var mass=new Dictionary<char,float>();
   for(int i=0;i<t.Length;i++){if(!mass.TryGetValue(t[i],out float w))mass[t[i]]=w=t[i]=='\n'?0:u.Breite(t[i].ToString(),size);weit[i]=w;}
   var aus=new List<Vector2Int>();int ab=0,luecke=-1;float lang=0;
   for(int i=0;i<t.Length;i++){
     if(t[i]=='\n'){aus.Add(new Vector2Int(ab,i-ab));ab=i+1;luecke=-1;lang=0;continue;}
     lang+=weit[i];
     if(t[i]==' '){luecke=i;continue;}
     if(lang<=b||i==ab)continue;
     int neu=luecke>=ab?luecke+1:i;aus.Add(new Vector2Int(ab,neu-ab));ab=neu;luecke=-1;lang=0;for(int j=ab;j<=i;j++)lang+=weit[j];
   }
   aus.Add(new Vector2Int(ab,t.Length-ab));return aus;
 }
 bool FeldTaste(KeyCode k){
   if(Test)return k==testTaste;
   if(Input.GetKeyDown(k)){feldHalt=k;feldTakt=.42f;return true;}
   if(feldHalt!=k||!Input.GetKey(k))return false;
   feldTakt-=Time.unscaledDeltaTime;if(feldTakt>0)return false;feldTakt=.045f;return true;
 }
 // true: Return in einem einzeiligen Feld
 bool Textfeld(string name,ref string wert,float x,float y,float b,float h,int max,string leer,bool mehrzeilig=false,bool frei=true,bool ziffern=false){
   wert??="";const int size=15;float innen=b-24,zeile=size*u.textSkala*1.4f;bool an=feld==name,fertig=false;
   if(an&&!frei){FeldEnde();an=false;}
   bool drin=u.Bereich(x,y,b,h),klick=u.klick;
   bool taste=u.Taste(x,y,b,h,frei);
   if(taste&&!an){if(!FeldAktiv)feldFokus=u.fokusAn;feld=name;feldMarke=wert.Length;feldOben=0;u.fokusAn=false;an=true;}
   else if(an&&klick&&!drin){feldFokus=false;feld="";an=false;}
   if(an){
     feldMarke=Clamp(feldMarke,0,wert.Length);
     string ein=Test?feldProbe??"":Application.isFocused?Input.inputString:"";feldProbe=null;
     bool strg=!Test&&(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl));
     if(strg&&!Input.GetKey(KeyCode.RightAlt)&&Input.GetKeyDown(KeyCode.V))ein=GUIUtility.systemCopyBuffer??"";
     else if(strg&&!Input.GetKey(KeyCode.RightAlt))ein="";
     var neu=new StringBuilder();
     foreach(char c in ein){
       if(c=='\b'){if(neu.Length>0)neu.Length--;else if(feldMarke>0){wert=wert.Remove(--feldMarke,1);}continue;}
       if((c=='\n'||c=='\r')&&!mehrzeilig&&!strg){fertig=true;break;}
       neu.Append(c);
     }
     if(neu.Length>0)foreach(char c in FeldRein(neu.ToString(),mehrzeilig)){
       if(ziffern&&(c<'0'||c>'9'))continue;
       string probe=wert.Insert(feldMarke,c.ToString());
       if(probe.Length>max||NetzJsonLaenge(probe)>NetzTextBytes)break;
       wert=probe;feldMarke++;
     }
     if(FeldTaste(KeyCode.Delete)&&feldMarke<wert.Length)wert=wert.Remove(feldMarke,1);
     if(FeldTaste(KeyCode.LeftArrow))feldMarke=Max(0,feldMarke-1);
     if(FeldTaste(KeyCode.RightArrow))feldMarke=Min(wert.Length,feldMarke+1);
   }
   var weit=new float[wert.Length];var zeilen=mehrzeilig?FeldZeilen(wert,innen,size,weit):null;
   if(!mehrzeilig){for(int i=0;i<wert.Length;i++)weit[i]=u.Breite(wert[i].ToString(),size);zeilen=new List<Vector2Int>{new Vector2Int(0,wert.Length)};}
   string jetzt=wert;
   int Reihe(int marke){int n=0;for(int i=0;i<zeilen.Count;i++)if(zeilen[i].x<=marke)n=i;return n;}
   float Ort(int n,int marke){float w=0;for(int i=zeilen[n].x;i<Min(marke,jetzt.Length);i++)w+=weit[i];return w;}
   int An(int n,float ziel){int i=zeilen[n].x,ende=i+zeilen[n].y;if(n<zeilen.Count-1&&ende>i&&jetzt[ende-1]==' ')ende--;float w=0;while(i<ende&&w+weit[i]*.5f<ziel)w+=weit[i++];return i;}
   int sicht=mehrzeilig?Max(1,FloorToInt((h-14)/zeile)):1;float schub=0;
   if(an){
     int r=Reihe(feldMarke);float ort=Ort(r,feldMarke);
     if(mehrzeilig&&FeldTaste(KeyCode.UpArrow))feldMarke=r>0?An(r-1,ort):0;
     if(mehrzeilig&&FeldTaste(KeyCode.DownArrow))feldMarke=r<zeilen.Count-1?An(r+1,ort):wert.Length;
     if(FeldTaste(KeyCode.Home))feldMarke=zeilen[r].x;
     if(FeldTaste(KeyCode.End))feldMarke=An(r,1e6f);
     if(taste&&drin&&!Test&&!feldFokus&&wert.Length>0)feldMarke=An(Clamp(feldOben+FloorToInt((u.my-y-7)/zeile),0,zeilen.Count-1),u.mx-x-12+(mehrzeilig?0:Max(0,Ort(0,feldMarke)-innen)));
     r=Reihe(feldMarke);if(drin&&u.rad!=0)feldOben-=RoundToInt(Sign(u.rad));else feldOben=Clamp(feldOben,r-sicht+1,r);
     feldOben=Clamp(feldOben,0,Max(0,zeilen.Count-sicht));if(!mehrzeilig)schub=Max(0,Ort(0,feldMarke)-innen);
   }
   float hell=an?1:drin&&frei?.75f:.5f;
   u.NeunTeil("KnopfFlaeche",x,y,b,h,6,.25f,0x0b080b,.95f,.95f,an?0x1d1512:0x120e12);
   u.NeunTeil("KnopfRahmen",x,y,b,h,6,.25f,an?0xf0c07c:Stil.Bronze,hell);
   int oben=an?feldOben:0;float ty=mehrzeilig?y+9+zeile*.5f:y+h*.5f;
   if(wert==""&&!an)u.Wort(leer,x+12,ty,size,Grau,0,0,0,1,innen);
   for(int n=oben;n<Min(zeilen.Count,oben+sicht);n++){
     int von=zeilen[n].x,zahl=zeilen[n].y;
     if(!mehrzeilig){float w=0;while(zahl>0&&w<schub){w+=weit[von++];zahl--;}float s=0;int m=0;while(m<zahl&&s+weit[von+m]<=innen+1)s+=weit[von+m++];zahl=m;}
     string text=wert.Substring(von,zahl).TrimEnd('\n',' ');if(text!="")u.Wort(text,x+12,ty+(n-oben)*zeile,size,frei?Elfen:Grau);
   }
   if(zeilen.Count>sicht){ // Stand im langen Text
     float lang=(h-12)*sicht/zeilen.Count;u.Grund(x+b-7,y+6+(h-12-lang)*oben/Max(1,zeilen.Count-sicht),3,lang,Stil.Bronze,.9f);
   }
   if(an&&(Test||Repeat(uiZeit,1.06f)<.62f)){
     int r=Reihe(feldMarke);if(r>=oben&&r<oben+sicht){
       float von=0;if(!mehrzeilig){int i=0;while(i<wert.Length&&von<schub)von+=weit[i++];}
       u.Grund(x+12+Ort(r,feldMarke)-von,ty+(r-oben)*zeile-zeile*.42f,2,zeile*.84f,Gold);
     }
   }
   return fertig;
 }
}
}
