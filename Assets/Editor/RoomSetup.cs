using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEditor.Build;
using UnityEngine;
using System.Linq;
public static class RoomSetup {
 const string define="SLACK_RELAY";
 static AddAndRemoveRequest request;
 [MenuItem("Slack Park/Enable Unity Relay")]
 public static void Enable(){
  if(string.IsNullOrEmpty(Application.cloudProjectId)){
   Debug.LogError("Link the project in Project Settings > Services before enabling Relay.");return;
  }
  if(request!=null)return;
  request=Client.AddAndRemove(new[]{"com.unity.services.multiplayer","com.unity.netcode.gameobjects"});
  EditorApplication.update+=Wait;
 }
 static void Wait(){
  if(!request.IsCompleted)return;
  EditorApplication.update-=Wait;
  if(request.Status==StatusCode.Success)Set(true);
  else Debug.LogError(request.Error.message);
  request=null;
 }
 [MenuItem("Slack Park/Use LAN only")]
 static void Disable()=>Set(false);
 static void Set(bool active){
  var target=NamedBuildTarget.Standalone;
  PlayerSettings.GetScriptingDefineSymbols(target,out string[] values);
  var list=values.Where(x=>x!=define).ToList();
  if(active)list.Add(define);
  PlayerSettings.SetScriptingDefineSymbols(target,list.ToArray());
 }
}
