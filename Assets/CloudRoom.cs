#if SLACK_RELAY
using System;
using System.Net;
using UnityEngine;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Unity.Networking.Transport.Relay;

public partial class Park {
 NetworkManager net;
 UnityTransport transport;
#if UNITY_WEBGL && !UNITY_EDITOR
 const string RelayProtocol="wss";
#else
 const string RelayProtocol="dtls";
#endif
 bool internet,changing;

 int generation;
 static readonly IPEndPoint RelayPeer=new IPEndPoint(IPAddress.Loopback,1);
 void StopRelay(){
  generation++;internet=changing=false;
  if(net!=null&&net.IsListening)net.Shutdown(true);
 }
 async void RelayRoom(string join=null){
  if(changing||connected||joining)return;
  StopRelay();int attempt=generation;
  changing=true;notice="Связь с Unity Relay…";
  try{
   if(net==null){
    var root=new GameObject("SlackPark Session");
    net=root.AddComponent<NetworkManager>();
    transport=root.AddComponent<UnityTransport>();
    transport.UseWebSockets=RelayProtocol=="wss";
    net.NetworkConfig=new NetworkConfig{NetworkTransport=transport,EnableSceneManagement=false};
   }
   while(net.ShutdownInProgress)await System.Threading.Tasks.Task.Yield();
   if(UnityServices.State!=ServicesInitializationState.Initialized)await UnityServices.InitializeAsync(relayTest?new InitializationOptions().SetProfile("cup"+testIndex):new InitializationOptions());
   if(!AuthenticationService.Instance.IsSignedIn)await AuthenticationService.Instance.SignInAnonymouslyAsync();
   if(attempt!=generation||!this)return;
   if(join==null){
    var allocation=await RelayService.Instance.CreateAllocationAsync(3);
    string id=await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
    if(attempt!=generation||!this)return;
    transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation,RelayProtocol));
    if(!net.StartHost())throw new InvalidOperationException();
    code=id;notice="Интернет-лобби создано";
   }else{
    var allocation=await RelayService.Instance.JoinAllocationAsync(join);
    if(attempt!=generation||!this)return;
    transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation,RelayProtocol));
    if(!net.StartClient())throw new InvalidOperationException();
    foreach(var b in helpers)b.Hide();
    guest=joining=true;endpoint=RelayPeer;session=Nonce();received=Time.realtimeSinceStartup;
    ResetCrew();code=join;notice="Подключение…";
   }
   token=0;latest=outgoing=0;internet=true;
   net.CustomMessagingManager.OnUnnamedMessage+=ReceiveRelay;
  }catch(Exception error){
   if(attempt!=generation||!this)return;
   if(relayTest)Debug.LogException(error);else Debug.LogWarning(error.Message);StopRelay();NewRoom();notice=socket==null?"Relay недоступен. Можно играть с ботами.":"Relay недоступен. Работает LAN / VPN.";
  }finally{if(attempt==generation)changing=false;}
 }
 void ReceiveRelay(ulong id,FastBufferReader reader){
  int count=reader.Length-reader.Position;if(!internet||count>1300||count<25||id==net.LocalClientId)return;
  byte[] buffer=new byte[count];
  reader.ReadBytesSafe(ref buffer,count);

  try{Packet(buffer,RelayPeer,Time.realtimeSinceStartup,id);}
  catch(System.IO.IOException){}catch(System.IO.InvalidDataException){}
 }
 void SendRelay(byte[] data,int length,ulong remoteId){
  if(!net||!net.IsListening||!net.IsConnectedClient)return;
  using var writer=new FastBufferWriter(length,Allocator.Temp);
  writer.WriteBytesSafe(data,length);
  net.CustomMessagingManager.SendUnnamedMessage(remoteId,writer,data[24]==4?NetworkDelivery.Unreliable:NetworkDelivery.UnreliableSequenced);
 }
}
#endif
