using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;

// Keep the existing scene assets and travel code. The gallery supplies the two
// original character meshes once, even when resuming in a different room.
public sealed partial class GalleryReader
{
    const string Hall="穹顶书库", Arcade="照片拱廊", Chamber="议事厅";
    static VisitorStory story;
    static GameObject horseSource,yahooSource;
    static bool arrived;
    static string saveError;
    static string SavePath=>Path.Combine(ReadingLog.SaveDirectory,"visitor-v1.json");
    static bool campaign;
    string Room=>gameObject.scene.name;
    bool starting;
    float noticeUntil,taskUntil;
    bool freshEvidence;
    string noticeLine;
    static void ResetStory(){
        story=null;horseSource=yahooSource=null;arrived=false;saveError=null;
        campaign=!Tour&&!Environment.GetCommandLineArgs().Any(a=>a.EndsWith("-qa")||a.EndsWith("-film")||
            a=="-return-slip"||a=="-gallery-seats"||a=="-verify-walkthrough"||a=="-walk-only"||a=="-lift-look");
    }
    public static bool Campaign=>campaign;
    static void SaveStory(){
        if(story==null)return;
        try {
            string path=SavePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path+".tmp",JsonUtility.ToJson(story.S,true));
            if(File.Exists(path))File.Replace(path+".tmp",path,path+".bak");
            else File.Move(path+".tmp",path);
            saveError=null;
        } catch(Exception e){saveError="存档写入失败，请检查磁盘空间和目录权限。";Debug.LogWarning(e.Message);}
    }
    static void LoadStory(){
        var data=JsonUtility.FromJson<StoryData>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"Story","visitor.json")));
        // Read an older edition only on first launch. All subsequent writes use the new folder.
        string source=SavePath;
        if(!File.Exists(source)&&!File.Exists(source+".bak"))
            source=ReadingLog.PreviousFile("visitor-v1.json");
        foreach(var file in new[]{source,source+".bak"}){
            if(!File.Exists(file))continue;
            try{story=new VisitorStory(data,JsonUtility.FromJson<VisitorSave>(File.ReadAllText(file)));break;}
            catch(Exception e){Debug.LogWarning("Visitor checkpoint: "+e.Message);}
        }
        if(story==null)story=new VisitorStory(data);
        story.Changed=SaveStory;
        foreach(var k in ReadingLog.State.readBooks)story.Book(k);
    }
    static GameObject Source(string name){
        GameObject src=GameObject.Find(name);
        if(!src)throw new InvalidDataException("Missing scene actor "+name);
        var obj=Instantiate(src);obj.name="原型 · "+name;
        obj.SetActive(false);DontDestroyOnLoad(obj);return obj;
    }
    void Transfer(string room){
        starting=true;eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=Color.black;
        eye.cullingMask=0;SceneManager.LoadScene(room);
    }
    void EnterStory(){
        if(!campaign)return;
        if(story==null)LoadStory();
        if(!horseSource||!yahooSource){
            if(Room!=Arcade){Transfer(Arcade);return;}
            horseSource=Source("橄榄西装马 · 静置角色");
            yahooSource=Source("耶胡");
        }
        if(!arrived){
            string room=story.S.lastRoom;
            if(room!=Chamber&&room!=Arcade)room=Hall;
            if(Room!=room){Transfer(room);return;}
            arrived=true;
            if(Room==Hall){
                walker.TryPlace(new Vector3(0,1.62f,2.85f),Quaternion.identity);
                walker.FacePoint(new Vector3(.6f,1.16f,5.16f));
            }
            if(Application.isFocused)walker.CapturePointer();
        }
        story.S.lastRoom=Room;story.Collected=OnCollect;
        SaveStory();BuildStops();PrepareSound();taskUntil=Time.unscaledTime+6;
        if(Room==Chamber&&story.Id=="final"&&story.Stage=="challenge")ReturnToVote();
        else if(story.Stage=="end")Talk("ending"+Array.IndexOf(VisitorStory.Endings,story.S.endingType));
    }
    void ReturnToVote(){
        walker.TryPlace(new Vector3(0,1.62f,-4.94f),Quaternion.identity);
        walker.FacePoint(new Vector3(0,1.34f,5.12f));
        Talk("final");
    }
    void OnCollect(string key){
        freshEvidence=true;noticeLine=(story.IsLoft(key)?"已记入阁楼手记　":"已记录　")+story.Docs[key].title;
        noticeUntil=Time.unscaledTime+3;
    }
    void ReleaseStory(){
        if(story!=null&&story.Collected==OnCollect)story.Collected=null;
        if(motor)motor.Stop();
        if(pages)pages.Stop();
        foreach(var obj in owned)if(obj)Destroy(obj);
    }
    bool StoryOpen=>mode==Mode.Story;
    void BeginPanel(){
        if(!StoryOpen){Uncapture();mode=Mode.Story;}
        openedOn=Time.frameCount;
        cursorIndex=!journal&&story.Id=="opinion"?-1:0;
        lastPointer=Input.mousePosition;panelSince=Time.unscaledTime;
        CancelSigning();FramePress();
    }
    void Talk(string key){
        story.Open(key);journal=false;BeginPanel();
    }
    void FinishPanel(){
        CancelSigning();LeavePress();
        if(RestoreJournal())return;
        if(story.Stage=="end"&&journal){Talk("question");return;}
        story.Close();journal=false;Close();
        if(freshEvidence)noticeUntil=Time.unscaledTime+2.4f;
        else noticeLine=null;
        freshEvidence=false;
        taskUntil=Time.unscaledTime+5;
    }
    void Advance(int i){
        if(i<0||i>=story.Options.Count||LockedBeat)return;
        string prev=story.Stage;string action=story.Options[i].act;
        story.Choose(i);Sound(action);
        if(action=="journal"){OpenJournal();return;}
        if(action=="replay"){
            returnSection=-1;
            if(Room==Chamber){SyncStops();ReturnToVote();}
            else {
                story.S.lastRoom=Chamber;
                SaveStory();arrived=false;Transfer(Chamber);
            }
            return;
        }
        if(action=="reset"){
            returnSection=-1;
            foreach(var b in log.readBooks)story.Book(b);
            story.S.lastRoom=Hall;SaveStory();FinishPanel();arrived=false;Transfer(Hall);return;
        }
        if(prev!=story.Stage||action=="permit")SyncStops();

        if(story.Id==""){
            FinishPanel();
            if(action=="hint:board"&&Room==Arcade)walker.FacePoint(At("E09").pos);
            return;
        }
        BeginPanel();
    }
    void UseStop(VisitPoint p){
        switch(p.key){
            case "host":Talk(story.Host(Room==Hall));break;
            case "desk":
                if(story.Council=="hearing2"||story.Stage=="invest2"){
                    walker.TryPlace(new Vector3(1.11f,1.62f,-5.68f),Quaternion.identity);
                    walker.FacePoint(new Vector3(.16f,1.20f*YahooScale,-4.78f));
                }else if(story.Council!="table"){
                    walker.TryPlace(new Vector3(0,1.62f,-4.94f),Quaternion.identity);
                    walker.FacePoint(new Vector3(0,1.34f,5.12f));
                }
                Talk(story.Council);break;
            case "y07":
                if(Vector3.Distance(transform.position,p.pos)<1.27f||transform.position.z< -6.77f)
                    walker.TryPlace(new Vector3(1.11f,1.62f,-5.68f),Quaternion.identity);
                walker.FacePoint(new Vector3(0,1.17f*YahooScale,-4.94f));Talk(story.Has("E06")?"wait":"paper");break;
            case "y09":walker.FacePoint(new Vector3(-2.18f,1.18f*YahooScale,22.14f));Talk(story.Stage=="stay"?"lastShift":"cleaner");break;
            case "clerk":Talk(story.IsLabor?"clerk":"clerkEarly");break;
            case "station":Talk(story.StationNode);break;
            case "gate":Talk(story.GateNode);break;
            case "passSign":Talk(story.PassSign);break;
            case "exit":Talk(story.Stage=="leave"?"exit":"dome");break;
            case "notice":ReadDocument(story.IsLabor?"E07":"E01");break;
            default:
                if(story.Docs.ContainsKey(p.key))ReadDocument(p.key);
                else Talk(p.key);
                break;
        }
    }
    void ReadDocument(string key){
        Sound("paper");story.Inspect(key);journal=false;BeginPanel();
    }
    bool StoryInput(){
        if(!campaign)return false;
        if(starting||story==null)return true;
        if(StoryOpen){HandlePanel();return true;}
        if(Open)return false;
        if(Key(KeyCode.Tab)){OpenJournal();return true;}
        if(Key(KeyCode.J))manualHintUntil=taskUntil=Time.unscaledTime+6;
        if(Key(KeyCode.F)&&walker.DoorInReach is { IsPanelDoor:true } lift&&lift.TryDirect(walker))return true;
        bool click=Input.GetMouseButtonDown(0);
        if(Key(KeyCode.X)||Key(KeyCode.Y)||click){
            UpdateFocus();
            if(point==null)return false;
            if(Key(StopKey(point))){UseStop(point);return true;}
            // The translation is deliberately opt-in, including with a locked pointer.
            if(point.key=="passSign")return false;
            if(click&&(Cursor.lockState==CursorLockMode.Locked||PromptArea.Contains(Input.mousePosition)||
                Vector3.Angle(eye.ScreenPointToRay(Input.mousePosition).direction,point.pos-transform.position)<16)){
                UseStop(point);return true;
            }
        }
        return false;
    }
}
