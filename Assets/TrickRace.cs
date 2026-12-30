using UnityEngine;
using static UnityEngine.Mathf;
public partial class Park {
 const int Goal=20;
 static readonly string[] tricks={"Нидроп","Сит","Крук","Чест","Бэк","Чилл","Складка","Экспозиция","Бэк с зацепом"};
 static readonly string[] tips={"Q","E","Нидроп → держи W","Мышь вперёд из стойки","Мышь назад, ноги вверх","Бэк + E","Сит + мышь вперёд","На стопах · A или D до 90°","Бэк + Q"};
 int trick,award=-1,serial;
 float roundClock,taskTime,remount;
 bool retired;
 readonly bool[] armed=new bool[7];
 readonly float[] held=new float[7];
 static bool Matches(Motion m,int id){
  if(m.lane!=Arena||m.rotation!=0)return false;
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
   default:return m.lay<-.94f&&m.hook>.94f;
  }
 }
 Motion Current(int i)=>i==0?Capture():i<4?framesNet[i]:helpers[i-4].body==null?new Motion{lane=-1}:helpers[i-4].move;
 void NextTask(int who){
  award=who;taskTime=0;
  int next=Random.Range(0,tricks.Length-1);
  trick=next>=trick?next+1:next;
  serial++;
  for(int i=0;i<7;i++){held[i]=0;armed[i]=(alive&(1<<i))!=0&&!Matches(Current(i),trick);}
 }
 void TrickTick(float dt){
  if(CountBits(alive)<2||(alive&15)==0){EndMatch(-1);return;}
  taskTime+=dt;
  int first=-1;
  // The host samples all competitors on the same fixed tick. Rotate exact ties.
  for(int j=0;j<7;j++){
   int i=(serial+j)%7;
   if((alive&(1<<i))==0)continue;
   bool done=Matches(Current(i),trick);
   if(!done){held[i]=0;armed[i]=true;}
   else if(armed[i]){
    held[i]+=dt;
    if(held[i]>=.10f&&first<0)first=i;
   }
  }
  if(first>=0){
   if(++scores[first]>=Goal){EndMatch(first);return;}
   NextTask(first);
  }else if(taskTime>15)NextTask(-1);
 }
 void Retire(){
  retired=true;Leave(ring+Vector3.back*2.3f);
  if(!guest)alive&=~1;
 }
 void BotTrick(ref Motion m,int slot,int mode){
  float at=m.at;int lane=m.lane,id=m.round;
  m=Neutral();m.at=at;m.round=id;m.lane=lane;
  if(phase!=2)return;
  float response=mode==1?4.7f:mode==2?2.9f:mode==3?1.85f:1.2f;
  float t=SmoothStep(0,1,InverseLerp(response-.68f,response,taskTime+.19f*Sin(serial*2.7f+slot*4.3f)));
  switch(trick){
   case 0:case 2:
    m.stance=1;m.knee=Clamp01(t*1.8f);m.doubleK=trick==2?Clamp01(2*t-1):0;break;
   case 1:case 6:
    m.stance=2;m.seat=Clamp01(t*1.6f);m.Fold=trick==6?Clamp01(t*2-1):0;break;
   case 3:m.lay=t;break;
   case 7:m.turn=-90*t;break;
   default:m.lay=-t;m.chill=trick==5?t:0;m.hook=trick==8?t:0;break;
  }
  m.extension=.8425f-.39f*m.knee-.68f*m.seat-.666f*Abs(m.lay);
 }
}
