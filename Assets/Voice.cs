using UnityEngine;
using System.IO;
using System.Net;
using System.Net.Sockets;
using static UnityEngine.Mathf;
public partial class Park {
 const int Rate=16000, Chunk=320;
 readonly float[] micData=new float[Chunk];
 readonly byte[] speech=new byte[Chunk*2];
 readonly Speaker[] speakers=new Speaker[4];
 readonly uint[] lastVoice=new uint[4];
 readonly float[] heard=new float[4];
 AudioClip mic;
 int readMic;
 float startedMic;
 uint voiceSeq;
 bool muted,micError;
 string VoiceHelp=>muted?"M   Включить голос":noWebMic?"Микрофон · нужен HTTPS и доступ":"V   Микр. вкл/выкл   ·   M   Звук";
 bool noWebMic=false;
#if UNITY_WEBGL && !UNITY_EDITOR
 [System.Runtime.InteropServices.DllImport("__Internal")] static extern int ParkVoiceState(int mode,float volume);
 [System.Runtime.InteropServices.DllImport("__Internal")] static extern int ParkMic(int action,[System.Runtime.InteropServices.Out] byte[] data);
 [System.Runtime.InteropServices.DllImport("__Internal")] static extern void ParkSpeech(int id,byte[] data);

 int webStatus;
#endif
 // The audio thread only consumes floats. Keep a short cushion against packet jitter.
 class Speaker {
  readonly float[] ring=new float[Rate/4];
  int head,count;
  bool active;
  public volatile int played;
  double fraction;
  public void Mix(float[] output,int channels,int hz){
   lock(ring){
    if(count>=Chunk*3)active=true;
    if(!active)return;
    for(int i=0;i<output.Length;i+=channels){
     if(count<2){active=false;fraction=0;return;}
     float a=ring[head],b=ring[(head+1)%ring.Length];
     float value=(a+(b-a)*(float)fraction)*.72f;
     for(int c=0;c<channels;c++)output[i+c]+=value;
     fraction+=(double)Rate/hz;
     while(fraction>=1&&count>0){
      if(ring[head]!=0)played++;
      head=(head+1)%ring.Length;count--;fraction--;
     }
    }
   }
  }
  public void Push(byte[] bytes){
   lock(ring){
    if(count+Chunk>ring.Length){count=0;head=0;active=false;}
    for(int i=0;i<bytes.Length;i+=2){
     short sample=(short)(bytes[i]|bytes[i+1]<<8);
     ring[(head+count++)%ring.Length]=sample/32768f;
    }
   }
  }
 }
 void ClearVoice(int id){
#if UNITY_WEBGL && !UNITY_EDITOR
  ParkSpeech(id,null);
#endif
  lastVoice[id]=0;heard[id]=0;
  var s=speakers[id];speakers[id]=null;
  if(s!=null)completedSamples+=s.played;
 }
 void StopMic(){
#if UNITY_WEBGL && !UNITY_EDITOR
  ParkMic(0,speech);
  webStatus=0;
#else
  if(!mic)return;
  Microphone.End(null);Destroy(mic);mic=null;
#endif
 }
 void OnApplicationFocus(bool focus){if(!focus){StopMic();FlushOptions();}}
 void ResetVoice(){StopMic();for(int i=0;i<4;i++)ClearVoice(i);}
 void VoiceTick(){
  if(connected&&menu==0&&Input.GetKeyDown(KeyCode.M)){
   muted=!muted;ChangedOptions();
   if(muted)ResetVoice();
  }
#if UNITY_WEBGL && !UNITY_EDITOR
  noWebMic=ParkVoiceState(!connected?0:muted?2:menu!=0?3:1,mix[0]*mix[4]*.72f)==0;
#endif
  if(!connected||muted||menu!=0||!Application.isFocused){
   if(mic)StopMic();
   micError=false;return;
  }
#if UNITY_WEBGL && !UNITY_EDITOR
  // Browser user gestures own the toggle. Never restart a stopped stream from a key poll.
  if(noWebMic)return;
  for(int frame=0;frame<5;frame++){
   webStatus=ParkMic(2,speech);
   if(webStatus!=3){micError=webStatus<0;break;}
   RouteVoice(me,speech);
  }
#else
  if(Input.GetKeyDown(KeyCode.V)){
   if(mic){StopMic();micError=false;return;}
   micError=false;
  }else if(!mic)return;
  try{
   if(!mic){
    if(Microphone.devices.Length==0){micError=true;return;}
    mic=Microphone.Start(null,true,1,Rate);readMic=0;startedMic=Time.realtimeSinceStartup;
    if(!mic||mic.channels!=1||mic.frequency!=Rate){StopMic();micError=true;}
    return;
   }
   int at=Microphone.GetPosition(null);
   if(at<0||(!Microphone.IsRecording(null)&&Time.realtimeSinceStartup-startedMic>1)){StopMic();micError=true;return;}
   int ready=(at-readMic+mic.samples)%mic.samples;
   if(ready>Chunk*5){readMic=(at+mic.samples-Chunk)%mic.samples;ready=Chunk;}
   while(ready>=Chunk){
    if(!mic.GetData(micData,readMic)){StopMic();micError=true;return;}
    readMic=(readMic+Chunk)%mic.samples;ready-=Chunk;
    EncodeVoice(micData,speech);RouteVoice(me,speech);
   }
  }catch(System.Exception ex){StopMic();micError=true;Debug.LogWarning(ex.Message);}
#endif
 }
 static void EncodeVoice(float[] samples,byte[] data){
  for(int i=0;i<Chunk;i++){
   int v=RoundToInt(Clamp(samples[i],-1,1)*32767);
   data[2*i]=(byte)v;data[2*i+1]=(byte)(v>>8);
  }
 }
 void RouteVoice(int speaker,byte[] data){
  for(int i=guest?0:1;i<(guest?1:4);i++){
   if(i==speaker||!guest&&links[i]==null)continue;
   var link=links[i];
   using var stream=new MemoryStream(26+Chunk*2);
   using var w=new BinaryWriter(stream);
   w.Write(Protocol);w.Write(token);w.Write(guest?session:link.nonce);
   w.Write(++voiceSeq);w.Write((byte)4);w.Write((byte)speaker);w.Write(data);
#if SLACK_RELAY
   if(internet){SendRelay(stream.GetBuffer(),(int)stream.Length,guest?0:link.relay);continue;}
#endif
   try{socket.Send(stream.GetBuffer(),(int)stream.Length,guest?endpoint:link.address);}catch(SocketException){}
  }
 }
 int voiceFrames,completedSamples;
 AudioSource voiceOutput;
 volatile int outputRate;
 void OnAudioFilterRead(float[] data,int channels){
  System.Array.Clear(data,0,data.Length);
  int hz=outputRate;if(hz<=0||channels<=0)return;
  for(int i=0;i<4;i++)speakers[i]?.Mix(data,channels,hz);
  if(roomTest)System.Array.Clear(data,0,data.Length);
 }
 void ReceiveVoice(BinaryReader r,IPEndPoint from,ulong relay,long nonce,uint seq){
  if(!connected||r.BaseStream.Length!=26+Chunk*2)return;
  int id=r.ReadByte();
  if(id>=4||id==me||!present[id]||seq<=lastVoice[id])return;
  if(guest){if(session!=nonce||relay!=0)return;}
  else{
   var peer=links[id];
   if(peer==null||peer.nonce!=nonce||peer.relay!=relay||!peer.address.Equals(from))return;
  }
  lastVoice[id]=seq;
  var data=r.ReadBytes(Chunk*2);
  if(!guest)RouteVoice(id,data);
  if(muted)return;
  heard[id]=Time.unscaledTime+.32f;
  if(roomTest)voiceFrames++;
  PlayVoice(id,data);
 }
 void PlayVoice(int id,byte[] data){
#if UNITY_WEBGL && !UNITY_EDITOR
  ParkSpeech(id,data);
#else
  if(speakers[id]==null){
   if(!FindAnyObjectByType<AudioListener>())cam.gameObject.AddComponent<AudioListener>();
   speakers[id]=new Speaker();
   if(!voiceOutput){
    outputRate=AudioSettings.outputSampleRate;
    voiceOutput=gameObject.AddComponent<AudioSource>();
    voiceOutput.volume=mix[0]*mix[4];voiceOutput.spatialBlend=0;voiceOutput.loop=true;voiceOutput.Play();
   }
  }
  speakers[id].Push(data);
#endif
 }
 void VoiceHUD(Color panel){
  bool talking=mic;
#if UNITY_WEBGL && !UNITY_EDITOR
  talking=webStatus>=2;
#endif
  string status=muted?"M   Включить голос":micError?"Микрофон недоступен":talking?"● Микрофон вкл. · V выкл.":noWebMic?"Приём · микр. нужен HTTPS":"V   Вкл. микрофон";
  Tile(28,108,244,34,panel);
  Type(40,108,224,34,status,15,talking?sunlit:paper,true);
  int y=146;
  for(int i=0;i<4;i++)if(heard[i]>Time.unscaledTime){
   Tile(28,y,190,30,panel);Type(40,y,170,30,NameOf(i)+" говорит",15,sea,true);y+=34;
  }
 }
}
