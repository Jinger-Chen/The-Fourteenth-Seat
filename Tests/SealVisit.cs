using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
public sealed partial class GalleryReader {
    static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","probe25"));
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
        taskUntil=noticeUntil=0;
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
                var printed=GameObject.Find("马蹄火漆封缄").GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_Jacket");
                if(!printed||printed.name!="L03"||printed.width!=1640||printed.height!=1056)throw new Exception("letter texture");
                Record("PASS printed seal on "+printed.name+" "+printed.width+"x"+printed.height);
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
        cursorIndex=1;OpenRow();
        if(story.Id!="@L03"||story.S.loftRead.Count!=3)throw new Exception("revisit");
        Record("PASS notes reload, revisit and isolation");
        Application.Quit();
    }
}
