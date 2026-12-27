using static UnityEngine.Mathf;
public partial class Webbing {
 public int level;
 public float buddyAt,buddyY,buddyLean,buddyLift,buddyArms,buddyForce;
 public int jumps;
 public bool knocked;
 public float instability,tip,exitX,exitY;
 float drive,attackSide;
 // Track the work delivered by the player while pressing into the line.
 // Passive motion from the opponent does not count as a new attack.
 void Challenge(float dt,float lean){
  float leverage=Clamp(s/buddyAt,.18f,1);
  float transmitted=drive/dt*(.35f+leverage);
  float lateral=Abs(lean)*Min(1.7f,filteredForce/765f);
  float stress=transmitted/350f+lateral*3.8f*leverage;
  float exposure=flying?.22f:buddyForce>1000?1.35f:1;
  instability=Max(0,instability+dt*(stress*exposure-(.06f+.022f*level)-instability*.105f));
  if(Abs(lean)>.07f)attackSide=Sign(lean);
  float threshold=.67f+.40f*level;
  float direction=attackSide==0?(move%2==0?1:-1):attackSide;
  float ratio=Min(1,instability/threshold);
  tip=MoveTowards(tip,ratio*(.32f*Sin(clock*6)+direction*ratio*.52f),dt*2.8f);
  if(ratio>=1&&!flying&&buddyForce>100){
   knocked=true;exitX=direction*1.95f+Clamp(other.Read(w),-.7f,.7f);
   exitY=Clamp(botV,-2,2);buddyForce=0;
  }
 }
 public float limit=>level==0||knocked?length-.54f:buddyAt-1.45f;
 const float buddyMass=67, weight=buddyMass*g;
 float clock,start,phase,goal,dir,power,armTarget,botV,launchTime;
 bool flying,committed,launched;
 int move;
 Support other;
 public void Partner(int difficulty){
  level=difficulty;
  buddyAt=length*Lerp(.79f,.86f,InverseLerp(5,30,length));
  Rest(0);Ready();
  Draw();
 }
 float StaticLoad(float t){
  if(level==0)return 0;
  float a=buddyAt-.2f,b=buddyAt+.2f;
  return weight*.5f*(Min(t,a)*(length-Max(t,a))+Min(t,b)*(length-Max(t,b)))/length;
 }
 void Ready(){
  knocked=false;instability=tip=drive=attackSide=0;
  if(level==0)return;
  other=new Support((buddyAt-.2f)/dx,(buddyAt+.2f)/dx,0,n);
  buddyY=height-other.Read(d)+.78f;
  buddyForce=weight;clock=buddyLean=botV=buddyLift=buddyArms=0;
  start=level==1?99:level==2?2.5f:1.55f;
  flying=committed=false;move=jumps=0;
 }
 // Read the opponent only when committing to a jump. Direction is visible during wind-up.
 void Decide(float dt,float lean,bool match){
  clock+=dt;phase=clock-start;
  goal=.78f;armTarget=-.1f;
  float tilt=0;
  if(!match||phase<0||level==1){
   goal+=.009f*Sin(clock*1.6f+length);
   tilt=.012f*Sin(clock*1.9f);
  }else{
   if(!committed){
    committed=true;launched=false;
    dir=level==3&&Abs(lean)>.018f?Sign(lean):((move%2)==0?1:-1);
    power=level==2?.36f:move%4==0?.82f:move%4==1?1:move%4==2?.61f:.96f;
    launchTime=.28f+.25f*power;
   }
   if(phase<launchTime){
    goal=.78f-.39f*power;armTarget=-.94f;tilt=-dir*power*.23f;
   }else{
    goal=launched?.80f:.95f;armTarget=1.12f;tilt=dir*power*.52f;
    if(flying&&botV>0&&move%3==1)goal=.53f;
    if(phase>launchTime+.32f&&!flying){
     move++;committed=false;
     start=clock+(level==2?2.6f+.8f*Sin(move):move%3==0?1.1f:.12f);
    }
   }
  }
  buddyLean=MoveTowards(buddyLean,tilt,dt*4.5f);
  buddyArms=MoveTowards(buddyArms,armTarget,dt*6);
 }
 void PartnerStep(float h,bool match){
  float y=height-other.Read(d);
  float gap=buddyY-y;
  bool push=!launched&&match&&committed&&phase>=launchTime&&phase<launchTime+.32f;
  if(flying&&gap<=.89f&&botV<0)flying=false;
  if(!flying&&push&&gap>.93f&&botV>.55f){
   flying=launched=true;jumps++;
  }
  float inv=other.Inv(n)*invMass+1/buddyMass;
  float relative=botV+other.Read(v);
  float force=weight+(goal-gap)*16500;
  if(push)force+=power*1450;
  float damper=push?330:1150;
  buddyForce=flying||gap>1.01f?0:Clamp((force-damper*relative)/(1+h*damper*inv),0,3500);
  other.Push(v,h*buddyForce*invMass,n);
  // Lateral shear during push-off and landing is transmitted along the tape.
  float shear=-(buddyLean+tip*.38f)*Min(buddyForce,1700)*.72f;
  if(buddyForce>0)other.Push(w,h*(shear-28*other.Read(w))/(1+h*28*other.Inv(n)*invMass)*invMass,n);
  botV+=(buddyForce/buddyMass-g)*h;
  buddyY+=h*botV;
  if(buddyY<.16f){buddyY=.16f;botV=Max(0,botV);}
  buddyLift=Max(0,buddyY-height+other.Read(d)-(flying?goal:.92f));
 }
}





