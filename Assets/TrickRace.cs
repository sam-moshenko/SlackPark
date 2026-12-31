using UnityEngine;
using static UnityEngine.Mathf;
public partial class Park {
 const int Goal=20;
 static readonly string[] tricks={"Нидроп","Сит","Крук","Чест","Бэк","Чилл","Складка","Экспозиция","Бэк с зацепом",
  "Сальто вперёд","Сальто назад","Боковое сальто",
  "Нидроп → Крук","Бэк → Чилл","Сит → Складка","Чест → Нидроп","Сальто вперёд → Сит","Сальто назад → Нидроп"};
 static readonly string[] tips={"Q","E","Нидроп → нажми W","Мышь вперёд из стойки","Мышь назад, ноги вверх","Бэк + E","Сит + мышь вперёд","На стопах · A или D до 90°","Бэк + Q",
  "На взлёте мышь вперёд · раскройся на стопы","На взлёте мышь назад · раскройся на стопы",
  "Из экспозиции · сальто на стопы"};
 const int FirstFlip=9,FirstCombo=12;
 static readonly int[] comboA={0,4,1,3,9,10},comboB={2,5,6,0,1,0};
 int comboMask;
 readonly byte[] lastLanding=new byte[7];
 readonly int[] startMount=new int[7];
 readonly float[] stageAt=new float[7];
 int TargetFor(int slot)=>trick<FirstCombo?trick:((comboMask&(1<<slot))==0?comboA:comboB)[trick-FirstCombo];
 static bool FlipMatch(Motion m,int target,byte before)=>m.lane==Arena&&m.flips!=before&&
   m.rotation==0&&m.flipDir==(target==9?1:target==10?-1:2);
 static int PickTask(int mask,int previous){
  int lo=mask==HardPool?FirstFlip:0,hi=mask==EasyPool?FirstFlip:tricks.Length;
  if(previous<lo||previous>=hi)return Random.Range(lo,hi);
  int pick=Random.Range(lo,hi-1);
  return pick>=previous?pick+1:pick;
 }
 int trick,award=-1,serial;
 float roundClock,taskTime,remount;
 bool retired;
 readonly bool[] armed=new bool[7];
 readonly float[] held=new float[7];
 static bool Matches(Motion m,int id){
  if(m.lane!=Arena||m.hang>0||m.rotation!=0)return false;
  bool upright=Abs(m.lay)<.04f;
  switch(id){
   case 0:return upright&&m.knee>.94f&&m.doubleK<.05f;
   case 1:return upright&&m.seat>.94f&&m.Fold<.1f;
   case 2:return upright&&m.knee>.94f&&m.doubleK>.95f;
   case 3:return m.lay>.94f;
   case 4:return m.lay<-.94f&&m.chill<.05f&&m.hook<.05f;
   case 5:return m.lay<-.94f&&m.chill>.94f;
   case 6:return upright&&m.seat>.94f&&m.Fold>.9f;
   case 7:return upright&&m.knee<.04f&&m.seat<.04f&&m.foot==0&&Abs(Cos(m.turn*Deg2Rad))<.15f;
   case 8:return m.lay<-.94f&&m.hook>.94f;
   default:return false;
  }
 }
 Motion Current(int i)=>i==0?Capture():i<4?framesNet[i]:helpers[i-4].body==null?new Motion{lane=-1}:helpers[i-4].move;
 void NextTask(int who){
  award=who;taskTime=0;
  trick=PickTask(cupPool,trick);comboMask=0;serial++;
  for(int i=0;i<7;i++){
   Motion m=Current(i);held[i]=stageAt[i]=0;
   startMount[i]=m.round;lastLanding[i]=m.flips;
   armed[i]=!Matches(m,TargetFor(i));
  }
  System.Array.Clear(botFlight,0,3);
 }
 bool AdvanceTask(int i,Motion m,float dt){
  int bit=1<<i;
  if(m.lane!=Arena||m.round!=startMount[i]){
   comboMask&=~bit;held[i]=0;armed[i]=true;
   startMount[i]=m.round;lastLanding[i]=m.flips;stageAt[i]=taskTime;
   return false;
  }
  int target=TargetFor(i);
  bool done=target>=FirstFlip?FlipMatch(m,target,lastLanding[i]):Matches(m,target);
  lastLanding[i]=m.flips;
  if(!done){held[i]=0;armed[i]=true;return false;}
  if(!armed[i])return false;
  held[i]+=dt;
  if(target<FirstFlip&&held[i]<.10f)return false;
  if(trick<FirstCombo||(comboMask&bit)!=0)return true;
  comboMask|=bit;held[i]=0;stageAt[i]=taskTime;armed[i]=!Matches(m,TargetFor(i));
  return false;
 }
 void TrickTick(float dt){
  if(CountBits(alive)<2||(alive&15)==0){EndMatch(-1);return;}
  taskTime+=dt;
  int first=-1;
  // The host samples all competitors on the same fixed tick. Rotate exact ties.
  for(int j=0;j<7;j++){
   int i=(serial+j)%7;
   if((alive&(1<<i))==0)continue;
   if(AdvanceTask(i,Current(i),dt)&&first<0)first=i;
  }
  if(first>=0){
   if(++scores[first]>=Goal){EndMatch(first);return;}
   NextTask(first);
  }else if(taskTime>(trick>=FirstFlip?25:15))NextTask(-1);
 }
 void Retire(){
  retired=true;Leave(ring+Vector3.back*2.3f);
  if(!guest)alive&=~1;
 }
 readonly float[] botFlight=new float[3];
 readonly byte[] botLanded=new byte[3];
 void BotTrick(ref Motion m,int slot,int mode){
  float at=m.at;int lane=m.lane,id=m.round;
  m=Neutral();m.at=at;m.round=id;m.lane=lane;
  m.flips=botLanded[slot];
  if(phase!=2||helpers[slot].down)return;
  int target=TargetFor(slot+4);
  float elapsed=taskTime-stageAt[slot+4];
  float response=mode==1?4.7f:mode==2?2.9f:mode==3?1.85f:1.2f;
  if(target>=FirstFlip){
   var body=helpers[slot].body;
   ref float start=ref botFlight[slot];
   if(start>elapsed)start=0;
   if(start==0){
    float pump=Clamp01((elapsed-response)*2);
    m.extension-=.22f*Sin(PI*pump);
    if(elapsed<response+1.1f||body.airborne||body.load<100)return;
    start=elapsed;body.vy=4.3f;
   }
   float age=elapsed-start;
   if(age>.15f&&!body.airborne){
    if(age>=.77f){m.flips=++botLanded[slot];m.flipDir=(sbyte)(target==9?1:target==10?-1:2);}
    start=0;return;
   }
   float u=Clamp01(age/.78f);
   m.rotation=(target==10?-1:1)*Max(.1f,360*SmoothStep(0,1,u));
   if(target==11)m.turn=90;
   m.tuck=.8f*Sin(PI*u);m.extension=AirModel.Radius(m.rotation,m.tuck);
   return;
  }
  float t=SmoothStep(0,1,InverseLerp(response-.68f,response,elapsed+.19f*Sin(serial*2.7f+slot*4.3f)));
  switch(target){
   case 0:case 2:
    m.stance=1;m.knee=Clamp01(t*1.8f);m.doubleK=target==2?Clamp01(2*t-1):0;break;
   case 1:case 6:
    m.stance=2;m.seat=Clamp01(t*1.6f);m.Fold=target==6?Clamp01(t*2-1):0;break;
   case 3:m.lay=t;break;
   case 7:m.turn=-90*t;break;
   default:m.lay=-t;m.chill=target==5?t:0;m.hook=target==8?t:0;break;
  }
  m.extension=.8425f-.39f*m.knee-.68f*m.seat-.666f*Abs(m.lay);
 }
}

