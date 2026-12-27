using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
namespace Aschflut {
// Thirty-two shoots per tile. The only upload each frame is a compact
// index list, never the bent geometry. A seed is a fixed root index.
sealed class Wiese:IDisposable {
 const float Weite=84f,NahGrenze=14f,Mittel=30f,Band0=1.7f,Band1=3.6f,Band2=14f;
 readonly GraphicsBuffer wurzeln,mitten;
 readonly GraphicsBuffer[] auswahl=new GraphicsBuffer[3];
 readonly Material[] stoff=new Material[3];
 readonly Waldrand waldrand;
 readonly int[][] raster=new int[3][];
 readonly Bounds[] kacheln;
 readonly int[] n=new int[3];
 readonly int[] blattzahl={11,7,4};
 readonly int[] ecken={15,9,3};
 float letzteFov=-1f;
 // Quellhöhe ausgeblendeter Horste (Index -> Höhe); der Shader überspringt Höhe 0.
 readonly float[] roh;
 readonly System.Collections.Generic.Dictionary<int,float> versteckt=new System.Collections.Generic.Dictionary<int,float>();
 bool geaendert;
 public int Versteckt=>versteckt.Count;
 // Nur Gruppen im Kartenrechteck (x, z); jeder Horst wird einzeln gegen die Fläche geprüft und lässt sich wiederherstellen.
 public void Neubewerten(Func<Vector2,bool> sperre,Vector2 min,Vector2 max){
    for(int i=0;i<kacheln.Length;i++){
       var c=kacheln[i];
       if(c.max.x<min.x||c.min.x>max.x||-c.min.z<min.y||-c.max.z>max.y)continue;
       for(int j=0;j<32;j++){
          int key=i*32+j,o=key*8;bool weg=versteckt.TryGetValue(key,out float quelle);
          float hoehe=weg?quelle:roh[o+3];if(hoehe<=0)continue;
          bool soll=sperre(new Vector2(roh[o],-roh[o+2]));
          if(soll==weg)continue;
          if(soll){versteckt[key]=hoehe;roh[o+3]=0;}else{versteckt.Remove(key);roh[o+3]=quelle;}
          geaendert=true;
       }
    }
 }
 public int Gruppen=>kacheln.Length;
 public int Pflanzen{get;}
 public int Sichtbar=>n[0]+n[1]+n[2];
 public int Nah=>n[0];
 public Wiese(){
   using var r=new BinaryReader(new GZipStream(File.OpenRead(Daten.Pfad("Wiese2.gz")),CompressionMode.Decompress));
   if(r.ReadInt32()!=0x314d4c48)throw new InvalidDataException("Wiesendaten");
   int count=r.ReadInt32();Pflanzen=r.ReadInt32();
   if(count<1||count>32768||Pflanzen<1||Pflanzen>count*32)throw new InvalidDataException("Wiesenbelegung");
   kacheln=new Bounds[count];
   var rohdaten=roh=new float[count*32*8];
   var bytes=r.ReadBytes(rohdaten.Length*4);
   if(bytes.Length!=rohdaten.Length*4)throw new InvalidDataException("Wiesendaten unvollständig");
   Buffer.BlockCopy(bytes,0,rohdaten,0,bytes.Length);
   int echte=0;
   for(int i=0;i<count;i++){
      ref var bb=ref kacheln[i];int begin=i*32*8;
      bb=new Bounds(new Vector3(rohdaten[begin],rohdaten[begin+1],rohdaten[begin+2]),Vector3.zero);
      float hoch=0;
      for(int j=begin;j<begin+32*8;j+=8){
         if(rohdaten[j+3]<=0)break;
         echte++;hoch=Max(hoch,rohdaten[j+3]);
         bb.Encapsulate(new Vector3(rohdaten[j],rohdaten[j+1],rohdaten[j+2]));
      }
      float extra=.42f+hoch*1.35f;
      bb.Expand(new Vector3(extra*2,extra*2,extra*2));
   }
   if(echte!=Pflanzen)throw new InvalidDataException("Wiesenzahl");
   var shader=Daten.Effekt("Wiese");
   wurzeln=new GraphicsBuffer(GraphicsBuffer.Target.Structured,count*32,32);
   wurzeln.SetData(rohdaten);
   var mitte=new Vector4[count];
   for(int i=0;i<count;i++){var c=kacheln[i].center;mitte[i]=new Vector4(c.x,c.y,c.z,0);}
   mitten=new GraphicsBuffer(GraphicsBuffer.Target.Structured,count,16);
   mitten.SetData(mitte);
   for(int i=0;i<3;i++){
      raster[i]=new int[count];
      auswahl[i]=new GraphicsBuffer(GraphicsBuffer.Target.Structured,count,sizeof(int));
      Material m=stoff[i]=new Material(shader){name="Wiesengrund "+i};
      m.SetBuffer("_Horste",wurzeln);m.SetBuffer("_Felder",auswahl[i]);m.SetBuffer("_Mitten",mitten);
      m.SetInt("_Zahl",blattzahl[i]);m.SetInt("_Ecken",ecken[i]);m.SetInt("_Stufe",i);
      m.SetFloat("_WieseNah",NahGrenze);m.SetFloat("_WieseMittel",Mittel);m.SetFloat("_WieseEnde",Weite);
      m.SetFloat("_WieseBand0",Band0);m.SetFloat("_WieseBand1",Band1);m.SetFloat("_WieseBand2",Band2);
      m.SetVector("_WieseSchrumpf",new Vector4(58f,84f,0f,0f));
   }
   waldrand=new Waldrand(shader,rohdaten,count);
   Ablauf.Log($"Wiese · {Pflanzen} Horste in {count} Gruppen");
 }
 internal static bool Ausgeblendet; // nur für Messungen am Bild: Gras ist kein Hindernis
 public int Sicht(Camera cam,Plane[] ebenen,float fov){
    n[0]=n[1]=n[2]=0;if(Ausgeblendet)return waldrand.Sicht(cam,ebenen,cam.transform.position);
    if(geaendert){wurzeln.SetData(roh);geaendert=false;}
    var auge=cam.transform.position;
    if(fov!=letzteFov){
       letzteFov=fov;
       for(int i=0;i<3;i++)stoff[i].SetFloat("_WieseFov",fov);
    }
    int aufrufe=0;float rand=.02f;
    for(int j=0;j<kacheln.Length;j++){
       ref var box=ref kacheln[j];
       float d=Sqrt((box.center-auge).sqrMagnitude)*fov;
       if(d>Weite+rand||!GeometryUtility.TestPlanesAABB(ebenen,box))continue;
       if(d<=NahGrenze+Band0+rand)raster[0][n[0]++]=j;
       if(d>=NahGrenze-Band0-rand&&d<=Mittel+Band1+rand)raster[1][n[1]++]=j;
       if(d>=Mittel-Band1-rand&&d<=Weite+rand)raster[2][n[2]++]=j;
    }
    for(int i=0;i<3;i++)if(n[i]>0&&Messstufen.An("wiese")){
       auswahl[i].SetData(raster[i],0,0,n[i]);
       var rp=new RenderParams(stoff[i]){camera=cam,layer=27,
          worldBounds=new Bounds(auge,Vector3.one*2f*(Weite/.69f+8f)),
          shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true,
          lightProbeUsage=LightProbeUsage.Off,reflectionProbeUsage=ReflectionProbeUsage.Off};
       Graphics.RenderPrimitives(rp,MeshTopology.Triangles,32*blattzahl[i]*ecken[i],n[i]);aufrufe++;
    }
    aufrufe+=waldrand.Sicht(cam,ebenen,auge);
    return aufrufe;
 }
 public void Dispose(){
    waldrand.Dispose();
    wurzeln.Dispose();mitten.Dispose();
    for(int i=0;i<3;i++){auswahl[i].Dispose();Daten.Entferne(stoff[i]);}
 }
}
}
