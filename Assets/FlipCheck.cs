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
  Check(AirModel.Contact(235,.24f,255,0,-1)==AirModel.Back&&AirModel.Contact(125,.24f,255,0,-1,-1)==AirModel.Chest,"both back approaches");
  Check(AirModel.Contact(270,.38f,140,0,-1)==AirModel.Catch,"closed back stays catch");
  Check(Rider.ChestFlex(.25f)>Rider.ChestFlex(.5f)&&Rider.ChestFlex(.5f)>Rider.ChestFlex(.75f),"chest knee flexion");
  Check(lines[12].CheckMiss(),"zero assist left and right pass without impulse");
  bool valid=ValidPool(0)!=0;
  for(int k=1;k<=3;k++)for(int t=0;t<200;t++){
   int pick=PickTask(k,t%tricks.Length);
   valid&=pick!=t%tricks.Length&&(k!=1||pick<FirstFlip)&&(k!=2||pick>=FirstFlip);
  }
  Check(valid,"task filters");
  var sample=Neutral();sample.lane=Arena;sample.flipDir=1;sample.flips=1;
  trick=16;armed[0]=true;
  Check(!AdvanceTask(0,sample,dt)&&comboMask==1&&TargetFor(0)==1&&TargetFor(1)==9,"flip to sit per player");
  sample.seat=1;
  Check(AdvanceTask(0,sample,.12f),"combo completed");
  sample.lane=-1;
  Check(!AdvanceTask(0,sample,dt)&&comboMask==0,"combo cleared by fall");
  sample.lane=Arena;
  Check(!FlipMatch(sample,10,0)&&!FlipMatch(sample,9,1)&&FlipMatch(sample,9,0),"direction and duplicate filtering");
  trick=0;
  bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-poseFrames")>=0;
  foreach(int view in new[]{1,-1})foreach(bool mirror in new[]{false,true}){
   var tape=lines[12];Mount(tape,10,view);angle=0;float maxRailError=0,maxSegment=0;
   flipped=mirror;swap=mirror?-1:1;recovery=2;
   if(film){orbit=-86;viewPitch=12;zoom=3.1f;}
   for(int i=0;i<480;i++){
    pitch=i<180?1.1f:i<284?0:i<396?-1.1f:0;
    Direct(0,0,dt);Pump(false,false,dt);
    tape.Stance(0,0,Bed>.36f?2:stance,dt);
    tape.Step(dt,.8425f+pose,0,lay>.3f?6:2.1f);
    pos=tape.Point;tape.Draw();Capture().Render(rider,tape);
    if(lay>0)maxSegment=Max(maxSegment,rider.HookLength(rear));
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
     Check(maxSegment<=.461f,$"hook reach {maxSegment}");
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
     (3f,999,AirModel.Catch,0),(4.9f,999,AirModel.Catch,0),(3f,36,AirModel.Blade,0)}){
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
   foreach(int side in new[]{-1,1}){
    Mount(l,l.length*.5f,d);turn=90*side;angle=0;
    for(int i=0;i<48;i++)rider.Somersault(Vector3.up*3,turn,90*d,0,0,false,0,0,dt);
    Check(rider.TorsoUp.z*d*side<-.95f,"inverted side spin "+side+" "+d);
    for(int i=0;i<100;i++){pitch=1.3f*d;Direct(0,0,dt);}
    Check(fallDir==0&&Bed==0,"no torso in exposure "+side+" "+d);
   }
   bool bladeFilm=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-bladeFrames")>=0&&d==1;
   void Frame(string name){
    if(!bladeFilm)return;
    orbit=72;viewPitch=8;zoom=2.6f;focus=new Vector3(l.riderX,l.body,l.z+l.s);
    l.Draw();LateUpdate();pendingShot=name;RoomShot();
   }
   // Return with both feet raised and no heel already hooked.
   foreach(bool mirror in new[]{false,true}){
    Mount(l,l.length*.5f,d);angle=0;flipped=mirror;swap=mirror?-1:1;rear=RearLeg();
    recovery=1;pitch=-1.03f;
    float gap=10,maxLeg=0;
    bool staged=false,earlyRise=false;
    for(int i=0;i<360;i++){
     if(i==240){pitch=0;pumpMemory=0;l.vy=0;}
     Direct(0,0,dt);Pump(false,false,dt);
     l.Stance(0,0,2,dt);l.Step(dt,.8425f+pose,0);
     pos=l.Point;Capture().Render(rider,l,dt);
     if(i>=240&&lay==-1&&hook==1){
      var k=rider.HookKnee(rear);var a=rider.HookAnkle(rear);
      staged=Abs(k.y-a.y)<.075f&&Abs(k.x-a.x)>.40f&&knee==0;
     }
     if(i>=240&&hook<1&&lay!=-1)earlyRise=true;
     if(i>=240&&lay<0)maxLeg=Max(maxLeg,rider.HookLength(rear));
     if(i>=240&&lay<-.34f&&lay>-.73f){
      gap=Min(gap,rider.KneeGap(rear));
     }
     if(!mirror&&(i==251||i==267||i==291||i==305||i==320||i==336))Frame("bend"+i);
    }
    Check(staged&&!earlyRise,"shin planted before roll");
    Check(knee>.99f&&gap>.235f&&maxLeg<.47f,$"straight back knee gap {gap} length {maxLeg} stance {stance}");
   }
   foreach(bool mirror in new[]{false,true}){
    Mount(l,l.length*.5f,d);angle=0;flipped=mirror;swap=mirror?-1:1;rear=RearLeg();
    pitch=-1.03f;
    float outGap=10,heelGap=10,maxTravel=0;Vector3 lastHeel=default;
    for(int i=0;i<375;i++){
     if(i==240||i==310)ChangeStance(1);
     Direct(0,0,dt);Pump(false,false,dt);
     l.Stance(0,0,2,dt);l.Step(dt,.8425f+pose,0);
     pos=l.Point;Capture().Render(rider,l,dt);
     var heel=rider.HookAnkle(rear)-rider.Center;
     if(i>=240)maxTravel=Max(maxTravel,Vector3.Distance(heel,lastHeel));
     lastHeel=heel;
     if(hook>.32f&&hook<.72f){
      float dir=rear*d;
      outGap=Min(outGap,dir*(rider.HookKnee(rear).x-rider.Center.x));
      heelGap=Min(heelGap,dir*(rider.HookAnkle(rear).x-rider.Center.x));
     }
     if(i==302)Check(hook==1&&lay==-1,"Q planted");
     if(!mirror&&(i==255||i==267||i==281||i==302||i==330)){
      if(bladeFilm){
       orbit=14;viewPitch=52;zoom=2.6f;focus=new Vector3(l.riderX,l.body,l.z+l.s);
       l.Draw();LateUpdate();pendingShot="arc"+i;RoomShot();
      }
     }
    }
    Check(maxTravel<.105f&&outGap>.24f&&heelGap>.10f&&hook==0&&lay==-1,$"Q both ways outside {outGap} heel {heelGap} step {maxTravel}");
   }
   foreach(int choice in new[]{0,1,2}){
    Mount(l,l.length*.5f,d);angle=0;yield return null;
    int launch=-1;float hitAngle=0;
    float pull=choice==0?3f:4f;
    for(int i=0;i<1400;i++){
     bool tall=i>120&&i%165>=82;
     if(launch<0&&l.airborne&&l.vy>1.8f&&l.clearance>.033f){
      PitchInput(d*pull,5);if(TrySpin(dt))launch=i;
     }
     if(launch<0){Pump(tall,i>120&&!tall,dt);l.Stance(0,0,0,dt);l.Step(dt,.8425f+pose,0);continue;}
     if(i-launch==(choice==0?36:72))PitchInput(-d*pull,5);
     if(choice!=0&&i-launch==56)SelectAirSeat(choice);
     hitAngle=spin;SpinPhysics(dt,false,false);
     if(!Flipping||blade||shoulder)break;
    }
    Check(launch>0&&!falling&&(choice==0?blade:!Flipping&&stance==choice&&Bed==0),$"target {choice} dir {d} contact {hitAngle} blade {blade} stance {stance} lay {lay}");
    if(!Flipping&&choice!=0)Frame("airseat"+choice);
    if(blade){
     using(var buf=new MemoryStream()){
      Capture().Write(new BinaryWriter(buf));buf.Position=0;
      var wire=Motion.Read(new BinaryReader(buf));
      Check(wire.sideReach==2&&wire.rotation!=0&&!wire.brace,"blade wire");
     }
     for(int i=0;i<65&&blade;i++){
      SpinPhysics(dt,i<22,i>=22&&i<48);
      if(i==60)Frame("blade");
     }
     Check(blade,"hold blade through stroke");
     for(int i=0;i<120&&blade;i++){PitchInput(.06f*d,5);SpinPhysics(dt,false,false);}
     Check(!falling&&lay==d,$"blade exit {d} lay {lay}");
    }
   }
   // Pump the actual line. No prescribed airtime or forced contact.
   foreach(int sideways in new[]{0,1,-1})foreach(var trial in new[]{(165,1f,36,0,1),(165,3f,72,0,-1),(165,4f,72,1,0),(140,4.9f,78,2,0)}){
    var (period,pull,openAt,revs,bedSign)=trial;
    if(sideways!=0&&revs==0)continue;
    Mount(l,l.length*.5f,d);angle=0;yield return null;
    if(sideways!=0){turn=90*sideways;swap=-sideways;flipped=sideways>0;}
    byte priorFlips=landedCount;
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
    Check(revs==0?landedCount==priorFlips:landedCount!=priorFlips&&landedDirection==(sideways==0?d:2),"only complete flips score");
    Check((sideways==0||turn==sideways*90)&&flightStart>=0&&!Flipping&&!falling&&lay==bedSign*d&&(revs==0||RoundToInt(prior/360)==revs),
     $"webbing dir {d} side {sideways} v {initial:F2} pre-contact {prior:F1} turns {revs} torso {lay} missed {l.missed} off {l.riderX-l.x-l.side} fall {falling} spin {spin} rate {spinRate} group {group} brace {shoulder}");
   }
   foreach(int edge in new[]{-1,0,1}){
    Mount(l,l.length*.5f,d);angle=0;SeatInput(edge==0,edge);
    float prior=0,launch=0;
    bool opened=false;
    for(int i=0;i<1800;i++){
     bool tall=i>360&&i%165>=82;
     if(!Flipping){
      // A slight preparatory lean keeps Space pumping instead of standing up.
      if(hanging&&CanLaunchHang&&pitch==0)PitchInput(d*.32f,5);
      if(hanging&&CanLaunchHang&&l.airborne&&l.vy>3.85f&&l.clearance>.15f){
       PitchInput(d*4.58f,5);
       if(TrySpin(dt))launch=l.vy;
      }
      if(!Flipping){
       HangTick(dt,tall);Pump(tall,i>360&&!tall,dt);l.Stance(0,0,stance,dt);l.Step(dt,.8425f+pose,0);pos=l.Point;OnTape(dt,0,0);
       continue;
      }
     }
     if(!opened&&spin>=267){PitchInput(-d*4.9f,5);opened=true;}
     prior=spin;SpinPhysics(dt,false,false);
     if(!Flipping||shoulder)break;
    }
    Check(launch>0&&opened&&!Flipping&&!falling&&Bed==0&&RoundToInt(prior/360)==1,$"hang {edge} dir {d} speed {launch:F2} angle {prior:F1}");
   }
   Mount(l,l.length*.5f,d);angle=0;
   spinDir=d;spin=268;spinReach=.21f;steer=3.4f;group=.6f;spinRate=130;
   l.body=l.Y+.20f;l.vy=-5.5f;
   int jumps=0;bool lifted=false;
   for(int i=0;i<720&&Flipping;i++){
    if(shoulder)Physics.Simulate(dt);
    if(jumps>=2)PitchInput(-d*.25f,5);
    SpinPhysics(dt,false,false);
    if(l.airborne&&l.clearance>.04f&&!lifted){jumps++;lifted=true;}
    if(!l.airborne)lifted=false;
   }
   Check(jumps>=2&&!Flipping&&!falling&&!rider.loose&&lay==-d,$"elastic catches {jumps} direction {d} lay {lay}");
   yield return null;
   // Two tuck depths and a delayed start near the apex.
   foreach(int approach in new[]{0,1,2}){
   Mount(l,l.length*.5f,d);angle=0;
   for(int i=0;i<300;i++){
    pitch=1.03f;Direct(0,0,dt);Pump(false,false,dt);l.Stance(0,0,2,dt);
    l.Step(dt,.8425f+pose,0);pos=l.Point;Capture().Render(rider,l,dt);
   }
   for(int i=0;i<1200;i++){
    bool extend=i%165>=82;
    Pump(extend,!extend,dt);l.Stance(0,0,2,dt);
    l.Step(dt,.8425f+pose,0);pos=l.Point;Capture().Render(rider,l,dt);
    if(l.airborne&&l.clearance>.015f&&l.vy>0&&(approach!=2||l.vy<1.2f))break;
   }
   Debug.Log($"Low launch {l.vy} clearance {l.clearance} pitch {pitch} air {l.airborne}");
   PitchInput(approach==0?1.2f:2.7f,5);
   bool lowStart=lay==1&&TrySpin(dt),lowBrace=false;
   for(int i=0;i<360&&Flipping;i++){
    if(shoulder){
     if(!lowBrace)Debug.Log($"Low launch hit {spin}");lowBrace=true;Physics.Simulate(dt);
     if(braceTime>.1f)MousePitch(-18,5);
    }
    SpinPhysics(dt,false,false);
   }
   Check(lowStart&&lowBrace&&!Flipping&&!falling&&lay==(approach==2?-1:1)&&!rider.loose,$"low chest {d} start {lowStart} catch {lowBrace} lay {lay}");
   yield return null;
   }
   foreach(int target in new[]{1,-1,0}){
    Mount(l,l.length*.5f,d);angle=0;
    spinDir=d;spin=target*d<0?267:93;spinReach=.21f;
    steer=3.4f;group=.6f;spinRate=130;
    l.body=l.Y+.20f;l.vy=-.9f;
    bool caught=false;
    for(int i=0;i<280&&Flipping;i++){
     if(shoulder){
      caught=true;Physics.Simulate(dt);
      if(i==28){if(target==0)SelectAirSeat(2);else MousePitch(-d*200,5);}
     }
     SpinPhysics(dt,false,false);
    }
    Check(caught&&!Flipping&&!rider.loose&&!falling&&lay==target&&(target!=0||seat==1),$"recover {target} dir {d} lay {lay} seat {seat}");
    yield return null;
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
      if(attempt&&braceTime>.20f&&steer>0){retrySpin=true;MousePitch(-d*12,5);}
      if(!attempt&&braceTime>1.6f){
       Check(!falling&&rider.supported,"survive repeated contacts");
       angle=.55f;
      }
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



public partial class Webbing {
 public bool CheckMiss(){
  float old=returnSpeed;bool ok=true;
  foreach(float dist in new[]{-.31f,-.13f,0,.13f,.31f}){
   Mount(length*.5f);returnSpeed=0;airborne=true;riderX=x+dist;
   body=Y+reach-.002f;vy=-2;load=filteredForce=0;
   Step(1f/120,reach,0);
   ok&=dist==0?!missed&&touchPeak>0:missed&&touchPeak==0&&vy< -2;
  }
  Mount(length*.5f);returnSpeed=old;return ok;
 }
}
