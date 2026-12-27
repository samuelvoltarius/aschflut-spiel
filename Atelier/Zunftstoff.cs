using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Je Werkperson eigene, neu erzeugte Meshe. Keine gemeinsamen Prefabdaten ändern.
internal static class Zunftstoff {
 static int Grund(string beruf) {
  if(beruf.Length>0&&beruf[0]=='#')return Feuerleute.Farbe(beruf,false);
  switch(beruf){
   case "bau":return 0x7f4733;
   case "feld":return 0x4a6138;
   case "handel":return 0x642e45;
   case "mueller":return 0xada084;
   case "schmied":return 0x483833;
   case "tischler":return 0x915e34;
   case "schreiber":return 0x334754;
   case "wirt":return 0x6b4630;
   case "heiler":return 0x8a9478;
   case "stall":return 0x5b5238;
   case "baecker":return 0xa88c68;
   case "koch":return 0x9a9283;
   case "wache":return 0x4b3538;
   case "alchemist":return 0x4a4260;
   case "imker":return 0x8d7440;
   case "gerber":return 0x6a4a30;
   default:return 0x534543;
  }
 }
 static int Einsatz(string beruf){
  if(beruf.Length>0&&beruf[0]=='#')return Feuerleute.Farbe(beruf,true);
  switch(beruf){
   case "bau":return 0x493027;
   case "feld":return 0xb9a686;
   case "handel":return 0x423547;
   case "mueller":return 0x62544a;
   case "schmied":return 0x73432a;
   case "tischler":return 0x42342a;
   case "schreiber":return 0x2d233b;
   case "wirt":return 0x8f7d60;
   case "heiler":return 0x4f5a4c;
   case "stall":return 0x3f3022;
   case "baecker":return 0x6d4a35;
   case "koch":return 0x6b3a30;
   case "wache":return 0x6e2f2b;
   case "alchemist":return 0x7a6440;
   case "imker":return 0x5a4a2c;
   case "gerber":return 0x3b2a20;
   default:return 0x756050;
  }
 }
 public static void Hemd(FalkBild mann,string beruf){
    foreach(var r in mann.Darstellung.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
      var liste=r.sharedMaterials;
      for(int k=0;k<liste.Length;k++){
       var m=liste[k];if(!m||!m.HasProperty("_Farbe")||!m.name.Contains("Wams_"))continue;
       int farbe=m.name.Contains("Krapp")?Einsatz(beruf):m.name.Contains("Innen")?0x493127:Grund(beruf);
       var b=new MaterialPropertyBlock();r.GetPropertyBlock(b,k);
       b.SetColor("_Farbe",Daten.Farbe(farbe).linear);r.SetPropertyBlock(b,k);
      }
    }
 }
 public static void Faerben(Mesh netz,string beruf){
  if(beruf==null||!netz||!netz.isReadable)return;
  bool eigen=beruf.Length>0&&beruf[0]=='#';var grund=(Color)Daten.Farbe(Grund(beruf));var tuch=(Color)Daten.Farbe(Einsatz(beruf));
  var farben=netz.colors32;var uv=new List<Vector4>(farben.Length);netz.GetUVs(0,uv);
  if(farben.Length!=netz.vertexCount||uv.Count!=farben.Length)return;
  for(int j=0;j<farben.Length;j++){
   var f=farben[j];var u=uv[j];int rgb=f.r*65536+f.g*256+f.b;
   Color stoff;
   switch(rgb){
    case 0x24314a:case 0x20485c:case 0x23575d:stoff=grund;break;
    case 0x25445b:case 0x28334d:stoff=tuch;break;
    case 0x171c32:case 0x181d32:stoff=tuch*.52f;break;
    case 0x6097ab:case 0x458488:stoff=Color.Lerp(tuch,grund,.3f)*1.1f;break;
    case 0x997044:case 0xaa8956:case 0xb0935c:stoff=Daten.Farbe(0x76513a);break;
    case 0xcab992:case 0xccaa72:stoff=Daten.Farbe(0x917456);break;
    case 0x397d83:case 0x187883:case 0x63b5b4:stoff=Daten.Farbe(0x5d4939);break;
    // Schnitt „hirsch": Grün wird Grundfarbe, der helle Einsatz die zweite Farbe. Nur für Leute mit eigenen Farben, Berufe bleiben gleich.
    case 0x355943:case 0x367b61:stoff=eigen?grund:f;break;
    case 0x2a4639:case 0x424237:stoff=eigen?grund*.62f:f;break;
    case 0xd4a15b:case 0xb5b771:stoff=eigen?tuch:f;break;
    default:stoff=f;break;
   }
   stoff.a=1;farben[j]=stoff;
   uv[j]=new Vector4(Mathf.Min(u.x,.19f),0,u.z,u.w);
  }
  netz.colors32=farben;netz.SetUVs(0,uv);
 }
}
}
