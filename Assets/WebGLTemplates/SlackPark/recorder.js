class ParkRecorder extends AudioWorkletProcessor {
 constructor(){
  super();
  this.frame=new Int16Array(320);this.cursor=0;
  this.phase=0;this.sum=0;this.count=0;
 }
 process(inputs){
  const channel=inputs[0][0];
  if(!channel)return true;
  for(const sample of channel){
   this.sum+=sample;this.count++;this.phase+=16000;
   if(this.phase<sampleRate)continue;
   this.phase-=sampleRate;
   this.frame[this.cursor++]=Math.round(Math.max(-1,Math.min(1,this.sum/this.count))*32767);
   this.sum=this.count=0;
   if(this.cursor===320){this.port.postMessage(this.frame);this.cursor=0}
  }
  return true;
 }
}
registerProcessor('park-recorder',ParkRecorder);
