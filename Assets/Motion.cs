using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
public partial class Park {
 Motion Capture(){
  bool on=line!=null&&!falling;
  // Side reach is unused in flight. Reserve 2 for blade support and
  // -1 / +1 for knee / sit preparation without changing the packet size.
  float airShape=blade?2:shoulder||airSeat==0?0:airSeat==1?-1:1;
  var f=new Motion{
   flips=landedCount,flipDir=landedDirection,
   lane=on?lines.IndexOf(line):-1,position=falling?rider.Center:pos,turn=on?turn:yaw,
   hang=hang,hangSide=hangSide,snap=snapped&&entry||unweight>0,stance=stance,angle=angle,mouse=mouse,arm=arm,pitch=pitch,fallDir=fallDir,
   sideReach=Flipping?airShape:sideReach,lay=lay,seat=seat,knee=knee,Fold=Fold,foot=foot,travel=travel,
   swap=swap,legAngle=legAngle,rear=rear,stroke=stroke,chill=chill,hook=hook,
   rotation=WireAngle(),tuck=group,brace=shoulder,doubleK=doubleK,extension=Flipping?spinReach:.8425f+pose,round=mountId
  };
  if(!on&&!falling){f.gait=groundStride;f.crouch=groundCrouch;f.rise=recover;}
  if(on){
   f.Body(line);
   // Resolve the 90-degree tie in local space before reversing the camera.
   if(hang>0&&Abs(turn)==90)f.turn=Sign(turn)*89.95f;
   // Transform the camera-relative stance once for both rendering and network peers.
   if(facingSign<0){
    f.turn=DeltaAngle(0,f.turn+180);f.angle=-angle;f.mouse=-mouse;
    f.swap=-swap;f.foot=-foot;
   }
  }
  return f;
 }
 struct Motion {
  public byte flips;public sbyte flipDir;
  public int lane,stance,foot,fallDir,rear,round;
  public Vector3 position;
  public float gait,crouch,rise;
  public float at,turn,angle,mouse,arm,pitch,sideReach,lay,seat,knee,Fold,travel,swap,legAngle,stroke,chill,hook,doubleK,extension;
  public float height,lateral,lift,velocity,rotation,tuck;
  public bool brace,snap;
  public float hang;
  public int hangSide;
  float Bed=>Abs(lay);
  float releaseW=>Sin(PI*doubleK);
  public void Body(Webbing l){
   if(l.FreeReplica)return;
   at=l.s;height=l.body;velocity=l.vy;lateral=l.riderX-l.x;lift=l.clearance;
  }
  public void Apply(Webbing l,float dt){
   l.RemoteFlight(lateral,height,velocity,extension);
   if(snap&&l.Extension>.25f)l.SnapContact();
   if(rotation!=0&&sideReach<1.5f)l.SetFlightRadius(extension,dt,brace);
   l.Request(at,extension,angle,foot,travel,Bed>.36f||rotation!=0&&(brace||tuck>=.2f||Abs(rotation)>=45&&Abs(rotation)<=315)?2:stance,dt,Abs(Sin(turn*Deg2Rad))>.98f,brace&&tuck>.2f);
  }
  public void Write(BinaryWriter w){
   w.Write((sbyte)lane);w.Write((byte)round);w.Write(flips);w.Write(flipDir);
   if(lane<0){w.Write(position.x);w.Write(position.y);w.Write(position.z);w.Write(turn);w.Write((sbyte)RoundToInt(Clamp(gait,-1,1)*127));w.Write((byte)RoundToInt(Clamp01(crouch)*255));w.Write((byte)RoundToInt(Clamp01(rise)*255));return;}
   // Use spare stance bits and the mutually exclusive fold channel.
   int style=hang>0||snap?hangSide+2:0;
   w.Write((byte)(stance|(style<<2)|(snap?16:0)));w.Write((sbyte)foot);w.Write((sbyte)fallDir);w.Write((sbyte)rear);
   void V(float x,float scale=10000)=>w.Write((short)Clamp(RoundToInt(x*scale),-32767,32767));
   V(at,1000);V(turn,80);V(angle);V(mouse);V(arm);V(pitch);V(sideReach);V(lay);V(seat);V(knee);V(style==0?Fold:hang);
   V(travel);V(swap);V(legAngle,100);V(stroke);V(chill);V(hook);V(doubleK);V(extension);
   V(height,1000);V(lateral,1000);V(lift,1000);V(velocity,1000);V(rotation,60);w.Write((byte)(RoundToInt(tuck*100)+(brace?128:0)));
  }
  public static Motion Read(BinaryReader r){
   var m=new Motion{lane=r.ReadSByte(),round=r.ReadByte(),flips=r.ReadByte(),flipDir=r.ReadSByte()};
   if(m.lane< -1||m.lane>=15)throw new InvalidDataException();
   if(m.lane<0){
    float F(){float x=r.ReadSingle();if(!(Abs(x)<500))throw new InvalidDataException();return x;}
    m.position=new Vector3(F(),F(),F());m.turn=F();m.gait=r.ReadSByte()/127f;m.crouch=r.ReadByte()/255f;m.rise=r.ReadByte()/255f;return m;
   }
   int flags=r.ReadByte();
   if(flags>31)throw new InvalidDataException();
   int style=(flags>>2)&3;m.snap=(flags&16)!=0;
   m.stance=flags&3;m.foot=r.ReadSByte();m.fallDir=r.ReadSByte();m.rear=r.ReadSByte();
   float V(float scale=10000)=>r.ReadInt16()/scale;
   m.at=V(1000);m.turn=V(80);m.angle=V();m.mouse=V();m.arm=V();m.pitch=V();m.sideReach=V();
   m.lay=V();m.seat=V();m.knee=V();m.Fold=V();
   if(style!=0){m.hangSide=style-2;m.hang=m.Fold;m.Fold=0;}
   if(m.hang<0||m.hang>1||m.snap&&style==0)throw new InvalidDataException();m.travel=V();m.swap=V();m.legAngle=V(100);
   m.stroke=V();m.chill=V();m.hook=V();m.doubleK=V();m.extension=V();
   m.height=V(1000);m.lateral=V(1000);m.lift=V(1000);m.velocity=V(1000);m.rotation=V(60);int bits=r.ReadByte();m.brace=(bits&128)!=0;m.tuck=(bits&127)*.01f;
   if(Abs(m.rotation)>430||m.tuck>1||m.brace&&m.rotation==0)throw new InvalidDataException();
   if(m.stance>2||Abs(m.foot)>1||Abs(m.fallDir)>1||Abs(m.rear)!=1||Abs(m.angle)>1||Abs(m.lay)>1||m.travel<0||m.travel>1)throw new InvalidDataException();
   return m;
  }
  public void Render(Rider rider,Webbing line,float simDt=0){
   if(lane<0){
    var rot=Quaternion.Euler(0,this.turn,0);
    GroundPose(rider,position,rot,gait,crouch,rise);return;
   }
   // Shape the limbs relative to the flying hips, never to a distant line.
   if(Abs(lateral-line.side)>.25f){
    rider.flightPlane.FlightPlane(new Vector3(line.x+lateral,height,line.z+line.s),line.s,extension);
    var air=this;air.lateral=0;air.lift=0;
    air.Render(rider,rider.flightPlane,simDt);return;
   }
   if(rotation!=0){
    rider.order=this.swap;
    if(sideReach>1.5f){
     rider.BladePose(new Vector3(line.x+lateral,height,line.z+line.s),this.turn,rotation,angle,mouse,this.stroke,line.Y,this.lift,simDt);return;
    }
    rider.Somersault(new Vector3(line.x+lateral,height,line.z+line.s),this.turn,rotation,tuck,angle,brace,velocity,line.Y,simDt,sideReach,this.rear);return;
   }
   int foot=this.foot,rear=this.rear;
   float swap=this.swap,travel=this.travel,legAngle=this.legAngle,knee=this.knee,stroke=this.stroke,
    lift=this.lift,lay=this.lay,Fold=this.Fold,Bed=Abs(lay),turn=this.turn;
  float chest=Max(0,lay);
  float direction=hang>0?Round(turn/180)*180:Cos(turn*Deg2Rad)<0?180:0;
  var yaw=Quaternion.Euler(0,LerpAngle(turn,direction+rear*29,chest),0);
  if(lay<0)yaw=Quaternion.Euler(0,LerpAngle(turn,direction,-lay),0);
  float sitting=SmoothStep(0,1,hang);
  if(sitting>0)yaw=Quaternion.Euler(0,LerpAngle(turn,direction,sitting),0);
  var f=yaw*forward;var r=yaw*right;
  float side=Clamp(angle,-.55f,.55f);
  float blend=Max(Bed,seat);
  float normalPitch=fallDir!=0?fallDir*.56f:Clamp(pitch/Tip,-1,1)*.56f;
  normalPitch=Clamp(normalPitch*(1-.72f*Abs(Sin(turn*Deg2Rad)))+sideReach*.34f,-.56f,.56f);
  Vector3 hip=new(line.x+lateral+side*Lerp(.31f,.08f,blend),height,line.z+line.s);
  hip.x=Lerp(hip.x,line.x+lateral,hangSide==0?0:sitting);
  hip+=f*(normalPitch*.11f*(1-blend)-lay*.32f);
  // The pelvis rolls over the planted shin before settling onto the knee.
  if(lay<0&&this.stance==1)hip+=f*(.155f*Sin(PI*Bed)*hook);
  // Keep the trunk above the webbing while the pressure point moves onto the chest.
  hip.y=Max(hip.y,line.Y+.128f*blend+lift);
  if(Bed>.01f){
   float rise=line.Surface(hip.z-line.z).y-line.Y;
   hip.y+=Max(0,rise)*Bed;
  }
  if(chest>0)hip+=Quaternion.Euler(0,direction,0)*right*rear*.047f*chest;
  float offsets=(foot==0?.23f:.23f-.46f*travel)*swap;
  float localX=lateral;
  Vector3 Foot(int sign){
   float dz=sign*offsets;
   float raised=foot*swap*sign<0?.2f:0;
   bool shuffle=foot!=0&&Abs(Sin(turn*Deg2Rad))>.98f;
   if(shuffle){
    // Lead foot goes first, then the trailing foot closes without crossing it.
    bool lead=raised>0;
    float t=Clamp01(2*travel-(lead?0:1));
    dz+=sign*swap*.46f*travel+foot*.28f*(t-travel);
    raised=lead?.18f*(1-SmoothStep(0,1,t)):.14f*Sin(PI*t);
   }
   float crossing=Sin((1-Abs(swap))*PI*.5f);
   var p=line.Surface(line.s+dz);
   float air=Clamp01(lift/.07f);
   p.x=Lerp(p.x,line.x+localX,Max(air,InverseLerp(.06f,.115f,Abs(localX-line.side))));
   p.y=Lerp(p.y,line.Y,air)+lift+raised;
   if(foot==0)p+=r*sign*.165f*crossing;
   else if(raised>0){
    float pass=Sin(PI*Clamp01((travel-.14f)/.72f));
    float swing=Max(legAngle,pass*10);
    p+=(shuffle?f*Clamp01(raised/.14f):r*sign)*(.78f*Sin(swing*Deg2Rad)+.058f*pass);
    p.y+=.78f*(1-Cos(swing*Deg2Rad));
   }
   if(sign<0)p+=up*.18f*crossing;
   var q=line.Surface(line.s+(sign==rear?-.18f:.32f)*Cos(turn*Deg2Rad));
   p=Lerp(p,q+up*lift,knee);
   if(raised>0)p.y+=.15f*stroke;
   float stretch=Max(Fold,Bed);
   float ahead=lay>0?-1:1;
   float reach=Lerp(.68f,.91f,stretch);
   Vector3 leg=hip+r*(sign*.148f)+f*(ahead*reach);
   leg.y=hip.y-.076f+.1f*stretch;
   float surface=line.Surface(leg.z-line.z).y;
   leg.y=Max(leg.y,surface+.056f+.105f*Max(0,lay));
   p=Lerp(p,leg,blend);
   p+=up*(.18f*Sin(PI*blend))+r*(sign*.115f*Sin(PI*blend));
   return p;
  }
  rider.pumping=stroke;rider.sideReach=sideReach;rider.hookSide=rear;rider.tape=line;rider.chill=chill;rider.hook=hook;rider.order=swap;rider.dual=doubleK;rider.looseFoot=releaseW;
  rider.fromKnee=stance==1; rider.Pose(hip,yaw,angle*Lerp(.42f,.13f,Abs(Sin(turn*Deg2Rad))),normalPitch,arm,Foot(-1),Foot(1),knee,mouse,angle,0,lay,seat,Fold,true,simDt,sitting,hangSide);
  }
 }
}

