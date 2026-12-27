using UnityEngine;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;
using System.Collections.Generic;

public partial class Park:MonoBehaviour {
 static Dictionary<string,Material> mats=new();
 public static Color Tint(string hex){ColorUtility.TryParseHtmlString("#"+hex,out Color c);return c;}
 static Material Mat(string col){
  if(!mats.TryGetValue(col,out var m)||!m){
   var source=Resources.Load<Material>("ParkSurface");
   m=source?new Material(source):new Material(Shader.Find("Standard"));m.color=Tint(col);m.SetFloat("_Glossiness",.08f);
   if(col=="fff6dc"||col=="f4f8fc"){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(.24f,.26f,.28f));}
   mats[col]=m;
  }
  return m;
 }
 public static Transform Shape(string name,string col,Vector3 pos,Vector3 size,PrimitiveType kind=PrimitiveType.Cube,bool solid=false){
  var g=GameObject.CreatePrimitive(kind);g.name=name;
  if(!solid)g.GetComponent<Collider>().enabled=false;
  g.GetComponent<Renderer>().sharedMaterial=Mat(col);
  g.transform.position=pos;g.transform.localScale=size;return g.transform;
 }
 List<Webbing> lines=new();
 static Webbing Configuration(int i){
  int type=i/5;
  return new Webbing{x=(i-7)*5,length=type==0?5:20,kN=type==2?10:1,
    height=type==0?2.35f:type==1?4.6f:3.45f,axialRigidity=type==1?175000:47000};
 }
 void Landscape(){
  RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
  RenderSettings.ambientLight=new Color(.51f,.59f,.71f);
  RenderSettings.fog=true;RenderSettings.fogColor=Tint("aedbe3");RenderSettings.fogMode=FogMode.Linear;
  RenderSettings.fogStartDistance=10;RenderSettings.fogEndDistance=148;
  var sun=new GameObject("Late afternoon").AddComponent<Light>();
  sun.type=LightType.Directional;sun.color=Tint("ffe2b6");sun.intensity=.86f;
  sun.transform.rotation=Quaternion.Euler(41,-48,0);sun.shadows=LightShadows.Soft;
  var fill=new GameObject("Sky bounce").AddComponent<Light>();
  fill.type=LightType.Directional;fill.intensity=.28f;fill.color=Tint("c5e2ff");
  fill.transform.rotation=Quaternion.Euler(-12,141,0);
  QualitySettings.shadowDistance=55; QualitySettings.antiAliasing=4;
  Shape("Meadow","89b550",down*.15f,new Vector3(180,.3f,180),PrimitiveType.Cube,true);
  Shape("Promenade","ecd39f",new Vector3(0,0,-3),new Vector3(82,.012f,3));
  for(int i=0;i<15;i++){
   var l=Configuration(i);
   lines.Add(l);
   string color=l.length<10?"ffbe0e":l.kN<6?"ff4921":"05809b";
   foreach(float z in new[]{0f,l.length}){
    Vector3 p=new(l.x,0,z);
    float h=l.height+.21f;
    art.Cone("925636",p,.146f,h,.146f,10);
    art.Cone("492f29",p,.165f,.17f,.165f,10);
    art.Cone("ffbc69",p+up*h,.151f,.042f,.133f,10);
    art.Cone("243642",p+up*(l.height-.114f),.159f,.228f,.159f,10);
    for(int j=-1;j<=1;j++)art.Cone(color,p+up*(l.height+j*.076f-.021f),.162f,.042f,.162f,10);
   }
   l.strip=new GameObject("Line "+(i+1)).AddComponent<LineRenderer>();
   l.strip.sharedMaterial=Mat(color); l.strip.generateLightingData=true;
   l.strip.widthMultiplier=.06f;l.Draw();
  }
  Meadow();
  for(int i=-3;i<=3;i++){
   if(i==0)continue;var p=new Vector3(i*10+2,0,-6);
   Shape("Seat","bc7542",p+up*.48f,new Vector3(2,.1f,.5f));
   Shape("Back","bd804f",p+up*.78f-forward*.23f,new Vector3(2,.32f,.08f));
   foreach(int sign in new[]{1,-1})Shape("Leg","334851",p+up*.24f+right*.8f*sign,new Vector3(.1f,.48f,.41f));
  }
 }
}

