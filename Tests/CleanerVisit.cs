using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
public sealed partial class GalleryReader {
    static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","probe34"));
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
    IEnumerator ProbeRun(){
        Record("Entered "+Room+" transition "+LibraryDoor.IsTransitioning);while(LibraryDoor.IsTransitioning)yield return null;
        yield return null;yield return null;
        void CheckPlate(Mesh mesh){
            if(mesh.vertexCount!=8244||mesh.GetIndexCount(1)!=10404||mesh.subMeshCount!=5)throw new Exception("legacy mesh "+mesh.name+" "+mesh.vertexCount);
            var vertices=mesh.vertices;
            var tally=new int[9];
            for(int i=56+1036;i<56+1036+1400;i++){
                Vector3 q=vertices[i]-new Vector3(.01724997f,.2f,-.105f);
                if(Mathf.Abs(q.y)>.017f||Mathf.Abs(q.x)>.18f||Mathf.Abs(q.z)>.0012f)throw new Exception("outside plate");
                for(int j=0;j<9;j++)if(Mathf.Abs(q.x-((j/3-1)*.124f+(j%3-1)*.037f))<.016f)tally[j]++;
            }
            foreach(int n in tally)if(n<65)throw new Exception("missing sign");
            Record("PASS 9 raised signs on "+Room+" "+mesh.name+" "+string.Join("/",tally));
        }
        IEnumerator Detail(Transform body,string id,Vector3 offset,float angle){
            var pose=transform.position;var rot=transform.rotation;
            float fov=eye.fieldOfView,near=eye.nearClipPlane;
            walker.enabled=false;taskUntil=noticeUntil=0;
            eye.nearClipPlane=.012f;eye.fieldOfView=angle;
            transform.position=body.TransformPoint(offset);
            transform.LookAt(body.TransformPoint(.01725f,.20f,-.105f));
            yield return Shot(id);
            transform.SetPositionAndRotation(pose,rot);
            eye.nearClipPlane=near;eye.fieldOfView=fov;walker.enabled=true;
        }
        if(Room==Hall){
            foreach(var id in new[]{"02","03"}){
                var obj=GameObject.Find("复古筒式吸尘器 · 马蹄桌 · "+id);
                if(!obj)throw new Exception("missing props "+id);
                var visible=Array.FindAll(obj.GetComponentsInChildren<MeshRenderer>(),r=>r.enabled);
                Record("Table "+id+" "+obj.transform.position+" "+obj.transform.lossyScale+" slots "+obj.GetComponent<MeshRenderer>().sharedMaterials.Length);
                if(visible.Length!=1||visible[0].sharedMaterials.Length!=5)throw new Exception("visible renderers "+visible.Length);
                CheckPlate(visible[0].GetComponent<MeshFilter>().sharedMesh);
                yield return Detail(obj.transform,"table"+id,new Vector3(-.16f,.335f,-.927f),34);
                if(id=="02")yield return Detail(obj.transform,"detail",new Vector3(.01725f,.21f,-.541f),35);
            }
            SceneManager.LoadScene(Arcade);yield break;
        }
        if(Room!=Arcade) yield break;
        taskUntil=noticeUntil=0;
        story.S.currentQuest="invest2";story.S.currentChapter=2;
        story.S.sawPassage=false;story.RefreshGallery();SyncStops();
        void View(float x,float z,Vector3 target){
            if(!walker.TryPlace(new Vector3(x,1.62f,z),Quaternion.identity))throw new Exception("position "+x+" "+z);
            walker.FacePoint(target);UpdateFocus();
        }
        void Pick(string key){
            int index=story.Options.FindIndex(q=>q.to==key);
            if(index<0)throw new Exception("no "+key+" in "+story.Id);
            Advance(index);
        }
        var m=canister.GetComponent<MeshFilter>().sharedMesh;
        if(m.vertexCount!=8244||m.triangles.Length!=12816||m.subMeshCount!=5||GameObject.Find("集尘筒")||motor.transform!=canister)throw new Exception("geometry "+m.vertexCount+" "+m.triangles.Length);
        Record("PASS original library mesh "+m.vertexCount+" vertices / "+m.triangles.Length/3+" triangles / 5 finishes. Motor located on canister");
        CheckPlate(m);
        var wide=new Vector3(-2.52f,.83f,21.81f);
        View(-1.03f,19.64f,wide);
        yield return new WaitForSecondsRealtime(1.1f);yield return Shot("yield");
        while(corridor.Passing<4.1f)yield return null;
        yield return Shot("pass");
        while(!story.S.sawPassage)yield return null;
        Record("PASS passage and right of way");
        yield return new WaitForSecondsRealtime(.9f);
        float low=100,high=-100,err=0;
        for(int n=0;n<122;n++){
            yield return new WaitForEndOfFrame();
            low=Mathf.Min(low,nozzle.position.z); high=Mathf.Max(high,nozzle.position.z);
            err=Mathf.Max(err,Vector3.Distance(wand.TransformPoint(0,WandLength,0),Palm));
            if(Mathf.Abs(nozzle.position.y-JointHeight)>.0001f||Vector3.Distance(wand.position,nozzle.position)>.0001f||hose.mesh.bounds.min.y<-.001f)throw new Exception("off floor");
            if(n==0||n==55)yield return Shot("wide"+n);
        }
        Record("Stroke "+low+" - "+high+" max hand error "+err+" motor "+motor.volume);
        if(err>.001f||high-low<.18f||motor.volume<.1f)throw new Exception("sweep");
        View(-.49f,20.83f,wide);yield return Shot("side");
        View(-2.88f,20.10f,new Vector3(-2.69f,.62f,21.87f));yield return Shot("front");
        View(-3.54f,20.63f,new Vector3(-2.79f,.25f,21.68f));yield return Shot("canister");
        View(-.49f,20.83f,At("y09").pos);
        if(point?.key!="y09"||StopKey(point)!=KeyCode.X)throw new Exception("worker focus");
        UseStop(point);
        yield return new WaitForSecondsRealtime(.75f);
        if(dock!=1||motor.volume>.001f)throw new Exception("dock");
        Pick("vacuum");if(story.Id!="vacuum")throw new Exception("label");
        yield return Shot("label");
        Pick("");Record("PASS X, stow wand, stop motor, read equipment label and return");
        story.Inspect("E06");story.Close();UpdateFocus();
        UseStop(At("y09"));Pick("show");
        yield return new WaitForSecondsRealtime(1f);
        if(!drawing.gameObject.activeSelf||!KeepView)throw new Exception("paper");
        yield return Shot("draw");
        yield return new WaitForSecondsRealtime(1.35f);
        if(dock<.999f||drawing.gameObject.activeSelf||motor.volume>.001f)throw new Exception("point");
        while(LockedBeat)yield return null;yield return Shot("point");Pick("");
        if(!story.S.showedDrawing||story.S.hint!="board")throw new Exception("story");
        Record("PASS Y-09 receives drawing and points to register");
        void Walk(float x,float z){
            for(int i=0;i<130;i++)if(walker.WalkTowards(new Vector2(x,z),.05f))return;
            throw new Exception("obstruction at "+transform.position+" toward "+x+" "+z);
        }
        if(!StoryBlocks(new Vector2(-2.85f,21.41f),new Vector2(-2.85f,21.57f),0))throw new Exception("sled");
        Walk(-.49f,21.36f);Walk(-6.01f,21.36f);
        Record("PASS solid canister and walk past cleaner");
        walker.FacePoint(At("E09").pos);UpdateFocus();
        if(point?.key!="E09")throw new Exception("roster");
        UseStop(point);Pick("");
        Walk(-4.75f,21.36f);Walk(-4.75f,22.14f);Walk(-3.44f,22.14f);
        walker.FacePoint(At("E10").pos);UpdateFocus();
        if(point?.key!="E10")throw new Exception("receipt");
        yield return new WaitForSecondsRealtime(1.95f);
        Record("PASS roster and receipt accessible");
        yield return Detail(canister,"westPlate",new Vector3(-.046f,.272f,-.646f),33);
        yield return Detail(canister,"west",new Vector3(-.33f,.48f,-1.003f),34);
        Record("CLEANER TEST COMPLETE");
        Application.Quit();
    }
}
