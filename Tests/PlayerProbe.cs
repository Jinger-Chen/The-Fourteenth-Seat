using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
public sealed partial class GalleryReader {
    static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","probe121"));
    static string TraceFile=>Path.Combine(probeDir,"probe.log");
    static bool initProbe;
    static void Record(string s){File.AppendAllText(TraceFile,s+"\n");}
    static void BootProbe(){
        if(initProbe)return;initProbe=true;
        Directory.CreateDirectory(probeDir);
        File.WriteAllText(TraceFile,"Unity "+Application.unityVersion+"\n");
        Application.logMessageReceived+=(s,bt,t)=>{if(t==LogType.Exception||t==LogType.Error){Record(s+"\n"+bt);if(t==LogType.Exception)Application.Quit(9);}};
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
    static int step;
    void Traverse(string route,params float[] coords){
        var start=transform.position;
        for(int j=0;j<coords.Length;j+=2){
            var dest=new Vector2(coords[j],coords[j+1]);
            bool hit=false;
            for(int i=0;i<500;i++)if(walker.WalkTowards(dest,.05f)){hit=true;break;}
            if(!hit)throw new Exception("BLOCKED "+route+" at "+transform.position+" aiming "+dest);
        }
        Record("PASS WalkTowards "+route+" "+start+" -> "+transform.position);
    }
    void CheckAt(string key,float x,float z){
        var p=At(key);
        if(!walker.TryPlace(new Vector3(x,1.62f,z),Quaternion.identity))throw new Exception("bad placement "+key);
        walker.FacePoint(p.pos);UpdateFocus();
        Record("focus "+key+" -> "+point?.key+" at "+transform.position);
        if(point!=null&&point.key==key){
            if((key=="host"||key=="clerk"||key=="gate"||key=="y09"||key=="y07")&&StopKey(point)!=KeyCode.X)throw new Exception("X binding "+key);
            if((key.StartsWith("E")||key=="notice"||key=="passSign")&&StopKey(point)!=KeyCode.Y)throw new Exception("Y binding "+key);
            UseStop(point);
        }else throw new Exception("unexpected selection "+key);
    }
    void NextProbe(string id){
        int i=story.Options.FindIndex(o=>o.to==id);
        if(i<0)throw new Exception(story.Id+" missing option "+id);Advance(i);
    }
    void Follow(params string[] route){foreach(var k in route)NextProbe(k);}
    void Jump(string room){Record("direct load "+room);step++;SceneManager.LoadScene(room);}
    void Ride(string destination){
        LibraryDoor door=Array.Find(FindObjectsByType<LibraryDoor>(),d=>d.TargetScene==destination);
        if(!door||!walker.TryPlace(door.Approach,Quaternion.identity))throw new Exception("no door");
        walker.FacePoint(door.transform.position+Vector3.up*walker.ViewEyeHeight);
        Record("start "+(door.IsPanelDoor?"elevator":"curtain")+" -> "+destination);
        if(walker.DoorInReach!=door||!(door.IsPanelDoor?door.TryDirect(walker):door.TryEnter(walker)))throw new Exception("door out of range");
        step++;
    }
    public class TripObserver:MonoBehaviour{
        float riding;bool done;
        void Update(){
            if(Time.realtimeSinceStartup>130){Record("TIMEOUT");Application.Quit(1);return;}
            if(SceneManager.GetActiveScene().name!=SkyLift.SceneName){riding=0;done=false;return;}
            if(done)return;
            var l=FindAnyObjectByType<SkyLift>();
            if(!l||!l.Ready)return;
            riding+=Time.unscaledDeltaTime;
            if(riding>3.4f){
                done=true;Record("elevator ready, calling Skip");
                StartCoroutine(Shot(step==2?"02-cabin":"03-return"));
                l.Skip();
            }
        }
    }
    void AssertReplay(){
        if(Room!=Chamber||story.Id!="final"||!StoryOpen||!story.S.signedExhibits.Contains("E10"))
            throw new Exception("wrong replay position or lost signature");
        Record("PASS direct replay "+Room+" "+story.Id);
    }
    void BeginProbe(){StartCoroutine(ProbeRun());}
    IEnumerator ProbeRun(){
        while(LibraryDoor.IsTransitioning)yield return null;
        Record(step+" "+Room+" "+story.Stage);yield return null;yield return null;
        if(Mathf.Abs(transform.position.y-walker.FloorHeight-.80f)>.001f)throw new Exception("eye height "+transform.position);
        switch(step){
            case 0:
                yield return Shot("00-arrive");
                Show(catalog["BOOK_04"],false);Turn(1);Back();
                OpenJournal();SetSection(4);OpenRow();Back();
                if(!journal||section!=4||rows[cursorIndex]!="BOOK_04")throw new Exception("book return");
                SetSection(2);OpenRow();BackPanel();
                if(!journal||section!=2||rows[cursorIndex]!="E08")throw new Exception("document return");
                Record("PASS return from book and document");FinishPanel();
                CheckAt("host",0,2.85f);
                yield return Shot("01-welcome");BackPanel();CheckAt("host",0,2.85f);
                if(story.Id!="welcome")throw new Exception("lost greeting");Follow("topics",""); CheckAt("host",0,2.85f);Follow("report","");Traverse("hall to curtain",0,6.2f);Ride(Arcade);break;
            case 1:
                Traverse("curtain to E02",0,19.98f);
                walker.FacePoint(At("E02").pos);yield return Shot("02-repair");
                CheckAt("E02",0,19.98f);NextProbe("");
                Traverse("E02 to E03",0,23.38f);
                walker.FacePoint(At("E03").pos);yield return Shot("02-weight");
                CheckAt("E03",0,23.38f);
                if(!story.HasPortPair)throw new Exception("port books");
                yield return Shot("02-log");NextProbe("");Traverse("E03 to lift",0,37.45f);Ride(Chamber);break;
            case 2:
                Traverse("lift to desk",0,-7.31f);CheckAt("desk",0,-7.31f);Follow("accept","check");yield return Shot("02-early");
                if(story.Options[0].to!="fault")throw new Exception("early evidence");
                Follow("fault","@fault");yield return Shot("02-choices");Follow("wrongWeight","@fault","repair","verify","causation","weight","@weight","weighed","ack","apology","thanks","badge","@E05","");
                Traverse("desk to lift",0,-9.98f);Ride(Arcade);break;
            case 3:
                Traverse("lift to host",0,8.13f);CheckAt("host",0,8.13f);NextProbe("");
                CheckAt("passSign",15.15f,33.69f);
                if(story.Body!="凭证通行"||story.CanPass)throw new Exception("sign before permission");
                NextProbe("");CheckAt("gate",16.2f,34.3f);NextProbe("badgeAccess");NextProbe("");
                if(!story.CanPass||bar.gameObject.activeSelf)throw new Exception("bar did not lift");
                walker.TryPlace(new Vector3(15.48f,1.62f,33.42f),Quaternion.identity);walker.FacePoint(At("passSign").pos);UpdateFocus();
                if(point?.key!="passSign")throw new Exception("sign focus");
                yield return Shot("03-gate");UseStop(point);
                if(story.Body!="可以通行")throw new Exception("sign after permission");
                yield return Shot("03-translation");NextProbe("");
                Jump(Chamber);break;
            case 4:
                CheckAt("desk",0,-7.31f);Follow("risk","questions","permission","");
                yield return Shot("03-seat");CheckAt("y07",1.11f,-5.68f);Follow("point","empty","offer");yield return new WaitForSecondsRealtime(.75f);yield return Shot("03-paper");NextProbe("@E06");yield return Shot("03-sketch");NextProbe("");
                Jump(Arcade);break;
            case 5:
                CheckAt("notice",0,3.51f);NextProbe("");yield return Shot("04-guide");Traverse("notice to Y09",0,20.83f,-.49f,20.83f);CheckAt("y09",-.49f,20.83f);NextProbe("show");if(!KeepView)throw new Exception("gesture backdrop");
                yield return new WaitForSecondsRealtime(1.04f);yield return Shot("04-read");if(lens.enabled)throw new Exception("gesture blur enabled");
                yield return new WaitForSecondsRealtime(1.43f);while(LockedBeat)yield return null;
                yield return Shot("04-point");NextProbe("");
                if(StoryOpen||story.S.hint!="board")throw new Exception("register gesture");
                yield return Shot("04-board");
                Traverse("Y09 to roster",-.49f,21.38f,-6.01f,21.38f);
                walker.FacePoint(At("E09").pos);yield return Shot("04-register");
                CheckAt("E09",-6.01f,21.38f);yield return Shot("04-roster");NextProbe("");Traverse("roster to window",-.1f,21.4f,-.1f,22.01f);CheckAt("clerk",-.1f,22.01f);Follow("transfer","gesture","reason","order","original","");
                Traverse("window to receipt",-.1f,21.42f,-3.44f,21.42f,-3.44f,22.14f);CheckAt("E10",-3.44f,22.14f);yield return Shot("05-slip");if(!lens.enabled)throw new Exception("receipt missing blur");NextProbe("");Jump(Chamber);break;
            case 6:
                CheckAt("desk",0,-7.31f);Follow("file","rebuke","objection","clarify","file","opinion");
                if(cursorIndex!=-1)throw new Exception("default verdict");
                for(int k=0;k<6;k++)SelectOption(cursorIndex,KeyCode.A);
                if(story.Id!="opinion")throw new Exception("automatic verdict");
                yield return Shot("06-opinion");
                Follow("defend","sign");BackPanel();if(story.Id!="opinion")throw new Exception("signature back");
                Follow("defend","sign");yield return Shot("06-sign");
                SelectOption(0,KeyCode.A);TickSigning(true,true,signTime+.72f);TickSigning(false,true,signTime+.73f);
                SelectOption(0,KeyCode.Mouse0);TickSigning(true,false,signTime+.81f);
                if(signKey!=KeyCode.None||story.S.verdict!=-1)throw new Exception("short or cancelled press");
                SelectOption(0,KeyCode.A);TickSigning(true,true,signTime+.81f);
                if(story.S.verdict!=1)throw new Exception("deliberate signature");
                Record("PASS no default, back, early release, pointer exit, deliberate hold");yield return Shot("06-outcome");Follow("lift","");
                string sealedCopy=story.S.signedCaseRecord;
                if(saveError!=null)throw new Exception(saveError);
                story=null;LoadStory();
                if(story.S.signedCaseRecord!=sealedCopy||!story.S.signedExhibits.Contains("E10")||!story.S.spokeToClerk||!story.S.showedDrawing)throw new Exception("saved data mismatch");
                Record("PASS disk checkpoint reload, signed receipt, clerk, drawing");Jump(Hall);break;
            case 7:
                CheckAt("host",0,2.85f);Follow("@N01","");Jump(Chamber);break;
            case 8:
                walker.TryPlace(new Vector3(.86f,1.62f,-5.28f),Quaternion.identity);walker.FacePoint(seatPlate.position);
                yield return Shot("07-XIV");CheckAt("desk",0,-7.31f);Follow("membership","recall","archive");yield return Shot("07-signed");
                Follow("@branch","ask1","priorReceipt","challenge","");Jump(Arcade);break;
            case 9:
                CheckAt("passSign",15.15f,30.86f);if(story.Body!="通行暂停")throw new Exception("suspension");
                NextProbe("");CheckAt("gate",16.2f,34.3f);if(story.Id!="hold")throw new Exception("gate");
                if(!bar.gameObject.activeSelf||!StoryBlocks(new Vector2(16.2f,32.2f),new Vector2(16.2f,32),0)||
                    StoryBlocks(new Vector2(32.4f,32.2f),new Vector2(32.4f,32),0))throw new Exception("temporary permission");
                yield return Shot("08-hold");FinishPanel();
                CheckAt("station",-9.85f,21.5f);FinishPanel();yield return Shot("08-station");OpenJournal();SetSection(5);yield return Shot("08-notebook");FinishPanel();Jump(Chamber);break;
            case 10:
                CheckAt("desk",0,-7.31f);Follow("contrast","ability","proof","silence");yield return new WaitForSecondsRealtime(1.35f);while(LockedBeat)yield return null;
                Follow("doubt","continue","final","proposal","defer","");CheckAt("desk",0,-7.31f);Follow("ending1","question");
                yield return Shot("09-end");Record("PASS "+story.S.endingType);
                NextProbe("final");AssertReplay();Follow("stay","permit","");Jump(Arcade);break;
            case 11:
                if(!story.CanPass||bar.gameObject.activeSelf)throw new Exception("resident permission");
                CheckAt("y09",-.49f,20.83f);yield return new WaitForSecondsRealtime(.61f);yield return Shot("10-lastShift");Follow("ending0","question");
                Record("PASS "+story.S.endingType);step++;NextProbe("final");break;
            case 12:
                AssertReplay();Follow("leave","again","returnBadge","");Jump(Arcade);break;
            case 13:
                Ride(Hall);break;
            case 14:
                Traverse("curtain to door",0,-4.96f);walker.FacePoint(At("exit").pos);yield return Shot("11-approach");
                Traverse("door to exit",0,-6.76f);walker.FacePoint(At("exit").pos);yield return Shot("11-south");CheckAt("exit",0,-6.76f);Follow("ending2","question");Record("PASS "+story.S.endingType);
                step++;NextProbe("final");break;
            case 15:
                AssertReplay();yield return Shot("12-replay");
                Record("PASS replayed three endings from one hearing");Application.Quit();break;
        }
    }
}
