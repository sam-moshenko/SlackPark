using static UnityEngine.Vector3;
using UnityEngine;
using System.IO;
public partial class Park {
 int testTask=-1,botTestFalls;
 bool sawStride,sawLevel;
 bool cupTest,networkRace,penaltySeen;
 float nextVoiceTest;
 int testIndex;
 bool relayTest,announced;
 bool testingHost,second,passed;
 int roomFrames;
 bool roomTest;string file;float joined;int samples;float maxEnergy,peerPeak;
 System.Collections.IEnumerator CheckAudio(){
  micData[0]=.25f;EncodeVoice(micData,speech);
  for(int i=0;i<70;i++){
   PlayVoice(1,speech);
   yield return new WaitForSecondsRealtime(.02f);
  }
  yield return new WaitForSecondsRealtime(.35f);
  Debug.Log("Audio consumed "+speakers[1].played+"/70");
  Application.Quit(speakers[1].played>=65?0:1);
 }
 void StartRoomTest(string[] args){
  int i=System.Array.IndexOf(args,"-roomTest");if(i<0)return;
  roomTest=true;file=Path.Combine(Application.dataPath,"..","test-room.txt");
  if(args[i+1]=="clearance"){CheckClearance();return;}
  if(args[i+1]=="legs"){roomFrames=500;Mount(lines[8],7);angle=0;ChangeStance(1);orbit=-68;viewPitch=17;zoom=2.9f;return;}
  if(args[i+1]=="hardbot"){cupTest=true;testIndex=6;pool=HardPool;botMode=4;pos=ring;return;}
  if(args[i+1]=="race"){cupTest=true;testIndex=5;pos=ring;return;}
  if(args[i+1]=="bot"){cupTest=true;testIndex=4;pos=ring;return;}
  if(args[i+1]=="board"){roomFrames=400;return;}
#if SLACK_RELAY
  if(args[i+1].StartsWith("onlinecup")){
   cupTest=relayTest=true;testIndex=int.Parse(args[i+1].Substring(9));testingHost=testIndex==0;
   file=Path.Combine(Application.dataPath,"..","relay-check.txt");
   RelayRoom(testingHost?null:File.ReadAllText(file).Trim());return;
  }
#endif
  networkRace=args[i+1].StartsWith("run");
  if(networkRace||args[i+1].StartsWith("cup")){
   cupTest=true;testIndex=int.Parse(args[i+1].Substring(3));testingHost=testIndex==0;
   if(testingHost)File.WriteAllText(file,"127.0.0.1"+code.Substring(code.IndexOf(':')));
   else Join(File.ReadAllText(file));
   return;
  }
  if(args[i+1]=="menu"){
   Mount(lines[11],6);angle=0;Menu(1);roomFrames=1;return;
  }
#if SLACK_RELAY
  if(args[i+1].StartsWith("relay")){
   relayTest=true;testingHost=args[i+1]=="relayhost";testIndex=testingHost?0:1;
   file=Path.Combine(Application.dataPath,"..","relay-check.txt");
   RelayRoom(testingHost?null:File.ReadAllText(file).Trim());
   Mount(lines[11],testingHost?4:12);angle=0;return;
  }
#endif
  testingHost=args[i+1]=="host";
  if(testingHost)File.WriteAllText(file,"127.0.0.1"+code.Substring(code.IndexOf(':')));
  else Join(File.ReadAllText(file));
  Mount(lines[11],guest?12:4);angle=0;
 }
 string pendingShot;
 void RoomShot(){
  string name=pendingShot;pendingShot=null;
  var saved=RenderTexture.active;
  var rt=new RenderTexture(Screen.width,Screen.height,24);
  cam.targetTexture=rt;cam.Render();cam.targetTexture=null;
  RenderTexture.active=rt;
  if(Event.current!=null&&menu!=0)DrawMenu(Screen.width,Screen.height);
  var t=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
  t.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);t.Apply();
  File.WriteAllBytes(Path.Combine(Application.dataPath,"..",name+".png"),t.EncodeToPNG());
  RenderTexture.active=saved;rt.Release();Destroy(rt);Destroy(t);
 }
 void RoomTest(){
#if SLACK_RELAY
  if(relayTest&&!announced&&internet&&testingHost){
   File.WriteAllText(file,code);announced=true;Debug.Log("Relay ready");
  }
  if(relayTest&&!changing&&!internet&&!passed){Debug.LogError("Relay test failed");Application.Quit(4);return;}
#endif
  if(Time.realtimeSinceStartup>50){Debug.LogError("Room timeout");Application.Quit(2);return;}
  if(roomFrames>=500){
   int f=roomFrames++-500;
   if(f==100)pitch=1;
   if(f==190||f==390)pitch=0;
   if(f==300)pitch=-1;
   OnTape(1/120f,0,0);Correct(-angle*.03f-angular*.02f);
   if(f>=100&&f<=450&&f%12==4){pendingShot="leg"+f;RoomShot();}
   if(f>=465)Application.Quit();return;
  }
  if(networkRace){
   if(testIndex==1){jumpAlong=1.35f;jumpAcross=.85f;pool=HardPool;gust=2.25f;loss=3.25f;recenter=.75f;}
   if(phase==0){groundStride=.72f;groundCrouch=1;}
   if(phase==0&&connected&&present[1]&&me!=1&&framesNet[1].lane<0&&framesNet[1].crouch>.99f&&Mathf.Abs(framesNet[1].gait-.72f)<.01f&&!sawStride){
    sawStride=true;Debug.Log("Remote stride and crouch OK");
   }
   if(phase==2&&!sawLevel){
    sawLevel=true;
    bool synced=cupAlong==1.35f&&cupAcross==.85f&&cupPool==HardPool&&cupGust==2.25f&&cupLoss==3.25f&&cupAssist==.75f;
    Debug.Log($"Shared cup level {cupGust}/{cupLoss}/{cupAssist} leader {leader}");
    if(leader==1&&!synced){Application.Quit(7);return;}
   }
   if(testIndex==1||Players==4&&leader>=0)pos=ring+right*(testIndex*.45f-.65f);
   if(phase==0&&CountBits(roster)==4&&me==leader&&request==ack)Ask(game==0?2:6);
   if(phase==2){
    if(scores[0]==-1&&scores[leader]==-1)penaltySeen=true;
    if(Time.unscaledTime>=nextVoiceTest&&roundClock<2){
     nextVoiceTest=Time.unscaledTime+.02f;
     micData[0]=.25f;EncodeVoice(micData,speech);RouteVoice(me,speech);
    }
   }
   if(phase==3&&timer<(testingHost?2f:3.85f)){
    int played=completedSamples;foreach(var channel in speakers)if(channel!=null)played+=channel.played;
    Debug.Log($"Audio test {me} consumed {played} nonzero samples");
    Debug.Log($"Voice {me} packets {voiceFrames} penalty {penaltySeen} host {scores[0]}");
    Debug.Log($"Cup network race {me} winner {winner} points {scores[leader]}");
    Application.Quit(winner==leader&&scores[leader]==Goal&&roster==15&&penaltySeen&&scores[0]==-1&&voiceFrames>5?0:1);return;
   }
  }
  if(testIndex==6){
   if(phase==0&&leader==0)Ask(game==0?2:cpu==0?3:6);
   angle=angular=0;
   if(phase==2&&serial!=testTask){
    testTask=serial;trick=serial==1?9:serial==2?10:serial==3?11:16;
    Debug.Log($"Bot task {trick} score {scores[4]} at {roundClock}");
    if(serial>4)Application.Quit(scores[4]+botTestFalls==4?0:1);
   }
   return;
  }
  if(testIndex==5||networkRace){
   if(!networkRace&&phase==0&&leader==0)Ask(game==0?2:cpu==0?3:6);
   if(phase==2){
    if(networkRace&&(me==leader||me==0)&&localFalls==0){angle=.96f;return;}
    if(taskTime<.20f&&(!networkRace||me==leader)){
     knee=seat=doubleK=lay=chill=hook=pitch=turn=0;stance=0;testTask=-1;
    }
    if(taskTime>.25f&&(!networkRace||me==leader&&!falling&&roundClock>2)){
     int trick=TargetFor(me);
     if(trick>=FirstFlip&&testTask!=this.trick){
      testTask=this.trick;landedCount++;landedDirection=(sbyte)(trick==9?1:trick==10?-1:2);
     }
     if(trick<FirstFlip)testTask=-1;
     stance=trick==0||trick==2?1:trick==1||trick==6?2:0;
     knee=stance==1?1:0;seat=stance==2?1:0;doubleK=trick==2?1:0;turn=trick==7?-90:0;
     lay=trick==3?1:trick==4||trick==5||trick==8?-1:0;pitch=trick==6?1.6f:0;
     chill=trick==5?1:0;hook=trick==8?1:0;
    }
    angle=angular=0;
   }
   if(!networkRace&&phase==3){Debug.Log($"Cup race winner {winner} points {scores[0]}/{scores[4]}");Application.Quit(scores[0]==20&&scores[4]==-botTestFalls&&winner==0?0:1);}
   return;
  }
  if(testIndex==4){
   if(phase==0&&leader==0)Ask(cpu==0?3:6);
   if(phase==2){
    OnTape(Time.deltaTime,0,0);
    if(timer<44&&helpers[0].body!=null){passed=true;angle=.95f;}
   }
   if(phase==3){Debug.Log($"Cup solo bot winner {winner}");Application.Quit(passed&&winner==4?0:1);}
   return;
  }
  if(cupTest){
   if(testIndex==1||Players==4&&leader>=0)pos=ring+right*(testIndex*.45f-.65f);
   if(phase==0&&CountBits(roster)==4&&me==leader&&request==ack)Ask(6);
   if(phase==2&&InRound){
    OnTape(Time.deltaTime,0,0);
    if(testIndex!=1&&timer<44)angle=.95f;
   }
   if(phase==3&&winner>=0&&timer<(testingHost?2f:3.85f)){
    Debug.Log($"Cup tested {testIndex} id {me} mask {roster} winner {winner} leader {leader}");
    Application.Quit(winner==leader&&game==0&&roster==15?0:1);
   }
   return;
  }
  if(roomFrames>0){
   roomFrames++;if(roomFrames==470){pendingShot="board";RoomShot();Application.Quit();return;}
   if(roomFrames==50)pendingShot="lobby";
   if(roomFrames==80){Menu(2);}
   if(roomFrames==125)pendingShot="bots";
   if(roomFrames==155){Menu(0);ChangeStance(1);}
   if(roomFrames>155){OnTape(Time.deltaTime,0,0);Correct(-angle*.03f-angular*.02f);}
   if(roomFrames==325){pendingShot="team";RoomShot();}
   if(roomFrames==370)Application.Quit();
   return;
  }
  if(relayTest&&passed){if(!connected||Time.time-joined>8)Application.Quit(0);return;} 
  if(!connected){
   if(passed&&!second){
    second=true;joined=0;
    if(testingHost)File.WriteAllText(file,"127.0.0.1"+code.Substring(code.IndexOf(':')));
   }
   if(second&&!testingHost&&!joining&&File.ReadAllText(file)!=inputCode)Join(File.ReadAllText(file));
   return;
  }
  if(second){
   if(joined==0)joined=Time.time;
   if(Time.time-joined>.85f){Debug.Log("Rejoined "+connected);Application.Quit(0);}
   return;
  }
  if(joined==0)joined=Time.time;
  float t=Time.time-joined;
  if(line==null||falling){Debug.LogError("Unexpected fall");Application.Quit(3);return;}
  pitch=t<1?0:-1;OnTape(Time.deltaTime,0,0);
  Correct(-angle*.03f-angular*.02f);
  var peer=visitors[guest?0:1];if(peer.body!=null)samples++;
  if(Mathf.Abs(line.speed)>maxEnergy&&Mathf.Abs(line.speed)>4)Debug.Log($"Peak {t} {line.speed} body {line.body}");
  if(peer.body!=null)peerPeak=Mathf.Max(peerPeak,Mathf.Abs(peer.body.speed));
  maxEnergy=Mathf.Max(maxEnergy,Mathf.Abs(line.speed));
  if(t>(testingHost?5:5.7f)&&!passed){
   bool ok=samples>10&&peer.source==line&&peer.move.lay<-.9f&&maxEnergy>.1f;
   Debug.Log($"Room test {ok} samples {samples} bounce {maxEnergy} peerPeak {peerPeak} partner {peer.move.lay}");
   if(!ok){Application.Quit(1);return;}
   passed=true;
   if(!testingHost){inputCode=code;Disconnect();if(relayTest)Application.Quit(0);}
  }
 }
}

