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
    public class TripObserver:MonoBehaviour{
        bool done;
        void Update(){
            if(Time.realtimeSinceStartup>106){Record("TIMEOUT");Application.Quit();}
            if(!done&&SceneManager.GetActiveScene().name==SkyLift.SceneName){
                var lift=FindAnyObjectByType<SkyLift>();
                if(lift){done=true;StartCoroutine(Lights(lift));}
            }
        }
        IEnumerator Lights(SkyLift lift){
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot("Ride");
            var view=lift.view;
            Record("indicator "+lift.lit.GetFloat("_Lamp"));
            lift.enabled=false;
            view.transform.position=lift.transform.position+new Vector3(0,1.12f,1.15f);
            view.fieldOfView=84;
            view.transform.LookAt(lift.transform.position+new Vector3(0,2.85f,0));
            yield return Shot("Cabin");
            view.transform.LookAt(lift.transform.position+new Vector3(1.85f,2.5f,-.9f));
            yield return Shot("Wall");
            for(int i=0;i<3;i++){
                lift.ProbeCity(i);
                Verify(Shader.GetGlobalVector("_Vista")==SkyLift.Lighting((SkyLift.CityLook)i),"window and skyline "+i);
                yield return Shot("City"+i);
            }
            Record("HALL COMPLETE");Application.Quit();
        }
    }
    void BeginProbe(){StartCoroutine(ProbeRun());}
    static void Verify(bool ok,string name){Record((ok?"PASS ":"FAIL ")+name);}
    IEnumerator ProbeRun(){
        while(LibraryDoor.IsTransitioning)yield return null;
        yield return null;yield return null;
        taskUntil=0;noticeUntil=0;
        void View(Vector3 from,Vector3 target,float fov=56){
            walker.enabled=false;taskUntil=noticeUntil=0;
            eye.fieldOfView=fov;transform.position=from;transform.LookAt(target);
        }
        void Stage(string key){
            story.S.currentChapter=story.Quests[key].chapter;story.S.currentQuest=key;
            SyncStops();
            Verify((int)SkyLift.NextLook==Mathf.Clamp(story.S.currentChapter-1,0,2),"city "+key+" "+SkyLift.NextLook);
        }
        if(Room==Hall||Room==Arcade){
            var d=Array.Find(FindObjectsByType<LibraryDoor>(),item=>!item.IsPanelDoor);
            int count=0;float volume=0;
            foreach(Transform child in d.transform)if(child.name.StartsWith("旧银珠串")&&child.gameObject.activeSelf){
                count++;volume+=child.GetComponent<MeshFilter>().sharedMesh.vertexCount;
            }
            Record(Room+" strands "+count+" vertices "+volume+" sill "+d.transform.Find("拱门门槛").localScale.x);
            Verify(count==27,Room+" strand count");
            View(d.transform.TransformPoint(new Vector3(0,.8f,3.25f)),d.transform.TransformPoint(new Vector3(0,1.03f,0)));
            yield return Shot(Room==Hall?"Dome":"Gallery");
            walker.enabled=true;
        }
        if(Room==Hall){
            int n=0;string before=story.Stage;
            View(new Vector3(-6.42f,5.94f,0),new Vector3(0,6.31f,0),68);
            int a=0;
            foreach(var stage in new[]{"welcome","invest2","notice","hearing3"}){
                Stage(stage);Verify(FindAnyObjectByType<LibraryWeather>().Mode==a,"library "+a);
                yield return Shot("Library"+a++);
            }
            Stage(before);walker.enabled=true;
            foreach(var p in stops){
                if(string.IsNullOrEmpty(p.prop))continue;
                Vector3 inward=-Vector3.ProjectOnPlane(p.pos,Vector3.up).normalized;
                bool hit=false;
                foreach(float radius in new[]{1.38f,1.7f,1.05f,.8f,1.95f}) {
                    foreach(float theta in new[]{0,30,-30,60,-60,90,-90,120,-120,150,-150,180}){
                        var dest=Vector3.ProjectOnPlane(p.pos,Vector3.up)+Vector3.up*1.62f+Quaternion.Euler(0,theta,0)*inward*radius;
                        if(!walker.TryPlace(dest,Quaternion.identity)||walker.FloorHeight>.23f)continue;
                        walker.FacePoint(p.pos);UpdateFocus();
                        if(point==p){hit=true;break;}
                    }
                    if(hit)break;
                }
                Verify(hit,p.key+" "+p.pos+" from "+transform.position+" focus "+point?.key);
                if(!hit)continue;
                bool sample=p.key=="glass0"||p.key=="globeSE"||p.key=="cups3"||p.key=="switch4"||p.key=="vacuum1";
                if(sample){taskUntil=noticeUntil=0;yield return Shot(p.key);}
                Vector3 from=transform.position;float angle=eye.fieldOfView;
                UseStop(p);
                Verify(story.Id==p.key&&story.Body.Length>12&&StopKey(p)==KeyCode.Y,"open "+p.key);
                yield return Shot(p.key+"Text");
                Advance(0);Verify(!StoryOpen&&story.Stage==before&&transform.position==from&&Mathf.Approximately(eye.fieldOfView,angle),"return "+p.key);n++;
            }
            Verify(n==21,"read all 21 props");
            Verify(!southDoor.gameObject.activeSelf&&!CanUse("exit"),"exit off before leave");
            story.S.currentQuest="leave";SyncStops();
            Verify(southDoor.gameObject.activeSelf&&CanUse("exit"),"exit with sign on leave");
            View(new Vector3(0,.8f,-4.46f),At("exit").pos);
            yield return Shot("Exit");
            story.S.currentQuest=before;SyncStops();yield return Shot("NoExit");
            ReadDocument("L02");yield return Shot("Slip");FinishPanel();
            SceneManager.LoadScene(Arcade);yield break;
        }
        if(Room==Arcade){
            View(new Vector3(0,1.28f,5.5f),new Vector3(0,1.67f,31),67);
            int a=0;
            foreach(var stage in new[]{"invest1","invest2","hearing3"}){
                Stage(stage);Verify(FindAnyObjectByType<GalleryAtmosphere>().Mode==a,"gallery "+a);
                yield return Shot("Arcade"+a++);
            }
            Stage("invest1");
            foreach(var f in FindObjectsByType<MeshFilter>()){
                if(!f.name.StartsWith("圆几 · ",StringComparison.Ordinal))continue;
                var b=f.GetComponent<MeshRenderer>().bounds;
                var pos=new Vector3(b.center.x,.62f,b.center.z);
                Record(f.name+" table "+b);
                var side=pos.x< -8?Vector3.right:pos.x>30?Vector3.left:Vector3.back;
                View(pos+side*1.73f+Vector3.up*.18f,pos,49);
                yield return Shot(pos.x< -8?"SilverWest":pos.x>30?"SilverEast":"SilverNorth");
            }
            SceneManager.LoadScene(Chamber);yield break;
        }
        if(Room!=Chamber)yield break;
        View(new Vector3(0,2.06f,-9.4f),new Vector3(0,1.85f,2.5f),58);
        int frame=0;
        foreach(var stage in new[]{"invest1","invest2","hearing3"}){
            Stage(stage);
            Verify(appliedLook==frame&&skyPaint.Count>0,"chamber "+frame+" sky pieces "+skyPaint.Count);
            yield return Shot("Chamber"+frame++);
        }
        Stage("invest2");walker.enabled=true;
        Verify(visitor.gameObject.activeSelf&&visitor.position==TableCentre,"Y-07 at table centre");
        yield return new WaitForSecondsRealtime(.55f);
        foreach(float distance in new[]{6.8f,5.45f,4.94f}){
            Verify(walker.TryPlace(new Vector3(0,1.62f,-distance),Quaternion.identity),"aisle "+distance);
            walker.FacePoint(At("desk").pos);UpdateFocus();Verify(point?.key=="desk","desk at "+distance+" "+point?.key);
            walker.FacePoint(At("y07").pos);UpdateFocus();Verify(point?.key=="y07","Y-07 at "+distance+" "+point?.key);
        }
        yield return new WaitForSecondsRealtime(.55f);yield return Shot("Sight");
        UseStop(At("y07"));yield return new WaitForSecondsRealtime(.45f);
        yield return Shot("Question");FinishPanel();
        View(new Vector3(.64f,2.7f,-5.8f),TableCentre+Vector3.up*.61f,39);
        yield return Shot("Trial");
        View(new Vector3(0,1.72f,-5.50f),TableCentre+Vector3.up*.7f,35);
        yield return Shot("Witness");
        walker.enabled=true;
        story.S.currentQuest="hearing3";story.S.currentChapter=3;story.S.verdict=1;SyncStops();
        walker.TryPlace(new Vector3(0,1.62f,-5.22f),Quaternion.identity);walker.FacePoint(At("desk").pos);
        var aisle=transform.position;
        UseStop(At("desk"));
        Verify(onTable&&!visitor.gameObject.activeSelf&&Vector3.Distance(transform.position,TableCentre+Vector3.up*walker.ViewEyeHeight)<.001f,"Gulliver at same centre");
        yield return Shot("Residency");
        FinishPanel();
        Verify(!onTable&&Vector3.Distance(aisle,transform.position)<.001f,"return to aisle");
        SceneManager.LoadScene(SkyLift.SceneName);
    }
}

public sealed partial class SkyLift {
    internal void ProbeCity(int act){
        Choose(act+1);ThisRide=NextLook;
        place=new Vector2(0,-1.26f);yaw=-5;pitch=9;
        Pose(.52f,1);
    }
}
