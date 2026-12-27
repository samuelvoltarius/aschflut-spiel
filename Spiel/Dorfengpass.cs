using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// O149: Zwei Gehende stehen sich in einem Durchgang gegenüber, der nur eine Person breit ist. Jeder steht auf dem Weg
// des anderen, und jede neue Wegsuche führt wieder hierher. Nach einigen Sekunden geht der mit dem kürzeren Rückweg zu
// einer Stelle neben dem Weg des anderen, wartet dort, bis der vorbei ist, und geht dann weiter.
public partial class Fahrt {
 internal static string EngeOhne=""; // nur --engezeitenprobe: schaltet einzelne Sperren zum Vergleich ab
 // Für die Probe: Was hält jemanden in den fünf Richtungen auf, die DorfSchritt versucht?
 internal string EngeGrund(string id){
  var a=DorfPersonVon(id);var vor=DorfOrt(id).Value;var ziel=a.index<a.weg.Count?a.weg[a.index]:a.stufe==3?a.Heim:a.Ziel;string s=DorfName(id)+" "+vor.ToString("F2")+" → "+ziel.ToString("F2")+" Punkt "+a.index+"/"+a.weg.Count+" Ende "+(a.stufe==3?a.Heim:a.Ziel).ToString("F1")+" "+a.grund+(dorfWeicht.TryGetValue(id,out var gang)?" weicht "+gang.fuer+" "+gang.index+"/"+gang.weg.Count:"")+" |"+EngeRichtungen(id,vor,ziel);
  foreach(var x in Dorf.leute)if(x!=a&&DorfOrt(x.id) is Vector2 xo&&(xo-vor).sqrMagnitude<6)s+=" || "+DorfName(x.id)+" "+xo.ToString("F2")+" "+Dorfzweck.Name(x.zweck)+x.stufe+(dorfWeicht.TryGetValue(x.id,out var xg)?" weicht "+xg.fuer:"");
  if(Dorfkette!=null)for(int i=0;i<KetteZahl;i++){var m=KetteMann(i);if(m!=null&&(m.Ort-vor).sqrMagnitude<9)s+=" || "+m.id+" "+m.Ort.ToString("F2")+(m.karre?" Karre":"")+" "+m.stufe+"/"+m.tat+" steht "+m.stillstand.ToString("F1")+" "+m.grund+(m.stufe==1&&m.index<m.weg.Count?" → "+m.weg[m.index].ToString("F2")+EngeRichtungen(m.id,m.Ort,m.weg[m.index]):"");}
  return s;
 }
 string EngeRichtungen(string id,Vector2 vor,Vector2 ziel){
  string s="";var richt=(ziel-vor).normalized;foreach(float w in new[]{0,-.9f,.9f,-1.5f,1.5f}){var r=new Vector2(richt.x*Mathf.Cos(w)-richt.y*Mathf.Sin(w),richt.x*Mathf.Sin(w)+richt.y*Mathf.Cos(w));var neu=g.Gehe(vor,r*.06f,.34f,Offen,true,true);
   s+=" "+w.ToString("F1")+":"+((neu-vor).sqrMagnitude<.000001f?"Boden ":"")+(PlatzVorFuss(vor,neu,.34f,1.8f)?"Platz ":"")+(KarrenVorFuss(vor,neu)?"Wagen ":"")+(KarreVorFuss(id,vor,neu)?"Schubkarre ":"")+(PersonFest(neu)&&!PersonFest(vor)?(FussFest(neu)?"FussFest ":"")+(FestFuerLeute(neu)?"Geraet ":"")+(AmAusbilder(neu)?"Ausbilder ":"")+(AmPfosten(neu)?"Pfosten ":"")+(FussSperre(neu)?"Sperre ":""):"");
   foreach(var x in dorfIds)if(x!=id&&(DorfZuNah(DorfOrt(x),vor,neu)||DorfZuNah(PersonSicht?.Invoke(x),vor,neu)))s+=DorfName(x)+" ";if(KetteImWeg(id,vor,neu))s+="Kette ";}
  return s;
 }
 internal static bool EngpassRegel=true; // nur --engpassprobe schaltet sie zum Vergleich ab
 internal int EngpassZahl;internal static System.Action<string> EngpassSagt; // nur für die Probe
 const float EngpassGeduld=3,EngpassPlatz=.85f,EngpassFeld=.25f;
 sealed class Ausweichgang {public List<Vector2> weg,seiner;public int index;public float vorbei;public string fuer;public float bis,steht;public int stufe;}
 readonly Dictionary<string,Ausweichgang> dorfWeicht=new Dictionary<string,Ausweichgang>();
 readonly Dictionary<string,Vector3> dorfStau=new Dictionary<string,Vector3>(); // Ort, seit wann ohne Fortschritt
 internal bool DorfWeicht(string id)=>dorfWeicht.ContainsKey(id);

 // Wie lange jemand schon auf der Stelle oder in einem kleinen Umkreis hin und her geht.
 readonly Dictionary<string,Vector3> dorfKreist=new Dictionary<string,Vector3>();
 float DorfKreist(string id,Vector2 ort){
  if(!dorfKreist.TryGetValue(id,out var s)||(new Vector2(s.x,s.y)-ort).sqrMagnitude>1.5f||k.zeit<s.z||k.zeit-s.z>90){dorfKreist[id]=new Vector3(ort.x,ort.y,k.zeit);return 0;}return k.zeit-s.z;
 }

 // Die nächsten Meter, die jemand noch gehen will. Wer zurücktritt, geht seinen Rückweg.
 List<Vector2> EngpassStrecke(DorfPerson a,Vector2 ort,float weit=7){
  var l=new List<Vector2>{ort};List<Vector2> w=a.weg;int i=a.index;if(dorfWeicht.TryGetValue(a.id,out var x)){w=x.weg;i=x.index;}
  for(;i<w.Count&&weit>0;i++){weit-=(w[i]-l[l.Count-1]).magnitude;l.Add(w[i]);}return l;
 }
 static float EngpassAbstand(List<Vector2> weg,Vector2 q){
  float best=(weg[0]-q).sqrMagnitude;for(int i=1;i<weg.Count;i++){var v=weg[i]-weg[i-1];float l=v.sqrMagnitude;var n=l<.0001f?weg[i]:weg[i-1]+v*Mathf.Clamp01(Vector2.Dot(q-weg[i-1],v)/l);best=Mathf.Min(best,(n-q).sqrMagnitude);}return Mathf.Sqrt(best);
 }
 // true: Die Person tritt gerade zurück oder wartet, der eigentliche Gang ruht so lange.
 bool DorfEngpass(DorfPerson a,Vector2 ort,float dt){
  if(!EngpassRegel)return false;
  if(dorfWeicht.TryGetValue(a.id,out var x)){if(EngpassWeiter(a,x,ort,dt))return true;dorfWeicht.Remove(a.id);dorfStau.Remove(a.id);dorfNeuerWeg.Add(a.id);a.stillstand=0;return false;}
  if(!dorfStau.TryGetValue(a.id,out var s)||(new Vector2(s.x,s.y)-ort).sqrMagnitude>.25f||k.zeit<s.z){dorfStau[a.id]=new Vector3(ort.x,ort.y,k.zeit);return false;}
  float steht=k.zeit-s.z;if(steht<.8f)return false;
  if(steht>=1.5f&&EngpassKarre(a,ort))return true;
  foreach(var b in Dorf.leute){
   if(b==a||b.stufe!=1&&b.stufe!=3)continue;var bo=DorfOrt(b.id);if(!bo.HasValue||(bo.Value-ort).sqrMagnitude>1.3f)continue;
   if(dorfWeicht.TryGetValue(b.id,out var y)){
    // Wer zurücktritt, hat Vorrang vor dem hinter ihm.
    if(y.fuer==a.id||y.index>=y.weg.Count||EngpassAbstand(EngpassStrecke(b,bo.Value),ort)>.7f||!DorfTaktFrei(a.id+".engpass",2))continue;
    var meide=new List<Vector2>(EngpassStrecke(b,bo.Value));var platz=EngpassRueckweg(a,ort,meide,out _);if(platz==null)continue;EngpassTritt(a,b,platz,meide);return true;
   }
   if(steht<EngpassGeduld||!dorfStau.TryGetValue(b.id,out var bs)||k.zeit-bs.z<EngpassGeduld)continue;
   // Der gespeicherte Weg ist hier schon durch Seitschritte verbogen. Es zählt der, den beide wirklich gehen müssen.
   int ra=EngpassWeg(a,ort,out var meiner),rb=EngpassWeg(b,bo.Value,out var seiner);EngpassSagt?.Invoke(DorfName(a.id)+" gegen "+DorfName(b.id)+" Wege "+ra+"/"+rb+" Abstand "+EngpassAbstand(meiner,bo.Value).ToString("F2")+"/"+EngpassAbstand(seiner,ort).ToString("F2")+" meiner "+EngpassText(meiner)+" seiner "+EngpassText(seiner));if(ra<0||rb<0)return true;
   if(EngpassAbstand(seiner,ort)>.7f||EngpassAbstand(meiner,bo.Value)>.7f)continue;if(!DorfTaktFrei(a.id+".engpass",2))return false;
   var frei=EngpassRueckweg(a,ort,seiner,out float lang);var seins=EngpassRueckweg(b,bo.Value,meiner,out float langB);EngpassSagt?.Invoke("Rückweg "+DorfName(a.id)+" "+EngpassText(frei)+" "+lang+" | "+DorfName(b.id)+" "+EngpassText(seins)+" "+langB);if(frei==null&&seins==null)continue;
   if(Dorfzweck.Dringend(a.zweck)&&a.stufe==1)lang+=4;if(Dorfzweck.Dringend(b.zweck)&&b.stufe==1)langB+=4;
   bool ich=seins==null||frei!=null&&(Mathf.Abs(lang-langB)<.3f?string.CompareOrdinal(a.id,b.id)<0:lang<langB);
   if(ich){EngpassTritt(a,b,frei,seiner);EngpassGeht(b,seiner);return true;}EngpassTritt(b,a,seins,meiner);EngpassGeht(a,meiner);return false;
  }
  return false;
 }
 // O190: Die Handwerker der Lieferkette kennen diese Regel nicht. Mit der Schubkarre können sie auch nicht zurück. Steckt einer
 // fest, tritt jeder, der auf seiner Strecke steht, so weit zur Seite, dass Mann und Karre vorbeikommen.
 readonly Dictionary<string,(Vector2 ort,float seit,float zuletzt)> ketteStau=new Dictionary<string,(Vector2,float,float)>();
 void KetteStauMerken(KettenPerson m){
  if(!ketteStau.TryGetValue(m.id,out var s)||(s.ort-m.Ort).sqrMagnitude>.25f||k.zeit<s.seit||k.zeit-s.zuletzt>1)s=(m.Ort,k.zeit,0);s.zuletzt=k.zeit;ketteStau[m.id]=s;
 }
 // Rückwärts, mit dem Gesicht und der Karre weiter nach vorn, bis zu 2,2 m. Dann wartet er, bis die sieben Sekunden um sind.
 readonly Dictionary<string,(Vector2 von,float bis)> ketteRueckt=new Dictionary<string,(Vector2,float)>();
 bool KetteRueckt(KettenPerson m,float lauf){
  if(!ketteRueckt.TryGetValue(m.id,out var z)||k.zeit>z.bis||k.zeit<z.bis-10)return false;
  if((m.Ort-z.von).sqrMagnitude>4.8f)return true;var v=m.weg[m.index]-m.Ort;if(v.sqrMagnitude<.0001f)return true;
  var neu=DorfSchritt(m.id,m.Ort,-v,lauf*.6f);m.x=neu.x;m.z=neu.y;m.stillstand=0;return true;
 }
 KettenPerson KetteGehend(string id){if(Dorfkette==null)return null;for(int i=KetteZahl-1;i>=0;i--){var m=KetteMann(i);if(m!=null&&m.id==id)return m.stufe==1&&!KetteDrinnen(m)?m:null;}return null;}
 bool EngpassKarre(DorfPerson a,Vector2 ort){
  if(Dorfkette==null)return false;
  for(int i=KetteZahl-1;i>=0;i--){var m=KetteMann(i);if(m==null||m.stufe!=1||m.index>=m.weg.Count||(m.Ort-ort).sqrMagnitude>9||!ketteStau.TryGetValue(m.id,out var s)||k.zeit-s.zuletzt>1||k.zeit-s.seit<2)continue;
   var seine=new List<Vector2>{m.Ort};float weit=7;for(int j=m.index;j<m.weg.Count&&weit>0;j++){weit-=(m.weg[j]-seine[seine.Count-1]).magnitude;seine.Add(m.weg[j]);}
   float breit=m.karre?1f:EngpassPlatz;if(EngpassAbstand(seine,ort)>=breit-.1f||!DorfTaktFrei(a.id+".karre",2))continue;
   var frei=EngpassRueckweg(a,ort,seine,out _,breit);
   // Weit weg kommt er nicht: Dann genügt der knappe Platz neben den nächsten Metern. Gibt es auch den nicht, geht der Handwerker zurück.
   if(frei==null){float nah=3;int n=1;while(n<seine.Count&&nah>0){nah-=(seine[n]-seine[n-1]).magnitude;n++;}seine=seine.GetRange(0,n);if(EngpassAbstand(seine,ort)<.78f)frei=EngpassRueckweg(a,ort,seine,out _,.78f);}
   if(frei==null){if(!ketteRueckt.TryGetValue(m.id,out var z)||k.zeit>z.bis+4||k.zeit<z.bis-10)ketteRueckt[m.id]=(m.Ort,k.zeit+7);continue;}
   // Kurz gewartet genügt: Der Handwerker sucht seinen Weg oft neu und kommt dann gar nicht mehr hier vorbei.
   EngpassTritt(a,m.id,frei,seine);dorfWeicht[a.id].bis=k.zeit+9;return true;}
  return false;
 }
 static string EngpassText(List<Vector2> w){if(w==null)return "keiner";string z="";for(int i=0;i<w.Count&&i<7;i++)z+=w[i].ToString("F2");return z;}
 int EngpassWeg(DorfPerson a,Vector2 ort,out List<Vector2> weg){weg=new List<Vector2>();int r=DorfPfadStand(ort,a.stufe==3?a.Heim:a.Ziel,weg,.25f);weg.Insert(0,ort);
  // An der Engstelle selbst findet die Suche manchmal nichts. Dann gilt der Weg, auf dem die Person hergekommen ist.
  if(r==0)weg=EngpassStrecke(a,ort,99);return r;}
 void EngpassGeht(DorfPerson a,List<Vector2> weg){a.weg=weg.GetRange(1,weg.Count-1);a.index=0;a.stillstand=0;dorfStau.Remove(a.id);dorfFern.Remove(a.id);dorfNeuerWeg.Remove(a.id);}
 // Wie weit jemand auf einem Weg ist: Länge bis zum nächstgelegenen Punkt.
 static float EngpassLauf(List<Vector2> weg,Vector2 q){
  float best=float.MaxValue,lauf=0,wo=0;for(int i=1;i<weg.Count&&lauf<20;i++){var v=weg[i]-weg[i-1];float l=v.magnitude,u=l<.001f?0:Mathf.Clamp(Vector2.Dot(q-weg[i-1],v)/l,0,l);float d=(weg[i-1]+(l<.001f?Vector2.zero:v/l*u)-q).sqrMagnitude;if(d<best-.0001f){best=d;wo=lauf+u;}lauf+=l;}return wo;
 }
 void EngpassTritt(DorfPerson a,DorfPerson b,List<Vector2> weg,List<Vector2> seiner)=>EngpassTritt(a,b.id,weg,seiner);
 void EngpassTritt(DorfPerson a,string b,List<Vector2> weg,List<Vector2> seiner){
  // Vorbei ist der andere hinter der letzten Stelle seines Wegs, die der geräumten Strecke noch zu nah kommt.
  float vorbei=0;var ort=DorfOrt(a.id).Value;foreach(var q in weg)vorbei=Mathf.Max(vorbei,EngpassLetzte(seiner,q));vorbei=Mathf.Max(vorbei,EngpassLetzte(seiner,ort));
  dorfWeicht[a.id]=new Ausweichgang{weg=weg,seiner=seiner,vorbei=vorbei,fuer=b,bis=k.zeit+25,stufe=a.stufe};EngpassZahl++;
 }
 static float EngpassLetzte(List<Vector2> weg,Vector2 q){float lauf=0,letzte=0;for(int i=1;i<weg.Count&&lauf<14;i++){float l=(weg[i]-weg[i-1]).magnitude;for(float u=0;u<=l;u+=.1f)if((Vector2.Lerp(weg[i-1],weg[i],l<.001f?0:u/l)-q).sqrMagnitude<.9f)letzte=lauf+u;lauf+=l;}return letzte;}
 bool EngpassWeiter(DorfPerson a,Ausweichgang x,Vector2 ort,float dt){
  var b=DorfPersonVon(x.fuer);var bo=b==null?KetteGehend(x.fuer)?.Ort:DorfOrt(b.id);if(a.stufe!=x.stufe||!bo.HasValue||b!=null&&b.stufe!=1&&b.stufe!=3||k.zeit>x.bis||k.zeit<x.bis-26)return false;
  if(x.index<x.weg.Count){
   if((x.weg[x.index]-ort).sqrMagnitude<.0025f){x.index++;return true;}
   var neu=DorfSchritt(a.id,ort,x.weg[x.index]-ort,DorfTempo*dt);if((neu-ort).sqrMagnitude<.0000005f){x.steht+=dt;return x.steht<8;}
   DorfSetze(a.id,neu);return true;
  }
  if(b==null&&(bo.Value-ort).sqrMagnitude>7.8f)return false;
  return EngpassLauf(x.seiner,bo.Value)<x.vorbei||(bo.Value-ort).sqrMagnitude<.55f;
 }
 // Kürzester begehbarer Weg zu einer Stelle, an der der andere vorbeikommt. Wer steht, zählt als Hindernis; Gehende treten notfalls selbst zurück.
 List<Vector2> EngpassRueckweg(DorfPerson a,Vector2 ort,List<Vector2> meide,out float lang,float platz=EngpassPlatz){
  lang=0;var fest=new List<Vector2>();foreach(var id in dorfIds)if(id!=a.id){var o=DorfOrt(id);var y=DorfPersonVon(id);if(o.HasValue&&(o.Value-ort).sqrMagnitude<64&&((o.Value-meide[0]).sqrMagnitude<.01f||y==null||y.stufe!=1&&y.stufe!=3))fest.Add(o.Value);}
  if((p.ort-ort).sqrMagnitude<64)fest.Add(p.ort);
  return EngpassSuche(a,ort,fest,q=>EngpassAbstand(meide,q)>=platz&&!DorfBesetzt(q,.75f,a.id)&&KarrenTiefe(q,.34f)<=0,out lang);
 }
 List<Vector2> EngpassSuche(DorfPerson a,Vector2 ort,List<Vector2> fest,System.Func<Vector2,bool> gut,out float lang){
  lang=0;var punkte=new List<Vector2>{ort};var vor=new List<int>{-1};var tief=new List<float>{0};var war=new HashSet<Vector2Int>{Vector2Int.zero};var felder=new List<Vector2Int>{Vector2Int.zero};
  for(int i=0;i<punkte.Count&&punkte.Count<700;i++){
   var q=punkte[i];
   if(i>0&&gut(q)){
    var l=new List<Vector2>();for(int j=i;j>=0;j=vor[j])l.Add(punkte[j]);l.Reverse();lang=tief[i];return EngpassGlatt(l,fest);
   }
   for(int r=0;r<4;r++){
    var f=felder[i]+new Vector2Int(r==0?1:r==1?-1:0,r==2?1:r==3?-1:0);if(!war.Add(f))continue;var n=ort+new Vector2(f.x,f.y)*EngpassFeld;dorfRest--;
    if((n-ort).sqrMagnitude>49||!BotPunkt(n))continue;bool eng=false;foreach(var o in fest)if(DorfZuNah(o,q,n)){eng=true;break;}if(eng||KetteImWeg(a.id,q,n)||KarreVorFuss(a.id,q,n))continue;
    punkte.Add(n);vor.Add(i);tief.Add(tief[i]+EngpassFeld);felder.Add(f);
   }
  }
  return null;
 }

 // Die Wegsuche kennt keine Stehenden. Liegt ein Wegpunkt zu nah an einem Schlafenden, ist er unerreichbar, und der Gehende
 // pendelt davor hin und her. Kommt jemand so einige Sekunden nicht voran, geht er außen um die Stehenden herum.
 const float UmgehGeduld=4;internal int UmgehZahl;
 sealed class Fortgang {public Vector2 ende;public float rest,seit;}
 readonly Dictionary<string,Fortgang> dorfFortgang=new Dictionary<string,Fortgang>();
 void DorfUmgehe(DorfPerson a,Vector2 ort,Vector2 ende){
  if(!EngpassRegel||a.index>=a.weg.Count)return;
  var weg=new List<Vector2>{ort};for(int i=a.index;i<a.weg.Count;i++)weg.Add(a.weg[i]);float rest=0;for(int i=1;i<weg.Count;i++)rest+=(weg[i]-weg[i-1]).magnitude;
  if(!dorfFortgang.TryGetValue(a.id,out var f)||(f.ende-ende).sqrMagnitude>.01f||rest<f.rest-.3f||k.zeit<f.seit){dorfFortgang[a.id]=new Fortgang{ende=ende,rest=rest,seit=k.zeit};return;}
  if(k.zeit-f.seit<UmgehGeduld)return;f.seit=k.zeit;f.rest=rest;
  var fest=new List<Vector2>();foreach(var id in dorfIds)if(id!=a.id){var o=DorfOrt(id);var y=DorfPersonVon(id);if(o.HasValue&&(o.Value-ort).sqrMagnitude<64&&(y==null||y.stufe!=1&&y.stufe!=3))fest.Add(o.Value);}
  if((p.ort-ort).sqrMagnitude<64)fest.Add(p.ort);KetteLeute(a.id,q=>{if((q-ort).sqrMagnitude<64)fest.Add(q);});
  // Bis wohin ist der Weg verstellt? Danach darf er wieder aufgenommen werden.
  var stellen=new List<Vector3>();float lauf=0;int zu=-1;for(int i=1;i<weg.Count&&lauf<9;i++){float l=(weg[i]-weg[i-1]).magnitude;for(float u=0;u<l;u+=.2f){var q=Vector2.Lerp(weg[i-1],weg[i],u/l);bool belegt=fest.Exists(o=>(o-q).sqrMagnitude<DorfVorbei*DorfVorbei);if(belegt&&lauf+u<5&&(i>1||u>0))zu=stellen.Count;stellen.Add(new Vector3(q.x,q.y,i));}lauf+=l;if(i==weg.Count-1)stellen.Add(new Vector3(weg[i].x,weg[i].y,i));}
  if(zu<0||zu>=stellen.Count-1)return;
  int weiter=0;var um=EngpassSuche(a,ort,fest,q=>{for(int i=stellen.Count-1;i>zu;i--){var s=new Vector2(stellen[i].x,stellen[i].y);if((s-q).sqrMagnitude<.0625f&&!fest.Exists(o=>(o-s).sqrMagnitude<DorfVorbei*DorfVorbei)&&BotDirekt(q,s)){weiter=(int)stellen[i].z;return true;}}return false;},out _);
  if(um==null){a.versuche++;return;}
  um.AddRange(weg.GetRange(weiter,weg.Count-weiter));a.weg=um;a.index=0;a.stillstand=0;dorfFern.Remove(a.id);UmgehZahl++;f.rest=float.MaxValue;
 }
 List<Vector2> EngpassGlatt(List<Vector2> l,List<Vector2> fest){
  var weg=new List<Vector2>();int i=0;
  while(i<l.Count-1){int j=l.Count-1;for(;j>i+1;j--){if(!BotDirekt(l[i],l[j]))continue;bool gut=true;var strecke=new List<Vector2>{l[i],l[j]};foreach(var o in fest)if(EngpassAbstand(strecke,o)<Mathf.Min(.72f,(o-l[i]).magnitude-.01f)){gut=false;break;}if(gut)break;}weg.Add(l[j]);i=j;}
  return weg;
 }
}
}
