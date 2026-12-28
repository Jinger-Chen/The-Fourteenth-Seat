using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
public sealed partial class GalleryReader {
    static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","probe24"));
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
    public class TripObserver:MonoBehaviour {
        void Update(){if(Time.realtimeSinceStartup>100){Record("TIMEOUT");Application.Quit();}}
    }
    void BeginProbe(){StartCoroutine(ProbeRun());}
    IEnumerator ProbeRun(){
        while(LibraryDoor.IsTransitioning)yield return null;
        yield return null;yield return null;
        if(Room!=Hall)yield break;
        taskUntil=0;noticeUntil=0;
        if(shelf.Length!=5)throw new Exception("Missing screen");
        var seen=new HashSet<string>();int saved=log.readBooks.Count;
        float natural=eye.fieldOfView;
        foreach(var s in shelf){
            if(!Visit(s.order)||focus!=s)throw new Exception("focus "+s.name);
            string initial=s.newsId;
            if(!seen.Add(initial)||!string.IsNullOrEmpty(s.bookId))throw new Exception("duplicated home or book");

            if(s.order==3){
                var nearPos=transform.position;
                Vector3 far=s.Rest+s.Outward*2.04f;
                far.y=nearPos.y;
                if(walker.TryPlace(far,Quaternion.identity)){
                    walker.FacePoint(s.Rest);
                    yield return new WaitForSecondsRealtime(.8f);
                    Record("far "+eye.fieldOfView);
                    if(Math.Abs(eye.fieldOfView-natural)>.1f)throw new Exception("far lens");
                    yield return Shot("terminal-far");
                }
                if(!Visit(3))throw new Exception("table");
            }
            yield return new WaitForSecondsRealtime(.82f);
            float z=eye.fieldOfView;
            Record("focus "+s.name+" "+initial+" at "+transform.position+" d="+Vector3.Distance(s.Rest,transform.position)+" lens "+natural+" to "+z);
            if(s.order==3)yield return Shot("silver");
            if(s.order==4)yield return Shot("black");
            if(s.order==0)yield return Shot("office");
            var unique=new HashSet<string>();
            var props=new MaterialPropertyBlock();
            for(int i=0;i<5;i++){
                s.GetComponent<MeshRenderer>().GetPropertyBlock(props);
                if(props.GetTexture("_MainTex")?.name!=s.newsId+"_screen")throw new Exception("wrong art "+s.name);
                if(s.order==3)yield return Shot(s.newsId+"-record");
                unique.Add(s.newsId);
                if(!Browse(1))throw new Exception("browse");
            }
            if(unique.Count!=5||initial!=s.newsId)throw new Exception("wrap");
            var arrow=eye.WorldToScreenPoint(s.transform.TransformPoint(new Vector3(-.121f,0,0)));
            if(!ReadAt(arrow,false)||Open||s.newsId==initial)throw new Exception("arrow");
            if(s.order==3)yield return Shot("table-next");
            if(!Browse(-1)||s.newsId!=initial)throw new Exception("reverse");
            if(!ReadAt(new Vector2(Screen.width/2f,Screen.height/2f),false)||ReportId!=initial)throw new Exception("open");
            if(!InNews||current!=null)throw new Exception("unexpected book");
            yield return Shot(initial);
            Dispatch(KeyCode.RightArrow);if(ReportId==initial)throw new Exception("next");
            Dispatch(KeyCode.LeftArrow);if(ReportId!=initial)throw new Exception("previous");
            Dispatch(KeyCode.Space);if(!photoZoom)throw new Exception("zoom");
            Back();if(!InNews||photoZoom)throw new Exception("reduce");
            Dispatch(KeyCode.L);yield return Shot(initial+"EN");Dispatch(KeyCode.L);
            if(log.readBooks.Count!=saved)throw new Exception("news changed books");
            if(s.order==4)yield return Shot("black-reading");
            Back();UpdateFocus();
            if(!BrowsingScreen||s.newsId!=initial)throw new Exception("back");
            walker.FacePoint(transform.position+transform.right*2);
            yield return new WaitForSecondsRealtime(.9f);
            if(Math.Abs(eye.fieldOfView-natural)>.1f)throw new Exception("lens not restored");
            Record("PASS "+s.name+" five photo reports, wrap, pointer, reverse, read, back and lens reset");
        }
        Record("PASS all five terminals");
        Application.Quit();
    }
}
