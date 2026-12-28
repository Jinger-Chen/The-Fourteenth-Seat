using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

[DisallowMultipleComponent]
public sealed class SkyLift:MonoBehaviour {
 public const string SceneName="观景电梯";
 [Header("行程 · 单程秒数")]
 [Range(10,90)]public float seconds=27;
 [Range(0,1)] public float previewHeight=.51f;
 [Header("独立打开场景时的固定城景")]
 public CityLook previewLook=CityLook.蓝夜星灯;
 public enum CityLook { 流金晴光, 墨绿中轴, 蓝夜星灯 }
 public static CityLook NextLook {get; private set;}=CityLook.蓝夜星灯;
 public CityLook ThisRide {get; private set;}
 public Font signFont;
 float nextFeedback;
 public static void Choose(int n) { if(n>=1&&n<=3) NextLook=(CityLook)(n-1); }
 internal static int CycleIndex=>((int)NextLook+1)%3;
 public static Vector4 Lighting(CityLook look){
  // One lighting state per ride. The sun, clouds and skyline use a fixed world reference.
  return new Vector4(look==CityLook.墨绿中轴?1:0,look==CityLook.蓝夜星灯?1:0,12f,124f);
 }
 public Camera view;
 public Transform[] traffic;
 public MeshRenderer[] indicators,upper,lintelSigns;
 public Material darkSign,paleSign;
 public Transform needle;
 public Material lit,dim;
 public Transform gate,left,right;
 public Transform[] switches;
 public GameObject[] roots;
 static bool retaking,requested,first;
 static string destination;
 static Vector3 landing;
 static Quaternion finalLook;
 bool up,paused,ignore,qa,leaving,preparing,seated;
 public Transform[] seats;
 public const float ChairScale=.784f,SeatRadius=1.738f;
 public static float SeatAngle(int k)=>k==0?-100f:-134f;
 public static Vector2 Polar(float a)=>new Vector2(Sin(a*Deg2Rad),Cos(a*Deg2Rad));
 int seatNumber;
 [Header("自由视角")]
 [Range(.35f,4f)] public float mouseSensitivity=2.3f;
 bool guided=true,alignSeat,waitingForFocus=true;
 float lastTurn=-10f,hintEnd;
 bool Interactive=>!qa&&!LiftScreenTest.Film&&!routeTest;
 bool routeTest;
 bool Locked=>Cursor.lockState==CursorLockMode.Locked;
 public bool Seated=>seated;
 // The city pivot stays at its authored elevation. Only the passenger moves.
 float RiderHeight=>GalleryReader.Campaign?GalleryEntry.StoryEyeHeight:.94f;
 float seatBlend;
 Vector2 standOrigin;
 float seatYaw,seatPitch;
 public bool Sit(int k){
  if(!Ready || seatBlend>0 || seated)return false;
  guided=false;alignSeat=true;seatNumber=k;seated=true;standOrigin=place;seatYaw=yaw;seatPitch=pitch;
  return true;
 }
 public void Stand(){seated=false;}
 void Seat(float dt){
  if(!seated&&seatBlend<=0)return;
  seatBlend=MoveTowards(seatBlend,seated?1:0,dt*1.43f);
  float k=SmoothStep(0,1,seatBlend);
  place=Vector2.Lerp(standOrigin,Polar(SeatAngle(seatNumber))*(SeatRadius-.035f),k);
  if(seated&&alignSeat){yaw=LerpAngle(seatYaw,seatNumber==0?24:17,k);pitch=Lerp(seatPitch,-3,k);}
 }
 float elapsed,turn,yaw,pitch,exiting,fromYaw,fromPitch,startFov;
 float shot,pressTimer;
 int pushed=-1,focus=-1;
 Vector3 originPose,preBoard;
 Quaternion preLook;
 Vector2 place;
 float walk;
 LibraryWalker walker;
 Camera arrived;
 Vector3 start;
 float endFov;
 public float Progress=>shot;
 public bool Departed=>leaving;
 public bool Paused=>paused;
 public bool Ascending=>up;
 public bool Preparing=>preparing;
 public float TurnTime=>turn;
 public float Age=>elapsed;
 public bool Ready=>!preparing&&elapsed>=2.2f&&!leaving&&turn<=0;
 public Vector2 Position=>place;
 public int Focus=>focus;
 public const int Mask=(1<<23)|(1<<24)|(1<<25);
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
 static void ResetTrip(){retaking=false;requested=false;first=true;destination=null;NextLook=CityLook.蓝夜星灯;}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Doorstep(){
  if(!first)return; first=false;
  if(SceneManager.GetActiveScene().name!="议事厅" || Has("-opening-qa"))return;
  var passenger=FindAnyObjectByType<LibraryWalker>();
  if(passenger){
   passenger.TryPlace(new Vector3(0,1.62f,-8.55f),Quaternion.Euler(-18.5f,180,0));
   if(Application.isFocused&&!LiftScreenTest.Film&&!Has("-lift-film")&&!Has("-view-qa")&&!Has("-furniture-qa")&&!Has("-books-qa")&&!GalleryReader.Tour) passenger.CapturePointer();
  }
 }
 static bool Has(string flag)=>Array.IndexOf(Environment.GetCommandLineArgs(),flag)>=0;
 internal static void Prepare(string target,Vector3 point,Quaternion look,bool captured){
  requested=true;retaking=captured;destination=target;landing=point;finalLook=look;
  SceneManager.LoadScene(SceneName,LoadSceneMode.Additive);
 }
 static float Blend(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 static float Segment(float a,float b,float t,float ta,float tb,float m,float n){
  float q=InverseLerp(ta,tb,t);
  return Lerp(a,b,q*q*(3-2*q))+(tb-ta)*q*(1-q)*((1-q)*m-q*n);
 }
 public static float Altitude(float t){
  if(t<.33f)return Segment(257,148,t,0,.33f,0,-275f);
  if(t<.64f)return Segment(148,82,t,.33f,.64f,-275,-201);
  if(t<.83f)return Segment(82,36,t,.64f,.83f,-201,-172);
  return Segment(36,13,t,.83f,1,-172,0);
 }
 void Awake(){
  if(seats!=null)foreach(var seat in seats)if(seat)HoofPedals.LiftSeat(seat);
  ThisRide=requested?NextLook:previewLook;
  Choose((int)ThisRide+1);
  Debug.Log("FIXED boarding "+ThisRide);
  if(!requested){
    destination="照片拱廊";landing=new Vector3(0,1.62f,37.45f);
    finalLook=Quaternion.Euler(0,180,0);retaking=false;
  }
  preparing=requested;requested=false;up=destination=="议事厅";
  qa=Has("-opening-qa");routeTest=Has("-furniture-qa");
  LibraryDoor.IsTransitioning=true;
  view.GetComponent<GalleryBloom>().SetLook(1.04f,.15f,1.31f);

  place=new Vector2(0,-1.785f);pitch=-4;
  Pose(up?1:0,0);
  Open(1);
  if(preparing){view.enabled=false;view.GetComponent<AudioListener>().enabled=false;view.tag="Untagged";}
  preBoard=view.transform.localPosition; preLook=view.transform.localRotation;
  Physics.SyncTransforms();
  Debug.Log("LIFT boarding to "+destination);
 }
 void Lock(){
  Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;ignore=true;
  hintEnd=Time.unscaledTime+4.6f;
 }
 void Release(){CancelHold();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
 void OnApplicationFocus(bool focus){
  if(!focus&&!preparing&&!leaving&&Application.isPlaying)Release();
 }
 void OnDestroy(){
  if(!leaving && Cursor.lockState==CursorLockMode.Locked)Release();
  SceneManager.sceneLoaded-=Dock;
 }
 [ContextMenu("预览所选行程位置")]
 void See(){if(!Application.isPlaying)PlaceForEditor(previewHeight);}
 public void PlaceForEditor(float t){
  if(Application.isPlaying)return;ThisRide=previewLook;previewHeight=t;place=new Vector2(.13f,-1.565f);yaw=-6;pitch=-19;Pose(t,1);
  #if UNITY_EDITOR
  if(!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
  #endif
 }
 void City(float t){
  float h=Altitude(t);
  transform.position=new Vector3(0,h-.94f,0);
  Shader.SetGlobalVector("_Vista",Lighting(ThisRide));
  int k=(int)ThisRide;
  for(int j=0;j<3;j++) {
   upper[j].sharedMaterial=j==k?lit:dim;
   if(lintelSigns!=null && j<lintelSigns.Length && lintelSigns[j])lintelSigns[j].sharedMaterial=j==k?darkSign:paleSign;
   indicators[j].sharedMaterial=j==(int)(Application.isPlaying?NextLook:ThisRide)?lit:dim;
  }
  indicators[3].sharedMaterial=paused?lit:dim;
  needle.localRotation=Quaternion.Euler(0,0,72-144*t);
  Shader.SetGlobalVector("_CabinPivot",new Vector4(0,h-.94f,0,0));
 }
 public void AnchorCity(){
  // Keep the same physical objects in place while the passenger changes elevation.
  for(int j=0;j<traffic.Length;j++){
   var car=traffic[j];var p=car.localPosition;
   float q=Repeat(j*22.27f+12*(12.47f+1.25f*(j%4)),102f);
   p.z=j%2==1?q-9:93-q;car.localPosition=p;
  }
 }
 public void Portal(Vector3 at,Quaternion look,float fov){
  view.transform.localPosition=new Vector3(at.x,at.y,at.z-2.05f);
  view.transform.localRotation=look;
  view.fieldOfView=fov;
 }
 public void Enter(){
  view.GetComponent<AudioListener>().enabled=true;
  view.tag="MainCamera";view.depth=0;
  view.ResetAspect();view.ResetProjectionMatrix();
  preBoard=view.transform.localPosition;preLook=view.transform.localRotation;
  preparing=false;

 }
 void Open(float gap){
  left.localPosition=new Vector3(-.951f*gap,0,-.099f);right.localPosition=new Vector3(.951f*gap,0,-.099f);
 }
 void Pose(float t,float progress){
  shot=t;City(t);
  view.transform.localPosition=new Vector3(place.x,RiderHeight+.009f*Sin(walk)-.062f*seatBlend,place.y);
  view.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
  float room=Blend(-.51f,-1.57f,place.y)*(1-Blend(14f,72f,Abs(DeltaAngle(yaw,0))));
  view.fieldOfView=65.5f+room*16.5f;
 }
 float Dt=>LiftScreenTest.Film?1f/24:qa?.25f:Min(.064f,Time.unscaledDeltaTime);
 internal void SeekForTest(int n){
  if(!LiftScreenTest.Film)return;
  float t=n==1?.155f:n==2?.524f:.874f;
  elapsed=3.3f+(up?1-t:t)*seconds;
  Pose(t,1);
 }
 public void Pause(){paused=!paused;}
 public void Skip(){CancelHold();elapsed=seconds+4.32f;paused=false;lastTurn=-10f;}
 // Check the cylindrical rail, the flat landing, and oriented chair/console footprints.
 static bool Clear(Vector2 p){
  if(p.sqrMagnitude>1.82f*1.82f||p.y< -1.59f)return false;
  for(int i=0;i<2;i++){
   var normal=Polar(SeatAngle(i));
   float x=Abs(Vector2.Dot(p,new Vector2(normal.y,-normal.x)));
   float z=Vector2.Dot(p,normal);
   if(z>1.105f&&x<.595f||z>.786f&&x<.469f&&z<1.375f)return false;
  }
  var panel=Polar(117);
  if(Vector2.Dot(p,panel)>1.54f&&Abs(Vector2.Dot(p,new Vector2(panel.y,-panel.x)))<.846f)return false;
  return true;
 }
 public void Step(Vector2 delta){
  int n=Max(1,CeilToInt(delta.magnitude/.029f));
  delta/=n;
  var start=place;
  for(int j=0;j<n;j++){
   var x=place+Vector2.right*delta.x;
   if(Clear(x))place=x;
   var z=place+Vector2.up*delta.y;
   if(Clear(z))place=z;
  }
  walk+=(place-start).magnitude*6.25f;
 }
 public int Query(Ray ray){
  Physics.SyncTransforms();
  if(Physics.Raycast(ray,out var hit,2.43f,1<<24,QueryTriggerInteraction.Ignore)){
   for(int k=0;k<seats.Length;k++)if(hit.collider.transform.IsChildOf(seats[k]))return 4+k;
   for(int j=0;j<4;j++)if(hit.collider.transform.IsChildOf(switches[j]))return j;
  }
  return -1;
 }
 public bool Operate(int n){
  CancelHold();
  if(!Ready)return false;
  if(n==4||n==5){if(seated)Stand();else return Sit(n-4);return true;}
  if(n<0||n>=4)return false;
  pushed=n;pressTimer=.28f;
  if(n==3)Pause();else {Choose(n+1);nextFeedback=Time.unscaledTime+2.2f;}
  return true;
 }
 public Ray Aim=>view.ViewportPointToRay(new Vector3(.5f,.5f));
 // Look is active as soon as the cabin owns the camera, including while the doors close.
 // Stop the guided path at the rendered angle, even during the boarding or seating blend.
 internal void Look(Vector2 mouse,Vector2 arrows,float dt,bool reset=false){
  var delta=mouse*mouseSensitivity+new Vector2(arrows.x*84f,arrows.y*67f)*dt;
  if(!reset&&delta.sqrMagnitude<.000001f)return;
  if(guided||alignSeat){
   var rotation=view.transform.localEulerAngles;
   yaw=DeltaAngle(0,rotation.y);pitch=DeltaAngle(0,rotation.x);
  }
  guided=alignSeat=false;
  yaw=reset?0:DeltaAngle(0,yaw+delta.x);
  pitch=reset?-5:Clamp(pitch-delta.y,-85,83);
  lastTurn=Time.unscaledTime;
 }
 // Only a fresh press on empty space may start a skip. Passing a control
 // during a hold consumes the press, even after the pointer moves away.
 const float HoldSeconds=.8f;
 float pressStart;
 internal bool Holding {get;private set;}
 internal float HoldFraction {get;private set;}
 void CancelHold(){Holding=false;HoldFraction=0;}
 internal void UseKey(bool down,bool held,int target,float now){
  if(!Ready){CancelHold();return;}
  if(down){
   CancelHold();
   if(seated){Stand();return;}
   if(target>=0){Operate(target);return;}
   if(seatBlend>0)return;
   Holding=true;pressStart=now;
  }
  if(!Holding)return;
  if(!held||target>=0||seated||seatBlend>0){CancelHold();return;}
  HoldFraction=Clamp01((now-pressStart)/HoldSeconds);
  if(now>=pressStart+HoldSeconds)Skip();
 }
 void Keys(float dt){
  if(!Application.isFocused||!Interactive){CancelHold();return;}
  if(waitingForFocus){waitingForFocus=false;Lock();}
  if(Input.GetKeyDown(KeyCode.Escape)){Release();return;}
  bool click=Input.GetMouseButtonDown(0);
  if(!Locked&&(Input.GetMouseButtonDown(1)||(!Ready&&click))){Lock();click=false;}
  Vector2 mouse=Vector2.zero;
  if(Locked){
   if(!ignore)mouse=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"));
   ignore=false;
  }
  Look(mouse,Vector2.zero,dt,Input.GetKeyDown(KeyCode.R));
  if(!Ready){CancelHold();return;}
  if(Input.GetKeyDown(KeyCode.Space))Operate(3);
  if(Input.GetKeyDown(KeyCode.Q))Operate(CycleIndex);
  for(int j=0;j<3;j++)if(Input.GetKeyDown(KeyCode.Alpha1+j))Operate(j);
  Vector2 stick=LibraryWalker.MovementInput;
  var direction=Quaternion.Euler(0,yaw,0)*new Vector3(stick.x,0,stick.y).normalized;
  if(stick.sqrMagnitude>0){
   guided=false;
   if(seated)Stand();
   else if(seatBlend<=0)Step(new Vector2(direction.x,direction.z)*1.41f*dt);
  }
  // Raycast from the orientation just chosen, including quick turns before clicking.
  view.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
  focus=Query(Locked?Aim:view.ScreenPointToRay(Input.mousePosition));
  if(click){
   if(!Operate(focus)&&!Locked)Lock();
  }else UseKey(Input.GetKeyDown(KeyCode.E),Input.GetKey(KeyCode.E),focus,Time.unscaledTime);
 }
 // The recording uses the same collision envelope and control buttons as the player.
 public void WalkTo(Vector2 point,float pan,float tilt){
  Step(point-place);yaw=pan;pitch=tilt;
  view.transform.localPosition=new Vector3(place.x,RiderHeight+.009f*Sin(walk)-.062f*seatBlend,place.y);
  view.transform.localRotation=Quaternion.Euler(tilt,pan,0);
 }
 public void ResetSeat(){place=new Vector2(0,-1.456f);yaw=0;pitch=-19;walk=0;}
 void Update(){
  float dt=Dt;
  if(preparing)return;
  if(leaving){if(arrived)Exit(dt);return;}
  if(pressTimer>0)pressTimer=Max(0,pressTimer-dt);
  for(int j=0;j<4;j++){
   var t=switches[j];var p=t.localPosition;
   p.z=-.174f+(pushed==j?Sin(PI*pressTimer/.28f)*.021f:0)-(j==focus?.008f:0);
   t.localPosition=p;
  }
  if(turn<=0){
   Keys(dt);
   if(Ready)Seat(dt);
   if(!paused){elapsed+=dt;}
   float q=Clamp01((elapsed-3.30f)/seconds);
   Open(1-Blend(.79f,2.15f,elapsed));
   if(elapsed<2.2f){
    if(guided)ResetSeat();
    else place=new Vector2(0,-1.456f);
   }
   else if(guided&&!LiftScreenTest.Film&&!qa){place.y=Lerp(-1.456f,.465f,Blend(2.75f,7.94f,elapsed));pitch=Lerp(-19,-6,Blend(2.45f,6.12f,elapsed));}
   Pose(up?1-q:q,1);
   if(elapsed<1.5f){
    var b=Blend(0,1.48f,elapsed);
    view.fieldOfView=Lerp(68,view.fieldOfView,b);
    view.transform.localPosition=Vector3.Lerp(preBoard,view.transform.localPosition,b);
    if(guided)view.transform.localRotation=Quaternion.Slerp(preLook,view.transform.localRotation,b);
   }
   if(elapsed<seconds+4.18f || paused || (Interactive&&Time.unscaledTime-lastTurn<1.5f))return;
   fromYaw=yaw;fromPitch=pitch;startFov=view.fieldOfView;
   originPose=view.transform.localPosition;
  }
  turn+=dt;
  float f=Blend(.10f,3.42f,turn);
  var cam=view.transform;
  float angle=fromYaw+DeltaAngle(fromYaw,180f);
  cam.localRotation=Quaternion.Euler(Lerp(fromPitch,-8.5f,f),Lerp(fromYaw,angle,f),0);
  cam.localPosition=Vector3.Lerp(originPose,new Vector3(0,RiderHeight,-.15f),Blend(0,3.67f,turn));
  view.fieldOfView=Lerp(startFov,72f,f);
  if(turn<3.86f)return;
  retaking=Cursor.lockState==CursorLockMode.Locked;
  leaving=true;
  DontDestroyOnLoad(gameObject);
  SceneManager.sceneLoaded+=Dock;
  SceneManager.LoadScene(destination);
 }
 void Dock(Scene scene,LoadSceneMode mode){
  SceneManager.sceneLoaded-=Dock;
  view.gameObject.SetActive(false);
  walker=FindAnyObjectByType<LibraryWalker>();
  if(!walker || scene.name!=destination){Debug.LogError("LIFT landing is missing");LibraryDoor.IsTransitioning=false;Destroy(gameObject);return;}
  arrived=walker.GetComponent<Camera>();
  arrived.cullingMask|=1<<24|1<<25;
  endFov=arrived.fieldOfView;
  Quaternion face=Quaternion.Euler(0,up?0:180,0);
  start=landing- (face*Vector3.forward)*(up?.46f:1.36f);
  start.y=walker.ViewEyeHeight;
  transform.rotation=Quaternion.Euler(0,up?180:0,0);
  transform.position=start-transform.rotation*new Vector3(0,RiderHeight,-.15f);
  Exit(0);
 }
 void Exit(float dt){
  exiting+=dt;
  Open(Blend(.18f,1.51f,exiting));
  float walkout=Blend(1.16f,3.48f,exiting);
  Vector3 target=landing;target.y=walker.ViewEyeHeight;
  Vector3 facing=Quaternion.Euler(0,up?0:180,0)*Vector3.forward;
  float dist=Vector3.Distance(start,target);
  arrived.transform.SetPositionAndRotation(Vector3.Lerp(start,target,walkout),Quaternion.Slerp(Quaternion.Euler(-8.5f,up?0:180,0),finalLook,walkout));
  transform.position=start-transform.rotation*new Vector3(0,RiderHeight,-.15f)-facing*((2.29f-dist)*walkout);
  Shader.SetGlobalVector("_CabinPivot",new Vector4(0,0,transform.position.z,up?1:0));
  arrived.fieldOfView=Lerp(72,endFov,walkout);
  if(exiting<3.50f)return;
  if(!walker.TryPlace(landing,finalLook))Debug.LogError("LIFT placement failed");
  if(retaking&&Application.isFocused) walker.CapturePointer();
  LibraryDoor.IsTransitioning=false;
  Debug.Log("LIFT arrived "+destination+" "+walker.transform.position+" look "+walker.transform.forward);
  gameObject.SetActive(false);Destroy(gameObject);
 }
 void OnGUI(){
  if(!Ready||Event.current.type!=EventType.Repaint||qa||LiftScreenTest.Film)return;
  LiftHints.Cabin(this,Locked,focus,Time.unscaledTime<hintEnd,nextFeedback>Time.unscaledTime);
 }
}
