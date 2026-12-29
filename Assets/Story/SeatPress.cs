using System;
using UnityEngine;
using A=UnityEngine.TextAnchor;
using R=UnityEngine.Rect;

public sealed partial class GalleryReader
{
    Transform pressRoot, sealKey;
    // Ordered from the lid down, identical to the radial layout in SeatInstruments.py.
    static readonly string[] drumNames={"Opinion","Filing","Evidence"};
    static readonly string[] ringNames={"审议意见","是否附上","当前材料"};
    static readonly string[] exhibitIds={"E07","E06","E08","E09","E10"};
    readonly Transform[] drums=new Transform[3];
    readonly float[] angles=new float[3],targets=new float[3];
    int activeRing,ringVote=-1,exhibit,dragRing=-1;
    float dragX,dragOffset,wheelNext,tipUntil;
    string pressTip;
    Vector3 sealRest,walkPosition;
    Quaternion walkRotation;
    float pressFov,pressNear;
    bool atPress,sealFromModel;
    string Exhibit=>exhibitIds[exhibit];
    bool Included=>story.S.hearingExhibits.Contains(Exhibit);
    float SealProgress=>story.S.verdict>=0?1:signKey==KeyCode.None?0:
        Mathf.Clamp01((Time.unscaledTime-signTime)/SignDuration);

    void BuildPress(){
        pressRoot=Group("第十四席 · 三层审议器",new Vector3(0,.902f,-3.72f));
        InstrumentModel.Load(pressRoot,CastFile("SeatPress.glb"),owned);
        FloorShade(pressRoot,Vector3.zero,.78f,.78f);
        FloorShade(pressRoot,Vector3.zero,.63f,.63f);
        for(int i=0;i<3;i++)drums[i]=pressRoot.Find(drumNames[i]);
        sealKey=pressRoot.Find("Seal");sealRest=sealKey.localPosition;
        SetSilver();
        ringVote=story.S.verdict;
        AlignDrums(true);
        sealKey.localPosition=sealRest-Vector3.up*(.013f*SealProgress);
    }
    void AlignDrums(bool snap=false){
        targets[0]=ringVote<0?-60:120*ringVote;
        targets[1]=Included?180:0;
        targets[2]=exhibit*72;
        for(int i=0;i<3;i++){
            if(!snap){
                targets[i]=angles[i]+Mathf.DeltaAngle(angles[i],targets[i]);
                continue;
            }
            angles[i]=targets[i];
            drums[i].localRotation=Quaternion.Euler(0,angles[i],0);
        }
    }
    bool PressPage(){
        if(!pressRoot||!pressRoot.gameObject.activeSelf||!StoryOpen||journal)return false;
        switch(story.Id){
            case "opinion":case "punish":case "defend":case "uncertain":case "abstain":
            case "sign":case "result0":case "result1":case "result2":return true;
            default:return false;
        }
    }
    void FramePress(){
        dragRing=-1;tipUntil=0;
        if(!PressPage()){LeavePress();return;}
        if(!atPress){
            walkPosition=transform.position;walkRotation=transform.rotation;
            pressFov=eye.fieldOfView;pressNear=eye.nearClipPlane;atPress=true;
            activeRing=0;ringVote=-1;exhibit=0;
            for(int i=1;i<exhibitIds.Length;i++)if(story.Has(exhibitIds[i])){exhibit=i;break;}
        }
        if(story.S.verdict>=0)ringVote=story.S.verdict;
        else if(story.Id!="opinion")ringVote=story.DraftIndex;
        AlignDrums();
        // Lens shift keeps the index column vertical in the left half of the screen.
        transform.SetPositionAndRotation(pressRoot.position+new Vector3(0,1.205f,-1.65f),
            Quaternion.LookRotation(new Vector3(0,-1.07f,1.65f)));
        FitPressView();
    }
    void FitPressView(){
        eye.fieldOfView=2*Mathf.Rad2Deg*Mathf.Atan(.352f/1.967f*Screen.height/(900*DesignScale));
        eye.ResetProjectionMatrix();
        var m=eye.projectionMatrix;
        m.m12=-72*DesignScale/Screen.height;
        m.m02=560*DesignScale/Screen.width;
        eye.projectionMatrix=m;
    }
    void LeavePress(){
        if(!atPress)return;
        atPress=false;dragRing=-1;
        transform.SetPositionAndRotation(walkPosition,walkRotation);
        eye.fieldOfView=pressFov;eye.nearClipPlane=pressNear;eye.ResetProjectionMatrix();
    }
    void StepPress(){
        if(atPress)FitPressView();
        if(!pressRoot.gameObject.activeSelf)return;
        float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);
        for(int i=0;i<3;i++){
            float target=targets[i]+(dragRing==i?dragOffset:0);
            angles[i]=Mathf.MoveTowards(angles[i],target,dt*640);
            drums[i].localRotation=Quaternion.Euler(0,angles[i],0);
        }
        var down=sealRest-Vector3.up*(.013f*SealProgress);
        sealKey.localPosition=Vector3.MoveTowards(sealKey.localPosition,down,dt*.09f);
    }

    Vector2 PressPoint(Vector3 local){
        Vector3 q=eye.WorldToScreenPoint(pressRoot.TransformPoint(local));
        return new Vector2(q.x-Screen.width*.5f,Screen.height*.5f-q.y)/DesignScale;
    }
    Vector2 PressMouse(){
        Vector2 p=Input.mousePosition;
        return new Vector2(p.x-Screen.width*.5f,Screen.height*.5f-p.y)/DesignScale;
    }
    // Intersect a resting lid plane, never the moving face: pressing must not
    // cancel just because the contact point goes down with the lid.
    bool OnSeal(Vector2 p){
        var ray=eye.ScreenPointToRay(new Vector3(Screen.width*.5f+p.x*DesignScale,Screen.height*.5f-p.y*DesignScale,0));
        if(ray.direction.y>=-.001f)return false;
        var c=pressRoot.position+Vector3.up*.293f;
        var d=ray.GetPoint((c.y-ray.origin.y)/ray.direction.y)-c;
        return d.sqrMagnitude<=.17f*.17f;
    }
    bool StillPressing(Vector2 p)=>atPress&&sealFromModel?OnSeal(p):signArea.Contains(p);
    Vector2 DrumPoint(int i)=>PressPoint(drums[i].localPosition-Vector3.forward*(.210f+.015f*i));
    int HitDrum(Vector2 p){
        // Follow the projected front arc, including the overhanging silver lip.
        int hit=-1;float best=58;
        for(int i=0;i<3;i++){
            var c=drums[i].localPosition;
            float radius=.210f+.015f*i;
            float u=(p.x-DrumPoint(i).x)/Mathf.Abs(PressPoint(c+Vector3.right*radius).x-DrumPoint(i).x);
            if(Mathf.Abs(u)>1.14f)continue;
            var edge=c-Vector3.forward*(radius*Mathf.Sqrt(Mathf.Max(0,1-u*u)));
            float dy=Mathf.Abs(PressPoint(edge).y-p.y);
            if(dy<best){best=dy;hit=i;}
        }
        return hit;
    }
    void HintPress(string message){pressTip=message;tipUntil=Time.unscaledTime+2.3f;}
    void TurnRing(int layer,int direction){
        if(story.Id!="opinion"||story.S.verdict>=0||direction==0)return;
        activeRing=layer;tipUntil=0;
        float prior=targets[layer];
        float step=layer==0?(ringVote<0?60:120):layer==1?180:72;
        if(layer==0){
            ringVote=(ringVote<0?(direction>0?0:2):(ringVote+direction+3)%3);
        }else if(layer==1){
            if(!story.ToggleSupplement(Exhibit)){
                HintPress(exhibit==0?"离岗记录必须保留，请转动下层选择补充材料。":"还没找到这份材料，暂时不能附上。");
                return;
            }
        }else{
            exhibit=(exhibit+direction+exhibitIds.Length)%exhibitIds.Length;
        }
        AlignDrums();
        // The two filing positions are exactly opposite. Keep the user's
        // direction through 180 degrees and when a drag crosses several stops.
        float travel=prior+direction*step;
        if(Mathf.Abs(travel-angles[layer])<=360)targets[layer]=travel;
        if(pages&&keyClick)pages.PlayOneShot(keyClick,.29f);
    }
    void DragDrum(Vector2 p,bool held){
        if(dragRing<0)return;
        if(!held){dragRing=-1;return;}
        float dx=dragX-p.x;
        const float step=62;
        // Keep the layer captured even if the pointer drifts over another track.
        while(Mathf.Abs(dx)>=step){
            int direction=dx>0?1:-1;
            TurnRing(dragRing,direction);dragX-=direction*step;dx=dragX-p.x;
        }
        dragOffset=dx*.60f;
    }
    void HandleRings(){
        Vector2 p=PressMouse();
        DragDrum(p,Input.GetMouseButton(0));
        if(dragRing>=0)return;
        if(Key(KeyCode.UpArrow))activeRing=(activeRing+2)%3;
        if(Key(KeyCode.DownArrow))activeRing=(activeRing+1)%3;
        if(Key(KeyCode.LeftArrow))TurnRing(activeRing,-1);
        if(Key(KeyCode.RightArrow))TurnRing(activeRing,1);
        for(int i=0;i<3;i++)if(Key((KeyCode)((int)KeyCode.Alpha1+i))){
            activeRing=0;ringVote=i;tipUntil=0;AlignDrums();
        }
        float scroll=Input.mouseScrollDelta.y;
        if(Mathf.Abs(scroll)>.1f&&Time.unscaledTime>=wheelNext){
            int i=HitDrum(p);
            if(i<0)for(int j=0;j<3;j++)if(DialRow(j).Contains(p))i=j;
            TurnRing(i<0?activeRing:i,scroll<0?1:-1);
            wheelNext=Time.unscaledTime+.13f;
        }
        if(Key(KeyCode.A)||Key(KeyCode.Return)||Key(KeyCode.Space))ReviewRings(false);
    }
    void ReviewRings(bool physical){
        if(ringVote<0){activeRing=0;HintPress("先转动上层，选择一项审议意见。");return;}
        // Use the original conditional speech and draft, including withdrawn receipts.
        Advance(ringVote);
        if(!physical)return;
        Advance(0);
        BeginSeal();
    }
    void BeginSeal(){
        if(story.Id!="sign"||story.S.verdict>=0)return;
        SelectOption(0,KeyCode.Mouse0);sealFromModel=true;
    }
    const float panelX=191,panelW=464;
    static R DialRow(int i)=>new R(panelX,-254+i*68,panelW,64);
    void PaintRings(){
        const float x=panelX,w=panelW;
        Write("离岗事件",x,-331,w-138,39,true);
        Caption("选择意见",x+w-128,-327,128,21,A.MiddleRight);
        ChapterRule(x,-281,w);
        string document=story.Has(Exhibit)?story.Docs[Exhibit].title:"还没找到　"+(exhibit+1)+" / "+exhibitIds.Length;
        string inclusion=exhibit==0?"必须附上":!story.Has(Exhibit)?"尚未取得":Included?"附上这份材料":"不附上";
        for(int i=0;i<3;i++){
            var row=DialRow(i);float cy=row.center.y;
            bool active=i==activeRing;
            if(active||row.Contains(mouse)||HitDrum(mouse)==i){
                Ink(new R(row.x-12,row.y+3,row.width+24,row.height-6),active?.085f:.04f);
                Bead(x-25,cy,active?7:5,active?1:.6f);
            }
            Write(ringNames[i],x,cy,112,22,active);
            bool movable=i!=1||exhibit!=0&&story.Has(Exhibit);
            if(movable)Write("←",x+122,cy,36,23,true,A.MiddleCenter);
            if(movable)Write("→",x+w-36,cy,36,23,true,A.MiddleCenter);
            string val=i==2?document:i==1?inclusion:ringVote<0?"请选择":story.Data.opinions[ringVote];
            Write(val,x+159,cy,w-197,24,active,A.MiddleCenter);
            Underline(130+i,row,x+159,w-197,cy+24,active||HitDrum(mouse)==i);
            if(Click(row)){
                if(!movable)activeRing=i;
                else if(mouse.x<x+159&&mouse.x>=x+112)TurnRing(i,-1);
                else if(mouse.x>x+w-42)TurnRing(i,1);
                else activeRing=i;
                return;
            }
        }
        string note=ringVote<0?story.Body:story.Nodes[story.Options[ringVote].to].text;
        if(Time.unscaledTime<tipUntil)note=pressTip;
        Paragraph(note,x,-16,w,105,22);
        Rule(x,82,w);
        var exhibits=story.S.hearingExhibits;
        Caption("随附材料",x,115,200,21);
        Caption(exhibits.Count+"  /  "+exhibitIds.Length,x+w-120,115,120,21,A.MiddleRight);
        for(int j=0;j<exhibits.Count;j++){
            float left=x+(j%2)*241,cy=151+(j/2)*30;
            Bead(left+5,cy,4,.7f);
            Write(story.Docs[exhibits[j]].title,left+19,cy,204,20);
        }
        string warn=story.Has("E10")&&!story.S.hearingExhibits.Contains("E10")?"未附探视回执。":"";
        Caption(warn+"签署后不能修改。",x,250,w,20);
        Write("A　核对意见",x,295,184,22,true);
        Write("B　返回材料清单",x+209,295,w-209,22,true);
        Underline(137,new R(x,273,185,50),x,136,316);
        Underline(138,new R(x+185,273,w-185,50),x+208,190,316);
        if(Click(new R(x,273,185,50))){ReviewRings(false);return;}
        if(Click(new R(x+185,273,w-185,50))){BackPanel();return;}
        Write("上下选层　　左右旋转　　或拖动转环",x,FooterY,w,20,false,A.MiddleCenter);
        Underline(139,R.zero,-411,262,FooterY+21,OnSeal(mouse),ringVote>=0);
        Write(ringVote<0?"转动上层选择意见":"按住顶部蹄印 0.8 秒签署",-625,FooterY,690,22,false,A.MiddleCenter);
    }
    void PaintPress(){
        bool choosing=story.Id=="opinion", signing=story.Id=="sign", sealedCase=story.S.verdict>=0;
        float top=-Screen.height*.5f/DesignScale,right=Screen.width*.5f/DesignScale;
        const float edge=143,x=panelX,w=panelW;
        lens.DrawGlass(new R(edge,top,right-edge,-2*top),.5f+edge/(2*right));
        if(Event.current.type==EventType.Repaint){
            var original=GUI.color;
            GUI.color=new Color(.043f,.063f,.09f,.54f);
            GUI.DrawTexture(new R(edge,top,right-edge,-2*top),Texture2D.whiteTexture);
            GUI.color=original;
        }
        var ev=Event.current;
        if(ev.type==EventType.MouseDown&&ev.button==0&&openedOn!=Time.frameCount){
            if((choosing||signing)&&OnSeal(mouse)){
                ev.Use();
                if(choosing)ReviewRings(true);else BeginSeal();
                return;
            }
            int k=choosing?HitDrum(mouse):-1; if(k>=0){
                ev.Use();activeRing=dragRing=k;dragX=mouse.x;dragOffset=0;return;
            }
        }
        if(choosing){PaintRings();return;}
        string title=signing?story.Who:sealedCase?"委员会决定":story.Data.opinions[ringVote];
        int size=signing?22:25;
        string text=signing?story.Body.Replace("、","\n　　　　　"):story.Body;
        float body=Mathf.Min(Measure(text,w,size),signing?334:190);
        const float step=58;
        int count=story.Options.Count;
        float start=-(66+body+36+step*count)*.5f-14;
        Write(title,x,start+12,w,35,true);
        ChapterRule(x,start+49,w);
        Copy(text,new R(x,start+66,w,body),size);
        float first=start+66+body+36;
        for(int i=0;i<count;i++){
            var row=new R(x,first+i*step,w,step);
            bool active=cursorIndex==i;
            if(signing&&i==0)signArea=row;
            if(Click(row)){SelectOption(i,KeyCode.Mouse0);return;}
            if(active)Bead(x-22,row.center.y,7,1);
            if(active||row.Contains(mouse))Ink(new R(row.x-8,row.y+3,row.width+16,row.height-6),active?.085f:.04f);
            if(count>1)Write((i+1).ToString("00"),x,row.center.y,50,20,active);
            string label=story.Options[i].label;
            if(!signing&&!sealedCase&&label=="继续")label="核对材料并签署";
            float indent=(count>1?66:0)+(active?9:0);
            Copy(label,new R(x+indent,row.y,w-indent,step),25);
            Underline(140+i,row,x+indent,Mathf.Min(w-indent,label.Length*25),row.yMax-4,active);
        }
        if(signing){
            Rule(x,FooterY-33,w);
            Ink(new R(x,FooterY-34,w*SealProgress,3),1);
            if(signKey!=KeyCode.None)Bead(x+w*SealProgress,FooterY-33,7,1);
        }
        string help=signing?(signKey==KeyCode.None?"按住 A 或蹄印 0.8 秒签署　松开取消":"正在签署　"+Mathf.FloorToInt(SealProgress*100)+"%　松开取消"):
            sealedCase?"已存入笔记的「署名档案」":"B　修改意见";
        Write(help,x,FooterY,w,20,false,A.MiddleCenter);
    }
}
