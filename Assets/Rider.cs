using UnityEngine;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Park;
public partial class Rider {
 const string shirt="ff561c",pants="182942",skin="e39a66";
 Transform[] bones=new Transform[15];
 Vector3[] joints=new Vector3[15];
 Rigidbody[] rb=new Rigidbody[15];
 int[] parents={-1,0,0,2,3,0,5,6,0,8,0,10,0,0,0};

 public Vector3 Center=>bones[0].position;
 public Vector3 TorsoUp=>bones[0].up;
 public void Show(bool visible){for(int i=0;i<12;i++)bones[i].gameObject.SetActive(visible);}
 public Rider(string jersey=null){
  for(int i=0;i<15;i++){
   string color=i==0?shirt:i==1||i==9||i==11?skin:i==4||i==7?"16727c":i==8||i==10?shirt:pants;
   bones[i]=Shape("Rider "+i,color==shirt&&jersey!=null?jersey:color,zero,one,PrimitiveType.Cube,true);
   rb[i]=bones[i].gameObject.AddComponent<Rigidbody>();rb[i].isKinematic=true;
   rb[i].mass=i==0?22:i==2||i==5?8:3;
  }
  Dress();
  for(int i=12;i<15;i++){Object.Destroy(rb[i]);bones[i].gameObject.SetActive(false);}
 }
 readonly Vector3[] bends=new Vector3[2];
 readonly Vector3[] soles=new Vector3[2];
 float kneeBlend,visualArms,visualControl;
 bool posed;
 public Vector3 HookKnee(int side)=>joints[side<0?3:6];
 public float KneeGap(int side)=>Abs(joints[side<0?3:6].x-Center.x);
 public float HookLength(int side){int i=side<0?2:5;return Max(bones[i].localScale.y,bones[i+1].localScale.y);}
 public Vector3 HookAnkle(int side)=>joints[side<0?4:7]+bones[side<0?4:7].up*.09f-bones[side<0?4:7].forward*.055f;
 public bool loose {get;private set;}
 public void Snap(){standing=0;gather=braceBlend=0;posed=false;kneeBlend=0;}
 void Bone(int i,Vector3 a,Vector3 b,float w,float d,Vector3 front){
  var t=bones[i];joints[i]=a;t.position=(a+b)*.5f;
  Vector3 axis=(b-a).normalized;
  Vector3 facing=ProjectOnPlane(front,axis);
  if(facing.sqrMagnitude<.01f)facing=ProjectOnPlane(t.forward,axis);
  if(axis.sqrMagnitude>.5f&&facing.sqrMagnitude>.0001f)t.rotation=Quaternion.LookRotation(facing,axis);
  t.localScale=new Vector3(w,Max(.04f,Distance(a,b)),d);
 }
 public float pumping,sideReach;
 public int hookSide=-1;
 public Webbing tape;
 public readonly Webbing flightPlane=new Webbing();
 public static float ChestFlex(float t)=>Lerp(1.90f,.20f,Pow(Clamp01(t),1.45f));
 public bool fromKnee; public float chill,hook,order;
 public float dual,looseFoot;
 // Shoe upper faces the shin, sole faces away from the leg.
 static Quaternion HookBoot(Vector3 knee,Vector3 ankle){
  Vector3 shin=(knee-ankle).normalized;
  return Quaternion.LookRotation(ProjectOnPlane(down,shin)-shin*.22f,shin);
 }
 // The first contact is across the shin, knee wide and toes just past
 // the opposite edge. Only turn the shin lengthwise as the torso rolls up.
 void BackShin(Vector3 hip,Vector3 ahead,Vector3 outside,float roll,out Vector3 knee,out Vector3 ankle){
  float turn=SmoothStep(0,1,roll);
  float width=Lerp(.333f,.173f,turn*turn);
  float along=Lerp(.694f,.04f,turn);
  var rail=tape.Surface(tape.s+ahead.z*along);
  var target=rail+outside*width+up*(tape.clearance+Lerp(.073f,.028f,turn));
  // The hip moves forward first. Keep the knee ahead on the rail until
  // the pelvis is high enough for the shin to turn under it.
  float projection=Dot(target-hip,ahead);
  float radial=ProjectOnPlane(target-hip,ahead).sqrMagnitude;
  float reach=Sqrt(Max(0,.2116f-radial));
  target+=ahead*(Max(0,reach-projection)*(1-SmoothStep(0,1,InverseLerp(.64f,1,roll))));
  knee=hip+ClampMagnitude(target-hip,.46f);
  float far=Lerp(.11f,.148f,turn);
  float across=Dot(knee-rail,outside)+far;
  float drop=Lerp(.086f,.123f,turn)+rail.y+tape.clearance-knee.y;
  float trail=Sqrt(Max(.0025f,.2116f-across*across-drop*drop));
  ankle=tape.Surface(knee.z-tape.z-ahead.z*trail)-outside*far+
        up*(tape.clearance+Lerp(.086f,.123f,turn));
  ankle=knee+ClampMagnitude(ankle-knee,.46f);
 }
 public void Pose(Vector3 hip,Quaternion yaw,float tilt,float pitch,float arms,Vector3 leftFoot,Vector3 rightFoot,float kneel,float control=0,float lean=0,float gait=0,float lay=0,float seat=0,float foldOver=0,bool onLine=false,float simDt=0,float hanging=0,int edgeSide=0){
  if(supported&&onLine&&tape!=null)ReleaseShoulder(new Vector3(tape.riderX,tape.body,tape.z+tape.s));
  else if(supported)Reset();
  if(gather<=0)BeginAirBlend(false);else airRig=false;
  float dt=simDt>0?simDt:Time.deltaTime;
  float ease=posed?1-Exp(-32*dt):1;
  visualArms=Lerp(visualArms,arms,ease);arms=visualArms;
  visualControl=Lerp(visualControl,control,ease);control=visualControl;
  kneeBlend=MoveTowards(kneeBlend,kneel,dt*3.7f);
  kneel=SmoothStep(0,1,onLine?kneel:kneeBlend);
  var f=yaw*forward;var r=yaw*right;
  float bed=Abs(lay),longPose=Max(seat,bed);
  float bend=Lerp(Atan(pitch)*Rad2Deg,68f,foldOver);
  bend=Lerp(bend,Sign(lay)*89,bed);
  var trunk=yaw*Quaternion.Euler(bend,0,0);
  Vector3 facing=trunk*forward;
  var u=(trunk*up+right*tilt*(1-longPose)).normalized;
  float back=onLine?Max(0,-lay):0;
  var chest=hip+u*.54f;
  Bone(0,hip,chest,.37f,.24f,facing);
  Bone(1,chest+u*.02f,chest+u*.29f+up*(.083f*bed+.043f*foldOver),.226f,.22f,facing);
  for(int j=0;j<2;j++){
   int sign=2*j-1,i=2+3*j;
   Vector3 sole=j==0?leftFoot:rightFoot;
   // Smooth the position relative to the hips, keeping the shared bounce.
   soles[j]=Lerp(soles[j],sole-hip,ease);
   sole=hip+soles[j];

   Vector3 a=hip+sign*.102f*r,b=sole+up*.086f;
   // The flexion plane follows the hip axis through a horizontal thigh.
   // With an almost sideways leg, retain the last valid direction.
   Vector3 axis=(a-b).normalized;
   Vector3 pole=Cross(r,axis);
   Vector3 prior=ProjectOnPlane(bends[j],axis);
   if(pole.sqrMagnitude<.045f) pole=prior.sqrMagnitude>.01f?prior:f;
   pole=(pole.normalized+ProjectOnPlane(sign*r,axis)*.19f).normalized;
   if(posed&&prior.sqrMagnitude>.01f)
    pole=RotateTowards(prior.normalized,pole,dt*10,0);
   bends[j]=pole;
   float span=(a-b).magnitude;
   float fold=Sqrt(Max(.0016f,.2116f-span*span*.25f));
   Vector3 knee=(a+b)*.5f+pole*fold;
   if(onLine){
    Vector3 mid=(a+b)*.5f;
    Vector3 seatKnee=mid+up*Lerp(.308f,.032f,Max(foldOver,bed))+r*sign*.055f;
    knee=Lerp(knee,seatKnee,longPose);
    // Prevent either shin dropping through the tape during the roll.
    if(longPose>.05f)knee.y=Max(knee.y,Min(hip.y,b.y)-.014f);
    float clearance=Dot(knee-hip,r)*sign;
    if(clearance<.089f)knee+=sign*r*(.089f-clearance);
   }
   Quaternion shoe=Quaternion.Slerp(yaw,yaw*Quaternion.Euler(lay>0?135:-81,0,0),longPose);
   if(tape!=null&&onLine){
    float swing=Clamp(control*1.35f-lean*.72f,-1,1);
    Vector3 axisF=Dot(f,forward)<0?-forward:forward;
    Vector3 axisR=Cross(up,axisF);
    var baseRot=Quaternion.LookRotation(axisF);
    if(fromKnee&&bed>0&&bed<1)kneel=1; if(kneel>0){
     bool anchored=sign==hookSide;
     float tuck=kneel*(anchored?1:dual);
     float lift=anchored?0:looseFoot;
     float across=Abs(f.x);
     Vector3 center=tape.Point+up*tape.clearance;
     // Preserve world order and side through both halves of the turn.
     float edge=-order;
     Vector3 spread=forward*(sign*order*dual*.161f);
     Vector3 bent=center+right*edge*(.173f+.043f*across)+forward*f.z*.04f
       +up*(.028f-.085f*across)+spread;
     Vector3 ankle=center-right*edge*(.148f+.052f*across)-forward*f.z*.296f
       +up*(.123f-.052f*across)+spread;
     b=Lerp(b,ankle,tuck);
     knee=Lerp(knee,bent,tuck);
     shoe=Quaternion.Slerp(shoe,HookBoot(bent,ankle),tuck);
     b+=(up*(.26f+.125f*pumping)+r*sign*.15f)*lift;knee+=(up*.09f+r*sign*.09f)*lift;
    }
    // Stage the free foot outside the hip before extending to the torso pose.
    // Use a stable bend plane in both directions, even when ankle passes hip.
    bool roll=bed>0&&bed<1;
    if(roll&&sign!=hookSide&&fromKnee){
     Vector3 footStart=tape.Surface(tape.s+axisF.z*Lerp(.23f,.32f,kneel))+up*(.086f+tape.clearance);
     var anchor=a+axisR*sign*.08f;
     var delta=footStart-anchor;
     var bendDir=ProjectOnPlane(axisF+up*.48f+axisR*sign*.25f,delta).normalized;
     knee=anchor+delta*.5f+bendDir*Sqrt(Max(.002f,.2116f-delta.sqrMagnitude*.25f));
     b=footStart;
     shoe=baseRot;
    }
    if(back>0){
     float flex=Max(0,-pumping);
     float thigh=.21f-.16f*Max(0,pumping)-.45f*flex;
     Vector3 Lift(float radians)=>(up*Cos(radians)+right*swing*.32f+axisR*sign*.105f+f*Sin(radians)).normalized;
     Vector3 k=a+Lift(thigh)*.45f;
     Vector3 end=k+Lift(thigh+.16f+1.53f*flex)*.45f;
     Quaternion boot=Quaternion.LookRotation(Cross(r,k-end),k-end);
     float caught=sign==hookSide?hook:0;
     var outside=axisR*sign;
     BackShin(a,axisF,outside,0,out var lockK,out var lockEnd);
     var heel=tape.Surface(tape.s+f.z*(sign<0?1.024f:1.223f))+up*(.113f+tape.clearance);
     var restKnee=(a+heel)*.5f+up*(sign<0?.181f:.045f)+r*sign*.06f;
     if(caught>0){
      // Swing the whole leg out first. Sweep the heel round the outside of
      // the knee and only bring it across once the thigh is already open.
      float t=SmoothStep(0,1,caught);
      float heelTime=SmoothStep(0,1,InverseLerp(.12f,1,caught));
      var open=outside*.84f+axisF*.38f+up*.32f;
      var sweep=axisF*.94f+outside*1.09f+up*.42f;
      Vector3 Arc(Vector3 start,Vector3 mid,Vector3 finish,float u){
       return Lerp(Lerp(start,mid,u),Lerp(mid,finish,u),u).normalized;
      }
      var femur=Arc((k-a).normalized,open,(lockK-a).normalized,t);
      var shin=Slerp(Slerp((end-k).normalized,sweep.normalized,heelTime),
                     Slerp(sweep.normalized,(lockEnd-lockK).normalized,heelTime),heelTime);
      k=a+femur*Lerp(.45f,Distance(a,lockK),t);
      end=k+shin*Lerp(.45f,Distance(lockK,lockEnd),heelTime);
      boot=Quaternion.Slerp(boot,HookBoot(lockK,lockEnd),heelTime);
      // Keep the sole on the distal side of the moving shin throughout.
      boot=Quaternion.FromToRotation(boot*up,-shin)*boot;
     }
     k=Lerp(k,restKnee,chill);end=Lerp(end,heel,chill);
     boot=Quaternion.Slerp(boot,baseRot*Quaternion.Euler(-81,0,0),chill);
     knee=Lerp(knee,k,back);b=Lerp(b,end,back);
     shoe=Quaternion.Slerp(shoe,boot,back);
    }
    if(lay>0){
     Vector3 k,end;
     Quaternion boot;
     if(sign==hookSide){
      k=tape.Surface(tape.s-axisF.z*.73f)+axisR*sign*.137f+up*(.082f+tape.clearance);
      end=tape.Surface(tape.s-axisF.z*1.09f)-axisR*sign*.122f+up*(.118f+tape.clearance);
      boot=HookBoot(k,end);
     }else{
      Vector3 stretch=(-f+r*sign*.31f+up*(.23f+sign*swing*axisF.z*.48f+pumping*.92f)).normalized;
      k=a+stretch*.45f;end=k+(stretch+up*.23f).normalized*.45f;
      end.y=Max(.21f,end.y);k.y=Max(.11f,k.y);
      boot=yaw*Quaternion.Euler(130+swing*axisF.z*29,0,0);
     }
     knee=Lerp(knee,k,lay);b=Lerp(b,end,lay);shoe=Quaternion.Slerp(shoe,boot,lay);
    }
   }
   if(onLine&&fromKnee&&bed>0&&bed<1){
    float arc=Sin(PI*bed);
    Vector3 outside=r*sign;
    if(sign!=hookSide){
     // Follow a continuous flexion arc. The shin trails the thigh when
     // kicking back, and unfolds forwards when rolling onto the back.
     float progress=SmoothStep(0,1,bed);
     float upper=lay>0?Lerp(1.37f,-1.81f,progress):Lerp(1.37f,2.93f,progress);
     // Interpolate knee flexion independently of the sweeping thigh.
     float lower=lay>0?upper-ChestFlex(bed):Lerp(-.53f,2.77f,progress);
     lower=Min(lower,upper-.12f);
     Vector3 Segment(float radians,float width)=>
      (f*Sin(radians)+down*Cos(radians)+outside*width).normalized*.455f;
     Vector3 guided=a+Segment(upper,.42f*arc);
     Vector3 end=guided+Segment(lower,.17f*arc);
     if(lay<0){
      // Leave the forward foot planted until the knee starts to open.
      float lift=SmoothStep(0,1,InverseLerp(.16f,.59f,bed));
      var planted=tape.Surface(tape.s+Sign(f.z)*.32f)+up*(.086f+tape.clearance);
      end=Lerp(planted,end,lift);
      end.y=Max(end.y,tape.Surface(end.z-tape.z).y+.086f+tape.clearance);
      var spanDir=end-a;
      var sidePole=ProjectOnPlane(f+up*.84f+outside*.29f,spanDir).normalized;
      guided=Lerp((a+end)*.5f+sidePole*Sqrt(Max(.002f,.2116f-.25f*spanDir.sqrMagnitude)),guided,lift);
     }
     float use=SmoothStep(0,1,InverseLerp(0,.36f,arc));
     knee=Lerp(knee,guided,use);
     b=Lerp(b,end,use);
     knee+=outside*Max(0,.155f*arc-Dot(knee-hip,outside));
     b+=outside*Max(0,.235f*arc-Dot(b-hip,outside));
     knee.y=Max(knee.y,.085f);b.y=Max(b.y,.105f);
    }else if(lay<0){
     BackShin(a,forward*Sign(f.z),outside,1-bed,out knee,out b);
     shoe=HookBoot(knee,b);
    }else{
     knee+=outside*.085f*arc;
    }
   }
   if(onLine&&seat>0&&bed<1){
    float kick=seat*(1-bed)*pumping;
    b+=up*(kick>0?.28f:.06f)*kick;knee+=up*.115f*kick;
   }
   if(onLine&&hanging>0){
    // Open the thighs before lowering the shins. Reverse this arc on exit.
    bool split=edgeSide==0;
    float lift=Sin(PI*hanging);
    var outside=r*(split?sign:edgeSide);
    bool nearLeg=sign==-edgeSide;
    float kick=pumping;
    // Shoulders span the tape. The inside thigh crosses above it before the shin drops.
    // Specify the vertical component directly so both strokes give the same 2:1 travel.
    float rise=nearLeg?.055f+.15f*kick:-.311f+.30f*kick;
    var thigh=split?(f*.58f+outside*.27f+up*(-.73f+kick*.54f+control*sign*.11f)).normalized:
     (f*.38f+outside*(nearLeg?.24f:.16f)).normalized*Sqrt(1-rise*rise)+up*rise;
    var shin=split?(-up+f*(-.35f+.46f*kick)-outside*.08f).normalized:
     (-up+f*(nearLeg?-.38f:-.22f)-outside*.026f).normalized;
    var k=a+.46f*thigh;
    var end=k+.46f*shin;
    end.y=Max(.115f,end.y);
    b=Lerp(b,end,hanging)+outside*.19f*lift;
    var rail=tape.Surface(b.z-tape.z);
    if(Abs(b.x-rail.x)<.115f)b.y=Max(b.y,rail.y+.10f);
    // Recover two constant-length segments around a continuous knee guide.
    var legSpan=b-a;
    var guide=Lerp(knee,k,hanging)+outside*.13f*lift;
    var poleDir=ProjectOnPlane(guide-a,legSpan);
    if(poleDir.sqrMagnitude<.0001f)poleDir=ProjectOnPlane(f+outside*.25f,legSpan);
    var solved=a+legSpan*.5f+poleDir.normalized*Sqrt(Max(0,.2116f-legSpan.sqrMagnitude*.25f));
    knee=Lerp(guide,solved,Min(1,4*hanging));
    shoe=Quaternion.Slerp(shoe,yaw*Quaternion.Euler(24-(split?18:nearLeg?7:14)*kick,split?sign*20:edgeSide*8,0),hanging);
   }
   if(onLine&&sign==hookSide&&(lay>0||kneel>0&&bed==0)){
    // Lift the shin off the rail if the pelvis outruns a travelling wave.
    float arc=fromKnee?Sin(PI*Clamp01(lay)):0;
    Vector3 hop=up*(.105f*arc+Max(0,a.y-knee.y-.405f));
    knee+=hop;b+=hop;
    knee=a+ClampMagnitude(knee-a,.46f);
    b=knee+ClampMagnitude(b-knee,.46f);
    if(lay>0)shoe=Quaternion.Slerp(shoe,HookBoot(knee,b),fromKnee?1:lay);
   }
   Bone(i,a,knee,.155f,.166f,r);Bone(i+1,knee,b,.12f,.126f,r);
   Vector3 toe=shoe*forward,normal=shoe*up;
   Bone(i+2,b-normal*.09f+toe*.055f,b+normal*.012f+toe*.055f,.138f,.277f,toe);
   var shoulder=chest-u*.082f+r*sign*.204f;
   float correction=Clamp(control*1.35f-lean*.74f,-1.12f,1.12f);
   float angle=Clamp(arms-correction*sign*Cos(yaw.eulerAngles.y*Deg2Rad),-1.48f,1.45f);
   Vector3 elbow=shoulder+f*sign*gait*.13f+.317f*(r*sign*Cos(angle)+up*Sin(angle));
   Vector3 hand=elbow+.32f*(r*sign*Cos(angle+.42f)+up*Sin(angle+.42f))+f*(.085f+sign*gait*.13f);
   Vector3 reach=shoulder+u*.30f+r*sign*.15f;
   elbow=Lerp(elbow,reach,foldOver);
   hand=Lerp(hand,reach+u*.30f-up*.083f,foldOver);
   elbow=Lerp(elbow,shoulder+r*sign*.29f+up*.073f,bed);
   hand=Lerp(hand,shoulder+r*sign*.53f+up*.095f+u*.19f,bed);
   if(onLine&&back>0){
    Vector3 downArm=(r*sign*.73f+down*(.93f+sign*correction*Sign(f.z))).normalized;
    Vector3 lower=shoulder+downArm*.305f;
    Vector3 palm=lower+(downArm+f*.34f).normalized*.31f;
    lower.y=Max(.105f,lower.y);palm.y=Max(.062f,palm.y);
    lower=Lerp(lower,shoulder+r*sign*.14f-u*.23f-up*.06f,chill);
    palm=Lerp(palm,shoulder+r*sign*.10f-u*.52f-up*.04f,chill);
    elbow=Lerp(elbow,lower,back);hand=Lerp(hand,palm,back);
   }
   if(onLine&&lay>0){
    bool free=sign==hookSide;
    Vector3 reachArm=free?(r*sign+up*correction*(sign*.77f*Sign(f.z))+f*.14f).normalized:(f*.54f+r*sign+up*.15f).normalized;
    Vector3 elbowGoal=shoulder+reachArm*.31f;
    Vector3 handGoal=elbowGoal+(free?(reachArm+up*.17f):(-r*sign+f*.52f+down*.35f)).normalized*.315f;
    if(!free){
     handGoal=tape.Surface(tape.s+Sign(f.z)*.39f)+up*(.04f+tape.clearance);
     elbowGoal=shoulder+f*.19f+r*sign*.215f+up*.09f;
    }
    elbowGoal.y=Max(.09f,elbowGoal.y);handGoal.y=Max(.07f,handGoal.y);
    elbow=Lerp(elbow,elbowGoal,lay);hand=Lerp(hand,handGoal,lay);
   }
   if(onLine){
    float sweep=sideReach*(1-bed);
    float freeArm=lay>0&&sign!=hookSide?0:bed;
    float lift=freeArm*pumping;
    Vector3 motion=f*(sweep*.39f)+up*(lift*.52f+foldOver*pumping*.26f);
    Vector3 fore=hand-elbow;
    elbow=shoulder+(elbow-shoulder+motion*.55f).normalized*.32f;
    hand=elbow+(fore+motion*.65f).normalized*.33f;
    elbow.y=Max(.075f,elbow.y);hand.y=Max(.06f,hand.y);
   }
   if(onLine&&fromKnee&&bed>0&&bed<1){
    float arc=Sin(PI*bed);
    Vector3 outside=sign*r;
    elbow+=outside*Max(0,.45f*arc-Dot(elbow-chest,outside));
    hand+=outside*Max(0,.56f*arc-Dot(hand-chest,outside));
   }
   Bone(8+2*j,shoulder,elbow,.134f,.134f,facing);
   Bone(9+2*j,elbow,hand,.095f,.095f,facing);
  }
  EndAirBlend();
  if(!onLine)BlendStanding();
  else if(gather>0&&tape!=null)BlendUnfold(new Vector3(tape.riderX,tape.body,tape.z+tape.s),dt);
  posed=true;
  Bone(12,hip+u*.04f,hip+u*.088f,.38f,.25f,f);
  Bone(13,chest-u*.13f-u*.21f-f*.124f,chest-u*.13f-f*.124f,.075f,.012f,f);
  Bone(14,chest-u*.21f-f*.124f,chest-u*.16f-f*.124f,.19f,.012f,f);
 }
 public void Fall(Vector3 velocity,float spinSpeed=0){
  if(supported){
   supported=false;rb[0].isKinematic=false;rb[0].linearVelocity=velocity;
   rb[0].angularVelocity=right*spinSpeed;
   for(int i=1;i<12;i++)rb[i].linearVelocity=velocity+Vector3.ClampMagnitude(rb[i].linearVelocity-velocity,2.5f);
   return;
  }
  if(loose)return;
  loose=true;
  Physics.SyncTransforms();
  for(int i=0;i<12;i++){
   for(int j=0;j<i;j++)Physics.IgnoreCollision(bones[i].GetComponent<Collider>(),bones[j].GetComponent<Collider>());
   rb[i].angularDamping=i==0?.8f:2.8f;
   rb[i].maxAngularVelocity=i==0?7:8;
   rb[i].maxDepenetrationVelocity=2.5f;
   rb[i].isKinematic=false;rb[i].linearVelocity=velocity+Cross(right*spinSpeed,bones[i].position-Center);
   rb[i].angularVelocity=right*spinSpeed;
   if(i==0)continue;
   var joint=bones[i].gameObject.AddComponent<CharacterJoint>();
   joint.anchor=bones[i].InverseTransformPoint(joints[i]);joint.connectedBody=rb[parents[i]];
   joint.enableProjection=true;
   joint.projectionDistance=.035f;
   joint.swingLimitSpring=new SoftJointLimitSpring{spring=15,damper=2.2f};
   joint.twistLimitSpring=new SoftJointLimitSpring{spring=12,damper=1.8f};
  }
  for(int i=12;i<15;i++)bones[i].SetParent(bones[0],true);
 }
 public void Reset(){
  supported=false;gather=0;loose=false;Snap();haveRig=false;rigMix=0;
  for(int i=0;i<12;i++){
   rb[i].isKinematic=true;
   if(i>0)Object.Destroy(bones[i].GetComponent<CharacterJoint>());
  }
  for(int i=12;i<15;i++)bones[i].SetParent(null,true);
 }
}
