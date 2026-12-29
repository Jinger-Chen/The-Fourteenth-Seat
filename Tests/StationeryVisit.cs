using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
public sealed partial class GalleryReader {
    static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","probe21"));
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
        if(Room==Arcade){
            taskUntil=0;
            for(int i=0;i<9;i++){
                if(!Visit(i))throw new Exception("shelf "+i);
                if(i==1||i==4||i==5)yield return Shot("spine"+i);
                if(!Read()||!portrait.Cover||current.id!=books[i].id)throw new Exception("cover "+i);
                for(int f=0;f<14;f++)yield return null;
                yield return Shot(current.id);
                if(i==0){
                    portrait.Grab(Vector2.zero);portrait.Drag(new Vector2(132,4));
                    yield return Shot("drag");
                    portrait.Cancel();
                }
                Dispatch(KeyCode.C);
                if(portrait.Cover||page!=0)throw new Exception("toggle "+i);
                if(i==1)yield return Shot("opened");
                Dispatch(KeyCode.C);
                if(!portrait.Cover)throw new Exception("toggle back "+i);
                Dispatch(KeyCode.RightArrow);
                for(int f=0;f<18;f++)yield return null;
                if(portrait.Cover||page!=1||portrait.Progress!=1)throw new Exception("turn "+i);
                Dispatch(KeyCode.LeftArrow);
                Dispatch(KeyCode.B);
                Record("PASS "+books[i].id+" cover, open, cover, turn, return");
            }
            Record("PASS all covers");Application.Quit();yield break;
        }
        if(Room!=Hall)yield break;
        taskUntil=0;noticeUntil=0;
        if(shelf.Length!=5)throw new Exception("Missing screen");
        float natural=eye.fieldOfView;
        foreach(var s in shelf){
            if(!Visit(s.order)||focus!=s)throw new Exception("focus "+s.name);
            string initial=s.newsId;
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
            for(int i=0;i<ReportCount;i++){
                s.GetComponent<MeshRenderer>().GetPropertyBlock(props);
                if(props.GetTexture("_MainTex")?.name!=s.newsId+"_screen")throw new Exception("wrong art "+s.name);
                unique.Add(s.newsId);
                if(!Browse(1))throw new Exception("browse");
            }
            if(unique.Count!=ReportCount||initial!=s.newsId)throw new Exception("wrap");
            var arrow=PromptArea.center+new Vector2(225*DesignScale,0);
            if(!ReadAt(arrow,false)||Open||s.newsId==initial)throw new Exception("arrow");
            if(s.order==3)yield return Shot("table-next");
            if(!Browse(-1)||s.newsId!=initial)throw new Exception("reverse");
            if(!ReadAt(new Vector2(Screen.width/2f,Screen.height/2f),false)||ReportId!=initial)throw new Exception("open");
            if(s.order==3)yield return Shot("table-reading");
            if(s.order==4)yield return Shot("black-reading");
            Back();UpdateFocus();
            if(!BrowsingScreen||s.newsId!=initial)throw new Exception("back");
            walker.FacePoint(transform.position+transform.right*2);
            yield return new WaitForSecondsRealtime(.9f);
            if(Math.Abs(eye.fieldOfView-natural)>.1f)throw new Exception("lens not restored");
            Record("PASS "+s.name+" "+ReportCount+" photo reports, wrap, pointer, reverse, read, back and lens reset");
        }
        walker.ResetToEntrance();
        if(!walker.TryPlanUpperWalk(out var route))throw new Exception("no path");
        void Walk(Vector2 p){
            for(int i=0;i<120;i++)if(walker.WalkTowards(p,.04f))return;
            throw new Exception("blocked at "+transform.position+" -> "+p);
        }
        foreach(var p in route)Walk(p);
        Record("PASS stairs to east bridge "+route.Count+" steps at "+transform.position);
        string stage=story.Stage;
        string evidence=string.Join(",",story.S.collectedEvidence);
        Record("Before reading: "+evidence);
        foreach(string k in new[]{"L01","L03","L02"}){
            if(k!="L01"){
                int first=k=="L03"?0:90;
                for(int j=first;j<=first+90;j++){
                    float a=j*Mathf.Deg2Rad;
                    Walk(new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(j==first+90?7.28f:7.50f));
                }
            }
            var item=At(k);
            taskUntil=noticeUntil=0;walker.FacePoint(item.pos);UpdateFocus();
            Record(k+" at "+transform.position+" focus "+point?.key);
            if(point?.key!=k||StopKey(point)!=KeyCode.Y)throw new Exception("bad focus");
            yield return Shot(k+"-shelf");
            if(k=="L03"){
                float old=eye.fieldOfView;
                eye.fieldOfView=28;
                yield return Shot("letter-detail");
                eye.fieldOfView=old;
            }
            UseStop(item);
            if(story.Id!="@"+k||!story.Has(k))throw new Exception("read "+k);
            yield return Shot(k+"-text");Advance(0);
        }
        story=null;LoadStory();
        if(story.S.loftRead.Count!=3||string.Join(",",story.S.collectedEvidence)!=evidence||story.Stage!=stage)throw new Exception("save");
        Record("After reload: "+string.Join(",",story.S.collectedEvidence));
        OpenJournal();SetSection(6);
        if(rows.Count!=3)throw new Exception("journal");
        yield return Shot("loft-notes");
        cursorIndex=2;OpenRow();
        if(story.Id!="@L02"||story.S.loftRead.Count!=3)throw new Exception("revisit");
        Record("PASS notes reload, revisit and isolation");
        SceneManager.LoadScene(Arcade);
    }
}
