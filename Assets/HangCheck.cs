using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
public partial class Park {
 void HangCheck(){
  int errors=0,count=0;
  const float dt=1f/120;
  void Test(bool ok,string label){count++;if(!ok){errors++;Debug.LogError("FAILED "+label);}}
  void Tick(int i=0,int period=165){
   bool tall=i>120&&i%period>=period/2;
   HangTick(dt,tall);Pump(tall,i>120&&!tall,dt);
   line.Stance(0,0,stance,dt);line.Step(dt,.8425f+pose,0);
   pos=line.Point;OnTape(dt,0,0);
  }
  bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-poseFrames")>=0;
  void Shot(string name,float azimuth){
   if(!film)return;
   orbit=azimuth;viewPitch=8;zoom=2.9f;focus=new Vector3(line.riderX,line.body,line.z+line.s);
   line.Draw();LateUpdate();pendingShot=name;RoomShot();
  }
  foreach(int view in new[]{1,-1})foreach(int yaw in new[]{0,180,-90,90})foreach(int side in new[]{0,-1,1}){
   Mount(lines[12],10,view);turn=yaw;angle=0;flipped=yaw>0;swap=flipped?-1:1;
   SeatInput(side==0,side);
   for(int i=0;i<140;i++){Tick();if(view==1&&yaw==0&&i<48&&i%8==0)Shot("start"+side+"-"+i,34);}
   Test(hanging&&!entry&&!snapped&&hang==1&&seat==1,"entry");
   if(view==1&&yaw==0){Shot("hang"+side,24);Shot("front"+side,168);}
   var a=rider.HookAnkle(-1);var b=rider.HookAnkle(1);
   Test(a.y<line.Y-.15f&&b.y<line.Y-.15f,"ankle height");
   Test(side==0?(a.x-line.x)*(b.x-line.x)<0:Min((a.x-line.x)*side*view,(b.x-line.x)*side*view)>.04f,$"edge {view} {yaw} {side}");
   if(side!=0){
    Test(Abs(rider.Center.x-line.riderX)<.005f,"no butt drift");
    int close=-hangSide;
    var inner=rider.HookAnkle(close);var outer=rider.HookAnkle(-close);
    Test(inner.y>outer.y&&Abs(inner.x-line.x)<Abs(outer.x-line.x),"inner foot");
    foreach(int input in new[]{-1,1}){
     stroke=input;OnTape(dt,0,0);
     float innerDelta=(rider.HookAnkle(close).y-inner.y)*input;
     float outerDelta=(rider.HookAnkle(-close).y-outer.y)*input;
     Test(innerDelta>.025f&&Abs(outerDelta-2*innerDelta)<.003f,"both feet swing "+innerDelta+" "+outerDelta);
     Test((rider.HookAnkle(-close).y-outer.y)*input>.025f,"free foot");
    }
    stroke=0;
   }
   using(var buf=new MemoryStream()){
    Capture().Write(new BinaryWriter(buf));buf.Position=0;var m=Motion.Read(new BinaryReader(buf));
    Test(m.hang==1&&m.hangSide==hangSide&&m.stance==2,"wire");
   }
   comboLock=false;SeatInput(true,0);SeatInput(false,0);if(side==0)ChangeStance(1);Tick();
   Test(hanging&&pitch==0&&!TrySpin(dt),"locked");
   ChangeStance(2);for(int i=0;i<110;i++)Tick();
   Test(!Hanging&&seat==1,"sit");
   comboLock=false;SeatInput(true,0);for(int i=0;i<100;i++)Tick();
   Test(hanging&&hangSide==0&&!snapped,"sit to korean");
  }
  foreach(int sign in new[]{1,-1})foreach(int key in new[]{1,-1}){
   Mount(lines[12],10);angle=0;turn=sign*90;flipped=sign>0;swap=-sign;
   OnTape(dt,key,0);Test(foot==key,"free");pitch=.48f*key;
   for(int i=0;i<110;i++)OnTape(dt,key,0);
   OnTape(dt,0,0);Test(Abs(line.s-10-key*.28f)<.005f&&swap==-sign,"shuffle");
  }
  foreach(int lane in new[]{1,7,12}){
   var l=lines[lane];
   int lowest=-1;float descent=0;
   Mount(l,l.length/2);angle=0;
   for(int i=0;i<1200;i++){
    float previous=l.speed;Tick(i);
    descent=Max(previous,descent);
    if(previous>0&&l.speed<=0&&l.load>900&&descent>.38f){lowest=i;break;}
    if(l.speed<0)descent=0;
   }
   Test(lowest>0,"real trough "+lane);
   foreach(int offset in new[]{-7,0,6})foreach(int edge in new[]{-1,0,1}){
    Mount(l,l.length/2);angle=0;
    for(int i=0;i<=lowest+offset;i++)Tick(i);
    SeatInput(edge==0,edge);
    for(int i=1;i<=18&&!snapped;i++)Tick(lowest+offset+i);
    Test(snapped&&l.airborne&&l.clearance>.05f,$"trough lane {lane} side {edge} offset {offset} clearance {l.clearance}");
   }
   foreach(int edge in new[]{-1,0,1}){
    Mount(l,l.length/2);angle=0;
    bool late=false;
    for(int i=0;i<1600;i++){
     Tick(i);
     if(i<180||l.vy<.6f||l.speed>-.25f||l.airborne||bottomWindow>0||reboundWindow<=0)continue;
     float upward=l.vy,age=.38f-reboundWindow;
     SeatInput(edge==0,edge);
     late=snapped&&l.airborne&&l.vy==upward&&l.load==0;
     Debug.Log($"Upstroke {lane} {edge} speed {upward} age {age}");
     break;
    }
    Test(late,$"late release {lane} {edge}");
   }
   foreach(int edge in new[]{-1,0,1})foreach(bool release in new[]{false,true}){
    if(release&&edge!=0)continue;
    Mount(l,l.length/2);angle=0;
    bool hit=false;
    for(int i=0;i<1200;i++){
     Tick(i);
     if(descentMemory>0&&l.load>990&&Abs(l.vy)<1.55f&&!l.airborne){
      SeatInput(edge==0,edge);hit=snapped&&l.load==0&&l.airborne&&Capture().snap;break;
     }
    }
    for(int i=0;i<160;i++){if(release&&i==13)SeatInput(false,0);Tick();}
    Debug.Log($"Hang lane {lane} snap {hit} cancel {release} seat {seat} speed {l.vy}");
    Test(hit&&hanging!=release&&(release?seat==0:seat==1),"line snap "+lane);
   }
   foreach(int side in new[]{-1,0,1}){
    int period=lane==1?70:lane==7?200:165;
    Mount(l,l.length/2);angle=0;SeatInput(side==0,side);
    bool leftAir=false;
    for(int i=0;i<1800&&Hanging;i++){
     bool was=hanging,air=l.airborne;
     Tick(i,period);
     if(i==119)Test(hanging&&seat==1,"stay on line");
     if(was&&!hanging)leftAir=air;
    }
    Test(leftAir&&!Hanging&&stance==0,"air exit "+lane);
    bool landed=false;
    for(int i=0;i<360;i++){
     Tick();
     if(i<180&&seat==0&&!l.airborne&&l.load>100)landed=true;
    }
    Test(landed&&seat==0&&float.IsFinite(l.body)&&!l.airborne,"settled "+lane);
   }
  }
  foreach(int side in new[]{-1,1}){
   Mount(lines[12],9);ChangeStance(2);for(int i=0;i<100;i++)Tick();
   SeatInput(false,side);for(int i=0;i<110;i++)Tick();
   Test(hanging&&hangSide==side&&hang==1,"sit to butt");
   ChangeStance(2);for(int i=0;i<100;i++)Tick();
   ChangeStance(2);for(int i=0;i<100;i++)Tick();
   ChangeStance(1);for(int i=0;i<100;i++)Tick();
   SeatInput(true,0);SeatInput(false,side);
   Test(!Hanging&&knee==1,"knee guard");
   OnTape(dt,1,0);for(int i=0;i<120;i++)Tick();
   Test(crook,"crook tap");
   ChangeStance(side<0?1:2);for(int i=0;i<120;i++)Tick();
   Test(!crook&&doubleK==0&&knee==0&&stance==(side<0?0:2),"crook exit");
   Mount(lines[12],9);SeatInput(false,side);for(int i=0;i<100;i++)Tick();
   ChangeStance(1);for(int i=0;i<120;i++)Tick();
   Test(!Hanging&&stance==1&&knee==1&&seat==0,"butt knee");
   Mount(lines[12],9);pitch=side*1.15f;
   for(int i=0;i<100;i++)Tick();
   SeatInput(true,0);SeatInput(false,side);
   Test(!Hanging&&Bed==1,"torso guard");
  }
  foreach(int yaw in new[]{0,90,180})foreach(int target in new[]{1,2}){
   Mount(lines[12],9);ChangeStance(1);
   for(int i=0;i<100;i++)Tick();
   OnTape(dt,1,0);for(int i=0;i<120;i++)Tick();
   for(int i=0;i<220&&Abs(turn)<yaw;i++)OnTape(dt,0,-1);
   float startTurn=turn;
   ChangeStance(target);for(int i=0;i<120;i++)Tick();
   Test(Abs(startTurn)==yaw&&turn==startTurn&&doubleK==0&&knee==0&&stance==(target==1?0:2),$"crook heading {yaw} target {target} start {startTurn} end {turn}");
  }
  foreach(int facing in new[]{-1,1})foreach(int edge in new[]{-1,0,1}){
   void ReadySeat(){
    Mount(lines[12],10,facing);angle=0;SeatInput(edge==0,edge);
    for(int i=0;i<340;i++)Tick();
   }
   foreach(int dir in new[]{-1,1}){
    ReadySeat();
    for(int i=0;i<2400&&(line.airborne||Abs(line.vy)>.05f);i++)Tick();
    Test(!line.airborne&&Abs(line.vy)<=.05f,"contact setup");
    PitchInput(dir*1.06f,5);
    for(int i=0;i<140;i++){TrySpin(dt);Tick();}
    bool allowed=edge==0||dir<0;
    Test(allowed?prone&&lay==dir&&!Hanging&&backMode==0:hanging&&Bed==0,$"rest {edge} {dir} {facing} hang {hang} prone {prone} lay {lay} air {line.airborne} peak {hangPeak} pitch {pitch}");
    ReadySeat(); bool launched=false;
    for(int i=0;i<2000;i++){
     if(line.airborne&&line.vy>1.6f&&line.clearance>.12f&&CanLaunchHang){
      PitchInput(dir*3.8f,5);launched=TrySpin(dt);break;
     }
     Tick(i);
    }
    if(launched)for(int i=0;i<12;i++)RotateInAir(dt);
    Test(launched&&spinDir==dir&&group>.4f&&spin>0&&!Hanging,$"hang spin {edge} {dir} {facing}");
   }
   ReadySeat();bool high=false;
   for(int i=0;i<2000;i++){
    if(line.airborne&&line.vy>0&&line.clearance>.025f&&CanLaunchHang&&pitch==0)PitchInput(1.04f,5);
    TrySpin(dt);Tick(i);
    if(hangPeak>=ButtChestGap)high=true;
    if(prone)break;
   }
   Test(prone&&lay==1&&(edge==0||high),$"high chest {edge} {facing} high {high} hang {hang} lay {lay}");
  }
  Debug.Log($"Hang tests {count} errors {errors}");Application.Quit(errors==0?0:1);
 }
}
