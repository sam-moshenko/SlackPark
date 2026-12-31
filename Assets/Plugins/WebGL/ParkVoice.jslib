mergeInto(LibraryManager.library,{
 ParkSwipe:function(){return window.ParkTouch.pitch();},
 ParkVoiceState:function(mode,volume){return window.ParkVoice.state(mode,volume);},
 ParkMic:function(action,ptr){return window.ParkVoice.mic(action,HEAPU8,ptr);},
 ParkSpeech:function(id,ptr){window.ParkVoice.receive(id,ptr?HEAP16.subarray(ptr>>1,(ptr>>1)+320):null);}
});
