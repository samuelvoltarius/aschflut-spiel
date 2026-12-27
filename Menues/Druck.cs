using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// A resolution independent, ordered list of quads. The same list draws into
// a screen or portrait render target after the HDR pass, never into DXR.
public sealed partial class Druck:IDisposable {
 public const int Gold=0xe6b76c,Elfen=0xffeed3,Text=0xe0d5c7,Grau=0xb7abb0,Linie=0x9d7647,Rot=0xf28c76,Wasser=0x88dfdb,Dunkel=0x110e12;
 public float w,h,s,mx,my;
 public bool klick,rechts,gedrueckt,blockiert,benutzt;
 public Vector2 Maus=>new Vector2(mx,my);
 public int marke=-1;
 public float rad;
 public float textSkala=1f,deckungsZusatz;
 public int kontrastStufe;
 public bool Lesbarruhe;
 string aktiv;
 public struct Feld {
  public Rect a;public bool schrift,linie;public int grad,typ,ausrichtung;
  public float abstand;
  public string wort;
  public Texture bild;public Color c,d,e;
  public Rect quelle;public int modus;public Vector4 extra;public Rect? schnitt;public float mass;
 }
 readonly List<Feld> liste=new List<Feld>(640);
 readonly Dictionary<string,Texture2D> bilder=new Dictionary<string,Texture2D>();
 readonly Font[] fonts=new Font[6];
 readonly Material mat;
 public Druck(){
  string[] family={"inter-400","inter-600","cinzel-500","cinzel-700","eb-garamond-500","barlow-condensed-600"};
  for(int j=0;j<fonts.Length;j++){
    fonts[j]=Resources.Load<Font>("Schrift/"+family[j]);
    if(!fonts[j])throw new Exception("Schrift fehlt · "+family[j]);
  }
  mat=new Material(Daten.Effekt("Schrift"));
 }
 public void Anfang(int width,int height,bool test=false){
   s=Min(width/1440f,height/900f);w=width/s;h=height/s;
   mx=test?-100:Input.mousePosition.x/s;my=test?-100:h-Input.mousePosition.y/s;
   klick=!test&&Input.GetMouseButtonDown(0);rechts=!test&&Input.GetMouseButtonDown(1);gedrueckt=!test&&Input.GetMouseButton(0);
   if(!gedrueckt)aktiv=null;
   rad=test?0:Input.mouseScrollDelta.y;blockiert=benutzt=false;
   liste.Clear();MerkenLeeren();FokusAnfang();schnitt=null;lupe=1;hudFelder.Clear();ruhig=test||Lesbarruhe;
 }
 public void SetzeLesbarkeit(float text,int kontrast,float deckung){
   textSkala=Clamp(text,.5f,2f);kontrastStufe=Clamp(kontrast,0,2);deckungsZusatz=Clamp01(deckung);
  }
  float Deckung(float alpha)=>Clamp01(alpha+deckungsZusatz*(1-alpha));
  Color KontrastFarbe(Color c){
   if(kontrastStufe<=0)return c;
   float ziel=kontrastStufe>=2?.93f:.78f;
   float hell=.2126f*c.r+.7152f*c.g+.0722f*c.b;
   if(hell<ziel){float mix=(ziel-hell)/Max(.001f,1-hell);c=Color.Lerp(c,new Color(1f,.985f,.95f,1f),mix);}
   c.a=Max(c.a,kontrastStufe>=2?1f:.78f);
   return c;
  }
  public bool Bereich(float x,float y,float a,float b)=>(!schnitt.HasValue||schnitt.Value.Contains(new Vector2(mx,my)))&&mx>=x&&mx<x+a&&my>=y&&my<y+b;
 public bool Taste(float x,float y,float a,float b,bool erlaubt=true){
   bool hit=Bereich(x,y,a,b);MerkeTaste(x,y,a,b);MerkeFokus(x,y,a,b,erlaubt);
   if(hit)blockiert=true;
   if(!benutzt&&erlaubt&&hit&&klick){benutzt=true;return true;}return false;
 }
 public void Schutz(float x,float y,float a,float b){if(Bereich(x,y,a,b))blockiert=true;}
 // Farbhilfe: 1 Rot-Grün, 2 Blau-Gelb. Signalfarben werden in Helligkeit und Ton auseinandergezogen, alles andere bleibt.
 public static int farbhilfe;
 static int Hilfsfarbe(int c){
   if(farbhilfe==1)switch(c){case Rot:return 0xff9d2e;case 0xf08a72:return 0xff9d2e;case Wasser:case 0x8befb2:case 0x9beacf:return 0x7fc3ff;case Stil.Gut:return 0x7fc3ff;}
   if(farbhilfe==2)switch(c){case Rot:return 0xff6f8f;case Wasser:case 0x8befb2:case 0x9beacf:return 0x6ff0c0;case Stil.Gut:return 0x6ff0c0;}
   return c;
 }
 public static Color Ton(int rgb,float alpha=1){Color col=Daten.Farbe(farbhilfe==0?rgb:Hilfsfarbe(rgb));col.a=Clamp01(alpha);return col;}
 public void Grund(float x,float y,float a,float b,int rgb,float alpha=1){
   if(a<=0||b<=0||alpha<=0)return;
   Color c=Ton(rgb,Deckung(alpha));
   liste.Add(new Feld{schnitt=schnitt,mass=s,a=new Rect(x,y,Max(1/s,a),Max(1/s,b)),c=c,d=c,e=c});
 }
 public void Verlauf(float x,float y,float a,float b,int rgb,float alpha,float ende,bool hoch=false){
   var c=Ton(rgb,Deckung(alpha));var d=Ton(rgb,Deckung(ende));
   liste.Add(new Feld{schnitt=schnitt,mass=s,a=new Rect(x,y,a,b),c=c,d=hoch?c:d,e=hoch?d:c});
 }
 public void Rahmen(float x,float y,float a,float b,int rgb=Linie,float alpha=1,float dicke=1){
   float t=Max(1/s,dicke);Grund(x,y,a,t,rgb,alpha);Grund(x,y+b-t,a,t,rgb,alpha);
   Grund(x,y+t,t,b-2*t,rgb,alpha);Grund(x+a-t,y+t,t,b-2*t,rgb,alpha);
 }
 public void Strich(float x,float y,float x2,float y2,int farbe,float alpha=1,float dicke=1){
   var c=Ton(farbe,alpha);
   liste.Add(new Feld{schnitt=schnitt,mass=s,a=new Rect(x,y,x2,y2),c=c,d=c,e=c,linie=true,abstand=Max(.78f/s,dicke)});
 }
 public void Raute(float x,float y,float a,int farbe=Gold,float alpha=1,bool voll=false){
   if(voll){Strich(x-a*.5f,y-a*.5f,x+a*.5f,y+a*.5f,farbe,alpha,a*1.4142f);return;}
   for(int i=0;i<4;i++){float k=i*PI/2;Strich(x+Cos(k)*a,y+Sin(k)*a,x-Sin(k)*a,y+Cos(k)*a,farbe,alpha);}
 }
 public void Kreis(float x,float y,float r,int farbe,float alpha=1,int n=42,float anteil=1,float dicke=1){
   for(int i=0;i<n;i++){
     float u=2*PI*i/n*anteil;float v=u+2*PI/n*anteil;
     Strich(x+r*Sin(u),y-r*Cos(u),x+r*Sin(v),y-r*Cos(v),farbe,alpha,dicke);
   }
 }
 public void Scheibe(float x,float y,float r,int farbe,float alpha=1){
   var c=Ton(farbe,alpha);Bildfeld(Stil.Karte("Scheibe"),x-r*1.016f,y-r*1.016f,r*2.032f,r*2.032f,new Rect(0,0,1,1),c,c);
 }
 public void Stern(float x,float y,float r,int farbe=Gold){
   Kreis(x,y,r*.664f,farbe,.97f,32);Kreis(x,y,r*.739f,farbe,.55f,36);
   Raute(x,y,r*.425f,farbe);
   for(int j=0;j<4;j++){
    float a=PI*.5f*j;
    Vector2 z=new Vector2(Cos(a),Sin(a)),v=new Vector2(z.y,-z.x);
    foreach(int side in new[]{-1,1}){
     Vector2 p=z*r,q=(z*.44f+v*(.18f*side))*r,b=(z*.651f+v*(.48f*side))*r;
     Strich(x+p.x,y+p.y,x+q.x,y+q.y,farbe);
     Strich(x+q.x,y+q.y,x+b.x,y+b.y,farbe,.89f);
    }
    Raute(x+z.x*r,y+z.y*r,r*.041f,farbe,1,true);
   }
   Raute(x,y,r*.136f,farbe,1,true);
 }
 public Texture2D Bild(string key){
   if(!bilder.TryGetValue(key,out var tex)){tex=Resources.Load<Texture2D>("Art/"+key);bilder.Add(key,tex);}
   return tex;
 }
 public void Phiole(float x,float y,float r,float fuellung,float t,int rgb){
   var c=Ton(rgb);
   liste.Add(new Feld{schnitt=schnitt,mass=s,a=new Rect(x-r,y-r,2*r,2*r),modus=2,extra=new Vector4(Clamp01(fuellung),t,0,0),c=c,d=c,e=c,quelle=new Rect(0,0,1,1)});
 }
 public void Miniatur(int hero,float x,float y,float r){
   var tex=Bild("heroines");float w=.242f,h=w*tex.width/tex.height;
   var c=Color.white;
   liste.Add(new Feld{schnitt=schnitt,mass=s,a=new Rect(x-r,y-r,2*r,2*r),modus=3,extra=new Vector4((hero+.5f)/3-w*.5f,1-.0193f*(1-h)-h,w,h),c=c,d=c,e=c,bild=tex,quelle=new Rect(0,0,1,1)});
 }
 public void Ausschnitt(Texture tex,float x,float y,float a,float b,Rect quelle,float alpha=1,int rgb=0xffffff){
   if(tex==null)return;
   Color c=Ton(rgb,alpha);
   liste.Add(new Feld{schnitt=schnitt,mass=s,a=new Rect(x,y,a,b),c=c,d=c,e=c,bild=tex,quelle=quelle});
 }
 public void Motiv(string key,float x,float y,float a,float b,float ux=.5f,float uy=.5f,float alpha=1,int rgb=0xffffff){
   var tex=Bild(key);if(!tex)return;
   float rx=a/tex.width,ry=b/tex.height,scale=Max(rx,ry);
   rx/=scale;ry/=scale;
   Ausschnitt(tex,x,y,a,b,new Rect((1-rx)*ux,(1-ry)*uy,rx,ry),alpha,rgb);
 }
 public void Atlas(string key,int id,int nx,int ny,float x,float y,float a,float b,float beschnitt=.012f,float alpha=1){
   float zx=1f/nx,zy=1f/ny;
   var quelle=new Rect((id%nx+beschnitt)*zx,(id/nx+beschnitt)*zy,(1-2*beschnitt)*zx,(1-2*beschnitt)*zy);
   Ausschnitt(Bild(key),x,y,a,b,quelle,alpha);
 }
 int Grad(float size)=>Max(9,RoundToInt(size*s*textSkala));
 public float Breite(string t,float size=16,int typ=0,float space=0){
   if(string.IsNullOrEmpty(t))return 0;
   var f=fonts[typ];int grad=Grad(size);
   f.RequestCharactersInTexture(t,grad);
   return Laenge(f,t,grad,space*s)/s;
 }
 public void Wort(string str,float x,float y,float size=16,int col=Text,int typ=0,int align=0,float space=0,float alpha=1,float limit=0){
   if(string.IsNullOrEmpty(str)||alpha<.004f)return;
   var font=fonts[typ];
   int grade=Grad(size);
   font.RequestCharactersInTexture(str,grade);
   float span=Laenge(font,str,grade,space*s);
   const float rand=3;
   float fenster=w>0?Max(1,w*s-2*rand):float.MaxValue;
   float maxSpan=limit>0?Min(limit*s,fenster):fenster;
   // Erst den optionalen Zeichenabstand reduzieren. Nur einzeilige
   // Festfelder erhalten bei echter Überlänge einen kleineren Schriftgrad.
   if(span>maxSpan&&space>0&&str.Length>1){
    space=Max(0,space-(span-maxSpan)/((str.Length-1)*s));
    span=Laenge(font,str,grade,space*s);
   }
   if(span>maxSpan+.001f&&grade>9){
    int unten=9,oben=grade-1;
    while(unten<oben){
     int mitte=(unten+oben+1)/2;
     font.RequestCharactersInTexture(str,mitte);
     if(Laenge(font,str,mitte,space*s)<=maxSpan)unten=mitte;else oben=mitte-1;
    }
    grade=unten;font.RequestCharactersInTexture(str,grade);span=Laenge(font,str,grade,space*s);
   }
   if(w>0){
    // Groesse zieht den Ausrichtungsversatz genau einmal vom Anker ab.
    // Zur Randkontrolle nur das linke Ende prüfen, danach den Anker sichern.
    float versatz=.5f*align*span,links=x*s-versatz;
    float px=span<=fenster?Clamp(links,rand,w*s-rand-span):(w*s-span)*.5f;
    x+=(px-links)/s;
   }
   liste.Add(new Feld{schnitt=schnitt,mass=s,wort=str,schrift=true,a=new Rect(x,y,0,0),grad=grade,typ=typ,ausrichtung=align,abstand=space*s,c=KontrastFarbe(Ton(col,alpha))});
 }
 public void Rubrik(string t,float x,float y,int col=Gold,int align=0,float space=2.3f)=>Wort(t.ToUpperInvariant(),x,y,12,col,1,align,space);
 // Absatz und Zeilenzähler messen mit derselben Schrift, demselben
 // ganzzahligen Pixelgrad und demselben Umbruch. Ein einzelnes langes
 // Wort darf auch in einem schmalen Absatz den gewählten Grad behalten.
 IEnumerable<string> Umbruch(string t,float width,int size,int typ){
   int g=Grad(size);float platz=Max(1,width*s);
   var f=fonts[typ];f.RequestCharactersInTexture(t,g);
   foreach(string satz in t.Replace("\r","").Split('\n')){
    string zeile="";
    foreach(string wort in satz.Split(' ')){
     string probe=zeile==""?wort:zeile+" "+wort;
     if(Laenge(f,probe,g,0)<=platz){zeile=probe;continue;}
     if(zeile.Length>0)yield return zeile;
     zeile=wort;
     if(Laenge(f,wort,g,0)<=platz)continue;
     var teile=System.Globalization.StringInfo.GetTextElementEnumerator(wort);
     zeile="";
     while(teile.MoveNext()){
      string teil=teile.GetTextElement();
      if(zeile.Length>0&&Laenge(f,zeile+teil,g,0)>platz){yield return zeile;zeile="";}
      zeile+=teil;
     }
    }
    yield return zeile;
   }
 }
 public int Zeilen(string t,float width,int size=16,int typ=0){
   int n=0;foreach(var zeile in Umbruch(t,width,size,typ))n++;return n;
 }
 public float Absatz(string t,float x,float y,float width,int size=16,int col=Text,int typ=0,float line=1.48f){
   float schritt=size*textSkala*line;
   foreach(string zeile in Umbruch(t,width,size,typ)){
    Wort(zeile,x,y,size,col,typ,0,0,1,width);y+=schritt;
   }
   return y;
 }
 static float Laenge(Font f,string text,int size,float add){
   int px=0;
   foreach(char ch in text)if(f.GetCharacterInfo(ch,out var g,size))px+=g.advance;
   return px+(text.Length-1)*add;
 }
 void Zeichen(float x,float y,Vector2 uv,Color c){GL.Color(c);GL.TexCoord2(uv.x,uv.y);GL.Vertex3(x,y,0);}
 // Achsenparalleles Feld mit Bild; außerhalb des Rollbereichs abgeschnitten
 void Viereck(float x,float y,float b,float u,Vector2 lo,Vector2 ro,Vector2 ru,Vector2 lu,Color c,Color d,Color e,Color e2,Rect? feld){
   if(feld.HasValue){
     var f=feld.Value;float x0=Max(x,f.xMin*zm),x1=Min(b,f.xMax*zm),y0=Max(y,f.yMin*zm),y1=Min(u,f.yMax*zm);
     if(x1<=x0||y1<=y0)return;
     if(x0>x||x1<b||y0>y||y1<u){
       float p=(x0-x)/(b-x),q=(x1-x)/(b-x),v=(y0-y)/(u-y),w2=(y1-y)/(u-y);
       Vector2 P(float i,float j)=>Vector2.Lerp(Vector2.Lerp(lo,ro,i),Vector2.Lerp(lu,ru,i),j);
       Color F(float i,float j)=>Color.Lerp(Color.Lerp(c,d,i),Color.Lerp(e2,e,i),j);
       var a1=P(p,v);var a2=P(q,v);var a3=P(q,w2);var a4=P(p,w2);var c1=F(p,v);var c2=F(q,v);var c3=F(q,w2);var c4=F(p,w2);
       x=x0;b=x1;y=y0;u=y1;lo=a1;ro=a2;ru=a3;lu=a4;c=c1;d=c2;e=c3;e2=c4;
     }
   }
   Zeichen(x,y,lo,c);Zeichen(b,y,ro,d);Zeichen(b,u,ru,e);Zeichen(x,u,lu,e2);
 }
 float zm=1; // Maßstab des gerade gezeichneten Feldes
 void Groesse(Feld k){
   var f=fonts[k.typ];
   int size=k.grad;
   float x=k.a.x*zm-.5f*k.ausrichtung*Laenge(f,k.wort,size,k.abstand);
   float y=Round(k.a.y*zm+size*(k.typ==4?.292f:k.typ==5?.347f:.354f));
   foreach(char ch in k.wort){
    if(!f.GetCharacterInfo(ch,out var g,size))continue;
    int a=RoundToInt(x)+g.minX,b=RoundToInt(x)+g.maxX;
    if(g.glyphWidth>0&&g.glyphHeight>0){
     Viereck(a,y-g.maxY,b,y-g.minY,g.uvTopLeft,g.uvTopRight,g.uvBottomRight,g.uvBottomLeft,k.c,k.c,k.c,k.c,k.schnitt);
    }
    x+=g.advance+k.abstand;
   }
 }
 public void Zeichne(RenderTexture ziel,int breite,int hoehe){
   if(liste.Count==0)return;
   foreach(var p in liste)if(p.schrift)fonts[p.typ].RequestCharactersInTexture(p.wort,p.grad);
   var prev=RenderTexture.active;bool was=GL.sRGBWrite;
   Graphics.SetRenderTarget(ziel);
   GL.sRGBWrite=ziel?ziel.sRGB:QualitySettings.activeColorSpace==ColorSpace.Linear;
   GL.PushMatrix();GL.LoadPixelMatrix(0,breite,hoehe,0);
   Texture last=null;int modus=-1;bool offen=false;
   foreach(var k in liste){
    Texture tex=k.schrift?fonts[k.typ].material.mainTexture:k.bild?k.bild:Texture2D.whiteTexture;
    int wasIst=k.schrift?1:k.modus;
    if(!offen||tex!=last||modus!=wasIst||modus>=2){
      if(offen)GL.End();
      last=tex;modus=wasIst;if(modus>=2)mat.SetVector("_Extra",k.extra);
      mat.SetTexture("_MainTex",tex);mat.SetFloat("_Font",modus);mat.SetPass(0);
      GL.Begin(GL.QUADS);offen=true;
    }
    zm=k.mass;if(k.schrift){Groesse(k);continue;}
    Rect a=k.a;
    if(k.linie){
      var v=new Vector2(a.x,a.y)*zm;var b=new Vector2(a.width,a.height)*zm;
      if(k.schnitt.HasValue&&!Kuerze(ref v,ref b,k.schnitt.Value))continue;
      Vector2 d=(b-v).normalized;Vector2 n=new Vector2(d.y,-d.x)*(.5f*k.abstand*zm);
      GL.Color(k.c);GL.TexCoord2(0,0);
      GL.Vertex(v+n);GL.Vertex(b+n);GL.Vertex(b-n);GL.Vertex(v-n);
    }else{
      // Banker's rounding collapses every other 1px rule at a half-pixel origin.
      float x=Floor(a.x*zm+.5f),y=Floor(a.y*zm+.5f);
      float b=Floor(a.xMax*zm+.5f),u=Floor(a.yMax*zm+.5f);
      if(a.width>0)b=Max(b,x+1);
      if(a.height>0)u=Max(u,y+1);
      Rect q=k.quelle;
      Viereck(x,y,b,u,new Vector2(q.x,1-q.y),new Vector2(q.xMax,1-q.y),new Vector2(q.xMax,1-q.yMax),new Vector2(q.x,1-q.yMax),k.c,k.d,k.e.Equals(k.c)?k.d:k.e,k.e,k.schnitt);
    }
   }
   if(offen)GL.End();GL.PopMatrix();GL.sRGBWrite=was;RenderTexture.active=prev;
 }
 bool Kuerze(ref Vector2 a,ref Vector2 b,Rect f){
   Vector2 d=b-a;float t0=0,t1=1;
   bool Kante(float p,float q){if(Abs(p)<1e-6f)return q>=0;float r=q/p;if(p<0){if(r>t1)return false;t0=Max(t0,r);}else{if(r<t0)return false;t1=Min(t1,r);}return true;}
   if(!Kante(-d.x,a.x-f.xMin*zm)||!Kante(d.x,f.xMax*zm-a.x)||!Kante(-d.y,a.y-f.yMin*zm)||!Kante(d.y,f.yMax*zm-a.y))return false;
   var o=a;a=o+d*t0;b=o+d*t1;return true;
 }
 public void Dispose(){Daten.Entferne(mat);}
}
}
