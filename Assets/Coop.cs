using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
public partial class Park {
 Rider[] rivals;
 bool coop=true;
 float sway;
 static string[] shirts={"21a88b","3668da","ae2359"};
 static string[] labels={"Спокойный","Активный","Соперник"};
 void SetupPartners(){
  rivals=new Rider[lines.Count];
  for(int i=0;i<lines.Count;i++){
   rivals[i]=new Rider(shirts[i/5]);
   lines[i].Partner(i/5+1);
  }
 }
 void TogglePartners(){
  coop=!coop;
  for(int i=0;i<lines.Count;i++){
   if(rivals[i].loose)rivals[i].Reset();
   rivals[i].Show(coop);
   lines[i].Partner(coop?i/5+1:0);
  }
  if(line!=null)Mount(line,line.s);
 }
 void AnimatePartners(){
  if(!coop)return;
  for(int i=0;i<lines.Count;i++){
   var l=lines[i];
   if(l.knocked){
    if(!rivals[i].loose)rivals[i].Fall(new Vector3(l.exitX,l.exitY,.12f));
    continue;
   }
   if(rivals[i].loose)rivals[i].Reset();
   bool playing=l==line||l.ringing;
   float move=Sin(Time.time*1.65f+i*2.13f);
   float shift=playing?l.buddyLean+l.tip:.025f*move;
   var p=l.Surface(l.buddyAt);
   var leftFoot=l.Surface(l.buddyAt+.2f);
   var rightFoot=l.Surface(l.buddyAt-.2f);
   float lift=l.buddyLift;
   if(lift>.01f){
    leftFoot.y=rightFoot.y=p.y+lift;
    if(l.jumps%3==2)rightFoot.y+=Min(.23f,lift*.6f);
   }
   var hip=new Vector3(p.x+shift*.26f,l.buddyY,p.z);
   float spin=lift>.06f?Min(63,lift*63)*(l.jumps%2==0?1:-1):0;
   rivals[i].Pose(hip,Quaternion.Euler(0,180+spin,0),shift*.52f,0,l.buddyArms+move*.08f,leftFoot,rightFoot,0,shift*.65f,shift);
  }
 }
}

