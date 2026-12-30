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
  lastVoice[id]=0;heard[id]=0;
  var s=speakers[id];speakers[id]=null;
  if(s!=null)completedSamples+=s.played;
 }
 void StopMic(){
  if(!mic)return;
  Microphone.End(null);Destroy(mic);mic=null;
 }
 void OnApplicationFocus(bool focus){if(!focus){StopMic();FlushOptions();}}
 void ResetVoice(){StopMic();for(int i=0;i<4;i++)ClearVoice(i);}
 void VoiceTick(){
  if(connected&&menu==0&&Input.GetKeyDown(KeyCode.M)){
   muted=!muted;ChangedOptions();
   if(muted)ResetVoice();
  }
  if(!connected||muted||menu!=0||!Application.isFocused||!Input.GetKey(KeyCode.V)){
   StopMic();micError=false;return;
  }
  if(micError)return;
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
 }
 void VoiceHUD(Color panel){
  string status=muted?"M   Включить голос":micError?"Микрофон недоступен":mic?"Говоришь":"V   Говорить   ·   M   Выкл.";
  Tile(28,108,244,34,panel);
  Type(40,108,224,34,status,15,mic?sunlit:paper,true);
  int y=146;
  for(int i=0;i<4;i++)if(heard[i]>Time.unscaledTime){
   Tile(28,y,190,30,panel);Type(40,y,170,30,NameOf(i)+" говорит",15,sea,true);y+=34;
  }
 }
}
