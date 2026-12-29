using System;
using System.Collections.Generic;
using UnityEngine;
using A=UnityEngine.TextAnchor;
using R=UnityEngine.Rect;

// The reader owns input, the pointer, and the existing camera blur for all panels.
public sealed partial class GalleryReader
{
    bool journal;
    int cursorIndex,section;
    int returnSection=-1,returnIndex;
    float manualHintUntil;
    const float SignDuration=.8f;
    KeyCode signKey;
    float signTime;
    Rect signArea;
    void CancelSigning(){signKey=KeyCode.None;signTime=0;sealFromModel=false;}
    // A signature always needs a new press on this page, never an inherited key.
    void SelectOption(int index,KeyCode input){
        if(index<0||index>=story.Options.Count)return;
        CancelSigning();
        if(story.Options[index].act!="sign"){Advance(index);return;}
        cursorIndex=index;signKey=input;signTime=Time.unscaledTime;
    }
    bool TickSigning(bool held,bool inside,float now){
        if(signKey==KeyCode.None)return false;
        if(!held||!inside||!StoryOpen||journal||story.Id!="sign"||cursorIndex<0||
            cursorIndex>=story.Options.Count||story.Options[cursorIndex].act!="sign"){
            CancelSigning();return false;
        }
        if(now-signTime<SignDuration)return true;
        CancelSigning();Advance(cursorIndex);return true;
    }
    bool RestoreJournal(){
        if(returnSection<0)return false;
        portrait?.Cancel();story.Close();journal=true;BeginPanel();
        SetSection(returnSection);
        cursorIndex=Mathf.Clamp(returnIndex,0,Mathf.Max(0,rows.Count-1));
        returnSection=-1;return true;
    }
    void BookJournal(){
        if(RestoreJournal())return;
        portrait?.Cancel();OpenJournal();SetSection(4);
        var id=inspected!=null?inspected.id:current?.id;
        cursorIndex=Mathf.Max(0,rows.IndexOf(id));
    }
    void BackPanel(){
        CancelSigning();
        if(!journal){
            if(AtEnd)return;
            switch(story.Id){
                case "restart":Talk("question");return;
                case "sign":case "punish":case "defend":case "uncertain":case "abstain":Talk("opinion");return;
                case "opinion":Talk("file");return;
                case "@fault":Talk("fault");return;
                case "@weight":Talk("weight");return;
                case "stay":case "proposal":case "leave":case "again":case "returnBadge":Talk("final");return;
                case "final":Talk("challenge");return;
            }
        }
        FinishPanel();
    }
    float panelSince;
    Vector2 lastPointer;
    readonly List<string> rows=new List<string>();
    static readonly string[] headings={"行程","港口事故","离岗事件","居留资格","书籍与画作","署名档案","阁楼手记"};
    bool KeepView=>campaign&&StoryOpen&&!journal&&story!=null&&!string.IsNullOrEmpty(story.Gesture)&&!story.Id.StartsWith("result",StringComparison.Ordinal);
    bool LockedBeat=>story.Gesture=="silence"&&Time.unscaledTime-panelSince<1.2f||
        story.Gesture=="board"&&Time.unscaledTime-panelSince<2.1f;
    bool AtEnd=>story.Id=="question"||story.Id.StartsWith("ending",StringComparison.Ordinal);
    void OpenJournal(){
        returnSection=-1;journal=true;BeginPanel();SetSection(0);
    }
    void SetSection(int index){
        section=(index+headings.Length)%headings.Length;rows.Clear();cursorIndex=0;
        if(section==0){
            rows.Add("task");rows.Add("controls");
            if(story.Stage=="end")rows.Add("ending");
            rows.Add("restart");
        }
        if(section>=1&&section<=3){
            foreach(var k in story.S.collectedEvidence){
                int group=k.StartsWith("N")||k=="E11"?3:string.CompareOrdinal(k,"E05")<=0?1:2;
                if(group==section)rows.Add(k);
            }
        }
        if(section==4){rows.AddRange(log.readBooks);rows.AddRange(log.viewedArt);}
        if(section==6)rows.AddRange(story.S.loftRead);
        if(section==5&&!string.IsNullOrEmpty(story.S.signedCaseRecord))rows.Add("signed");
    }
    string RowLabel(string key){
        switch(key){
            case "task":return "当前任务";
            case "controls":return "操作指南";
            case "restart":return "重新开始";
            case "ending":return "重看结局";
            case "signed":return "Y-07-D　审议记录";
        }
        if(story.Docs.TryGetValue(key,out var d))return d.title;
        if(catalog.TryGetValue(key,out var b))return b.zh.title;
        var print=Array.Find(works,p=>p.id==key);return print==null?key:print.title;
    }
    string Inventory=>story.S.hasResidentBadge?"正式居民徽章":story.S.hasEnvoyBadge?"使者徽章　公共议事协助资格":story.BadgeReturned?"使者徽章已归还":"";
    string RowText(string key){
        switch(key){
            case "restart":return "从穹顶大厅开始新的一次访问。确认前不会清空当前进度。";
            case "ending":return "重看最后的字幕，或回到居留审议。";
            case "signed":return story.SignedText;
        }
        if(story.Docs.TryGetValue(key,out var d))return story.DocText(key);
        if(catalog.TryGetValue(key,out var b))return b.zh.credit+"\n"+b.zh.zone+"\n\n"+b.zh.pages[0].text;
        var art=Array.Find(works,p=>p.id==key);return art==null?"":art.room+"\n\n"+art.caption;
    }
    void OpenRow(){
        if(rows.Count==0)return;
        string k=rows[cursorIndex];
        if(k=="ending"){Talk("ending"+Array.IndexOf(VisitorStory.Endings,story.S.endingType));return;}
        if(k=="restart"||story.Docs.ContainsKey(k)||section==4){
            returnSection=section;returnIndex=cursorIndex;
        }
        if(k=="restart"){Talk("resetVisit");return;}
        if(story.Docs.ContainsKey(k)){ReadDocument(k);return;}
        if(section==4){journal=false;mode=Mode.Index;selection=cursorIndex;returnToBook=false;Revisit();return;}
        // Task, controls and the signed record are already shown in full.
    }
    void HandlePanel(){
        if(openedOn==Time.frameCount||LockedBeat||asking)return;
        if(CanQuestion&&Key(KeyCode.Q)){BeginQuestion();return;}
        if(Key(KeyCode.B)||Key(KeyCode.Escape)||Key(KeyCode.Tab)){
            BackPanel();return;
        }
        if(journal){
            if(Key(KeyCode.LeftArrow))SetSection(section-1);
            if(Key(KeyCode.RightArrow))SetSection(section+1);
        }
        int len=journal?rows.Count:story.Options.Count;
        if(len<1)return;
        if(atPress&&story.Id=="opinion"){HandleRings();return;}
        if(Key(KeyCode.UpArrow)||Input.mouseScrollDelta.y>.1f){
            CancelSigning();cursorIndex=cursorIndex<0?len-1:(cursorIndex+len-1)%len;
        }
        if(Key(KeyCode.DownArrow)||Input.mouseScrollDelta.y<-.1f){
            CancelSigning();cursorIndex=(cursorIndex+1)%len;
        }
        if(signKey!=KeyCode.None){
            Vector2 pos=Input.mousePosition;
            pos.y=Screen.height-pos.y;
            pos=(pos-new Vector2(Screen.width,Screen.height)*.5f)/DesignScale;
            if(TickSigning(Input.GetKey(signKey),signKey!=KeyCode.Mouse0||StillPressing(pos),Time.unscaledTime))return;
        }
        var input=Key(KeyCode.A)?KeyCode.A:Key(KeyCode.Return)?KeyCode.Return:
            Key(KeyCode.Space)?KeyCode.Space:journal&&Key(KeyCode.Y)?KeyCode.Y:KeyCode.None;
        if(input!=KeyCode.None){
            if(journal)OpenRow();else SelectOption(cursorIndex,input);
            return;
        }
        if(!journal){
            for(int i=0;i<Mathf.Min(len,9);i++){
                var number=(KeyCode)((int)KeyCode.Alpha1+i);
                if(Key(number)){SelectOption(i,number);return;}
            }
        }
    }
    string Assistance(){
        string k=story.Stage;
        if(k=="end")return "在行程中重看结局，可以返回最后的选择。";
        if(Room==Chamber){
            if(k=="invite"||k=="notice"||k=="stay"||k=="welcome"||k=="dock")return "背对圆桌，乘电梯回画廊。";
            if(k=="invest1"&&!(story.Has("E02")&&story.Has("E03"))||k=="weight"&&!story.Has("E03"))return "乘电梯回画廊。沿主廊走，留意两把黑白条纹扶手椅上的白书。";
            if(k=="invest2"&&!story.Has("E07"))return "可以先抬头看向桌心的 Y-07，再乘电梯回画廊。公示架在珠帘附近。";
            return "走向圆桌，面向桌面按 "+StopKey(At("desk"))+"。"+
                (k=="invest2"?"抬头看桌心的 Y-07，低头看桌沿的审议器。":"");
        }
        if(Room==Hall)return k=="welcome"||k=="dock"||k=="notice"?"慧骃屋主在珠帘右侧。":"主廊在珠帘另一侧。";
        if(k=="invest2"||k=="challenge"){
            if(story.Has("E10"))return "回执已收录 · "+story.ExhibitStatus("E10")+"。";
            if(story.WestLead=="E10")return "回执放在写字柜前的踏垫上方。";
            if(story.WestLead=="clerk")return "向写字柜旁穿绿色外套的灰色慧骃按 X，询问调配情况。";
            if(story.WestLead=="E09")return "看写字柜旁的黑白条纹扶手椅，对着白书按 Y。";
            return "主廊两把黑白条纹椅对面是西廊。那里有位耶胡在清扫。";
        }
        if((k=="invest1"&&!story.HasPortPair)||(k=="weight"&&!story.Has("E03")))
            return "主廊两把黑白条纹扶手椅上各有一本白书。靠近后按 Y。";
        if(k=="stay")return "从电梯往珠帘走，在两把黑白条纹椅前右转。";
        if(k=="invite")return "从电梯往珠帘方向走，留意戴侦探帽、系蓝领带的慧骃屋主。";
        if(k=="notice"||k=="welcome"||k=="dock")return "沿主廊走到珠帘，穿过去就是穹顶大厅。";
        return "电梯和珠帘位于主廊两端，蹄形桌在两把黑白条纹椅的北侧。";
    }
    string Direction(){
        var k=story.Stage;string dest=null;
        if(Room==Hall)dest=k=="notice"||k=="welcome"||k=="dock"?"host":"curtain";
        if(Room==Arcade){
            dest="lift";
            if(k=="welcome"||k=="dock"||k=="notice")dest="curtain";
            if(k=="invite")dest="host";
            if((k=="invest1"||k=="weight")&&!story.Has("E03"))dest="E03";
            if(k=="invest1"&&!story.Has("E02"))dest="E02";
            if(k=="invest2"&&!story.Has("E07"))dest="notice";

            if(k=="stay")dest="y09";
        }
        if(Room==Chamber){
            dest=story.Council=="table"||story.Council=="missing"||
                k=="invest1"&&(!story.Has("E02")||!story.Has("E03"))||k=="weight"&&!story.Has("E03")?"lift":"desk";
        }
        string line=Bearing(dest);
        var lead=story.WestLead;
        if(Room==Arcade&&lead!="")line+="　　 可选 · "+Bearing(lead);
        return line;
    }
    string Bearing(string dest){
        var p=Array.Find(stops,t=>t.key==dest);
        var target=p!=null?p.pos:Room==Chamber?new Vector3(0,0,-10.92f):
            Room==Hall?new Vector3(0,0,7.58f):new Vector3(0,0,dest=="lift"?39.33f:0);
        var d=target-transform.position;d.y=0;
        var a=Vector3.SignedAngle(Vector3.ProjectOnPlane(transform.forward,Vector3.up),d,Vector3.up);
        string rel=Mathf.Abs(a)>140?"身后":Mathf.Abs(a)<20?"前方":a<0?"左侧":"右侧";
        return (p==null?(dest=="lift"?"电梯":"珠帘"):StopName(p))+"　"+rel+"　"+Mathf.CeilToInt(d.magnitude)+" 米";
    }
    void WalkLine(string text,float center,int size,float alpha=1f){
        var f=Face(size,false,A.MiddleCenter,true);
        Rect r=new Rect(0,center-f.fontSize,Screen.width,2*f.fontSize);
        var old=GUI.color;GUI.color=new Color(0,0,0,.82f*alpha);r.y+=1.5f;GUI.Label(r,text,f);
        GUI.color=new Color(1,1,1,alpha);r.y-=1.5f;GUI.Label(r,text,f);GUI.color=old;
    }
    void PaintWalk(){
        if(Event.current.type!=EventType.Repaint)return;
        if(!walker.HudVisible&&Time.unscaledTime>=manualHintUntil)return;
        float k=DesignScale;
        if(Time.unscaledTime<taskUntil&&story.Stage!="end"){
            string task=story.Task;
            if(Room==Arcade&&story.Stage=="invest2"&&!story.Has("E07"))task="在珠帘旁的公示架按 Y，查阅离岗公示。";
            if(Room==Chamber&&story.Stage=="weight"&&story.Has("E03"))task="清单已在手里，按 X 出示货物重量清单。";
            if(Room==Chamber&&story.Stage=="invest1"&&story.HasPortPair)task="在桌前按 X，分别出示维修登记册和重量清单。";
            else if(Room==Chamber&&story.Stage=="invest2"&&story.Has("E07"))task="按 X 进入第十四席，选择要随意见一起提交的材料。也可以继续调查。";
            else if(Room==Chamber&&story.Stage=="hearing1")task="走向圆桌，按 X 听取港口管理者的陈述。";
            else if(Room==Chamber&&story.Stage=="hearing3")task="靠近桌沿按 X，站到 Y-07 先前所在的桌面中央。";
            WalkLine(task,55*k,23);
            WalkLine(Direction(),92*k,20);
        }
        if(saveError!=null)WalkLine(saveError,130*k,22);
        if(!walker.HudVisible)return;
        if(Time.unscaledTime<noticeUntil&&!string.IsNullOrEmpty(noticeLine))WalkLine(noticeLine,Screen.height-144*k,22);
        else noticeLine=null;
        if(point!=null)WalkLine(StopKey(point)+"　 "+StopName(point),Screen.height-FooterInset*k,27);
        else if(!HasBookPrompt&&walker.DoorInReach!=null){
            if(walker.DoorInReach.IsPanelDoor)LiftHints.Lobby();
            else WalkLine(Room==Hall?"E　 前往画廊":"E　 返回穹顶大厅",Screen.height-FooterInset*k,25);
        }else if(!HasBookPrompt&&Time.unscaledTime<taskUntil)
            WalkLine("方向键　行走　　 J　方向　　 Tab　调查笔记",Screen.height-FooterInset*k,21);
    }
    // Measure in physical pixels to preserve the original CJK font at every scale.
    GUIStyle Block(int size,bool center=false){
        return new GUIStyle{font=GalleryType.Chinese,fontSize=Mathf.Max(12,Mathf.RoundToInt(size*DesignScale)),
            wordWrap=true,richText=false,alignment=center?A.MiddleCenter:A.MiddleLeft,normal={textColor=Color.white}};
    }
    float Measure(string text,float width,int size){
        return Block(size).CalcHeight(new GUIContent(text),width*DesignScale)/DesignScale+8;
    }
    void Copy(string text,R box,int size,bool center=false){
        if(Event.current.type!=EventType.Repaint)return;
        float k=DesignScale;var pos=GUI.matrix.MultiplyPoint3x4(box.position);
        var r=new R(Mathf.Round(pos.x),Mathf.Round(pos.y),box.width*k,box.height*k);
        var style=Block(size,center);
        while(style.fontSize>11&&style.CalcHeight(new GUIContent(text),r.width)>r.height)style.fontSize--;
        var m=GUI.matrix;GUI.matrix=Matrix4x4.identity;GUI.Label(r,text,style);GUI.matrix=m;
    }
    void PaintPanel(){
        var ev=Event.current;if(!asking&&ev.type!=EventType.MouseDown&&ev.type!=EventType.Repaint)return;
        var m=GUI.matrix;var c=GUI.color;var depth=GUI.depth;
        float k=DesignScale;var mid=new Vector2(Screen.width*.5f,Screen.height*.5f);
        ReadPointer(ev,mid,k);
        GUI.depth=-65;GUI.color=Color.white;
        if(KeepView&&!atPress){
            try{PaintGesture(ev);}
            finally{GUI.matrix=m;GUI.depth=depth;GUI.color=c;}
            return;
        }
        GUI.matrix=Matrix4x4.TRS(mid,Quaternion.identity,new Vector3(k,k,1));
        try{if(!atPress)PageShade();if(asking)PaintQuestion();else if(atPress)PaintPress();else if(journal)PaintJournal();else PaintConversation();}
        finally{GUI.matrix=m;GUI.depth=depth;GUI.color=c;}
    }
    // Leave the camera untouched while actors are communicating with gestures.
    void PaintGesture(Event ev){
        if(LockedBeat)return;
        float delay=story.Gesture=="board"?2.1f:story.Gesture=="silence"?1.2f:.12f;
        float opacity=Mathf.SmoothStep(0,1,(Time.unscaledTime-panelSince-delay)/.20f);
        int n=story.Options.Count;
        float scale=DesignScale,step=48*scale;
        float first=Screen.height-FooterInset*scale-(n-1)*step;
        if(story.Id=="lastShift"&&ev.type==EventType.Repaint)
            WalkLine("Y-07　"+story.S.secondCaseOutcome,first-55*scale,23,opacity);
        Vector2 pointer=Input.mousePosition;
        bool moved=(lastPointer-pointer).sqrMagnitude>1;
        if(moved)lastPointer=pointer;
        for(int i=0;i<n;i++){
            float y=first+i*step;
            var area=new R(Screen.width*.5f-272*scale,y-step*.5f,544*scale,step);
            if(!area.Contains(ev.mousePosition))continue;
            if(moved)cursorIndex=i;
            if(ev.type==EventType.MouseDown&&ev.button==0&&openedOn!=Time.frameCount){
                ev.Use();Advance(i);return;
            }
        }
        if(ev.type!=EventType.Repaint)return;
        for(int i=0;i<n;i++){
            bool chosen=i==cursorIndex;
            string label=(chosen?"A　":"")+story.Options[i].label;
            WalkLine(label,first+i*step,chosen?27:23,opacity);
            float cy=(first+i*step-Screen.height*.5f)/scale;
            float half=Mathf.Min(263,label.Length*12f);
            var matrix=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector2(Screen.width,Screen.height)*.5f,Quaternion.identity,Vector3.one*scale);
            Underline(110+i,new R(-272,cy-24,544,48),-half,2*half,cy+20,chosen,opacity>.5f);
            GUI.matrix=matrix;
        }
    }
    // White strokes transcribe the two figures on E06 without naming either one.
    void Sketch(){
        void Stroke(float x,float y,float u,float v,float width=2.5f){
            var a=new Vector2(x,y);var b=new Vector2(u,v);var old=GUI.matrix;
            GUI.matrix=old*Matrix4x4.TRS(a,Quaternion.Euler(0,0,Mathf.Atan2(v-y,u-x)*Mathf.Rad2Deg),Vector3.one);
            GUI.DrawTexture(new R(0,-width*.5f,(b-a).magnitude,width),Texture2D.whiteTexture);GUI.matrix=old;
        }
        void Loop(float x,float y,float rx,float ry,float wobble){
            Vector2 last=default;
            for(int i=0;i<=18;i++){
                float a=i/18f*Mathf.PI*2;float f=1+.068f*Mathf.Sin(3*a+wobble);
                var p=new Vector2(x+rx*Mathf.Cos(a)*f,y+ry*Mathf.Sin(a)*f);
                if(i!=0)Stroke(last.x,last.y,p.x,p.y);last=p;
            }
        }
        for(int j=0;j<2;j++){
            float x=-440+161*j,y=j==0?0:13;
            Loop(x,y-102,32,37,j+1);Stroke(x,y-64,x-5,y+45,3);
            Stroke(x-5,y+45,x-42,y+119);Stroke(x-5,y+45,x+40,y+114);
            Stroke(x-65,y+12,x,y-37);Stroke(x,y-37,x+62,y+12);
        }
        for(int j=0;j<3;j++)Loop(-185+4*j,-99-j*2,23+j*2,29+j*2,j);
    }
    void PaintConversation(){
        bool ending=AtEnd;
        bool viewSlip=story.Id=="@E10"&&receipt;
        bool viewSketch=story.Id=="@E06";
        bool loft=story.Id.StartsWith("@L");
        if(examining!=null){
            if(Event.current.type==EventType.Repaint)GUI.DrawTexture(new R(-681,-312,672,576),propPortrait.Picture);
            Write(story.Who,43,-170,592,47,true);
            ChapterRule(43,-126,592);
            Paragraph(story.Body,43,-89,592,400,30);
            var back=Slot(4);
            Write("[B]　返回",back.x,FooterY,back.width,24,back.Contains(mouse),A.MiddleCenter);
            Underline(14,back,back.center.x-59,118,FooterY+22);
            if(Click(back))BackPanel();
            return;
        }
        bool side=viewSlip||viewSketch||loft;
        bool doc=loft||story.Id.StartsWith("@E")||story.Id.StartsWith("@N")||story.Id=="archive"||story.Id=="sign"||story.Id=="petition";
        int n=story.Options.Count;
        int size=doc?25:ending?37:30;
        float w=side?615:doc?885:978;
        float textHeight=Mathf.Clamp(Measure(story.Body,w,size),70,doc?420:184);
        float row=n>5?46:58;
        float header=ending?60:85;
        float space=35;
        bool evidence=story.Id=="@fault"||story.Id=="@weight";
        float fixedHeight=header+space+n*row+(evidence&&n>1?155:0);
        textHeight=Mathf.Min(textHeight,Mathf.Max(65,674-fixedHeight));
        float total=fixedHeight+textHeight;
        float top=-total*.5f-18;
        float x=side?15:-w*.5f;
        if(!ending)ChapterRule(x,top+58,w);
        if(viewSlip&&Event.current.type==EventType.Repaint)
            receipt.DrawWriting(new R(-645,-186,594,396));
        if(viewSketch&&Event.current.type==EventType.Repaint)Sketch();
        if(loft&&Event.current.type==EventType.Repaint){
            var key=story.Id.Substring(1);
            var plate=BindingPlate(key);
            var area=key=="L03"?new R(-638,-201,570,367):new R(-520,-269,350,504);
            if(plate)GUI.DrawTexture(area,PrintImage(plate),ScaleMode.ScaleToFit,true);
        }
        if(!string.IsNullOrEmpty(story.Who))
            Write(story.Who,x,top+19,w,doc?36:30,true,ending?A.MiddleCenter:A.MiddleLeft);
        Copy(story.Body,new R(x,top+header,w,textHeight),size,ending);
        float y=top+header+textHeight+space;
        if(LockedBeat)return;
        Vector2 pointer=Input.mousePosition;
        if((lastPointer-pointer).sqrMagnitude>1){
            lastPointer=pointer;
            if(signKey==KeyCode.None&&story.Id!="opinion"&&new R(x,y,w,n*row).Contains(mouse))cursorIndex=Mathf.Clamp(Mathf.FloorToInt((mouse.y-y)/row),0,n-1);
        }
        for(int i=0;i<n;i++){
            var b=new R(x,y+i*row,w,row);
            bool active=cursorIndex==i;
            bool signature=story.Options[i].act=="sign";
            if(signature)signArea=b;
            if(Click(b)){SelectOption(i,KeyCode.Mouse0);return;}
            string label=story.Options[i].label;
            if(signature)label+="　　长按 A 或按住此处 0.8 秒";
            if(signature&&signKey!=KeyCode.None&&Event.current.type==EventType.Repaint){
                var progress=Mathf.Clamp01((Time.unscaledTime-signTime)/SignDuration);
                GUI.DrawTexture(new R(x+66,b.yMax-5,(w-66)*progress,3),Texture2D.whiteTexture);
            }
            if(n==1&&label=="继续"&&string.IsNullOrEmpty(story.Options[i].to))label="返回";
            if(active&&!ending){
                Ink(new R(x-9,b.y+3,w+9,row-6),.06f);
                Bead(x-23,b.center.y,7,1);
            }
            if(!ending&&n>1)Caption((i+1).ToString("00"),x+5,b.center.y,50,21,A.MiddleLeft,active?1:.64f);
            var line=ending?b:new R(x+(n>1?66:0),b.y,w-(n>1?66:0),row);
            if(active&&!ending)line.xMin+=9;
            Copy(label,line,n>5?23:25,ending);
            if(!signature||signKey==KeyCode.None){
                float span=Mathf.Min(line.width,Width(Face(n>5?23:25,false,A.MiddleLeft,true),new GUIContent(label)));
                Underline(50+i,b,ending?b.center.x-span*.5f:line.x,span,b.yMax-5,active);
            }
        }
        if(evidence&&cursorIndex<n-1){
            var k=story.S.collectedEvidence.Find(key=>story.Docs[key].title==story.Options[cursorIndex].label);
            if(k!=null)Copy(story.Docs[k].body,new R(x,y+n*row+16,w,138),21);
        }
        if(ending)return;
        if(story.Id=="sign"){
            Write("按住 A 签署",x,FooterY,w,21,false,A.MiddleCenter);
            if(FootAction(99,269,190,"B","修改意见"))BackPanel();
            return;
        }
        if(n>1)Caption("上下键　选择",CanQuestion?-414:-336,FooterY,176,21,A.MiddleCenter);
        if(n>0&&FootAction(97,n==1?-103:CanQuestion?-113:-18,185,"A","确认",cursorIndex>=0)){
            SelectOption(cursorIndex,KeyCode.Mouse0);return;
        }
        if(FootAction(99,n==1?103:CanQuestion?92:217,185,"B","返回")){BackPanel();return;}
        if(CanQuestion&&FootAction(98,351,234,"Q","自由提问"))BeginQuestion();
    }
    static readonly string[] emptySection={
        "", "查到港口事故的材料后，可以在这里回看。", "读过的离岗记录和探视回执会收在这里。",
        "有关居留资格的材料会收在这里。", "读完一本书或看过一幅画，就能在这里重温。",
        "签署审议意见后，可以在这里核对当时提交的材料。",
        "沿书库南侧弯梯上楼，看看两座桥尽头和北侧环廊的书柜。"
    };
    static readonly (string key,string meaning)[] shortcuts={
        ("方向键","行走"),("Shift","快走"),("鼠标","观察"),("单击","锁定视角"),
        ("X","交谈"),("Y","阅读与查看"),("Q","自由提问"),("回车","发送问题"),
        ("A","确认选择"),("B / Esc","返回"),("Tab","调查笔记"),("J","任务与方向"),
        ("E","过门或乘电梯"),("F","电梯直达"),("L","切换书画语言"),("长按 A","签署意见")
    };
    void PaintControls(){
        for(int i=0;i<shortcuts.Length;i++){
            float x=-113+(i%2)*359,y=-84+(i/2)*39;
            var item=shortcuts[i];
            Caption(item.key,x,y,104,22);
            Write(item.meaning,x+115,y,218,23);
        }
        Rule(-113,214,693);
        Caption("在电梯内看向空处，长按 E 跳过行程。", -113,247,693);
        Caption("审议时上下选层，左右旋转。长按蹄印或 A 签署并保存。",-113,279,693);
    }
    void PaintJournal(){
        const float x=-580,w=1160;
        Write("调查笔记",x,-333,428,43,true);
        Caption(story.Quest.title,115,-329,465,24,A.MiddleRight);
        ChapterRule(x,-284,w);
        float pitch=w/headings.Length;
        for(int i=0;i<headings.Length;i++){
            var box=new R(x+i*pitch,-268,pitch,65);
            if(Click(box)){SetSection(i);return;}
            bool active=section==i;
            Caption(headings[i],box.x,box.center.y,box.width,25,A.MiddleCenter,active||box.Contains(mouse)?1:.67f);
            float span=headings[i].Length*25;
            Underline(70+i,box,box.center.x-span/2,span,-210,active);
        }
        if(rows.Count==0){
            Write("尚无记录",x,-9,w,30,true,A.MiddleCenter);
            Caption(emptySection[section],x,57,w,23,A.MiddleCenter);
        }else{
            int start=Mathf.Clamp(cursorIndex-4,0,Mathf.Max(0,rows.Count-9));
            Ink(new R(-164,-160,Mathf.Max(1/DesignScale,1),448),.26f);
            for(int i=start;i<Mathf.Min(rows.Count,start+9);i++){
                var line=new R(x,-169+(i-start)*51,389,50);
                string title=RowLabel(rows[i]);
                bool active=i==cursorIndex;
                if(Click(line)){if(active)OpenRow();else cursorIndex=i;return;}
                if(active||line.Contains(mouse))Ink(line,active?.09f:.045f);
                if(active)Bead(x+16,line.center.y,7,1);
                Write(title,x+37,line.center.y,342,25,active);
                Underline(82+i-start,line,x+37,Mathf.Min(342,Width(Face(25,active,A.MiddleLeft,true),new GUIContent(title))),line.yMax-4,active);
            }
            string key=rows[cursorIndex];
            Write(RowLabel(key),-113,-143,550,34,true);
            Caption((cursorIndex+1).ToString("00")+"   /   "+rows.Count.ToString("00"),452,-143,128,20,A.MiddleRight);
            string info="";
            if(story.Docs.TryGetValue(key,out var d)){
                info=d.where;
                if(!story.IsLoft(key)){
                    int i=story.S.collectedEvidence.IndexOf(key);
                    int chapter=story.S.foundIn[i];
                    string status=story.ExhibitStatus(key);
                    info+="　"+(chapter==0?"序章":"第 "+chapter+" 章")+"收录"+(status==""?"":"　"+status);
                }
            }
            if(info!="")Caption(info,-113,-87,693,21);
            float top=info==""?-102:-55;
            if(key=="controls")PaintControls();
            else if(key=="task"){
                Caption(Room+(Inventory==""?"":"　"+Inventory),-113,-84,693,21);
                Copy(story.Task,new R(-113,-40,693,108),28);
                Rule(-113,92,690);
                Caption("怎么走",-113,133,584,21);
                Copy(Assistance()+(saveError==null?"":"\n"+saveError),new R(-113,157,693,132),24);
            }else{
                string body=RowText(key);
                float height=Mathf.Min(295-top,Measure(body,693,25));
                Copy(body,new R(-113,top+9,693,height),25);
            }
        }
        Rule(x,312,w);
        if(FootAction(101,-483,190,"←","上一类")){SetSection(section-1);return;}
        if(FootAction(102,-242,190,"→","下一类")){SetSection(section+1);return;}
        if(rows.Count>1)Caption("上下键　选择",-100,FooterY,200,21,A.MiddleCenter);
        if(rows.Count>0){
            var key=rows[cursorIndex];
            bool canRead=story.Docs.ContainsKey(key)||section==4||key=="restart"||key=="ending";
            if(canRead&&FootAction(103,230,210,"Y",key=="restart"?"查看提示":key=="ending"?"重看":"查看")){
                OpenRow();return;
            }
        }
        if(FootAction(104,482,190,"B","返回"))FinishPanel();
    }
}
