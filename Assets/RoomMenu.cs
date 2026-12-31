using UnityEngine;
using static UnityEngine.Mathf;
public partial class Park {
 int menu;
 void Menu(int page){
  if(menu!=page)FlushOptions();
  menu=page;paused=menu!=0&&!connected;
  Cursor.lockState=menu!=0?CursorLockMode.None:CursorLockMode.Locked;

 }
 void DrawMenu(float w,float h){
  float x=w/2-305,y=h/2-235;
  Tile(0,0,w,h,new Color(.01f,.09f,.12f,.55f),0);
  Tile(x,y,610,470,ink,22);
  bool Button(float a,float b,float width,string label,bool active=false){
   Rect box=new Rect(x+a,y+b,width,39);
   bool over=box.Contains(Event.current.mousePosition);
   Tile(box.x,box.y,width,39,active?sunlit:over?sea:Tint("28505d"),9);
   Type(box.x,box.y,width,39,label,16,active||over?ink:paper,true,true);
   return GUI.Button(box,"",GUIStyle.none);
  }
  Type(x+25,y+14,400,30,"S L A C K   P A R K     /     "+(Players+" из 4"),15,sea,true);
  if(menu==3){
   int total=CountBits(roster)+cpu;
   bool choose=leader==me;
   Type(x+25,y+56,560,42,"Кубок парка   ·   "+total+" / 4",29,paper,true);
   if(Button(404,56,181,"Сложность"))Menu(6);
   Type(x+25,y+100,560,29,"Выбирает режим   ·   "+NameOf(leader),17,sea);
   for(int i=0;i<2;i++)if(Button(25+i*285,145,275,games[i],game==i)&&choose)Ask(i+1);
   Type(x+25,y+192,560,34,game==0?"Удержись дольше остальных. Лимит 45 секунд.":"Первый за трюк +1, падение −1. Победа при 20 очках.",16,sea);
   Type(x+25,y+246,190,35,"Боты    "+cpu,19,paper,true);
   if(Button(161,244,48,"−")&&choose)Ask(4);
   if(Button(218,244,48,"+")&&choose)Ask(3);
   if(cpu>0&&Button(282,244,303,(game==1&&botMode==4?"Мастер":modes[botMode])+"    ›")&&choose)Ask(5);
   string text=total<2?"Войдите в круг вдвоём или добавьте бота.":"На старте   ·   ";
   if(total>=2)for(int i=0;i<7;i++)if(i<4?(roster&(1<<i))!=0:i<4+cpu)text+=NameOf(i)+"    ";
   Type(x+25,y+303,560,34,text,16,sea);
   if(cpu>0&&botMode==4&&game==0)Type(x+25,y+340,560,29,"Повторяет ведущего через 0,5 / 1 / 2 с по номеру бота",15,paper);
   if(Button(25,395,361,choose?(total>=2?"Начать":"Нужен соперник"):"Ждём ведущего",choose&&total>=2)&&choose&&total>=2){Ask(6);Menu(0);}
   if(Button(400,395,185,"Закрыть"))Menu(0);
   return;
  }
  bool cupPage=menu==6;
  if(cupPage){
   if(Button(25,58,165,"Кубок парка"))Menu(3);
   Button(200,58,180,"Сложность",true);
   Type(x+388,y+58,205,39,leader==me?"Общая для всех":"Выбирает ведущий",15,sea,true,true);
  }else{
  if(Button(25,58,124,"Лобби",menu==1))Menu(1);
  if(Button(157,58,150,"Управление",menu==5))Menu(5);
  if(Button(315,58,146,"Сложность",menu==2))Menu(2);
  if(Button(469,58,116,"Звук",menu==4))Menu(4);
  }
  if(menu==5){
   Type(x+25,y+112,560,34,"На стропе",23,paper,true);
   Type(x+343,y+112,241,34,"H   ·   Скрыть весь интерфейс",15,sea);
   void Guide(int row,string key,string action){
    float top=y+154+row*40;
    Type(x+25,top,213,34,key,17,sea,true);
    Type(x+238,top,350,34,action,17,paper);
   }
   Guide(0,"Мышь влево / вправо","Баланс");
   Guide(1,"Мышь вверх / вниз","Группировка в полёте");
   Guide(2,"Мышь к центру","Раскрыться перед приземлением");
   Guide(3,"W + S","Korean · внизу Line snap");
   Guide(4,"A + W / W + D","Buttbounce · внизу Line snap");
   if(Button(25,358,560,hideLineBar?"Подсказки на стропе   ·   Выкл":"Подсказки на стропе   ·   Вкл",!hideLineBar)){
    hideLineBar=!hideLineBar;
    if(!hideLineBar)help=true;
    ChangedOptions();
   }
  }else if(menu==4){
   for(int i=0;i<mix.Length;i++){
    float top=y+102+i*40;
    Type(x+26,top,190,36,channels[i],17,paper,true);
    float amount=GUI.HorizontalSlider(new Rect(x+218,top+12,295,24),mix[i],0,1);
    Type(x+515,top,75,36,RoundToInt(amount*100)+"%",16,sea,true,true);
    if(amount!=mix[i]){
     mix[i]=amount;ApplyMix();ChangedOptions();
     if(i<=1&&Time.unscaledTime>=previewAt){TapeHit(.6f,true,10);previewAt=Time.unscaledTime+.3f;}
    }
   }
   if(Button(25,305,275,"Послушать   ·   1 кН"))PreviewTape(1);
   if(Button(310,305,275,"Послушать   ·   10 кН"))PreviewTape(10);
   if(Button(25,353,175,"Сбросить")){ResetMix();ChangedOptions();}
   Type(x+216,y+353,375,39,VoiceHelp,15,sea);
  }else if(menu==1){
   Type(x+25,y+110,560,30,RoomTitle,19,paper,true);
   if(!guest&&addresses.Count>1&&code.Contains("#")&&Button(420,103,165,"Сменить сеть"))NextAddress();
   Type(x+25,y+148,440,38,code,16,sea);
   if(Application.platform!=RuntimePlatform.WebGLPlayer&&Button(447,148,138,"Копировать")){GUIUtility.systemCopyBuffer=code;notice="Код скопирован";}
   if(!connected&&!joining){
    Type(x+25,y+206,560,26,"Код другой комнаты",17,paper,true);
    var box=new GUIStyle(GUI.skin.textField){fontSize=17,alignment=TextAnchor.MiddleLeft};
    inputCode=GUI.TextField(new Rect(x+25,y+240,411,40),inputCode,80,box);
    if(Application.platform!=RuntimePlatform.WebGLPlayer&&Button(447,240,138,"Вставить"))inputCode=GUIUtility.systemCopyBuffer.Trim();
    if(Button(25,294,560,"Войти по коду",true))Join(inputCode);
   }else if(Button(25,250,560,joining?"Отменить":"Выйти в свою комнату"))Disconnect();
#if SLACK_RELAY
   if(!internet&&!changing&&!joining&&!connected&&Button(247,103,160,"Создать в Relay"))RelayRoom();
#endif
   Type(x+25,y+348,560,28,notice,17,sea,true,true);
  }else{
   float Slider(string label,float val,float low,float high,float top,float left=25,float width=266){
    Type(x+left,y+top,width-67,28,label,16,paper,true);
    Type(x+left+width-65,y+top,65,28,$"{val:F2} ×",16,sea,true,true);
    float next=GUI.HorizontalSlider(new Rect(x+left,y+top+31,width,22),val,low,high);
    if(next!=val)ChangedOptions();
    return next;
   }
   bool locked=InRound||cupPage&&leader!=me;
   bool enabled=GUI.enabled;
   GUI.enabled=enabled&&!locked;
   float n=Slider("Флуктуации",locked?cupGust:gust,0,20,103);
   float speed=Slider("Потеря баланса",locked?cupLoss:loss,.4f,30,103,315);
   float assist=Slider("Притяжение к стропе",locked?cupAssist:recenter,0,2,157,25,556);
   float along=Slider("Прыжок вперёд / назад",locked?cupAlong:jumpAlong,0,3,212);
   float across=Slider("Прыжок вбок",locked?cupAcross:jumpAcross,0,3,212,315);
   GUI.enabled=enabled;
   Type(x+25,y+266,560,32,"Наклон внизу задаёт толчок. Для сальто на месте наклонись позже.",15,sea);
   if(!locked){gust=n;loss=speed;recenter=assist;jumpAlong=along;jumpAcross=across;}
   void PoolToggle(int bit,float xPos,string text){
    bool selected=((locked?cupPool:pool)&bit)!=0;
    bool click=Button(xPos,305,274,text,selected);
    Tile(x+xPos+10,y+315,18,18,selected?ink:paper,4);
    if(selected)Tile(x+xPos+14,y+319,10,10,sunlit,2);
    if(click&&!locked){
     int next=pool^bit;
     if(next!=0){pool=next;ChangedOptions();}
    }
   }
   PoolToggle(EasyPool,25,"Простые трюки");
   PoolToggle(HardPool,311,"Сложные трюки");
   if(!locked&&Button(25,348,215,"Сбросить")){gust=2;loss=3;recenter=1;jumpAlong=DefaultAlong;jumpAcross=DefaultAcross;pool=EasyPool;ChangedOptions();}
   if(Button(255,348,330,"Сбросить ракурс   ·   Alt")){
    orbitOffset=0;linePitch=8;zoom=4;orbit=line==null?0:FacingYaw;viewPitch=8;ChangedOptions();
   }
  }
  if(cupPage){if(Button(25,406,560,"Вернуться к кубку",true))Menu(3);return;}
  if(Button(25,406,375,connected?"Вернуться  ·  игра идёт":"Продолжить",true))Menu(0);
  if(Application.platform!=RuntimePlatform.WebGLPlayer&&Button(412,406,173,"Закрыть игру"))Application.Quit();
 }
}
