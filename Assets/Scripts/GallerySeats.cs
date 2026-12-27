using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Optional close-up launch and self-test. Standard launch keeps the original trip.
public sealed class GallerySeats : MonoBehaviour {
 const string Gallery="照片拱廊";
 const string Furniture="沿廊家具与耶胡";
 static int index;
 static readonly Vector3[] stand={
 new Vector3(-.60f,1.62f,19.74f),new Vector3(-14.83f,1.62f,25.94f),new Vector3(23.14f,1.62f,36.42f),new Vector3(41.88f,1.62f,22.47f),new Vector3(-1.36f,1.62f,21.61f),new Vector3(-.91f,1.62f,24.9f),new Vector3(-5.75f,1.62f,20.07f)};
 static readonly Vector3[] aim={
 new Vector3(-3.31f,1.11f,22.72f),new Vector3(-17.4f,.76f,27),new Vector3(22.05f,.79f,39.05f),new Vector3(44.31f,.79f,20.66f),new Vector3(1.58f,.81f,21.6f),new Vector3(1.36f,.73f,25.92f),new Vector3(-6.77f,.78f,22.71f)};
 static bool View(LibraryWalker w,int i){
 if(!w.TryPlace(stand[i],Quaternion.identity))return false;
 w.FacePoint(aim[i]);index=(i+1)%stand.Length;
 Debug.Log("SEATS view "+i+" at "+w.transform.position);
 return true;
 }
 public static void Next(LibraryWalker w){if(w.gameObject.scene.name==Gallery && !LibraryDoor.IsTransitioning)View(w,index);}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Init(){
 var a=Environment.GetCommandLineArgs();int q=Array.IndexOf(a,"-furniture-qa");
 if(q<0 && Array.IndexOf(a,"-gallery-seats")<0 && Array.IndexOf(a,"-return-slip")<0)return;
 var check=new GameObject("Gallery visit").AddComponent<GallerySeats>();
 DontDestroyOnLoad(check.gameObject);check.StartCoroutine(check.Visit(q>=0?a[q+1]:null));
 }
 static readonly WaitForEndOfFrame end=new WaitForEndOfFrame();
 string dir;
 void Capture(string id){
 var t=ScreenCapture.CaptureScreenshotAsTexture();
 File.WriteAllBytes(Path.Combine(dir,id+".png"),t.EncodeToPNG());Destroy(t);
 }
 void Fail(string msg){Debug.LogError("SEATS FAIL "+msg);File.WriteAllText(Path.Combine(dir,"fail.txt"),msg);Application.Quit(6);}
 IEnumerator Visit(string output){
 yield return null;
 if(output==null){
 SceneManager.LoadScene(Gallery);yield return null;yield return null;
 var walker=FindAnyObjectByType<LibraryWalker>();
 if(walker&&Array.IndexOf(Environment.GetCommandLineArgs(),"-return-slip")>=0){
  if(walker.TryPlace(new Vector3(-1.17f,1.62f,20.18f),Quaternion.identity)){
   walker.FacePoint(new Vector3(-3.04f,1.30f,22.54f));
   var args=Environment.GetCommandLineArgs();
   int option=Array.IndexOf(args,"-gallery-look");
   var lighting=FindAnyObjectByType<GalleryAtmosphere>();
   if(lighting&&option>=0&&option+1<args.Length&&int.TryParse(args[option+1],out var preset))lighting.SetMode(preset-1);
   Debug.Log("RECEIPT READY "+walker.transform.position+" "+lighting?.ModeName);
  }else View(walker,0);
 }else if(walker && View(walker,4))Debug.Log("SEATS READY "+GameObject.Find(Furniture).transform.childCount);
 Destroy(gameObject);yield break;
 }
 Application.runInBackground=true;dir=output;Directory.CreateDirectory(dir);
 string testNotes=Path.Combine(dir,"trip-"+DateTime.UtcNow.Ticks);
 ReadingLog.TestStore(testNotes);
 Application.targetFrameRate=60;
 for(int i=0;i<8;i++)yield return null;
 var p=FindAnyObjectByType<LibraryWalker>();
 yield return end;Capture("lift-select");
 if(!p.TryUseDoor()){Fail("starting door "+p.transform.position);yield break;}
 yield return Travel(Gallery);
 p=FindAnyObjectByType<LibraryWalker>();
 if(!p||p.gameObject.scene.name!=Gallery){Fail("down");yield break;}
 var root=GameObject.Find(Furniture);
 if(FindObjectsByType<GalleryPlaque>().Length!=7||FindObjectsByType<ShelfVolume>().Length!=11){Fail("missing exhibits after landing");yield break;}
 if(!root||root.transform.childCount!=15){Fail("root");yield break;}
 p.GetComponent<GalleryEntryUI>().enabled=false;
 var lights=FindAnyObjectByType<GalleryAtmosphere>();
 if(!lights||GalleryAtmosphere.ModeCount!=3){Fail("gallery looks");yield break;}
 IEnumerator Compare(string shot){
  int original=lights.Mode;
  var eye=p.transform.position;
  var pose=p.transform.rotation;
  for(int m=0;m<3;m++){
   lights.SetMode(m);
   yield return null;yield return end;
   if(lights.Mode!=m||Vector3.Distance(eye,p.transform.position)>.005f||Quaternion.Angle(pose,p.transform.rotation)>.2f){
    Fail("palette view "+shot);yield break;
   }
   Capture("palette-"+(m+1)+"-"+shot);
   Debug.Log("GALLERY LOOK "+(m+1)+" "+lights.ModeName+" "+shot);
  }
  lights.SetMode(original);yield return null;
 }
 yield return Compare("hall");
 yield return end;Capture("00-arrival");
 var reader=p.GetComponent<GalleryReader>();
 if(!reader||!reader.Visit(8)||!reader.Read()){Fail("read after landing");yield break;}
 reader.Turn(1);reader.Back();
 if(!reader.VisitArtwork(0)||!reader.Read()){Fail("inspect after landing");yield break;}
 reader.Back();
 Debug.Log("LIFT EXHIBITS PASS book and painting after arrival");
 foreach(int artIndex in new[]{1,3,6}){
  if(!reader.VisitArtwork(artIndex)){Fail("frame visit "+artIndex);yield break;}
  var panel=Array.Find(FindObjectsByType<GalleryPlaque>(),g=>g.index==artIndex);
  Vector3 farther=p.transform.position+panel.Direction*1.4f;
  if(!p.TryPlace(farther+Vector3.up*.68f,Quaternion.identity)){Fail("frame bay "+artIndex);yield break;}
  p.FacePoint(panel.Hanging);
  yield return Compare("bay-"+(artIndex+1));
 }
 Debug.Log("FRAME LOOK PASS two portraits and atlas in three gallery modes");
 var e=p.GetComponent<GalleryEntry>();int n=0;
 foreach(var box in root.GetComponentsInChildren<BoxCollider>()){
 Vector3 c=box.bounds.center;
 if(!e.BlocksStep(Vector2.zero,new Vector2(c.x,c.z),0)){Fail(box.name);yield break;}n++;
 }
 if(n!=14){Fail("boxes "+n);yield break;}
 Debug.Log("SEATS blockers "+n);
 for(int i=0;i<stand.Length;i++){
 if(!View(p,i)){Fail("stand "+i);yield break;}
 for(int j=0;j<4;j++)yield return end;
 Capture("0"+(i+1)+"-gallery");
 }
 var slip=FindAnyObjectByType<ReturnSlip>();
 if(!slip||!slip.heading||!slip.document){Fail("receipt asset");yield break;}
 if(!p.TryPlace(new Vector3(-1.17f,1.62f,20.18f),Quaternion.identity)){Fail("receipt start");yield break;}
 p.FacePoint(new Vector3(-3.04f,1.30f,22.54f));reader.UpdateFocus();
 if(reader.AtReceipt){Fail("far receipt");yield break;}
 yield return Compare("desk");yield return end;Capture("slip-arrival");
 bool Walk(Vector2 dest){
  for(int step=0;step<80;step++)if(p.WalkTowards(dest,.033f))return true;
  return false;
 }
 if(!Walk(new Vector2(-3.435f,21.24f))||!Walk(new Vector2(-3.435f,22.11f))){Fail("reach mat");yield break;}
 p.FacePoint(slip.Center);reader.UpdateFocus();yield return null;yield return end;
 if(!reader.AtReceipt||reader.Open||!reader.HasBookPrompt||!p.HudVisible){Fail("receipt focus");yield break;}
 Capture("slip-focus");
 yield return Compare("paper");
 p.FacePoint(p.transform.position+Vector3.back);reader.UpdateFocus();
 if(reader.AtReceipt){Fail("receipt behind eye");yield break;}
 p.FacePoint(slip.Center);reader.UpdateFocus();
 if(!reader.Read()||!reader.Open||!GalleryReader.Modal||GalleryReader.English){Fail("receipt E");yield break;}
 yield return null;yield return end;Capture("slip-zh");
 if(!reader.Dispatch(KeyCode.L)||!GalleryReader.English){Fail("receipt L");yield break;}
 yield return null;yield return end;Capture("slip-en");
 reader.Dispatch(KeyCode.L);reader.Dispatch(KeyCode.Escape);reader.UpdateFocus();
 if(reader.Open||GalleryReader.Modal||!reader.AtReceipt){Fail("receipt Esc");yield break;}
 if(!reader.ReadAt(new Vector2(Screen.width,Screen.height)*.5f,false)){Fail("receipt click");yield break;}
 reader.Back();reader.UpdateFocus();
 if(!Walk(new Vector2(-3.435f,21.22f))){Fail("leave mat");yield break;}
 p.FacePoint(slip.Center);reader.UpdateFocus();
 if(reader.AtReceipt||reader.Open||GalleryReader.Modal){Fail("receipt exit");yield break;}
 for(int m=0;m<3;m++){
  lights.SetMode(m);
  if(!Walk(new Vector2(-3.435f,22.11f))){Fail("look mat "+m);yield break;}
  p.FacePoint(slip.Center);reader.UpdateFocus();
  if(!reader.AtReceipt||!reader.Read()){Fail("open on palette "+m);yield break;}
  yield return null;yield return end;Capture("palette-"+(m+1)+"-read");
  if(!reader.Dispatch(KeyCode.Escape)||reader.Open||lights.Mode!=m){Fail("close on palette "+m);yield break;}
  if(!Walk(new Vector2(-3.435f,21.22f))){Fail("leave mat "+m);yield break;}
  reader.UpdateFocus();
 }
 lights.SetMode(0);
 Debug.Log("GALLERY LOOK PASS 3/3 corridor, cabinet, mat, read, return");
 Debug.Log("RECEIPT PASS walk, look away, E, L, Esc, pointer, leave");
 if(!p.TryPlace(new Vector3(.05f,1.62f,21.60f),Quaternion.identity)){Fail("aisle");yield break;}
 bool clear=false;
 for(int t=0;t<35;t++)if(p.WalkTowards(new Vector2(1.68f,21.60f),.05f)){clear=true;break;}
 if(!clear){Fail("former divider still blocked");yield break;}
 Debug.Log("SEATS clear between chairs "+p.transform.position);
 int edges=0;
 foreach(string line in File.ReadAllLines(Path.Combine(dir,"paths.csv"))){
 float[] a=Array.ConvertAll(line.Split(','),v=>float.Parse(v,System.Globalization.CultureInfo.InvariantCulture));
 if(!p.TryPlace(new Vector3(a[0],1.62f,a[1]),Quaternion.identity)){Fail("position "+line);yield break;}
 bool reached=false;
 for(int i=0;i<80;i++)if(p.WalkTowards(new Vector2(a[2],a[3]),.05f)){reached=true;break;}
 if(!reached){Fail("edge "+line+" at "+p.transform.position);yield break;}
 edges++;
 }
 Debug.Log("SEATS walked edges "+edges);
 if(!p.ShowCurtain() || !p.TryUseDoor()){Fail("curtain");yield break;}
 yield return Travel("穹顶书库");
 p=FindAnyObjectByType<LibraryWalker>();
 if(!p||p.gameObject.scene.name!="穹顶书库"||!p.ShowCurtain()|| !p.TryUseDoor()){Fail("library");yield break;}
 yield return Travel(Gallery);
 p=FindAnyObjectByType<LibraryWalker>();
 if(!p||!GameObject.Find(Furniture)||!p.TryPlace(new Vector3(0,1.62f,37.45f),Quaternion.identity)||!p.TryUseDoor()){Fail("back");yield break;}
 yield return Travel("议事厅");
 if(SceneManager.GetActiveScene().name!="议事厅"){Fail("up");yield break;}
 ReadingLog.TestStore(testNotes);
 if(!ReadingLog.State.Read("BOOK_09")||!ReadingLog.State.viewedArt.Contains("ART_01")){Fail("journey notes");yield break;}
 var returned=FindAnyObjectByType<GalleryReader>();
 returned.Notebook();yield return end;Capture("lift-notes");returned.Back();
 Debug.Log("LIFT NOTES PASS return and reload");
 File.WriteAllText(Path.Combine(dir,"pass.txt"),"Council > Lift > Gallery > Library > Gallery > Lift > Council. Walked "+edges+" spans. Blockers "+n);
 Debug.Log("SEATS PASS");Application.Quit(0);
 }
 IEnumerator Travel(string dest){
 bool skipped=false;float until=Time.realtimeSinceStartup+65;while(Time.realtimeSinceStartup<until){
 yield return null;
 var l=FindAnyObjectByType<SkyLift>();
 if(l && l.Ready && !skipped){
  if(l.seats.Length!=2||l.switches.Length!=4||l.ThisRide!=SkyLift.CityLook.蓝夜星灯){Fail("lift integration");yield break;}
  yield return end;Capture(l.Ascending?"lift-up":"lift-down");
  l.Skip();skipped=true;
 }
 if(SceneManager.GetActiveScene().name==dest&&!LibraryDoor.IsTransitioning){for(int j=0;j<30;j++)yield return null;Debug.Log("SEATS arrived "+dest);yield break;}
 }
 Fail("timeout "+dest);
 }
}
