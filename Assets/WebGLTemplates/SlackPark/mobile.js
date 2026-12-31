window.ParkTouch=(()=>{
 const enabled=navigator.maxTouchPoints>0||matchMedia('(pointer:coarse)').matches||new URLSearchParams(location.search).has('touch');
 const surface=document.querySelector('canvas');
 // Emscripten ignores the promise returned by pointer lock. A rejection
 // otherwise reaches Unity's fatal unhandled-rejection handler.
 if(surface.requestPointerLock){
  const lock=surface.requestPointerLock.bind(surface);
  surface.requestPointerLock=(...args)=>{
   if(enabled)return;
   try{return lock(...args)?.catch(()=>{})}catch{}
  };
 }
 let ctx,output,meter,muted=false,toastTimer,pad,playing=false;
 const pointers=new Map(),refs=new Map();
 const label=(message)=>{if(!pad)return;const box=pad.querySelector('output');box.textContent=message;clearTimeout(toastTimer);toastTimer=setTimeout(()=>box.textContent='',2200)};
 function prepare(){
  if(enabled&&navigator.audioSession){try{navigator.audioSession.type='playback'}catch{}}
  wake();
 }
 function audio(context){
  ctx=context;
  // Silence only this test tab, including incoming voice, without saving preferences.
  if(new URLSearchParams(location.search).get('silent')==='1'){
   output=ctx.createGain();output.gain.value=0;output.connect(ctx.destination);
   meter=ctx.createAnalyser();meter.connect(output);ParkVoice.init(ctx,meter);
   return meter;
  }
  if(!enabled){ParkVoice.init(ctx,ctx.destination);return ctx.destination}
  output=ctx.createGain();output.connect(ctx.destination);output.gain.value=muted?0:1;
  meter=ctx.createAnalyser();meter.fftSize=1024;meter.connect(output);
  ParkVoice.init(ctx,meter);return meter;
 }
 function wake(test=false){
  if(!ctx||muted)return;
  if(ctx.state!=='running')ctx.resume().catch(()=>label('Коснись «Звук» ещё раз'));
  if(test){
   const osc=ctx.createOscillator(),env=ctx.createGain(),t=ctx.currentTime;
   osc.frequency.value=660;env.gain.setValueAtTime(.045,t);env.gain.exponentialRampToValueAtTime(.0001,t+.15);
   osc.connect(env);env.connect(output);osc.start(t);osc.stop(t+.16);
  }
 }
 function sound(btn){
  if(!ctx||!output){label('Аудио ещё не готово');return}
  if(btn.dataset.tested&&ctx.state==='running')muted=!muted;
  else muted=false;
  btn.dataset.tested='1';output.gain.value=muted?0:1;
  btn.textContent=muted?'Вкл. звук':'Звук';
  wake(true);label(muted?'Звук выключен':'Проверка звука…');
  if(!muted)setTimeout(()=>{
   if(muted)return;
   const samples=new Float32Array(meter.fftSize);
   meter.getFloatTimeDomainData(samples);
   label(ctx.state!=='running'?'Нажми «Звук» ещё раз':samples.some(x=>Math.abs(x)>.00001)?'Звук игры активен':'В игре сейчас тишина');
  },400);
 }
 function key(k,down){
  const special={Space:[' ',32],ShiftLeft:['Shift',16],ControlLeft:['Control',17],AltLeft:['Alt',18],Tab:['Tab',9]};
  const [value,number]=special[k]||[k.toLowerCase(),k.charCodeAt(0)];
  const event=new KeyboardEvent(down?'keydown':'keyup',{key:value,code:special[k]?k:'Key'+k,bubbles:true,cancelable:true,location:k.endsWith('Left')?1:0,shiftKey:refs.has('ShiftLeft'),ctrlKey:refs.has('ControlLeft'),altKey:refs.has('AltLeft')});
  Object.defineProperties(event,{keyCode:{value:number},which:{value:number},slackPad:{value:true}});
  surface.dispatchEvent(event);
 }
 function press(e,b){
  if(pointers.has(e.pointerId))return;
  e.preventDefault();e.stopPropagation();wake();
  b.setPointerCapture?.(e.pointerId);
  let keys=b.dataset.keys?.split(' ')||[];
  const action=b.dataset.action;
  if(action==='fold'){reset();pad.classList.toggle('fold');b.textContent=pad.classList.contains('fold')?'Пульт':'Скрыть';return}
  if(action==='sound'){sound(b);return}
  if(action==='in'||action==='out'){
   const w=new WheelEvent('wheel',{deltaY:action==='in'?-100:100,bubbles:true,cancelable:true});
   Object.defineProperty(w,'slackPad',{value:true});surface.dispatchEvent(w);return
  }
  if(keys[0]==='Tab')reset();
  surface.focus({preventScroll:true});
  if(keys[0]==='V'){ParkVoice.press();return}
  pointers.set(e.pointerId,{keys,b});b.classList.add('active');
  for(const k of keys){
   const n=refs.get(k)||0;refs.set(k,n+1);if(!n)key(k,true);
  }
 }
 function release(id){
  const item=pointers.get(id);if(!item)return;
  pointers.delete(id);
  if(![...pointers.values()].some(p=>p.b===item.b))item.b.classList.remove('active');
  for(const k of item.keys){
   const n=refs.get(k)-1;
   if(n>0)refs.set(k,n);else{refs.delete(k);key(k,false)}
  }
 }
 let swipe=null,dy=0,changed=false;
 function pitch(){
  const value=changed||swipe?dy:100;
  dy=0;changed=false;return value;
 }
 function reset(){swipe=null;dy=0;changed=false;for(const id of [...pointers.keys()])release(id)}
 function build(){
  document.body.classList.add('mobile');
  document.querySelector('main section p').innerHTML='<strong>Слева</strong> · ходьба, шаги и трюки<br><strong>Справа</strong> · позы, прыжок и стропа<br><strong>Свайп по парку</strong> · камера, баланс и группировка';
  document.querySelector('main section p+p').innerHTML='<strong>WS</strong> · удерживай для Korean<br><strong>AW / WD</strong> · батбаунс влево / вправо';
  document.querySelector('main small').textContent='Поверни телефон горизонтально. Можно удерживать несколько кнопок и вести пальцем по экрану.';
  pad=document.createElement('aside');pad.id='pad';pad.hidden=true;pad.innerHTML='<nav></nav><div class="voice" hidden></div><div class="padgroup left"></div><div class="padgroup right"></div><output role="status"></output>';
  document.body.append(pad);
  function group(selector,rows){
   for(const [keys,text,hint,style] of rows){
    const b=document.createElement('button');b.type='button';b.className=style||'';b.textContent=text;
    if(hint){const note=document.createElement('small');note.textContent=hint;b.append(note)}
    if(keys.startsWith(':'))b.dataset.action=keys.slice(1);else b.dataset.keys=keys;
    b.addEventListener('pointerdown',e=>press(e,b));
    for(const type of ['pointerup','pointercancel','lostpointercapture'])b.addEventListener(type,e=>release(e.pointerId));
    pad.querySelector(selector).append(b);
   }
  }
  group('.voice',[['M','Выкл. голос'],['V','Говорить']]);
  group('nav', [[':out','−'],[':in','+'],['H','HUD'],['R','Заново'],['G','Кубок'],[':sound','Звук'],[':fold','Скрыть'],['Tab','Меню']]);
  group('.left',[['A W','AW','Лево','combo'],['W S','WS','Korean','combo'],['W D','WD','Право','combo'],['ShiftLeft','⇧','Бег'],['W','W','Вперёд'],['AltLeft','Alt','Обзор'],['A','A','Лево'],['S','S','Назад'],['D','D','Право']]);
  group('.right',[['Q','Q','Колено'],['E','E','Сит'],['F','F','Стропа','warm'],['ControlLeft','Ctrl','Вниз'],['Space','Пробел','Вверх','warm wide']]);
  for(const type of ['touchstart','touchmove','touchend','touchcancel']){
   window.addEventListener(type,e=>{
    if(pad.contains(e.target)){e.stopImmediatePropagation();if(e.cancelable)e.preventDefault()}
    if(playing&&type==='touchend')wake();
   },{capture:true,passive:false});
  }
  // Scale by the visible canvas height, independent of display density.
  surface.addEventListener('pointerdown',e=>{
   if(playing&&e.pointerType==='touch'&&!swipe)
    swipe={id:e.pointerId,y:e.clientY,h:Math.max(1,surface.getBoundingClientRect().height)};
  });
  window.addEventListener('pointermove',e=>{
   if(swipe&&swipe.id===e.pointerId){
    dy+=(swipe.y-e.clientY)/swipe.h;swipe.y=e.clientY;changed=true;
   }
  });
  for(const type of ['pointerup','pointercancel'])window.addEventListener(type,e=>{
   if(swipe&&swipe.id===e.pointerId){swipe=null;changed=true}
  });
  window.addEventListener('blur',reset);
  window.addEventListener('pagehide',reset);
  window.addEventListener('orientationchange',reset);
  document.addEventListener('visibilitychange',()=>{if(document.hidden)reset();else if(playing)wake()});
  pad.addEventListener('contextmenu',e=>e.preventDefault());
 }
 if(enabled){
  build();
  // Unity injects its own text field for the on-screen keyboard. Prevent iOS
  // focus zoom without disabling accessibility pinch zoom for the entire page.
  document.addEventListener('focusin',e=>{
   if(playing&&e.target.matches('input,textarea'))e.target.style.setProperty('font-size','18px','important');
  },true);
  document.addEventListener('focusout',e=>{
   if(playing&&e.target.matches('input,textarea'))requestAnimationFrame(()=>window.scrollTo(0,0));
  },true);
 }
 return {pitch,audio,prepare,label,world:list=>enabled?Array.from(list).filter(t=>!pad.contains(t.target)):list,
  enter(){if(!enabled)return false;playing=true;pad.hidden=false;prepare();return true}};
})();
