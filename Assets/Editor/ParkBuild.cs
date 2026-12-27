using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class ParkBuild {
 [MenuItem("Slack Park/Build Windows")]
 public static void Build()=>Compile(false);
 public static void BuildOnline()=>Compile(true);
 static void Compile(bool online){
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
  var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
   scenes=new[]{path},locationPathName=online?"Online/SlackPark.exe":"Build/SlackPark.exe",target=BuildTarget.StandaloneWindows64,
   options=BuildOptions.None,extraScriptingDefines=online?new[]{"SLACK_RELAY"}:new string[0]
  });
  if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.Exception("Build failed");
 }
}




