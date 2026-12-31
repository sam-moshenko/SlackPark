using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class ParkBuild {
 [MenuItem("Slack Park/Build Windows")]
 public static void Build()=>Compile(false);
 public static void BuildOnline()=>Compile(true);
 [MenuItem("Slack Park/Build Web")]
 public static void BuildWeb(){
  // Import WAVs as native Unity clips only for the Web player.
  const string source="Assets/StreamingAssets/Sound",dest="Assets/Resources/ParkWebSounds";
  if(!AssetDatabase.IsValidFolder("Assets/Resources"))AssetDatabase.CreateFolder("Assets","Resources");
  if(AssetDatabase.IsValidFolder(dest))throw new System.Exception("Web sound staging folder already exists. Check "+dest);
  string error=AssetDatabase.MoveAsset(source,dest);
  if(!string.IsNullOrEmpty(error))throw new System.Exception(error);
  try{
   AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
   if(AssetDatabase.FindAssets("t:AudioClip",new[]{dest}).Length<19)throw new System.Exception("Incomplete web audio import");
   Compile(true,true);
  }finally{
   error=AssetDatabase.MoveAsset(dest,source);
   if(!string.IsNullOrEmpty(error))throw new System.Exception(error);
  }
 }
 static void Compile(bool online,bool web=false){
  if(!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets","Resources");
  const string matPath="Assets/Resources/ParkSurface.mat";
  if(!AssetDatabase.LoadAssetAtPath<Material>(matPath))
   AssetDatabase.CreateAsset(new Material(Shader.Find("Standard")),matPath);
  string path="Assets/Training.unity";
  if(!System.IO.File.Exists(path)){
   var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   new GameObject("Park").AddComponent<Park>();
   EditorSceneManager.SaveScene(scene,path);
  }
  EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
  PlayerSettings.productName="Slack Park";
  PlayerSettings.companyName="SlackPark";
  if(web){
   PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
   PlayerSettings.WebGL.dataCaching=true;
   PlayerSettings.WebGL.template="PROJECT:SlackPark";
  }
  var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
   scenes=new[]{path},locationPathName=web?"Web":online?"Online/SlackPark.exe":"Build/SlackPark.exe",target=web?BuildTarget.WebGL:BuildTarget.StandaloneWindows64,
   options=BuildOptions.None,extraScriptingDefines=online?new[]{"SLACK_RELAY"}:new string[0]
  });
  if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.Exception("Build failed");
 }
}




