using static UnityEngine.Vector3;
using UnityEngine;
using static UnityEngine.Mathf;
public partial class Park {
 static readonly Color ink=Tint("102e39"), paper=Tint("fff7e1"), sunlit=Tint("ffbd4d"), sea=Tint("9ae3d0");
 GUIStyle face;
 void Tile(float x,float y,float w,float h,Color c,float radius=12){
  GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
 }
 void Type(float x,float y,float w,float h,string s,int size,Color c,bool bold=false,bool center=false){
  face.fontSize=size;face.normal.textColor=c;
  face.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
  face.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
  GUI.Label(new Rect(x,y,w,h),s,face);
 }
 void CupHUD(float w,float h,Color panel){
  if(phase!=0){
   string title=phase==1?"Старт через "+CeilToInt(timer):phase==3?(winner<0?"Ничья":("Победа   ·   "+NameOf(winner))):games[game]+"    "+CeilToInt(timer)+" с";
   if(game==1&&phase==2){
    Tile(w/2-272,18,544,121,panel,18);
    Type(w/2-270,22,540,36,tricks[trick],26,sunlit,true,true);
    Type(w/2-270,59,540,25,tips[trick]+"   ·   до 20 очков",16,sea,false,true);
    if(InRound&&Time.unscaledTime<penaltyUntil){
     Tile(w/2-118,147,236,34,Tint("fc926d"));
     Type(w/2-118,147,236,34,"Падение   −1",18,ink,true,true);
    }else if(award>=0&&taskTime<1.25f){
     Tile(w/2-118,147,236,34,sunlit);
     Type(w/2-118,147,236,34,NameOf(award)+"   +1",18,ink,true,true);
    }
   }else{
   Tile(w/2-238,22,476,79,panel);
   Type(w/2-238,25,476,40,title,21,sunlit,true,true);
   }
   string score="";
   for(int i=0;i<7;i++)if(i<4?(roster&(1<<i))!=0:i<4+cpu)
    score+=NameOf(i)+" "+((alive&(1<<i))==0?"×":game==1?scores[i].ToString():"•")+"    ";
   Type(w/2-261,game==1&&phase==2?92:64,522,29,score,16,paper,true,true);
   return;
  }
  if(line==null){
   var p=cam.WorldToScreenPoint(ring+forward*1.62f+up*2.25f);
   if(p.z>1&&p.z<12){
    float mid=p.x*w/Screen.width,y=h-p.y*h/Screen.height;
    Tile(mid-108,y-19,216,38,panel);
    Type(mid-108,y-19,216,38,"КУБОК ПАРКА   "+CountBits(roster)+" / 4",16,sunlit,true,true);
   }
   if(AtBoard){
    Tile(w/2-205,h-158,410,52,sunlit);
    Type(w/2-205,h-158,410,52,"G     Соревнования    ·    2–4 игрока",19,ink,true,true);
   }
  }
 }
 void OnGUI(){
  if(menu==0&&Event.current.type!=EventType.Repaint)return;

  if(!help&&menu==0&&!paused&&phase==0&&!AtBoard)return;
  face??=new GUIStyle(GUI.skin.label){padding=new RectOffset(),wordWrap=false};
  float scale=Min(Screen.width/1190f,Screen.height/840f);
  float w=Screen.width/scale,h=Screen.height/scale;
  GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
  if(pendingShot!=null&&Event.current.type==EventType.Repaint){RoomShot();return;}
  if(menu!=0){
   DrawMenu(w,h);
   if(menu!=3)LineBar(w,h,false);
   return;
  }
  var l=line??near;
  var panel=new Color(ink.r,ink.g,ink.b,.93f);
  if(paused){
   Tile(0,0,w,h,new Color(.02f,.09f,.12f,.48f),0);
   float x=w/2-223,y=h/2-143;
   Tile(x,y,446,286,ink,24);
   Type(x,y+25,446,28,"S L A C K    P A R K",15,sunlit,true,true);
   Type(x,y+58,446,55,"Пауза",38,paper,true,true);
   Type(x,y+131,446,30,"Мышь в сторону, противоположную падению",17,sea,false,true);
   Type(x,y+161,446,30,"Мышь вперёд / назад   •   Чест / бэк",17,sea,false,true);
   Tile(x+86,y+217,274,44,sunlit);
   Type(x+86,y+217,274,44,"Esc    Продолжить",19,ink,true,true);
   return;
  }
  Tile(28,26,244,72,panel,17);
  Tile(44,40,44,44,sunlit,22);
  Matrix4x4 normal=GUI.matrix;
  GUIUtility.RotateAroundPivot(45,new Vector2(66,62));
  Tile(57,57,15,15,ink,2);Tile(67,49,12,12,ink,2);GUI.matrix=normal;
  Type(104,33,165,32,"SLACK PARK",21,paper,true);
  Type(105,62,163,24,falling&&InRound&&game==1?"Падение  −1":falling?"Падение":line==null?"Альпийский луг":Flipping?(shoulder?"На плече":$"Сальто {spin:0}°"):blocked>0?stopText:line.airborne?"В полёте":PositionName,16,sea);
  if(l!=null){
   float x=w-337;
   Tile(x,26,309,72,panel,17);
   var c=l.kN<4.8f?sunlit:l.kN<6?Tint("ff865d"):sea;
   Tile(x+12,38,52,48,c,12);
   Type(x+12,38,52,48,(lines.IndexOf(l)+1).ToString("00"),22,ink,true,true);
   void Stat(int i,string title,string val){
    float sx=x+74+i*76;
    Type(sx,36,78,20,title,13,sea,false,true);
    Type(sx,56,78,31,val,18,paper,true,true);
   }
   Stat(0,"Длина",l.length+" м");Stat(1,"Высота",$"{l.height*100:0} см");Stat(2,line==null?"Преднатяг":"Натяг",$"{l.tension/1000:0.0} кН");
  }
  if(rooms)CupHUD(w,h,panel);
  if(connected)VoiceHUD(panel);
  if(!falling&&line!=null&&(Flipping||queued>0||Abs(pitch)>1.42f)){
   string cue=shoulder?(group>=.2f?"На плече  ·  Веди мышь обратно":saveInput<=.62f?"На плече  ·  Нажми Space":"Держи баланс до отскока"):
    Flipping?(line.vy<0&&AirModel.Phase(spin)>185&&AirModel.Phase(spin)<323&&group>=.2f?"На плечо  ·  Оставь группировку":$"Группировка {group*100:0}%  ·  Мышь обратно"):
    "Сальто  ·  На взлёте тяни дальше";
   Tile(w/2-226,h-166,452,43,shoulder?sunlit:panel);
   Type(w/2-225,h-166,450,43,cue,16,shoulder?ink:paper,true,true);
  }
  if(line!=null&&!falling&&blocked>0&&stopText=="Мало места"){
   Tile(w/2-212,99,424,38,panel,10);
   Type(w/2-212,99,424,38,"Отойди от опоры или соперника",17,paper,true,true);
  }
  if(coop&&line!=null&&line.knocked&&!falling){
   Tile(w/2-180,34,360,46,sunlit,14);
   Type(w/2-180,34,360,46,"Бот упал!     R   Реванш",19,ink,true,true);
  }
  if(!InRound&&((line==null&&near!=null&&!AtBoard)||falling)){
   float x=w*.5f-125;
   Tile(x,h-158,250,52,sunlit,15);
   Tile(x+10,h-149,36,34,ink,8);
   Type(x+10,h-149,36,34,falling?"R":"F",19,paper,true,true);
   Type(x+59,h-158,192,52,falling?"Повторить":"Встать на стропу",19,ink,true);
  }
  if(line!=null){
   if(help&&!hideLineBar&&!falling)LineBar(w,h,true);
   return;
  }
  if(!help)return;
  var keys=groundHints;
  float Width(string s){face.fontSize=16;face.fontStyle=FontStyle.Bold;return face.CalcSize(new GUIContent(s)).x;}
  float total=10;
  for(int i=0;i<keys.Length;i+=2)total+=Max(32,Width(keys[i])+18)+Width(keys[i+1])+29;
  float cursor=(w-total)/2;
  Tile(cursor,h-80,total,54,panel,16);cursor+=12;
  for(int i=0;i<keys.Length;i+=2){
   float k=Max(32,Width(keys[i])+18),v=Width(keys[i+1]);
   Tile(cursor,h-69,k,32,paper,7);
   Type(cursor,h-69,k,32,keys[i],16,ink,true,true);
   Type(cursor+k+8,h-69,v+6,32,keys[i+1],16,paper);
   cursor+=k+v+29;
  }
 }
 readonly string[] groundHints={"WASD","Идти","Shift","Бег","Space","Прыжок","Мышь","Обзор","H","Скрыть","Esc","Лобби"};
 void LineBar(float w,float h,bool contextual){
  float start=w*.5f-534,top=h-115;
  Tile(start,top,1068,96,new Color(ink.r,ink.g,ink.b,.96f),18);
  void Hint(float x,int row,float width,string key,string action,bool mouseKey=false){
   float y=top+11+row*42;
   x+=start;
   Tile(x,y,width,32,mouseKey?sea:paper,7);
   Type(x,y,width,32,key,17,ink,true,true);
   Type(x+width+9,y,155,32,action,17,paper,true);
  }
  bool kneeKey=contextual&&stance==1&&fallDir==0;
  Hint(16,0,209,"Мышь влево / вправо","Баланс",true);
  Hint(16,1,209,"Мышь вверх / вниз","Группировка",true);
  Hint(394,0,62,kneeKey?"W":"W / S",kneeKey?(wantsCrook?"Нидроп":"Крук"):"Шаг");
  Hint(394,1,62,"A / D","Поворот");
  Hint(553,0,72,"Space","Вверх");
  Hint(553,1,72,"Ctrl","Присед");
  Hint(719,0,55,"Q / E",contextual&&fallDir<0?"Зацеп / чилл":"Позы");
  Hint(719,1,55,"Alt","Обзор");
  Hint(912,0,37,"F","Сойти");
  if(contextual&&InRound)Hint(912,1,37,"H","Интерфейс");
  else Hint(912,1,37,"R","Заново");
 }
}
