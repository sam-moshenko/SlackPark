using UnityEngine;
using System.IO;
public partial class Park{
 bool postcards;
 int frames;
 void Postcards(){
  if(frames==0)Debug.Log("Shot begin");
  frames++;
  if(frames%125!=0)return;
  int n=frames/125;
  var rt=new RenderTexture(960,540,24);rt.antiAliasing=4;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
  var tex=new Texture2D(960,540,TextureFormat.RGB24,false);
  tex.ReadPixels(new Rect(0,0,960,540),0,0);
  File.WriteAllBytes(Path.Combine(Application.dataPath,"..","mirror"+n+".png"),tex.EncodeToPNG());
  RenderTexture.active=null;cam.targetTexture=null;rt.Release();Destroy(rt);Destroy(tex);Debug.Log("Shot "+n);
  if(n==1){TogglePartners();Mount(lines[11],9);angle=0;orbit=28;viewPitch=40;zoom=2.6f;ChangeStance(1);}
  if(n==2)doubleK=1;
  if(n==3){turn=-90;orbit=28;}
  if(n==4){turn=-180;orbit=28;}
  if(n==5){doubleK=0;}
  if(n==6){Mount(lines[11],9);angle=0;flipped=true;swap=-1;ChangeStance(1);orbit=-28;}
  if(n==7){pitch=-1.62f;orbit=52;viewPitch=17;}
  if(n==8){pitch=1.62f;orbit=-34;viewPitch=50;}
  if(n==9){Mount(lines[11],9);angle=0;pitch=1.62f;orbit=34;}
  if(n==10){Mount(lines[11],9);angle=0;pitch=-1.62f;orbit=66;viewPitch=14;zoom=3.1f;}
  if(n==12)ChangeStance(2);
  if(n==13)Application.Quit();
 }
}
