using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
public partial class Park {
 void CheckJumps(){
  const float dt=1f/120;
  TogglePartners();
  int errors=0;
  void Check(bool ok,string label){if(!ok)errors++;Debug.Log("Jump "+label+(ok?" ok":" FAILED"));}
  foreach(int dir in new[]{-1,1}){
   Mount(lines[12],10);angle=0;
   for(int i=0;i<400;i++){line.Stance(0,0,2,dt);line.Step(dt,.615f,0);}
   blade=true;spinDir=dir;spin=180;spinReach=.615f;
   bool airborne=false;
   for(int i=0;i<180&&blade;i++){
    PitchInput(dir*.037f,5);BladeTick(dt,false,false);airborne|=line.airborne;
   }
   Check(!airborne&&!falling&&lay==dir,$"ground shoulder {dir} lay {lay}");
  }
  foreach(int facing in new[]{1,-1})foreach(int way in new[]{1,-1}){
   Mount(lines[12],10,facing);angle=0;
   pitch=.52f*way;
   int first=-1;float kick=0;
   for(int i=0;i<1200;i++){
    if(!AdvanceJump(dt))break;
    SampleLaunch(dt);
    bool tall=i>120&&i%165>=82;
    Pump(tall,i>120&&!tall,dt);line.Stance(0,0,0,dt);
    StepRider(dt,.8425f+pose,0);
    if(first<0&&directed){first=i;kick=forwardV;pitch=-pitch;}
    if(line.missed){Debug.Log($"Jump miss {i} x {line.riderX-line.x} side {line.side} y {line.body} vy {line.vy}");break;}
    if(first>=0&&!directed)break;
   }
   Check(first>0&&!falling&&!line.missed&&!directed&&(line.s-10)*way*facing>.1f,$"along {way} facing {facing} at {line.s} v {kick} frame {first}");
  }
  foreach(int dir in new[]{1,-1})foreach(bool travelJump in new[]{false,true}){
   Mount(lines[12],10);angle=0;
   int start=-1;float lastSpin=0;bool jumped=false;
   for(int i=0;i<1000;i++){
    if(!AdvanceJump(dt))break;
    if(!Flipping)pitch=i>=380&&travelJump?.43f*dir:0;
    SampleLaunch(dt);
    bool tall=i>120&&i%165>=82;
    if(start<0&&line.airborne&&line.vy>3.7f&&line.clearance>.033f){
     PitchInput(4*dir-pitch,5);if(TrySpin(dt)){start=i;jumped=directed;}
    }
    if(!Flipping){
     Pump(tall,i>120&&!tall,dt);line.Stance(0,0,0,dt);
     StepRider(dt,.8425f+pose,0);continue;
    }
    if(i-start==72)PitchInput(-dir*4,5);
    lastSpin=spin;SpinPhysics(dt,false,false);
    if(!Flipping||blade||shoulder)break;
   }
   Check(start>0&&!falling&&lastSpin>=325&&jumped==travelJump&&
    (travelJump?(line.s-10)*dir>.25f:Abs(line.s-10)<.01f),$"flip {dir} travel {travelJump} z {line.s} degrees {lastSpin} lay {lay} brace {shoulder}");
  }
  foreach(int side in new[]{1,-1}){
   bool landed=false;
   for(int n=6;n<=30&&!landed;n++){
    Mount(lines[12],10);angle=0;jumpAcross=n*.1f;
    var next=lines[12+side];next.Partner(0);
    bool kicked=false;float launchX=0,launchY=0;
    for(int i=0;i<1000;i++){
     if(line!=next&&next.ringing)next.Ring(dt);
     if(!AdvanceJump(dt))break;
     angle=kicked||i<380?0:side*.40f;
     SampleLaunch(dt);
     bool tall=i>120&&i%165>=82;
     Pump(tall,i>120&&!tall,dt);
     line.Stance(0,0,0,dt);StepRider(dt,.8425f+pose,angle);
     if(!kicked&&directed){kicked=true;launchX=line.FlightDrift;launchY=line.vy;}
     if(line.missed||kicked&&!line.airborne)break;
    }
    if(n==6)Check(line.missed&&line.load==0,"short jump misses without impulse");
    landed=kicked&&!line.missed&&line==next&&!line.airborne&&line.load>0;
    Debug.Log($"Jump trial {n} side {side} vx {launchX} vy {launchY} x {line.riderX} on {line.x} load {line.load} miss {line.missed}");
   }
   Check(landed,"transfer "+side);
  }
  Mount(lines[12],10);jumpAlong=jumpAcross=0;line.vy=5;
  Check(Drive(.4f,1)==Vector2.zero,"off");
  launch.Sample(dt,1,1300,Vector2.zero);
  for(int i=0;i<30;i++)launch.Sample(dt,-1,1200,i>13?Vector2.one:Vector2.zero);
  Check(launch.armed&&launch.velocity==Vector2.zero,"late lean keeps flip in place");
  launch=default;launch.Sample(dt,1,1500,Vector2.zero);
  launch.Sample(.045f,-1,2000,Vector2.right);
  float middle=launch.velocity.x;
  launch.Sample(.045f,-1,2000,Vector2.up);
  var before=launch.velocity;
  launch.Sample(dt,-1,2000,-Vector2.up);
  Check(middle>0&&Abs(before.y-middle)<.001f&&launch.velocity==before,"continuous steering and cutoff");
  Application.Quit(errors==0?0:1);
 }
 const float DefaultAlong=.65f, DefaultAcross=.45f;
 float jumpAlong=DefaultAlong,jumpAcross=DefaultAcross,cupAlong,cupAcross;
 // Integrate each slice of the loaded stroke, not an average direction
 // multiplied by launch speed after the feet have left the webbing.
 struct TakeoffWindow {
  public const float Duration=.09f;
  public float age;
  public Vector2 velocity;
  public bool descending,armed;
  public void Sample(float dt,float speed,float load,Vector2 aim){
   if(speed>.42f&&load>250&&(!armed||age>Duration)){
    descending=true;armed=false;velocity=Vector2.zero;
   }
   if(descending&&speed<=0&&load>520){
    descending=false;armed=true;age=0;velocity=Vector2.zero;
   }
   if(!armed)return;
   if(age<Duration){
    // Integrate a smooth bell over the exact overlap, including a partial last tick.
    float weight=SmoothStep(0,1,(age+dt)/Duration)-SmoothStep(0,1,age/Duration);
    float thrust=Max(0,(load-1170f)/78f)*Duration*2.5f;
    velocity=Vector2.ClampMagnitude(velocity+aim*(weight*thrust),8.5f);
   }
   age+=dt;
   if(age>.62f){armed=false;velocity=Vector2.zero;}
  }
 }
 TakeoffWindow launch;
 float forwardV;
 bool directed;
 void ClearLaunch(){launch=default;forwardV=0;directed=false;}
 static float Bias(float value,float dead,float full)=>Sign(value)*InverseLerp(dead,full,Abs(value));
 Vector2 Drive(float lateral,float lean){
  float side=Bias(lateral,.055f,.40f)*(InRound?cupAcross:jumpAcross);
  float along=Bias(lean,.12f,.82f)*(InRound?cupAlong:jumpAlong);
  return Vector2.ClampMagnitude(new Vector2(side,along),3f)*facingSign;
 }
 void SampleLaunch(float dt){
  if(line.airborne||shoulder||Flipping&&!blade||foot!=0){launch=default;return;}
  float lean=blade?-DeltaAngle(180,spin)*spinDir/55f:
   (pitch-lay*1.03f)*(returning?0:1);
  launch.Sample(dt,line.speed,line.load,Drive(angle,lean));
 }
 void StepRider(float dt,float reach,float lean,float retract=2.1f,float power=1550f,bool elastic=false){
  bool flying=line.airborne;
  var drive=flying?Vector2.zero:launch.velocity;
  if(!flying){
   float dz=Clamp(drive.y*dt,.54f-line.s,line.limit-line.s);
   if(drive.y!=0){line.ShiftAlong(dz);anchor+=dz;}
   line.strokeV=drive.x;
  }
  line.Step(dt,reach,lean,retract,power,elastic);
  if(!flying&&line.airborne){
   forwardV=drive.y;directed=drive.sqrMagnitude>.000625f;
   launch=default;
  }
  if(directed&&!line.airborne&&!line.missed){
   angular+=Clamp(line.FlightDrift*facingSign*.065f,-.48f,.48f);
   ClearLaunch();
  }
 }
 bool AdvanceJump(float dt){
  if(!directed||!line.airborne)return true;
  float dz=forwardV*dt;
  if(line.s+dz<.54f||line.s+dz>line.limit){line.MissJump();LoseBalance();return false;}
  line.ShiftAlong(dz);anchor+=dz;
  float wx=line.riderX,wz=line.z+line.s;
  line.between=false;
  if(Abs(wx-line.x-line.side)<=.26f||InRound)return true;
  // The old webbing cannot exert an impulse in the gap. Acquire the
  // destination from above before testing its actual moving contact patch.
  float vx=line.FlightDrift;
  foreach(var target in lines){
   if(target==line||(target.x-line.x)*vx<=0)continue;
   float at=wz-target.z;
   if(at<.54f||at>target.limit)continue;
   var rail=target.Surface(at);
   float delta=rail.x-wx;
   if(delta*vx<=0||Abs(delta)>5.75f)continue;
   if(Abs(delta)>.64f){
    if(line.body>rail.y+.08f||line.vy>0)line.between=true;
    continue;
   }
   if(line.body-line.Extension<rail.y-.01f)break;
   if(rooms&&System.Array.Exists(visitors,v=>v!=null&&v.source==target&&Abs(v.body.s-at)<1.05f))break;
   var old=line;target.TakeFlight(old,at);
   old.Release();line=target;mountId=(mountId+1)%256;
   pos=line.Point;break;
  }
  return true;
 }
}
public partial class Webbing {
 public bool between;
 public void RemoteFlight(float lateral,float heightNow,float velocity,float extension){
  if(!replica)return;
  between=Abs(lateral-side)>.25f;
  if(!between)return;
  riderX=x+lateral;airborne=true;body=heightNow;vy=velocity;
  load=filteredForce=0;reach=extension;airV=0;
 }
 public bool FreeReplica=>replica&&between;
 public void FlightPlane(Vector3 origin,float where,float radius){
  x=origin.x;z=origin.z-where;s=where;
  body=origin.y;reach=radius;height=body-radius;riderX=x;
 }
 public void ShiftAlong(float dz){s+=dz;rearAt+=dz;frontAt+=dz;}
 public float strokeV;
 public void MissJump(){missed=true;load=filteredForce=0;}
 public void TakeFlight(Webbing source,float at){
  BeginRide(at);
  spread=source.spread;bias=source.bias;
  rearAt=s+(source.rearAt-source.s);frontAt=s+(source.frontAt-source.s);
  riderX=source.riderX;airV=source.airV;vy=source.vy;body=source.body;
  reach=source.reach;contactWidth=source.contactWidth;softTime=source.softTime;
  alignment=0;load=filteredForce=0;airborne=true;returnSpeed=source.returnSpeed;
  var p=Contact();drop=p.Read(d);side=p.Read(u);speed=p.Read(v);vx=p.Read(w);
 }
}