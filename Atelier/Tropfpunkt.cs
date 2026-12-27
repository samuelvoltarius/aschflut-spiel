using System;
using UnityEngine;
using UnityEngine.Rendering;
namespace Aschflut {
public sealed partial class Frisur {
 // Eight small local positions are enough to seed the visible runoff.
 // Don't read the full one-million element compute buffer on the CPU.
 GraphicsBuffer spitzen;
 AsyncGPUReadbackRequest lesung;
 readonly Vector3[] enden=new Vector3[8];
 float endeWarte;
 bool unterwegs,vorhanden,entfernt;
 int tropfKernel;
 public int Abfragen{get;private set;}
 public void Sammle(float dt){
   if(dt<=0||entfernt||!Messstufen.An("haarrechnung")||!SystemInfo.supportsAsyncGPUReadback)return;
   endeWarte-=dt;
   if(unterwegs||endeWarte>0)return;
   if(spitzen==null){
      spitzen=new GraphicsBuffer(GraphicsBuffer.Target.Structured,8,16);
      tropfKernel=sim.FindKernel("Tropfpunkt");
      int vorne=n;
      foreach(var l in schnitt.layers)if(l.id==3)vorne-=l.n;
      sim.SetInt("_LoseSchicht",(pruefmaske&8)!=0?vorne:-vorne);
      sim.SetBuffer(tropfKernel,"_Kurven",punkte);
      sim.SetBuffer(tropfKernel,"_Enden",spitzen);
   }
   sim.SetVector("_Versengt",person?.schaden?.Haarstand??Vector4.zero);
   sim.SetBuffer(tropfKernel,"_Ketten",Anzeige);
   sim.Dispatch(tropfKernel,1,1,1);
   endeWarte=.057f;unterwegs=true;
   lesung=AsyncGPUReadback.Request(spitzen,Fertig);
 }
 void Fertig(AsyncGPUReadbackRequest d){
    unterwegs=false;
    if(entfernt)return;
    if(d.hasError)return;
    var a=d.GetData<Vector4>();
    for(int i=0;i<8;i++)if(!(a[i].w>0&&a[i].y>.5f&&a[i].y<2f&&a[i].sqrMagnitude<6))return;
    for(int i=0;i<8;i++)enden[i]=a[i];
    vorhanden=true;Abfragen++;
 }
 internal Vector3 Spitze(int i){
    Vector3 p=vorhanden?enden[i&7]:new Vector3(i%2==0?-.078f:.078f,1.539f,.059f);
    return Rahmen.MultiplyPoint3x4(p);
 }
 void TrenneEnden(){
   entfernt=true;
   if(unterwegs&&!lesung.done)lesung.WaitForCompletion();
   spitzen?.Dispose();spitzen=null;
 }
}
}
