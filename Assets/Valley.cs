using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

public partial class Park {
 // Batch flat-shaded facets by pigment.
 class Facets {
  Dictionary<string,List<Vector3>> batches=new();
  public void Tri(string col,Vector3 a,Vector3 b,Vector3 c){
   if(!batches.TryGetValue(col,out var v))batches.Add(col,v=new List<Vector3>());
   v.Add(a);v.Add(b);v.Add(c);
  }
  public void Build(){
   var root=new GameObject("Ile Alatau").transform;
   foreach(var pair in batches){
    var go=new GameObject(pair.Key);go.transform.parent=root;
    var m=new Mesh();m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
    m.SetVertices(pair.Value);var ix=new int[pair.Value.Count];for(int i=0;i<ix.Length;i++)ix[i]=i;
    m.SetTriangles(ix,0);m.RecalculateNormals();
    if(pair.Key=="fff6dc"){
     var normals=m.normals;
     for(int i=0;i<normals.Length;i++)if(normals[i].y<0)normals[i]=new Vector3(-.51f,.11f,-.84f);
     m.normals=normals;
     go.GetComponent<Transform>().name="Cirrus";
    }
    go.AddComponent<MeshFilter>().sharedMesh=m;
    var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=Mat(pair.Key);
    if(pair.Key=="fff6dc")r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   }
   batches.Clear();
  }
  public void Cone(string color,Vector3 p,float w,float h,float top=0,int n=8,float depth=1,float rough=0){
   var ring=new Vector3[n];var q=new Vector3[n];
   float start=Range(0f,6f);
   for(int i=0;i<n;i++){
    float a=start+i*PI*2/n;
    Vector3 v=new(Sin(a),0,Cos(a)*depth);
    ring[i]=p+v*w*Range(1-rough,1+rough)+up*Range(0,rough*h*.44f);
    q[i]=p+up*h+v*top;
   }
   for(int i=0;i<n;i++){
    int j=(i+1)%n;
    Tri(color,ring[i],ring[j],q[i]);
    if(top>0){Tri(color,q[i],ring[j],q[j]);Tri(color,p+up*h,q[i],q[j]);}
    Tri(color,p,ring[j],ring[i]);
   }
  }
 }
 Facets art=new();
 void Pine(Vector3 p,float h){
  art.Cone("674333",p,h*.036f,h*.79f,h*.015f,6);
  var colors=p.magnitude>38?new[]{"426b78","447785","48828a","538e8a"}:value<.5?new[]{"164849","1e6054","30765d","488962"}:new[]{"143c45","1b5150","226359","3d7760"};
  for(int k=0;k<4;k++){
   float s=h*(.234f-.036f*k);
   art.Cone(colors[k],p+up*h*(.16f+k*.174f),s,h*(.434f-.034f*k),0,9,1,.22f);
  }
 }
 void Peaks(){
  for(int layer=0;layer<2;layer++){
   int n=layer==0?32:45;
   for(int i=0;i<n;i++){
    float a=i*2*PI/n;
    Vector3 p=new Vector3(Sin(a),0,Cos(a))*(layer==0?Range(76f,95):Range(55f,67))+forward*8+down*3;
    float h=layer==0?Range(16f,29):Range(7f,15),w=Range(15f,27);
    Vector3 peak=p+up*h+right*Range(-5f,5);
    var feet=new Vector3[12];var snow=new Vector3[12];
    for(int j=0;j<12;j++){
     float b=j*PI/6;
     feet[j]=p+new Vector3(Sin(b),0,Cos(b))*Range(.67f,1.28f)*w;
     snow[j]=Vector3.Lerp(feet[j],peak,Range(.51f,.88f))+up*Range(.2f,1.35f);
    }
    for(int j=0;j<12;j++){
     int k=(j+1)%12;
     string rock=layer==0?"748eac":"557e91";
     art.Tri(rock,feet[j],feet[k],snow[j]);
     art.Tri(rock,snow[j],feet[k],snow[k]);
     art.Tri(layer==0?"f4f8fc":"5a8996",snow[j],snow[k],peak);
    }
   }
  }
  for(int i=0;i<21;i++){
   float a=Range(0f,6.28f);
   Vector3 p=new Vector3(Sin(a),0,Cos(a))*Range(55f,85)+up*Range(14f,29);
   for(int j=0;j<4;j++)art.Cone("fff6dc",p+right*j*2,Range(2f,5),Range(.6f,2.8f),1,8,.76f);
  }
 }
 void Meadow(){
  InitState(841);
  Peaks();
  for(int i=0;i<465;i++){
   float a=Range(0f,PI*2);
   var p=new Vector3(Sin(a),0,Cos(a))*Range(40f,59)+forward*9;
   Pine(p,Range(2.7f,7.4f));
  }
  for(int i=0;i<112;i++){
   float x=Range(-38f,38),z=Range(0f,1)<.23f?Range(-18f,-10):Range(34f,41);
   Pine(new Vector3(x,0,z),Range(3.2f,7.7f));
  }
  for(int i=0;i<15;i++){
   var l=lines[i];
   for(int j=0;j<2;j++)Pine(new Vector3(l.x+Range(-1.8f,1.8f),0,l.length+Range(10f,18)),Range(2.7f,5.8f));
   if(i==14)continue;
   for(int j=0;j<2;j++){
    Vector3 p=new(l.x+2.5f,0,j==0?Range(2f,5):l.length*.84f);
    if(i%3==0)art.Cone("62933c",p,.56f,.57f,.19f,8);
    else if(j==0&&i%3==1){
     art.Cone("644534",p,.036f,2.86f,.036f);
     Sail(p+up*2.72f,i%2==0?"ee5b30":"098487");
    }
    for(int k=0;k<6;k++){
     var q=p+new Vector3(Range(-.7f,.7f),0,Range(-1f,1));
     float w=Range(.16f,.42f);
     art.Cone(k%3==0?"778683":k%2==0?"479248":"75ac43",q,w,w*Range(.6f,1.3f),w*.4f,7,1,.23f);
    }
   }
  }
  art.Build();
  string[] colors={"88b94a","83b450","96bf56","84b54a","81ad49"};
  for(int i=0;i<1600;i++){
   var p=new Vector3(Range(-41f,41),Range(.0005f,.004f),Range(-9f,38));
   if(Abs(p.z+3)<1.6f)continue;
   art.Cone(colors[i%5],p,Range(.18f,1.65f),.0001f,0,7,.56f,.38f);
  }
  string[] blades={"5c963f","aec947","699f40","c9d353"};
  for(int i=0;i<13600;i++){
   var p=new Vector3(Range(-39f,39),.005f,Range(-9f,34));
   float band=Abs(Repeat(p.x+2.5f,5)-2.5f);
   if(Abs(p.z+3)<1.54f||band<.78f&&value<.9f)continue;
   float h=Range(.045f,.2f)*(band<1?.34f:1);
   for(int j=-1;j<=1;j++){
    var a=p+right*j*h*.2f;
    var b=a+new Vector3(.33f,0,.09f)*h;
    var c=a+new Vector3(j*.55f+.3f,Range(.5f,1.2f),.23f)*h;
    art.Tri(blades[i%4],a,c,b);art.Tri(blades[i%4],a,b,c);
   }
   if(i%9==0&&band>1){
    var q=p+up*h;
    art.Cone(i%3==0&&i%4==0?"ffc018":i%5==0?"ea6046":"fff6d3",q,.054f,.036f,.028f,5);
   }
  }
  art.Build();
 }
 void Sail(Vector3 p,string color){
  for(int i=0;i<6;i++){
   Vector3 a=p+down*.27f*i,b=a+down*.27f;
   Vector3 c=a+right*(.53f-.012f*i*i)+forward*.09f*Sin(i);
   Vector3 d=b+right*(.53f-.012f*(i+1)*(i+1))+forward*.09f*Sin(i+1);
   var ink=i==1?"ffedcb":color;
   art.Tri(ink,a,c,b);art.Tri(ink,b,c,d);art.Tri(ink,b,c,a);art.Tri(ink,d,c,b);
  }
 }
}


