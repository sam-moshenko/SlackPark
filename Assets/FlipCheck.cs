using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
public partial class Park {
 bool checkingSpin;
 System.Collections.IEnumerator FlipCheck(){
  var old=Physics.simulationMode;
  Physics.simulationMode=SimulationMode.Script;
  int errors=0;
  const float dt=1f/120;
  void Check(bool ok,string name){
   Debug.Log("FreeFlip "+name+" "+(ok?"ok":"FAILED"));
   if(!ok)errors++;
  }
  bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-poseFrames")>=0;
  foreach(int view in new[]{1,-1})foreach(bool mirror in new[]{false,true}){
   var tape=lines[12];Mount(tape,10,view);angle=0;float maxRailError=0;
   flipped=mirror;swap=mirror?-1:1;recovery=2;
   if(film){orbit=-86;viewPitch=12;zoom=3.1f;}
   for(int i=0;i<480;i++){
    pitch=i<180?1.1f:i<284?0:i<396?-1.1f:0;
    Direct(0,0,dt);Pump(false,false,dt);
    tape.Stance(0,0,Bed>.36f?2:stance,dt);
    tape.Step(dt,.8425f+pose,0,lay>.3f?6:2.1f);
    pos=tape.Point;tape.Draw();Capture().Render(rider,tape);
    if(lay<0&&stance==1&&hook>.99f){
     float edge=swap*view;
     var ankle=rider.HookAnkle(rear);
     var rail=tape.Surface(ankle.z-tape.z);
     float expected=Lerp(.148f,.11f,SmoothStep(0,1,-lay));
     maxRailError=Max(maxRailError,Abs((ankle.x-rail.x)*edge-expected));
    }
    if(i==179)Check(lay==1,"flow chest");
    if(i==280)Check(stance==1&&knee>.99f&&seat==0,"flow knee");
    if(i==394)Check(lay==-1&&hook>.99f&&backMode==1,"flow hook");
    if(i==479){
     Check(stance==1&&knee>.99f,"flow return");
     Check(maxRailError<.035f,$"ankle offset error {maxRailError:F3}");
    }
    if(film&&view==1&&!mirror&&((i>=177&&i<249&&(i-177)%6==0)||(i>=284&&i<344&&(i-284)%5==0))){
     focus=new Vector3(tape.riderX,tape.body+.17f,tape.z+tape.s);
     LateUpdate();pendingShot="flow"+i;RoomShot();yield return null;
    }
   }
  }
  foreach(int d in new[]{1,-1}){
   var l=lines[12];Mount(l,l.length*.5f,d);angle=0;
   stance=1;knee=1;
   CrookMotion(1,0,dt);
   Check(doubleK>0&&doubleK<.1f,"tap starts smoothly");
   for(int i=0;i<120;i++)CrookMotion(0,0,dt);
   Check(crook,"tap in");
   for(int i=0;i<210;i++)CrookMotion(0,-1,dt);
   Check(Abs(turn+180)<.02f,"pivot");
   for(int i=0;i<120;i++)CrookMotion(1,0,dt);
   Check(doubleK==0&&Abs(turn+180)<.02f,"tap out and hold");
   CrookMotion(0,0,dt);
   Mount(l,l.length*.5f,d);angle=0;
   foreach(var trial in new[]{(1f,36,AirModel.Chest,0),(4f,36,AirModel.Back,0),
     (4.5f,48,AirModel.Feet,1),(4.9f,84,AirModel.Feet,2),
     (3f,999,AirModel.Catch,0),(4.9f,999,AirModel.Catch,0),(3f,36,AirModel.Drop,0)}){
    var (pull,open,expected,turns)=trial;
    ClearSpin();spinDir=d;spinRate=AirModel.Takeoff(4);spinReach=.91f;
    PitchInput(d*pull,5);
    int result=0;
    for(int i=0;i<240;i++){
     if(i==open)PitchInput(-d*pull,5);
     RotateInAir(dt);
     float t=(i+1)*dt;
     if(.97f+4*t-4.905f*t*t<=spinReach){
      result=AirModel.Contact(spin,group,AirModel.Speed(spinRate,group),0,4-9.81f*t);
      break;
     }
    }
    Check(result==expected&&(turns==0||RoundToInt(spin/360)==turns),$"dir {d} pull {pull} release {open} degrees {spin:F1} result {result}");
    using(var buffer=new MemoryStream()){
     Capture().Write(new BinaryWriter(buffer));buffer.Position=0;
     var m=Motion.Read(new BinaryReader(buffer));
     Check(Abs(DeltaAngle(m.rotation,d*spin))<.02f&&Abs(m.tuck-group)<.006f,"wire");
    }
   }
   ClearSpin();
   Check(AirModel.Contact(90,0,110,0,1)!=AirModel.Chest,"no torso on ascent");
   Check(AirModel.Contact(270,0,310,0,-1)!=AirModel.Back,"fast roll");
   Check(AirModel.Contact(720,.55f,500,0,-2)==AirModel.Catch,"closed landing");
   Check(AirModel.Contact(305,0,160,.5f,-2)==AirModel.Drop,"lean");
   Check(AirModel.Rebound(.28f,2,900,.1f,1,.1f)&&!AirModel.Rebound(.28f,2,900,.1f,0,0)
    &&!AirModel.Rebound(.28f,2,900,.1f,1,.6f),"rescue window");
   // Pump the actual line. No prescribed airtime or forced contact.
   foreach(var trial in new[]{(165,1f,36,0,1),(165,3f,72,0,-1),(165,4f,72,1,0),(140,4.9f,78,2,0)}){
    var (period,pull,openAt,revs,bedSign)=trial;
    Mount(l,l.length*.5f,d);angle=0;yield return null;
    int flightStart=-1;float initial=0,prior=0;
    for(int i=0;i<1400;i++){
     bool tall=i>120&&i%period>=period/2;
     if(flightStart<0&&l.airborne&&l.vy>(revs==2?4.35f:1.8f)&&l.clearance>.033f){
      PitchInput(d*pull,5);if(TrySpin(dt)){flightStart=i;initial=l.vy;}
     }
     if(flightStart<0){Pump(tall,i>120&&!tall,dt);l.Stance(0,0,0,dt);l.Step(dt,.8425f+pose,0);continue;}
     if(i-flightStart==openAt)PitchInput(-d*pull,5);
     prior=spin;
     SpinPhysics(dt,false,false);
     if(!Flipping||shoulder)break;
    }
    Check(flightStart>=0&&!Flipping&&!falling&&lay==bedSign*d&&(revs==0||RoundToInt(prior/360)==revs),
     $"webbing dir {d} v {initial:F2} pre-contact {prior:F1} turns {revs} torso {lay}");
   }
   // Exercise actual webbing, skeletal support and rebound input, separate from the ballistic checks.
   foreach(var scenario in new[]{(2.6f,true,false),(2.6f,false,false),(3.5f,true,false),(3.5f,false,false),(2.6f,true,true)}){
    var (pull,attempt,extend)=scenario;
    float firstHit=0, firstTime=0;
    float releaseV=0,peakV=0,maxStep=0,maxRise=0,peakWork=0,totalWork=0;
    int framesAfter=0;
    Vector3 prev=default;
    void Measure(){
     var rel=rider.Center-Vector3.up*l.body;
     if(framesAfter>0)maxStep=Max(maxStep,Vector3.Distance(prev,rel));
     prev=rel;framesAfter++;peakV=Max(peakV,l.vy);maxRise=Max(maxRise,l.vy-releaseV);
     peakWork=Max(peakWork,l.Work);totalWork+=l.Work;
    }
    Mount(l,l.length*.5f,d);angle=0;yield return null;
    int jumpFrame=0;bool began=false,braced=false,released=false;
    for(int i=0;i<1400;i++){
     bool tall=i>120&&i%165>=82;
     if(!began&&l.airborne&&l.vy>1.8f&&l.clearance>.033f){
      MousePitch(d*pull/.0185f,5);began=TrySpin(dt);jumpFrame=i;
     }
     if(!began){
      Pump(tall,i>120&&!tall,dt);l.Stance(0,0,0,dt);l.Step(dt,.8425f+pose,0);continue;
     }
     if(shoulder){
      if(!braced)firstHit=spin;
      firstTime+=dt;
      braced|=rider.supported&&rider.loose;
      Physics.Simulate(dt);
      if(attempt&&braceTime>.20f&&steer>0)MousePitch(-d*12,5);
     }
     SpinPhysics(dt,extend&&released,false);
     if(!released&&secondChance)releaseV=l.vy;
     released|=secondChance;if(released)Measure();
     if(film&&!extend&&d==1&&attempt&&pull==2.6f&&((i-jumpFrame)%4==0||!Flipping)){
      if(!Flipping&&!falling)OnTape(dt,0,0);
      Debug.Log($"Film {i} {group:F2} {spin:F0} {shoulder} {secondChance}");
      orbit=66;viewPitch=10;zoom=3.8f;focus=new Vector3(l.riderX,l.body+.08f,l.z+l.s);
      LateUpdate();pendingShot="brace"+i;RoomShot();yield return null;
     }
     if(!Flipping)break;
    }
    if(attempt&&!falling){
     for(int tick=1;tick<=72;tick++){
      Pump(extend,false,dt);l.Stance(0,0,0,dt);l.Step(dt,.8425f+pose,0);
      pos=l.Point;l.Draw();OnTape(dt,0,0);
      Measure();if(film&&!extend&&d==1&&pull==2.6f&&tick%4==0){
       focus=new Vector3(l.riderX,l.body+.08f,l.z+l.s);
       LateUpdate();pendingShot="brace"+(600+tick);RoomShot();yield return null;
      }
     }
    }
    if(attempt)Check(released&&maxStep<.06f&&peakV<3.8f&&maxRise<.8f,$"MEASURE extend {extend} {d} pull{pull} v0 {releaseV:F2} peak {peakV:F2} extra {maxRise:F2} step {maxStep:F3} work {totalWork:F1} peakW {peakWork:F1}");
    if(pull==2.6f)Check(firstHit>240&&firstHit<300&&firstTime>.35f,"shoulder contact");
    Debug.Log($"Shoulder {d} pull{pull} hit{firstHit:F0} time{firstTime:F2} release{released} fall{falling}");
    Check(began&&braced&&!Flipping&&!rider.supported&&(attempt?released&&!falling&&Bed==0:falling),"contact attempt "+attempt);
    Debug.Log($"FreeFlip dir {d} retry {released} feet {!falling&&Bed==0} fall {falling}");
    if(falling){
     float maxSide=0;bool settled=false;
     for(int tick=0;tick<480;tick++){
      rider.MuscleTone(rider.BodyFrame,tick<60?.75f:.1f);
      if(grazing)grazing=tick*dt<.6f&&rider.RollOff(l);
      Physics.Simulate(dt);
      maxSide=Max(maxSide,Abs(rider.Center.x-l.x));
      if(tick>=150&&rider.Grounded){settled=true;break;}
     }
     Debug.Log($"FreeFlip ground {d} lateral {maxSide:F2} height {rider.Center.y:F2}");
     Check(settled&&maxSide<3,"grounded ragdoll");
     Vector3 before=rider.Center;
     rider.StartStanding();Leave(before);
     rider.Pose(pos+Vector3.up*.45f,Quaternion.identity,0,.23f,-1.41f,pos+Vector3.left*.13f,pos+Vector3.right*.13f,0);
     Check(Abs(before.x-pos.x)<.001f&&Vector3.Distance(before,rider.Center)<.16f,"get up in place");
    }
    yield return null;
   }
  }
  Physics.simulationMode=old;
  Debug.Log("FreeFlip errors "+errors);Application.Quit(errors==0?0:1);
 }
}
