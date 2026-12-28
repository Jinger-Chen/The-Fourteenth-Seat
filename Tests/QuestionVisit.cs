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
    static void Require(bool ok,string text){if(!ok)throw new Exception(text);Record("PASS "+text);}
    IEnumerator ProbeRun(){
        while(LibraryDoor.IsTransitioning)yield return null;
        yield return null;yield return null;
        if(Room!=Hall)yield break;
        taskUntil=noticeUntil=0;
        Talk("topics");yield return Shot("Topics");
        var original=JsonUtility.ToJson(story.S);
        var old=Input.imeCompositionMode;
        int row=cursorIndex;
        Require(CanQuestion&&!LocalDialogue.Enabled,"offline by default");
        BeginQuestion();yield return Shot("Entry");
        Require(asking&&Input.imeCompositionMode==IMECompositionMode.On,"IME active");
        questionInput="您也把我当作耶胡吗？";SubmitQuestion();
        yield return Shot("AskHost");
        Require(reply.Contains("另一位耶胡"),"host perspective");
        EndQuestion();
        Require(cursorIndex==row&&JsonUtility.ToJson(story.S)==original&&story.Id=="topics"&&Input.imeCompositionMode==old,"same choices, checkpoint and IME");
        FinishPanel();
        story.S.currentChapter=2;story.S.currentQuest="invest2";
        Talk("clerk");BeginQuestion();questionInput="Y-07 申请过几次探视？";SubmitQuestion();
        Require(!reply.Contains("三次")&&reply.Contains("回执"),"no unseen count");
        EndQuestion();FinishPanel();
        story.Collect("E10");Talk("clerk");BeginQuestion();
        original=JsonUtility.ToJson(story.S);
        questionInput="Y-07 申请过几次探视？";yield return Shot("Typing");SubmitQuestion();
        Require(reply.Contains("三次"),"three requests");yield return Shot("AskClerk");
        questionInput="为什么？";SubmitQuestion();
        Require(reply.Contains("必需"),"contextual reply");yield return Shot("Why");
        questionInput="那他还能向谁申诉？";SubmitQuestion();
        Require(reply.Contains("未设置"),"appeals");yield return Shot("Follow");
        EndQuestion();Require(JsonUtility.ToJson(story.S)==original&&story.Id=="clerk","unchanged story");
        Talk("paper");BeginQuestion();Require(!asking,"no voice for Y-07");
        Talk("cleaner");BeginQuestion();Require(!asking,"no voice for Y-09");
        Require(LocalDialogue.Local("http://127.0.0.1:11434/v1/chat/completions")&&!LocalDialogue.Local("https://example.org")&&!LocalDialogue.Local("http://127.0.0.1.example.org/"),"local service only");
        Talk("topics");Record("PASS dialogue");
        // A short manual keyboard pass may run here. Otherwise finish automatically.
        float until=Time.realtimeSinceStartup+52;
        while(Time.realtimeSinceStartup<until&&story.Id=="topics"){
            if(asking&&lastQuestion!="")RecordOnce();
            if(!asking&&typed){Require(story.Id=="topics","Esc returns to original node");break;}
            yield return null;
        }
        Application.Quit();
    }
    bool typed;
    void RecordOnce(){if(!typed){typed=true;Record("PASS hardware input and return");}}
}
