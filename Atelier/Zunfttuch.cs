using UnityEngine;
namespace Aschflut {
// Was man einem Arbeitsgewand ansieht (O12). Rechnet Fahrt.Zunft(), zeichnet Resources/Shader/Zunfttuch.cginc.
public struct Zunftstand {
 public int beruf,rang,flicken; // rang 0 Lehrling, 1 Geselle, 2 Meister, 3 Altmeister
 public float abnutzung,saat;
 public bool Gleich(Zunftstand b)=>beruf==b.beruf&&rang==b.rang&&flicken==b.flicken&&Mathf.Abs(abnutzung-b.abnutzung)<.004f&&saat==b.saat;
}
public static class Zunfttuch {
 // Reihenfolge wie im Shader. 0 = keine Berufskleidung.
 public const int Keiner=0,Feld=1,Baecker=2,Lager=3,Wirt=4,Nachbar=5,Bote=6,Mueller=7,Handel=8,Schmied=9;
 public static readonly string[] Raenge={"Lehrling","Geselle","Meister","Altmeister"};
 // Die laufende Fahrt meldet sich beim Zeichnen. Ohne sie bleibt die Kleidung, wie sie ist.
 public static Fahrt Quelle;
 // Nur für die Bildprobe: Rang, Abnutzung und Flicken vorgeben, der Beruf bleibt.
 internal static Zunftstand? Vorschau;
 public static bool Stand(string id,out Zunftstand z){
  z=default;if(Quelle==null)return false;z=Quelle.Zunft(id);
  if(Vorschau.HasValue&&z.beruf>0){var v=Vorschau.Value;z.rang=v.rang;z.abnutzung=v.abnutzung;z.flicken=v.flicken;}
  return true;
 }
 static readonly int zunft=Shader.PropertyToID("_Zunft"),faden=Shader.PropertyToID("_ZunftFaden"),spur=Shader.PropertyToID("_ZunftSpur"),
  ellbogen=Shader.PropertyToID("_ZunftEllbogen"),knie=Shader.PropertyToID("_ZunftKnie"),hand=Shader.PropertyToID("_ZunftHand");
 static Vector4[] stellen;
 // Garn: je Beruf eine Farbe, beim Meister Seide, beim Altmeister Metallfaden.
 static int Garn(int beruf,int rang){
  if(rang>=3)return beruf==Baecker||beruf==Nachbar||beruf==Lager?0xC9CDCF:0xD8AE58;
  switch(beruf){
   case Feld:return 0xC9B35E;case Baecker:return 0x3F6C86;case Lager:return 0xC98C45;case Wirt:return 0xD9BE7C;
   case Nachbar:return 0xB9A7C4;case Bote:return 0xD8B45A;case Mueller:return 0x7C5F3E;case Handel:return 0xC7743A;
   default:return 0xB98A55;
  }
 }
 // Farbe und Stärke der Arbeitsspuren
 static Vector4 Spur(int beruf){
  Vector4 S(int f,float w){Vector4 c=Daten.Farbe(f).linear;c.w=w;return c;}
  switch(beruf){
   case Feld:return S(0x4E3A28,.72f);case Baecker:case Mueller:return S(0xE9E1D2,.74f);case Lager:return S(0x4A4238,.46f);
   case Wirt:return S(0x4B2417,.42f);case Bote:return S(0x8C7A62,.62f);case Handel:return S(0x85735C,.48f);default:return S(0x6A5D50,.36f);
  }
 }
 static Vector4[] Stellen(){
  if(stellen!=null)return stellen;var m=Mass.Lade(1);
  Vector4 Ort(string g){var p=Daten.V(m.rest,3*m.nr[g]);return new Vector4(Mathf.Abs(p.x),p.y,p.z,0);}
  return stellen=new[]{Ort("lowerarm_r"),Ort("calf_r"),Ort("hand_r")};
 }
 public static void Setze(Material m,Zunftstand z){
  if(!m)return;m.SetVector(zunft,new Vector4(z.beruf,z.rang,z.abnutzung,z.saat));if(z.beruf<=0)return;
  Vector4 g=Daten.Farbe(Garn(z.beruf,z.rang)).linear;g.w=Mathf.Clamp(z.flicken,0,3);m.SetVector(faden,g);m.SetVector(spur,Spur(z.beruf));
  var s=Stellen();m.SetVector(ellbogen,s[0]);m.SetVector(knie,s[1]);m.SetVector(hand,s[2]);
 }
}
}
