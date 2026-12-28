using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
public sealed partial class GalleryReader {
    static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","presscheck"));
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
    public class TripObserver:MonoBehaviour{
        void Update(){if(Time.realtimeSinceStartup>100){Record("TIMEOUT");Application.Quit();}}
    }
    // Exercise the real IMGUI handler at projected pixel coordinates in a
    // private save. No OS pointer or input state is changed by this fixture.
    public sealed class ClickFixture:MonoBehaviour{
        internal GalleryReader reader;
        internal Vector2 pixel;
        internal bool pending;
        void OnGUI(){
            if(!pending||Event.current.type!=EventType.Layout)return;
            pending=false;
            var prior=Event.current;
            try{
                Event.current=new Event{type=EventType.MouseDown,button=0,mousePosition=pixel};
                reader.PaintPanel();
            }finally{Event.current=prior;}
        }
    }
    IEnumerator ModelClick(Vector2 centre){
        var fixture=gameObject.GetComponent<ClickFixture>()??gameObject.AddComponent<ClickFixture>();
        fixture.reader=this;
        fixture.pixel=centre*DesignScale+new Vector2(Screen.width,Screen.height)*.5f;
        fixture.pending=true;
        while(fixture.pending)yield return null;
    }
    void BeginProbe(){StartCoroutine(ProbeRun());}
    void Require(bool ok,string label){
        if(!ok)throw new Exception(label);
        Record("PASS "+label);
    }
    void Into(string key){
        int j=story.Options.FindIndex(row=>row.to==key);
        if(j<0)throw new Exception(story.Id+" -> "+key);
        Advance(j);
    }
    static int stage;
    IEnumerator ProbeRun(){
        while(LibraryDoor.IsTransitioning)yield return null;
        yield return null;yield return null;
        taskUntil=noticeUntil=0;
        if(Room==Hall){SceneManager.LoadScene(Arcade);yield break;}
        if(Room==Arcade){
            if(stage==1){
                Require(spare.gameObject.activeSelf&&workmate.gameObject.activeSelf&&story.StationNode=="stationReview","deferred station has two brushes and worker after reload");
                walker.TryPlace(new Vector3(-9.91f,1.62f,20.91f),Quaternion.identity);walker.FacePoint(cart.position+Vector3.up*.60f);
                yield return Shot("Return");
                Record("INSTRUMENTS COMPLETE");
                Application.Quit();yield break;
            }
            story.S.currentChapter=1;story.S.verdict=-1;story.RefreshGallery();SyncStops();
            Require(tool.gameObject.activeSelf&&!spare.gameObject.activeSelf&&workmate.gameObject.activeSelf,"single brush at work");
            Require(StoryBlocks(new Vector2(-10,21.9f),new Vector2(-10,22.23f),0),"chassis collision");
            Require(walker.TryPlace(new Vector3(-9.85f,1.62f,21.5f),Quaternion.identity),"reach station");
            walker.FacePoint(At("station").pos);UpdateFocus();
            Require(point?.key=="station"&&StopKey(point)==KeyCode.Y,"Y for trolley");
            UseStop(point);Require(story.Id=="stationBusy","station text");FinishPanel();
            taskUntil=noticeUntil=0;
            walker.TryPlace(new Vector3(-9.8f,1.62f,20.86f),Quaternion.identity);
            walker.FacePoint(cart.position+new Vector3(.19f,.62f,0));
            yield return Shot("Cart");
            walker.enabled=false;
            transform.position=cart.position+new Vector3(-.41f,.75f,-1.82f);
            transform.LookAt(cart.position+new Vector3(.025f,.53f,0));eye.fieldOfView=42;
            yield return Shot("Chassis");
            var alternate=Group("备用银色涂装",cart.position);
            InstrumentModel.Load(alternate,CastFile("OrbitalSilver.glb"),owned);
            alternate.Find("Spare").gameObject.SetActive(false);
            cart.Find("Chassis").gameObject.SetActive(false);
            tool.gameObject.SetActive(false);
            yield return Shot("Silver");
            alternate.gameObject.SetActive(false);
            cart.Find("Chassis").gameObject.SetActive(true);
            tool.gameObject.SetActive(true);
            foreach(int state in new[]{0,1,2}){
                story.S.verdict=state;story.RefreshGallery();SyncStops();
                Require(spare.gameObject.activeSelf==(state==1)&&workmate.gameObject.activeSelf==(state==1),"post-verdict station "+state);
            }
            story.S.verdict=-1;story.S.currentChapter=2;story.S.currentQuest="invest2";
            story.RefreshGallery();SyncStops();
            Require(!workmate.gameObject.activeSelf&&!spare.gameObject.activeSelf,"absent during hearing");
            foreach(string k in new[]{"E07","E10","E06","E08","E09"})story.Collect(k);
            SceneManager.LoadScene(Chamber);yield break;
        }
        if(Room!=Chamber)yield break;
        Require(walker.TryPlace(new Vector3(0,1.62f,-7.31f),Quaternion.identity),"chamber approach");
        walker.FacePoint(At("desk").pos);UpdateFocus();
        Require(point?.key=="desk","desk focus");
        UseStop(point);Into("file");
        var original=transform.position;var rot=transform.rotation;float fov=eye.fieldOfView;
        Into("opinion");
        Require(atPress&&cursorIndex==-1,"no preselected verdict");
        yield return Shot("Press");
        Require(lens.enabled&&lens.SplitView,"clear controls beside frosted choices");
        for(int i=0;i<3;i++){
            var pointer=PressPoint(voteRest[i]+Vector3.up*.037f);
            Require(CapContains(i,pointer)&&!CapContains((i+1)%3,pointer),"separate hit area "+i+" "+pointer);
            yield return null;
            yield return ModelClick(pointer);
            Require(story.Id!="opinion"&&story.DraftIndex==i,"mouse event on physical key "+i);
            yield return new WaitForSecondsRealtime(.46f);
            Require(Mathf.Abs(needleAngle-(i-1)*50)<.05f&&voteKeys[i].localPosition.y<voteRest[i].y-.02f,"key stroke and needle "+i);
            if(i==1)Require(story.Id=="uncertain","defence depends on filed receipt");
            if(i==2)yield return Shot("Draft");
            Into("sign");
            SelectOption(0,KeyCode.A);TickSigning(true,true,signTime+.72f);TickSigning(false,true,signTime+.73f);
            Require(signKey==KeyCode.None&&story.S.verdict<0,"release does not sign "+i);
            BackPanel();
        }
        BackPanel();
        Require(!atPress&&transform.position==original&&Quaternion.Angle(transform.rotation,rot)<.1f&&eye.fieldOfView==fov,"walk camera restored at file");
        yield return Shot("File");
        Require(lens.enabled&&!lens.SplitView,"return to full document lens");
        Into("rebuke");Into("objection");Into("clarify");Into("file");
        foreach(string k in new[]{"E09","E08","E06"})story.S.hearingExhibits.Add(k);
        Into("opinion");
        yield return Shot("Ready");
        Into("defend");
        yield return new WaitForSecondsRealtime(.42f);
        yield return Shot("Defence");
        Into("sign");
        yield return Shot("Sign");
        Require(lens.enabled&&lens.SplitView,"signature uses the same split view");
        walker.enabled=false;
        var centre=PressPoint(sealRest+Vector3.up*.059f);
        yield return ModelClick(centre);
        Require(signKey==KeyCode.Mouse0&&sealFromModel,"mouse event arms seal");
        Require(StillPressing(centre)&&!StillPressing(Vector2.one*500),"projected seal "+centre);
        TickSigning(true,false,signTime+.81f);
        Require(signKey==KeyCode.None&&story.S.verdict<0,"dragging out cancels");
        SelectOption(0,KeyCode.A);signTime=Time.unscaledTime-.27f;
        yield return Shot("Holding");
        TickSigning(true,true,signTime+.81f);
        Require(story.S.verdict==1&&story.S.signedExhibits.Contains("E10"),"seal commits filed defence");
        yield return Shot("Sealed");
        Require(sealLamps.All(r=>r.sharedMaterial==litPearl),"all eight lamps lit");
        Require(voteKeys[1].localPosition.y<voteRest[1].y-.02f,"sealed key retained");
        Into("lift");Into("");
        Require(!atPress&&transform.position==original,"release camera for witness");
        taskUntil=noticeUntil=0;
        transform.position=pressRoot.position+new Vector3(.11f,.73f,-.67f);
        transform.LookAt(pressRoot.position+Vector3.up*.075f);eye.fieldOfView=35;
        yield return Shot("Detail");
        string saved=story.S.signedCaseRecord;
        story=null;LoadStory();
        Require(story.S.signedCaseRecord==saved&&story.S.verdict==1,"record survives reload");
        stage=1;SceneManager.LoadScene(Arcade);
    }
}
