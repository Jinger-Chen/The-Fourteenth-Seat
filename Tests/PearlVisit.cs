using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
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
    public class TripObserver:MonoBehaviour{
        void Update(){if(Time.realtimeSinceStartup>65){Record("TIMEOUT");Application.Quit();}}
    }
    void BeginProbe(){StartCoroutine(ProbeRun());}
    static void Verify(bool ok,string name){Record((ok?"PASS ":"FAIL ")+name);}
    IEnumerator ProbeRun(){
        while(LibraryDoor.IsTransitioning)yield return null;
        yield return null;yield return null;
        taskUntil=noticeUntil=0;walker.enabled=false;walker.HudVisible=false;
        void View(Vector3 p,Vector3 q,float fov){
            transform.position=p;transform.LookAt(q);eye.fieldOfView=fov;
        }
        void Act(string key){
            story.S.currentChapter=story.Quests[key].chapter;story.S.currentQuest=key;
            SyncStops();taskUntil=noticeUntil=0;
        }
        bool hall=Room==Hall;
        string side=hall?"Library":"Arcade";
        Act(hall?"welcome":"invest1");
        var door=Array.Find(FindObjectsByType<LibraryDoor>(),item=>!item.IsPanelDoor);
        Record("door "+door.name+" "+door.transform.position);
        var pearl=curtains[door.transform].finish;
        int count=0;
        foreach(Transform strand in door.transform){
            if(!strand.name.StartsWith("旧银珠串 ")||!strand.gameObject.activeSelf)continue;
            var slots=strand.GetComponent<MeshRenderer>().sharedMaterials;
            if(slots.Length==4&&slots[0]==OfficeSilver()&&slots[1]==pearl&&slots[2]==pearl&&slots[3]==pearl)count++;
        }
        Verify(count==27,side+" arch 27 nacre strands with silver wires ("+count+")");
        var center=door.transform.position+Vector3.up*1.21f;
        View(center+door.transform.forward*3.05f,center,54);
        yield return Shot(side);
        var white=pearl.GetVector("_Tint");
        View(center+door.transform.forward*.79f+Vector3.right*.86f,center,46);
        yield return Shot(side+"Detail");
        float shift=(white-pearl.GetVector("_Tint")).magnitude;
        Verify(shift>.001f&&shift<.12f,side+" angle-dependent sheen "+shift);
        if(hall){
            for(int i=1;i<=3;i++){
                var pod=GameObject.Find($"旧银珠帘办公舱 · 展开 · {i:00}").GetComponent<MeshRenderer>();
                var ms=pod.sharedMaterials;
                Verify(Array.FindAll(ms,m=>m==curtains[pod.transform].finish).Length==4&&ms[4]==OfficeSilver(),
                    "pod "+i+" beads coated and office silver preserved");
            }
            View(new Vector3(4.39f,1.47f,4.31f),new Vector3(3.45f,1.54f,4.83f),60);
            yield return Shot("Inside");
            View(new Vector3(4.45f,1.34f,2.06f),new Vector3(3.24f,1.3f,4.37f),47);
            yield return Shot("Office");
            SceneManager.LoadScene(Arcade); yield break;
        }
        var strands=bar.Find("Strands");
        var gateSlots=strands.GetComponent<MeshRenderer>().sharedMaterials;
        var mesh=strands.GetComponent<MeshFilter>().sharedMesh;
        Verify(gateSlots.Length==2&&gateSlots[0]==OfficeSilver()&&gateSlots[1]==curtains[bar.parent].finish,
            "gate silver wire and nacre");
        Verify(gateSlots[1].mainTexture==pearl.mainTexture&&mesh.uv.Length==mesh.vertexCount,
            "shared nacre ramp and gate facet coordinates");
        Verify(mesh.GetIndexCount(0)==31*5*6&&mesh.GetIndexCount(1)==31*12*8*10*3,"31 wires and 372 faceted beads");
        var gate=At("gate").pos;
        var aim=new Vector3(gate.x,.84f,gate.z);
        View(aim+new Vector3(.01f,.32f,-3.14f),aim,41);
        yield return Shot("Gate");
        View(aim+new Vector3(1.63f,.33f,-2.7f),aim,43);
        yield return Shot("Angle");
        View(aim+new Vector3(-1.40f,.34f,-2.96f),aim-Vector3.right*.33f,42);
        yield return Shot("ThreeQuarter");
        View(aim+new Vector3(-1.72f,-.05f,-1.16f),aim+new Vector3(-1.04f,-.12f,0),42);
        yield return Shot("Mark");
        View(aim+new Vector3(.72f,-.15f,-.94f),aim-Vector3.up*.23f,42);
        yield return Shot("GateDetail");
        Record("COMPLETE");Application.Quit();
    }
}
