using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
public sealed partial class GalleryReader {
    static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","pedalcheck"));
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
    static int count;
    static void Check(string name, float width, float length){
        Record($"{name} {width*1000:F2} x {length*1000:F2} mm");
        if(Mathf.Abs(width-.2f)>.001f||Mathf.Abs(length-.24f)>.001f)throw new Exception("Size "+name);
        count++;
    }
    static Vector3 Measure(MeshFilter filter,int slot,float yaw=180,int side=0){
        var mesh=filter.sharedMesh;var vertices=mesh.vertices;
        var ps=mesh.GetTriangles(slot).Distinct().Select(i=>vertices[i]).ToArray();
        if(!filter.GetComponent<Renderer>().enabled)throw new Exception("Hidden: "+filter.name);
        if(filter.name.Contains("方壶"))ps=ps.Where(v=>v.y<.94f).ToArray();
        var z=Quaternion.Euler(0,yaw,0)*Vector3.forward;
        var x=Vector3.Cross(Vector3.up,z);
        if(side!=0){
            var axis=slot==7 ? Vector3.forward : x;
            float mid=(ps.Min(v=>Vector3.Dot(v,axis))+ps.Max(v=>Vector3.Dot(v,axis)))/2;
            ps=ps.Where(v=>side*(Vector3.Dot(v,axis)-mid)>0).ToArray();
        }
        float Span(Vector3 a)=>filter.transform.TransformVector(a).magnitude*(ps.Max(v=>Vector3.Dot(v,a))-ps.Min(v=>Vector3.Dot(v,a)));
        Check(filter.name=="蹄踏"||filter.name=="慧骃文机身"?filter.transform.parent.name:filter.name,Span(x),Span(z));
        return filter.transform.TransformPoint(ps.Aggregate(Vector3.zero,(s,p)=>s+p)/ps.Length);
    }
    public class TripObserver:MonoBehaviour {
        bool done;
        void Update(){
            if(Time.realtimeSinceStartup>80){Record("TIMEOUT");Application.Quit();}
            if(done||SceneManager.GetActiveScene().name!=SkyLift.SceneName)return;
            done=true;
            foreach(var seat in FindAnyObjectByType<SkyLift>().seats){
                foreach(var f in seat.GetComponentsInChildren<MeshFilter>()){
                    if(f.name!="Forehoof rest 1"&&f.name!="Forehoof rest -1")continue;
                    var size=Vector3.Scale(f.sharedMesh.bounds.size,f.transform.lossyScale);
                    Check(f.name,Mathf.Abs(size.x),Mathf.Abs(size.y));
                }
            }
            if(count!=37)throw new Exception("Missing controls "+count);
            Record("PASS 37 hoof controls, world-size tolerance 1 mm");Application.Quit();
        }
    }
    void BeginProbe(){StartCoroutine(ProbeRun());}
    IEnumerator ProbeRun(){
        while(LibraryDoor.IsTransitioning)yield return null;
        yield return null;yield return null;
        taskUntil=noticeUntil=0;walker.enabled=false;eye.nearClipPlane=.01f;eye.fieldOfView=47;
        IEnumerator View(string id,Vector3 target,Vector3 from){
            transform.position=target+from;transform.LookAt(target);
            yield return Shot(id);
        }
        if(Room==Hall){
            var filters=FindObjectsByType<MeshFilter>();
            foreach(var f in filters.Where(x=>x.name=="蹄踏")){
                var c=Measure(f,0);
                if(f.transform.parent.name.EndsWith("003"))
                {
                    string id=f.transform.parent.name.Split(' ')[1];
                    Vector3 offset=id=="tray"?new Vector3(.29f,.32f,-.23f):new Vector3(.17f,.48f,-.39f);
                    yield return View(id,c,f.transform.TransformDirection(offset));
                }
            }
            foreach(var f in filters.Where(x=>x.name.StartsWith("旧银珠帘办公舱 · 展开"))){
                var a=Measure(f,7,180,1);var b=Measure(f,7,180,-1);
                if(f.name.EndsWith("02"))yield return View("Office",(a+b)/2,f.transform.TransformDirection(new Vector3(-.33f,.55f,.06f)));
            }
            foreach(string id in new[]{"02","03"}){
                var go=GameObject.Find("复古筒式吸尘器 · 马蹄桌 · "+id);
                var f=go.GetComponentsInChildren<MeshFilter>().Single(p=>p.GetComponent<MeshRenderer>().enabled);
                var c=Measure(f,3);
                yield return View("Cleaner"+id,c+go.transform.TransformDirection(new Vector3(-.13f,.05f,.115f)),
                    go.transform.TransformDirection(new Vector3(.19f,.48f,-.58f)));
            }
            if(count!=14)throw new Exception("Hall "+count);
            SceneManager.LoadScene(Arcade);yield break;
        }
        if(Room!=Arcade)yield break;
        foreach(var f in FindObjectsByType<MeshFilter>()){
            if(f.name.StartsWith("斑马纹扶手椅 · ")){
                int slot=f.sharedMesh.GetIndexCount(4)==1584?4:2;
                int yaw=f.name.Contains("写字柜")?(f.name.EndsWith("A")?169:166):
                    f.name.Contains("主廊")?265:f.name.Contains("北环")?189:f.name.Contains("东廊")?280:
                    f.name.EndsWith("B")?98:82;
                var a=Measure(f,slot,yaw,1);var b=Measure(f,slot,yaw,-1);
                if(f.name.EndsWith("入口"))yield return View("Chair",(a+b)/2,new Vector3(-.69f,.47f,.18f));
            }else if(f.name=="圆几 · 左翼酒具"||f.name=="圆几 · 北环方壶"){
                bool tray=f.name.Contains("酒具");
                var c=Measure(f,6,tray?109:191);
                yield return View(tray?"TeaTray":"TeaPump",c,tray?new Vector3(.42f,.55f,.1f):new Vector3(.23f,.55f,-.42f));
            }
        }
        var p=Measure(canister.GetComponent<MeshFilter>(),3);
        yield return View("Cleaner",p+new Vector3(-.17f,.05f,.12f),new Vector3(.32f,.54f,-.61f));
        if(count!=33)throw new Exception("Gallery "+count);
        SceneManager.LoadScene(SkyLift.SceneName);
    }
}
