using UnityEngine;
using static UnityEngine.Mathf;
public partial class Park {
 // One seated contact, with an independent leg path for each side.
 int hangSide;
 const float ButtChestGap=.25f, HangSpinPull=1.65f;
 float hangPeak;
 bool hangRoll;
 bool CanLaunchHang=>hanging&&hang==1&&!entry||!hanging&&hang>0&&stance==0&&!hangRoll&&line.airborne;
 float HangHeading=>Round(turn/180)*180;
 void HangTorso(){
  if(!CanLaunchHang||Abs(pitch)<Tip||fallDir!=0)return;
  // Keep the upward stroke available for a tuck. Commit the roll on descent.
  if(line.airborne?line.vy>0:line.vy>.25f)return;
  int dir=pitch>0?1:-1;
  if(dir>0&&hangSide!=0&&(!line.airborne||hangPeak<ButtChestGap)){
   StopPose("Чест · нужен подлёт");pitch=.48f;queued=0;return;
  }
  if(!Room(HangHeading,dir>0?-1.45f:-.60f,dir>0?.60f:.69f)){
   StopPose("Мало места");pitch=dir*.48f;queued=0;return;
  }
  turn=HangHeading;rear=RearLeg();seatHeading=turn;
  entry=hanging=false;hangRoll=true;backMode=0;recovery=stance=2;
  fallDir=dir;fallSpeed=.72f;queued=0;pitch=dir*1.03f;
 }
 float reboundWindow;
 float hang,unweight,webDescent,bottomWindow,snapWait,descentMemory,sideGrace,frontGrace;
 bool hanging,entry,comboLock,snapped;
 int lastSide;
 bool Hanging=>hanging||hang>0;
 void ResetHang(){
  hangPeak=0;hangRoll=false;
  hanging=entry=comboLock=snapped=false;
  reboundWindow=hang=unweight=webDescent=bottomWindow=snapWait=descentMemory=sideGrace=frontGrace=hangSide=lastSide=0;
 }
 void ExitHang(bool feet){
  snapWait=0;entry=hanging=false;stance=feet?0:2;seatHeading=turn;
  pitch=queued=0;backMode=feet?0:2;recovery=2;
 }
 void SeatInput(bool both,int side){
  if(entry&&!both)ExitHang(true);
  if(comboLock||Hanging||(!both&&side==0)||stance==1||knee>.01f||Bed>0||fallDir!=0||returning||doubleK>0||travel>.02f||Abs(swap)<.98f)return;
  comboLock=true;
  float axis=Round(turn/180)*180;
  if(!Room(axis,-.52f,.8f)){StopPose("Мало места");return;}
  if(foot!=0){line.s=anchor;foot=0;step=travel=stepHeld=0;}
  bool feet=stance==0&&seat<.08f;
  hangSide=both?0:side*(Cos(axis*Deg2Rad)<0?-1:1);
  hangPeak=0;snapped=false;
  snapWait=feet&&!line.airborne&&(line.vy<-.38f||line.speed>.38f||webDescent>0&&line.speed>0)?.145f:0;
  if(feet)TryLineSnap();
  hanging=true;entry=both&&feet;
  stance=recovery=2;backMode=0;seatHeading=turn;
  pitch=queued=0;
 }
 void TryLineSnap(){
  // Permit a last brush at separation, never a snap high in free flight.
  bool rising=reboundWindow>0&&line.vy>0&&line.speed<0&&(!line.airborne||line.clearance<.055f);
  if(snapped||line.airborne&&!rising||line.Extension<.29f)return;
  if(!rising&&bottomWindow<=0&&!(descentMemory>0&&line.load>900&&Abs(line.vy)<1.55f))return;
  snapped=true;reboundWindow=snapWait=bottomWindow=descentMemory=0;
  line.SnapContact();pose=-.68f;unweight=.14f;
  PlayFx("snap",1,line.kN>1?1.16f:.84f);
  PlayFx("whip",.58f,1.12f);
  if(line.kN>1)PlayFx("coil",.36f,1.15f);
  StopPose("Line snap");
 }
 void SeatKeys(float dt,ref int key,ref float horizontal){
  bool w=Input.GetKey(KeyCode.W),s=Input.GetKey(KeyCode.S);
  int dir=Input.GetKey(KeyCode.A)==Input.GetKey(KeyCode.D)?0:Input.GetKey(KeyCode.D)?1:-1;
  sideGrace=Max(0,sideGrace-dt);frontGrace=Max(0,frontGrace-dt);
  if(Input.GetKeyDown(KeyCode.W))frontGrace=.12f;
  if(dir!=0&&(Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.D))){sideGrace=.12f;lastSide=dir;}
  if(!w&&!s){comboLock=false;frontGrace=0;}
  if(dir==0)sideGrace=0;
  if(stance==1&&w&&s){key=0;horizontal=0;wHeld=true;}
  if(stance!=1){
   SeatInput(w&&s,w&&!s&&frontGrace>0&&sideGrace>0?lastSide:0);
   if((w&&s)||comboLock||Hanging){horizontal=0;key=0;}
  }
 }
 void HangTick(float dt,bool tall){
  descentMemory=line.vy<-.38f&&!line.airborne?.26f:Max(0,descentMemory-dt);
  // Webbing deflection is positive down. The hips may already be moving
  // upwards while the line is still approaching maximum deflection.
  webDescent=line.speed>.38f&&!line.airborne?.20f:Max(0,webDescent-dt);
  bottomWindow=Max(0,bottomWindow-dt);
  reboundWindow=Max(0,reboundWindow-dt);
  if(line.airborne&&line.clearance>=.055f||line.vy<-.38f)reboundWindow=0;
  if(webDescent>0&&line.speed<=0&&(!line.airborne||line.clearance<.055f))reboundWindow=.38f;
  if(webDescent>0&&line.speed<=.12f&&!line.airborne&&line.load>875){
   bottomWindow=.105f;reboundWindow=.38f;webDescent=0;
  }
  if(!line.airborne&&descentMemory>0&&line.load>900&&Abs(line.vy)<.55f)bottomWindow=.105f;
  if(snapWait>0){
   snapWait=Max(0,snapWait-dt);
   TryLineSnap();
   if(snapWait>0&&!line.airborne&&(line.vy<0||line.speed>0))return;
   snapWait=0;
  }
  unweight=Max(0,unweight-dt);
  if(!Hanging)return;
  if(hangRoll){hang=1-Bed;return;}
  hangPeak=line.airborne?Max(hangPeak,line.clearance):0;
  if(!CanLaunchHang)pitch=queued=0;
  hang=MoveTowards(hang,hanging?1:0,dt*(hanging?(snapped?5.1f:3.45f):3.8f));
  if(entry&&hang>=(snapped?.99f:.72f))entry=false;
  // Pull the pelvis clear at the end of an upward stroke. No velocity is added.
  if(hanging&&hang==1&&tall&&stroke>.45f&&!line.airborne&&line.vy>2.65f&&line.Extension>.28f&&line.load<1650){
   line.SnapContact();pose=-.68f;unweight=.09f;return;
  }
  // Feet need space below the pelvis before the next contact.
  if(hanging&&hang==1&&tall&&Abs(pitch)<.18f&&line.airborne&&line.clearance>.012f&&line.vy>.15f&&
     line.body-line.Y+line.vy*line.vy/19.62f>.425f){
   ExitHang(true);StopPose("На стопы");
  }
 }
}
public partial class Webbing {
 public void SnapContact(){
  // Withdraw the support. The stored energy remains in the webbing.
  if(!airborne)airV=Clamp(footV*.23f,-.65f,.65f);
  reach=.1625f;load=filteredForce=0;airborne=true;
 }
}
