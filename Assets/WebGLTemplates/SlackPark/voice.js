window.ParkVoice=(()=>{
 let ctx,volume,stream,source,recorder,worklet,session=0,status=0,mode=0;
 const queue=[],players=new Map();
 const picker=document.querySelector('#voiceInput');
 const requestInput=()=>navigator.mediaDevices.getUserMedia({audio:{...(picker?.value?{deviceId:{exact:picker.value}}:{}),echoCancellation:true,noiseSuppression:true,channelCount:1}});
 const available=()=>!!(window.isSecureContext&&navigator.mediaDevices?.getUserMedia&&ctx?.audioWorklet);
 let banner,hide;
 function notify(text){
  if(document.querySelector('#pad')){window.ParkTouch?.label?.(text);return}
  if(!banner){
   banner=document.createElement('output');
   banner.style='position:fixed;left:50%;top:18%;transform:translateX(-50%);z-index:10;background:#102e39;color:white;padding:10px 15px;border-radius:12px;pointer-events:none';
   document.body.append(banner);
  }
  banner.hidden=false;banner.textContent=text;clearTimeout(hide);hide=setTimeout(()=>banner.hidden=true,3200);
 }
 let incomingTimer,signalUntil=0,lastPacket=0;
 function showSignal(text){
  const button=document.querySelector('#pad .voice button');
  if(!button||mode!==1)return;
  lastPacket=Date.now();
  if(button.textContent===text)return;
  button.textContent=text;
  clearTimeout(incomingTimer);
  incomingTimer=setTimeout(function reset(){
   if(mode!==1)return;
   const left=500-(Date.now()-lastPacket);
   if(left>0){incomingTimer=setTimeout(reset,left);return}
   button.textContent='Выкл. голос';
  },500);
 }
 function init(context,dest){
  ctx=context;volume=ctx.createGain();volume.connect(dest);
 }
 function indicator(){
  const b=document.querySelector('#pad .voice')?.children[1];
  if(!b)return;
  b.setAttribute('aria-pressed',String(status>0));
  b.textContent=status===1?'Отмена':status===2?'Микр. вкл.':'Говорить';
  if(!available())b.textContent='Только приём';
 }
 function stop(){
  session++;status=0;queue.length=0;
  if(recorder){recorder.port.onmessage=null;recorder.port.close();recorder.disconnect()}
  source?.disconnect();stream?.getTracks().forEach(track=>track.stop());
  if(stream&&navigator.audioSession){try{navigator.audioSession.type='playback'}catch{}}
  stream=source=recorder=null;indicator();
 }
 async function begin(){
  if(status!==0)return;
  if(mode!==1||document.hidden||!available()){status=-1;return}
  const token=++session;status=1;indicator();
  try{
   notify("Запрашиваю микрофон…");
   const input=await requestInput();
   if(token!==session){input.getTracks().forEach(t=>t.stop());return}
   stream=input;
   input.getAudioTracks?.()[0]?.addEventListener('ended',()=>{if(token===session)stop()});
   if(navigator.audioSession){try{navigator.audioSession.type='play-and-record'}catch{}}
   if(!worklet)worklet=ctx.audioWorklet.addModule('recorder.js');
   await worklet;
   if(token!==session)return;
   source=ctx.createMediaStreamSource(input);
   recorder=new AudioWorkletNode(ctx,'park-recorder',{numberOfInputs:1,numberOfOutputs:1,outputChannelCount:[1]});
   let lastSound=Date.now(),reported=false;
   recorder.port.onmessage=({data})=>{
    if(token!==session)return;
    if(data.some(v=>Math.abs(v)>98)){
     lastSound=Date.now();
     if(reported){notify('Микрофон · сигнал есть');reported=false}
    }else if(!reported&&Date.now()-lastSound>1700){
     reported=true;notify('С микрофона идёт тишина. Проверь Mute и выбранный вход.');
    }
    if(queue.length>=5)queue.shift();
    queue.push(data);
   };
   // The worklet writes no output samples. Never play the local mic back.
   source.connect(recorder);recorder.connect(ctx.destination);status=2;indicator();notify("Микрофон включён");
  }catch(e){if(token===session){stop();status=-1;worklet=null;console.warn('Voice:',e.name)}
   if(mode===1)notify(e.name==='NotAllowedError'?'Разреши микрофон в настройках сайта':e.name==='NotFoundError'?'Микрофон не найден':'Не удалось включить микрофон · '+e.name)
  }
 }
 function press(){
  if(mode!==1)return false;
  if(!available()){
   notify(!window.isSecureContext?'По HTTP можно только слушать. Для микрофона открой игру по HTTPS.':'Браузер не поддерживает микрофон или обработку звука');
   return false;
  }
  // Start in the trusted pointer event, before Unity polls V on the next frame.
  if(status>0){stop();notify('Микрофон выключен');return false}
  status=0;begin();return true;
 }
 function mic(action,heap,ptr){
  if(action===0)stop();
  if(action===1)begin();
  if(action===2&&queue.length){heap.set(new Uint8Array(queue.shift().buffer),ptr);return 3}
  return status;
 }
 function receive(id,pcm){
  let p=players.get(id);
  if(!pcm){if(p)for(const src of p.live)src.stop();players.delete(id);return}
  if(!ctx||mode===0||mode===2)return;
  if(ctx.state!=='running'){showSignal('Нажми «Звук»');return}
  if(!p){p={next:0,live:new Set()};players.set(id,p)}
  const now=ctx.currentTime;
  if(p.next>now+.22)return;
  const buffer=ctx.createBuffer(1,320,16000),f=buffer.getChannelData(0);
  let peak=0;
  for(let i=0;i<320;i++){f[i]=pcm[i]/32768;peak=Math.max(peak,Math.abs(f[i]))}
  if(peak>.002)signalUntil=Date.now()+400;
  showSignal(!volume.gain.value?'Громкость 0':Date.now()<signalUntil?'▮▮▮ · Выкл.':'Тишина · Выкл.');
  const src=ctx.createBufferSource();src.buffer=buffer;src.connect(volume);
  if(p.next<=now)p.next=now+.06;
  p.live.add(src);src.onended=()=>p.live.delete(src);src.start(p.next);p.next+=.02;
 }
 function state(next,gain){
  if(volume)volume.gain.value=gain;
  if(next!==mode){
   clearTimeout(incomingTimer);signalUntil=0;
   mode=next;if(mode!==1)stop();
   const row=document.querySelector('#pad .voice');
   if(row){
    row.hidden=!mode||mode===3;
    row.children[0].textContent=mode===2?'Вкл. голос':'Выкл. голос';
    row.children[1].hidden=mode!==1;
    indicator();
   }
  }
  return available()?1:0;
 }
 // Physical V also needs a direct browser gesture, even on a Russian layout.
 window.addEventListener('keydown',e=>{
  if(!e.isTrusted||e.code!=='KeyV'||e.repeat||e.ctrlKey||e.altKey||e.metaKey||document.querySelector('#cover')?.hidden!==true)return;
  if(mode===0){notify('Голос доступен после подключения второго игрока');return}
  if(mode===2){notify('Голос выключен. Нажми M');return}
  if(mode===1){ctx?.resume?.().catch(()=>{});press()}
 },true);

 window.addEventListener('blur',stop);window.addEventListener('pagehide',stop);
 document.addEventListener('visibilitychange',()=>{if(document.hidden)stop()});
 // Optional, local-only device check. No connection to the outgoing queue.
 function setupCheck(){
  const check=document.querySelector('#checkMic'),message=document.querySelector('#micInfo');
  if(!check)return;
  if(!window.isSecureContext||!navigator.mediaDevices?.getUserMedia){
   check.hidden=true;
   message.textContent=window.isSecureContext?'В этом браузере нет доступа к микрофону.':'По HTTP доступен только приём голоса. Для передачи нужен HTTPS или localhost на этом ПК.';
   return;
  }
  let active;
  async function listInputs(){
   if(!picker||!navigator.mediaDevices.enumerateDevices)return;
   try{
    const inputs=(await navigator.mediaDevices.enumerateDevices()).filter(d=>d.kind==='audioinput'&&d.deviceId&&d.label&&!['default','communications'].includes(d.deviceId));
    if(!inputs.length)return;
    const previous=picker.value;
    picker.replaceChildren(new Option('Микрофон по умолчанию',''),...inputs.map(d=>new Option(d.label,d.deviceId)));
    if(previous&&inputs.some(d=>d.deviceId===previous))picker.value=previous;
    picker.hidden=false;
   }catch{}
  }
  listInputs();
  if(picker)picker.onchange=()=>{finish('');message.textContent='Нажми «Проверить микрофон» для нового входа'};

  function finish(text){
   const run=active;if(!run)return;
   active=null;clearInterval(run.interval);clearTimeout(run.timeout);
   run.input?.getTracks().forEach(track=>track.stop());
   run.context?.close().catch(()=>{});
   message.textContent=text;check.textContent='Проверить микрофон';
  }
  check.onclick=async()=>{
   if(active){finish('Проверка остановлена');return}
   const run=active={};
   check.textContent='Остановить проверку';
   message.textContent='Ожидаю разрешения браузера…';
   try{
    const context=run.context=new AudioContext();
    const input=await requestInput();
    if(run!==active){input.getTracks().forEach(t=>t.stop());return}
    run.input=input;listInputs();
    const device=input.getAudioTracks()[0].label||'Микрофон';
    const meter=context.createAnalyser(),samples=new Float32Array(meter.fftSize);
    run.source=context.createMediaStreamSource(input);
    run.source.connect(meter);
    let max=0;
    run.timeout=setTimeout(()=>finish(device+' · '+(context.state!=='running'?'аудио приостановлено':max>.003?'сигнал есть':'тишина. Проверь Mute микрофона в Windows или выбери другой вход')),5000);
    await context.resume();
    if(run!==active)return;
    run.interval=setInterval(()=>{
     meter.getFloatTimeDomainData(samples);
     let level=0;for(const x of samples)level=Math.max(level,Math.abs(x));
     max=Math.max(max,level);
     message.textContent=device+' · Скажи что-нибудь · '+(level?Math.round(20*Math.log10(level))+' dBFS':'тишина');
    },120);
   }catch(e){
    if(active===run)finish(({NotAllowedError:'Доступ запрещён. Проверь разрешения микрофона для сайта и браузера в Windows.',NotFoundError:'Нет устройства ввода.',NotReadableError:'Не удалось открыть устройство. Проверь, не занято ли оно.'})[e.name]||'Ошибка микрофона · '+e.name);
   }
  };
  document.querySelector('#start').addEventListener('click',()=>finish(''));
  window.addEventListener('pagehide',()=>finish(''));
  document.addEventListener('visibilitychange',()=>{if(document.hidden)finish('Проверка остановлена')});
 }
 setupCheck();
 return {init,state,mic,receive,press,stop};
})();
