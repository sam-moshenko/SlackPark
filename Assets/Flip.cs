using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
public partial class Park {
 // Momentum normalized to a reference inertia, in degrees per second.
 // Once detached, changing shape only changes I, not L. There is no turn counter limit.
 static class AirModel {
  public const int Feet=1, Chest=2, Back=3, Catch=4, Drop=5;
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
  public static int Contact(float degrees,float tuck,float omega,float lean,float vy){
   float a=Phase(degrees);
   if(Abs(lean)>.49f)return Drop;
   if(tuck<.20f&&omega<345f&&(a<=27f||a>=328f))return Feet;
   if(vy<0f&&tuck<.20f&&omega<240f){
    if(Abs(a-90f)<27f)return Chest;
    if(Abs(a-270f)<24f)return Back;
   }
   if(Abs(lean)>.43f)return Drop;
   if(tuck>=.20f||a>=202f||a<58f)return Catch;
   return Drop;
  }
  public static float Radius(float degrees,float tuck){
   float c=Cos(degrees*Deg2Rad);
   float vertical=c>=0f?c*(.91f-.47f*tuck):-c*(.78f-.23f*tuck);
   return Clamp(vertical+.17f*Abs(Sin(degrees*Deg2Rad)),.17f,.92f);
  }
  public static bool Rebound(float age,float vy,float load,float lean,float effort,float tuck){
   return age>.095f&&age<1.28f&&vy>.48f&&load<1850f&&Abs(lean)<.32f&&effort>.62f&&tuck<.2f;
  }
 }
 const float SpinGate=.86f;
 int spinDir;
 float spin,spinRate,group,spinReach,queued,steer,braceTime,saveInput;
 float catchAngle,contactRate,fallTuck,fallPull;
 int fallSign;
 bool grazing;
 bool shoulder,secondChance,wasTall,readySave,braceRising,spinFromKnee;
 bool Flipping=>spinDir!=0;
 void ClearSpin(){
  spinDir=0;spin=spinRate=group=queued=steer=braceTime=saveInput=contactRate=0;
  shoulder=secondChance=readySave=false;
 }
 void MousePitch(float dy,float cap){
  // Keep walking and grounded transitions at the original sensitivity.
  bool flight=Flipping||(line.airborne||line.vy>.25f)&&foot==0&&Exposure<.24f;
  PitchInput(dy*(flight?.0185f:.037f),cap);
 }
 void PitchInput(float delta,float cap){
  if(Flipping){
   float pull=delta*spinDir;
   steer=Clamp(steer+pull,0,5);
   if(shoulder)saveInput=Clamp01(saveInput+Max(0,-pull)*1.9f);
   return;
  }
  pitch=Clamp(pitch+delta,-cap,cap);
  if(Abs(pitch)<SpinGate){queued=0;return;}
  if(Abs(delta)>.0001f&&delta*pitch>0)queued=.32f;
 }
 bool TrySpin(float dt){
  if(Flipping||queued<=0)return false;
  queued=Max(0,queued-dt);
  if(Abs(pitch)<SpinGate||foot!=0||Exposure>=.24f||Fold>=.2f||doubleK>0||
     line.s<1.1f||line.length-line.s<1.1f){
   queued=0;return false;
  }
  // Do not kick a torso that is simply bouncing in its existing pose.
  if(!line.airborne||line.vy<=0||line.clearance<.014f||((Bed>.7f||stance==1)&&Abs(pitch)<1.65f)){
   if(queued<=0)pitch=Clamp(pitch,-1.62f,1.62f);
   return false;
  }
  spinFromKnee=stance==1;
  spinDir=pitch>0?1:-1;
  spin=lay*spinDir*89f;
  steer=Abs(pitch);spinRate=AirModel.Takeoff(line.vy);
  spinReach=Clamp(line.body-line.Y-line.clearance,.14f,.92f);
  group=queued=0;
  float heading=Round(turn/180)*180;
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
 void LandSpin(int outcome){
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
  if(saved)rider.SettleFeet(new Vector3(line.riderX,line.body,line.z+line.s));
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
  float forwardSpeed=shoulder?0:Flipping?spinDir*.78f*Cos(turn*Deg2Rad):pitch;
  float roll=shoulder?contactRate*Deg2Rad*spinDir*Cos(turn*Deg2Rad)*facingSign:Flipping?spinDir*Min(12,AirModel.Speed(spinRate,group)*Deg2Rad)*Cos(turn*Deg2Rad)*facingSign:0;
  grazing=shoulder;
  fallTuck=group;fallPull=steer;fallSign=Flipping?spinDir:pitch<0?-1:1;
  TapeHit(.82f,true);
  line.Release();fallTime=.001f;
  float sideSpeed=angle*2*facingSign+Clamp(line.vx,-1,1);
  rider.Fall(new Vector3(sideSpeed, line.vy,forwardSpeed*facingSign),roll);
  ClearSpin();
 }
 void SpinPhysics(float dt,bool tall,bool low){
  float incoming=line.vy;
  if(!shoulder)RotateInAir(dt);
  else{
   braceTime+=dt;
   if(!tall)readySave=true;
   if(tall&&!wasTall&&readySave)saveInput=1;
   group=MoveTowards(group,AirModel.Target(steer),dt*3.4f);
   // Damped contact torque exists only while the shoulder is supported.
   if(!line.airborne){
    contactRate+=((catchAngle-spin)*126f-contactRate*21f)*dt;
    spin+=contactRate*dt;
   }
   spinReach=MoveTowards(spinReach,.21f,dt*1.6f);
   angle+=dt*spinDir*.08f;
  }
  wasTall=tall;
  float phaseAngle=AirModel.Phase(spin);
  line.Stance(0,0,!shoulder&&group<.2f&&(phaseAngle>315||phaseAngle<45)?0:2,dt);
  line.SetFlightRadius(spinReach,dt,shoulder||secondChance);
  line.Step(dt,spinReach,angle*facingSign,6,shoulder?0:secondChance?140f:1550f);
  pos=line.Point;line.Draw();TapeSound(dt);
  Capture().Render(rider,line,dt);
  if(Abs(angle)>(shoulder?.46f:.66f)){LoseBalance();return;}
  if(shoulder){
   // Brief separation during compression is not a missed rebound.
   if(line.vy>.15f)braceRising=true;
   if(AirModel.Rebound(braceTime,line.vy,line.load,angle,saveInput,group)){
    shoulder=false;secondChance=true;
    // The second impulse comes from the rebounding webbing, independent of turn count.
    spinRate=Clamp(330f+line.vy*32f+.18f*contactRate,270f,445f);
    braceTime=0;rider.ReleaseShoulder(new Vector3(line.riderX,line.body,line.z+line.s));StopPose("Докрутка");
   }else if(braceTime>=1.28f||(braceRising&&line.airborne&&line.vy<0&&braceTime>.55f))LoseBalance();
   return;
  }
  if(secondChance){
   braceTime+=dt;
   if(!line.airborne&&line.vy>0&&braceTime<.26f)return;
  }
  if(line.airborne&&!(incoming<0&&line.touchPeak>55f&&line.clearance<.035f))return;
  int hit=AirModel.Contact(spin,group,AirModel.Speed(spinRate,group),angle,incoming);
  if(hit==AirModel.Feet||hit==AirModel.Chest||hit==AirModel.Back){LandSpin(hit);return;}
  if(!secondChance&&hit==AirModel.Catch){
   shoulder=true;braceRising=false;braceTime=saveInput=0;readySave=!tall;
   // Closest shoulder on the current revolution. Do not force a full turn.
   catchAngle=spin+DeltaAngle(phaseAngle,phaseAngle>=170f||phaseAngle<58f?270f:90f);
   contactRate=Min(180f,AirModel.Speed(spinRate,group)*.28f);
   rider.CatchShoulder(line.vy);PlayFx("land",.58f);
  }else LoseBalance();
 }
}
public partial class Webbing {
 // When airborne there is no work against the webbing. Update the support
 // distance directly so a tucked body cannot land on invisible straight legs.
 public bool SoftLanding=>softTime>0;
 public void SetFlightRadius(float radius,float dt,bool soft){
  if(soft)softTime=.65f;
  if(!airborne)return;
  if(!SoftLanding){reach=radius;return;}
  radius=Min(radius,reach+dt*1.65f);
  reach=Min(radius,Max(reach,body-Y));
 }
}
