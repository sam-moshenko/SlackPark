using UnityEngine;
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using static UnityEngine.Mathf;
public partial class Park {
 UdpClient socket;
 IPEndPoint endpoint;
 long token,session;
 uint outgoing,latest;
 float received,nextSend;
 bool guest,connected,joining;
 string code="",inputCode="",notice="";
 static long Nonce()=>BitConverter.ToInt64(Guid.NewGuid().ToByteArray(),0);
 void OpenRoom(){
  try{
#if !UNITY_WEBGL || UNITY_EDITOR
   socket=new UdpClient(0);socket.Client.Blocking=false;
#endif
   NewRoom();
#if SLACK_RELAY
   if(!string.IsNullOrEmpty(Application.cloudProjectId)&&!Application.isBatchMode)RelayRoom();
#endif
  }catch(Exception e){notice="Сеть недоступна";Debug.LogWarning(e.Message);}
 }
 readonly System.Collections.Generic.List<IPAddress> addresses=new();
 void NextAddress(){
  if(addresses.Count<2)return;
  int index=addresses.FindIndex(a=>code.StartsWith(a+":",StringComparison.Ordinal));
  code=addresses[(index+1)%addresses.Count]+code.Substring(code.IndexOf(':'));
 }
 string RoomTitle=>guest?"Комната напарника":
#if SLACK_RELAY
  internet?"Моя комната  ·  Unity Relay":
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
  "Парк  ·  без сети";
#else
  "Моя комната  ·  LAN / VPN";
#endif
 void NewRoom(){
  ResetCrew();
#if SLACK_RELAY
  StopRelay();
#endif
  if(guest)foreach(var b in helpers)b.Hide();
  connected=guest=joining=false;endpoint=null;latest=outgoing=0;
  token=Nonce();session=0;
  if(socket==null){code="";return;}
  addresses.Clear();
  IPAddress ip=IPAddress.Loopback;
  try{
   foreach(var addr in Dns.GetHostAddresses(Dns.GetHostName())){
    if(addr.AddressFamily!=AddressFamily.InterNetwork||IPAddress.IsLoopback(addr))continue;
    var a=addr.GetAddressBytes();
    if(a[0]==192&&a[1]==168||a[0]==10||a[0]==172&&a[1]>=16&&a[1]<=31||a[0]==100&&a[1]>=64&&a[1]<=127){addresses.Add(addr);if(IPAddress.IsLoopback(ip))ip=addr;}
   }
  }catch(SocketException){}
  code=ip+":"+((IPEndPoint)socket.Client.LocalEndPoint).Port+"#"+token.ToString("X16");
  notice="Лобби создано";
 }
 void Join(string value){
  if(connected||joining)return;
#if SLACK_RELAY
  if(changing)return;
  if(!value.Contains("#")&&value.Trim().Length>0){
   if(value.Trim().ToUpperInvariant()==code){notice="Это твоя комната";return;}
   RelayRoom(value.Trim().ToUpperInvariant());return;
  }
#endif
  if(socket==null){notice="Введи код Relay";return;}
  var s=value.Trim().Split(':','#');
  if(s.Length!=3||!IPAddress.TryParse(s[0],out var addr)||addr.AddressFamily!=AddressFamily.InterNetwork||
     !ushort.TryParse(s[1],out var port)||port<1024||!long.TryParse(s[2],System.Globalization.NumberStyles.HexNumber,null,out var key)||key==token){
   notice="Проверь код другого игрока";return;
  }
#if SLACK_RELAY
  StopRelay();
#endif
  foreach(var b in helpers)b.Hide();
  ResetCrew();endpoint=new IPEndPoint(addr,port);guest=joining=true;received=Time.realtimeSinceStartup;
  token=key;session=Nonce();code=value.Trim();latest=outgoing=0;notice="Подключение…";
 }
 const int Protocol=0x53504B0B;
 class Link {
  public IPEndPoint address;
  public long nonce;
  public uint sequence;
  public float seen;
  public ulong relay;
 }
 readonly Link[] links=new Link[4];
 readonly Motion[] framesNet=new Motion[4];
 readonly bool[] present=new bool[4];
 int me;
 int Players {get{int n=1;for(int i=0;i<4;i++)if(i!=me&&present[i])n++;return n;}}
 void ResetCrew(){
  ResetVoice();
  for(int i=0;i<4;i++){
   links[i]=null;present[i]=false;
   visitors[i]?.Hide();
  }
  me=0;ResetContest();
 }
 bool RoomReady=>socket!=null
#if SLACK_RELAY
  ||internet
#endif
  ;
 void SendRoom(bool bye=false){
  if(!RoomReady)return;
  if(guest){if(endpoint!=null)SendTo(0,bye);return;}
  for(int i=1;i<4;i++)if(links[i]!=null)SendTo(i,bye);
 }
 void SendTo(int index,bool bye){
  var link=links[index];
  using var stream=new MemoryStream(1150);
  using var w=new BinaryWriter(stream);
  w.Write(Protocol);w.Write(token);w.Write(guest?session:link.nonce);w.Write(++outgoing);
  w.Write((byte)(bye?3:guest?1:2));
  if(!bye){
   if(guest){
    Capture().Write(w);WriteRequest(w);
   }else{
    w.Write((byte)index);
    Capture().Write(w);
    for(int j=1;j<4;j++){
     w.Write(present[j]);
     if(!present[j])continue;
     Motion f=framesNet[j];
     var p=visitors[j];
     if(p.body!=null&&p.round==f.round&&p.move.lane==f.lane)f.Body(p.body);
     f.Write(w);
    }
    var target=visitors[index];
    w.Write((sbyte)(target.body==null?-1:target.move.lane));
    if(target.body!=null)target.source.Snapshot(w);
    WriteContest(w);
    foreach(var b in helpers){
     w.Write((byte)(b.down?2:b.body==null?0:1));
     if(b.body!=null)b.move.Write(w);
    }
    WriteDrive(w,phase==0&&leader==me);
   }
  }
#if SLACK_RELAY
  if(internet){SendRelay(stream.GetBuffer(),(int)stream.Length,guest?0:link.relay);return;}
#endif
  try{socket.Send(stream.GetBuffer(),(int)stream.Length,guest?endpoint:link.address);}catch(SocketException){}
 }
 void Disconnect(){SendRoom(true);NewRoom();}
 void OnDestroy(){if(menu==4)SaveMix();ResetVoice();if(RoomReady){SendRoom(true);socket?.Close();socket=null;
#if SLACK_RELAY
  StopRelay();
#endif
 }}
 void Lost(int id){
  if(guest){NewRoom();notice="Связь с ведущим потеряна";return;}
  ClearVoice(id);links[id]=null;present[id]=false;visitors[id].Hide();
  connected=Players>1;notice="Игрок вышел";
  ForgetPlayer(id);
 }
 void Packet(byte[] bytes,IPEndPoint from,float now,ulong relay=0){
  if(bytes.Length<25||bytes.Length>1300||guest&&!from.Equals(endpoint))return;
  using var r=new BinaryReader(new MemoryStream(bytes));
  if(r.ReadInt32()!=Protocol||r.ReadInt64()!=token)return;
  long nonce=r.ReadInt64();uint seq=r.ReadUInt32();byte type=r.ReadByte();
  if(type==4){ReceiveVoice(r,from,relay,nonce,seq);return;}
  if(!guest){
   int slot=-1;
   for(int i=1;i<4;i++){
    var link=links[i];
    if(link==null){if(slot<0)slot=i;continue;}
    if(link.address.Equals(from)&&link.relay==relay){
     if(link.nonce!=nonce||seq<=link.sequence)return;
     slot=i;break;
    }
   }
   if(slot<0||links[slot]==null&&phase>0&&(roster&(1<<slot))!=0)return;
   if(type==3&&links[slot]!=null){Lost(slot);return;}
   if(type!=1)return;
   Motion f=Motion.Read(r);
   if(f.lane>=lines.Count)return;
   ReadRequest(r,slot);
   var sender=links[slot]??=new Link{address=from,nonce=nonce,relay=relay};
   sender.sequence=seq;sender.seen=now;present[slot]=true;framesNet[slot]=f;
  }else{
   if(session!=nonce||seq<=latest)return;
   if(type==3){Lost(0);return;}
   if(type!=2)return;
   int id=r.ReadByte();if(id<1||id>3)return;
   me=id;present[0]=true;framesNet[0]=Motion.Read(r);
   for(int i=1;i<4;i++){
    bool was=present[i];present[i]=r.ReadBoolean();if(was&&!present[i])ClearVoice(i);if(present[i])framesNet[i]=Motion.Read(r);
   }
   int lane=r.ReadSByte();
   if(lane>=0){
    int n=r.ReadByte();if(n<2||n>112||lane>=lines.Count)return;
    var wave=new short[2*(n-1)];
    for(int i=0;i<wave.Length;i++)wave[i]=r.ReadInt16();
    var mine=framesNet[me];
    if(line==lines[lane]&&mine.lane==lane&&mine.round==mountId&&!falling){
     line.ApplyWave(wave);if(!directed)line.Reconcile(mine.height,mine.velocity);
    }
   }
   ReadContest(r);
   foreach(var b in helpers){
    int status=r.ReadByte();
    if(status==1){
     Motion f=Motion.Read(r);if(f.lane<0)return;
     if(b.down)b.Hide();b.Attach(lines[f.lane],f,1);b.body.Reconcile(f.height,f.velocity);
    }else if(status==2){if(b.body!=null)b.Drop();}
    else if(b.round>=0)b.Hide();
   }
   ReadDrive(r,out cupAlong,out cupAcross);
   latest=seq;received=now;
  }
  if(!connected){notice="Игрок подключён";Debug.Log("Room connected "+me);}
  connected=true;joining=false;
 }
 void PollRoom(){
  if(!RoomReady)return;
  float now=Time.realtimeSinceStartup;
#if SLACK_RELAY
  if(changing)return;
  if(!internet)
#endif
  try{
   for(int i=0;i<48&&socket.Available>0;i++){
    IPEndPoint from=null;
    var data=socket.Receive(ref from);
    try{Packet(data,from,now);}catch(IOException){}catch(InvalidDataException){}
   }
  }catch(SocketException){}
  if(!guest){
   for(int i=1;i<4;i++)if(links[i]!=null&&now-links[i].seen>6)Lost(i);
  }
  if(!connected&&!joining)return;
  if(guest&&now-received>6){NewRoom();notice="Нет ответа. Проверь сеть и код.";return;}
  if(now>=nextSend){nextSend=now+(joining?.18f:1f/35);SendRoom();}
 }
}
