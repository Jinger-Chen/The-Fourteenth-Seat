using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

public sealed partial class GalleryReader
{
    #pragma warning disable CS0649 // Deserialized from places.json
    [Serializable] sealed class VisitPoint {
        public string key,label;
        public float x,y,z,reach;
        public Vector3 pos=>new Vector3(x,y,z);
    }
    [Serializable] sealed class StopList { public VisitPoint[] hall,arcade,chamber; public SignStroke[] writing; }
    [Serializable] sealed class SignStroke { public string id;public int[] segments; }
    #pragma warning restore CS0649
    VisitPoint[] stops=Array.Empty<VisitPoint>();
    VisitPoint point;
    readonly List<Object> owned=new List<Object>();
    readonly List<Transform> posts=new List<Transform>();
    readonly Dictionary<string,GameObject> displays=new Dictionary<string,GameObject>();
    readonly Dictionary<string,Material> finishes=new Dictionary<string,Material>();
    Transform attendant,worker,visitor,slipInHand,stamp,folder,seatPlate,southDoor;
    Vector3 workerBase;
    Mesh poseMesh;
    Vector3[] restPose,pose;
    float headAngle,armAngle,turnAngle;
    Transform[] members;
    Quaternion[] seating;
    bool CanUse(string key){
        switch(key){
            case "notice":return story.IsLabor||story.PortFiles;
            case "E02":case "E03":case "E04":return story.PortFiles;
            case "E09":case "E10":return story.IsLabor;
            case "y07":return story.Stage=="invest2";
            default:return true;
        }
    }
    // One binding for both the hint and the input check.
    KeyCode StopKey(VisitPoint p){
        switch(p.key){
            case "host":case "gate":case "y07":case "y09":case "clerk":return KeyCode.X;
            case "desk":return story.Stage=="proposal"||story.Council=="table"?KeyCode.Y:KeyCode.X;
            case "exit":return story.Stage=="leave"?KeyCode.X:KeyCode.Y;
            default:return KeyCode.Y;
        }
    }
    string StopName(VisitPoint p){
        if(p.key=="notice")return story.IsLabor?"查看离岗公示":"查阅初步报告";
        if(p.key=="desk"){
            if(story.Stage=="proposal")return "查阅制度复核提案";
            if(story.Council=="table")return story.S.currentChapter>=2?"查看第十四席":"查看记录席";
            if(story.Stage=="invest2"||story.Stage=="hearing2")return "进入第十四席";
            return "在审议席前站定";
        }
        if(p.key=="exit"&&story.Stage=="leave")return "走向出口";
        if(p.key=="host"&&story.Stage=="notice"&&Room==Hall)return "领取居留审议通知";
        return p.label;
    }
    void FindStop(){
        float best=.836f;
        if(artwork)best=Vector3.Dot((artwork.Hanging-transform.position).normalized,transform.forward)-.01f;
        if(focus)best=Vector3.Dot((focus.Rest-transform.position).normalized,transform.forward)-.01f;
        foreach(var p in stops){
            if(!CanUse(p.key))continue;
            // Never select a point through the wooden cabinet from the main aisle.
            if(p.key=="backOffice"&&transform.position.x> -3.65f)continue;
            if(p.key=="E10"){
                if(!receipt||!receipt.Facing(transform,false))continue;
                point=p;break;
            }
            Vector3 d=p.pos-transform.position;
            // The supervisor stands behind the bar. Keep an approach from either side.
            if(p.key=="gate" && gateManager){
                var chest=gateManager.position+Vector3.up*p.y-transform.position;
                if(chest.sqrMagnitude<=p.reach*p.reach &&
                   (d.sqrMagnitude>p.reach*p.reach ||
                    Vector3.Dot(chest.normalized,transform.forward)>Vector3.Dot(d.normalized,transform.forward)))d=chest;
            }
            if(d.sqrMagnitude>p.reach*p.reach||d.sqrMagnitude<.02f)continue;
            var a=Vector3.Dot(d.normalized,transform.forward);
            if(p.key=="y07"&&story.Stage=="invest2"&&d.magnitude<2.28f)a+=.025f;
            if(p.key=="desk"&&story.Stage=="invest2"&&story.Has("E07")&&d.magnitude>2.36f)a+=.032f;
            if(a<=best)continue;
            best=a;point=p;
        }
        if(point!=null){artwork=null;focus=null;}
    }
    internal bool StoryBlocks(Vector2 from,Vector2 to,float floor){
        if(!campaign||starting||floor>.25f||story==null)return false;
        if(Room==Arcade&&!story.CanPass&&AcrossGate(from,to)){
            if(Time.unscaledTime>gateCooldown){
                noticeLine="请查看挡杆旁的通行牌。";
                noticeUntil=Time.unscaledTime+2.6f;gateCooldown=noticeUntil;
            }
            return true;
        }
        if(canister){
            float nearSled=SledDistanceSq(to);
            if(nearSled<.32f*.32f&&nearSled<SledDistanceSq(from))return true;
        }
        foreach(var t in posts){
            if(!t||!t.gameObject.activeInHierarchy)continue;
            var p=new Vector2(t.position.x,t.position.z);
            float radius=t==visitor?.42f:(t==attendant||t==gateManager)?.52f:.32f;
            if((to-p).sqrMagnitude<radius*radius&&(to-p).sqrMagnitude<(from-p).sqrMagnitude)return true;
        }
        return false;
    }
    Material Finish(string hex){
        if(hex=="FFFFFF")return BookCloth();
        if(finishes.TryGetValue(hex,out var result))return result;
        var mat=new Material(yahooSource.GetComponent<MeshRenderer>().sharedMaterial);
        ColorUtility.TryParseHtmlString("#"+hex,out var c);
        mat.SetVector("_Tint",(Vector4)c.linear);mat.SetFloat("_Mode",0);mat.mainTexture=Texture2D.whiteTexture;
        finishes.Add(hex,mat);owned.Add(mat);return mat;
    }
    Transform Part(Transform root,string name,Vector3 center,Vector3 size,string color,PrimitiveType shape=PrimitiveType.Cube){
        var obj=GameObject.CreatePrimitive(shape);obj.name=name;var t=obj.transform;
        if(root)t.SetParent(root,false);
        t.localPosition=center;t.localScale=size;
        obj.GetComponent<Collider>().enabled=false;
        obj.GetComponent<MeshRenderer>().sharedMaterial=Finish(color);
        return t;
    }
    Transform Group(string name,Vector3 position,float yaw=0){
        var t=new GameObject(name).transform;t.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));return t;
    }
    // Procedural desk props only. No scene mesh or material is edited.
    Transform Display(VisitPoint p,float yaw){
        var t=Group(p.label,new Vector3(p.x,0,p.z),yaw);displays.Add(p.key,t.gameObject);posts.Add(t);
        Part(t,"足座",new Vector3(0,.035f,0),new Vector3(.46f,.065f,.32f),"302824");
        Part(t,"支杆",new Vector3(0,.55f,0),new Vector3(.042f,1.04f,.042f),"AE8850");
        var face=Group("面板",Vector3.zero);
        face.SetParent(t,false);face.localPosition=new Vector3(0,p.y,0);
        face.localRotation=Quaternion.Euler(-14,0,0);
        Part(face,"胡桃木",Vector3.zero,new Vector3(.61f,.42f,.045f),"4F3428");
        Part(face,"抄件",new Vector3(0,0,.026f),new Vector3(.54f,.366f,.006f),"FFFFFF");
        if(p.key=="E09")Roster(face);else for(int i=0;i<5;i++)Part(face,"墨迹",new Vector3(-.03f,.10f-i*.049f,.031f),new Vector3(i==0?.22f:.36f,.007f,.002f),"68503E");
        Part(face,"印",new Vector3(.19f,-.112f,.033f),new Vector3(.073f,.003f,.073f),"914130",PrimitiveType.Cylinder).localRotation=Quaternion.Euler(90,0,0);
        return t;
    }
    Transform Actor(GameObject src,string label,Vector3 pos,float yaw){
        var go=Instantiate(src,pos,Quaternion.Euler(0,yaw,0));go.name=label;
        foreach(var col in go.GetComponentsInChildren<Collider>(true))col.enabled=false;
        go.SetActive(true);posts.Add(go.transform);return go.transform;
    }
    // These bays are part of the imported circular shelf. Local +Z goes into
    // the case. Keep the book feet on the shelf and the spines behind its lip.
    void LoftCopy(VisitPoint p){
        var outward=Vector3.ProjectOnPlane(p.pos,Vector3.up).normalized;
        var row=Group("阁楼书列 · "+p.key,outward*8.18f+Vector3.up*5.9246f);
        row.rotation=Quaternion.LookRotation(outward);
        float x=.032f;
        void Spine(float width,float height,string color,float lean=0,float inset=0){
            const float depth=.142f;
            float a=lean*Mathf.Deg2Rad;
            var volume=Part(row,color=="FFFFFF"?"白色书脊":"邻册",Vector3.zero,new Vector3(width,height,depth),color);
            volume.GetComponent<MeshRenderer>().sharedMaterial=BookCloth(color);
            volume.localRotation=Quaternion.Euler(0,0,-lean);
            volume.localPosition=new Vector3(x,Mathf.Sin(a)*width,depth/2+inset)
                                +volume.localRotation*new Vector3(width/2,height/2,0);
            x+=width/Mathf.Cos(a)+.0015f;
        }
        float middle;
        if(p.key=="L03"){
            // The letter is tucked between the centre post and a stack of folios.
            Spine(.036f,.239f,"FFFFFF",0,.003f);
            Spine(.041f,.266f,"FFFFFF");
            Spine(.037f,.282f,"FFFFFF",0,.002f);
            middle=.091f;
        }else{
            bool east=p.key=="L01";
            Spine(.066f,.343f,"5E3938");
            Spine(.054f,.308f,"774C3C",0,.003f);
            if(!east)Spine(.072f,.328f,"472C39");
            float start=x;
            float tilt=east?7:4;
            Spine(.038f,.257f,"FFFFFF",tilt,.002f);
            Spine(.043f,.272f,"FFFFFF",tilt);
            Spine(.042f,.284f,"FFFFFF",tilt,.003f);
            Spine(.049f,.297f,"FFFFFF",tilt,.001f);
            middle=(start+x)*.5f+.14f*Mathf.Tan(tilt*Mathf.Deg2Rad);
            x+=.30f*Mathf.Sin(tilt*Mathf.Deg2Rad);
            Spine(.074f,.337f,"56313B");
            Spine(.053f,.314f,"6C4438",0,.002f);
            Spine(.061f,.334f,"452D39");
            if(east)Spine(.073f,.283f,"6F453D",0,.003f);
        }
        var hit=row.TransformPoint(new Vector3(middle,.14f,0));
        p.x=hit.x;p.y=hit.y;p.z=hit.z;
    }
    // Both plates face the approach. They add no collision or interaction target.
    Transform BrassPlate(string title,Vector3 center,float yaw,float width){
        var root=Group(title,center,yaw);
        Part(root,"包边",Vector3.zero,new Vector3(width,width*.39f,.035f),"EAC17C");
        Part(root,"底釉",new Vector3(0,0,.019f),new Vector3(width*.954f,width*.346f,.007f),"182832");
        for(int i=-1;i<=1;i+=2){
            var pin=Part(root,"铜钉",new Vector3(i*width*.396f,0,.024f),new Vector3(width*.032f,width*.032f,.005f),"F4CD85");
            pin.localRotation=Quaternion.Euler(0,0,45);
        }
        PrintOn(root,title,new Vector3(0,0,.027f),width*.64f,width*.189f).color=new Color(1f,.88f,.65f);
        return root;
    }
    void BuildSouthDoor(Vector3 center){
        southDoor=Group("书库南门",center+Vector3.back*.036f);
        Part(southDoor,"门楣",new Vector3(0,1.055f,0),new Vector3(1.59f,.11f,.117f),"B08B56");
        Part(southDoor,"透光",Vector3.zero,new Vector3(.045f,2f,.011f),"FFEBB7");
        for(int i=-1;i<=1;i+=2){
            float x=i*.353f;
            Part(southDoor,"门扇",new Vector3(x,0,0),new Vector3(.687f,2f,.065f),"402C29");
            Part(southDoor,"饰线",new Vector3(x,.035f,.036f),new Vector3(.545f,1.723f,.012f),"AE8650");
            Part(southDoor,"嵌板",new Vector3(x,.035f,.043f),new Vector3(.52f,1.694f,.009f),"302328");
            Part(southDoor,"门框",new Vector3(i*.737f,0,.015f),new Vector3(.081f,2f,.097f),"775037");
            Part(southDoor,"铜把手",new Vector3(i*.128f,-.295f,.069f),new Vector3(.028f,.192f,.032f),"D5AA66");
        }
    }
    void BuildStops(){
        var list=JsonUtility.FromJson<StopList>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"Story","places.json")));
        stops=Room==Hall?list.hall:Room==Arcade?list.arcade:list.chamber;
        foreach(var g in list.writing)letterforms[g.id]=g.segments;
        if(Room==Hall){
            foreach(var p in stops)if(story.IsLoft(p.key))LoftCopy(p);
            var exit=At("exit");
            BuildSouthDoor(exit.pos);
            BrassPlate("南 门",exit.pos+Vector3.forward*.046f,0,.56f);
            attendant=Horse(Role.Host,"主人马",new Vector3(.96f,.003f,5.43f),204);
        }else if(Room==Arcade){
            var horse=GameObject.Find("橄榄西装马 · 静置角色");
            if(horse)Horse(Role.Host,"主人马",horse.transform.position,0,horse.transform);
            if(receipt){
                var slip=Array.Find(stops,p=>p.key=="E10");
                if(slip!=null){slip.x=receipt.Center.x;slip.y=receipt.Center.y;slip.z=receipt.Center.z;}
            }
            foreach(var p in stops){
                if(p.key=="E02")Display(p,105);
                if(p.key=="E03")Display(p,-132);
                if(p.key=="E04")DamagedGear(p);
                if(p.key=="E09")Display(p,24);
            }
            attendant=Horse(Role.Clerk,"登记员",new Vector3(-1.22f,0,24.76f),167);
            attendant.localScale*=.89f;
            var counter=Group("公共事务咨询处",new Vector3(-1.10f,0,23.56f));posts.Add(counter);
            Part(counter,"窗口下沿",new Vector3(0,.78f,0),new Vector3(.93f,.065f,.33f),"5F4231");
            Part(counter,"前挡",new Vector3(0,.39f,0),new Vector3(.85f,.78f,.13f),"342421");
            for(int i=-1;i<=1;i+=2)Part(counter,"窗柱",new Vector3(i*.44f,1.39f,0),new Vector3(.033f,1.28f,.053f),"967445");
            Part(counter,"上沿",new Vector3(0,2.02f,0),new Vector3(.95f,.061f,.08f),"967445");
            worker=GameObject.Find("耶胡").transform;worker.name="Y-09";workerBase=worker.position;
            DressYahoo(worker,YahooForm.Yahoo09Action);
            BuildCleaner();
            PrepareCorridor();
        }else if(Room==Chamber){
            visitor=Actor(yahooSource,"Y-07",new Vector3(0,0,-4.94f),90);
            DressYahoo(visitor,YahooForm.Yahoo07Action);
            slipInHand=Part(visitor,"折过的纸",new Vector3(-.36f,1.42f,.05f),new Vector3(.18f,.145f,.014f),"FFFFFF");
            slipInHand.localRotation=Quaternion.Euler(8,68,7);
            seatPlate=BrassPlate("XIV",new Vector3(.66f,1.006f,-3.71f),177,.40f);
            Part(seatPlate,"底座",new Vector3(0,-.086f,0),new Vector3(.44f,.024f,.109f),"966732");
            folder=Part(null,"署名档案",new Vector3(.16f,.914f,-3.74f),new Vector3(.36f,.017f,.245f),"FFFFFF");
            Part(folder,"签署线",new Vector3(.1f,.54f,-.29f),new Vector3(.54f,.09f,.02f),"554438");
            stamp=Part(null,"使者徽章",new Vector3(-.22f,.922f,-3.78f),new Vector3(.115f,.018f,.115f),"CAA059",PrimitiveType.Cylinder);
            var council=GameObject.Find("圆桌议员").transform;
            members=new Transform[council.childCount];seating=new Quaternion[members.Length];
            for(int i=0;i<members.Length;i++){
                members[i]=council.GetChild(i);seating[i]=members[i].rotation;
            }
        }
        SyncStops();
    }
    void SyncStops(){
        foreach(var pair in displays)pair.Value.SetActive(CanUse(pair.Key));
        if(Room==Arcade)SyncCorridor();
        if(southDoor)southDoor.gameObject.SetActive(story.Stage=="leave"||story.S.endingType==VisitorStory.Endings[2]);
        if(visitor){
            visitor.gameObject.SetActive(story.Stage=="hearing2"||story.Stage=="invest2"||story.Stage=="notice");
            seatPlate.gameObject.SetActive(story.S.currentChapter>=2);
            folder.gameObject.SetActive(story.S.currentChapter>=2);
            stamp.gameObject.SetActive(story.Stage=="leave"||story.Stage=="invite");
        }
    }
    // The original scene mesh needs a private copy if a variant is missing.
    void Rig(Transform actor,bool privateMesh=false){
        var f=actor.GetComponent<MeshFilter>();
        if(!f||!f.sharedMesh.isReadable)return;
        poseMesh=f.sharedMesh;
        if(!privateMesh){poseMesh=Instantiate(poseMesh);owned.Add(poseMesh);f.sharedMesh=poseMesh;}
        restPose=poseMesh.vertices;pose=new Vector3[restPose.Length];poseMesh.MarkDynamic();
        poseMesh.bounds=new Bounds(Vector3.up,new Vector3(3,3,3));
    }
    void Pose(float nod,float arm,float turn){
        if(!poseMesh||Vector3.Distance(transform.position,(worker?worker:visitor).position)>9)return;
        float t=Time.unscaledDeltaTime*4;
        headAngle=Mathf.Lerp(headAngle,nod,t);armAngle=Mathf.Lerp(armAngle,arm,t);turnAngle=Mathf.Lerp(turnAngle,turn,t);
        var neck=new Vector3(.23f,1.36f,0);var shoulder=shoulderPivot;
        var head=Quaternion.Euler(0,turnAngle,headAngle);var hand=Quaternion.Euler(0,0,armAngle);
        for(int i=0;i<pose.Length;i++){
            var p=restPose[i];
            bool onHead=poseHead!=null&&poseHead[i];
            float a=onHead?0:Mathf.InverseLerp(.01f,-.19f,p.x)*Mathf.InverseLerp(1.15f,1.34f,p.y);
            // Isolate the pointing arm from the head. Curl the outstretched
            // fingertips only around the vacuum grip, never on the council copy.
            if(worker&&p.x<-.315f&&p.y>1.4f){
                float bend=Mathf.InverseLerp(-.397f,-.468f,p.x)*(1-dock);
                p.y-=.061f*bend;
                p.x+=.026f*bend;
                p.z-=.019f*bend;
            }
            float h=onHead?1:Mathf.InverseLerp(1.30f,1.53f,p.y)*(1-a);
            pose[i]=p+Vector3.right*(lean*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.57f,1.35f,p.y)))+(head*(p-neck)+neck-p)*h+(hand*(p-shoulder)+shoulder-p)*a;
        }
        poseMesh.vertices=pose;
        if(slipInHand)slipInHand.localPosition=shoulder+hand*(new Vector3(-.36f,1.42f,.05f)-shoulder);
    }
    void StepScene(){
        string gesture=StoryOpen&&!journal?story.Gesture:"";
        if(visitor&&visitor.gameObject.activeSelf){
            bool defer=story.S.verdict==1;
            bool limited=story.Stage=="notice"&&!defer;
            slipInHand.gameObject.SetActive(!story.Has("E06")&&story.Stage!="notice");
            float yaw=gesture=="point"?245:gesture=="empty"?161:gesture=="give"?Mathf.Atan2(transform.position.z+4.94f,-transform.position.x)*Mathf.Rad2Deg-19:limited?125:90;
            var place=new Vector3(0,0,-4.94f);
            if(limited)place.z-=.235f*Mathf.Sin(Mathf.Clamp01((Time.unscaledTime-panelSince)/1.65f)*Mathf.PI);
            visitor.position=place;
            visitor.rotation=Quaternion.Slerp(visitor.rotation,Quaternion.Euler(0,yaw,0),Time.unscaledDeltaTime*4);
            Pose(gesture=="give"||gesture=="point"||defer?0:limited?22:15,
                 gesture=="point"?-6:gesture=="give"?39:limited?57:32,gesture=="give"?-4:0);
        }
        if(worker)StepCorridor(gesture);
        if(members!=null){
            string speaker=StoryOpen&&!journal?story.Who:"";
            string seat=speaker=="议事主持者"?"01":speaker=="港口管理者"?"05":speaker=="劳动管理者"?"09":speaker=="议事代表"?"03":"--";
            for(int i=0;i<members.Length;i++){
                var target=seating[i];
                if(members[i].name.StartsWith(seat,StringComparison.Ordinal)){
                    Vector3 look=transform.position-members[i].position;look.y=0;
                    if(look.sqrMagnitude>.01f)target=Quaternion.RotateTowards(target,Quaternion.LookRotation(look),12);
                }
                members[i].rotation=Quaternion.Slerp(members[i].rotation,target,Time.unscaledDeltaTime*4);
            }
        }
    }
}
