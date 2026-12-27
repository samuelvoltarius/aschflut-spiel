using System;
using UnityEngine;
using static Aschflut.Druck;

namespace Aschflut {
public partial class Ablauf {
  [Serializable] sealed class BodenWarnung {
    public int quelle,takt,nr;        // nr: Fläche innerhalb eines Angriffs, bei einfachen Schlägen 0
    public float x,z,radius,dauer,innen; // innen: Wer näher als das an der Mitte steht, bleibt verschont
    public string name;
    [NonSerialized]public float ab;
    [NonSerialized]public Vector3[] punkte,kern;
  }
  readonly BodenWarnung[] netzWarnungen=new BodenWarnung[12];

  void NetzSchlagAnlauf(string json){
    var w=JsonUtility.FromJson<BodenWarnung>(json);
    var l=weltprobeLeitung;
    if(w==null||l==null||!l.Bereit||w.quelle<=0||!NetzKoordinate(w.x)||!NetzKoordinate(w.z)
       ||!(w.dauer>.05f&&w.dauer<4&&w.radius>=.4f&&w.radius<8&&w.innen>=0&&w.innen<w.radius)||w.takt<l.Takt-12||w.takt>l.Takt+20)return;
    Netzraum.Verlege(ref w.x,ref w.z);w.ab=Time.unscaledTime;
    int slot=0;
    for(int k=0;k<netzWarnungen.Length;k++){
       var alt=netzWarnungen[k];
       if(alt==null||alt.quelle==w.quelle&&alt.nr==w.nr){
          if(alt!=null&&alt.takt>=w.takt)return;
          slot=k;break;
       }
       if(netzWarnungen[slot].ab>alt.ab)slot=k;
    }
    netzWarnungen[slot]=w;
  }

  void NetzGefahrZeichnen(){
    netzGefahrDa=false;
    var l=weltprobeLeitung;if(l==null||!l.Bereit||fahrt==null||cam==null)return;
    float dringend=99,bleibt=0;bool drin=false;string name=null;
    for(int i=0;i<netzWarnungen.Length;i++){
      var w=netzWarnungen[i];if(w==null)continue;
      float vergangen=Mathf.Max(Time.unscaledTime-w.ab,.1f*(l.Takt-w.takt));
      var ziel=new Vector2(w.x,w.z);
      float abstand=(ziel-fahrt.p.ort).sqrMagnitude;
      var gegner=NetzZielFigur(w.quelle);
      if(vergangen>=w.dauer||abstand>225||gegner==null||gegner.hp<=0){
        netzWarnungen[i]=null;continue;
      }
      bool gefahr=abstand<=w.radius*w.radius&&abstand>=w.innen*w.innen;
      if(gefahr&&!drin||gefahr==drin&&w.dauer-vergangen<dringend){
         dringend=w.dauer-vergangen;bleibt=dringend/w.dauer;drin=gefahr;name=w.name;
      }
      if(!Frei)continue;
      // Ring bleibt am Zielpunkt stehen. Auch die Strichlänge zeigt die Zeit bis zum Einschlag.
      int farbe=gefahr?0xff753e:0xf9cb74;
      NetzKreis(w.punkte??=NetzKreispunkte(ziel,w.radius),vergangen,w.dauer,farbe);
      if(w.innen>0)NetzKreis(w.kern??=NetzKreispunkte(ziel,w.innen),vergangen,w.dauer,farbe);
    }
    if(dringend==99||!Frei)return;
    // In der Mühle unter der Ortstafel, und wenn ein Ruf zu unterbrechen ist, unter diesem.
    netzGefahrDa=true;bool raum=ImNetzraum;if(raum)u.Lupe(HudLupe);
    float x=u.w*.5f,y=raum?RaumAnsage+(NetzRufRest>0?RaumRufHoehe:0):90;
    string kurz=string.IsNullOrEmpty(name)?"":(name.Length>30?name.Substring(0,30):name)+"  ·  ";
    u.Grund(x-160,y,320,36,Dunkel,.9f);u.Belegt(x-160,y,320,36);
    u.Wort(kurz+(drin?"Ausweichen":"Ausgewichen"),x,y+15,16,drin?0xffaf78:Elfen,1,1,0,1,300);
    u.Grund(x-150,y+31,300*Mathf.Clamp01(bleibt),3,drin?0xff7436:Gold);
    if(raum)u.Lupe(1);
  }

  Vector3[] NetzKreispunkte(Vector2 mitte,float r){
    var p=new Vector3[48];
    for(int j=0;j<p.Length;j++){
       float a=j*(Mathf.PI*2/p.Length);
       p[j]=fahrt.g.Szene(mitte+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*r,.055f);
    }
    return p;
  }

  void NetzKreis(Vector3[] punkte,float vergangen,float dauer,int farbe){
      int segmente=punkte.Length;
      Vector2 alt=default;
      for(int j=0;j<=segmente;j++){
         var n=Kartenort(punkte[j%segmente]);
         if(j>0&&(n-alt).sqrMagnitude<260*260&&alt.x>=0&&alt.y>=0&&alt.x<u.w&&alt.y<u.h&&n.x>=0&&n.y>=0&&n.x<u.w&&n.y<u.h){
            bool voll=j*dauer<=vergangen*segmente;
            u.Strich(alt.x,alt.y,n.x,n.y,0x21100c,.7f,voll?5:3);
            if(voll||j%2==1)u.Strich(alt.x,alt.y,n.x,n.y,farbe,voll?.94f:.67f,voll?3:1.55f);
         }
         alt=n;
      }
  }
}
}