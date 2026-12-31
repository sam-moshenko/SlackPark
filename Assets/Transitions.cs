using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
public partial class Park {
 bool prone,returning,wHeld,wantsCrook;
 int fallDir,backMode;
 float fallSpeed,chill,hook;
 const float Tip=.84f,Recover=.49f;
 bool crook=>doubleK>=.9999f;
 bool aligned=>Abs(Sin(turn*Deg2Rad))<.0001f;
 void BackLegs(int mode){
  if(mode==2&&!Room(Round(turn/180)*180,-.60f,1.31f)){StopPose("Мало места");return;}
  backMode=mode;
 }
 int recovery=2;
 float stroke,sideReach;
 float Exposure=>Abs(Sin(turn*Deg2Rad));
 void ReturnFromTorso(){
  prone=false;returning=true;fallDir=0;
  // On descent leave enough time to get the feet under the hips.
  bool feet=line.Unloaded&&(!line.airborne||line.vy>=0||line.clearance>.14f-.17f*line.vy);
  // A loaded chest already has its rear shin on the webbing.
  if(lay>0&&pumpMemory<=0)feet=false;
  bool chestExit=lay>0&&!feet;
  stance=feet?0:chestExit?1:recovery;
  if(chestExit){backMode=recovery=1;hook=1;chill=0;}
  if(stance==1&&!chestExit&&Abs(Sin(turn*Deg2Rad))>.22f)stance=2;
  if(stance==2)seatHeading=turn;
  if(stance==1){
   turn=Round(turn/180)*180;rear=RearLeg();ClearCrook();
   if(lay<0)backMode=1;
  }
  if(!feet)StopPose(stance==1?"В нидроп":"В сит");
 }
 int rear=-1;
 float legAngle=10;
 int RearLeg()=> (flipped?1:-1)*(Cos(turn*Deg2Rad)<0?-1:1);
 bool Crosswise=>Abs(Sin(turn*Deg2Rad))>.98f;
 float doubleK,releaseW,pivot;
 void ClearCrook(){wHeld=wantsCrook=false;doubleK=releaseW=0;pivot=turn;}
 void CrookMotion(int key,float horizontal,float dt){
  bool tap=key>0&&!wHeld;
  wHeld=key>0;
  if(!aligned&&!crook)return;
  if(aligned&&Bed==0&&fallDir==0){
   if(doubleK==0)pivot=turn;
   if(tap)wantsCrook=!wantsCrook;
   if(key<0||Abs(pitch)>=Tip)wantsCrook=false;
   if(knee>.85f)doubleK=MoveTowards(doubleK,wantsCrook?1f:0f,dt*(Abs(pitch)>=Tip?2.65f:1.35f));
  }
  releaseW=Sin(PI*doubleK);
  if(!crook||Bed>0||fallDir!=0)return;
  // The planted knees stay on the same world edge. Only turn towards them.
  int sense=swap*Cos(pivot*Deg2Rad)>0?-1:1;
  float progress=(turn-pivot)*sense;
  float next=Clamp(progress+horizontal*sense*dt*124,0,180);
  if(progress<90&&next>=90||progress>90&&next<=90)next=90;
  if(horizontal!=0&&next==progress)StopPose("Упор");
  turn=pivot+sense*next;
  if(aligned)rear=RearLeg();
 }
 float lay,seat,swap,knee,blocked;
 float Bed=>Abs(lay);
 float Fold=>Hanging||Bed>0&&lay>0?0:seat*SmoothStep(0,1,InverseLerp(.48f,1.56f,pitch));
 string PositionName=>Hanging?(hangSide==0?"Korean":hangSide<0?"Buttbounce L":"Buttbounce R"):Bed>.42f?(lay>0?"Чест":backMode==2?"Чилл":backMode==1?"Бэк · зацеп":"Бэк"):Fold>.4f?"Складка":seat>.5f?"Сит":crook?(Crosswise?"Double kneedrop":$"Crook {Abs(turn-pivot):0}°"):doubleK>0?$"В крук {doubleK*90:0}°":knee>.5f?"Нидроп":"На стропе";
 void ResetPose(){ResetHang();fallDir=backMode=0;returning=false;fallSpeed=chill=hook=0;pivot=turn=0;rear=-1;legAngle=10;ClearCrook();prone=false;stroke=sideReach=0;lay=seat=knee=blocked=0;swap=1;}
 string stopText="Упор";
 void StopPose(string reason="Упор"){blocked=.85f;stopText=reason;}
 bool Room(float heading,float from,float to){
  // Project the whole pose onto the line, keeping clear of posts and opponent.
  float cap=line.level>0&&!line.knocked?line.buddyAt-.49f:line.length-.21f;
  float c=facingSign*Cos(heading*Deg2Rad);
  return line.s+Min(c*from,c*to)>.21f && line.s+Max(c*from,c*to)<cap;
 }
 // A seated turn sweeps both lower legs and shoes past the rising tape.
 bool ClearSeat(float heading){
  if(!Room(heading,-.18f,1.05f))return false;
  var rotation=Quaternion.Euler(0,heading+(facingSign<0?180:0),0);
  for(int sign=-1;sign<=1;sign+=2){
   for(int i=1;i<=9;i++){
    float t=i/9f;
    var sample=pos+rotation*new Vector3(sign*Lerp(.102f,.157f,t),.142f+.065f*Sin(PI*t),.92f*t);
    Vector3 surface=line.Surface(sample.z-line.z);
    if(Abs(sample.x-surface.x)<.116f&&sample.y-surface.y<.105f)return false;
   }
  }
  return true;
 }
 void Direct(float horizontal,int key,float dt){
  blocked=Max(0,blocked-dt);
  if(Hanging){
   horizontal=0;key=0;
   if(!hangRoll&&!CanLaunchHang)pitch=queued=0;
   HangTorso();
  }
  if(stance!=1&&doubleK>0){
   // Unfold both knees together without changing the heading or planted side.
   doubleK=MoveTowards(doubleK,0,dt*3.8f);
   horizontal=0;key=0;pitch=queued=0;
   if(doubleK==0)ClearCrook();
  }
  if(stance==1){
   CrookMotion(key,horizontal,dt);
   horizontal=0;key=0;
  }
  float next=turn+horizontal*Min(dt*115,5f);
  float facing=Sin(next*Deg2Rad);
  bool drop=stance==1||knee>.02f;
  bool seated=stance==2||seat>.02f;
  bool fixedPose=fallDir!=0||returning||Bed>.01f||foot!=0||key!=0;
  if(horizontal!=0){
   if(fixedPose || drop&&Abs(next)>13 ||
      seated&&(!ClearSeat(next)||
       Abs(DeltaAngle(seatHeading,next))>18)){
    StopPose();
   }else{
    if(Abs(facing)>.055f&&flipped!=(facing>0)){
     StopPose("Смени шаг");next=turn;
    }
    turn=DeltaAngle(0,next);
   }
  }
  float goal=flipped?-1:1;
  swap=MoveTowards(swap,goal,dt*5.6f);
  // Once the centre passes the support, the fall runs to contact even if input reverses.
  if(!Hanging&&!Crosswise&&!line.airborne&&!returning&&fallDir==0&&Abs(pitch)>=Tip&&foot==0&&doubleK==0&&seat*Max(0,pitch)==0&&!(stance==2&&pitch>0)){
   int dir=pitch>0?1:-1;
   float heading=Round(turn/180)*180;
   if(!Room(heading,dir>0?-1.45f:-.60f,dir>0?.60f:backMode==2?1.31f:.69f)){
    StopPose("Мало места");pitch=dir*.54f;
   }else{
    if(dir<0&&stance==1){
     rear=RearLeg();backMode=recovery=1;hook=1;chill=0;
    }
    fallDir=dir;fallSpeed=.72f;
   }
  }
  if(prone&&pitch*fallDir<Recover)ReturnFromTorso();
  // Keep the back supported until the shin has crossed the tape. Reuse
  // the current Q progress, including a reversal halfway through the arc.
  bool placing=returning&&stance==1&&lay<0&&hook<1;
  bool dropping=fallDir!=0;
  knee=MoveTowards(knee,stance==1&&seat<.04f&&!dropping&&!placing?1:0,dt*3.8f);
  if(dropping&&line.airborne&&!prone&&!hangRoll){
   fallSpeed=0;
  }else if(dropping){
   fallSpeed=Min(5.2f,fallSpeed+dt*12);
   lay=MoveTowards(lay,fallDir,fallSpeed*dt);
   if(hangRoll)hang=1-Bed;
   if(Bed==1){prone=true;knee=0;hangRoll=false;}
  }else{
   if(!placing)lay=MoveTowards(lay,0,dt*2.15f);
   if(Bed==0)returning=false;
  }
  seat=MoveTowards(seat,stance==2&&snapWait<=0&&knee<.04f?1:0,dt*2.4f);
  chill=MoveTowards(chill,backMode==2?1:0,3.25f*dt);
  hook=MoveTowards(hook,backMode==1?1:0,dt*(lay<-.98f?2.35f:3.25f));
 }
 float seatHeading;
 void ChangeStance(int target){
  if(hangRoll)return;
  if(Hanging){
   if(target==1&&hanging&&hangSide!=0){
    float heading=Round(turn/180)*180;
    if(!Room(heading,-.52f,.8f)){StopPose("Мало места");return;}
    ExitHang(false);turn=heading;rear=RearLeg();ClearCrook();
    backMode=recovery=stance=1;
   }
   else if(target==2&&hanging&&ClearSeat(turn))ExitHang(false);
   else StopPose(target==2?"Мало места":"Сначала в сит");
   return;
  }
  if(fallDir<0){
   BackLegs(backMode==target?0:target);
   recovery=target;return;
  }
  if(fallDir>0){StopPose("Выход через нидроп");return;}
  if(stance==1&&doubleK>0&&!returning){
   if(target==2&&!ClearSeat(turn)){StopPose("Мало места");return;}
   stance=backMode=target==1?0:2;
   recovery=target;seatHeading=turn;wantsCrook=false;pitch=queued=0;
   return;
  }
  if(returning||doubleK>0){StopPose("Верни ногу");return;}
  if(stance==target){backMode=stance=0;pitch=0;return;}
  if(Bed>.05f||foot!=0||Abs(swap)<.98f||target==1&&Abs(Sin(turn*Deg2Rad))>.22f||
     target==2&&!ClearSeat(turn)){StopPose();return;}
  if(target==1){turn=Round(turn/180)*180;rear=RearLeg();ClearCrook();}
  if(target==2)seatHeading=turn;
  PlayFx("rub",.31f,target==1?1.14f:.92f);
  backMode=recovery=stance=target;pitch=0;
 }
 float stepHeld;
 void OnTape(float dt,int key,float horizontal){
  Direct(horizontal,key,dt);
  if(Abs(swap)<.99f||stance!=0||seat>.01f||knee>.01f||Bed>.01f||Abs(pitch)>.56f)key=0;
  if(key!=0&&!Crosswise&&Exposure>.11f){StopPose();key=0;}
  if(directed&&line.airborne)key=0;
  if(key!=foot){
   if(foot!=0){
    if(travel>.96f){if(!Crosswise)flipped=!flipped;PlayFx("shoe",.47f,flipped?1.08f:.94f);}
    else line.s=anchor;
   }
   stepHeld=0;
   foot=key;step=travel=0;anchor=line.s;swap=flipped?-1:1;
  }
  float moving=-Sign(foot*swap);
  legAngle=MoveTowards(legAngle,foot==0?10:Clamp(10+20*moving*mouse,-10,30),dt*130);
  if(foot!=0&&!line.airborne){
   stepHeld=pitch*foot>.14f?stepHeld+Min(dt,.05f):0;
   float reach=stepHeld>.26f&&!InRound?Clamp01((pitch*foot-.10f)*3.1f):0;
   if(legAngle<3&&reach>.18f&&step<.3f){reach=.18f;StopPose("Нога занята");}
   step=MoveTowards(step,reach,dt*2.45f);
   float stride=Crosswise?.28f:.46f;
   line.s=Clamp(anchor+facingSign*foot*step*stride,.54f,line.limit);
   travel=Clamp01((line.s-anchor)/(stride*foot*facingSign));
  }
  if(stance!=1&&Bed<.01f)rear=RearLeg();
  sideReach=Lerp(sideReach,Clamp(mouse*1.45f-angle*.5f,-1,1)*Sin(turn*Deg2Rad),1-Exp(-18*dt));
  var frame=Capture();
  frame.Render(rider,line,dt);
 }
}
