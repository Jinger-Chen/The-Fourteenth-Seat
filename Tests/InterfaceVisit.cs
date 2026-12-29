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
        Application.logMessageReceived+=(s,bt,t)=>{if(t==LogType.Exception||t==LogType.Error){Record(s+"\n"+bt);Application.Quit();}};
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
    // Feed a Unity GUI event at the rendered location. This checks scaling and
    // hit testing independently of the system cursor or a captured camera.
    Vector2? hoverPoint;
    partial void ReplayPointer(ref Vector2 point,ref bool focused){
        if(!hoverPoint.HasValue||Event.current.type!=EventType.Repaint)return;
        point=hoverPoint.Value;focused=true;
    }
    static Action clickInReader;
    IEnumerator ClickReader(Vector2 location){
        bool consumed=false;
        clickInReader=()=>{
            var prior=Event.current;
            try{
                Event.current=new Event {type=EventType.MouseDown,button=0,
                    mousePosition=new Vector2(Screen.width,Screen.height)*.5f+location*DesignScale};
                OnGUI();
                consumed=Event.current.type==EventType.Used;
            }finally{Event.current=prior;}
        };
        yield return new WaitForEndOfFrame();
        if(!consumed)throw new Exception("Missed reader click "+location);
    }
    public class TripObserver:MonoBehaviour {
        void OnGUI(){
            if(Event.current.type!=EventType.Repaint||clickInReader==null)return;
            var run=clickInReader;clickInReader=null;run();
        }
        void Update(){if(Time.realtimeSinceStartup>150){Record("TIMEOUT");Application.Quit();}}
    }
    void BeginProbe(){StartCoroutine(ProbeRun());}
    bool StandBy(Vector3 pos,Func<bool> test,params float[] distances){
        var flat=Vector3.ProjectOnPlane(pos,Vector3.up);
        foreach(float d in distances){
            foreach(float angle in new[]{0,25,-25,45,-45,65,-65,90,-90,135,-135,180}){
                var dest=flat+Vector3.up*1.62f-Quaternion.Euler(0,angle,0)*flat.normalized*d;
                if(!walker.TryPlace(dest,Quaternion.identity)||walker.FloorHeight>.23f)continue;
                walker.FacePoint(pos);UpdateFocus();
                if(test())return true;
            }
        }
        return false;
    }
    static void Check(bool ok,string name){
        if(!ok)throw new Exception(name);
        Record("PASS "+name);
    }
    IEnumerator ProbeRun(){
        while(LibraryDoor.IsTransitioning)yield return null;
        yield return null;yield return null;
        Environment.SetEnvironmentVariable("SEAT_CHAT_PROVIDER",null);
        Environment.SetEnvironmentVariable("SEAT_CHAT_MODEL",null);
        Environment.SetEnvironmentVariable("DEEPSEEK_API_KEY",null);
        taskUntil=noticeUntil=0;
        if(Room==Hall){
            Check(!LocalDialogue.Enabled,"no external service");
            walker.FacePoint(At("host").pos);UpdateFocus();
            OpenJournal();yield return Shot("Task");
            cursorIndex=1;yield return Shot("Controls");
            OpenRow();Check(journal&&cursorIndex==1,"reading controls keeps journal open");
            yield return ClickReader(new Vector2(-242,FooterY));
            Check(section==1,"next category");
            yield return Shot("Empty");
            yield return ClickReader(new Vector2(-483,FooterY));
            Check(section==0,"previous category");
            yield return ClickReader(new Vector2(482,FooterY));
            Check(!StoryOpen,"journal back");
            Talk("topics");yield return Shot("Topics");
            hoverPoint=new Vector2(351,FooterY);
            yield return new WaitForSecondsRealtime(.35f);
            yield return Shot("Rollover");
            Check(strokes[98].amount>.99f&&!asking,"pointer over Q expands underline without opening");
            hoverPoint=Vector2.zero;
            yield return new WaitForSecondsRealtime(.28f);
            hoverPoint=null;
            Check(strokes[98].amount<.01f,"underline retracts");
            var original=JsonUtility.ToJson(story.S);
            yield return ClickReader(new Vector2(351,FooterY));
            Check(asking,"ask footer");
            yield return Shot("Entry");
            yield return ClickReader(new Vector2(-306,42));
            Check(questionInput==VisitorQuestions.Suggest(story)&&lastQuestion=="","suggestion only fills input");
            yield return Shot("Draft");
            yield return ClickReader(new Vector2(-112,FooterY));
            Check(reply!=""&&questionInput=="","only submit sends");
            yield return Shot("Reply");
            var previous=(lastQuestion,reply,subject,source);
            string draft="我能在这里安家吗？";
            beforeSend=previous;lastQuestion=draft;source="DeepSeek";questionSentAt=Time.realtimeSinceStartup;
            cancelAnswer=new System.Threading.CancellationTokenSource();
            var token=cancelAnswer.Token;
            var fixture=new System.Threading.Tasks.TaskCompletionSource<(string,string)>();
            pendingAnswer=fixture.Task;
            yield return Shot("Waiting");
            yield return ClickReader(new Vector2(0,FooterY));
            Check(token.IsCancellationRequested&&questionInput==draft&&asking&&pendingAnswer==null&&previous==(lastQuestion,reply,subject,source),"cancel retains draft and previous exchange");
            yield return Shot("Edit");
            fixture.SetResult(("过期答复",""));
            yield return null;
            Check(reply==previous.reply,"discard late reply");
            questionInput="哦？你觉得我为什么不能留下来";SubmitQuestion();
            yield return Shot("Follow");
            source="本地案卷 · DeepSeek 等待超时";
            yield return Shot("Timeout");
            yield return ClickReader(new Vector2(244,165));Check(questionInput==lastQuestion,"edit after timeout");
            questionInput=new string('问',72);SubmitQuestion();reply=new string('答',90);
            yield return Shot("Limits");
            yield return ClickReader(new Vector2(112,FooterY));
            Check(!asking&&spoken.Count==0&&beforeSend==default&&JsonUtility.ToJson(story.S)==original,"no history or save changes");
            FinishPanel();
            foreach(var key in new[]{"readingLight1","globeSE","glass0","cups3"}){
                var p=At(key);
                Check(p!=null&&StandBy(p.pos,()=>point==p,1.38f,1.7f,1.05f,.8f,1.95f),"focus "+key);
                UseStop(p);yield return Shot(key);BackPanel();
            }
            var b=Array.Find(niches,n=>n.bookId=="DOME_12");
            Check(StandBy(b.Rest,()=>focus==b&&point==null,2.28f,2.02f,1.85f,1.4f,1.1f,2.65f,3.2f),"white volume");
            var centre=new Vector2(Screen.width,Screen.height)*.5f;
            Check(ReadAt(centre,false)&&portrait.Cover,"open cover");yield return Shot("Cover");
            Dispatch(KeyCode.RightArrow);while(!portrait.Settled)yield return null;
            yield return Shot("Spread");Dispatch(KeyCode.L);yield return Shot("SpreadEN");Dispatch(KeyCode.L);
            Back();OpenJournal();SetSection(4);
            yield return Shot("Collection");
            yield return ClickReader(new Vector2(230,FooterY));
            Check(mode==Mode.Page,"view opens selected book");Back();
            Check(journal&&section==4,"back retains page");BackPanel();
            Check(Visit(4)&&ReadAt(centre,false)&&InNews,"black computer");
            for(int i=0;i<3;i++){
                yield return ClickReader(new Vector2(122+500f*(i+.5f)/3,-298));
                Check(reportIndex==i&&sourceBook.newsId==ReportId,"news section "+i);
                yield return Shot("Report"+i);
                if(i==1){Dispatch(KeyCode.L);yield return Shot("ReportEN");Dispatch(KeyCode.L);}
            }
            hoverPoint=new Vector2(-280,0);
            yield return new WaitForSecondsRealtime(.32f);yield return Shot("PhotoHover");hoverPoint=null;
            yield return ClickReader(new Vector2(-280,0));Check(photoZoom,"click to enlarge news");
            yield return Shot("Photo");Back();Back();
            ReadDocument("L02");yield return Shot("Loft");BackPanel();
            SceneManager.LoadScene(Arcade);yield break;
        }
        if(Room==Arcade){
            story.S.currentChapter=2;story.S.currentQuest="invest2";story.S.firstCaseResolved=true;
            story.RefreshGallery();SyncStops();
            foreach(var id in new[]{"E06","E07","E08","E09","E10"})story.Collect(id);
            var clerk=At("clerk");
            walker.TryPlace(clerk.pos+new Vector3(0,0,-2),Quaternion.identity);
            walker.FacePoint(clerk.pos);UpdateFocus();
            Talk("clerk");yield return Shot("Clerk");
            BeginQuestion();questionInput="Y-07 申请过几次探视？";SubmitQuestion();yield return Shot("Requests");
            EndQuestion();FinishPanel();
            OpenJournal();SetSection(2);cursorIndex=rows.IndexOf("E10");
            yield return Shot("Evidence");
            yield return ClickReader(new Vector2(230,FooterY));
            Check(!journal&&story.Id=="@E10","view opens receipt");yield return Shot("Receipt");
            BackPanel();Check(journal&&section==2&&rows[cursorIndex]=="E10","return to receipt row");
            BackPanel();ReadDocument("E06");yield return Shot("Sketch");BackPanel();
            SceneManager.LoadScene(Chamber);yield break;
        }
        if(Room==Chamber){
            story.S.currentChapter=3;story.S.currentQuest="challenge";story.S.residencyReviewStarted=true;
            story.S.verdict=1;story.S.signedExhibits.Add("E07");story.S.signedExhibits.Add("E10");
            SyncStops();StandAtCentre();Talk("recall");yield return Shot("Counsel");
            BeginQuestion();questionInput="您为什么反对我留下？";SubmitQuestion();yield return Shot("CounselReply");
            EndQuestion();Talk("final");yield return Shot("Final");
            Screen.SetResolution(1280,720,false);
            yield return new WaitForSecondsRealtime(.7f);
            Record("compact "+Screen.width+"x"+Screen.height);
            yield return Shot("Compact");
            Screen.SetResolution(1440,900,false);
            yield return new WaitForSecondsRealtime(.7f);
            Record("INTERFACE COMPLETE");Application.Quit();
        }
    }
}
