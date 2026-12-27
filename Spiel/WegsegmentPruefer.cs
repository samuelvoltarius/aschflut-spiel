using System;
namespace Aschflut {
public enum WegPruefstatus { Frei, Gesperrt, Ungeklaert }
[Serializable] public struct WeltPunkt {
 public double x,z;
 public WeltPunkt(double x,double z){this.x=x;this.z=z;}
}
[Serializable] public sealed class WegSegmentBefund {
 public WeltPunkt Start,Ziel;
 public WegPruefstatus Status;
 public double MaxSteigung,MaxWassertiefe,Laenge;
 public string Grund,GewaesserId;
}
// Global units: metres and signed cell coordinates. The model describes terrain
// and provisional water; it does not prove a road, bridge, ground strength or collider.
public sealed class WegsegmentPruefer {
 readonly Weltmodell welt;
 public WegsegmentPruefer(Weltmodell welt){this.welt=welt??throw new ArgumentNullException(nameof(welt));}
 public WegSegmentBefund Pruefe(WeltPunkt start,WeltPunkt ziel,double radius){
   var b=new WegSegmentBefund{Start=start,Ziel=ziel,Status=WegPruefstatus.Ungeklaert};
   if(double.IsNaN(radius)||double.IsInfinity(radius)||radius<=0){b.Status=WegPruefstatus.Gesperrt;b.Grund="Ungültiger Radius";return b;}
   double dx=ziel.x-start.x,dz=ziel.z-start.z,dist=Math.Sqrt(dx*dx+dz*dz);b.Laenge=dist;
   if(double.IsNaN(dist)||double.IsInfinity(dist)||dist>40000){b.Status=WegPruefstatus.Gesperrt;b.Grund="Ungültiges Segment";return b;}
   int n=Math.Max(1,(int)Math.Ceiling(dist/20));double vor=0;
   for(int i=0;i<=n;i++){
     double t=(double)i/n;var ort=welt.Ort(start.x+dx*t,start.z+dz*t);
     if(!ort.Gueltig){b.Status=WegPruefstatus.Gesperrt;b.Grund="Außerhalb der Welt";return b;}
     if(i>0&&dist>0)b.MaxSteigung=Math.Max(b.MaxSteigung,Math.Abs(ort.Hoehe-vor)/(dist/n));vor=ort.Hoehe;
     if(ort.Wasser){b.MaxWassertiefe=Math.Max(b.MaxWassertiefe,ort.Wassertiefe);if(b.GewaesserId==null)b.GewaesserId=ort.GewaesserId;}
   }
   b.Grund=b.GewaesserId!=null?"Gewässerquerung und Tragfähigkeit ungeprüft":
      b.MaxSteigung>.35?"Geländehang und mögliche technische Trasse ungeprüft":"Kollision, Tragfähigkeit und Wasserlage ungeprüft";
   return b;
 }
}
}
