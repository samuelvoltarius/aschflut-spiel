using static UnityEngine.Mathf;
namespace Aschflut {
// Stimmen eigener Figuren: drei je Grundform, dazu eine kleine Verschiebung der Lage. Volk färbt die Lage leicht.
public static class Figurstimme {
 public const int Anzahl=3;
 static readonly string[] frau={"Klar","Warm","Dunkel"},mann={"Ruhig","Lebhaft","Rau"};
 static readonly string[] klangF={"lyra-5","stimme-warm","stimme-warm"},klangM={"stimme-ruhig","stimme-lebhaft","stimme-ruhig"};
 static readonly float[] lageF={1,1,.9f},lageM={1,1,.88f},volk={1,.94f,1.04f};
 public static string[] Namen(bool m)=>m?mann:frau;
 public static string Klang(bool m,int i)=>(m?klangM:klangF)[Clamp(i,0,2)];
 public static string Text(bool m,int i)=>!m&&i==0?"Komm mit. Die Flut steigt.":"Die Glocken rufen. Ich gehe mit.";
 public static float Lage(bool m,Eigenfigur g)=>g==null?1:(m?lageM:lageF)[Clamp(g.stimme,0,2)]*volk[Clamp(g.volk,0,volk.Length-1)]*(1+.12f*Clamp(g.stimmlage,-1,1));
}
}
