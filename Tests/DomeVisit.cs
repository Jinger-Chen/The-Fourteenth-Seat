using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
public sealed partial class GalleryReader {
    static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","probe28"));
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
        void Update(){if(Time.realtimeSinceStartup>100){Record("TIMEOUT");Application.Quit();}}
    }
    void BeginProbe(){StartCoroutine(ProbeRun());}
    void CheckDome(bool ok,string message){
        if(!ok)throw new Exception("Dome: "+message);
    }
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
    IEnumerator ProbeRun(){
        while(LibraryDoor.IsTransitioning)yield return null;
        yield return null;yield return null;
        if(Room!=Hall)yield break;
        var stage=story.Stage;
        int evidence=story.S.collectedEvidence.Count;
        CheckDome(shelf.Length==5,"five terminals");
        var centre=new Vector2(Screen.width/2f,Screen.height/2f);
        foreach(var trio in new[]{new[]{"globeSE","glass1","pot3"},new[]{"globeNW","glass3","pot4"},new[]{"cups3","glass2","voiceSW"},new[]{"cups4","glass0","voiceNE"}}){
            var first=At(trio[0]);
            CheckDome(StandBy(first.pos,()=>point==first,1.82f,1.6f,1.38f),first.key);
            var feet=transform.position;
            foreach(var key in trio){
                var p=At(key);
                taskUntil=noticeUntil=0;
                walker.FacePoint(p.pos);UpdateFocus();
                CheckDome(transform.position==feet&&point==p,key+" selected "+point?.key+" from "+feet);
                CheckDome(HitExhibit(eye.ScreenPointToRay(centre))==p,key+" direct hit");
                Record("Same position "+feet+" -> "+key);
                if(key.StartsWith("globe"))yield return Shot(key+"Walk");
            }
            walker.FacePoint(first.pos);UpdateFocus();
            CheckDome(point==first,"reacquire "+first.key);
            // Also test a free pointer over a neighbour while still facing the first object.
            var neighbour=At(trio[1]);
            CheckDome(HitExhibit(eye.ScreenPointToRay(eye.WorldToScreenPoint(neighbour.pos)))==neighbour,"pointer over "+neighbour.key);
            if(first.key.StartsWith("globe")){
                CheckDome(StandBy(first.pos,()=>point==first,2.55f,2.45f,2.3f),"extended reach");
                CheckDome((first.pos-transform.position).magnitude>2.42f,"old reach");
                foreach(float height in new[]{.05f,.10f,.15f}){
                    walker.FacePoint(first.pos+Vector3.up*height);UpdateFocus();
                    CheckDome(point==first,"top of globe "+first.key);
                }
                Record(first.key+" upper arc "+(first.pos-transform.position).magnitude.ToString("F2")+"m");
                yield return Shot(first.key+"Far");
            }
        }
        int count=0;
        foreach(var p in stops){
            if(string.IsNullOrEmpty(p.prop))continue;
            taskUntil=noticeUntil=0;
            CheckDome(StandBy(p.pos,()=>point==p,1.38f,1.7f,1.05f,.8f,1.95f),p.key);
            var from=transform.position;var orientation=transform.rotation;var angle=eye.fieldOfView;
            var layer=Array.ConvertAll(p.parts,r=>r.gameObject.layer);
            UseStop(p);yield return new WaitForEndOfFrame();
            CheckDome(story.Id==p.key&&examining==p&&story.Body.Length>12&&StopKey(p)==KeyCode.Y,"open "+p.key);
            CheckDome(lens.enabled&&!lens.SplitView&&propPortrait.Picture,"full blur "+p.key);
            CheckDome(from==transform.position&&orientation==transform.rotation,"camera moved");
            for(int i=0;i<layer.Length;i++)CheckDome(p.parts[i].gameObject.layer==layer[i],"layers");
            if(p.key.StartsWith("cups"))CheckDome(story.Body.Contains("蹄")&&story.Body.Contains("耶胡")&&story.Body.Contains("倒"),"cup text");
            yield return Shot(p.key);
            if(count%2==0)BackPanel();else Advance(0);
            CheckDome(!StoryOpen&&examining==null&&from==transform.position&&angle==eye.fieldOfView,"return "+p.key);
            count++;
        }
        CheckDome(count==21,"all props");Record("21 exhibits opened and closed");
        CheckDome(niches.Length==16,"shelves");
        foreach(var b in niches){
            taskUntil=noticeUntil=0;
            CheckDome(b,"missing group");
            // Look past the armillary spheres from the side of the aisle.
            bool side=b.bookId=="DOME_12"||b.bookId=="DOME_04";
            bool Visible()=>focus==b&&point==null&&(!side||
                Vector3.Angle(Vector3.ProjectOnPlane(b.Rest-transform.position,Vector3.up),
                    Vector3.ProjectOnPlane(b.Rest,Vector3.up))>35);
            CheckDome(StandBy(b.Rest,Visible,2.28f,2.02f,1.85f,1.4f,1.1f,2.65f,3.2f),b.bookId);
            var id=b.bookId;
            CheckDome(GetSigns(id)&&FocusId==id&&HasBookPrompt,"prompt "+id);
            Record(id+" "+catalog[id].zh.title+" from "+transform.position);
            yield return Shot(id+"Shelf");
            CheckDome(ReadAt(centre,false)&&current.id==id&&portrait.Cover,"pick "+id);
            if(id=="DOME_12"||id=="DOME_09")yield return Shot(id);
            Dispatch(KeyCode.RightArrow);
            CheckDome(Page==1&&log.Read(id)&&story.S.readBooks.Contains(id),"save "+id);
            if(id=="DOME_12"||id=="DOME_09"){
                while(!portrait.Settled)yield return null;
                yield return Shot(id+"Page");
                Dispatch(KeyCode.L);yield return Shot(id+"EN");Dispatch(KeyCode.L);
            }
            Dispatch(KeyCode.LeftArrow);CheckDome(Page==0,"turn back");
            Dispatch(KeyCode.B);CheckDome(!Open,"closed");
            UpdateFocus();CheckDome(ReadAt(centre,true),"locked "+id);Back();
        }
        OpenJournal();SetSection(4);
        foreach(var b in niches){
            cursorIndex=rows.IndexOf(b.bookId);
            CheckDome(cursorIndex>=0,"journal row");
            OpenRow();CheckDome(current.id==b.bookId&&mode==Mode.Page,"journal opens");
            Back();CheckDome(journal&&section==4&&rows[cursorIndex]==b.bookId,"journal returns");
        }
        yield return Shot("Journal");BackPanel();
        CheckDome(story.Stage==stage&&story.S.collectedEvidence.Count==evidence,"no plot changes");
        Record("PASS 16 volumes, 21 exhibits, 5 terminals, journal, unchanged case.");
        Application.Quit();
    }
}
