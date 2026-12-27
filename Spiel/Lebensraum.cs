using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Werte sind dimensionslose Standortindikatoren (0..1), keine einzelnen
// Pflanzen, Tiere oder unmittelbar erreichbare Ziele.
public struct LebensraumWert {
 public float Licht,Feuchte,Tritt,Deckung,Moos,Kraut,Bluete,Beere,Insekten,Totholz,Wind,Fels,Hoehe,Trockenheit,Mulde;
}
// 52 x 52 Zellen à 8 m. Statische Umgebung wird bei Gebietsladung aufgebaut;
// dynamische Zustände gehören dieser Fahrt und werden separat serialisiert.
public sealed class Lebensraum {
 const int N=52,Anzahl=N*N;const float X=-208,Z=-240,D=8f;
 const int Felder=5;const byte Version=1;
 readonly Gebiet g;readonly int saat;
 readonly float[] grund=new float[Anzahl],fels=new float[Anzahl],hoehe=new float[Anzahl],weg=new float[Anzahl],windlage=new float[Anzahl],mulden=new float[Anzahl];
 readonly float[] kronen=new float[Anzahl],strauch=new float[Anzahl],deckungBusch=new float[Anzahl],farn=new float[Anzahl],blueten=new float[Anzahl],holz=new float[Anzahl];
 readonly float[] nass=new float[Anzahl],druck=new float[Anzahl],wuchs=new float[Anzahl],krautRest=new float[Anzahl],beerenRest=new float[Anzahl];
 float pending;int streifen;
 public int Zellen=>Anzahl;
 public float Nachlauf=>pending;
 public Lebensraum(Gebiet gebiet,int seed){
  g=gebiet??throw new ArgumentNullException(nameof(gebiet));saat=seed;
  if(!g.Bruch)return;
  for(int z=0;z<N;z++)for(int x=0;x<N;x++){
   int i=z*N+x;var p=Punkt(x,z);float h=g.Hoehe(p);
   float dx=(g.Hoehe(p+Vector2.right*2)-g.Hoehe(p-Vector2.right*2))*.25f;
   float dz=(g.Hoehe(p+Vector2.up*2)-g.Hoehe(p-Vector2.up*2))*.25f;
   float neigung=Sqrt(dx*dx+dz*dz);
   float um=(g.Hoehe(p+Vector2.right*5)+g.Hoehe(p-Vector2.right*5)+g.Hoehe(p+Vector2.up*5)+g.Hoehe(p-Vector2.up*5))*.25f;
   float mulde=Clamp01((um-h)*.5f+.18f);mulden[i]=mulde;
   hoehe[i]=Clamp01((h-2)/30f);fels[i]=Clamp01((neigung-.25f)*.9f+hoehe[i]*.16f);
   windlage[i]=Clamp01(.17f+hoehe[i]*.45f+neigung*.18f-mulde*.18f);
   grund[i]=Clamp01(.15f+.48f*mulde+.24f*(1-fels[i])-.23f*hoehe[i]+.16f*Rauschen(x,z));
   float naechste=99;
   if(g.roads!=null)foreach(var w in g.roads)naechste=Min(naechste,-w.Breite(p));
   weg[i]=1-SmoothStep(0,1,InverseLerp(1.0f,2.8f,naechste));
   wuchs[i]=krautRest[i]=beerenRest[i]=1;
  }
 }
 Vector2 Punkt(int x,int z)=>new Vector2(X+(x+.5f)*D,Z+(z+.5f)*D);
 float Hash(int x,int z){unchecked{uint v=(uint)(x*73856093)^(uint)(z*19349663)^(uint)saat;v^=v>>16;v*=0x7feb352du;v^=v>>15;return (v&65535)/65535f;}}
 float Rauschen(int x,int z){int a=x/4,b=z/4;float u=SmoothStep(0,1,(x%4)/4f),v=SmoothStep(0,1,(z%4)/4f);return Lerp(Lerp(Hash(a,b),Hash(a+1,b),u),Lerp(Hash(a,b+1),Hash(a+1,b+1),u),v);}
 int Index(Vector2 p){if(!float.IsFinite(p.x)||!float.IsFinite(p.y))return -1;int x=FloorToInt((p.x-X)/D),z=FloorToInt((p.y-Z)/D);return x<0||x>=N||z<0||z>=N?-1:z*N+x;}
 // Aufruf nur beim Aufbau oder Wiederaufbau des echten Bestands. Die Zustände
 // (Fraß, Störung und Nässe) bleiben beim erneuten Registrieren erhalten.
 public void BeginneBestand(){Array.Clear(kronen,0,Anzahl);Array.Clear(strauch,0,Anzahl);Array.Clear(deckungBusch,0,Anzahl);Array.Clear(farn,0,Anzahl);Array.Clear(blueten,0,Anzahl);Array.Clear(holz,0,Anzahl);}
 public void MeldePflanze(Vector2 p,int art,float skala,float breite,bool beeren){
  if(art!=0&&art!=1&&art!=2&&art!=3&&art!=4&&art!=6&&art!=7)return;
  if(!float.IsFinite(p.x)||!float.IsFinite(p.y)||!float.IsFinite(skala)||!float.IsFinite(breite)||skala<=0)return;
  float radius=art==0||art==1?Clamp(breite*skala+3,4,10):art==7?4:3;
  float suchradius=radius+D*.55f;
  int x0=Max(0,FloorToInt((p.x-suchradius-X)/D)),x1=Min(N-1,FloorToInt((p.x+suchradius-X)/D));
  int z0=Max(0,FloorToInt((p.y-suchradius-Z)/D)),z1=Min(N-1,FloorToInt((p.y+suchradius-Z)/D));
  for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){
   int i=z*N+x;float ab=Vector2.Distance(Punkt(x,z),p);float gewicht=Clamp01(1-ab/(radius+D*.55f));
   if(art==0||art==1)kronen[i]=Clamp01(kronen[i]+gewicht*.32f*Clamp(skala,.2f,1.3f));
   else if(art==2){deckungBusch[i]=Clamp01(deckungBusch[i]+gewicht*.16f*Clamp(skala,.2f,1.3f));if(beeren)strauch[i]=Clamp01(strauch[i]+gewicht*.16f*Clamp(skala,.2f,1.3f));}
   else if(art==3)farn[i]=Clamp01(farn[i]+gewicht*.12f*Clamp(skala,.2f,1.3f));
   else if(art==4)blueten[i]=Clamp01(blueten[i]+gewicht*.08f*Clamp(skala,.2f,1.3f));
   else if(art==7)holz[i]=Clamp01(holz[i]+gewicht*.30f*Clamp(skala,.2f,1.3f));
  }
 }
 public void EndeBestand(){} // Symmetrischer Abschluss für spätere Batch-Implementierungen.
 LebensraumWert Zelle(int i){
  float licht=Clamp01(1-.8f*kronen[i]-.10f*fels[i]);
  float feuchte=Clamp01(.72f*grund[i]+.20f*kronen[i]+.55f*nass[i]-.12f*windlage[i]);
  float tritt=Clamp01(Max(weg[i],druck[i]));
  float deckung=Clamp01(.62f*kronen[i]+.48f*deckungBusch[i]+.22f*farn[i]);
  float kraut=Clamp01((.12f*farn[i]+.25f*deckungBusch[i]+.20f*blueten[i])*(1-.83f*tritt)*wuchs[i]*krautRest[i]);
  float bluete=Clamp01((.05f+.9f*blueten[i])*(.30f+.70f*licht)*(1-.9f*tritt)*wuchs[i]);
  float beere=Clamp01(strauch[i]*(.30f+.70f*licht)*(1-.8f*tritt)*wuchs[i]*beerenRest[i]);
  float moos=Clamp01((.30f*feuchte+.24f*holz[i]+.14f*kronen[i])*(1-.65f*tritt));
  float insekten=Clamp01(.12f*feuchte+.35f*bluete+.24f*beere+.20f*holz[i]+.16f*kraut);
  return new LebensraumWert{Licht=licht,Feuchte=feuchte,Tritt=tritt,Deckung=deckung,Moos=moos,Kraut=kraut,Bluete=bluete,Beere=beere,Insekten=insekten,Totholz=holz[i],Wind=windlage[i],Fels=fels[i],Hoehe=hoehe[i],Trockenheit=1-feuchte,Mulde=mulden[i]};
 }
 // Bilineare Abfrage macht Zellkanten für Verbraucher kontinuierlich.
 void Nachbarn(Vector2 p,out int a,out int b,out int c,out int d,out float u,out float v){
  float x=Clamp((p.x-X)/D-.5f,0,N-1),z=Clamp((p.y-Z)/D-.5f,0,N-1);
  int ix=FloorToInt(x),iz=FloorToInt(z),jx=Min(N-1,ix+1),jz=Min(N-1,iz+1);
  a=iz*N+ix;b=iz*N+jx;c=jz*N+ix;d=jz*N+jx;u=x-ix;v=z-iz;
 }
 static LebensraumWert Mischen(LebensraumWert a,LebensraumWert b,float t){
  return new LebensraumWert{Licht=Lerp(a.Licht,b.Licht,t),Feuchte=Lerp(a.Feuchte,b.Feuchte,t),Tritt=Lerp(a.Tritt,b.Tritt,t),Deckung=Lerp(a.Deckung,b.Deckung,t),Moos=Lerp(a.Moos,b.Moos,t),Kraut=Lerp(a.Kraut,b.Kraut,t),Bluete=Lerp(a.Bluete,b.Bluete,t),Beere=Lerp(a.Beere,b.Beere,t),Insekten=Lerp(a.Insekten,b.Insekten,t),Totholz=Lerp(a.Totholz,b.Totholz,t),Wind=Lerp(a.Wind,b.Wind,t),Fels=Lerp(a.Fels,b.Fels,t),Hoehe=Lerp(a.Hoehe,b.Hoehe,t),Trockenheit=Lerp(a.Trockenheit,b.Trockenheit,t),Mulde=Lerp(a.Mulde,b.Mulde,t)};
 }
 public LebensraumWert Ort(Vector2 p){
  if(!g.Bruch||Index(p)<0)return default;
  Nachbarn(p,out int a,out int b,out int c,out int d,out float u,out float v);
  return Mischen(Mischen(Zelle(a),Zelle(b),u),Mischen(Zelle(c),Zelle(d),u),v);
 }
 // Höchstens vier Sekundenabrechnungen pro Aufruf; Rest bleibt im Nachlauf.
 // Ein Viertel der Karte wird je Sekunde verarbeitet, jede Zelle alle 4 s.
 public void Tick(float dt,float regen,float sonne,float temperatur,float wind){
  if(!g.Bruch||!float.IsFinite(dt)||dt<=0||!float.IsFinite(regen)||!float.IsFinite(sonne)||!float.IsFinite(temperatur)||!float.IsFinite(wind))return;
  pending+=dt;regen=Clamp01(regen);sonne=Clamp01(sonne);wind=Clamp(wind,0,35);
  int schritte=0;while(pending>=1&&schritte++<4){
   pending-=1;int teil=streifen;streifen=(streifen+1)%4;
   for(int i=teil;i<Anzahl;i+=4){
    nass[i]=Clamp01(nass[i]+4*(regen*.065f-(.003f+.008f*sonne+.0005f*Max(0,temperatur)+.0005f*wind)*nass[i]));
    druck[i]=MoveTowards(druck[i],0,4f/180f);wuchs[i]=MoveTowards(wuchs[i],1,4f/360f);
    krautRest[i]=MoveTowards(krautRest[i],1,4f/300f);beerenRest[i]=MoveTowards(beerenRest[i],1,4f/600f);
   }
  }
 }
 public void Befeuchte(Vector2 p,float menge){int i=Index(p);if(i>=0&&float.IsFinite(menge)&&menge>0)nass[i]=Clamp01(nass[i]+menge);}
 public void Stoere(Vector2 p,float radius,float kraft){
  if(!float.IsFinite(p.x)||!float.IsFinite(p.y)||!float.IsFinite(radius)||!float.IsFinite(kraft)||radius<=0||kraft<=0)return;
  radius=Clamp(radius,0,24);kraft=Clamp01(kraft);
  float suchradius=radius+D*.55f;
  int x0=Max(0,FloorToInt((p.x-suchradius-X)/D)),x1=Min(N-1,FloorToInt((p.x+suchradius-X)/D));
  int z0=Max(0,FloorToInt((p.y-suchradius-Z)/D)),z1=Min(N-1,FloorToInt((p.y+suchradius-Z)/D));
  for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){
   int i=z*N+x;float ab=Vector2.Distance(Punkt(x,z),p);float q=kraft*Clamp01(1-ab/(radius+D*.55f));
   druck[i]=Clamp01(druck[i]+q);wuchs[i]=Clamp01(wuchs[i]-.55f*q);
  }
 }
 // Liefert tatsächlich entnommene relative Indikatorwerte zurück; keine
 // automatische Zielwahl und keine echten Inventargegenstände.
 public Vector2 Entnimm(Vector2 p,float kraut,float beere){
  if(!g.Bruch||Index(p)<0||!float.IsFinite(kraut)||!float.IsFinite(beere))return Vector2.zero;
  Nachbarn(p,out int a,out int b,out int c,out int d,out float u,out float v);
  kraut=Max(0,kraut);beere=Max(0,beere);Vector2 ertrag=Vector2.zero;
  ertrag+=EntnimmZelle(a,kraut,beere)*(1-u)*(1-v);
  if(u>0)ertrag+=EntnimmZelle(b,kraut,beere)*u*(1-v);
  if(v>0)ertrag+=EntnimmZelle(c,kraut,beere)*(1-u)*v;
  if(u>0&&v>0)ertrag+=EntnimmZelle(d,kraut,beere)*u*v;
  return ertrag;
 }
 Vector2 EntnimmZelle(int i,float kraut,float beere){
  var v=Zelle(i);float k=Min(kraut,v.Kraut),b=Min(beere,v.Beere);
  if(v.Kraut>0)krautRest[i]=Clamp01(krautRest[i]*(1-k/v.Kraut));
  if(v.Beere>0)beerenRest[i]=Clamp01(beerenRest[i]*(1-b/v.Beere));
  return new Vector2(k,b);
 }
 public string Speichern(){
  var a=new byte[1+Anzahl*Felder];a[0]=Version;
  for(int i=0;i<Anzahl;i++){int j=1+i*Felder;a[j]=Pack(nass[i]);a[j+1]=Pack(druck[i]);a[j+2]=Pack(wuchs[i]);a[j+3]=Pack(krautRest[i]);a[j+4]=Pack(beerenRest[i]);}
  return Convert.ToBase64String(a);
 }
 static byte Pack(float a)=>(byte)RoundToInt(Clamp01(a)*255);
 public bool Laden(string daten){
  if(string.IsNullOrEmpty(daten)||daten.Length>((1+Anzahl*Felder+2)/3)*4)return false;
  byte[] a;try{a=Convert.FromBase64String(daten);}catch(FormatException){return false;}
  if(a.Length!=1+Anzahl*Felder||a[0]!=Version)return false;
  for(int i=0;i<Anzahl;i++){int j=1+i*Felder;nass[i]=a[j]/255f;druck[i]=a[j+1]/255f;wuchs[i]=a[j+2]/255f;krautRest[i]=a[j+3]/255f;beerenRest[i]=a[j+4]/255f;}
  pending=0;streifen=0;return true;
 }
}
public partial class Fahrt {
 Lebensraum biotop;Gebiet biotopGebiet;
 // One owner for fauna, forest and harvest: restore dynamic state before any
 // consumer reads or changes it, including before the first herb interaction.
 public Lebensraum Biotop {get{
   if(biotop==null||biotopGebiet!=g){
     biotopGebiet=g;biotop=new Lebensraum(g,s.weltsaat>0?s.weltsaat:s.seed);
     if(g.Bruch){
       if(s.kraeuter!=null&&!string.IsNullOrEmpty(s.kraeuter.biotop))biotop.Laden(s.kraeuter.biotop);
       kraeuterGeladen=biotop;
     }
   }
   return biotop;
 }}
}
}
