using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
public sealed partial class GalleryReader {
    static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","probe35"));
    static string TraceFile=>Path.Combine(probeDir,"probe.log");
    static bool initProbe;
    static void Record(string s){File.AppendAllText(TraceFile,s+"\n");}
    static void BootProbe(){
        if(initProbe)return;initProbe=true;
        Directory.CreateDirectory(probeDir);
        File.WriteAllText(TraceFile,"Unity "+Application.unityVersion+"\n");
        Application.logMessageReceived+=(s,bt,t)=>{if(t==LogType.Exception||t==LogType.Error){Record(s+"\n"+bt);if(t==LogType.Exception)Application.Quit();}};
        Application.runInBackground=true;
        Application.targetFrameRate=30;
        var test=new GameObject("Probe timer");
        DontDestroyOnLoad(test);
        test.AddComponent<TripObserver>();
        Record("runtime "+SystemInfo.graphicsDeviceType+" "+Screen.width+"x"+Screen.height);
    }
    static IEnumerator Shot(string s){
        for(int i=0;i<5;i++)yield return null;
        yield return new WaitForEndOfFrame();
        var tex=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(probeDir,s+".png"),tex.EncodeToPNG());Destroy(tex);Record("image "+s);
    }
    public class TripObserver:MonoBehaviour {
        void Update(){if(Time.frameCount==1)Record("Starting");if(Time.realtimeSinceStartup>100){Record("TIMEOUT");Application.Quit();}}
    }
    void BeginProbe(){StartCoroutine(ProbeRun());}
    IEnumerator ProbeRun(){
        Record("Entered "+Room+" transition "+LibraryDoor.IsTransitioning);while(LibraryDoor.IsTransitioning)yield return null;
        yield return null;yield return null;
        if(Room==Hall){
            if(At("dome")==null)throw new Exception("hall text lost");
            SceneManager.LoadScene(Arcade);yield break;
        }
        if(Room!=Arcade)yield break;
        taskUntil=noticeUntil=0;
        void Face(float x,float z,Vector3 target){
            if(!walker.TryPlace(new Vector3(x,1.62f,z),Quaternion.identity))throw new Exception("position "+x+" "+z);
            walker.FacePoint(target);UpdateFocus();
        }
        void Pick(string key){
            int n=story.Options.FindIndex(o=>o.to==key);
            if(n<0)throw new Exception("no option "+key+" in "+story.Id);
            Advance(n);
        }
        void CheckRemoved(string key,string text,float x,float y,float z){
            if(At(key)!=null || GameObject.Find(text))throw new Exception("leftover sign "+key);
            var place=new Vector2(x,z);
            if(StoryBlocks(place-Vector2.up*.10f,place,0))throw new Exception("foot obstructed "+key);
            Face(0,z,new Vector3(x,y,z));
            if(point?.key==key)throw new Exception("floating hint "+key);
            Record("PASS no plate, support, hit point or post blocker "+key);
        }
        CheckRemoved("dome","arch leaf track threshold mirror",1.68f,1.42f,11.75f);
        yield return Shot("wall");
        CheckRemoved("workRules","strike threshold notch hold track",-1.69f,1.31f,18.17f);
        CheckRemoved("door","arch brace volume hold countermark",-1.58f,1.36f,35.62f);
        Face(-.05f,8.0f,new Vector3(.85f,1.62f,13.5f));
        yield return Shot("entry");
        Face(.09f,10.65f,new Vector3(1.23f,1.49f,12.70f));
        yield return Shot("entryRight");
        Face(0,13.8f,new Vector3(-.57f,1.45f,19.8f));
        yield return Shot("aisle");
        Face(0,32.3f,new Vector3(-.56f,1.58f,36.86f));
        yield return Shot("lift");
        CheckRemoved("officeSign","arch ribbon mirror volume",-1.10f,1.97f,23.5f);
        if(GameObject.Find("公共事务咨询处")||GameObject.Find("窗口下沿")||GameObject.Find("窗柱"))
            throw new Exception("clerk counter still visible");
        if(!GameObject.Find("公示单") || !GameObject.Find("arch ribbon notch countermark"))
            throw new Exception("remaining notices");
        Face(.09f,21.34f,new Vector3(-1.22f,1.06f,24.76f));
        yield return Shot("clerk-wide");
        Face(-.1f,22.01f,At("clerk").pos);
        if(point?.key!="clerk"||StopKey(point)!=KeyCode.X)throw new Exception("clerk approach");
        yield return Shot("clerk");
        UseStop(point);Pick("officeSign");
        if(story.Who!="登记员")throw new Exception("registration question");
        Pick("");
        Face(-1.1f,22.32f,At("clerk").pos);
        taskUntil=0;
        yield return Shot("clerk-front");
        for(int i=0;i<30;i++)if(walker.WalkTowards(new Vector2(-1.10f,23.56f),.05f))break;
        if(Mathf.Abs(transform.position.z-23.56f)>.025f)throw new Exception("blocked at former desk");
        walker.FacePoint(At("clerk").pos);UpdateFocus();
        if(point?.key!="clerk"||StopKey(point)!=KeyCode.X)throw new Exception("clerk close");
        UseStop(point);Pick("workRules");
        if(story.Id!="workRules"||!story.Body.Contains("公共通道"))throw new Exception("notice");
        Pick("");
        Record("PASS former counter accessible, X at horse, work rules and cabinet label retained");
        Face(-9.85f,21.5f,At("station").pos);
        if(point?.key!="station"||StopKey(point)!=KeyCode.Y)throw new Exception("tool cart");
        Face(-9.85f,20.80f,new Vector3(-9.86f,.66f,22.88f));
        taskUntil=0;yield return Shot("cart");
        Face(15.15f,33.69f,At("passSign").pos);
        if(point?.key!="passSign"||StopKey(point)!=KeyCode.Y||!gateSign||!gateReverse)throw new Exception("gate focus");
        yield return Shot("pass");
        UseStop(point);
        if(story.Id!=story.PassSign||!StoryOpen)throw new Exception("gate reading");
        Pick("");
        Record("PASS gate signage, Y and translation");
        Face(0,11.03f,new Vector3(0,1.55f,24));
        for(int n=0;n<450;n++)if(walker.WalkTowards(new Vector2(0,37.45f),.05f))break;
        if(transform.position.z<37.43f)throw new Exception("aisle blocked "+transform.position);
        Record("PASS reached elevator along gallery");
        Record("GALLERY CLEAR COMPLETE");
        Application.Quit();
    }
}
