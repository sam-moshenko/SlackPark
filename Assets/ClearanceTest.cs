using UnityEngine;
using static UnityEngine.Mathf;
public partial class Park {
 void CheckClearance(){
  int errors=0;
  foreach(int idx in new[]{0,5,10}){
   foreach(int count in new[]{1,4}){
    float min=999;
    foreach(int period in new[]{70,100,140,180}){
     var l=Configuration(idx);
     float at(int i)=>l.length*.5f+(i-(count-1)*.5f)*(idx==0?.95f:1.6f);
     l.Mount(at(0),.23f);
     var group=new Webbing[count];
     for(int i=1;i<count;i++)group[i]=l.AddGuest(at(i));
     for(int t=0;t<1800;t++){
      float extension=t<150?.84f:(t%period<period/2?.20f:1.04f);
      for(int i=1;i<count;i++)group[i].Request(at(i),extension,0,0,0,0,1/120f);
      l.Step(1/120f,extension,0);
      for(int j=1;j<50;j++)min=Min(min,l.Surface(l.length*j/50).y);
     }
    }
    Debug.Log($"Clearance {idx} riders {count} min {min:F3}");
    if(!(min>.6f))errors++;
   }
  }
  Application.Quit(errors);
 }
}
