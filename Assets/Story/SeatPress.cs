using System;
using UnityEngine;
using A=UnityEngine.TextAnchor;
using R=UnityEngine.Rect;

public sealed partial class GalleryReader
{
    Transform pressRoot, indexHand, sealKey;
    readonly Transform[] voteKeys=new Transform[3];
    readonly Vector3[] voteRest=new Vector3[3];
    readonly MeshRenderer[] sealLamps=new MeshRenderer[8];
    Vector3 sealRest, walkPosition;
    Quaternion walkRotation;
    Material pearl,litPearl;
    int litCount=-1;
    float pressFov,pressNear,needleAngle=-78;
    bool atPress;
    int hotVote=-1;
    bool pressPointer;

    void BuildPress(){
        pressRoot=Group("第十四席 · 审议压印机",new Vector3(0,.902f,-3.72f));
        InstrumentModel.Load(pressRoot,CastFile("SeatPress.glb"),owned);
        // Two soft contact shadows along the bevel, just above the stone.
        foreach(float side in new[]{-1f,1f})
            FloorShade(pressRoot,new Vector3(side*.128f,0,-.025f),.72f,.80f);
        for(int i=0;i<voteKeys.Length;i++){
            voteKeys[i]=pressRoot.Find("Vote"+i);voteRest[i]=voteKeys[i].localPosition;
        }
        indexHand=pressRoot.Find("Index");
        sealKey=pressRoot.Find("Seal");
        sealRest=sealKey.localPosition;
        for(int i=0;i<sealLamps.Length;i++)
            sealLamps[i]=pressRoot.Find("Lamp"+i).GetComponent<MeshRenderer>();
        pearl=sealLamps[0].sharedMaterial;
        litPearl=new Material(pearl){name="封卷 · 亮珠"};
        litPearl.SetFloat("_Mode",3);owned.Add(litPearl);
        needleAngle=story.S.verdict<0?-78:(story.S.verdict-1)*50;
    }
    bool PressPage(){
        if(!pressRoot||!pressRoot.gameObject.activeSelf||!StoryOpen||journal)return false;
        switch(story.Id){
            case "opinion":case "punish":case "defend":case "uncertain":case "abstain":
            case "sign":case "result0":case "result1":case "result2":return true;
            default:return false;
        }
    }
    // The player and camera share a transform. Only borrow it while modal,
    // then restore the exact pose before walking, gesturing or opening a file.
    void FramePress(){
        hotVote=-1;pressPointer=false;
        if(!PressPage()){LeavePress();return;}
        if(!atPress){
            walkPosition=transform.position;walkRotation=transform.rotation;
            pressFov=eye.fieldOfView;pressNear=eye.nearClipPlane;atPress=true;
        }
        var aim=pressRoot.position+new Vector3(.222f,.115f,0);
        transform.SetPositionAndRotation(aim+new Vector3(0,.944f,-.708f),
            Quaternion.LookRotation(new Vector3(0,-.8f,.6f)));
        eye.nearClipPlane=.025f;
        FitPressView();
    }
    void FitPressView(){
        // In a 1380 x 900 design frame the mechanism occupies the left 760 px.
        eye.fieldOfView=2*Mathf.Rad2Deg*Mathf.Atan(.355f/1.18f*Screen.height/(900*DesignScale));
    }
    void LeavePress(){
        if(!atPress)return;
        atPress=false;hotVote=-1;
        transform.SetPositionAndRotation(walkPosition,walkRotation);
        eye.fieldOfView=pressFov;eye.nearClipPlane=pressNear;
    }
    int LatchedVote=>story.S.verdict>=0?story.S.verdict:
        atPress&&story.Id!="opinion"?story.DraftIndex:-1;
    float SealProgress=>story.S.verdict>=0?1:signKey==KeyCode.None?0:
        Mathf.Clamp01((Time.unscaledTime-signTime)/SignDuration);

    void StepPress(){
        if(atPress)FitPressView();
        if(!pressRoot.gameObject.activeSelf)return;
        int chosen=LatchedVote;
        int preview=atPress&&story.Id=="opinion"?(hotVote>=0?hotVote:cursorIndex):-1;
        float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);
        for(int i=0;i<3;i++){
            var where=voteRest[i]-Vector3.up*(i==chosen?.023f:i==preview?.005f:0);
            voteKeys[i].localPosition=Vector3.MoveTowards(voteKeys[i].localPosition,where,.22f*dt);
        }
        float angle=chosen<0?-78:(chosen-1)*50;
        needleAngle=Mathf.MoveTowards(needleAngle,angle,430*dt);
        indexHand.localRotation=Quaternion.AngleAxis(needleAngle,new Vector3(0,.70f,-.714f));
        float pressure=SealProgress;
        sealKey.localPosition=Vector3.MoveTowards(sealKey.localPosition,sealRest-Vector3.up*(.032f*pressure),dt*.18f);
        int lights=Mathf.FloorToInt(pressure*sealLamps.Length);
        if(lights==litCount)return;
        litCount=lights;
        for(int j=0;j<sealLamps.Length;j++)
            sealLamps[j].sharedMaterial=j<litCount?litPearl:pearl;
    }

    // Project the unpressed cap, leaving the hit area stationary as it travels.
    // This is the same coordinate space as the journal's mouse and key handlers.
    Vector2 PressPoint(Vector3 local){
        Vector3 q=eye.WorldToScreenPoint(pressRoot.TransformPoint(local));
        return new Vector2(q.x-Screen.width*.5f,Screen.height*.5f-q.y)/DesignScale;
    }
    bool CapContains(int key,Vector2 pointer){
        Vector3 centre=key<0?sealRest+Vector3.up*.059f:voteRest[key]+Vector3.up*.037f;
        Vector2 c=PressPoint(centre);
        float radius=Vector2.Distance(c,PressPoint(centre+Vector3.right*.061f));
        var d=pointer-c;
        return d.x*d.x+d.y*d.y*1.4f<=radius*radius;
    }
    bool ClickCap(){
        Event ev=Event.current;
        if(openedOn==Time.frameCount||ev.type!=EventType.MouseDown||ev.button!=0)return false;
        ev.Use();return true;
    }
    bool sealFromModel;
    bool StillPressing(Vector2 p)=>atPress&&sealFromModel?CapContains(-1,p):signArea.Contains(p);
    static readonly string[] roman={"I","II","III"};
    void PaintPress(){
        bool choosing=story.Id=="opinion", signing=story.Id=="sign", sealedCase=story.S.verdict>=0;
        float top=-Screen.height*.5f/DesignScale,right=Screen.width*.5f/DesignScale;
        const float edge=143,x=191,w=464;
        lens.DrawGlass(new R(edge,top,right-edge,-2*top),.5f+edge/(2*right));

        // Use the same title, text block, selection mark and footer as other documents.
        string title=choosing?"记录审议意见":signing?story.Who:sealedCase?"委员会决定":story.Data.opinions[LatchedVote];
        int size=signing?22:25;
        // Stack the attachment titles under the first item in the narrow column.
        // Keep the original comma-separated list in the saved case record.
        string text=signing?story.Body.Replace("、","\n　　　　　"):story.Body;
        float body=Mathf.Min(Measure(text,w,size),signing?334:190);
        const float step=58;
        int count=story.Options.Count;
        float start=-(66+body+36+step*count)*.5f-14;
        Write(title,x,start+16,w,35,true);
        Copy(text,new R(x,start+66,w,body),size);
        float first=start+66+body+36;
        hotVote=-1;
        if((lastPointer-(Vector2)Input.mousePosition).sqrMagnitude>1){
            pressPointer=true;lastPointer=Input.mousePosition;
        }
        if(choosing){
            for(int i=0;i<3;i++){
                if(!CapContains(i,mouse))continue;
                hotVote=i;
                if(ClickCap()){SelectOption(i,KeyCode.Mouse0);return;}
            }
        }else if(signing&&CapContains(-1,mouse)){
            if(ClickCap()){
                SelectOption(0,KeyCode.Mouse0);sealFromModel=true;return;
            }
        }
        int hover=new R(x,first,w,count*step).Contains(mouse)?Mathf.FloorToInt((mouse.y-first)/step):-1;
        if(choosing&&hover>=0&&hover<3)hotVote=hover;
        if(signing&&CapContains(-1,mouse))hover=0;
        if(hotVote>=0)hover=hotVote;
        if(!pressPointer||signKey!=KeyCode.None){hover=-1;hotVote=-1;}
        for(int i=0;i<count;i++){
            var row=new R(x,first+i*step,w,step);
            bool physical=choosing&&i<3, seal=signing&&i==0;
            bool active=(hover>=0?hover:cursorIndex)==i;
            if(seal)signArea=row;
            if(Click(row)){SelectOption(i,KeyCode.Mouse0);return;}
            if(active)ChoiceMark(x,row.center.y);
            if(count>1)Write(physical?roman[i]:choosing?"B":(i+1).ToString("00"),x,row.center.y,50,20,active);
            string label=story.Options[i].label;
            if(!signing&&!choosing&&!sealedCase&&label=="继续")label="核对附件与签名";
            float indent=(count>1?66:0)+(active?9:0);
            Copy(label,new R(x+indent,row.y,w-indent,step),25);
        }
        string help=choosing?"按 1 / 2 / 3 或点击对应的蓝键":
            signing?(signKey==KeyCode.None?"按住 A 或 XIV 0.8 秒签署　松开取消":"正在签署　松开取消"):
            sealedCase?"已存入笔记的「署名档案」":"B　修改意见";
        Write(help,x,FooterY,w,20,false,A.MiddleCenter);
    }
}
