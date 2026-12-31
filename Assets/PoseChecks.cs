using UnityEngine;
using static UnityEngine.Mathf;
public partial class Park {
 void PoseCheck(){
  TogglePartners();Mount(lines[7],6);angle=0;
  int issues=0;
  void Check(bool ok,string label){if(!ok){issues++;Debug.LogError("Pose failure "+label);}}
  void Run(float rotation,int count){
   for(int i=0;i<count;i++){
    Direct(rotation,0,1f/120);
    if(stance==0&&Abs(Sin(turn*Deg2Rad))>.26f&&seat==0&&knee==0)
     Check(swap*Sin(turn*Deg2Rad)<0,"stance "+turn);
   }
  }
  var audio=new Speaker();var samples=new float[Chunk];samples[0]=-.5f;
  EncodeVoice(samples,speech);for(int i=0;i<3;i++)audio.Push(speech);
  var heardSamples=new float[Chunk*4];audio.Mix(heardSamples,1,Rate);
  Check(Abs(heardSamples[0]+.36f)<.001f&&heardSamples[Chunk*3]==0,"speech buffer");
  foreach(int sign in new[]{-1,1}){
   var l=lines[7];pos.z=l.z+(sign<0?l.length:0);
   Mount(l,9,Approach(l));angle=.2f;pitch=.45f;
   for(int i=0;i<100;i++)OnTape(1/120f,1,0);
   var frame=Capture();
   Check(sign*(l.s-9)>.4f&&frame.foot==sign&&frame.angle*sign>0,"mount step");
   Check(sign*Cos(orbit*Deg2Rad)>.99f&&sign*Cos(frame.turn*Deg2Rad)>.99f,"camera heading");
  }
  foreach(int direction in new[]{-1,1}){
   Mount(lines[7],6);
   flipped=direction>0;swap=-direction;
   Run(direction,360);
   Check(Abs(turn)>=176&&swap==-direction,"standing stop");
  }
  foreach(int heading in new[]{-180,-135,-90,-45,0,45,90,135,180}){
   Mount(lines[7],6);
   if(heading>0){flipped=true;swap=-1;}
   for(int t=0;t<400&&Abs(DeltaAngle(turn,heading))>1;t++)Run(Sign(heading),1);
   Run(0,80);Check(Abs(DeltaAngle(turn,heading))<=1,"heading");
   ChangeStance(2);Run(0,100);Check(seat>.99f,"sit");
   pitch=1.62f;Run(0,120);Check(Fold>.99f&&Bed==0,"fold");
   pitch=-1.62f;Run(0,120);Check(Crosswise?Bed==0:lay<-.99f,"sit to back");
   pitch=0;Run(0,120);Run(1,180);
   Check(Abs(DeltaAngle(seatHeading,turn))<=18.1f,"seat stop");
   ChangeStance(2);Run(0,120);
   pitch=1.62f;Run(0,120);Check(Crosswise?Bed==0:lay>.99f,"chest");
   float before=turn;Run(-1,50);Check(turn==before||Bed==0,"roll lock");
  }
  Mount(lines[7],6);ChangeStance(1);Run(1,80);Check(turn<=13&&knee>.99f,"drop lock");
  pitch=1.62f;Run(0,170);Check(lay>.99f&&knee==0,"unhook");
  Mount(lines[7],6);ChangeStance(1);Run(0,60);
  void Leg(int key,int frames){
   for(int i=0;i<frames;i++)Direct(0,key,1f/120);
   Run(0,2);
  }
  Leg(1,1);float partial=doubleK;Run(0,10);
  Check(partial>0&&partial<.06f&&doubleK>partial&&doubleK<.2f,"tap continues after release");
  Leg(1,1);Run(0,20);Check(doubleK==0,"reverse mid-transition");
  Leg(1,1);Run(0,100);Check(crook,"single tap crook");
  Leg(1,1);Run(0,100);Check(doubleK==0,"single tap nidrop");
  Leg(1,100);Check(crook,"holding W does not toggle twice");
  Run(-1,10);float hold=turn;Run(0,90);Check(hold==turn&&Abs(turn+10)<1,"ten degrees");
  Run(-1,78);Check(Crosswise,"sideways");Run(-1,250);Check(turn==-180&&rear==1&&!flipped,"pivot stop");
  Run(1,190);Check(turn==0&&rear==-1,"reverse");
  Leg(1,100);Check(doubleK==0,"return");
  Mount(lines[7],.55f);pitch=1.62f;Run(0,100);Check(Bed==0,"post");
  Mount(lines[7],6);flipped=true;swap=-1;ChangeStance(1);Run(0,60);Check(rear==1,"right hook");
  foreach(int side in new[]{-1,1})foreach(int lean in new[]{-1,1}){
   Mount(lines[8],7);flipped=side>0;swap=-side;ChangeStance(1);Run(0,60);Leg(1,100);
   Run(side,210);Run(0,10);Check(turn==180*side&&rear==-side&&swap==-side,"both turns");pitch=lean*1.6f;Run(0,245);
   Check(lay*lean>.98f,"after 180 "+side+"/"+lean);
   pitch=0;Run(0,160);Check(stance==1&&knee>.98f,"loaded to knee");
  }
  Mount(lines[8],7);recovery=2;pitch=-1.6f;Run(0,130);pitch=0;Run(0,160);
  Check(stance==2&&seat>.98f,"loaded to seat");
  pitch=-.85f;Run(0,110);Check(lay==-1&&backMode==0,"no automatic chill");
  ChangeStance(2);Run(0,60);Check(chill==1&&lay==-1,"chill");
  ChangeStance(1);Run(0,60);Check(hook==1&&chill==0&&lay==-1,"hook");
  ChangeStance(1);Run(0,60);Check(hook==0&&backMode==0&&lay==-1,"legs up");
  foreach(int dir in new[]{-1,1}){
   Mount(lines[8],7);pitch=dir*.83f;Run(0,160);Check(Bed==0,"before tip");
   pitch=dir*.85f;Run(0,3);pitch=0;
   float peak=0;for(int i=0;i<100;i++){Run(0,1);peak=Max(peak,lay*dir);}
   Check(peak==1,"irreversible");
  }
  Mount(lines[8],7);pitch=-1.6f;Run(0,130);
  for(int i=0;i<1000&&!line.Unloaded;i++)line.Step(1/120f,i%100<50?1.04f:.14f,0,6);
  Check(line.Unloaded,"unweight");pitch=0;Run(0,160);Check(stance==0,"light to feet");
  for(int state=0;state<7;state++){
   float air=0;
   foreach(int period in new[]{65,90,115,140,165,190}){
    Mount(lines[8],7.5f);
    stance=state==0||state==1?0:state==2||state==3?2:1;
    pitch=state==0?1.6f:state==1||state==3||state==4?-1.6f:0;
    doubleK=state==6?1:0;backMode=stance;
    for(int i=0;i<980;i++){
     Direct(0,0,1/120f);
     Pump(i>180&&i%period>=period/2,i>180&&i%period<period/2,1/120f);
     line.Stance(0,0,Bed>.36f?2:stance,1/120f);
     line.Step(1/120f,.8425f+pose,0,lay>.3f?6:2.1f);
     if(i>220&&line.airborne)air=Max(air,line.clearance);
    }
   }
   Debug.Log($"Pump {state} {air:F3}");Check(air>.012f,"bounce "+state);
  }
  foreach(int key in new[]{-1,1}){
   Mount(lines[8],7);
   pitch=.53f*key;
   for(int j=0;j<15;j++){
    for(int k=0;k<15;k++)OnTape(1/120f,key,0);
    OnTape(1/120f,0,0);
   }
   Check(Abs(line.s-7)<.001f,"tap drift");
   for(int i=0;i<98;i++)OnTape(1/120f,key,0);
   OnTape(1/120f,0,0);
   Check(Abs(line.s-7-key*.46f)<.001f,"deliberate step");
  }
  Debug.Log("Pose issues "+issues);Application.Quit(issues==0?0:1);
 }
}


