using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
public partial class Park {
 Motion Capture(){
  bool on=line!=null&&!falling;
  var f=new Motion{
   lane=on?lines.IndexOf(line):-1,position=falling?rider.Center:pos,turn=on?turn:yaw,
   stance=stance,angle=angle,mouse=mouse,arm=arm,pitch=pitch,fallDir=fallDir,
   sideReach=sideReach,lay=lay,seat=seat,knee=knee,Fold=Fold,foot=foot,travel=travel,
   swap=swap,legAngle=legAngle,rear=rear,stroke=stroke,chill=chill,hook=hook,
   rotation=WireAngle(),tuck=group,brace=shoulder,doubleK=doubleK,extension=Flipping?spinReach:.8425f+pose,round=mountId
  };
  if(on){
   f.Body(line);
   // Transform the camera-relative stance once for both rendering and network peers.
   if(facingSign<0){
    f.turn=DeltaAngle(0,turn+180);f.angle=-angle;f.mouse=-mouse;
    f.swap=-swap;f.foot=-foot;
   }
  }
  return f;
 }
 struct Motion {
  public int lane,stance,foot,fallDir,rear,round;
  public Vector3 position;
  public float at,turn,angle,mouse,arm,pitch,sideReach,lay,seat,knee,Fold,travel,swap,legAngle,stroke,chill,hook,doubleK,extension;
  public float height,lateral,lift,velocity,rotation,tuck;
  public bool brace;
  float Bed=>Abs(lay);
  float releaseW=>Sin(PI*doubleK);
  public void Body(Webbing l){
   at=l.s;height=l.body;velocity=l.vy;lateral=l.riderX-l.x;lift=l.clearance;
  }
  public void Apply(Webbing l,float dt){
   if(rotation!=0)l.SetFlightRadius(extension,dt,brace);
   l.Request(at,extension,angle,foot,travel,Bed>.36f||rotation!=0&&(brace||tuck>=.2f||Abs(rotation)>=45&&Abs(rotation)<=315)?2:stance,dt);
  }
  public void Write(BinaryWriter w){
   w.Write((sbyte)lane);w.Write((byte)round);
   if(lane<0){w.Write(position.x);w.Write(position.y);w.Write(position.z);w.Write(turn);return;}
   w.Write((byte)stance);w.Write((sbyte)foot);w.Write((sbyte)fallDir);w.Write((sbyte)rear);
   void V(float x,float scale=10000)=>w.Write((short)Clamp(RoundToInt(x*scale),-32767,32767));
   V(at,1000);V(turn,80);V(angle);V(mouse);V(arm);V(pitch);V(sideReach);V(lay);V(seat);V(knee);V(Fold);
   V(travel);V(swap);V(legAngle,100);V(stroke);V(chill);V(hook);V(doubleK);V(extension);
   V(height,1000);V(lateral,1000);V(lift,1000);V(velocity,1000);V(rotation,60);w.Write((byte)(RoundToInt(tuck*100)+(brace?128:0)));
  }
  public static Motion Read(BinaryReader r){
   var m=new Motion{lane=r.ReadSByte(),round=r.ReadByte()};
   if(m.lane< -1||m.lane>=15)throw new InvalidDataException();
   if(m.lane<0){
    float F(){float x=r.ReadSingle();if(!(Abs(x)<500))throw new InvalidDataException();return x;}
    m.position=new Vector3(F(),F(),F());m.turn=F();return m;
   }
   m.stance=r.ReadByte();m.foot=r.ReadSByte();m.fallDir=r.ReadSByte();m.rear=r.ReadSByte();
   float V(float scale=10000)=>r.ReadInt16()/scale;
   m.at=V(1000);m.turn=V(80);m.angle=V();m.mouse=V();m.arm=V();m.pitch=V();m.sideReach=V();
   m.lay=V();m.seat=V();m.knee=V();m.Fold=V();m.travel=V();m.swap=V();m.legAngle=V(100);
   m.stroke=V();m.chill=V();m.hook=V();m.doubleK=V();m.extension=V();
   m.height=V(1000);m.lateral=V(1000);m.lift=V(1000);m.velocity=V(1000);m.rotation=V(60);int bits=r.ReadByte();m.brace=(bits&128)!=0;m.tuck=(bits&127)*.01f;
   if(Abs(m.rotation)>430||m.tuck>1||m.brace&&m.rotation==0)throw new InvalidDataException();
   if(m.stance>2||Abs(m.foot)>1||Abs(m.fallDir)>1||Abs(m.rear)!=1||Abs(m.angle)>1||Abs(m.lay)>1||m.travel<0||m.travel>1)throw new InvalidDataException();
   return m;
  }
  public void Render(Rider rider,Webbing line,float simDt=0){
   if(lane<0){
    var rot=Quaternion.Euler(0,this.turn,0);
    rider.Pose(position+up*.92f,rot,0,0,-1.41f,position+rot*left*.136f,position+rot*right*.136f,0);return;
   }
   if(rotation!=0){
    rider.order=this.swap;
    rider.Somersault(new Vector3(line.x+lateral,height,line.z+line.s),this.turn,rotation,tuck,angle,brace,velocity,line.Y,simDt);return;
   }
   int foot=this.foot,rear=this.rear;
   float swap=this.swap,travel=this.travel,legAngle=this.legAngle,knee=this.knee,stroke=this.stroke,
    lift=this.lift,lay=this.lay,Fold=this.Fold,Bed=Abs(lay),turn=this.turn;
  float chest=Max(0,lay);
  float direction=Cos(turn*Deg2Rad)<0?180:0;
  var yaw=Quaternion.Euler(0,LerpAngle(turn,direction+rear*29,chest),0);
  if(lay<0)yaw=Quaternion.Euler(0,LerpAngle(turn,direction,-lay),0);
  var f=yaw*forward;var r=yaw*right;
  float side=Clamp(angle,-.55f,.55f);
  float blend=Max(Bed,seat);
  float normalPitch=fallDir!=0?fallDir*.56f:Clamp(pitch/Tip,-1,1)*.56f;
  normalPitch=Clamp(normalPitch*(1-.72f*Abs(Sin(turn*Deg2Rad)))+sideReach*.34f,-.56f,.56f);
  Vector3 hip=new(line.x+lateral+side*Lerp(.31f,.08f,blend),height,line.z+line.s);
  hip+=f*(normalPitch*.11f*(1-blend)-lay*.32f);
  // Keep the trunk above the webbing while the pressure point moves onto the chest.
  hip.y=Max(hip.y,line.Y+.128f*blend+lift);
  if(Bed>.01f){
   float rise=line.Surface(hip.z-line.z).y-line.Y;
   hip.y+=Max(0,rise)*Bed;
  }
  if(chest>0)hip+=Quaternion.Euler(0,direction,0)*right*rear*.047f*chest;
  float offsets=(foot==0?.23f:.23f-.46f*travel)*swap;
  Vector3 Foot(int sign){
   float dz=sign*offsets;
   float raised=foot*swap*sign<0?.2f:0;
   float crossing=Sin((1-Abs(swap))*PI*.5f);
   var p=line.Surface(line.s+dz);
   float air=Clamp01(lift/.07f);
   p.x=Lerp(p.x,line.riderX,air);
   p.y=Lerp(p.y,line.Y,air)+lift+raised;
   if(foot==0)p+=r*sign*.165f*crossing;
   else if(raised>0){
    float pass=Sin(PI*Clamp01((travel-.14f)/.72f));
    float swing=Max(legAngle,pass*10);
    p+=r*sign*(.78f*Sin(swing*Deg2Rad)+.058f*pass);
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
  rider.fromKnee=stance==1; rider.Pose(hip,yaw,angle*Lerp(.42f,.13f,Abs(Sin(turn*Deg2Rad))),normalPitch,arm,Foot(-1),Foot(1),knee,mouse,angle,0,lay,seat,Fold,true,simDt);
  }
 }
}
