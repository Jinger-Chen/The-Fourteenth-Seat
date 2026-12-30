using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

public sealed partial class GalleryReader
{
    #pragma warning disable CS0649 // Deserialized from places.json
    [Serializable] sealed class VisitPoint {
        public string key,label,prop;
        [NonSerialized] public Bounds bounds;
        [NonSerialized] public MeshRenderer[] parts;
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
    Transform attendant,worker,visitor,slipInHand,stamp,folder,seatPlate;
    static readonly Vector3 TableCentre=new Vector3(0,.901f,0);
    Vector3 workerBase;
    Mesh poseMesh;
    Vector3[] restPose,pose;
    float headAngle,armAngle,turnAngle;
    Transform[] members;
    Quaternion[] seating;
    // Only raise the approach to a live hearing. The regular low camera
    // otherwise lines the witness up exactly behind the three silver rings.
    internal float HearingSightline(Vector2 where,float basis){
        if(!visitor||!visitor.gameObject.activeInHierarchy)return basis;
        return Mathf.Lerp(basis,Mathf.Max(basis,1.55f),Mathf.SmoothStep(0,1,Mathf.InverseLerp(8.6f,6.1f,where.magnitude)));
    }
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
        if(p.key=="host"&&story.Stage=="notice"&&Room==Hall)return "领取居留审议通知";
        return p.label;
    }
    // Test the visible components first. Two neighbouring shelves can fall
    // inside the same aim cone, especially when looking up from the aisle.
    VisitPoint HitExhibit(Ray ray){
        if(Room!=Hall||walker.FloorHeight>.25f)return null;
        VisitPoint hit=null;
        float nearest=float.PositiveInfinity;
        foreach(var p in stops){
            if(p.parts==null||p.reach<=0||(p.pos-transform.position).sqrMagnitude>p.reach*p.reach)continue;
            foreach(var r in p.parts){
                if(!r||!r.enabled||!r.gameObject.activeInHierarchy)continue;
                var box=r.bounds;box.Expand(.024f);
                if(box.IntersectRay(ray,out float distance)&&distance<nearest){nearest=distance;hit=p;}
            }
        }
        return hit;
    }
    void FindStop(){
        point=HitExhibit(new Ray(transform.position,transform.forward));
        if(point!=null){artwork=null;focus=null;return;}
        float best=.836f;
        if(artwork)best=Vector3.Dot((artwork.Hanging-transform.position).normalized,transform.forward)-.01f;
        if(focus)best=Vector3.Dot((focus.Rest-transform.position).normalized,transform.forward)-(focus.kind==ShelfVolume.Kind.Niche?0:.01f);
        foreach(var p in stops){
            if(!CanUse(p.key))continue;
            // Never select a point through the wooden cabinet from the main aisle.
            if(p.key=="backOffice"&&transform.position.x> -3.65f)continue;
            // No reading through the back or the side panel of a chair.
            if((p.key=="E02"||p.key=="E03")&&transform.position.x>.56f)continue;
            if(p.key=="E09"&&transform.position.z>22.1f)continue;
            if(p.key=="E10"){
                if(!receipt||!receipt.Facing(transform,false))continue;
                point=p;break;
            }
            Vector3 d=p.pos-transform.position;
            // The supervisor stands behind the beaded gate. Keep an approach from either side.
            if(p.key=="gate" && gateManager){
                var chest=gateManager.position+Vector3.up*p.y-transform.position;
                if(chest.sqrMagnitude<=p.reach*p.reach &&
                   (d.sqrMagnitude>p.reach*p.reach ||
                    Vector3.Dot(chest.normalized,transform.forward)>Vector3.Dot(d.normalized,transform.forward)))d=chest;
            }
            if(d.sqrMagnitude>p.reach*p.reach||d.sqrMagnitude<.02f)continue;
            var a=Vector3.Dot(d.normalized,transform.forward);
            if(!string.IsNullOrEmpty(p.prop) && (a<.977f||walker.FloorHeight>.25f))continue;
            // At this distance the sight lines to the witness and the press
            // are very close. Do not bias the press past a direct hit on Y-07.
            if(p.key=="y07"&&(a<.987f||transform.forward.y<.012f))continue;

            if(a<=best)continue;
            best=a;point=p;
        }
        if(point!=null){artwork=null;focus=null;}
    }
    internal bool StoryBlocks(Vector2 from,Vector2 to,float floor){
        if(!campaign||starting||floor>.25f||story==null)return false;
        if(Room==Arcade&&(!story.CanPass||gateLift<.985f)&&AcrossGate(from,to)){
            if(!story.CanPass&&Time.unscaledTime>gateCooldown){
                noticeLine="请查看银色立柱上的通行标记。";
                noticeUntil=Time.unscaledTime+2.6f;gateCooldown=noticeUntil;
            }
            return true;
        }
        if(BlocksSled(canister,from,to)||BlocksSled(cart,from,to))return true;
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
    // The points in places.json are on the cushion, 22 cm behind its front edge.
    // The seats slope 50 mm over a horizontal run of 716 mm. Turn the book
    // in that plane before laying it flat, so neither corner lifts off the seat.
    void SeatBook(VisitPoint p,float chairYaw,float skew,float length,float thickness){
        var seat=Quaternion.Euler(0,chairYaw,0)*Quaternion.Euler(Mathf.Atan2(.05f,.716f)*Mathf.Rad2Deg,0,0);
        var book=Group(p.label,p.pos+seat*Vector3.up*(thickness*.5f+.001f));
        book.rotation=seat*Quaternion.Euler(0,skew,0)*Quaternion.Euler(90,0,0);
        var mesh=BookForm.Make(length,thickness,false);
        owned.Add(mesh);
        book.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        book.gameObject.AddComponent<MeshRenderer>().sharedMaterial=BookCloth();
        // The chair already blocks walking. Move the hint and Y target with
        // the binding and let SyncStops handle its chapter visibility.
        displays.Add(p.key,book.gameObject);
        var center=book.position;
        p.x=center.x;p.y=center.y;p.z=center.z;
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
            Spine(.066f,.343f,"4C422D");
            Spine(.054f,.308f,"685240",0,.003f);
            if(!east)Spine(.072f,.328f,"3D3222");
            float start=x;
            float tilt=east?7:4;
            Spine(.038f,.257f,"FFFFFF",tilt,.002f);
            Spine(.043f,.272f,"FFFFFF",tilt);
            Spine(.042f,.284f,"FFFFFF",tilt,.003f);
            Spine(.049f,.297f,"FFFFFF",tilt,.001f);
            middle=(start+x)*.5f+.14f*Mathf.Tan(tilt*Mathf.Deg2Rad);
            x+=.30f*Mathf.Sin(tilt*Mathf.Deg2Rad);
            Spine(.074f,.337f,"453A2B");
            Spine(.053f,.314f,"604A37",0,.002f);
            Spine(.061f,.334f,"3A3426");
            if(east)Spine(.073f,.283f,"5A4E35",0,.003f);
        }
        var hit=row.TransformPoint(new Vector3(middle,.14f,0));
        p.x=hit.x;p.y=hit.y;p.z=hit.z;
    }
    void BuildStops(){
        var list=JsonUtility.FromJson<StopList>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"Story","places.json")));
        stops=Room==Hall?list.hall:Room==Arcade?list.arcade:list.chamber;
        foreach(var g in list.writing)letterforms[g.id]=g.segments;
        if(Room==Hall){
            var fittings=FindObjectsByType<MeshRenderer>();
            foreach(var p in stops){
                if(story.IsLoft(p.key))LoftCopy(p);
                if(string.IsNullOrEmpty(p.prop))continue;
                var go=GameObject.Find(p.prop);
                var surface=go?go.GetComponent<MeshRenderer>():null;
                if(go&&(!surface||!surface.enabled))surface=Array.Find(go.GetComponentsInChildren<MeshRenderer>(),r=>r.enabled);
                if(!surface){p.reach=0;continue;}
                p.bounds=surface.bounds;
                // The importer stores the tray, cups, lever and their fittings
                // as siblings in the same bay. Capture the group once on entry.
                if(p.key.StartsWith("cups")||p.key.StartsWith("pot")||p.key.StartsWith("switch"))
                    p.parts=Array.FindAll(fittings,r=>r.enabled&&(r.bounds.center-p.bounds.center).sqrMagnitude<.39f*.39f);
                else p.parts=Array.FindAll(go.GetComponentsInChildren<MeshRenderer>(),r=>r.enabled);
                var centre=p.bounds.center;
                p.x=centre.x;p.y=centre.y;p.z=centre.z;
            }
            attendant=Horse(Role.Host,"主人马",new Vector3(.96f,.003f,5.43f),204);
        }else if(Room==Arcade){
            var horse=GameObject.Find("橄榄西装马 · 静置角色");
            if(horse)Horse(Role.Host,"主人马",horse.transform.position,0,horse.transform);
            if(receipt){
                var slip=Array.Find(stops,p=>p.key=="E10");
                if(slip!=null){slip.x=receipt.Center.x;slip.y=receipt.Center.y;slip.z=receipt.Center.z;}
            }
            foreach(var p in stops){
                if(p.key=="E02")SeatBook(p,85,-13,.344f,.055f);
                if(p.key=="E03")SeatBook(p,85,11,.338f,.043f);
                if(p.key=="E04")DamagedGear(p);
                if(p.key=="E09")SeatBook(p,-11,-9,.351f,.052f);
            }
            var clerk=At("clerk");
            attendant=Horse(Role.Clerk,"登记员",new Vector3(clerk.x,0,clerk.z),167);
            // Aim the conversation and the journal bearing at the horse's chest.
            var chest=attendant.TransformPoint(0,0,.48f);
            clerk.x=chest.x;clerk.z=chest.z;
            worker=GameObject.Find("耶胡").transform;worker.name="Y-09";workerBase=worker.position;
            DressYahoo(worker,YahooForm.Yahoo09Action);
            At("y09").y*=YahooScale;
            BuildCleaner();
            PrepareCorridor();
        }else if(Room==Chamber){
            visitor=Actor(yahooSource,"Y-07",TableCentre,-90);
            DressYahoo(visitor,YahooForm.Yahoo07Action);
            FloorShade(visitor,Vector3.zero,.74f,.52f);
            At("y07").y=TableCentre.y+1.24f*YahooScale;
            slipInHand=FoldedNote(visitor,"折过的纸");
            BuildPress();
            // Inlay the seat number directly in the 58 mm reveal on the south rim.
            seatPlate=Group("第十四席 · 桌沿银字",new Vector3(0,.834f,-4.166f),180);
            PrintOn(seatPlate,"XIV",Vector3.zero,.164f,.057f).color=new Color(.83f,.88f,.94f);
            folder=Part(null,"署名档案",new Vector3(.62f,.914f,-3.81f),new Vector3(.36f,.017f,.245f),"FFFFFF");
            Part(folder,"签署线",new Vector3(.1f,.54f,-.29f),new Vector3(.54f,.09f,.02f),"554438");
            stamp=Part(null,"使者徽章",new Vector3(-.48f,.922f,-3.78f),new Vector3(.115f,.018f,.115f),"CAA059",PrimitiveType.Cylinder);
            var council=GameObject.Find("圆桌议员").transform;
            members=new Transform[council.childCount];seating=new Quaternion[members.Length];
            for(int i=0;i<members.Length;i++){
                members[i]=council.GetChild(i);seating[i]=members[i].rotation;
            }
        }
        SyncStops();
    }
    void SyncStops(){
        SyncLight();
        foreach(var pair in displays)pair.Value.SetActive(CanUse(pair.Key));
        if(Room==Arcade)SyncCorridor();
        if(visitor){
            visitor.gameObject.SetActive(story.Stage=="hearing2"||story.Stage=="invest2"||story.Stage=="notice");
            pressRoot.gameObject.SetActive(story.S.currentChapter>=2);
            seatPlate.gameObject.SetActive(story.S.currentChapter>=2);
            folder.gameObject.SetActive(story.S.currentChapter>=2);
            stamp.gameObject.SetActive(story.BadgeReturned||story.Stage=="invite");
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
    void Pose(float nod,float arm,float turn,bool pointing=false){
        if(!poseMesh||Vector3.Distance(transform.position,(worker?worker:visitor).position)>9)return;
        float t=Time.unscaledDeltaTime*4;
        headAngle=Mathf.Lerp(headAngle,nod,t);armAngle=Mathf.Lerp(armAngle,arm,t);turnAngle=Mathf.Lerp(turnAngle,turn,t);
        var neck=new Vector3(.23f,1.36f,0);var shoulder=shoulderPivot;
        var head=Quaternion.Euler(0,turnAngle,headAngle);var hand=Quaternion.Euler(0,0,armAngle);
        var note=visitor?slipInHand:drawing;
        bool holding=note&&note.gameObject.activeSelf;
        if(holding){
            note.localPosition=Vector3.right*lean+shoulder+hand*(PaperGrip-shoulder);
            note.localRotation=hand;
        }
        for(int i=0;i<pose.Length;i++){
            var p=restPose[i];
            bool onHead=poseHead!=null&&poseHead[i];
            float a=onHead?0:Mathf.InverseLerp(.01f,-.19f,p.x)*Mathf.InverseLerp(1.15f,1.34f,p.y);
            // The note, the pointing finger and the cleaner use distinct grips.
            if(holding&&p.x<-.33f&&p.y>1.4f)p=PinchPaper(p,pointing);
            else if(worker&&p.x<-.315f&&p.y>1.4f){
                float bend=Mathf.InverseLerp(-.397f,-.468f,p.x)*(1-dock);
                p.y-=.061f*bend;
                p.x+=.026f*bend;
                p.z-=.019f*bend;
            }
            float h=onHead?1:Mathf.InverseLerp(1.30f,1.53f,p.y)*(1-a);
            pose[i]=p+Vector3.right*(lean*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.57f,1.35f,p.y)))+(head*(p-neck)+neck-p)*h+(hand*(p-shoulder)+shoulder-p)*a;
        }
        poseMesh.vertices=pose;
        poseMesh.RecalculateNormals();
    }
    void StepScene(){
        string gesture=StoryOpen&&!journal?story.Gesture:"";
        if(visitor&&visitor.gameObject.activeSelf){
            bool defer=story.S.verdict==1;
            bool limited=story.Stage=="notice"&&!defer;
            slipInHand.gameObject.SetActive(!story.Has("E06")&&story.Stage!="notice");
            float face=Mathf.Atan2(transform.position.z,-transform.position.x)*Mathf.Rad2Deg;
            float yaw=gesture=="point"?-115:gesture=="empty"?-36:gesture=="give"?face-19:limited?-55:face;
            visitor.position=TableCentre;
            visitor.rotation=Quaternion.Slerp(visitor.rotation,Quaternion.Euler(0,yaw,0),Time.unscaledDeltaTime*4);
            Pose(gesture=="give"||gesture=="point"||defer?0:limited?22:15,
                 gesture=="point"?-6:gesture=="give"?39:limited?57:32,gesture=="give"?-4:0,gesture=="point"||gesture=="empty");
        }
        if(worker)StepCorridor(gesture);
        if(pressRoot)StepPress();
        if(members!=null){
            string speaker=StoryOpen&&!journal?story.Who:"";
            string seat=speaker=="议事主持者"?"01":speaker=="港口管理者"?"05":speaker=="劳动管理者"?"09":speaker=="反对居留的律师"?"03":"--";
            for(int i=0;i<members.Length;i++){
                var target=seating[i];
                if(members[i].name.StartsWith(seat,StringComparison.Ordinal)){
                    Vector3 look=(visitor.gameObject.activeSelf?visitor.position:transform.position)-members[i].position;look.y=0;
                    if(look.sqrMagnitude>.01f)target=Quaternion.RotateTowards(target,Quaternion.LookRotation(look),12);
                }
                members[i].rotation=Quaternion.Slerp(members[i].rotation,target,Time.unscaledDeltaTime*4);
            }
        }
    }
}
