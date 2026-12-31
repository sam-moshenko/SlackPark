using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
public partial class Park {
 [System.Serializable] class Options {
  public int version=2,trickPool=1;
  public float along,across;
  public float noise=2,lossRate=3,assist=1,azimuth,elevation=8,distance=4;
  public bool hints=true,quiet,hideLineBar;
 }
 float recenter=1,orbitOffset,linePitch=8,saveAfter=-1;
 bool liveOptions,hideLineBar;
 float FacingYaw=>facingSign<0?180:0;
 void SetLineView(){
  orbit=FacingYaw+orbitOffset;viewPitch=linePitch;
 }
 void RotateCamera(float dx,float dy,bool alt){
  orbit=DeltaAngle(0,orbit+dx*2);viewPitch=Clamp(viewPitch-dy*2,4,58);
  if(!alt||(dx==0&&dy==0))return;
  orbitOffset=DeltaAngle(line==null?0:FacingYaw,orbit);
  linePitch=viewPitch;ChangedOptions();
 }
 void ChangedOptions(){if(liveOptions)saveAfter=Time.unscaledTime+.35f;}
 void FlushOptions(){
  if(!liveOptions||saveAfter<0)return;
  saveAfter=-1;SaveMix();
  if(!WriteOptions(SettingsPaths()))Debug.LogWarning("Cannot save park settings");
 }
 void OnApplicationQuit(){FlushOptions();}
 void CheckSettings(bool read){
  var paths=new[]{Path.Combine(Application.dataPath,"..","test-park-settings.json")};
  bool ok;
  if(!read){
   Mount(lines[12],10,-1);RotateCamera(32,-7,true);zoom=5.5f;
   jumpAlong=1.23f;jumpAcross=2.11f;gust=13;loss=9;recenter=.35f;muted=true;help=false;hideLineBar=true;
   ok=WriteOptions(paths)&&WriteOptions(paths);
  }else{
   ok=ReadOptions(paths);
   Mount(lines[12],10,1);
   ok&=Abs(DeltaAngle(orbit,64))<.01f&&viewPitch==22&&zoom==5.5f;
   Mount(lines[12],10,-1);
   ok&=Abs(DeltaAngle(orbit,244))<.01f&&viewPitch==22;
   ok&=Approximately(jumpAlong,1.23f)&&Approximately(jumpAcross,2.11f);
   ok&=gust==13&&loss==9&&Approximately(recenter,.35f)&&muted&&!help&&hideLineBar;
   spinDir=1;MousePitch(40,5);ok&=Approximately(steer,.74f);ClearSpin();
   ok&=Approximately(Webbing.CenterStep(.5f,0,0,.05f),.5f)
    &&Approximately(Webbing.CenterStep(.5f,0,4,.05f),.3f)
    &&Approximately(Webbing.CenterStep(.5f,0,8,.05f),.1f);
  }
  Debug.Log($"Settings read {read} ok {ok}");
  Application.Quit(ok?0:1);
 }
 string[] SettingsPaths()=>new[]{Path.Combine(Application.persistentDataPath,"park-settings.json"),
    Path.Combine(Application.dataPath,"..","park-settings.json")};
 bool WriteOptions(string[] paths){
  var o=new Options{along=jumpAlong,across=jumpAcross,trickPool=pool,noise=gust,lossRate=loss,assist=recenter,azimuth=orbitOffset,elevation=linePitch,
   distance=zoom,hints=help,quiet=muted,hideLineBar=this.hideLineBar};
  foreach(var path in paths){
   try{
    var temp=path+".new";
    File.WriteAllText(temp,JsonUtility.ToJson(o,true));
    if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
    return true;
   }catch(System.IO.IOException){}catch(System.UnauthorizedAccessException){}
  }
  return false;
 }
 bool ReadOptions(string[] paths){
  foreach(var path in paths){
   try{
    if(!File.Exists(path))continue;
    var o=JsonUtility.FromJson<Options>(File.ReadAllText(path));
    if(o==null||(o.version!=1&&o.version!=2)||!float.IsFinite(o.noise+o.lossRate+o.assist+o.azimuth+o.elevation+o.distance))continue;
    if(o.version==2&&float.IsFinite(o.along+o.across)){
     jumpAlong=Clamp(o.along,0,3);jumpAcross=Clamp(o.across,0,3);
    }
    pool=ValidPool(o.trickPool);gust=Clamp(o.noise,0,20);loss=Clamp(o.lossRate,.4f,30);recenter=Clamp(o.assist,0,2);
    orbitOffset=DeltaAngle(0,o.azimuth);linePitch=Clamp(o.elevation,4,58);zoom=Clamp(o.distance,2.2f,8);
    hideLineBar=o.hideLineBar;help=o.hints;muted=o.quiet;SetLineView();return true;
   }catch(System.Exception e){Debug.LogWarning(e.Message);}
  }
  return false;
 }
}
