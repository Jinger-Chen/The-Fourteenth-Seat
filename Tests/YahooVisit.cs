using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
public sealed partial class GalleryReader {
    static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","probeYahoo"));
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
    static Mesh CheckForm(Transform actor,YahooForm form){
        var mesh=actor.GetComponent<MeshFilter>().sharedMesh;
        var mr=actor.GetComponent<MeshRenderer>();
        if(mesh.name!=form.ToString()||mesh.subMeshCount!=1||mr.sharedMaterials.Length!=1||
            mr.sharedMaterial.mainTexture.width!=27)throw new Exception("appearance "+form);
        Record("PASS "+mesh.name+" triangles "+mesh.vertexCount/3);
        return mesh;
    }
    static void Portrait(Transform actor,Vector3[] neutral,string id){
        var go=new GameObject("Model view"){layer=28};
        var copy=Instantiate(actor.GetComponent<MeshFilter>().sharedMesh);
        if(neutral!=null)copy.vertices=neutral;
        copy.RecalculateNormals();
        go.AddComponent<MeshFilter>().sharedMesh=copy;
        go.AddComponent<MeshRenderer>().sharedMaterial=actor.GetComponent<MeshRenderer>().sharedMaterial;
        var cam=new GameObject("Portrait").AddComponent<Camera>();cam.enabled=false;
        cam.cullingMask=1<<28;cam.orthographic=true;cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color32(41,45,47,255);cam.nearClipPlane=.05f;cam.farClipPlane=6;
        void Frame(float yaw,float height,float width,int w,int h,string label){
            go.transform.rotation=Quaternion.Euler(0,yaw,0);
            go.transform.position=-go.transform.TransformVector(.202f,0,-.012f);
            cam.transform.position=new Vector3(0,height,-2.35f);cam.orthographicSize=width*.5f*h/w;
            var prev=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
            cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(probeDir,id+"-"+label+".png"),tex.EncodeToPNG());
            cam.targetTexture=null;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);Destroy(tex);
        }
        Frame(-106,1.578f,.83f,1280,1280,"head");
        Frame(-69,1.578f,.83f,1024,1024,"three");
        Frame(-90,1.57f,.83f,880,880,"front");
        Frame(-7,1.57f,.83f,880,880,"side");
        Frame(-119,.976f,1.12f,1008,1920,"full");
        Frame(-137,.976f,1.12f,1008,1920,"turn");
        Frame(-45,.976f,1.12f,1008,1920,"off");
        Frame(123,.976f,1.12f,784,1494,"back");
        go.SetActive(false);Destroy(go);Destroy(copy);Destroy(cam.gameObject);
        Record("rendered "+id);
    }
    IEnumerator ProbeRun(){
        while(LibraryDoor.IsTransitioning)yield return null;
        yield return null;yield return null;
        taskUntil=noticeUntil=0;
        Record("Entered "+Room);
        if(Room==Hall){SceneManager.LoadScene(Arcade);yield break;}
        void View(Vector3 pos,Vector3 target,float angle){
            walker.enabled=false;eye.nearClipPlane=.02f;eye.fieldOfView=angle;
            transform.position=pos;transform.LookAt(target);taskUntil=noticeUntil=0;
        }
        if(Room==Chamber){
            story.S.currentChapter=2;story.S.currentQuest="invest2";SyncStops();
            CheckForm(visitor,YahooForm.Yahoo07Action);
            View(new Vector3(.68f,1.47f,-3.85f),visitor.position+new Vector3(0,1.32f,.16f),55);
            yield return new WaitForSecondsRealtime(1.1f);
            if(!visitor.gameObject.activeInHierarchy||!slipInHand.gameObject.activeInHierarchy||armAngle<10)throw new Exception("paper");
            yield return Shot("paper");
            Record("PASS Y-07 in chamber, paper active and arm at "+armAngle+" degrees");
            Record("DONE");Application.Quit();yield break;
        }
        story.S.currentQuest="invest1";story.S.currentChapter=1;
        story.S.sawPassage=true;story.S.workStatus="working";SyncStops();
        CheckForm(workmate,YahooForm.Yahoo07Idle);
        CheckForm(worker,YahooForm.Yahoo09Action);
        CheckForm(returning,YahooForm.Yahoo15Idle);
        if(yahooSource.GetComponent<MeshFilter>().sharedMesh.subMeshCount!=24)throw new Exception("shared prototype");
        Record("PASS unmodified template");
        Portrait(workmate,null,"07");Portrait(worker,restPose,"09");Portrait(returning,null,"15");
        // Optional relaxed reference pose for the GLB model sheet only.
        var path=Path.Combine(probeDir,"Yahoo09Idle.bytes");
        if(File.Exists(path)){
            using var r=new BinaryReader(File.OpenRead(path));
            if(r.ReadUInt32()!=0x31484159||r.ReadByte()!=27||r.ReadInt32()*3!=restPose.Length)
                throw new Exception("neutral reference mismatch");
            r.ReadBytes(27*3);
            var idle=new Vector3[restPose.Length];
            for(int k=0;k<idle.Length;k++){
                if(k%3==0)r.ReadUInt16();
                idle[k]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            }
            Portrait(worker,idle,"09idle");
        }
        View(new Vector3(-10.42f,1.56f,22.52f),workmate.position+new Vector3(.1f,1.36f,.12f),49);
        yield return Shot("cart");
        View(new Vector3(-2.98f,1.34f,20.10f),new Vector3(-2.21f,1.07f,21.85f),58);
        yield return new WaitForSecondsRealtime(1.2f);
        float error=0,low=100,high=-100;
        for(int i=0;i<99;i++){
            yield return new WaitForEndOfFrame();
            error=Mathf.Max(error,Vector3.Distance(wand.TransformPoint(0,WandLength,0),Palm));
            low=Mathf.Min(low,nozzle.position.z);high=Mathf.Max(high,nozzle.position.z);
            if(i==21)yield return Shot("sweep");
        }
        Record("hand error "+error+"m, sweep length "+(high-low)+"m");
        if(error>.001f||high-low<.18f)throw new Exception("vacuum");
        View(new Vector3(-1.38f,1.64f,20.76f),worker.position+new Vector3(0,1.34f,-.02f),42);
        yield return Shot("wrist");
        View(new Vector3(14.6f,1.38f,30.75f),new Vector3(15.56f,1.22f,33.04f),46);
        yield return new WaitForSecondsRealtime(1.97f);
        yield return Shot("gate");
        View(new Vector3(16.22f,1.53f,31.97f),returning.position+new Vector3(0,1.39f,.12f),52);
        yield return Shot("turn");
        Record("gate time "+gateTime);
        SceneManager.LoadScene(Chamber);
    }
}
