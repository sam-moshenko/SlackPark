using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
public partial class Park {
 const int Arena=14;
 static readonly Vector3 ring=new Vector3(2.25f,0,-2.22f);
 static readonly string[] games={"Последний на стропе","Гонка трюков"};
 int phase,leader=-1,roster,alive,match,game,cpu,botMode=2,winner=-1;
 float timer,gust=2,loss=3;
 const int EasyPool=1,HardPool=2;
 int pool=EasyPool,cupPool=EasyPool;
 static int ValidPool(int mask)=>mask>=1&&mask<=3?mask:EasyPool;
 float cupGust=2,cupLoss=3,cupAssist=1;
 static void WriteLevel(BinaryWriter w,float noise,float speed,float assist){
  w.Write(noise);w.Write(speed);w.Write(assist);
 }
 static void ReadLevel(BinaryReader r,out float noise,out float speed,out float assist){
  noise=r.ReadSingle();speed=r.ReadSingle();assist=r.ReadSingle();
  if(!(noise>=0&&noise<=20&&speed>=.4f&&speed<=30&&assist>=0&&assist<=2))throw new InvalidDataException();
 }
 bool InRound=>phase!=0&&(roster&(1<<me))!=0;
 readonly int[] orderIn=new int[4],scores=new int[7];

 int localFalls;
 float penaltyUntil;
 readonly int[] falls=new int[4];
 int arrival,enteredMatch=-1,finished=-1;
 int request,action,ack;
 readonly int[] processed=new int[4];
 static int CountBits(int mask){int n=0;while(mask>0){mask&=mask-1;n++;}return n;}
 float StartAt(int slot)=>lines[Arena].length*.5f+(slot-(CountBits(roster)+cpu-1)*.5f)*3.15f;
 bool Inside(Vector3 v)=>SqrMagnitude(new Vector3(v.x-ring.x,0,v.z-ring.z))<1.46f*1.46f;
 bool AtBoard=>line==null&&Inside(pos);
 string NameOf(int index)=>index<0?"Ничья":index==me?"Вы":index>=4?"Бот "+(index-3):"Игрок "+(index+1);
 void ResetContest(){
  if(InRound)ReturnToPark();
  phase=roster=alive=cpu=match=request=action=ack=arrival=0;leader=enteredMatch=finished=-1;
  for(int i=0;i<4;i++)processed[i]=orderIn[i]=0;
 }
 void ForgetPlayer(int id){
  if(phase>0)alive&=~(1<<id);
  orderIn[id]=processed[id]=0;
 }
 // Optional packet tail keeps the pose and wave layout unchanged.
 void WriteDrive(BinaryWriter w,bool local){
  w.Write(local?jumpAlong:cupAlong);w.Write(local?jumpAcross:cupAcross);
 }
 static void ReadDrive(BinaryReader r,out float along,out float across){
  along=across=0;
  if(r.BaseStream.Length-r.BaseStream.Position<8)return;
  along=r.ReadSingle();across=r.ReadSingle();
  if(!(along>=0&&along<=3&&across>=0&&across<=3))throw new InvalidDataException();
 }
 void WriteRequest(BinaryWriter w){w.Write(request);w.Write((byte)action);w.Write(retired);w.Write((byte)match);w.Write(enteredMatch==match?localFalls:0);WriteLevel(w,gust,loss,recenter);w.Write((byte)pool);WriteDrive(w,true);}
 void ReadRequest(BinaryReader r,int id){
  int seq=r.ReadInt32();int cmd=r.ReadByte();bool quit=r.ReadBoolean();int round=r.ReadByte();int count=r.ReadInt32();
  ReadLevel(r,out float noise,out float speed,out float assist);
  int selected=ValidPool(r.ReadByte());
  ReadDrive(r,out float along,out float across);
  if(phase==0&&id==leader&&framesNet[id].lane<0&&Inside(framesNet[id].position)){
   cupGust=noise;cupLoss=speed;cupAssist=assist;cupPool=selected;cupAlong=along;cupAcross=across;
  }
  if(game==1&&phase==2&&round==match&&(alive&(1<<id))!=0&&count>falls[id]&&count<=1+roundClock/1.39f){
   scores[id]-=count-falls[id];falls[id]=count;
  }
  if(quit&&match==round&&game==1&&phase==2)alive&=~(1<<id);
  if(seq>processed[id]){
   processed[id]=seq;
   if(id==leader&&phase==0&&framesNet[id].lane<0&&Inside(framesNet[id].position))Choose(cmd);
  }
 }
 void Ask(int cmd){
  if(me!=leader||phase!=0)return;
  if(!guest)Choose(cmd);
  else if(request==ack){action=cmd;request++;}
 }
 void Choose(int cmd){
  if(cmd==1||cmd==2)game=cmd-1;
  if(cmd==3)cpu=Min(4-CountBits(roster),cpu+1);
  if(cmd==4)cpu=Max(0,cpu-1);
  if(cmd==5)botMode=botMode%4+1;
  if(cmd!=6||CountBits(roster)+cpu<2||leader<0)return;
  if(leader==me){cupGust=gust;cupLoss=loss;cupAssist=recenter;cupPool=pool;cupAlong=jumpAlong;cupAcross=jumpAcross;}
  phase=1;match=(match+1)%256;timer=3;winner=-1;
  alive=roster|(((1<<cpu)-1)<<4);
  System.Array.Clear(falls,0,falls.Length);System.Array.Clear(scores,0,scores.Length);award=-1;roundClock=taskTime=0;
  Debug.Log($"Cup start {match} humans {roster} bots {cpu} leader {leader} game {game}");
 }
 void WriteContest(BinaryWriter w){
  w.Write((byte)phase);w.Write((sbyte)leader);w.Write((byte)roster);w.Write((byte)alive);
  w.Write((byte)match);w.Write((byte)game);w.Write((byte)cpu);w.Write((byte)botMode);
  w.Write((sbyte)winner);w.Write(timer);w.Write((byte)trick);w.Write((sbyte)award);w.Write(roundClock);w.Write(taskTime);
  if(phase==0&&leader==me)WriteLevel(w,gust,loss,recenter);else WriteLevel(w,cupGust,cupLoss,cupAssist);
  w.Write((byte)(phase==0&&leader==me?pool:cupPool));
  w.Write((byte)comboMask);
  foreach(var v in scores)w.Write(v);
  foreach(var v in processed)w.Write(v);
 }
 void ReadContest(BinaryReader r){
  int p=r.ReadByte(),captain=r.ReadSByte(),mask=r.ReadByte(),playing=r.ReadByte();
  int id=r.ReadByte(),g=r.ReadByte(),bots=r.ReadByte(),kind=r.ReadByte(),win=r.ReadSByte();
  float left=r.ReadSingle();int target=r.ReadByte(),who=r.ReadSByte();
  if(target>=tricks.Length||who>6||who< -1)throw new InvalidDataException();
  trick=target;award=who;roundClock=r.ReadSingle();taskTime=r.ReadSingle();
  if(p>3||captain< -1||captain>3||mask>15||playing>127||g>1||bots>3||kind<1||kind>4||win>6||!(Abs(left)<100))throw new InvalidDataException();
  ReadLevel(r,out cupGust,out cupLoss,out cupAssist);
  cupPool=ValidPool(r.ReadByte());comboMask=r.ReadByte()&127;
  if(InRound&&p==0)ReturnToPark();
  phase=p;leader=captain;roster=mask;alive=playing;match=id;game=g;cpu=bots;botMode=kind;winner=win;timer=left;
  for(int i=0;i<7;i++)scores[i]=r.ReadInt32();
  for(int i=0;i<4;i++){int n=r.ReadInt32();if(i==me)ack=n;}
 }
 void ReturnToPark(){
  Leave(ring+back*2.08f+right*((me-1.5f)*.65f));
  last=null;orbit=yaw=0;enteredMatch=-1;finished=match;
 }
 void Enroll(){
  roster=0;leader=-1;
  for(int i=0;i<4;i++){
   bool here=i==0?AtBoard:present[i]&&framesNet[i].lane<0&&Inside(framesNet[i].position);
   if(!here){orderIn[i]=0;continue;}
   if(orderIn[i]==0)orderIn[i]=++arrival;
   roster|=1<<i;
   if(leader<0||orderIn[i]<orderIn[leader])leader=i;
  }
  cpu=leader<0?0:Min(cpu,4-CountBits(roster));
 }
 void ContestTick(float dt){
  if(!guest&&phase==0)Enroll();
  if(phase==0)return;
  if(InRound&&enteredMatch!=match&&phase<=2){
   localFalls=0;penaltyUntil=0;enteredMatch=match;finished=-1;retired=false;remount=0;Menu(0);
   Mount(lines[Arena],StartAt(CountBits(roster&((1<<me)-1))));
   angle=0;
  }
  if(phase==3&&InRound&&finished!=match)ReturnToPark();
  if(phase==2){
   roundClock+=dt;
   if(game==1&&InRound&&!retired&&(alive&(1<<me))!=0){
    remount=falling||line==null?remount+dt:0;
    if(remount>1.4f){
     Mount(lines[Arena],StartAt(CountBits(roster&((1<<me)-1))));
     angle=0;remount=0;
    }
   }
  }
  if(guest)return;
  if(phase!=2||game==0)timer-=dt;
  if(phase==1&&timer<=0){phase=2;timer=45;if(game==1)NextTask(-1);}
  if(phase==3&&timer<=0){phase=roster=alive=cpu=0;leader=-1;return;}
  if(phase!=2)return;
  if(game==1){TrickTick(dt);return;}
  int best=-1;
  for(int i=0;i<7;i++){
   if((alive&(1<<i))==0)continue;
   var body=i==0?(falling?null:line):i<4?visitors[i].body:helpers[i-4].body;
   if(body==null||i==0&&line!=lines[Arena]||i>0&&i<4&&visitors[i].source!=lines[Arena]){
    alive&=~(1<<i);continue;
   }
   best=i;
  }
  if(CountBits(alive)<=1||timer<=0)EndMatch(CountBits(alive)==1?best:-1);
 }
 void EndMatch(int player){
  phase=3;timer=4;winner=player;
  Debug.Log($"Cup result {match} winner {winner} scores {string.Join(",",scores)}");
 }
 bool ContestInput(){
  if(phase!=0&&(menu==3||menu==6))Menu(0);
  if(AtBoard&&phase==0&&menu==0&&Input.GetKeyDown(KeyCode.G))Menu(3);
  if((menu==3||menu==6)&&(!AtBoard||phase!=0))Menu(0);
  return InRound&&phase==1;
 }
 void BuildBoard(){
  for(int i=0;i<56;i++){
   float t=i*360f/56;var q=Quaternion.Euler(0,t,0);
   var tile=Shape("Start circle","fff074",ring+up*.029f+q*forward*1.46f,new Vector3(.167f,.037f,.161f));
   tile.rotation=q;
   tile.GetComponent<Renderer>().sharedMaterial.EnableKeyword("_EMISSION");
   tile.GetComponent<Renderer>().sharedMaterial.SetColor("_EmissionColor",new Color(.92f,.44f,.02f));
  }
  Vector3 c=ring+forward*1.62f+up*1.34f;
  void Bar(string col,float x,float y,float z,float w,float h,float depth){
   Shape("Cup board",col,c+new Vector3(x,y,z),new Vector3(w,h,depth));
  }
  foreach(int dir in new[]{-1,1})Bar("91512c",dir*.89f,-.37f,0,.13f,1.94f,.16f);
  Bar("dd9350",0,0,0,2.52f,1.3f,.15f);
  Bar("123440",0,0,-.09f,2.38f,1.16f,.05f);
  Bar("653827",0,.69f,0,2.78f,.13f,.44f);
  Bar("ffb839",0,.615f,-.19f,2.7f,.05f,.04f);
  for(int i=0;i<5;i++)Bar("ffbf35",0,.32f-.078f*i,-.14f,.53f-i*.08f,.082f,.05f);
  Bar("ffbf35",0,-.09f,-.14f,.075f,.22f,.05f);
  Bar("ffbf35",0,-.22f,-.14f,.34f,.067f,.05f);
  foreach(int sign in new[]{-1,1}){
   Bar("ffd96e",sign*.315f,.205f,-.14f,.09f,.18f,.04f);
   Bar("ffd96e",sign*.245f,.11f,-.14f,.16f,.065f,.04f);
   for(int k=0;k<3;k++)Bar(k%2==0?"1db8a6":"fef1bd",sign*(.64f+.156f*k),-.28f,-.14f,.135f,.22f+.14f*k,.04f);
  }
 }
}
