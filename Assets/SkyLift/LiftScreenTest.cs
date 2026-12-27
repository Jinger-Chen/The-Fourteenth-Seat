using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class LiftScreenTest : MonoBehaviour {
 string folder;
 int frame;
 bool quick;
 int chosen=3;
 bool Validate(SkyLift lift,int index){
  if((int)lift.ThisRide!=index-1||Shader.GetGlobalVector("_Vista")!=SkyLift.Lighting((SkyLift.CityLook)(index-1))||
    lift.traffic.Length!=14 || !lift.traffic[0] || !lift.traffic[13]){Fail("Scene change detected "+index);return false;}
  return true;
 }
 public static bool Film{get;private set;}
 static readonly WaitForEndOfFrame end=new WaitForEndOfFrame();
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Begin(){
  var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,"-lift-film");
  if(i<0)return;
  Film=true;var test=new GameObject("Window test").AddComponent<LiftScreenTest>();
  int opt=Array.IndexOf(a,"-city");
  if(opt>=0)test.chosen=int.Parse(a[opt+1]);
  test.folder=a[i+1];test.quick=Array.IndexOf(a,"-stills")>=0;
  Directory.CreateDirectory(test.folder);DontDestroyOnLoad(test.gameObject);
  Application.runInBackground=true;Time.captureFramerate=24;
  test.StartCoroutine(test.Record());
 }
 void Grab(string name=null){
  if(quick && name==null)return;
  Texture2D tex;
  if(!Application.isBatchMode)tex=ScreenCapture.CaptureScreenshotAsTexture();
  else{
   var cam=Camera.main;
   if(!cam){Fail("No active passenger camera");return;}
   var ride=FindAnyObjectByType<SkyLift>();
   if(ride&&ride.Preparing&&ride.view.targetTexture)ride.view.Render();
   var target=cam.targetTexture;var old=RenderTexture.active;
   float prev=cam.aspect;int w=quick?1440:1600,h=quick?900:1000;
   var temp=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
   cam.aspect=1.6f;cam.targetTexture=temp;cam.Render();RenderTexture.active=temp;
   tex=new Texture2D(w,h,TextureFormat.RGB24,false);
   tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
   cam.targetTexture=target;cam.aspect=prev;RenderTexture.active=old;RenderTexture.ReleaseTemporary(temp);
  }

  if(name!=null)File.WriteAllBytes(Path.Combine(folder,name+".png"),tex.EncodeToPNG());
  if(!quick){File.WriteAllBytes(Path.Combine(folder,frame.ToString("D4")+".jpg"),tex.EncodeToJPG(98));frame++;}
  Destroy(tex);
 }
 void Fail(string why){Debug.LogError(why);Application.Quit(8);}
 // Record the walk using the passenger controller in a standalone player.
 void LateUpdate(){
  var l=FindAnyObjectByType<SkyLift>();
  if(!l||!l.Ready||l.Ascending||l.Paused)return;
  float time=l.Age;
  Vector4[] keys={
   new Vector4(0,-1.456f,0,-19),new Vector4(.01f,-1.41f,-1,-19),
   new Vector4(.48f,-1.18f,-72,8),new Vector4(.48f,-1.15f,-72,8),
   new Vector4(.36f,-1.55f,-14,-43),new Vector4(.24f,-1.55f,-9,-47),
   new Vector4(.035f,-.49f,0,-7),new Vector4(.035f,.14f,-3,-7),
   new Vector4(-.18f,.69f,4,-9),new Vector4(-.48f,-.14f,13,-7),
   new Vector4(-.24f,-.6f,7,-6),new Vector4(.04f,-.38f,0,-6),
   new Vector4(.42f,.1f,-10,-3),new Vector4(.31f,.49f,-7,0),
   new Vector4(.01f,.88f,0,0),new Vector4(0,.96f,0,1)};
  float[] t={0,2.2f,4.34f,4.95f,7.04f,7.95f,10.5f,12.27f,14.83f,16.98f,18.48f,20.65f,23.48f,26.26f,29,31.4f};
  int i=0;while(i<t.Length-2&&time>t[i+1])i++;
  var a=Vector4.Lerp(keys[i],keys[i+1],Mathf.SmoothStep(0,1,Mathf.InverseLerp(t[i],t[i+1],time)));
  l.WalkTo(new Vector2(a.x,a.y),a.z,a.w);
 }
 // A brief real pause at mid-height for the film only. Player controls and ride length are unchanged.
 IEnumerator InteriorTour(SkyLift l){
  var pos=l.Position;
  var pan=l.view.transform.localEulerAngles;
  float tilt=Mathf.DeltaAngle(0,pan.x);
  Vector4[] poses={
   new Vector4(pos.x,pos.y,pan.y,tilt),
   new Vector4(.09f,.37f,71,-4),
   new Vector4(.34f,-.16f,116,-10),
   new Vector4(.48f,-.25f,117,-11),
   new Vector4(.19f,1.48f,177,-26),
   new Vector4(.018f,1.74f,180,-31),
   new Vector4(-.09f,1.38f,201,17),
   new Vector4(.29f,.927f,262,7),
   new Vector4(.44f,-.948f,325,29),
   new Vector4(pos.x,pos.y,pan.y+360,tilt)};
  float[] moment={0,2.22f,3.86f,4.78f,7.56f,8.74f,10.91f,12.75f,15.21f,17.38f};
  l.Pause();int n=0;
  for(int j=1;j<=417;j++){
   yield return null;
   float t=j/24f;
   while(n<moment.Length-2&&t>moment[n+1])n++;
   float u=Mathf.InverseLerp(moment[n],moment[n+1],t);
   Vector4 pose=Vector4.Lerp(poses[n],poses[n+1],Mathf.SmoothStep(0,1,u));
   l.WalkTo(new Vector2(pose.x,pose.y),pose.z,pose.w);
   yield return end;
   if(!Validate(l,chosen))yield break;
   Grab(j==106?"watch":j==197?"roundhall":j==258?"carpet":j==306?"fromGlass":j==363?"rose":null);
  }
  l.Pause();
  yield return null;
 }
 IEnumerator Record(){
  for(int i=0;i<8;i++)yield return null;
  var p=FindAnyObjectByType<LibraryWalker>();
  if(chosen!=3)SkyLift.Choose(chosen);
  if(quick){
   for(int i=0;i<3;i++){
    SkyLift.Choose(SkyLift.CycleIndex+1);
    if((int)SkyLift.NextLook!=(chosen+i)%3){Fail("View cycle");yield break;}
    yield return end;Grab("sign-"+LiftWriting.Names[(int)SkyLift.NextLook]);
   }
   Debug.Log("SIGN CYCLE PASS");
  }
  yield return end; if (quick)Grab("spawn");
  p.GetComponent<GalleryEntryUI>().enabled=false;
  if(!p.TryPlace(new Vector3(0,1.62f,-6.10f),Quaternion.Euler(-14,180,0))){Fail("start");yield break;}
  for(int j=0;j<79;j++){
   float f=Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,76,j));
   p.WalkTowards(new Vector2(0,-6.10f-2.67f*f),1f/24);
   p.FacePoint(new Vector3(0,2.35f-.71f*f,-10.92f));
   yield return end;Grab(j==15?"council":null);
  }
  if(!p.TryUseDoor()){Fail("use gate");yield break;}
  for(int j=0;j<156;j++){
   yield return end;
   if(SceneManager.GetActiveScene().name==SkyLift.SceneName)break;
   Grab(j==31?"pass":j==49?"threshold":null);
  }
  var lift=FindAnyObjectByType<SkyLift>();
  if(!lift||lift.Ascending){Fail("board");yield break;}
  var names=new[]{"enter","wide","bench","ceiling","gold","change","jade","axis","dusk","blue","avenue","street","turn","gate","open","exit"};
  var times=new[]{.73f,2.11f,4.66f,7.67f,10.53f,12.3f,16.97f,20.57f,22.38f,25.83f,28.1f,30.3f,32.86f,34.87f,36.37f,37.5f};
  int k=0;
  for(int j=0;j<1280;j++){
   if(lift&&!lift.Departed&&!Validate(lift,chosen))yield break;
   string label=null;
   if(k<names.Length&&j>=times[k]*24){label=names[k++];Debug.Log("STILL "+label+" frame "+frame);}
   Grab(label);
   if(!quick&&j==356&&Array.IndexOf(Environment.GetCommandLineArgs(),"-interior-tour")>=0)yield return InteriorTour(lift);
   if(!LibraryDoor.IsTransitioning)break;
   yield return end;
   if(SceneManager.GetActiveScene().name=="照片拱廊"){
     var ui=FindAnyObjectByType<GalleryEntryUI>();if(ui)ui.enabled=false;
   }
  }
  p=FindAnyObjectByType<LibraryWalker>();
  if(!p||Mathf.Abs(p.transform.position.z-37.45f)>.011f||p.transform.forward.z>-.999f || k!=names.Length){Fail("arrival");yield break;}
  Debug.Log("FIXED full descent passed "+chosen);
  for(int j=0;j<54;j++){yield return end;Grab(j==31?"land":null);}
  if(quick){
    p.FacePoint(new Vector3(0,1.45f,39.33f));
    int reverse=chosen%3+1;
    SkyLift.Choose(reverse);
    yield return end; Grab("choice");
    if(!p.TryUseDoor()){Fail("return");yield break;}
    for(int j=0;j<135;j++){yield return end;if(j==32)Grab("board-up");if(SceneManager.GetActiveScene().name==SkyLift.SceneName)break;}
    lift=FindAnyObjectByType<SkyLift>();if(!lift||!lift.Ascending){Fail("reverse");yield break;}
    for(int j=0;j<67;j++)yield return end;
    if(!Validate(lift,reverse))yield break;
    Grab("reverse");
    lift.SeekForTest(2);lift.Pause();var pos=lift.transform.position;
    for(int j=0;j<10;j++)yield return end;
    if((pos-lift.transform.position).magnitude>.003f||!lift.Paused){Fail("pause");yield break;}
    Grab("still");lift.Pause();
    lift.SeekForTest(1);yield return end;Grab("upper");
    lift.SeekForTest(3);yield return end;Grab("lower");
    lift.Pause();
    lift.WalkTo(new Vector2(.51f,-.25f),117,-11);
    yield return end;
    Grab("panel");
    for(int j=0;j<4;j++){
     var mark=lift.switches[j].Find("慧骃字形 · "+LiftWriting.Names[j]);
     if(!mark||!mark.GetComponent<MeshRenderer>().enabled ||
        j<3 && (lift.lintelSigns[j].sharedMaterial!=(j==(int)lift.ThisRide?lift.darkSign:lift.paleSign)
           || lift.lintelSigns[j].GetComponent<MeshFilter>().sharedMesh!=mark.GetComponent<MeshFilter>().sharedMesh)){
       Fail("Mismatched cabin and lintel signs");yield break;
     }
    }
    Debug.Log("SIGN PANEL PASS controls, lamp faces and selected view");
    for(int j=0;j<4;j++){
     var from=lift.view.transform.position;
     Vector3 dir=lift.switches[j].position-from;
     var hit=lift.Query(new Ray(from,dir.normalized));
     if(hit!=j||!lift.Operate(hit)){Fail("Control button missed "+j+" hit "+hit);yield break;}
     yield return end;
     if(!Validate(lift,reverse))yield break;
     if(j<3 && (Mathf.Abs(lift.Progress-.874f)>.002f ||(int)SkyLift.NextLook!=j)){Fail("Mid-ride control changed height");yield break;}
     Debug.Log("LIFT key "+j+" at progress "+lift.Progress+" paused "+lift.Paused);
    }
    if(lift.Paused){Fail("Hold button");yield break;}
    lift.Pause();
    for(int k2=0;k2<2;k2++){
     var dir=SkyLift.Polar(SkyLift.SeatAngle(k2));
     lift.WalkTo(Vector2.zero,SkyLift.SeatAngle(k2),11);
     yield return end;
     int seat=lift.Query(lift.Aim);
     if(seat!=4+k2||!lift.Operate(seat)){Fail("Seat missed "+seat);yield break;}
     for(int j=0;j<22;j++)yield return end; Grab(k2==0?"seat":"seat2");
     if(!lift.Seated||Vector2.Distance(lift.Position,dir*1.703f)>.02f){Fail("Sitting");yield break;}
     lift.Stand();
     for(int j=0;j<22;j++)yield return end;
     if(lift.Position.magnitude>.04f){Fail("Standing");yield break;}
     lift.Step(dir*6);if(Vector2.Dot(lift.Position,dir)>.8f){Fail("Seat penetration");yield break;}
    }
    lift.WalkTo(Vector2.zero,0,0);
    lift.Step(SkyLift.Polar(117)*6);if(Vector2.Dot(lift.Position,SkyLift.Polar(117))>1.56f){Fail("Button penetration");yield break;}
    lift.WalkTo(new Vector2(0,0),0,0);
    lift.Step(Vector2.up*5);if(lift.Position.y>1.83f||lift.Position.y<1.78f){Fail("Front glass");yield break;}
    yield return end; Grab("close");
    lift.Step(Vector2.down*6);if(lift.Position.y< -1.6f){Fail("Door");yield break;}
    lift.WalkTo(new Vector2(.27f,-1.49f),-28,-12);
    for(int j=0;j<6;j++)yield return end;Grab("corner");
    lift.WalkTo(new Vector2(0,-.712f),180,-10);
    yield return end;Grab("back");
    lift.WalkTo(new Vector2(-.3f,.11f),89,-5);yield return end;Grab("east");
    lift.WalkTo(new Vector2(0,-1.446f),0,33);yield return end;Grab("floor");
    lift.SeekForTest(1);
    lift.WalkTo(new Vector2(0,-1.56f),0,-28);yield return end;yield return end;Grab("high");
    lift.WalkTo(new Vector2(.67f,-1.37f),-49,-16);yield return end;yield return end;Grab("room");
    lift.WalkTo(new Vector2(.63f,-1.14f),-73,11);yield return end;yield return end;Grab("chairs");
    lift.WalkTo(new Vector2(0,-.55f),0,-77);yield return end;yield return end;Grab("ph");
    lift.WalkTo(new Vector2(.23f,.74f),180,-25);yield return end;yield return end;Grab("door");
    for(int step=0;step<3;step++){
     lift.SeekForTest(step+1);if(!Validate(lift,reverse))yield break;
     lift.WalkTo(new Vector2(.42f,-1.58f),-19,-19);
     yield return end;yield return end;Grab("hero"+step);
     lift.WalkTo(new Vector2(.17f,-1.58f),-6,-19);
     yield return end;yield return end;Grab("lobby"+step);
     lift.WalkTo(new Vector2(.11f,.67f),-1,-6);
     yield return end;yield return end;Grab("window"+step);
    }
    lift.SeekForTest(2);
    lift.WalkTo(new Vector2(0,1.575f),0,-7.5f);
    yield return end;yield return end;Grab("center");
    lift.WalkTo(new Vector2(.2f,1.777f),-174,-25);
    yield return end;yield return end;Grab("inside");
    lift.WalkTo(new Vector2(0,1.788f),180,-32);
    yield return end;yield return end;Grab("round");
    lift.WalkTo(new Vector2(.13f,-1.586f),-3,-45);
    yield return end;yield return end;Grab("roundtop");
    for(int a=0;a<360;a+=5){
      lift.WalkTo(Vector2.zero,a,0);lift.Step(6*SkyLift.Polar(a));
      if(lift.Position.magnitude>1.83f){Fail("Escaped circle "+a);yield break;}
    }
    lift.WalkTo(Vector2.zero,0,0);
    Debug.Log("LIFT test PASS hit 4 switches, 72 radial walks, both seats, stand-up, collision boundaries and free rotation");
    Debug.Log("FIXED return passed "+reverse+" all preselect keys");
    lift.Skip();
    for(int j=0;j<225;j++){
     yield return end;
     if(j==137)Grab("hall");
     if(!LibraryDoor.IsTransitioning)break;
    }
    p=FindAnyObjectByType<LibraryWalker>();
    if(!p||Mathf.Abs(p.transform.position.z+9.98f)>.011f||p.transform.forward.z<.99f){Fail("exit up");yield break;}
  }
  File.WriteAllText(Path.Combine(folder,"frames.txt"),frame.ToString());
  Debug.Log("LIFT capture complete "+frame);
  Application.Quit(0);
 }
}
