using UnityEngine;
namespace Aschflut {
// Gebaute Stauwerk-Trasse: Profil aus Hang2, mit maximal 0,30 Längssteigung.
// Die beiden Meter breiten Fahrspuren liegen auf gleichem Nivellement; die
// seitliche Geländeangleichung läuft auf 18 m weich aus.
public sealed class Strassenbau {
 static readonly Vector3[] punkte={
  new Vector3(40.000f,3.10000f,82.000f),
  new Vector3(39.000f,3.52426f,83.000f),
  new Vector3(38.000f,3.82426f,83.000f),
  new Vector3(37.000f,4.12426f,83.000f),
  new Vector3(36.000f,4.54853f,84.000f),
  new Vector3(35.000f,4.97279f,85.000f),
  new Vector3(34.000f,5.39706f,86.000f),
  new Vector3(33.000f,5.82132f,87.000f),
  new Vector3(33.000f,6.08484f,88.000f),
  new Vector3(33.000f,6.30846f,89.000f),
  new Vector3(33.000f,6.54985f,90.000f),
  new Vector3(32.000f,6.97411f,91.000f),
  new Vector3(31.000f,7.39838f,92.000f),
  new Vector3(31.000f,7.69838f,93.000f),
  new Vector3(31.000f,7.99838f,94.000f),
  new Vector3(31.000f,8.29160f,95.000f),
  new Vector3(30.000f,8.71587f,96.000f),
  new Vector3(29.000f,9.14013f,97.000f),
  new Vector3(28.000f,9.53712f,98.000f),
  new Vector3(28.000f,9.76032f,99.000f),
  new Vector3(28.000f,9.99304f,100.000f),
  new Vector3(28.000f,10.23571f,101.000f),
  new Vector3(28.000f,10.48841f,102.000f),
  new Vector3(28.000f,10.75086f,103.000f),
  new Vector3(27.000f,10.96413f,104.000f),
  new Vector3(26.000f,11.14929f,105.000f),
  new Vector3(25.000f,11.31298f,106.000f),
  new Vector3(24.000f,11.46319f,107.000f),
  new Vector3(23.000f,11.60854f,108.000f),
  new Vector3(22.000f,11.75765f,109.000f),
  new Vector3(21.000f,11.91840f,110.000f),
  new Vector3(20.000f,12.09723f,111.000f),
  new Vector3(19.000f,12.29858f,112.000f),
  new Vector3(18.000f,12.52442f,113.000f),
  new Vector3(17.000f,12.77404f,114.000f),
  new Vector3(16.000f,13.04407f,115.000f),
  new Vector3(15.000f,13.32881f,116.000f),
  new Vector3(14.000f,13.62083f,117.000f),
  new Vector3(13.000f,13.91177f,118.000f),
  new Vector3(12.000f,14.19338f,119.000f),
  new Vector3(11.000f,14.45845f,120.000f),
  new Vector3(11.000f,14.72312f,121.000f),
  new Vector3(11.000f,14.99023f,122.000f),
  new Vector3(11.000f,15.25555f,123.000f),
  new Vector3(11.000f,15.51513f,124.000f),
  new Vector3(10.000f,15.70652f,125.000f),
  new Vector3(9.000f,15.88034f,126.000f),
  new Vector3(8.000f,16.04372f,127.000f),
  new Vector3(7.000f,16.20495f,128.000f),
  new Vector3(7.000f,16.43820f,129.000f),
  new Vector3(7.000f,16.67190f,130.000f),
  new Vector3(7.000f,16.90613f,131.000f),
  new Vector3(7.000f,17.14128f,132.000f),
  new Vector3(7.000f,17.37801f,133.000f),
  new Vector3(7.000f,17.61717f,134.000f),
  new Vector3(7.000f,17.85974f,135.000f),
  new Vector3(7.000f,18.10676f,136.000f),
  new Vector3(7.000f,18.35923f,137.000f),
  new Vector3(7.000f,18.61809f,138.000f),
  new Vector3(7.000f,18.88419f,139.000f),
  new Vector3(7.000f,19.15818f,140.000f),
  new Vector3(7.000f,19.44054f,141.000f),
  new Vector3(7.000f,19.73157f,142.000f),
  new Vector3(7.000f,20.03132f,143.000f),
  new Vector3(7.000f,20.33132f,144.000f),
  new Vector3(7.000f,20.63132f,145.000f),
  new Vector3(7.000f,20.93132f,146.000f),
  new Vector3(7.000f,21.23132f,147.000f),
  new Vector3(7.000f,21.53132f,148.000f),
  new Vector3(7.000f,21.83132f,149.000f),
  new Vector3(7.000f,22.13132f,150.000f),
  new Vector3(7.000f,22.43132f,151.000f),
  new Vector3(7.000f,22.73132f,152.000f),
  new Vector3(7.000f,23.03132f,153.000f),
  new Vector3(7.000f,23.33132f,154.000f),
  new Vector3(7.000f,23.63132f,155.000f),
  new Vector3(8.000f,24.05559f,156.000f),
  new Vector3(9.000f,24.47985f,157.000f),
  new Vector3(10.000f,24.90411f,158.000f),
  new Vector3(11.000f,25.32838f,159.000f),
  new Vector3(12.000f,25.75264f,160.000f),
  new Vector3(13.000f,26.17691f,161.000f),
  new Vector3(14.000f,26.60117f,162.000f),
  new Vector3(15.000f,27.02543f,163.000f),
  new Vector3(15.000f,27.32543f,164.000f),
  new Vector3(15.000f,27.62543f,165.000f),
  new Vector3(15.000f,27.92543f,166.000f),
  new Vector3(15.000f,28.22543f,167.000f),
  new Vector3(15.000f,28.52543f,168.000f),
  new Vector3(15.000f,28.82543f,169.000f),
  new Vector3(15.000f,29.11629f,170.000f),
  new Vector3(15.000f,29.21554f,171.000f),
  new Vector3(15.000f,29.29267f,172.000f),
  new Vector3(15.000f,29.35028f,173.000f),
  new Vector3(15.000f,29.39061f,174.000f),
  new Vector3(15.000f,29.41540f,175.000f),
  new Vector3(15.000f,29.42581f,176.000f),
  new Vector3(15.000f,29.42581f,177.000f),
  new Vector3(15.000f,29.84000f,250.000f)
 };
 public int Punkte=>punkte.Length;
 public Vector2 Punkt(int i)=>new Vector2(punkte[i].x,punkte[i].z);
 public float Sollhoehe(int i)=>punkte[i].y;
 public bool Nahe(Vector2 p,float radius=18){return p.x>=-11-radius&&p.x<=58+radius&&p.y>=64-radius&&p.y<=250+radius;}
 public float Abstand(Vector2 p,out float ziel){
  ziel=0;if(!Nahe(p,20))return float.PositiveInfinity;float best=float.PositiveInfinity;
  // Der nächste Straßenpunkt gibt eine sichere Obergrenze. Stücke, deren Umriss weiter weg liegt, können nicht das nächste sein.
  // Die übrigen laufen in alter Reihenfolge, das Ergebnis ist also bis aufs letzte Bit gleich.
  float grenze=float.PositiveInfinity;
  if(!ohneUmriss){for(int i=0;i<punkte.Length;i+=UmrissTeil){float dx=p.x-punkte[i].x,dz=p.y-punkte[i].z,q=dx*dx+dz*dz;if(q<grenze)grenze=q;}grenze=grenze*1.001f+.01f;}
  for(int k=0;k<umriss.Length;k++){
   if(UmrissAbstand2(k,p)>grenze)continue;
   for(int i=k*UmrissTeil+1;i<punkte.Length&&i<=(k+1)*UmrissTeil;i++){
    var a=punkte[i-1];var b=punkte[i];var von=new Vector2(a.x,a.z);var d=new Vector2(b.x-a.x,b.z-a.z);
    float t=Mathf.Clamp01(Vector2.Dot(p-von,d)/d.sqrMagnitude);float q=(p-(von+d*t)).sqrMagnitude;
    if(q<best){best=q;ziel=Mathf.Lerp(a.y,b.y,t);}
   }
  }
  return Mathf.Sqrt(best);
 }
 // Außerhalb der Fahrbahn Ziele benachbarter Segmente weich mischen.
 // Bei gekrümmtem Verlauf wechseln ansonsten gleich nahe Segmente sprunghaft
 // und erzeugen im anschließenden Bestand eine unsichtbare Höhenstufe.
 float Seitenziel(Vector2 p,float dist,float nahesZiel){
  if(dist<=2f)return nahesZiel;
  float summe=0,gewicht=0,weit=dist+2.01f; // weiter entfernte Stücke haben Gewicht 0
  weit*=weit;
  for(int k=0;k<umriss.Length;k++){
   if(!ohneUmriss&&UmrissAbstand2(k,p)>weit)continue;
   for(int i=k*UmrissTeil+1;i<punkte.Length&&i<=(k+1)*UmrissTeil;i++){
    var a=punkte[i-1];var b=punkte[i];var von=new Vector2(a.x,a.z);var v=new Vector2(b.x-a.x,b.z-a.z);
    float t=Mathf.Clamp01(Vector2.Dot(p-von,v)/v.sqrMagnitude);
    float abstand=(p-(von+v*t)).magnitude;float q=Mathf.Clamp01(1-(abstand-dist)/2f);q*=q;
    if(q>0){summe+=q*Mathf.Lerp(a.y,b.y,t);gewicht+=q;}
   }
  }
  if(gewicht<=0)return nahesZiel;
  float mischen=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2f,4f,dist));
  return Mathf.Lerp(nahesZiel,summe/gewicht,mischen);
 }
 public float Hoehe(Vector2 p,float alt){
  float d=Abstand(p,out float ziel);if(d>=18)return alt;
  ziel=Seitenziel(p,d,ziel);
  float u=Mathf.Clamp01((d-2.6f)/(18-2.6f));u=u*u*(3-2*u);
  return Mathf.Lerp(ziel,alt,u);
 }
 public float Strassenmaske(Vector2 p){float d=Abstand(p,out _);return 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.1f,3.8f,d));}
 // Gleich Abstand(p)<=2.6-radius. Stücke, deren Umriss weiter als 2,7 m weg liegt, können daran nichts ändern und fallen weg.
 public bool Fahrbahn(Vector2 p,float radius){
  if(!(radius>=0&&radius<=1.05f)||!Nahe(p,20))return false;float best=float.PositiveInfinity;
  for(int k=0;k<umriss.Length;k++){
   var u=umriss[k];if(p.x<u.x||p.x>u.z||p.y<u.y||p.y>u.w)continue;
   for(int i=k*UmrissTeil+1;i<punkte.Length&&i<=(k+1)*UmrissTeil;i++){
    var a=punkte[i-1];var b=punkte[i];var von=new Vector2(a.x,a.z);var d=new Vector2(b.x-a.x,b.z-a.z);
    float t=Mathf.Clamp01(Vector2.Dot(p-von,d)/d.sqrMagnitude);float q=(p-(von+d*t)).sqrMagnitude;if(q<best)best=q;
   }
  }
  return Mathf.Sqrt(best)<=2.6f-radius;
 }
 const int UmrissTeil=8;static readonly Vector4[] umriss=Umrisse();
 internal static bool ohneUmriss; // nur für Messproben: alle Stücke rechnen
 // Quadrat des Abstands zum Umriss der Stückgruppe k; der Umriss ist rundum 2,7 m größer, hier zurückgenommen bis auf 1 cm.
 static float UmrissAbstand2(int k,Vector2 p){var u=umriss[k];float x=Mathf.Max(0,Mathf.Max(u.x+2.69f-p.x,p.x-u.z+2.69f)),z=Mathf.Max(0,Mathf.Max(u.y+2.69f-p.y,p.y-u.w+2.69f));return x*x+z*z;}
 static Vector4[] Umrisse(){
  var l=new Vector4[(punkte.Length-1+UmrissTeil-1)/UmrissTeil];
  for(int k=0;k<l.Length;k++){float x0=1e9f,z0=1e9f,x1=-1e9f,z1=-1e9f;for(int i=k*UmrissTeil;i<punkte.Length&&i<=(k+1)*UmrissTeil;i++){var a=punkte[i];x0=Mathf.Min(x0,a.x);x1=Mathf.Max(x1,a.x);z0=Mathf.Min(z0,a.z);z1=Mathf.Max(z1,a.z);}l[k]=new Vector4(x0-2.7f,z0-2.7f,x1+2.7f,z1+2.7f);}
  return l;
 }
}
}
