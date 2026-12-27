using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Bild der Versunkenen Mühle: Wasserstände, Räder und Decken folgen dem Zustand aus Muehle.cs. Im Glockenbruch steht hier das Portal.
public partial class Ablauf {
 readonly Dictionary<string,Transform> muehlenteil=new Dictionary<string,Transform>();readonly List<Transform> muehlendecke=new List<Transform>();
 Gestalt muehlenbau,muehltor;Raum muehltorDaten;float muehlrad,wehrdreh,hebeldreh;
 void MuehlenBild(float dt){
  var f=fahrt;
  if(f.g.Bruch&&muehltor==null&&f.g.zones.Length>26){
   var o=f.MuehlenEingang(out var blick);muehltorDaten=new Raum("Muehltor");muehltor=muehltorDaten.Setze(bau.ort);
   float boden=Min(f.g.Hoehe(o),f.g.Hoehe(o+blick*1.2f));muehltor.ort.SetPositionAndRotation(new Vector3(o.x,boden+.02f,-o.y),Quaternion.LookRotation(new Vector3(blick.x,0,-blick.y)));
   foreach(var r in muehltor.netze)r.gameObject.layer=27;
   Muehlenwelt.Freigeben();
  }
  if(!f.g.Muehle)return;
  if(muehlenbau!=bau){
   muehlenbau=bau;muehlenteil.Clear();muehlendecke.Clear();muehlrad=0;
   muehlenraum.Clear();foreach(var t in bau.knoten){int nr=t.name.IndexOf('#');if(nr>0)muehlenraum.Add((t.GetComponentsInChildren<Renderer>(true),t.name[nr+1]-'0'));if(t.name.StartsWith("Decke"))muehlendecke.Add(t);else muehlenteil[t.name]=t;}
   Muehlengeraet.Baue(bau,f.g,muehlenraum);Kellerwasser.Anlegen(muehlenteil);Muehlenausgang.Anlegen(muehlenteil,f.g,muehlenraum);
  }
  // Unter der Decke gibt es kein Außenlicht; ohne Decke (Übersicht) bleibt es als Raumlicht.
  licht.sonne.intensity=Schulter?0:.982f;
  var z=f.k.muehle;foreach(var t in muehlendecke)if(t.gameObject.activeSelf!=Schulter)t.gameObject.SetActive(Schulter);
  Muehlenraeume();
  void Pegel(string name,Vector2 ort,float hoch,bool da){var t=muehlenteil[name];t.gameObject.SetActive(da);t.position=new Vector3(0,f.g.GrundHoehe(ort)+hoch+.012f*Sin(f.k.Bild*1.3f),0);}
  Pegel("Wasser Stollen",new Vector2(0,20),.12f,f.g.hochwasser);muehlenteil["Hochwassersperre"].gameObject.SetActive(f.g.hochwasser);
  Pegel("Wasser Radkammer",new Vector2(0,-20),.2f*(1-z.wehr)-.02f,!z.offen);
  Pegel("Wasser Saal",new Vector2(0,-53),z.wasser*.46f-.03f,z.wasser>.01f);
  foreach(var t in muehlenteil)if(t.Key.StartsWith("Wasser "))Kellerwasser.Pegel(t.Key,t.Value.position.y);
  Muehlenausgang.Tick(f.k.zeit);
  if(z.offen)muehlrad+=dt*38;else if(z.keil||f.RadGehalten(0))muehlrad+=dt*7;
  muehlenteil["Mühlrad"].localRotation=Quaternion.Euler(muehlrad,0,0);
  if(z.wehr<1&&(z.keil||f.RadGehalten(0)))wehrdreh+=dt*40;if(f.RadGehalten(1))hebeldreh+=dt*70;
  muehlenteil["Wehrrad"].localRotation=Quaternion.Euler(0,wehrdreh,0);muehlenteil["Stauhebel"].localRotation=Quaternion.Euler(0,hebeldreh,0);
 }
 void MuehlenBildEnde(){Kellerwasser.Weg();Muehlenausgang.Weg();muehltor?.Dispose();muehltor=null;muehltorDaten?.Dispose();muehltorDaten=null;muehlenbau=null;muehlenteil.Clear();muehlendecke.Clear();muehlenraum.Clear();}
}
}
