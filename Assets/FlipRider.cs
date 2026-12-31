using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
public partial class Rider {
 // Store joint chains relative to the moving torso so world-space
 // translation never lags behind the bouncing line during a pose change.
 bool airRig,haveRig;
 float rigMix;
 readonly Vector3[] rigPos=new Vector3[12],rigAnchors=new Vector3[12];
 readonly Quaternion[] rigRot=new Quaternion[12];
 void BeginAirBlend(bool air){
  if(haveRig&&airRig!=air&&!loose){
   for(int i=0;i<12;i++){
    rigPos[i]=bones[i].position-Center;rigAnchors[i]=joints[i]-Center;
    rigRot[i]=bones[i].rotation;
   }
   rigMix=1;
  }
  airRig=air;haveRig=true;
 }
 void EndAirBlend(){
  if(rigMix<=0||loose)return;
  rigMix=Max(0,rigMix-Time.deltaTime*7.5f);
  float k=SmoothStep(0,1,rigMix);
  var root=Center;
  for(int i=0;i<12;i++){
   var t=bones[i];
   t.position=Lerp(t.position,root+rigPos[i],k);
   t.rotation=Quaternion.Slerp(t.rotation,rigRot[i],k);
   joints[i]=Lerp(joints[i],root+rigAnchors[i],k);
  }
 }
 // Angular drives only. No position pinning or linear impulses on loose limbs.
 public void MuscleTone(Quaternion frame,float tuck){
  if(!loose)return;
  float strength=supported?1f:.44f;
  for(int j=0;j<2;j++){
   int sign=j*2-1,i=2+j*3;
   Vector3 Leg(float rad)=>frame*new Vector3(sign*.11f,-Cos(rad),Sin(rad));
   Drive(i,Leg(.36f+1.78f*tuck));
   Drive(i+1,Leg(-.39f+.22f*tuck));
   Drive(8+2*j,frame*new Vector3(sign*(1-.70f*tuck),-.34f-.32f*tuck,.79f*tuck));
   Drive(9+2*j,frame*new Vector3(sign*(.85f-1.02f*tuck),-.16f+.3f*tuck,.38f+.51f*tuck));
  }
  void Drive(int i,Vector3 axis){
   var part=rb[i];
   var error=Cross(part.rotation*up,axis.normalized);
   var relative=part.angularVelocity-rb[0].angularVelocity;
   var accel=ClampMagnitude(error*(45f+38f*tuck)-relative*6f,62f)*strength;
   part.AddTorque(accel,ForceMode.Acceleration);
  }
 }
 // A lost shoulder catch can still graze the tape. Apply a unilateral
 // contact to the torso capsule, never a position correction or a second jump.
 public bool RollOff(Webbing tape){
  if(!loose||supported||tape==null)return false;
  var torso=rb[0];
  var axis=torso.rotation*up;
  float best=.205f;
  Vector3 normal=zero,point=zero;
  for(int i=-2;i<=2;i++){
   var p=torso.position+axis*(i*.10f);
   float at=p.z-tape.z;
   if(at<0||at>tape.length)continue;
   var sep=p-tape.Surface(at);
   float dist=sep.magnitude;
   if(dist>=best||sep.y<-.015f)continue;
   best=dist;point=p;normal=sep.normalized;
  }
  if(best>=.205f)return false;
  float inward=Max(0,-Dot(torso.GetPointVelocity(point),normal));
  float force=Clamp((.19f-best)*13200+inward*340,0,1600);
  torso.AddForceAtPosition(normal*force,point);
  return true;
 }
 float standing;
 public bool Grounded=>Center.y<.63f&&Abs(rb[0].linearVelocity.y)<1.35f;
 public Quaternion BodyFrame=>rb[0].rotation;
 public void StartStanding(){
  for(int i=0;i<12;i++){
   savedOffset[i]=bones[i].position;savedRot[i]=bones[i].rotation;
  }
  Reset();standing=.78f;
 }
 void BlendStanding(){
  if(standing<=0)return;
  standing=Max(0,standing-Min(Time.deltaTime,.033f));
  float t=SmoothStep(0,1,standing/.78f);
  for(int i=0;i<12;i++){
   bones[i].position=Lerp(bones[i].position,savedOffset[i],t);
   bones[i].rotation=Quaternion.Slerp(bones[i].rotation,savedRot[i],t);
  }
 }
 public bool supported {get;private set;}
 readonly Vector3[] savedOffset=new Vector3[12];
 readonly Quaternion[] savedRot=new Quaternion[12];
 float gather,braceBlend;
 Vector3 supportShift;
 public void CatchShoulder(float vy){
  if(loose)return;
  Fall(up*vy);
  // The shoulder is the driven support. Limb masses and character joints stay live.
  rb[0].isKinematic=true;supported=true;supportShift=zero;
 }
 public void ReleaseShoulder(Vector3 origin){
  if(!supported)return;
  SaveOffsets(origin);
  Reset();gather=UnfoldTime;
 }
 public void SettleFeet(Vector3 origin){
  SaveOffsets(origin);
  Snap();airRig=false;rigMix=0;gather=UnfoldTime;
 }
 void SaveOffsets(Vector3 origin){
  for(int i=0;i<12;i++){
   savedOffset[i]=bones[i].position-origin;savedRot[i]=bones[i].rotation;
  }
 }
 const float UnfoldTime=.36f;
 void BlendUnfold(Vector3 origin,float dt){
  if(gather<=0)return;
  gather=Max(0,gather-Min(dt,.033f));
  float k=SmoothStep(0,1,gather/UnfoldTime);
  for(int i=0;i<12;i++){
   var bone=bones[i];
   var old=bone.position;
   var rot=bone.rotation;
   bone.position=Lerp(old,origin+savedOffset[i],k);
   bone.rotation=Quaternion.Slerp(rot,savedRot[i],k);
   joints[i]=bone.position+(bone.rotation*Quaternion.Inverse(rot))*(joints[i]-old);
  }
 }
 // The upper back rests against the tape with the neck hanging clear of its edge.
 public void BladePose(Vector3 center,float heading,float rotation,float lean,float control,float pump,float tapeY,float lift,float simDt){
  if(supported)ReleaseShoulder(center);
  BeginAirBlend(true);
  var yaw=Quaternion.Euler(0,heading,0);
  var f=yaw*forward;var r=yaw*right;
  float tilt=DeltaAngle(180,rotation)*Deg2Rad;
  float balance=Clamp(control-lean*.8f,-1,1)*Sign(r.x);
  var edge=r*order;
  var shoulder=center-edge*.158f;
  shoulder.y=tapeY+lift+.135f;
  var spine=(up*Cos(tilt)+f*(Sin(tilt)+.28f-.1f*pump)+edge*.14f+right*lean*.35f).normalized;
  var hip=shoulder+spine*.47f;
  var chest=shoulder-spine*.07f;
  var facing=(-f+up*.35f).normalized;
  Bone(0,hip,chest,.37f,.24f,facing);
  var neck=down;
  Bone(1,chest+neck*.02f,chest+neck*.292f,.226f,.22f,facing);
  for(int j=0;j<2;j++){
   int sign=j*2-1,i=2+j*3;
   var a=hip+r*(sign*.103f);
   float bend=.79f-.31f*pump;
   Vector3 Leg(float t,float width)=>(up*Cos(t)+f*Sin(t)+r*(width*sign+balance*.32f)).normalized;
   var k=a+.46f*Leg(tilt-bend,.14f);
   var b=k+.46f*Leg(tilt+.46f-.15f*pump,.20f);
   Bone(i,a,k,.155f,.166f,r);Bone(i+1,k,b,.12f,.126f,r);
   var sole=Quaternion.LookRotation(-f,k-b);
   var heel=b+sole*forward*.055f;
   Bone(i+2,heel-sole*up*.09f,heel+sole*up*.012f,.138f,.277f,sole*forward);
   var armRoot=shoulder+r*(sign*.20f);
   float raise=.32f+pump*.68f+sign*balance*.58f;
   var elbow=armRoot+.317f*(r*sign+up*raise+f*.24f).normalized;
   var hand=elbow+.32f*(r*sign+up*(raise+.35f)+f*.58f).normalized;
   Bone(8+j*2,armRoot,elbow,.134f,.134f,f);
   Bone(9+j*2,elbow,hand,.095f,.095f,f);
  }
  BlendUnfold(center,simDt>0?simDt:Time.deltaTime);
 }
 public void Somersault(Vector3 center,float heading,float rotation,float tuck,float lean,bool brace,float vertical,float tapeY,float simDt,float prepare=0,int rear=-1){
  if(supported&&!brace)ReleaseShoulder(center);
  BeginAirBlend(true);
  Quaternion yaw=Quaternion.Euler(0,heading,0);
  bool lateral=Abs(Sin(heading*Deg2Rad))>.98f;
  var axis=lateral?-right*Sign(Sin(heading*Deg2Rad)):yaw*right;
  Quaternion q=Quaternion.AngleAxis(-lean*30,forward)*Quaternion.AngleAxis(rotation,axis)*yaw;
  var r=q*right;var f=q*forward;var u=q*up;
  var chestDir=(u+f*(.34f*tuck)).normalized;
  var hip=center-u*(.05f+.095f*tuck)-f*(.105f*tuck);
  var chest=hip+.54f*chestDir;
  float dt=simDt>0?simDt:Time.deltaTime;
  if(brace){
   // Support one shoulder, preserving the hand and knee joint chains.
   var contact=hip+chestDir*.44f+r*(order*.13f);
   // Catch a compact landing on the hips first. Move the support up
   // the torso only once the shoulder can reach the line without burying the hips.
   float roll=SmoothStep(0,1,InverseLerp(.78f,.08f,Abs(chestDir.y)));
   var target=center-contact+right*Clamp(lean*.22f,-.08f,.08f);
   // The tape is a lower bound, not a pin during a rebound.
   target.y-=Clamp(center.y-tapeY-.135f,0,.075f);
   target*=roll;
   target.y=Max(target.y,tapeY+.095f-Min(hip.y,chest.y));
   supportShift=MoveTowards(supportShift,target,dt*2.8f);
  }
  braceBlend=MoveTowards(braceBlend,brace?1:0,dt*8);
  var shift=SmoothStep(0,1,braceBlend)*supportShift;
  if(brace)shift.y=Max(shift.y,tapeY+.095f-Min(hip.y,chest.y));
  hip+=shift;chest+=shift;
  Bone(0,hip,chest,.37f,.24f,f);
  if(supported){MuscleTone(q,tuck);return;}
  var neck=(chestDir+f*(.7f*tuck)).normalized;
  Bone(1,chest+chestDir*.02f,chest+neck*.276f,.226f,.22f,f);
  for(int j=0;j<2;j++){
   int sign=2*j-1,i=2+j*3;
   float split=lateral?0:sign*order*(1-tuck)*.25f;
   Vector3 Limb(float radians)=>f*Sin(radians)-u*Cos(radians);
   var a=hip+sign*.103f*r;
   var spread=lateral?sign*.13f*(1-tuck)*r:zero;
   var knee=a+.46f*(Limb(.39f+1.87f*tuck+split)+sign*r*.08f+spread).normalized;
   var ankle=knee+.46f*(Limb(-.39f+.23f*tuck+split)-sign*r*.12f+spread).normalized;
   var boot=q*Quaternion.Euler(32*tuck,0,0);
   if(prepare!=0&&vertical<0&&!brace){
    float ready=SmoothStep(0,1,InverseLerp(100,48,Abs(DeltaAngle(0,rotation))))*
      SmoothStep(0,1,InverseLerp(1.35f,.48f,center.y-tapeY));
    var ahead=yaw*forward;var outDir=yaw*right*sign;
    bool hookLeg=prepare<0&&sign==rear;
    Vector3 upper=hookLeg?down+outDir*.18f+ahead*.10f:ahead+outDir*.19f;
    Vector3 lower=hookLeg?-ahead+up*.22f-outDir*.74f:prepare<0?down-ahead*.29f:ahead+up*.12f;
    var bent=a+upper.normalized*.46f;
    var toe=bent+lower.normalized*.46f;
    knee=Lerp(knee,bent,ready);ankle=Lerp(ankle,toe,ready);
    boot=Quaternion.Slerp(boot,hookLeg?HookBoot(bent,toe):yaw*Quaternion.Euler(prepare<0?0:-81,0,0),ready);
   }
   Bone(i,a,knee,.155f,.166f,r);Bone(i+1,knee,ankle,.12f,.126f,r);
   var heel=ankle+boot*forward*.055f;
   Bone(i+2,heel-boot*up*.09f,heel+boot*up*.012f,.138f,.277f,boot*forward);
   var shoulder=chest-chestDir*.082f+r*sign*.204f;
   var reach=r*sign+u*(.28f-lean*sign);
   var elbow=shoulder+.317f*Lerp(reach,f*.75f-u*.74f+r*sign*.2f,tuck).normalized;
   var hand=elbow+.32f*Lerp(reach+u*.32f,knee-elbow+r*sign*.13f,tuck).normalized;
   Bone(8+j*2,shoulder,elbow,.134f,.134f,f);
   Bone(9+j*2,elbow,hand,.095f,.095f,f);
  }
  BlendUnfold(center,dt);
  EndAirBlend();
  if(brace)CatchShoulder(vertical);
 }
}
