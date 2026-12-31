using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
public partial class Park {
 // Momentum normalized to a reference inertia, in degrees per second.
 // Once detached, changing shape only changes I, not L. There is no turn counter limit.
 static class AirModel {
  public const int Feet=1, Chest=2, Back=3, Catch=4, Drop=5, Blade=6;
  public static float Takeoff(float vy){
   return 125f+15f*Clamp(vy,0f,7f);
  }
  public static float Target(float pull){
   return Clamp01((pull-1.12f)/3.78f);
  }
  public static float Speed(float momentum,float tuck){
   float radius=1f-.68f*tuck;
   float arms=Clamp01(1f-tuck*3.4f);
   return momentum/(.085f+.915f*radius*radius+.64f*arms*arms);
  }
  public static float Phase(float degrees){return degrees-360f*Floor(degrees/360f);}
  public static int Contact(float degrees,float tuck,float omega,float lean,float vy,int direction=1){
   float a=Phase(degrees);
   if(Abs(lean)>.49f)return Drop;
   if(tuck<.20f&&omega<345f&&(a<=27f||a>=328f))return Feet;
   // Back faces the tape at -90 degrees in either rotation direction.
   if(vy<0f){
    if(Abs(a-180)<=38f&&tuck<.39f&&omega<365f&&Abs(lean)<.39f)return Blade;
    if(Abs(a-(direction<0?90f:270f))<=39f&&tuck<.30f&&omega<295f)
     return direction<0?Chest:Back;
    if(Abs(a-(direction<0?270f:90f))<27f&&tuck<.20f&&omega<240f)
     return direction<0?Back:Chest;
   }
   if(Abs(lean)>.43f)return Drop;
   return Catch;
  }
  public static float Radius(float degrees,float tuck){
   float c=Cos(degrees*Deg2Rad);
   float vertical=c>=0f?c*(.91f-.47f*tuck):-c*(.78f-.23f*tuck);
   return Clamp(vertical+.17f*Abs(Sin(degrees*Deg2Rad)),.17f,.92f);
  }
  public static bool Rebound(float age,float vy,float load,float lean,float effort,float tuck){
   return age>.095f&&vy>.48f&&load<1850f&&Abs(lean)<.32f&&effort>.62f&&tuck<.2f;
  }
 }
 const float SpinGate=.86f;
 int spinDir;
 float spin,spinRate,group,spinReach,queued,steer,braceTime;
 float catchAngle,contactRate,fallTuck,fallPull;
 int fallSign;
 bool grazing;
 bool shoulder,secondChance,wasTall,readySave,retrySpin,blade,spinFromKnee;
 int airSeat;
 float rollInput,rollVelocity;
 bool Flipping=>spinDir!=0;
 void ClearSpin(){
  airSeat=0;rollInput=rollVelocity=0;
  spinDir=0;spin=spinRate=group=queued=steer=braceTime=contactRate=0;
  shoulder=secondChance=readySave=retrySpin=blade=false;
 }
 void MousePitch(float dy,float cap){
  // Keep walking and grounded transitions at the original sensitivity.
  bool flight=Flipping||(line.airborne||line.vy>.25f)&&foot==0&&(Exposure<.24f||Crosswise);
  PitchInput(dy*(flight?.0185f:.037f),cap);
 }
 void PitchInput(float delta,float cap){
  if(Flipping){
   if(blade){rollInput=Clamp(rollInput+delta,-1,1);return;}
   float pull=delta*spinDir;
   steer=Clamp(steer+pull,0,5);
   return;
  }
  pitch=Clamp(pitch+delta,-cap,cap);
  if(Abs(pitch)<SpinGate){queued=0;return;}
  if(Abs(delta)>.0001f&&delta*pitch>0)queued=.32f;
 }
 bool TrySpin(float dt){
  if(Flipping||queued<=0)return false;
  queued=Max(0,queued-dt);
  bool fromHang=CanLaunchHang;
  if(Abs(pitch)<SpinGate||foot!=0||Hanging&&!fromHang||!fromHang&&Exposure>=.24f&&(!Crosswise||stance!=0||seat>.01f||Bed>.01f||knee>.01f)||Fold>=.2f||doubleK>0||
     line.s<1.1f||line.length-line.s<1.1f){
   queued=0;return false;
  }
  // Do not kick a torso that is simply bouncing in its existing pose.
  if(!line.airborne||line.vy<=0||line.clearance<(fromHang?.12f:.014f)||((Bed>.7f||stance==1||fromHang)&&Abs(pitch)<HangSpinPull)){
   if(queued<=0)pitch=Clamp(pitch,-1.62f,1.62f);
   return false;
  }
  spinFromKnee=stance==1;
  spinDir=pitch>0?1:-1;
  spin=launchAngle=lay*spinDir*89f;
  steer=Abs(pitch);spinRate=AirModel.Takeoff(line.vy);
  spinReach=Clamp(line.body-line.Y-line.clearance,.14f,.92f);
  group=queued=0;
  float heading=fromHang?HangHeading:Crosswise?Sign(turn)*90:Round(turn/180)*180;
  ResetPose();turn=heading;swap=flipped?-1:1;rear=RearLeg();
  stance=foot=0;pitch=0;step=travel=0;arm=0;
  PlayFx("air",.28f);return true;
 }
 void RotateInAir(float dt){
  float before=AirModel.Speed(spinRate,group);
  group=MoveTowards(group,AirModel.Target(steer),dt*6f);
  spin+=.5f*dt*(before+AirModel.Speed(spinRate,group));
  float envelope=AirModel.Radius(spin,group);
  // Keep a shoulder-width contact envelope when the body is nearly horizontal.
  if(line!=null&&line.vy<0){
   float side=1-SmoothStep(0,1,InverseLerp(12,65,Abs(AirModel.Phase(spin)-270)));
   envelope=Max(envelope,.28f*side);
  }
  if(airSeat!=0&&line!=null&&line.vy<0&&SeatAngle)envelope=Min(envelope,airSeat==1?.46f:.19f);
  // Do not extend through the tape on the first few frames of a jump.
  if(spin<85f&&line!=null&&line.vy>0)envelope=Min(spinReach,envelope);
  // Unfold progressively after a shoulder catch. Do not stamp through a rising line.
  spinReach=MoveTowards(spinReach,envelope,dt*(secondChance?1.65f:10f));
 }
 // The wire format already supports signed angles. Send one equivalent
 // rotation while keeping the full angle in the integrator and HUD.
 float WireAngle(){
  if(!Flipping)return 0;
  float a=AirModel.Phase(spin);
  return spinDir*(a<.01f?360f:a);
 }
 float launchAngle;
 byte landedCount;
 sbyte landedDirection;
 void SelectAirSeat(int target){
  if(blade||Crosswise&&target==1)return;
  airSeat=target;
 }
 bool SeatAngle=>Abs(DeltaAngle(0,spin))<=(airSeat==1?66f:79f);
 void LandSeat(){
  bool kneel=airSeat==1;
  if(!secondChance&&!shoulder&&spin-launchAngle>=310f){
   landedCount=unchecked((byte)(landedCount+1));
   landedDirection=(sbyte)(Crosswise?2:spinDir);
  }
  stance=recovery=backMode=airSeat;
  seatHeading=turn;rear=RearLeg();seat=kneel?0:1;knee=kneel?1:0;
  hook=kneel?1:0;pitch=0;pose=kneel?-.39f:-.68f;
  var center=new Vector3(line.riderX,line.body,line.z+line.s);
  if(rider.supported)rider.ReleaseShoulder(center);
  else rider.SettleFeet(center);
  ClearSpin();StopPose(kneel?"В нидроп":"В сит");
 }
 void BladeTick(float dt,bool tall,bool low){
  // Fore/aft balance is independent of the lateral lean. A small residual
  // angular speed can be arrested or allowed to roll onto either side.
  stroke=MoveTowards(stroke,tall?1:low?-1:0,dt*5);
  float tilt=DeltaAngle(180,spin)*spinDir;
  // A loaded shoulder can pivot on the tape without waiting for separation.
  float grip=line.airborne?1:1.65f;
  rollVelocity+=(-rollInput*440*grip+tilt*3.4f-rollVelocity*5.4f)*dt;
  spin+=spinDir*rollVelocity*dt;
  rollInput*=Exp(-dt*1.7f);
  spinReach=MoveTowards(spinReach,.615f+.105f*stroke,dt*1.55f);
  line.Stance(0,0,2,dt);
  StepRider(dt,spinReach,angle*facingSign,2.1f,710);
  if(line.missed||Abs(angle)>.47f){LoseBalance();return;}
  pos=line.Point;line.Draw();TapeSound(dt);Capture().Render(rider,line,dt);
  if(Abs(tilt)>(line.airborne?43f:36f)){
   spinReach=.26f;
   secondChance=true;
   LandSpin(tilt*spinDir<0?AirModel.Chest:AirModel.Back);
  }
 }
 void LandSpin(int outcome){
  if(outcome==AirModel.Feet&&!secondChance&&spin-launchAngle>=325f){
   landedCount=unchecked((byte)(landedCount+1));
   landedDirection=(sbyte)(Crosswise?2:spinDir);
  }
  bool saved=secondChance;
  float signed=spin*spinDir;
  if(outcome==AirModel.Feet){
   angular+=Clamp(DeltaAngle(0,signed)*.006f,-.24f,.24f);
   pose=saved?Clamp(line.Extension-.8425f,-.52f,0):Clamp(spinReach-.8425f,-.18f,.07f);
   pitch=0;
  }else{
   fallDir=outcome==AirModel.Chest?spinDir:-spinDir;
   lay=fallDir;prone=true;returning=false;pitch=fallDir*1.03f;
   pose=Clamp(spinReach-.8425f,-.70f,-.49f);
   backMode=0;rear=RearLeg();
   if(spinFromKnee&&lay<0){stance=backMode=recovery=1;hook=1;}
  }
  ClearSpin();
  if(rider.supported)rider.ReleaseShoulder(new Vector3(line.riderX,line.body,line.z+line.s));
  else if(saved)rider.SettleFeet(new Vector3(line.riderX,line.body,line.z+line.s));
  else rider.Snap();
  StopPose(saved?"Спасено!":outcome==AirModel.Feet?"На стопы":lay>0?"Чест":"Бэк");
 }
 void LoseBalance(){
  if(falling)return;
  if(InRound&&game==1&&phase==2&&!retired){
   localFalls++;
   if(!guest)scores[0]--;
   penaltyUntil=Time.unscaledTime+1.35f;
  }
  float along=Crosswise?-1:Cos(turn*Deg2Rad);
  float forwardSpeed=shoulder||blade?0:Flipping?spinDir*.78f*along:pitch;
  float roll=blade?rollVelocity*Deg2Rad*along*facingSign:shoulder?contactRate*Deg2Rad*spinDir*along*facingSign:Flipping?spinDir*Min(12,AirModel.Speed(spinRate,group)*Deg2Rad)*along*facingSign:0;
  grazing=shoulder&&!line.missed;
  fallTuck=group;fallPull=steer;fallSign=Flipping?spinDir:pitch<0?-1:1;
  if(!line.missed)TapeHit(.82f,true);
  line.Release();fallTime=.001f;
  float sideSpeed=line.missed?line.FlightDrift:angle*2*facingSign+Clamp(line.vx,-1,1);
  if(directed)sideSpeed=line.FlightDrift;
  rider.Fall(new Vector3(sideSpeed,line.vy,forwardV+forwardSpeed*facingSign),roll);
  ClearLaunch();
  ClearSpin();
 }
 void SpinPhysics(float dt,bool tall,bool low){
  if(blade){BladeTick(dt,tall,low);return;}
  float incoming=line.vy;
  if(!shoulder)RotateInAir(dt);
  else{
   braceTime+=dt;
   if(!tall)readySave=true;
   if(tall&&!wasTall&&readySave)retrySpin=true;
   group=MoveTowards(group,AirModel.Target(steer),dt*3.4f);
   // Damped contact torque exists only while the shoulder is supported.
   if(!line.airborne){
    contactRate+=((catchAngle-spin)*126f-contactRate*21f)*dt;
    spin+=contactRate*dt;
   }
   spinReach=MoveTowards(spinReach,low?.155f:tall?.29f:.21f,dt*1.6f);
  }
  wasTall=tall;
  float phaseAngle=AirModel.Phase(spin);
  line.Stance(0,0,!shoulder&&airSeat!=0&&SeatAngle?airSeat:!shoulder&&group<.2f&&(phaseAngle>315||phaseAngle<45)?0:2,dt);
  line.SetFlightRadius(spinReach,dt,shoulder||secondChance);
  StepRider(dt,spinReach,angle*facingSign,6,shoulder&&!tall?0:shoulder||secondChance?140f:1550f,shoulder&&group>.2f);
  if(line.missed){LoseBalance();return;}
  pos=line.Point;line.Draw();TapeSound(dt);
  Capture().Render(rider,line,dt);
  if(Abs(angle)>(shoulder?.46f:.66f)){LoseBalance();return;}
  if(shoulder){
   // Stay supported through successive bounces. Opening settles onto the
   // supported side. A fresh Space press requests another rotation.
   bool open=group<.2f&&steer<1.86f;
   if((!line.airborne||line.clearance<.04f)&&braceTime>.16f&&Abs(angle)<.39f&&
      (airSeat!=0||open&&(!retrySpin||braceTime>1.15f&&Abs(line.vy)<.25f)&&Abs(spin-catchAngle)<30f)){
    secondChance=true;
    if(airSeat!=0||Crosswise){
     if(airSeat==0)airSeat=2;
     LandSeat();
    }else LandSpin(AirModel.Phase(catchAngle)<180?AirModel.Chest:AirModel.Back);
    return;
   }
   if(retrySpin&&open&&AirModel.Rebound(braceTime,line.vy,line.load,angle,1,group)){
    shoulder=false;secondChance=true;
    // The second impulse comes from the rebounding webbing, independent of turn count.
    spinRate=Clamp(330f+line.vy*32f+.18f*contactRate,270f,445f);
    braceTime=0;rider.ReleaseShoulder(new Vector3(line.riderX,line.body,line.z+line.s));StopPose("Докрутка");
   }
   return;
  }
  if(secondChance){
   braceTime+=dt;
   if(!line.airborne&&line.vy>0&&braceTime<.26f)return;
  }
  if(line.airborne&&!(incoming<0&&line.touchPeak>55f&&line.clearance<.035f))return;
  int hit=AirModel.Contact(spin,group,AirModel.Speed(spinRate,group),angle,incoming,spinDir);
  if(airSeat!=0&&SeatAngle&&hit!=AirModel.Drop&&group<.42f&&AirModel.Speed(spinRate,group)<420f){
   LandSeat();return;
  }
  if(hit==AirModel.Blade&&!Crosswise){
   spinRate=0;
   blade=true;airSeat=0;stroke=0;
   rollVelocity=spinDir*Min(46,AirModel.Speed(spinRate,group)*.14f);
   rider.SettleFeet(new Vector3(line.riderX,line.body,line.z+line.s));
   PlayFx("land",.48f);return;
  }
  if(Crosswise&&(hit==AirModel.Chest||hit==AirModel.Back||hit==AirModel.Blade))hit=AirModel.Catch;
  if(hit==AirModel.Feet||hit==AirModel.Chest||hit==AirModel.Back){LandSpin(hit);return;}
  if(hit==AirModel.Catch){
   shoulder=true;secondChance=retrySpin=blade=false;braceTime=0;readySave=!tall;
   // Closest shoulder on the current revolution. Do not force a full turn.
   catchAngle=spin+DeltaAngle(phaseAngle,phaseAngle>=180f||phaseAngle<45f?270f:90f);
   contactRate=Min(180f,AirModel.Speed(spinRate,group)*.28f);
   rider.CatchShoulder(line.vy);PlayFx("land",.58f);
  }else LoseBalance();
 }
}
public partial class Webbing {
 // When airborne there is no work against the webbing. Update the support
 // distance directly so a tucked body cannot land on invisible straight legs.
 public float FlightDrift=>airV;
 public bool SoftLanding=>softTime>0;
 public void SetFlightRadius(float radius,float dt,bool soft){
  if(soft)softTime=.65f;
  if(!airborne)return;
  if(!SoftLanding){reach=radius;return;}
  radius=Min(radius,reach+dt*1.65f);
  reach=Min(radius,Max(reach,body-Y));
 }
}


