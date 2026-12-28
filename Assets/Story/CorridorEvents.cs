using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class GalleryReader
{
    readonly CorridorRules corridor=new CorridorRules();
    readonly List<TextMesh> tags=new List<TextMesh>();
    Transform passer,gateManager,returning,bar,workmate,cart,tool,spare,drawing;
    MeshFilter gateSign,gateReverse,workSign;
    readonly Dictionary<string,int[]> letterforms=new Dictionary<string,int[]>();
    readonly Dictionary<string,Mesh> inscriptions=new Dictionary<string,Mesh>();
    // Paths use the original 12 by 16 Houy writing grid from HouySigns.json.
    Mesh Script(string text){
        if(inscriptions.TryGetValue(text,out var cached))return cached;
        var words=text.Split(' ');
        var vertices=new List<Vector3>();var faces=new List<int>();
        for(int i=0;i<words.Length;i++){
            int[] path=letterforms[words[i]];
            float cx=((words.Length-1)*.5f-i)*19;
            for(int j=0;j<path.Length;j+=4){
                Vector3 a=new Vector3(cx+6-path[j],8-path[j+1],0);
                Vector3 b=new Vector3(cx+6-path[j+2],8-path[j+3],0);
                var dir=(b-a).normalized;
                var normal=new Vector3(-dir.y,dir.x,0)*.94f;
                a-=dir*.44f;b+=dir*.44f;
                int q=vertices.Count;
                vertices.Add(a+normal);vertices.Add(a-normal);vertices.Add(b-normal);vertices.Add(b+normal);
                faces.AddRange(new[]{q,q+1,q+2,q,q+2,q+3});
            }
        }
        var mesh=new Mesh{name="慧骃文 "+text};
        mesh.SetVertices(vertices);mesh.SetTriangles(faces,0);mesh.RecalculateNormals();
        owned.Add(mesh);inscriptions.Add(text,mesh);return mesh;
    }
    MeshFilter Inscribe(Transform frame,Vector3 pos,string phrase,float height,bool reverse=false){
        var t=new GameObject("慧骃文").transform;
        t.SetParent(frame,false);t.localPosition=pos;
        if(reverse)t.localRotation=Quaternion.Euler(0,180,0);
        t.localScale=Vector3.one*(height/16);
        var filter=t.gameObject.AddComponent<MeshFilter>();filter.sharedMesh=Script(phrase);
        var mr=t.gameObject.AddComponent<MeshRenderer>();
        mr.sharedMaterial=Finish("292732");
        mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return filter;
    }
    float gateCooldown,gateTime=-1;
    bool gateTriggered;
    bool AcrossGate(Vector2 from,Vector2 to)=>CorridorRules.Crossing(to.x,from.y,to.y);
    VisitPoint At(string k)=>Array.Find(stops,x=>x.key==k);
    // TextMesh faces local -Z. Restrict the legibility of labels to their own side.
    TextMesh PrintOn(Transform frame,string caption,Vector3 pos,float maxWidth,float height){
        var obj=new GameObject("铭牌 · "+caption);
        obj.transform.SetParent(frame,false);obj.transform.localPosition=pos;
        obj.transform.localRotation=Quaternion.Euler(0,180,0);
        var t=obj.AddComponent<TextMesh>();t.font=GalleryType.Chinese;t.fontSize=72;
        t.characterSize=height*10/72;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;
        t.richText=false;t.text=caption;t.color=Color.white;
        var renderer=t.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=t.font.material;
        float size=renderer.localBounds.size.x;
        if(size>maxWidth)t.characterSize*=maxWidth/size;
        tags.Add(t);return t;
    }
    void Roster(Transform plate){
        int i=0;
        foreach(string row in story.Docs["E09"].body.Split('\n')){
            if(!row.StartsWith("Y-",StringComparison.Ordinal))continue;
            string id=row.Split('：')[0];
            float h=.121f-i++*.08f;
            Part(plate,id,new Vector3(-.124f,h,.032f),new Vector3(.214f,.067f,.004f),"48372F");
            PrintOn(plate,id,new Vector3(-.124f,h,.036f),.18f,.049f);
            Part(plate,"登记",new Vector3(.102f,h,.033f),new Vector3(.15f,.006f,.003f),"513624");
        }
    }
    void CounterLabel(string key,string caption){
        var p=At(key);
        var t=Group(caption,new Vector3(p.x,0,p.z),180);
        Part(t,"铭牌",new Vector3(0,p.y,0),new Vector3(.82f,.156f,.024f),"FFFFFF");
        Inscribe(t,new Vector3(0,p.y,.015f),caption,.083f);
    }
    void PrepareCorridor(){
        CounterLabel("officeSign","arch ribbon mirror volume");
        CounterLabel("backOffice","arch ribbon notch countermark");
        drawing=Part(null,"折纸 · 两个人影",Vector3.zero,new Vector3(.23f,.006f,.16f),"FFFFFF");
        drawing.gameObject.SetActive(false);
        var loc=At("station");cart=Group("西廊工具车",new Vector3(loc.x,0,loc.z),180);posts.Add(cart);
        Part(cart,"背板",new Vector3(0,.72f,0),new Vector3(.7f,1.05f,.054f),"593F2C");
        Part(cart,"托盘",new Vector3(0,.22f,.11f),new Vector3(.75f,.08f,.29f),"392923");
        for(int i=-1;i<=1;i+=2){
            Part(cart,"轮",new Vector3(.26f*i,.10f,.09f),new Vector3(.18f,.035f,.18f),"2B2324",PrimitiveType.Cylinder).localRotation=Quaternion.Euler(90,0,0);
            Part(cart,"挂钩",new Vector3(.15f*i,.94f,.087f),new Vector3(.027f,.038f,.13f),"BA9852");
        }
        Part(cart,"工位名签",new Vector3(0,1.10f,.031f),new Vector3(.46f,.124f,.007f),"FFFFFF");
        workSign=Inscribe(cart,new Vector3(0,1.10f,.038f),"volume notch track",.076f);
        tool=Handle(-.15f);spare=Handle(.15f);
        workmate=Actor(yahooSource,"Y-07 · 西廊工位",new Vector3(-9.14f,0,22.53f),-78);
        DressYahoo(workmate,YahooForm.Yahoo07Idle);
        passer=Horse(Role.Traveller,"经过画廊的慧骃",new Vector3(-6.92f,0,21.16f),90);
        posts.Remove(passer);passer.gameObject.SetActive(false);
        var at=At("gate");
        gateManager=Horse(Role.Supervisor,"劳动管理者",new Vector3(16.96f,0,at.z+1.2f),-36);
        returning=Actor(yahooSource,"Y-15 · 通道前",new Vector3(15.33f,0,at.z+2.95f),-90);
        DressYahoo(returning,YahooForm.Yahoo15Idle);
        posts.Remove(returning);
        var gate=Group("东侧通道",new Vector3(at.x,0,at.z));
        foreach(float x in new[]{-1.4f,1.4f}){
            Part(gate,"限行柱",new Vector3(x,.53f,0),new Vector3(.07f,1.06f,.07f),"A78648");
            Part(gate,"柱脚",new Vector3(x,.04f,0),new Vector3(.27f,.08f,.27f),"4C3734");
        }
        bar=Part(gate,"临时挡杆",new Vector3(0,.85f,0),new Vector3(2.77f,.049f,.039f),"825139");
        var label=At("passSign");
        var panel=Group("通行牌",new Vector3(label.x,0,label.z));
        Part(panel,"许可牌",new Vector3(0,1.06f,0),new Vector3(.65f,.15f,.036f),"FFFFFF");
        gateSign=Inscribe(panel,new Vector3(0,label.y,.021f),"threshold hold countermark track",.093f);
        gateReverse=Inscribe(panel,new Vector3(0,label.y,-.021f),"threshold hold countermark track",.093f,true);
    }
    Transform Handle(float x){
        var rod=Part(cart,"清洁工具",new Vector3(x,.61f,.112f),new Vector3(.024f,.64f,.027f),"B69961");
        Part(rod,"刷头",new Vector3(0,-.43f,0),new Vector3(8.4f,.1f,2.6f),"BEAA7E");return rod;
    }
    void SyncCorridor(){
        if(!cart)return;
        var state=story.S.workStatus;
        workmate.gameObject.SetActive(state=="working"||state=="awaiting_review");
        tool.gameObject.SetActive(true);spare.gameObject.SetActive(state=="awaiting_review");
        workSign.sharedMesh=Script(state=="working"?"volume notch track":
            state=="hearing"?"volume notch track hold":state=="awaiting_review"?"volume notch track mirror":
            state=="committee_restriction"?"volume notch track brace":"volume notch track absence");
        bar.gameObject.SetActive(!story.CanPass);
        string phrase=story.PassSign=="passOpen"?"threshold arch leaf track":
            story.PassSign=="passPaused"?"threshold strike absence track":"threshold hold countermark track";
        gateSign.sharedMesh=gateReverse.sharedMesh=Script(phrase);
    }
    void StepCorridor(string gesture){
        float dt=Mathf.Min(Time.unscaledDeltaTime,.08f);
        foreach(var t in tags){
            Vector3 delta=transform.position-t.transform.position;
            t.GetComponent<MeshRenderer>().enabled=delta.sqrMagnitude<12.25f&&Vector3.Dot(delta,t.transform.forward)<-.03f;
        }
        if(workmate.gameObject.activeSelf){
            float dy=story.S.workStatus=="working"?Mathf.Sin(Time.unscaledTime*1.46f)*.09f:0;
            workmate.position=new Vector3(-9.12f+dy,0,22.58f);
            workmate.rotation=Quaternion.Euler(0,story.S.workStatus=="working"?-15:-143,0);
        }
        if(!gateTriggered&&Vector3.Distance(transform.position,At("gate").pos)<6){
            gateTriggered=true;gateTime=0;
        }
        if(gateTime>=0){
            gateTime+=dt;
            float d=Mathf.SmoothStep(0,1,gateTime/1.86f)-Mathf.SmoothStep(0,1,(gateTime-3.15f)/1.8f);
            returning.position=new Vector3(15.33f,0,CorridorRules.GateZ+2.93f-2.22f*d);
            returning.rotation=Quaternion.Euler(0,-90+180*Mathf.SmoothStep(0,1,(gateTime-2.65f)/.7f),0);
            Vector3 follow=Vector3.Lerp(transform.position,returning.position,d)-gateManager.position;
            follow.y=0;
            if(follow.sqrMagnitude>.01f)gateManager.rotation=Quaternion.Slerp(gateManager.rotation,Quaternion.LookRotation(follow),dt*6);
            // The worker is turned back silently. The player can question the attendant.
        }
        var toward=workerBase-transform.position;
        bool near=toward.sqrMagnitude<32&&Vector3.Dot(transform.forward,toward.normalized)>.25f;
        var cue=corridor.Tick(dt,near,story.S.sawPassage,gesture=="board",StoryOpen&&(story.Id=="cleaner"||story.Id=="vacuum"),story.S.hint=="board"&&!story.Has("E09"));
        bool crossing=corridor.Passing>=0&&corridor.Passing<7.15f;
        passer.gameObject.SetActive(crossing);
        if(crossing){
            float u=corridor.Passage;
            passer.position=new Vector3(Mathf.Lerp(-7.86f,0,u),.003f+.014f*Mathf.Abs(Mathf.Sin(u*42)),21.16f+Mathf.SmoothStep(0,1,(u-.84f)/.16f)*1.02f);
            passer.rotation=Quaternion.Euler(0,90-90*Mathf.SmoothStep(0,1,(u-.82f)/.18f),0);
        }else if(corridor.Passing>=7.15f)story.MarkPassage();
        bool aside=cue==CorridorRules.Motion.Yield||gesture=="yield";
        bool pointAt=cue==CorridorRules.Motion.Point||cue==CorridorRules.Motion.FaceBoard;
        bool look=cue==CorridorRules.Motion.FacePlayer||cue==CorridorRules.Motion.ReadPaper;
        bool cleaning=cue==CorridorRules.Motion.Clean;
        var direction=look?transform.position-workerBase:At("E09").pos-workerBase;
        float yaw=pointAt||look?Mathf.Atan2(direction.z,-direction.x)*Mathf.Rad2Deg:aside?-31:cue==CorridorRules.Motion.Look?-57:-87;
        sweep=Mathf.MoveTowards(sweep,cleaning?1:0,dt*3.8f);
        float swing=sweep*Mathf.Sin(Time.unscaledTime*1.65f);
        if(motor)motor.volume=Mathf.MoveTowards(motor.volume,!cleaning||LibraryDoor.IsTransitioning?0:.21f,dt*.94f);
        worker.position=Vector3.Lerp(worker.position,workerBase+new Vector3(aside?-.17f:0,0,aside?.075f:0),dt*7);
        worker.rotation=Quaternion.Slerp(worker.rotation,Quaternion.Euler(0,yaw,0),dt*6);
        drawing.gameObject.SetActive(gesture=="board"&&(look||cue==CorridorRules.Motion.FaceBoard));
        // Shift weight through the hips instead of skating both feet.
        lean=Mathf.Lerp(lean,-swing*.102f,dt*6);
        Pose(cue==CorridorRules.Motion.ReadPaper||cue==CorridorRules.Motion.Inspect?28:cleaning?14:0,
             cue==CorridorRules.Motion.Point?26:aside?51:39+7*swing,pointAt?6:0);
        MoveCleaner(pointAt||look||cue==CorridorRules.Motion.Stop,aside,swing,dt);
        if(drawing.gameObject.activeSelf){
            drawing.rotation=worker.rotation*Quaternion.Euler(9,4,-22);
            drawing.position=Palm+drawing.rotation*new Vector3(.01f,-.016f,-.071f);
        }
    }
}
