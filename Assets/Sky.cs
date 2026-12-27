using UnityEngine;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Park {
 Transform balloon;
 Transform[] wings=new Transform[12];
 void Sky(){
  var horizon=new GameObject("Blue hour gradient");
  var mesh=new Mesh();
  int slices=64;
  Vector3[] vertices=new Vector3[(slices+1)*2];Vector2[] coords=new Vector2[vertices.Length];
  int[] triangles=new int[6*slices];
  for(int i=0;i<=slices;i++){
   float a=i*PI*2/slices;
   for(int k=0;k<2;k++){
    vertices[i*2+k]=new Vector3(Sin(a),k==0?-.5f:3f,Cos(a))*190;
    coords[i*2+k]=new Vector2(.5f,k);
   }
   if(i<slices){
    int j=2*i;
    int[] face={j,j+1,j+2,j+1,j+3,j+2};
    face.CopyTo(triangles,6*i);
   }
  }
  mesh.vertices=vertices;mesh.uv=coords;mesh.triangles=triangles;
  var normals=new Vector3[vertices.Length];for(int i=0;i<normals.Length;i++)normals[i]=up;
  mesh.normals=normals;
  horizon.AddComponent<MeshFilter>().sharedMesh=mesh;
  var r=horizon.AddComponent<MeshRenderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  r.receiveShadows=false;
  var sky=new Material(Mat("ffffff"));
  var gradient=new Texture2D(2,256,TextureFormat.RGBA32,false);
  gradient.wrapMode=TextureWrapMode.Clamp;
  for(int i=0;i<256;i++){
   float a=i*3.5f/255f-.5f;
   Color c=Color.Lerp(Tint("a5d2d1"),Tint("327bdf"),SmoothStep(0,1,InverseLerp(.02f,.55f,a)));
   gradient.SetPixel(0,i,c);gradient.SetPixel(1,i,c);
  }
  gradient.Apply();sky.mainTexture=gradient;r.sharedMaterial=sky;
  // A striped balloon high above the far ridge.
  float[] y={0,.64f,1.72f,2.45f,3.18f,3.65f,3.81f};
  float[] widths={.31f,.8f,1.42f,1.51f,1.24f,.7f,.1f};
  balloon=new GameObject("Balloon").transform;
  var hull=new Mesh();var v=new System.Collections.Generic.List<Vector3>();
  var groups=new[]{new System.Collections.Generic.List<int>(),new System.Collections.Generic.List<int>(),new System.Collections.Generic.List<int>()};
  Vector3 At(int i,int j)=>up*y[j]+new Vector3(Sin(i*PI/12),0,Cos(i*PI/12))*widths[j];
  for(int i=0;i<24;i++)for(int j=0;j<6;j++){
   int k=v.Count;
   v.AddRange(new[]{At(i,j),At(i+1,j),At(i+1,j+1),At(i,j+1)});
   groups[j==0?2:(i/3)%2].AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
  }
  hull.SetVertices(v);hull.subMeshCount=3;
  for(int i=0;i<3;i++)hull.SetTriangles(groups[i],i);
  hull.RecalculateNormals();balloon.gameObject.AddComponent<MeshFilter>().sharedMesh=hull;
  balloon.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{Mat("ff5127"),Mat("ffe9ad"),Mat("db3925")};
  Shape("Basket","613a31",down*.74f,new Vector3(.49f,.36f,.46f)).SetParent(balloon);
  foreach(int j in new[]{-1,1})Shape("Cord","562f32",down*.3f+right*j*.19f,new Vector3(.038f,.7f,.038f)).SetParent(balloon);
  for(int i=0;i<wings.Length;i++)wings[i]=Shape("Swift","303e50",zero,new Vector3(.39f,.045f,.134f));
 }
 void Drift(){
  float t=Time.time;
  balloon.position=new Vector3(12+Sin(t*.042f)*5,10.18f+Sin(t*.28f)*.49f,43);
  for(int i=0;i<wings.Length;i++){
   int j=i/2;float sign=i%2*2-1;
   Vector3 p=new(-15+Cos(t*.099f+j*.034f)*6-j*1.42f,11.4f+Sin(t*.64f+j)*.51f+j*.32f,36+Sin(t*.099f)*4+j*.82f);
   wings[i].rotation=Quaternion.Euler(0,0,sign*(15+Sin(t*5+j*2)*27));
   wings[i].position=p+wings[i].right*sign*.188f;
  }
 }
}

