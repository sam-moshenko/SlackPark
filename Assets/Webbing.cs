using UnityEngine;
using static UnityEngine.Mathf;

// Transverse string with fixed anchors. Coordinates are metres, seconds and newtons.
// Positive d is downward, positive u is camera-right along the default view.
public partial class Webbing {
 public float x,z,length,height,kN,s,drop,speed,side,vx,body,vy,load;
 public LineRenderer strip;
 public float Y=>height-drop;
 public Vector3 Point=>new Vector3(x+side,Y,z+s);
 public float At(float worldZ)=>Clamp(worldZ-z,.55f,length-.55f);
 public float Distance(Vector3 p)=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(x,z+At(p.z)));
 const float mass=78, g=9.81f, density=.065f;
 public float axialRigidity=47000f;
 const float leg=18000, damping=1170, neutral=.8425f;
 public float tension {get;private set;}
 public bool ringing {get;private set;}
 public bool Unloaded=>airborne||Max(load,filteredForce)<mass*g*.20f;
 public bool airborne {get;private set;}
 public float riderX {get;private set;}
 public float clearance=>Max(0,body-Y-reach);
 float[] d,u,v,w;
 Vector3[] points;
 int n;
 float dx,invMass,reach,ringTime,filteredForce,footV,airV;
 // A moving support point distributes force to its neighbours with the same
 // weights used to sample their velocities (discrete work conservation).
 struct NodePair {
  public int i;
  public float a,b;
  public NodePair(float r,int n){
   i=Clamp((int)r,0,n-1); b=Clamp01(r-i);a=1-b;
  }
  public float Read(float[] p)=>p[i]*a+p[i+1]*b;
  public void Push(float[] p,float amount,int n){
   if(i>0)p[i]+=a*amount;
   if(i+1<n)p[i+1]+=b*amount;
  }
  public float Inv(int n)=> (i>0?a*a:0)+(i+1<n?b*b:0);
 }
 // Combined shape functions at the two feet. Shared nodes contribute cross terms.
 struct Support {
  NodePair rear,front;
  float left,right,inv;
  public Support(float a,float b,float bias,int n){
   rear=new NodePair(a,n);front=new NodePair(b,n);
   left=(1-bias)*.5f;right=1-left;
   float overlap=rear.i==front.i?rear.a*front.a+rear.b*front.b:
    rear.i+1==front.i?rear.b*front.a:front.i+1==rear.i?rear.a*front.b:0;
   inv=left*left*rear.Inv(n)+right*right*front.Inv(n)+2*left*right*overlap;
  }
  public float Read(float[] p)=>left*rear.Read(p)+right*front.Read(p);
  public float Inv(int n)=>inv;
  public void Push(float[] p,float amount,int n){
   rear.Push(p,amount*left,n);front.Push(p,amount*right,n);
  }
 }
 float spread,bias;
 float rearAt,frontAt;
 public void Stance(int foot,float travel,int pose,float dt,bool shuffle=false){
  contactWidth=ContactWidth(pose,shuffle);
  if(shuffle&&foot!=0){
   spread=.23f+.28f*Min(travel,1-travel);
   foot=travel<.5f?foot:-foot;travel=0;
   bias=MoveTowards(bias,foot,dt*16);
   rearAt=s-spread;frontAt=s+spread;return;
  }
  spread=MoveTowards(spread,pose==0?.23f:0,dt*1.5f);
  bias=MoveTowards(bias,pose==0?foot:0,dt*7);
  float support=foot==0?0:foot*(.23f-.46f*travel);
  rearAt=MoveTowards(rearAt,s+(foot<0?support:-spread),dt*2.4f);
  frontAt=MoveTowards(frontAt,s+(foot>0?support:spread),dt*2.4f);
 }
 Support Contact()=>new Support(rearAt/dx,frontAt/dx,bias,n);
 public Vector3 Surface(float t){
  if(d==null)return new Vector3(x,height,z+t);
  var p=new NodePair(Clamp(t,0,length)/dx,n);
  return new Vector3(x+p.Read(u),height-p.Read(d),z+t);
 }
 void Prepare(){
  if(d!=null)return;
  n=Max(24,2*CeilToInt(length/.56f));
  dx=length/n;invMass=1/(density*dx);
  d=new float[n+1];u=new float[n+1];v=new float[n+1];w=new float[n+1];
  points=new Vector3[n+1];
  if(strip)strip.positionCount=n+1;
 }
 float Horizontal(){
  float extra=0;
  for(int i=1;i<=n;i++){
   float a=d[i]-d[i-1],b=u[i]-u[i-1];
   float sq=a*a+b*b;
   extra+=sq/(Sqrt(dx*dx+sq)+dx);
  }
  return kN*1000+axialRigidity*extra/length;
 }
 void Rest(float force){
  Prepare();
  // Iterate the static string solution including self weight and elastic strain.
  tension=kN*1000;
  for(int pass=0;pass<14;pass++){
   for(int i=0;i<=n;i++){
    float t=i*dx;
    d[i]=Min(height-.012f,(density*g*t*(length-t)*.5f+
     StaticLoad(t)+force*.5f*(Min(t,rearAt)*(length-Max(t,rearAt))+Min(t,frontAt)*(length-Max(t,frontAt)))/length)/tension);
    u[i]=v[i]=w[i]=0;
   }
   d[n]=0;tension=(tension+Horizontal())*.5f;
  }
 }
 public void Mount(float where,float halfStance=0){
  softTime=0;s=Clamp(where,.54f,limit);
  strokeV=0;between=missed=false;contactWidth=.115f;
  spread=halfStance;bias=0;rearAt=s-spread;frontAt=s+spread;
  load=filteredForce=mass*g;Rest(load);Ready();
  drop=Contact().Read(d);
  reach=neutral;body=Y+reach-load/leg;
  riderX=x;side=vx=speed=vy=airV=footV=0;ringing=airborne=false;
 }
 public void Release(){if(ringing)return;ringing=true;ringTime=0;load=0;}
 public void Ring(float dt){
  if(!ringing)return;
  Advance(dt,reach,0,false);
  ringTime+=dt;
  if(ringTime>4.5f&&!Occupied){ringing=false;Rest(0);Ready();}
  Draw();
 }
 public float touchPeak {get;private set;}
 bool elasticCatch;
 float retract=2.1f,extensionPower=1550f,softTime;
 public void Step(float dt,float extension,float lean,float retractSpeed=2.1f,float power=1550f,bool rebound=false){
  elasticCatch=rebound;
  extensionPower=power;softTime=Max(0,softTime-dt);
  retract=retractSpeed;
  if(spread==0 && bias==0)rearAt=frontAt=s;
  Advance(dt,extension,lean,true);
 }
 void Advance(float dt,float extension,float lean,bool attached){
  touchPeak=drive=0;
  if(level>0&&!knocked)Decide(dt,lean,attached);
  var p=Contact();
  float inverse=p.Inv(n)*invMass+1/mass;
  int steps=CeilToInt(dt*Sqrt(tension/density)/(.47f*dx));
  float h=dt/steps;
  for(int sub=0;sub<steps;sub++){
   tension=Horizontal();
   // CFL limit follows the actual wave speed, including a heavy landing.

   float spring=h*tension*invMass/dx;
   float viscosity=h*.48f/(dx*dx);
   float drag=1-h*(attached?1.85f:2.65f);
   float prevV=0,prevW=0;
   for(int i=1;i<n;i++){
    float vi=v[i],wi=w[i];
    v[i]=vi*drag+h*g+spring*(d[i-1]+d[i+1]-2*d[i])+viscosity*(prevV+v[i+1]-2*vi);
    w[i]=wi*drag+spring*(u[i-1]+u[i+1]-2*u[i])+viscosity*(prevW+w[i+1]-2*wi);
    prevV=vi;prevW=wi;
   }
   if(attached){
    Press(h,extension,lean,p,inverse);
   }
   for(int j=0;j<people.Count;j++)people[j].PushGuest(h);
   if(level>0&&!knocked)PartnerStep(h,attached);
   for(int i=1;i<n;i++){
    d[i]+=h*v[i];u[i]+=h*w[i];
    if(d[i]>height-.012f){d[i]=height-.012f;v[i]=Min(0,v[i]);}
   }
  }
  drop=p.Read(d);side=p.Read(u);speed=p.Read(v);vx=p.Read(w);
  foreach(var person in people)person.FinishGuest(dt);
  if(!attached)return;
  if(level>0&&!knocked)Challenge(dt,lean);
  Finish(dt);
 }
 void Press(float h,float extension,float lean,Support p,float inverse){
    // Limit positive muscle work under load, including when the line bottoms out.
    float blend=SmoothStep(0,1,Clamp01(softTime/.38f));
    float effort=Min(extensionPower,Lerp(1550,140,blend));
    float rate=extension>reach?Min(Lerp(2.1f,1.25f,blend),effort/Max(1,filteredForce)):retract;
    float previousReach=reach;
    reach=MoveTowards(reach,extension,h*rate);
    vy-=h*g;
    if(between){load=filteredForce=0;body+=h*vy;return;}
    float compression=height-p.Read(d)+reach-body;
    float relative=vy+p.Read(v);
    // Implicit compression damper. An extended leg never pulls on the webbing.
    float bottom=Max(0,Min(.135f,reach*.47f)-(body-height+p.Read(d)));
    // Test the projected contact before applying any normal or lateral impulse.
    if(!replica&&airborne&&vy<0&&compression<0&&compression>-.12f&&returnSpeed>0){
     float delta=Clamp(x+p.Read(u)-riderX,-returnSpeed*h,returnSpeed*h);
     delta=Clamp(delta,-.08f-alignment,.08f-alignment);
     alignment+=delta;riderX+=delta;
    }
    if(!replica&&airborne&&compression>=0&&Outside(riderX-x-p.Read(u),contactWidth))missed=true;
    if(missed){load=filteredForce=0;body+=h*vy;return;}
    float resistance=damping+Max(0,-relative)*230;
    load=compression<0?0:Clamp((leg*compression+bottom*90000-(resistance+h*leg)*relative)/
         (1+(resistance+h*leg)*h*inverse),0,2800+bottom*90000);
    touchPeak=Max(touchPeak,load);
    drive+=Max(0,load-mass*g*.68f)*Max(0,reach-previousReach);
    filteredForce+=(load-filteredForce)*h*60;
    p.Push(v,h*load*invMass,n);
    // Couple the effective lateral inertia of the supporting leg to the tape.
    // The impulse on the leg is equal and opposite to that on the webbing.
    if(load>0){
     const float footMass=7.5f;
     footV+=h*(-lean*load*.52f-42*footV)/footMass;
     float impulse=(footV-p.Read(w))/(p.Inv(n)*invMass+1/footMass);
     p.Push(w,impulse*invMass,n);
     footV-=impulse/footMass;
    }
    vy+=h*load/mass;
    // Absorb energy only during loaded upward travel, never in free flight.
    if(!elasticCatch&&blend>0&&vy>0&&load>0)vy/=1+h*blend*5f*Clamp01(load/(mass*g));
    body+=h*vy;
 }
 public float returnSpeed=4;
 bool replica;
 public bool missed {get;private set;}
 float alignment,contactWidth=.115f;
 // Include the webbing half width. Final approach correction is capped at eight centimetres.
 public static float ContactWidth(int pose,bool sideways)=>pose==2?.235f:pose==1||sideways?.17f:.115f;
 public static bool Outside(float lateral,float span)=>Abs(lateral)>span;
 public static float CenterStep(float x,float center,float speed,float dt)=>MoveTowards(x,center,speed*dt);
 void Finish(float dt){
  if(body<.09f){body=.09f;vy=Max(vy,0);}
  // While loaded, horizontal traction still acts through the planted foot.
  // Once the hips outrun leg reach the foot can no longer carry load.
  if(!airborne&&(clearance>.012f&&filteredForce<70||
     Abs(riderX-x-side)>Min(.83f,reach+.25f)&&strokeV!=0&&vy>0)){

   airborne=true;alignment=0;airV=strokeV+Clamp(footV*.23f,-.65f,.65f);strokeV=0;load=0;
  }
  if(airborne)riderX+=airV*dt;
  if(missed)return;
  if(airborne&&load>20)airborne=false;
  if(!airborne&&strokeV!=0)riderX+=strokeV*dt;
  else if(!airborne)riderX=CenterStep(riderX,x+side,returnSpeed,dt);
 }

 readonly System.Collections.Generic.List<Webbing> people=new();
 public bool Occupied=>people.Count>0;
 float requested,leaning;
 Support feet;
 public Webbing AddGuest(float where){
  // A shallow copy shares wave nodes but owns its contact state and centre of mass.
  var b=(Webbing)MemberwiseClone();
  b.replica=true;b.strip=null;b.level=0;b.ringing=false;
  b.BeginRide(where);people.Add(b);return b;
 }
 public void BeginRide(float where){
  strokeV=0;between=missed=false;contactWidth=.115f;
  softTime=0;ringing=false;s=where;rearAt=s-.23f;frontAt=s+.23f;spread=.23f;bias=0;
  reach=requested=neutral;leaning=0;airborne=false;
  feet=Contact();drop=feet.Read(d);side=feet.Read(u);
  riderX=x+side;body=Y+reach-mass*g/leg;load=filteredForce=mass*g;
  vy=footV=airV=vx=speed=0;
 }
 public void RemoveGuest(Webbing b){people.Remove(b);}
 public void Request(float at,float target,float angle,int foot,float travel,int stance,float dt,bool shuffle=false,bool rebound=false){
  elasticCatch=rebound;
  s=Clamp(at,.54f,length-.54f);requested=Clamp(target,.12f,1.12f);
  softTime=Max(0,softTime-dt);extensionPower=1550f;leaning=Clamp(angle,-.85f,.85f);retract=target<.4f?5:2.1f;
  Stance(foot,travel,stance,dt,shuffle);feet=Contact();drive=0;
 }
 void PushGuest(float h)=>Press(h,requested,leaning,feet,feet.Inv(n)*invMass+1/mass);
 void FinishGuest(float dt){
  drop=feet.Read(d);side=feet.Read(u);speed=feet.Read(v);vx=feet.Read(w);
  Finish(dt);
 }
 public void FreeStep(float dt){Advance(dt,0,0,false);Draw();}
 public float Extension=>reach;
 public float Work=>drive;
 public void Snapshot(System.IO.BinaryWriter writer){
  writer.Write((byte)n);
  for(int i=1;i<n;i++){
   writer.Write((short)Clamp(RoundToInt(d[i]*5000),-32767,32767));
   writer.Write((short)Clamp(RoundToInt(u[i]*5000),-32767,32767));
  }
 }
 public void ApplyWave(short[] wave){
  if(wave.Length!=2*(n-1))return;
  // Correct the long waves. A hard position snap at a foot excites the
  // high-frequency modes of a nearly massless line.
  for(int axis=0;axis<2;axis++){
   var data=axis==0?d:u;
   float error=0,previous=0;
   for(int i=1;i<=n;i++){
    float next=i==n?0:wave[2*i-2+axis]*.0002f-data[i];
    if(i>1)data[i-1]+=Clamp(.018f*(previous+2*error+next),-.007f,.007f);
    previous=error;error=next;
   }
  }
 }
 public void Reconcile(float y,float velocity){
  // Match vertical momentum gradually. Moving a loaded contact instantly
  // would make a network correction act like a second jump.
  float target=velocity+Clamp((y-body)*6,-1.4f,1.4f);
  vy+=Clamp((target-vy)*.25f,-.75f,.75f);
  if(airborne)body=MoveTowards(body,y,.02f);
 }
 public void Draw(){
  if(d==null)Rest(0);
  if(!strip)return;
  for(int i=0;i<=n;i++)points[i]=new Vector3(x+u[i],height-d[i],z+i*dx);
  strip.SetPositions(points);
 }
}
