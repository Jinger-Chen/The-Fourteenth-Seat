using System;
using System.Collections;
using System.IO;
using UnityEngine;

// Run the normal door handoff without the film controller. Exercise the same
// relative look deltas as Keys(), including interrupted boarding and seating.
public sealed class LiftLookCheck : MonoBehaviour {
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void StartCheck(){
  var args=Environment.GetCommandLineArgs();
  int i=Array.IndexOf(args,"-view-qa");
  if(i<0||i+1>=args.Length)return;
  var run=new GameObject("Passenger input checks").AddComponent<LiftLookCheck>();
  DontDestroyOnLoad(run.gameObject);
  Application.runInBackground=true;
  run.StartCoroutine(run.Test(args[i+1]));
 }
 static bool Close(Quaternion a,Quaternion b)=>Quaternion.Angle(a,b)<.15f;
 static void Fail(string s){Debug.LogError("LOOK FAIL "+s);Application.Quit(9);}
 IEnumerator Test(string path){
  Directory.CreateDirectory(path);
  yield return new WaitForSecondsRealtime(.4f);
  var p=FindAnyObjectByType<LibraryWalker>();
  if(!p||!p.TryUseDoor()){Fail("door");yield break;}
  SkyLift l;
  do{yield return null;l=FindAnyObjectByType<SkyLift>();}while(!l||l.Preparing||l.Age<.38f);
  Debug.Log("LOOK cabin focus "+Application.isFocused+" state "+Cursor.lockState);
  var t=l.view.transform;
  var initial=t.localRotation;
  l.Look(new Vector2(27,6),Vector2.zero,0);
  yield return null;
  var target=t.localRotation;
  if(Quaternion.Angle(initial,target)<50){Fail("mouse pan");yield break;}
  while(!l.Ready)yield return null;
  yield return new WaitForSecondsRealtime(.5f);
  if(!Close(t.localRotation,target)){Fail("boarding overwrote look");yield break;}
  if(Application.isFocused&&Cursor.lockState!=CursorLockMode.Locked){Fail("unload released mouse");yield break;}
  Debug.Log("LOOK handoff "+Cursor.lockState+" camera "+target.eulerAngles);
  ScreenCapture.CaptureScreenshot(Path.Combine(path,"pan.png"));
  yield return new WaitForSecondsRealtime(.3f);
  l.Look(Vector2.zero,Vector2.zero,0,true);
  yield return null;
  if(!Close(t.localRotation,Quaternion.Euler(-5,0,0))){Fail("reset");yield break;}
  ScreenCapture.CaptureScreenshot(Path.Combine(path,"front.png"));
  yield return new WaitForSecondsRealtime(.3f);
  l.Pause();
  l.UseKey(true,true,5,0);if(!l.Seated){Fail("sit");yield break;}
  yield return new WaitForSecondsRealtime(.22f);
  l.Look(Vector2.zero,Vector2.left,.5f);
  yield return null;
  var seat=t.localRotation;
  yield return new WaitForSecondsRealtime(.75f);
  if(!Close(t.localRotation,seat)||!l.Seated){Fail("seating rewrote aim");yield break;}
  l.Look(new Vector2(0,150),Vector2.zero,0);
  yield return null;
  if(t.forward.y<.99f){Fail("upper limit");yield break;}
  l.Look(new Vector2(0,-160),Vector2.zero,0);
  yield return null;
  if(t.forward.y>-.99f){Fail("lower limit");yield break;}
  l.UseKey(true,true,-1,1);
  l.UseKey(false,true,-1,2);
  if(l.Seated||!l.Paused||l.Holding){Fail("stand key carried through");yield break;}
  l.Look(Vector2.zero,Vector2.zero,0,true);
  yield return new WaitForSecondsRealtime(.85f);
  for(int i=0;i<12;i++){
   l.Look(new Vector2(30f/l.mouseSensitivity,0),Vector2.zero,0);
   yield return null;
   if(!Close(t.localRotation,Quaternion.Euler(-5,(i+1)*30,0))){Fail("360 heading");yield break;}
  }
  l.Pause();
  yield return new WaitForSecondsRealtime(1.6f);
  if(!Close(t.localRotation,Quaternion.Euler(-5,0,0))){Fail("idle drift");yield break;}
  float before=l.Age;
  l.UseKey(true,true,-1,3);l.UseKey(false,false,-1,3.1f);
  if(l.Age!=before||l.Holding){Fail("short E");yield break;}
  l.UseKey(true,true,3,4);l.UseKey(false,true,-1,5);
  if(l.Age!=before||l.Holding||!l.Paused){Fail("button hold");yield break;}
  l.UseKey(true,true,-1,6);l.UseKey(false,true,4,6.4f);l.UseKey(false,true,-1,7);
  if(l.Age!=before||l.Holding||l.Seated){Fail("target crossed");yield break;}
  l.UseKey(true,true,-1,8);l.UseKey(false,true,-1,8.53f);
  if(!l.Holding||l.HoldFraction<.6f||l.HoldFraction>.7f){Fail("hold feedback");yield break;}
  ScreenCapture.CaptureScreenshot(Path.Combine(path,"holding.png"));
  yield return new WaitForEndOfFrame();
  l.UseKey(false,false,-1,8.79f);l.UseKey(false,true,-1,9);
  if(l.Age!=before||l.Holding){Fail("release");yield break;}
  l.UseKey(true,true,-1,10);l.UseKey(false,true,-1,10.79f);
  if(l.Age!=before||!l.Holding){Fail("early skip");yield break;}
  l.UseKey(false,true,-1,10.8f);
  if(l.Age<l.seconds+4||l.Paused||l.Holding){Fail("long E");yield break;}
  Debug.Log("HOLD PASS short tap, sit, stand, button, crossing, release, continuous 0.8s");
  yield return new WaitForSecondsRealtime(.3f);
  Debug.Log("LOOK PASS boarding, seating, paused pitch bounds, arrows, reset, full rotation and steady aim");
  Application.Quit();
 }
}
