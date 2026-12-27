using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
public sealed partial class GalleryReader {
    static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","probe10"));
    static string TraceFile=>Path.Combine(probeDir,"probe.log");
    static bool initProbe;
    static void Record(string s){File.AppendAllText(TraceFile,s+"\n");}
    static void BootProbe(){
        if(initProbe)return;initProbe=true;
        Directory.CreateDirectory(probeDir);
        File.WriteAllText(TraceFile,"Unity "+Application.unityVersion+"\n");
        Application.logMessageReceived+=(s,bt,t)=>{if(t==LogType.Exception||t==LogType.Error){Record(s+"\n"+bt);}};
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
    static int step;
    void Traverse(string route,params float[] coords){
        var start=transform.position;
        for(int j=0;j<coords.Length;j+=2){
            var dest=new Vector2(coords[j],coords[j+1]);
            bool hit=false;
            for(int i=0;i<500;i++)if(walker.WalkTowards(dest,.05f)){hit=true;break;}
            if(!hit){Record("BLOCKED "+route+" at "+transform.position+" aiming "+dest);return;}
        }
        Record("PASS WalkTowards "+route+" "+start+" -> "+transform.position);
    }
    void CheckAt(string key,float x,float z){
        var p=At(key);
        if(!walker.TryPlace(new Vector3(x,1.62f,z),Quaternion.identity))throw new Exception("bad placement "+key);
        walker.FacePoint(p.pos);UpdateFocus();
        Record("focus "+key+" -> "+point?.key+" at "+transform.position);
        if(point!=null&&point.key==key)UseStop(point);else throw new Exception("unexpected selection "+key);
    }
    void NextProbe(string id){
        int i=story.Options.FindIndex(o=>o.to==id);
        if(i<0)throw new Exception(story.Id+" missing option "+id);Advance(i);
    }
    void Follow(params string[] route){foreach(var k in route)NextProbe(k);}
    void Jump(string room){Record("direct load "+room);step++;SceneManager.LoadScene(room);}
    void Ride(string destination){
        LibraryDoor door=Array.Find(FindObjectsByType<LibraryDoor>(),d=>d.TargetScene==destination);
        if(!door||!walker.TryPlace(door.Approach,Quaternion.identity))throw new Exception("no door");
        walker.FacePoint(door.transform.position+Vector3.up*.94f);
        Record("start "+(door.IsPanelDoor?"elevator":"curtain")+" -> "+destination);
        if(walker.DoorInReach!=door||!door.TryEnter(walker))throw new Exception("door out of range");
        step++;
    }
    public class TripObserver:MonoBehaviour{
        float riding;bool done;
        void Update(){
            if(Time.realtimeSinceStartup>230){Record("TIMEOUT");Application.Quit();return;}
            if(SceneManager.GetActiveScene().name!=SkyLift.SceneName){riding=0;done=false;return;}
            if(done)return;
            var l=FindAnyObjectByType<SkyLift>();
            if(!l||!l.Ready)return;
            riding+=Time.unscaledDeltaTime;
            if(riding>3.4f){
                done=true;Record("elevator ready, calling Skip");
                StartCoroutine(Shot(step==2?"02-cabin":"03-return"));
                l.Skip();
            }
        }
    }
    void BeginProbe(){StartCoroutine(ProbeRun());}
    IEnumerator ProbeRun(){
        while(LibraryDoor.IsTransitioning)yield return null;
        Record(step+" "+Room+" "+story.Stage);yield return null;yield return null;
        if(Room==Hall){
            Vector3 start=transform.position;
            KeyCode[] controls={KeyCode.A,KeyCode.LeftArrow,KeyCode.RightArrow,KeyCode.UpArrow,KeyCode.DownArrow};
            Vector3[] from=new Vector3[controls.Length];
            while(!StoryOpen){
                for(int i=0;i<controls.Length;i++){
                    KeyCode k=controls[i];
                    if(Input.GetKeyDown(k))from[i]=start;
                    if(Input.GetKeyUp(k)){
                        Vector3 delta=transform.position-from[i];delta.y=0;
                        float distance=delta.magnitude;
                        Vector3 local=transform.InverseTransformDirection(delta);
                        bool ok=k==KeyCode.A?distance<.001f:k==KeyCode.LeftArrow?local.x<-.05f:
                            k==KeyCode.RightArrow?local.x>.05f:k==KeyCode.UpArrow?local.z>.05f:local.z<-.05f;
                        Record((ok?"PASS ":"FAIL ")+k+" in hall, local displacement "+local.ToString("F3"));
                    }
                }
                start=transform.position;
                yield return null;
            }
            if(story.Id!="welcome")throw new Exception(story.Id);
            Record("PASS X -> welcome");
            while(story.Id=="welcome")yield return null;
            if(story.Id!="topics")throw new Exception(story.Id);
            Record("PASS A -> topics");
            int prev=cursorIndex;
            while(StoryOpen){
                if(cursorIndex!=prev){Record("topic cursor "+prev+" -> "+cursorIndex);prev=cursorIndex;}
                yield return null;
            }
            Record("PASS B -> walk");
            Jump(Arcade);yield break;
        }
        story.S.hasEnvoyBadge=true;story.S.authorizedEast=true;story.RefreshGallery();SyncStops();
        walker.TryPlace(new Vector3(15.48f,1.62f,33.42f),Quaternion.identity);
        walker.FacePoint(At("passSign").pos);UpdateFocus();
        if(point?.key!="passSign")throw new Exception("Wrong focus");
        taskUntil=0;noticeUntil=0;
        yield return Shot("gate-locked");
        while(!StoryOpen && Time.realtimeSinceStartup<215){
            if(Input.GetMouseButtonDown(0))Record("click at sign, open="+StoryOpen);
            if(Input.GetKeyDown(KeyCode.E))Record("E at sign, open="+StoryOpen);
            if(Input.GetKeyDown(KeyCode.X))Record("X at sign, open="+StoryOpen);
            yield return null;
        }
        if(StoryOpen&&story.Body=="可以通行"){
            yield return Shot("gate-read");
            Record("PASS Y opened translation: "+story.Body);
            while(StoryOpen)yield return null;Record("PASS B closed translation");
        }else Record("NOT VERIFIED");
        Application.Quit();
    }
}
