using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
public partial class Park {
 const int Slots=3;
 int mountId;
 bool rooms;
 readonly Team squad=new Team();
 readonly Visitor[] visitors=new Visitor[4];
 readonly Visitor[] helpers=new Visitor[Slots];

 static readonly string[] modes={"По стропе","Спокойный","Активный","Соперник","Повторяльщик"};
 class Team {
  public int count=1;
  public int[] kind={0,4,4},delay={5,10,20};
  readonly Motion[] history=new Motion[362];
  int cursor,size;
  public void Record(Motion m){
   if(size>0&&(history[cursor].round!=m.round||history[cursor].lane!=m.lane))size=0;
   cursor=(cursor+1)%history.Length;history[cursor]=m;size=Min(size+1,history.Length);
  }
  public Motion Echo(int index){
   int back=delay[index]*12;
   return size<=back?Neutral():history[(cursor-back+history.Length)%history.Length];
  }
 }
 static Motion Neutral()=>new Motion{rear=-1,swap=1,arm=-.12f,extension=.8425f,legAngle=10};
 class Visitor {
  public Rider avatar;
  public Webbing source,body;
  public Motion move=new Motion{lane=-1};
  public int round=-1,style=-1;public uint syncFrame;
  public float age,lean,rate,stress;
  public bool down;
  public void Hide(){
   if(body!=null){source.RemoveGuest(body);}
   body=source=null;
   if(avatar!=null){if(avatar.loose)avatar.Reset();avatar.Show(false);}
   move.lane=-1;down=false;round=-1;
  }
  public void Attach(Webbing l,Motion m,int mode){
   if(source!=l||round!=m.round||mode!=style){
    Hide();round=m.round;style=mode;source=l;age=lean=rate=stress=0;
    if(l!=null)body=l.AddGuest(m.at);
    avatar.Snap();avatar.Show(true);
   }
   move=m;
  }
  float smoothStep;
  public Vector3 rendered;
  public void Draw(){
   if(down||round<0)return;
   if(body!=null)move.Body(body);
   if(body==null){
    var f=move;
    rendered=Distance(rendered,f.position)>2?f.position:Lerp(rendered,f.position,1-Exp(-20*Time.deltaTime));
    f.gait=smoothStep=Lerp(smoothStep,f.gait,1-Exp(-42*Time.deltaTime));
    f.position=rendered;f.Render(avatar,null);
   }else move.Render(avatar,body);
  }
  public void Drop(){
   down=true;avatar.Fall(new Vector3(lean>0?1.7f:-1.7f,Clamp(body.vy,-2,2),.1f));
   source.RemoveGuest(body);body=null;
  }
 }
 void SetupTeam(){
  rooms=true;coop=false;Application.runInBackground=true;
  for(int i=0;i<4;i++){
   visitors[i]=new Visitor{avatar=new Rider(new[]{"db4d21","466bde","903cbd","13a2a0"}[i])};
   visitors[i].avatar.Show(false);
  }
  BuildBoard();
  for(int i=0;i<helpers.Length;i++){
   helpers[i]=new Visitor{avatar=new Rider(new[]{"169881","bb4171","b87316"}[i])};
   helpers[i].avatar.Show(false);
  }
  OpenRoom();
 }
 float FindSpot(Webbing l,float requested,int slot){
  float best=-1,score=-999;
  for(float t=.8f;t<l.length-.74f;t+=.2f){
   float distance=l.length;
   if(l==line&&!falling)distance=Min(distance,Abs(t-l.s));
   foreach(var peer in visitors)if(peer.source==l)distance=Min(distance,Abs(t-peer.body.s));
   for(int i=0;i<helpers.Length;i++)if(i!=slot&&helpers[i].source==l&&helpers[i].body!=null)
    distance=Min(distance,Abs(t-helpers[i].body.s));
   float value=distance-.36f*Abs(t-requested);
   if(distance>=1.32f&&value>score){score=value;best=t;}
  }
  return best;
 }
 void Bots(Team team,Motion owner,int offset,float dt){
  team.Record(owner);
  for(int i=0;i<Slots;i++){
   int slot=i+offset;
   var b=helpers[slot];
   if(i>=team.count||owner.lane<0){if(b.round>=0)b.Hide();continue;}
   Webbing l=lines[owner.lane];
   int mode=team.kind[i]==0?1+owner.lane/5:team.kind[i];
   bool fresh=b.source!=l||b.round!=owner.round||b.style!=mode;
   float at=StartAt(CountBits(roster)+i);
   if(at<0){if(b.round>=0)b.Hide();continue;}
   Motion m=mode==4?team.Echo(i):Neutral();
   m.lane=owner.lane;m.at=at;m.round=owner.round;
   b.Attach(l,m,mode);
   if(b.down){
    if(game==1&&(b.age+=dt)>=1.4f)b.Hide();
    continue;
   }
   b.age+=dt;
   float attack=0;
   if(game==1){BotTrick(ref m,i,mode);}
   else if(mode!=4){
    m.turn=180;m.swap=-1;
    float period=mode==2?3.25f:1.14f+.18f*i;
    float beat=Repeat(b.age+.27f*i,period);
    float scale=phase!=2||mode==1?0:mode==2?.50f:1;
    float push=beat<.32f?-1:beat<.67f?1:0;
    m.stroke=scale*push;m.extension+=m.stroke*(push<0?.39f:.145f);
    m.arm+=m.stroke*(push<0?.72f:1.2f);
    attack=m.stroke*(Abs(owner.angle)>.03f?Sign(owner.angle):Sign(Sin(b.age*1.3f)))*.26f;
   }
   // Only the movement is copied. Each bot reacts to its own point on the tape.
   float target=attack+.014f*Sin(b.age*2+i);
   float correction=Clamp((target-b.lean)*11-b.rate*3.9f,-3.5f,3.5f);
   b.rate+=(correction-Clamp(b.body.vx,-2,2)*4.4f)*dt;b.lean+=b.rate*dt;
   
   m.angle=b.lean;m.mouse=Clamp(correction*.41f,-1,1);m.sideReach=m.mouse*Sin(m.turn*Deg2Rad);
   var physics=leader==0?line:visitors[leader].body;
   if(physics!=null&&phase==2){
    float work=physics.Work;
    b.stress=Max(0,b.stress+work/570f+dt*(Abs(owner.angle)*1.46f-.14f-b.stress*.16f));
   }
   if(phase==2&&(Abs(b.lean)>.8f||b.stress>.8f+.41f*mode)&&b.body.load>80&&b.age>1){
    if(game==1){scores[4+i]--;if(roomTest)botTestFalls++;botFlight[i]=0;b.age=0;b.move.lane=-1;}
    b.Drop();continue;
   }
   b.move=m;m.Apply(b.body,dt);
  }
 }
 void TeamStep(float dt){
  for(int i=0;i<4;i++){
   var peer=visitors[i];
   if(!present[i]||i==me){if(peer.round>=0)peer.Hide();continue;}
   var m=framesNet[i];
   var l=m.lane<0?null:lines[m.lane];
   if(l!=null){
    m.at=Clamp(m.at,.54f,l.length-.54f);
    if(peer.source==l&&peer.round==m.round)m.at=MoveTowards(peer.body.s,m.at,dt*(m.lift>.01f?10:3));
   }
   peer.Attach(l,m,0);
   if(l!=null){m.Apply(peer.body,dt);if(guest&&latest!=peer.syncFrame){peer.syncFrame=latest;peer.body.Reconcile(m.height,m.velocity);}}
  }
  if(!guest){
   squad.count=phase==1||phase==2?cpu:0;
   Motion refPose=leader>0?framesNet[leader]:Capture();
   if(refPose.lane!=Arena)refPose=Neutral();
   refPose.lane=Arena;refPose.round=match;
   for(int i=0;i<Slots;i++)squad.kind[i]=botMode;
   Bots(squad,refPose,0,dt);
  }else foreach(var b in helpers)if(b.body!=null)b.move.Apply(b.body,dt);
  foreach(var l in lines){
   if(l==line&&!falling)continue;
   if(l.Occupied){if(!l.ringing)l.Release();l.FreeStep(dt);}
   else if(l.ringing)l.Ring(dt);
  }
 }
 void DrawTeam(){
  foreach(var peer in visitors)peer.Draw();
  for(int i=0;i<helpers.Length;i++){
   var b=helpers[i];
   if(phase==0&&i<cpu){
    var idle=Neutral();idle.lane=-1;idle.turn=180;
    idle.position=ring+forward*.77f+right*((i-(cpu-1)*.5f)*.72f);
    b.avatar.Show(true);idle.Render(b.avatar,null);
   }else if(b.round<0)b.avatar.Show(false);
   else b.Draw();
  }
 }
}
