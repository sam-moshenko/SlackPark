using UnityEngine;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static UnityEngine.Input;
public partial class Park {
#if UNITY_WEBGL && !UNITY_EDITOR
 [System.Runtime.InteropServices.DllImport("__Internal")] static extern float ParkSwipe();
#endif
 Camera cam; Rider rider;
 Webbing line,near,last;
 Vector3 pos=new(.65f,0,-4.65f),focus;
 float yaw,orbit,zoom=4,groundV,walk,angle,angular,mouse,pitch,pose,arm,turn,fallTime,recover,step,anchor,startS,travel,viewPitch=8;
 int foot,stance;bool flipped,help=true,paused;
 bool testMode,idleTest; int ticks; float testSign;
 bool falling=>fallTime>0;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Launch(){
  if(!FindAnyObjectByType<Park>())new GameObject("Park").AddComponent<Park>();
 }
 void Start(){
  Application.targetFrameRate=120;Time.fixedDeltaTime=1f/120;
  cam=Camera.main;
  if(!cam)cam=new GameObject("Follow").AddComponent<Camera>();
  cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Tint("7eccea");cam.fieldOfView=55;cam.nearClipPlane=.04f;
  Landscape(); Sky(); rider=new Rider();focus=pos+up;
  testMode=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-parkTest")>=0;
  postcards=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-postcards")>=0;
  string[] args=System.Environment.GetCommandLineArgs();
  if(System.Array.IndexOf(args,"-settingsCheck")>=0){
   SetupPartners();checkingSpin=true;CheckSettings(System.Array.IndexOf(args,"-read")>=0);return;
  }
  if(System.Array.IndexOf(args,"-jumpCheck")>=0){SetupPartners();checkingSpin=true;CheckJumps();return;}
  if(System.Array.IndexOf(args,"-hangCheck")>=0){SetupPartners();checkingSpin=true;HangCheck();return;}
  if(System.Array.IndexOf(args,"-flipCheck")>=0){SetupPartners();checkingSpin=true;StartCoroutine(FlipCheck());return;}
  if(System.Array.IndexOf(args,"-soundCheck")>=0){
   SetupPartners();InitSound();StartCoroutine(CheckSound());return;
  }
  if(System.Array.IndexOf(args,"-audioCheck")>=0){
   SetupPartners();roomTest=true;StartCoroutine(CheckAudio());return;
  }
  if(!postcards&&!testMode&&System.Array.IndexOf(args,"-poseCheck")<0&&System.Array.IndexOf(args,"-duelCheck")<0&&System.Array.IndexOf(args,"-coopCheck")<0){
   SetupTeam();StartRoomTest(args);if(!roomTest){liveOptions=true;ReadOptions(SettingsPaths());InitSound();if(Application.platform!=RuntimePlatform.WebGLPlayer)Cursor.lockState=CursorLockMode.Locked;}return;
  }
  SetupPartners();
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-poseCheck")>=0){PoseCheck();return;}
  duelCheck=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-duelCheck")>=0;
  if(duelCheck){Application.runInBackground=true;Time.timeScale=2;Mount(lines[1],1.7f);angle=0;return;}
  if(testMode)TogglePartners();
  coopCheck=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-coopCheck")>=0;
  if(coopCheck){Application.runInBackground=true;Time.timeScale=3;Mount(lines[11],8);angle=0;return;}
  if(postcards)Application.runInBackground=true;
  else if(testMode){Application.runInBackground=true; Mount(lines[7],7.5f); idleTest=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-idle")>=0; testSign=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-left")>=0?-1:1; angle=.42f*testSign; angular=.32f*testSign; Debug.Log("Park test started");}
  else Cursor.lockState=CursorLockMode.Locked;
 }
 int facingSign=1;
 int Approach(Webbing l){
  float delta=pos.z-l.z-l.length*.5f;
  return Abs(delta)<.35f?(Cos(orbit*Deg2Rad)<0?-1:1):delta>0?-1:1;
 }
 void Mount(Webbing l,float s,int facing=1){
  facingSign=facing;
  if(rider.loose)rider.Reset();
  ClearLaunch();ClearSpin();
  if(line!=null)line.Release();
  rider.Snap();ResetPose();
  last=line=l;mountId=(mountId+1)%256;
  if(rooms&&!InRound)foreach(var v in visitors)if(v.source==l&&Abs(v.body.s-s)<1.35f){
   float spot=FindSpot(l,s,-1);if(spot>=0)s=spot;
  }
  pumpMemory=0;startS=s;if(rooms&&l.Occupied)l.BeginRide(s);else l.Mount(s,.23f);
  fallTime=recover=pose=arm=turn=step=anchor=pitch=angular=mouse=groundV=orbit=yaw=travel=0;
  yaw=FacingYaw;SetLineView();flight=impact=0;strapAt=Time.time+.4f;dropped=wasLoaded=false;
  TapeHit(.52f);stepHeld=0;sway=0;angle=.026f;foot=stance=0;flipped=false;pos=line.Point;
 }
 void Leave(Vector3 landing){
  if(rider.loose)rider.Reset();
  ClearLaunch();ClearSpin();
  if(line!=null)line.Release();
  line=null;pos=landing;pos.y=groundV=fallTime=0;recover=.67f;
 }
 float groundStride,groundCrouch;
 static void GroundPose(Rider avatar,Vector3 p,Quaternion rot,float a,float crouch,float rise){
  avatar.Pose(p+up*(.92f-.56f*rise-.33f*crouch),rot,0,.28f*rise,-1.41f,
   p+rot*(left*.136f+forward*a*.27f)+up*Max(0,a*.14f),
   p+rot*(right*.136f-forward*a*.27f)+up*Max(0,-a*.14f),0,0,0,a);
 }
 void Update(){
  if(checkingSpin)return;
  float swipeY=100;
#if UNITY_WEBGL && !UNITY_EDITOR
  swipeY=ParkSwipe();
#endif
  if(saveAfter>=0&&Time.unscaledTime>=saveAfter)FlushOptions();
  if(rooms){
   PollRoom();if(!roomTest)VoiceTick();paused=menu!=0&&!connected;
   if(roomTest){RoomTest();return;}
   if(GetKeyDown(KeyCode.Escape)||Application.platform==RuntimePlatform.WebGLPlayer&&GetKeyDown(KeyCode.Tab)){Menu(menu==0?1:0);return;}
   if(ContestInput())return;
   if(menu!=0&&!falling)return;
  }else if(GetKeyDown(KeyCode.Escape)){
   paused=!paused;Cursor.lockState=paused?CursorLockMode.None:CursorLockMode.Locked;
   Time.timeScale=paused?0:1;
  }
  if(paused)return;
  float dt=Time.deltaTime;

  if(GetKeyDown(KeyCode.H)){help=!help;ChangedOptions();}
  if(!InRound&&last!=null&&GetKeyDown(KeyCode.R))Mount(last,startS,facingSign);
  if(Application.platform==RuntimePlatform.WebGLPlayer&&GetMouseButtonDown(0))Cursor.lockState=CursorLockMode.Locked;
  float dx=testMode?0:GetAxisRaw("Mouse X"),dy=testMode?0:GetAxisRaw("Mouse Y");
  if(mouseScrollDelta.y!=0){zoom=Clamp(zoom-mouseScrollDelta.y*.32f,2.2f,8);ChangedOptions();}
  bool look=postcards||GetKey(KeyCode.LeftAlt)||GetKey(KeyCode.RightAlt);
  if(line==null||look){
   RotateCamera(dx,dy,look&&!postcards);
  }else{

   Correct(dx);
   float cap=Bed<.01f&&stance==0&&(GetKey(KeyCode.W)||GetKey(KeyCode.S))?.54f:5f;
   if(swipeY!=100){
    float drag=swipeY*(Flipping||falling||line.airborne||line.vy>.25f?9f:5f);
    if(falling)fallPull=Clamp(fallPull+drag*fallSign,0,5);
    else PitchInput(drag,cap);
   }else if(falling)fallPull=Clamp(fallPull+dy*.0185f*fallSign,0,5);
   else MousePitch(dy,cap);
  }
  if(falling){
   fallTime+=dt;
   if((fallTime>1.25f&&rider.Grounded)||fallTime>4f){
    Vector3 p=rider.Center;
    rider.StartStanding();
    Leave(p);recover=.83f;
   }
   return;
  }
  if(line==null){
   recover=Max(0,recover-dt);
   Vector3 v=Quaternion.Euler(0,orbit,0)*ClampMagnitude(new Vector3(GetAxisRaw("Horizontal"),0,GetAxisRaw("Vertical")),1);
   if(recover>0)v=zero;
   if(v.sqrMagnitude>.01f)yaw=LerpAngle(yaw,Atan2(v.x,v.z)*Rad2Deg,dt*13);
   if(recover<=0&&GetKeyDown(KeyCode.Space)&&pos.y<=0)groundV=4.6f;
   groundV-=9.81f*dt;pos+=dt*(v*(GetKey(KeyCode.LeftShift)?6:3)+up*groundV);
   if(pos.y<=0){if(groundV< -2.6f)PlayFx("land",.79f);pos.y=groundV=0;}
   pos.x=Clamp(pos.x,-37,37);pos.z=Clamp(pos.z,-8,35);
   near=null;float best=1.85f;
   foreach(var l in lines){
    float dist=l.Distance(pos);if(dist<best){best=dist;near=l;}
   }
   if(!InRound&&!AtBoard&&near!=null&&GetKeyDown(KeyCode.F)){Mount(near,near.At(pos.z),Approach(near));return;}
   int strideIndex=FloorToInt(walk/PI);
   bool sprint=GetKey(KeyCode.LeftShift);
   walk+=dt*(sprint?14:10)*v.magnitude;
   if(pos.y<=0&&FloorToInt(walk/PI)!=strideIndex)
    PlayFx(strideIndex%2==0?"grass1":"grass2",sprint?.84f:.57f,1+.085f*Sin(walk*2.68f));
   var stride=Quaternion.Euler(0,yaw,0);
   groundStride=Sin(walk)*v.magnitude;
   groundCrouch=GetKey(KeyCode.LeftControl)?1:0;
   GroundPose(rider,pos,stride,groundStride,groundCrouch,recover);
   return;
  }
  if(GetKeyDown(KeyCode.F)){if(InRound&&game==1){Retire();return;}Leave(pos+right*.92f);return;}
  if(Flipping){
   if(shoulder&&GetKeyDown(KeyCode.Space))retrySpin=true;
   if(GetKeyDown(KeyCode.E))SelectAirSeat(2);
   if(GetKeyDown(KeyCode.Q))SelectAirSeat(1);
   return;
  }
  if(queued>0&&!GetKey(KeyCode.W)&&!GetKey(KeyCode.S)&&line.vy>0&&fallDir==0&&stance==0&&foot==0&&(Exposure<.24f||Crosswise)){Capture().Render(rider,line);return;}
  if(GetKeyDown(KeyCode.Q))ChangeStance(1);
  if(GetKeyDown(KeyCode.E))ChangeStance(2);


  int key=GetKey(KeyCode.W)?1:GetKey(KeyCode.S)?-1:0;
  float horizontal=GetAxisRaw("Horizontal");
  SeatKeys(dt,ref key,ref horizontal);
  OnTape(dt,key,horizontal);
 }
 void Correct(float dx){mouse=Clamp(mouse+dx*.095f,-1,1);}
 bool coopCheck,duelCheck,observedFall;
 void FixedUpdate(){
  if(checkingSpin)return;
  if(duelCheck){
   ticks++;
   if(ticks==490){
    observedFall=line!=null&&line.knocked&&rivals[1].loose;
    Debug.Log("Duel ragdoll "+observedFall);Mount(lines[1],1.7f);
   }
   if(ticks==560){
    bool ok=observedFall&&!rivals[1].loose&&!line.knocked&&line.buddyForce>0;
    Debug.Log("Duel rematch "+ok);Application.Quit(ok?0:1);
   }
  }
  if(coopCheck){
   ticks++;
   if(ticks%120==0)Debug.Log($"Rival {ticks} tilt={angle:F3} jumps={lines[11].jumps} fell={falling||line==null}");
   if(ticks==1440){TogglePartners();Mount(lines[11],8);}
   if(ticks==1500)TogglePartners();
   if(ticks==1800)Application.Quit(line!=null&&line.level==3&&!float.IsNaN(line.body)?0:1);
  }
  if(testMode){
   ticks++;
   if(ticks>=25&&ticks<37&&!idleTest)Correct(-.72f*testSign);
   if(ticks%30==0)Debug.Log($"balance tick={ticks} lean={angle:F3} angular={angular:F3} arms={mouse:F3} falling={falling}");
   if(ticks==480)Application.Quit((idleTest?line==null||falling:line!=null&&!falling&&Abs(angle)<.2f)?0:1);
  }
  if(paused)return;
  if(rooms){ContestTick(Time.fixedDeltaTime);TeamStep(Time.fixedDeltaTime);}
  else foreach(var l in lines)if(l.ringing)l.Ring(Time.fixedDeltaTime);
  if(falling){
   fallTuck=MoveTowards(fallTuck,AirModel.Target(fallPull),Time.fixedDeltaTime*3.4f);
   rider.MuscleTone(rider.BodyFrame,fallTuck);
   if(grazing)grazing=fallTime<.6f&&rider.RollOff(line);
   return;
  }
  if(line==null)return;
  line.returnSpeed=4f*(InRound?cupAssist:recenter);
  float dt=Time.fixedDeltaTime;
  bool tall=GetKey(KeyCode.Space),low=GetKey(KeyCode.LeftControl)||Application.platform==RuntimePlatform.WebGLPlayer&&GetKey(KeyCode.LeftShift);
  if(postcards&&frames>=1375&&frames<1500)low=true;
  if(menu!=0)tall=low=false;
  if(roomTest&&testIndex==5){low=Time.time%.96f<.48f;tall=!low;}else if(roomTest&&!cupTest&&roomFrames==0){low=guest&&Time.time%1<.4f;tall=guest&&!low;}
  if(duelCheck&&ticks<490){low=ticks%100<50;tall=!low;}
  if(InRound&&phase==1){angle=angular=mouse=0;return;}
  if(!AdvanceJump(dt))return;
  SampleLaunch(dt);
  HangTick(dt,tall);
  if(TrySpin(dt)){
   if(GetKey(KeyCode.E))SelectAirSeat(2);
   if(GetKey(KeyCode.Q))SelectAirSeat(1);
  }
  if(!Flipping)Pump(tall,low,dt);
  arm=MoveTowards(arm,tall?1.17f:low?-.75f:-.13f,dt*5);
  float risk=(foot==0?1:1.32f)*(1+pose);
  float speedFactor=testMode||duelCheck||coopCheck?1:InRound?cupLoss:loss;
  float gravity=risk*(2.45f+1.8f*Abs(angle))*speedFactor;
  float time=InRound?roundClock:Time.time;
  float noise=(testMode||duelCheck||coopCheck?.22f:InRound?cupGust:gust)*(.23f*Sin(time*2.17f)+.14f*Sin(time*5.31f)+.10f*Sin(time*.89f));
  float catching=1-SmoothStep(0,1,InverseLerp(.08f,.38f,Abs(angle)));
  float damping=(3.1f+catching*3.2f)/Sqrt(speedFactor);
  float torque=mouse*(6f+15f*Clamp01(-Sign(angle)*Sign(mouse)*Abs(angle)*2));
  if(Abs(mouse)<.1f && Abs(angle)<.065f)torque*=.5f;
  // Moving support under the feet changes lean. Filter fast vibrations.
  sway=Lerp(sway,line.airborne||(!rooms&&!coop)||line.knocked?0:Clamp(line.vx,-1.6f,1.6f),dt*18);
  // Scale the corrective moment by the limbs free to counterbalance.
  float supportGain=lay>0?.82f:backMode==1?.89f:backMode==2?.67f:1.14f;
  torque*=Lerp(1,supportGain,Bed);
  torque=Lerp(torque,sideReach*Sign(Sin(turn*Deg2Rad))*8.4f,Exposure*(1-Bed));
  angular+=(gravity*angle+noise+torque-damping*angular-facingSign*(line.side*1.4f+sway*5.8f))*dt;
  if(angle*(angle+angular*dt)<0)mouse*=.3f;
  angle+=angular*dt;
  mouse*=Exp(-dt*3.6f);
  if(Flipping){SpinPhysics(dt,tall,low);return;}
  line.Stance(foot*facingSign,travel,Bed>.36f?2:stance,dt,Crosswise);
  StepRider(dt,.8425f+pose,angle*facingSign,lay>.3f?6f:2.1f);
  if(line.missed){LoseBalance();return;}
  if(Abs(angle)<=.83f)TapeSound(dt);
  pos=line.Point;line.Draw();
  if(Abs(angle)>.83f)LoseBalance();
 }
 void LateUpdate(){
  SoundTick();
  Drift();
  if(rooms)DrawTeam();else AnimatePartners();
  Vector3 target=falling?rider.Center:line!=null?new Vector3(line.riderX,line.body+.18f,pos.z):pos+up;
  focus=Lerp(focus,target,1-Exp(-10*Time.deltaTime));
  var q=Quaternion.Euler(viewPitch,orbit,0);
  float shoulder=coop&&line!=null?Min(1.42f,zoom*.35f):.44f;
  cam.transform.SetPositionAndRotation(focus-q*forward*zoom+q*right*shoulder,q*Quaternion.Euler(0,-Atan(shoulder/zoom)*Rad2Deg*.78f,0));
  if(postcards)Postcards();
 }
 
 float pumpMemory;
 void Pump(bool tall,bool low,float dt){
  pumpMemory=tall||low?.7f:Max(0,pumpMemory-dt);
  stroke=MoveTowards(stroke,tall?1:low?-1:0,dt*6.2f);
  float basePose=Lerp(tall?.065f:low?-.19f:0,-.39f,knee);
  float fall=SmoothStep(0,1,InverseLerp(.26f,.86f,lay));
  float compact=Max(seat,Bed);
  // Effective change of COM height from the free limb swing.
  float swing=Sin(stroke*1.32f);
  float limbTravel=Lerp(swing*(stroke>0?.095f:.26f),swing*(stroke>0?.18f:.055f),compact);
  float pump=tall?.059f:low?-.014f:0;
  float targetPose=Lerp(Lerp(basePose,-.68f,seat),-.666f,lay>0?fall:Bed);
  targetPose+=pump*compact+Lerp(limbTravel,swing*.136f,knee)+(tall?.04f:low?-.04f:0)*knee;
  if(entry&&snapped||unweight>0)targetPose=-.68f;
  pose=MoveTowards(pose,targetPose,dt*(line!=null&&line.SoftLanding?1f:lay>.26f?5:2.35f));
 }
}
