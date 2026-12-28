using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class GalleryReader
{
    readonly CorridorRules corridor=new CorridorRules();
    readonly List<TextMesh> tags=new List<TextMesh>();
    Transform passer,gateManager,returning,bar,workmate,cart,drawing;
    MeshFilter gateSign,gateReverse;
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
    bool gateTriggered,gateReady;
    float gateLift;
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
    void CounterLabel(string key,string caption){
        var p=At(key);
        var t=Group(caption,new Vector3(p.x,0,p.z),180);
        Part(t,"铭牌",new Vector3(0,p.y,0),new Vector3(.82f,.156f,.024f),"FFFFFF");
        Inscribe(t,new Vector3(0,p.y,.015f),caption,.083f);
    }
    void PrepareCorridor(){
        CounterLabel("backOffice","arch ribbon notch countermark");
        drawing=Part(null,"折纸 · 两个人影",Vector3.zero,new Vector3(.23f,.006f,.16f),"FFFFFF");
        drawing.gameObject.SetActive(false);
        var loc=At("station");
        cart=ParkCleaner(new Vector3(loc.x,0,loc.z));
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
        InstrumentModel.Load(gate,CastFile("PearlGate.glb"),owned);
        bar=gate.Find("Portcullis");
        gate.Find("Strands").SetParent(bar,false);
        // The gate has two submeshes, independent of the arch's four slots.
        var strands=bar.Find("Strands").GetComponent<MeshRenderer>();
        var beads=new[]{OfficeSilver(),Nacre(gate,gate.position+Vector3.up*.594f,gate.forward)};
        strands.sharedMaterials=beads;
        CoatFacets(strands.GetComponent<MeshFilter>(),beads,beads[1]);
        foreach(var section in new[]{bar,gate.Find("Piers")})
            section.GetComponent<MeshRenderer>().sharedMaterial=OfficeSilver();
        foreach(float dx in new[]{-1.4f,1.4f}){
            var basePoint=new Vector3(at.x+dx,0,at.z);
            posts.Add(Group("通行栏柱脚",basePoint));
            FloorShade(gate,new Vector3(dx,.001f,0),.58f,.46f);
        }
        var label=At("passSign").pos-gate.position;
        gateSign=Inscribe(gate,label+Vector3.forward*.15f,"threshold hold countermark track",.052f);
        gateReverse=Inscribe(gate,label-Vector3.forward*.15f,"threshold hold countermark track",.052f,true);
    }
    void SyncCorridor(){
        if(!cart)return;
        var state=story.S.workStatus;
        workmate.gameObject.SetActive(state=="working"||state=="awaiting_review");
        if(!gateReady){
            gateLift=story.CanPass?1:0;gateReady=true;
            bar.localPosition=Vector3.down*(gateLift*1.16f);
            bar.gameObject.SetActive(!story.CanPass);
        }
        string phrase=story.PassSign=="passOpen"?"threshold arch leaf track":
            story.PassSign=="passPaused"?"threshold strike absence track":"threshold hold countermark track";
        gateSign.sharedMesh=gateReverse.sharedMesh=Script(phrase);
    }
    void StepCorridor(string gesture){
        float dt=Mathf.Min(Time.unscaledDeltaTime,.08f);
        // Retract the whole panel into the floor. The piers and inscription stay put.
        float travel=Mathf.MoveTowards(gateLift,story.CanPass?1:0,dt/.58f);
        if(travel!=gateLift){
            gateLift=travel;
            bar.localPosition=Vector3.down*(Mathf.SmoothStep(0,1,travel)*1.16f);
            bar.gameObject.SetActive(travel<1);
        }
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
        // Keep the same world-space sweep with the shorter torso and planted feet.
        lean=Mathf.Lerp(lean,-swing*.102f/YahooScale,dt*6);
        Pose(cue==CorridorRules.Motion.ReadPaper||cue==CorridorRules.Motion.Inspect?28:cleaning?14:0,
             cue==CorridorRules.Motion.Point?19:aside?51:39+7*swing,pointAt?6:0);
        MoveCleaner(pointAt||look||cue==CorridorRules.Motion.Stop,aside,swing,dt);
        if(drawing.gameObject.activeSelf){
            drawing.rotation=worker.rotation*Quaternion.Euler(9,4,-22);
            drawing.position=Palm+drawing.rotation*new Vector3(.01f,-.016f,-.071f);
        }
    }
}
