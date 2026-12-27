using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
public sealed partial class GalleryReader {
    static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","probe22"));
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
        if(!Visit(3))throw new Exception("no table");
        var s=focus;
        walker.enabled=false;
        Vector3 near=transform.position;
        float baseFov=eye.fieldOfView;
        Vector3 away=(near-s.Rest).normalized;
        // Sweep a test camera along one ray to decouple FOV from the walk grid.
        foreach(float d in new[]{2.08f,1.82f,1.60f,1.36f,1.10f,.65f,1.1f,1.6f,2.08f}){
            transform.position=s.Rest+away*d;
            yield return new WaitForSecondsRealtime(1.15f);
            float angle=eye.fieldOfView;
            Record("distance "+d+" FOV "+angle);
            if((d>2&&Math.Abs(angle-baseFov)>.1f)||(d<1.5f&&d>1&&angle>40))throw new Exception("zoom");
        }
        walker.enabled=true;
        Record("PASS withdraw with fixed gaze");
        Application.Quit();
    }
}
