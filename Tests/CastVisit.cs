using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
public sealed partial class GalleryReader {
    static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","probe37"));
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
        taskUntil=noticeUntil=0;
        void View(float x,float z,Vector3 target){
            if(!walker.TryPlace(new Vector3(x,1.62f,z),Quaternion.identity))throw new Exception("placement "+x+" "+z);
            walker.FacePoint(target);UpdateFocus();
            Record(Room+" "+transform.position+" "+point?.key);
        }
        void Check(Transform root,Role role){
            var part=root.Find(role.ToString());
            var m=part.GetComponent<MeshRenderer>();
            if(!m||m.sharedMaterial.name!=role.ToString()||m.sharedMaterial.shader.name!="Rotunda/Gallery furnishings")throw new Exception("coat "+role);
            if(Mathf.Abs(m.bounds.min.y-.001f)>.012f)throw new Exception("height "+role+" "+m.bounds);
            float height=(role==Role.Clerk||role==Role.Traveller)?2.16f:1.92f;
            if(Mathf.Abs(m.bounds.size.y-height)>.004f)throw new Exception("model size "+role);
            if(role==Role.Host&&(m.sharedMaterials.Length!=2||m.sharedMaterials[1].mainTexture.width<256))throw new Exception("tweed");
            Record("PASS "+role+" "+m.bounds);
        }
        if(Room==Hall){
            Check(attendant,Role.Host);
            View(0,2.85f,attendant.position+Vector3.up*1.04f);yield return Shot("library");
            SceneManager.LoadScene(Arcade);yield break;
        }
        if(Room==Chamber){
            if(members.Length!=13)throw new Exception("table");
            View(1.17f,-5.27f,Vector3.up*1.4f);yield return Shot("council");
            Record("PASS council 13, DONE");Application.Quit();yield break;
        }
        var host=GameObject.Find("主人马").transform;
        Check(host,Role.Host);Check(attendant,Role.Clerk);Check(passer,Role.Traveller);Check(gateManager,Role.Supervisor);
        View(.85f,7.26f,host.position+Vector3.up*.97f);yield return Shot("host");
        View(1.12f,7.83f,host.position+Vector3.up*1.02f);yield return Shot("tweed");
        View(-.66f,7.65f,At("host").pos);
        if(point?.key!="host" || StopKey(point)!=KeyCode.X)throw new Exception("host hint");
        Record("PASS host X");
        story.S.currentQuest="invest1";story.S.currentChapter=1;story.S.sawPassage=false;
        story.RefreshGallery();SyncStops();
        foreach(var actor in new[]{worker,workmate,returning}){
            if((actor.lossyScale-Vector3.one*.82f).sqrMagnitude>.00001f||Mathf.Abs(actor.position.y)>.003f)
                throw new Exception("Yahoo scale or ground "+actor.name);
            Record("PASS "+actor.name+" scale "+actor.lossyScale);
        }
        if(Mathf.Abs(walker.ViewEyeHeight-.8f)>.001f)throw new Exception("standing view");
        foreach(string key in new[]{"E02","E03","E09"}){
            var book=displays[key];
            if(book.activeSelf!=(key!="E09")||book.GetComponent<Collider>()||posts.Contains(book.transform)||
               book.GetComponent<MeshRenderer>().sharedMaterial!=BookCloth()||book.transform.position!=At(key).pos)
                throw new Exception("binding "+key);
        }
        View(.26f,23.15f,At("E03").pos);
        if(point?.key!="E03")throw new Exception("weight");
        yield return Shot("weight");
        View(-.23f,23.78f,new Vector3(1.31f,.78f,24.53f));yield return Shot("old-stand");
        var gear=displays["E04"];
        var wheel=gear.transform.Find("缺齿传动轮");
        if(!gear.activeInHierarchy||posts.Contains(gear.transform)||gear.transform.Find("面板")||
           !wheel||wheel.GetComponent<MeshRenderer>().sharedMaterial!=BookCloth())throw new Exception("gear");
        float min=999;
        foreach(var v in wheel.GetComponent<MeshFilter>().sharedMesh.vertices)min=Mathf.Min(min,wheel.TransformPoint(v).y);
        if(Mathf.Abs(min)>.0005f)throw new Exception("ground "+min);
        var target=At("E04").pos;
        View(-6.83f,21.04f,target+Vector3.up*.21f);yield return Shot("alcove");
        View(-7.82f,20.61f,target);yield return Shot("gear");
        if(point?.key!="E04"||StopKey(point)!=KeyCode.Y)throw new Exception("Y target");
        UseStop(point);yield return Shot("evidence");
        if(!story.Has("E04"))throw new Exception("evidence");
        FinishPanel();taskUntil=noticeUntil=0;
        Record("PASS grounded white gear, no stand or post, Y dispatch to evidence log");
        View(-.13f,21.62f,At("clerk").pos);yield return Shot("office");
        View(-1.10f,22.32f,At("clerk").pos);yield return Shot("clerk");
        View(-1.03f,19.64f,new Vector3(-2.52f,.83f,21.81f));
        while(corridor.Passing<3.5f)yield return null;
        View(-1.18f,19.68f,passer.position+Vector3.up);yield return Shot("traveller");
        var manager=gateManager.position+Vector3.up;
        View(15.30f,35.45f,manager);
        yield return new WaitForSecondsRealtime(1.5f);yield return Shot("supervisor");
        if(point?.key!="gate"||StopKey(point)!=KeyCode.X)throw new Exception("manager north");
        View(14.97f,34.28f,At("passSign").pos);
        if(point?.key!="passSign"||StopKey(point)!=KeyCode.Y)throw new Exception("sign north");
        View(15.15f,30.7f,At("passSign").pos);
        if(point?.key!="passSign"||StopKey(point)!=KeyCode.Y)throw new Exception("sign south");
        yield return Shot("sign");
        View(16.20f,30.0f,manager);
        yield return new WaitForSecondsRealtime(1.5f);yield return Shot("gate");
        if(point?.key!="gate"||StopKey(point)!=KeyCode.X)throw new Exception("manager south");
        Record("PASS gate X and passSign Y from both sides");
        View(15.27f,35.27f,manager);
        yield return new WaitForSecondsRealtime(1.8f);yield return Shot("supervisor2");
        story.S.currentQuest="invest2";story.S.currentChapter=2;
        story.RefreshGallery();SyncStops();
        if(gear.activeSelf||CanUse("E04")||displays["E02"].activeSelf||displays["E03"].activeSelf||
           !displays["E09"].activeSelf)throw new Exception("stale evidence");
        Record("PASS second case clears gear");
        SceneManager.LoadScene(Chamber);
    }
}
