using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Park;
public partial class Rider {
 // Lathed garment panels in local bone coordinates, leaving physics boxes intact.
 static Mesh Cut(params float[] profile){
  const int sides=12;
  var verts=new List<Vector3>();var tris=new List<int>();
  for(int i=0;i<profile.Length;i+=2){
   for(int k=0;k<sides;k++){
    float a=(k+.5f)*2*PI/sides;
    verts.Add(new Vector3(Sin(a)*profile[i+1],profile[i],Cos(a)*profile[i+1]));
    if(i==0)continue;
    int a0=(i/2-1)*sides+k,b0=(i/2-1)*sides+(k+1)%sides;
    tris.AddRange(new[]{a0,b0,a0+sides,b0,b0+sides,a0+sides});
   }
  }
  for(int i=1;i<sides-1;i++){
   int j=verts.Count-sides;tris.AddRange(new[]{0,i+1,i,j,j+i,j+i+1});
  }
  var m=new Mesh();m.SetVertices(verts);m.SetTriangles(tris,0);m.RecalculateNormals();return m;
 }
 static Mesh round,band;
 Transform Detail(int index,string col,float x,float y,float z,float w,float h,float d,Mesh mesh=null){
  var t=Shape("Kit",col,zero,one);t.SetParent(bones[index],false);
  t.localPosition=new Vector3(x,y,z);t.localScale=new Vector3(w,h,d);
  if(mesh)t.GetComponent<MeshFilter>().sharedMesh=mesh;
  return t;
 }
 void Dress(){
  round=Cut(-.5f,.09f,-.4f,.31f,-.21f,.46f,0,.5f,.21f,.46f,.4f,.31f,.5f,.09f);
  band=Cut(-.5f,.48f,.5f,.48f);
  void Fit(int i,Mesh m)=>bones[i].GetComponent<MeshFilter>().sharedMesh=m;
  Fit(0,Cut(-.57f,.46f,-.49f,.52f,-.31f,.47f,.14f,.51f,.34f,.58f,.43f,.54f,.5f,.31f));
  Fit(1,Cut(-.48f,.32f,-.36f,.45f,.1f,.55f,.35f,.49f,.48f,.31f));
  var thigh=Cut(-.58f,.35f,-.47f,.56f,-.15f,.59f,.23f,.48f,.52f,.46f,.59f,.26f);
  var shin=Cut(-.59f,.32f,-.45f,.57f,-.21f,.59f,.34f,.42f,.51f,.4f);
  var sleeve=Cut(-.62f,.34f,-.51f,.57f,-.32f,.62f,.32f,.49f,.54f,.48f);
  var wrist=Cut(-.61f,.38f,-.48f,.57f,-.22f,.58f,.38f,.37f,.54f,.36f);
  Detail(0,skin,0,.49f,0,.42f,.21f,.61f,band);
  Detail(0,"c53a24",0,.436f,-.27f,.94f,.25f,.84f,round);
  Detail(0,"ff862e",0,.452f,-.24f,.91f,.21f,.87f,round);
  Detail(0,"c83a26",0,-.48f,0,1.09f,.09f,1.12f,band);
  Detail(0,pants,0,-.578f,0,.97f,.25f,.94f,round);
  // Circular sunrise emblem with two overlapping peaks.
  var patch=Detail(0,"ffdf8c",0,.02f,-.504f,.48f,.085f,.33f,band);
  patch.localRotation=Quaternion.Euler(90,0,0);
  foreach(int sign in new[]{-1,1}){
   var peak=Detail(0,pants,sign*.075f,-.021f,-.555f,.14f,.096f,.015f);
   peak.localRotation=Quaternion.Euler(0,0,45);
  }
  Detail(0,"ffdc87",0,-.1f,-.565f,.4f,.021f,.02f);
  Detail(1,"39252b",0,.078f,-.14f,1.08f,.91f,1.04f,round);
  Detail(1,"124357",0,.37f,0,1.18f,.59f,1.2f,round);
  Detail(1,"12667a",0,.244f,0,1.23f,.196f,1.23f,band);
  Detail(1,"ffb136",0,.66f,0,.22f,.12f,.22f,round);
  Detail(1,"12394b",0,.19f,.58f,1.11f,.064f,.76f,round);
  Detail(1,skin,0,-.134f,.505f,.17f,.14f,.174f,round);
  for(int j=0;j<2;j++){
   int i=2+j*3,k=8+2*j,sign=2*j-1;
   Detail(1,skin,sign*.49f,-.095f,0,.175f,.23f,.22f,round);
   Detail(1,"342533",sign*.19f,-.034f,.497f,.069f,.098f,.074f,round);
   Fit(i,thigh);Fit(i+1,shin);Fit(i+2,Cut(-.5f,.48f,-.24f,.56f,.15f,.52f,.46f,.37f));
   Detail(i+1,"184657",0,.28f,0,1.01f,.17f,1.02f,band);
   Detail(i+1,"fcdfae",0,.428f,0,.79f,.15f,.81f,band);
   Detail(i+2,"fff0d2",0,-.36f,0,1.21f,.31f,1.17f,band);
   Detail(i+2,"f46c2e",0,.04f,-.42f,.68f,.48f,.22f,round);
   Fit(k,sleeve);Fit(k+1,wrist);
   Detail(k,"ffc047",0,.23f,0,1.155f,.143f,1.16f,band);
   Detail(k,"ffe8bb",0,.365f,0,1.11f,.074f,1.12f,band);
   Detail(k+1,"153445",0,.335f,0,.96f,.107f,.97f,band);
   Detail(k+1,skin,0,.586f,0,.96f,.42f,.9f,round);
   Detail(k+1,skin,.38f,.534f,0,.42f,.224f,.46f,round);
  }
 }
}
