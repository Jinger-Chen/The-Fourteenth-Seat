using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
public sealed partial class GalleryReader {
    static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","probe12"));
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
        foreach(var s in shelf){
            if(!Visit(s.order)||focus!=s)throw new Exception("focus "+s.name);
            string initial=s.newsId;
            Record("focus "+s.name+" "+initial+" at "+transform.position);
            if(s.order==3){
                var r=s.GetComponent<MeshRenderer>();
                r.forceRenderingOff=true;
                yield return Shot("table-without-overlay");
                r.forceRenderingOff=false;
                yield return Shot("table-catalogue");
            }
            var unique=new HashSet<string>();
            for(int i=0;i<ReportCount;i++){
                unique.Add(s.newsId);
                if(!Browse(1))throw new Exception("browse");
            }
            if(unique.Count!=ReportCount||initial!=s.newsId)throw new Exception("wrap");
            var arrow=PromptArea.center+new Vector2(225*DesignScale,0);
            if(!ReadAt(arrow,false)||Open||s.newsId==initial)throw new Exception("arrow");
            if(!Browse(-1)||s.newsId!=initial)throw new Exception("reverse");
            if(!ReadAt(new Vector2(Screen.width/2f,Screen.height/2f),false)||ReportId!=initial)throw new Exception("open");
            Back();UpdateFocus();
            Record("PASS "+s.name+" "+ReportCount+" photo reports, wrap, pointer, reverse, read and back");
        }
        if(!Visit(3))throw new Exception("table");
        Record("ready "+FocusId);
        var home=FocusId;
        string next=reports[(Array.FindIndex(reports,r=>r.id==home)+1)%ReportCount].id;
        while(FocusId==home&&!Open)yield return null;
        Record("Right -> "+FocusId);
        yield return Shot("table-next");
        while(!Open)yield return null;
        Record("Y -> "+ReportId);
        yield return Shot("table-reading");
        while(Open)yield return null;
        yield return null;
        Record("B -> "+FocusId);
        if(!BrowsingScreen||FocusId!=next)throw new Exception("return");
        Record("PASS table keyboard");
        Application.Quit();
    }
}
