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
        hotVote=-1;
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
    static readonly Color pressInk=new Color(.018f,.028f,.060f,1f);
    static readonly Color pressGold=new Color(1,.83f,.54f);
    static readonly Color pressPaper=new Color(1,.96f,.84f);
    static readonly string[] roman={"I","II","III"};
    static void PressFill(R rect,Color c){
        if(Event.current.type!=EventType.Repaint)return;
        GUI.color=c;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void PaintPress(){
        bool choosing=story.Id=="opinion", signing=story.Id=="sign", sealedCase=story.S.verdict>=0;
        float top=-Screen.height*.5f/DesignScale,right=Screen.width*.5f/DesignScale;
        // A narrow docket keeps the actual table, all four keys and the dial in view.
        const float edge=143,x=188,w=454;
        PressFill(new R(edge,top,right-edge,-2*top),pressInk);
        PressFill(new R(edge+7,top,1.5f,-2*top),new Color(.78f,.62f,.35f,.8f));
        PressFill(new R(x,-321,w,1),pressGold);
        GUI.color=pressGold;
        Write("XIV     /     Y-07-D",x,-354,w,23,true);
        Write(sealedCase?"已封卷":signing?"待签署":"离岗事件",x,-354,w,21,false,A.MiddleRight);
        GUI.color=pressPaper;
        Write(choosing?"记录审议意见":signing?"核对并签署":sealedCase?"委员会决定":"核对意见",x,-265,w,37,true);
        GUI.color=Color.white;
        Copy(story.Body,new R(x,-215,w,signing?316:174),signing?21:25);
        hotVote=-1;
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
        bool response=!choosing&&!signing;
        if(response){
            GUI.color=pressGold;
            Write("记录意见　"+story.Data.opinions[LatchedVote],x,32,w,23,true);
            GUI.color=Color.white;
            if(!sealedCase)Copy("核对附件后，再按下红色压印钮。",new R(x,63,w,86),21);
        }
        float first=signing?116:choosing?-9:218,step=signing?59:74;
        for(int i=0;i<story.Options.Count;i++){
            var row=new R(x,first+i*step,w,step);
            bool physical=choosing&&i<3, seal=signing&&i==0;
            bool hovered=row.Contains(mouse);
            if(hovered&&physical)hotVote=i;
            bool active=hovered||cursorIndex==i||physical&&hotVote==i||seal&&CapContains(-1,mouse);
            if(seal)signArea=row;
            if(Click(row)){SelectOption(i,KeyCode.Mouse0);return;}
            PressFill(new R(x,row.y,w,1),new Color(.77f,.71f,.59f,.34f));
            if(active)PressFill(new R(x,row.y+2,w,step-3),new Color(.85f,.69f,.41f,.13f));
            if(seal)PressFill(new R(x,row.yMax-4,w*SealProgress,3),pressGold);
            GUI.color=active?pressGold:pressPaper;
            Write(physical?roman[i]:seal?"XIV":choosing?"‹":(i+1).ToString("00"),x,row.center.y,62,21,true,A.MiddleCenter);
            string label=seal?"长按签署并提交　0.8 秒":story.Options[i].label;
            if(response&&label=="继续"&&!sealedCase)label="核对附件与签名";
            Write(label,x+78,row.center.y,w-85,seal?23:24,active);
            GUI.color=Color.white;
        }
        string help=choosing?"点击蓝色按键　或按 1 / 2 / 3 选择":
            signing?(signKey==KeyCode.None?"按住红色压印钮或 A　松开可取消":"正在压印　松开可取消"):
            sealedCase?"已封卷　可在笔记中查看署名档案":"A　核对附件　　 B　修改意见";
        GUI.color=pressGold;
        Write(help,x,388,w,19);
        GUI.color=Color.white;
    }
}
