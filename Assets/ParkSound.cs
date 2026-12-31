using UnityEngine;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public partial class Park {
 readonly string[] channels={"Общая","Эффекты","Музыка","Природа","Голосовой чат"};
 readonly float[] defaults={.84f,.82f,.21f,.37f,1};
 readonly float[] mix=new float[5];
 readonly Dictionary<string,AudioClip> bank=new();
 readonly AudioSource[] fx=new AudioSource[14];
 readonly float[] gains=new float[14];
 AudioSource tune,wind;
 int nextFx;
 float previewAt,duck=1;
 string mixFile="park-audio.cfg";
 string[] MixPaths()=>new[]{Path.Combine(Application.persistentDataPath,mixFile),Path.Combine(Application.dataPath,"..",mixFile)};
 void LoadMix(){
  defaults.CopyTo(mix,0);
  foreach(string path in MixPaths()){
   try{
    if(!File.Exists(path))continue;
    var bytes=File.ReadAllBytes(path);
    if(bytes.Length!=mix.Length&&bytes.Length!=mix.Length+1)continue;
    // Older settings contain a sixth byte for the retired sound selector.
    for(int i=0;i<mix.Length;i++)mix[i]=Clamp01(bytes[i]/100f);
    return;
   }catch(System.Exception e){Debug.LogWarning(e.Message);}
  }
 }
 AudioSource Source(string label){
  // The voice filter lives on Park. Keep game audio on independent objects.
  var child=new GameObject(label);
  child.transform.SetParent(transform,false);
  var src=child.AddComponent<AudioSource>();
  src.playOnAwake=false;src.spatialBlend=0;
  return src;
 }
 // All assets are exported as canonical little-endian PCM16 WAV.
 AudioClip SoundFile(string path,byte[] b){
  int c=b[22],rate=System.BitConverter.ToInt32(b,24);
  if((c!=1&&c!=2)||b[20]!=1||b[34]!=16||rate!=24000||
     System.BitConverter.ToInt32(b,40)!=b.Length-44)throw new InvalidDataException(path);
  var samples=new float[(b.Length-44)/2];
  for(int i=0,j=44;i<samples.Length;i++,j+=2)samples[i]=(short)(b[j]|b[j+1]<<8)/32768f;
  var clip=AudioClip.Create(Path.GetFileNameWithoutExtension(path),samples.Length/c,c,rate,false);
  if(!clip.SetData(samples,0))throw new InvalidDataException(path);
  return clip;
 }
 void InitSound(){
  LoadMix();
  if(!FindAnyObjectByType<AudioListener>())cam.gameObject.AddComponent<AudioListener>();
  for(int i=0;i<fx.Length;i++)fx[i]=Source("Park FX "+i);
  tune=Source("Music");wind=Source("Meadow");
#if UNITY_WEBGL && !UNITY_EDITOR
  // Web clips are part of the player data, including on an HTTP LAN preview.
  foreach(var clip in Resources.LoadAll<AudioClip>("ParkWebSounds"))bank[clip.name]=clip;
  Debug.Log($"Slack Park web audio: {bank.Count} clips");
  StartLoops();
#else
  string root=Path.Combine(Application.streamingAssetsPath,"Sound");
  if(!Directory.Exists(root)){Debug.LogWarning("Missing park sounds");return;}
  foreach(string path in Directory.GetFiles(root,"*.wav")){
   try{var clip=SoundFile(path,File.ReadAllBytes(path));bank[clip.name]=clip;}
   catch(System.Exception e){Debug.LogWarning(e.Message);}
  }
  StartLoops();
#endif
 }
 void StartLoops(){
  ApplyMix();
  void Loop(AudioSource src,string name){
   if(!bank.TryGetValue(name,out var clip))return;
   src.clip=clip;src.loop=true;src.Play();
  }
  Loop(tune,"glade");Loop(wind,"breeze");
 }
 void ApplyMix(){
  if(voiceOutput)voiceOutput.volume=mix[0]*mix[4];
  if(!tune)return;
  tune.volume=mix[0]*mix[2]*duck;
  wind.volume=mix[0]*mix[3]*duck;
  for(int i=0;i<fx.Length;i++)fx[i].volume=gains[i]*mix[0]*mix[1];
 }
 void SaveMix(){
  if(!tune)return;
  var bytes=new byte[mix.Length];
  for(int i=0;i<mix.Length;i++)bytes[i]=(byte)RoundToInt(mix[i]*100);
  foreach(string path in MixPaths()){
   try{File.WriteAllBytes(path,bytes);return;}
   catch(System.IO.IOException){}catch(System.UnauthorizedAccessException){}
  }
  Debug.LogWarning("Cannot save audio preferences");
 }
 void ResetMix(){defaults.CopyTo(mix,0);ApplyMix();}
 void PlayFx(string name,float gain,float speed=1){
  if(!bank.TryGetValue(name,out var clip)||mix[0]*mix[1]<=0)return;
  int i=nextFx++%fx.Length;
  var src=fx[i];src.clip=clip;src.pitch=speed;gains[i]=gain;
  src.volume=gain*mix[0]*mix[1];src.Play();
 }
 void TapeHit(float gain,bool release=false,int preview=0){
  float nominal=preview>0?preview:line.kN;
  // Nominal tension determines the timbre even during large force spikes.
  if(nominal<=1){
   PlayFx("tap",gain,preview==0&&line.length<10?1.07f:1);
   return;
  }
  float brightness=InverseLerp(1,10,nominal);
  float pitch=preview>0?1:Clamp(Pow(Max(1,line.tension)/(nominal*1000),.18f)*Pow(20/line.length,.22f),.86f,1.13f);
  if(release)PlayFx("snap",gain*Lerp(.36f,1,brightness),pitch);
  else PlayFx("tap",gain*.84f,pitch);
  PlayFx("coil",gain*brightness*(release?.65f:.45f),pitch*Lerp(.71f,1,brightness));
 }
 void PreviewTape(int tensionKN){
  for(int i=0;i<fx.Length;i++)if(fx[i].isPlaying)fx[i].Stop();
  TapeHit(.82f,true,tensionKN);
 }
 bool dropped,wasLoaded;
 float flight,impact,strapAt;
 void TapeSound(float dt){
  if(!tune)return;
  if(line.airborne){
   if(flight==0&&line.vy>.85f)PlayFx("air",Clamp(line.vy*.06f,.08f,.34f));
   flight+=dt;impact=Max(impact,-line.vy);
  }else{
   if(flight>.055f){
    float volume=Clamp(.27f+impact*.1f,.3f,.88f);
    TapeHit(volume);if(line.kN>1&&Bed>.5f)PlayFx("land",volume*.5f,.94f);
    strapAt=Time.time+.28f;
   }
   flight=impact=0;
   if(!wasLoaded&&line.load>1250&&Time.time>strapAt){
    TapeHit(Clamp(line.load/6100,.15f,.46f));
    strapAt=Time.time+.32f;
   }
  }
  if(line.load>1250)wasLoaded=true;
  if(line.load<860)wasLoaded=false;
 }
 int lastPhase,lastCount,lastScore,lastPrompt;
 System.Collections.IEnumerator CheckSound(){
  // Use the test namespace to leave the player's saved mix untouched.
  mixFile="park-audio-test.cfg";LoadMix();
  bool repeat=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-readMix")>=0;
  bool ok=bank.Count==19;
  if(repeat){
   for(int i=0;i<mix.Length;i++){
    ok&=Approximately(mix[i],.12f*(i+1));
   }

  }
  ResetMix();
  PreviewTape(1);ok&=nextFx==1&&fx[0].clip.name=="tap";
  PreviewTape(10);
  ok&=nextFx==3&&fx[1].clip.name=="snap"&&fx[2].clip.name=="coil";
  yield return new WaitForSecondsRealtime(.18f);
  ok&=fx[nextFx-1].isPlaying&&wind.isPlaying&&tune.isPlaying;
  mix[2]=0;ApplyMix();ok&=tune.volume==0&&wind.volume>0;
  mix[0]=0;ApplyMix();ok&=fx[0].volume==0&&wind.volume==0;
  for(int i=0;i<mix.Length;i++)mix[i]=.12f*(i+1);
  ApplyMix();if(!repeat)SaveMix();
  Debug.Log($"Park mix {ok}, clips {bank.Count}, read {repeat}, samples {tune.timeSamples}/{wind.timeSamples}");
  Application.Quit(ok?0:1);
 }
 void SoundTick(){
  if(!tune)return;
  bool speaking=mic!=null;
  foreach(float end in heard)if(Time.unscaledTime<end)speaking=true;
  float target=speaking?.34f:1;
  if(duck!=target){
   duck=MoveTowards(duck,target,Time.unscaledDeltaTime*(speaking?5f:1.25f));
   tune.volume=mix[0]*mix[2]*duck;wind.volume=mix[0]*mix[3]*duck;
  }
  if(falling&&!dropped&&(rider.Center.y<.68f||fallTime>1.21f)){
   dropped=true;PlayFx("fall",.72f);
  }
  if(!InRound){lastPhase=0;return;}
  int count=CeilToInt(timer);
  if(phase==1&&count!=lastCount)PlayFx("tick",.5f);
  if(phase==2){
   if(lastPhase!=2)PlayFx("go",.58f);
   else if(game==1){
    if(scores[me]>lastScore)PlayFx("point",.58f);
    else if(scores[me]<lastScore)PlayFx("miss",.55f);
    else if(lastPrompt!=trick)PlayFx("tick",.32f,1.2f);
   }
  }
  if(phase==3&&lastPhase!=3)PlayFx(winner==me?"win":"go",.52f);
  lastPhase=phase;lastScore=scores[me];lastPrompt=trick;lastCount=count;
 }
}
