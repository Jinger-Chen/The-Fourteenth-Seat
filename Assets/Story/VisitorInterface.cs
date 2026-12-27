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
    float panelSince;
    Vector2 lastPointer;
    readonly List<string> rows=new List<string>();
    static readonly string[] headings={"行程","港口事故","离岗事件","居留资格","书籍与画作","署名档案","阁楼手记"};
    bool KeepView=>campaign&&StoryOpen&&!journal&&story!=null&&!string.IsNullOrEmpty(story.Gesture)&&!story.Id.StartsWith("result",StringComparison.Ordinal);
    bool LockedBeat=>story.Gesture=="silence"&&Time.unscaledTime-panelSince<1.2f||
        story.Gesture=="board"&&Time.unscaledTime-panelSince<2.1f;
    bool AtEnd=>story.Id=="question"||story.Id.StartsWith("ending",StringComparison.Ordinal);
    void OpenJournal(){
        journal=true;BeginPanel();SetSection(0);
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
            case "controls":return "操作";
            case "restart":return "重新开始";
            case "ending":return "重看结局";
            case "signed":return "Y-07-D　审议记录";
        }
        if(story.Docs.TryGetValue(key,out var d))return d.title;
        if(catalog.TryGetValue(key,out var b))return b.zh.title;
        var print=Array.Find(works,p=>p.id==key);return print==null?key:print.title;
    }
    string Inventory=>story.S.hasResidentBadge?"正式居民徽章":story.S.hasEnvoyBadge?"使者徽章　公共议事协助资格":story.Stage=="leave"?"使者徽章已归还":"";
    string RowText(string key){
        switch(key){
            case "task":return story.Task+"\n\n"+Room+"　"+Inventory+"\n\n"+Assistance()+(saveError!=null?"\n"+saveError:"");
            case "controls":return "方向键　行走　　 Shift　快走\n鼠标　观察　　 单击　锁定视角\nX　交谈　　 Y　阅读与查看\nA　确认选项　　 B　返回　　 E　过门\nTab　档案　　 J　任务与方向\n\n电梯里长按 E 可跳过行程，请先移开对座椅和按钮的视线。书画使用 L 切换语言。剧情按进度自动保存。";
            case "restart":return "从穹顶大厅开始新的一次访问。确认前不会清空当前进度。";
            case "ending":return "重看最后的字幕，或回到居留审议。";
            case "signed":return story.S.signedCaseRecord;
        }
        if(story.Docs.TryGetValue(key,out var d))return story.DocText(key);
        if(catalog.TryGetValue(key,out var b))return b.zh.credit+"\n"+b.zh.zone+"\n\n"+b.zh.pages[0].text;
        var art=Array.Find(works,p=>p.id==key);return art==null?"":art.room+"\n\n"+art.caption;
    }
    void OpenRow(){
        if(rows.Count==0)return;
        string k=rows[cursorIndex];
        if(k=="ending"){Talk("ending"+Array.IndexOf(VisitorStory.Endings,story.S.endingType));return;}
        if(k=="restart"){Talk("resetVisit");return;}
        if(story.Docs.ContainsKey(k)){ReadDocument(k);return;}
        if(section==4){journal=false;mode=Mode.Index;selection=cursorIndex;returnToBook=false;Revisit();return;}
        if(k=="task"||k=="controls"||k=="signed")FinishPanel();
    }
    void HandlePanel(){
        if(openedOn==Time.frameCount||LockedBeat)return;
        if(Key(KeyCode.B)||Key(KeyCode.Escape)||Key(KeyCode.Tab)){
            if(AtEnd&&!journal)return;
            FinishPanel();return;
        }
        if(journal){
            if(Key(KeyCode.LeftArrow))SetSection(section-1);
            if(Key(KeyCode.RightArrow))SetSection(section+1);
        }
        int len=journal?rows.Count:story.Options.Count;
        if(len<1)return;
        if(Key(KeyCode.UpArrow)||Input.mouseScrollDelta.y>.1f)cursorIndex=(cursorIndex+len-1)%len;
        if(Key(KeyCode.DownArrow)||Input.mouseScrollDelta.y<-.1f)cursorIndex=(cursorIndex+1)%len;
        if(Key(KeyCode.A)||(journal&&Key(KeyCode.Y))||Key(KeyCode.Return)||Key(KeyCode.Space)){
            if(journal)OpenRow();else Advance(cursorIndex);return;
        }
        if(!journal){
            for(int i=0;i<Mathf.Min(len,9);i++)if(Key((KeyCode)((int)KeyCode.Alpha1+i))){Advance(i);return;}
        }
    }
    string Assistance(){
        string k=story.Stage;
        if(k=="end")return "在行程中重看结局，可以返回最后的选择。";
        if(Room==Chamber){
            if(k=="invite"||k=="notice"||k=="stay"||k=="leave"||k=="welcome"||k=="dock")return "背对圆桌，乘电梯回画廊。";
            if(k=="invest1"&&!(story.Has("E02")&&story.Has("E03"))||k=="weight"&&!story.Has("E03"))return "乘电梯回画廊。出门沿走廊向前，留意两侧的木架。";
            if(k=="invest2"&&!story.Has("E07"))return "可以先看向 Y-07，再乘电梯回画廊。公示架在珠帘附近。";
            return "走向圆桌，面向桌面按 "+StopKey(At("desk"))+"。往后退一步，可以在记录席和 Y-07 之间切换视线。";
        }
        if(Room==Hall)return k=="leave"?"从珠帘向大厅对侧直走，靠近南端。":k=="welcome"||k=="dock"||k=="notice"?"主人马在珠帘右侧。":"主廊在珠帘另一侧。";
        if(k=="invest2"||k=="challenge"){
            if(story.S.hint=="receipt")return "回执放在写字柜前的踏垫上方。";
            if(story.Has("E09"))return "可以向写字柜一侧的登记员核实调配情况。";
            return "主廊两把斑马纹椅对面是西廊。那里有人在清洁。";
        }
        if(k=="stay")return "从电梯往珠帘走，在两把斑马纹椅前右转。";
        if(k=="invite")return "橄榄色西装的主人马在珠帘附近。";
        if(k=="notice"||k=="leave"||k=="welcome"||k=="dock")return "沿主廊走到珠帘，穿过去就是穹顶大厅。";
        return "电梯和珠帘位于主廊两端，马蹄桌在两把斑马纹椅的北侧。";
    }
    string Direction(){
        var k=story.Stage;string dest=null;
        if(Room==Hall)dest=k=="leave"?"exit":k=="notice"||k=="welcome"||k=="dock"?"host":"curtain";
        if(Room==Arcade){
            dest="lift";
            if(k=="welcome"||k=="dock"||k=="notice"||k=="leave")dest="curtain";
            if(k=="invite")dest="host";
            if((k=="invest1"||k=="weight")&&!story.Has("E03"))dest="E03";
            if(k=="invest1"&&!story.Has("E02"))dest="E02";
            if(k=="invest2"&&!story.Has("E07"))dest="notice";
            if(story.S.hint=="board"&&!story.Has("E09"))dest="E09";
            if(story.S.hint=="receipt"&&!story.Has("E10"))dest="E10";
            if(k=="stay")dest="y09";
        }
        if(Room==Chamber){
            dest=story.Council=="table"||story.Council=="missing"||
                k=="invest1"&&(!story.Has("E02")||!story.Has("E03"))||k=="weight"&&!story.Has("E03")?"lift":"desk";
        }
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
        if(!walker.HudVisible||Event.current.type!=EventType.Repaint)return;
        float k=DesignScale;
        if(Time.unscaledTime<taskUntil&&story.Stage!="end"){
            WalkLine(story.Task,55*k,23);
            WalkLine(Direction(),92*k,20);
        }
        if(saveError!=null)WalkLine(saveError,130*k,22);
        if(Time.unscaledTime<noticeUntil&&!string.IsNullOrEmpty(noticeLine))WalkLine(noticeLine,Screen.height-144*k,22);
        else noticeLine=null;
        if(point!=null)WalkLine(StopKey(point)+"　 "+StopName(point),Screen.height-FooterInset*k,27);
        else if(walker.DoorInReach!=null){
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
        var ev=Event.current;if(ev.type!=EventType.MouseDown&&ev.type!=EventType.Repaint)return;
        var m=GUI.matrix;var c=GUI.color;var depth=GUI.depth;
        float k=DesignScale;var mid=new Vector2(Screen.width*.5f,Screen.height*.5f);
        mouse=(ev.mousePosition-mid)/k;
        GUI.depth=-65;GUI.color=Color.white;
        if(KeepView){
            try{PaintGesture(ev);}
            finally{GUI.matrix=m;GUI.depth=depth;GUI.color=c;}
            return;
        }
        GUI.matrix=Matrix4x4.TRS(mid,Quaternion.identity,new Vector3(k,k,1));
        try{if(journal)PaintJournal();else PaintConversation();}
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
        bool side=viewSlip||viewSketch||loft;
        bool doc=loft||story.Id.StartsWith("@E")||story.Id.StartsWith("@N")||story.Id=="archive"||story.Id=="sign"||story.Id=="petition";
        int n=story.Options.Count;
        int size=doc?25:ending?37:30;
        float w=side?615:doc?885:978;
        float textHeight=Mathf.Clamp(Measure(story.Body,w,size),70,doc?420:184);
        float row=n>5?46:58;
        float header=60;
        float space=35;
        bool evidence=story.Id=="@fault"||story.Id=="@weight";
        float total=header+textHeight+space+n*row+(evidence&&n>1?155:0);
        float top=-total*.5f-18;
        float x=side?15:-w*.5f;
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
            Write(story.Who,x,top+header*.37f,w,doc?35:24,doc,ending?A.MiddleCenter:A.MiddleLeft);
        Copy(story.Body,new R(x,top+header,w,textHeight),size,ending);
        float y=top+header+textHeight+space;
        if(LockedBeat)return;
        Vector2 pointer=Input.mousePosition;
        if((lastPointer-pointer).sqrMagnitude>1){
            lastPointer=pointer;
            if(new R(x,y,w,n*row).Contains(mouse))cursorIndex=Mathf.Clamp(Mathf.FloorToInt((mouse.y-y)/row),0,n-1);
        }
        for(int i=0;i<n;i++){
            var b=new R(x,y+i*row,w,row);
            bool active=cursorIndex==i;
            if(Click(b)){Advance(i);return;}
            string label=story.Options[i].label;
            if(n==1&&label=="继续"&&string.IsNullOrEmpty(story.Options[i].to))label="返回";
            if(!ending&&n>1)Write((i+1).ToString("00"),x,b.center.y,50,20,active);
            var line=ending?b:new R(x+(n>1?66:0),b.y,w-(n>1?66:0),row);
            if(active)line.x+=ending?0:9;
            Copy(label,line,n>5?23:25,ending);
            if(active&&Event.current.type==EventType.Repaint){
                float left=ending?-14:x-30;
                GUI.DrawTexture(new R(left,ending?b.yMax-5:b.center.y,ending?28:15,1.5f),Texture2D.whiteTexture);
            }
        }
        if(evidence&&cursorIndex<n-1){
            var k=story.S.collectedEvidence.Find(key=>story.Docs[key].title==story.Options[cursorIndex].label);
            if(k!=null)Copy(story.Docs[k].body,new R(x,y+n*row+16,w,138),21);
        }
        if(!ending){
            Write("上下键　选择　　　 A　确认　　　 B　返回",x,FooterY,w,20,false,A.MiddleCenter);
            if(Click(new R(90,FooterY-28,176,56)))FinishPanel();
        }
    }
    void PaintJournal(){
        Write("调查笔记",-568,-335,430,45,true);
        Write(story.Quest.title,110,-335,458,24,false,A.MiddleRight);
        for(int i=0;i<headings.Length;i++){
            float pitch=1170f/headings.Length;
            var box=new R(-586+i*pitch,-279,pitch-7,60);
            if(Click(box)){SetSection(i);return;}
            Write(headings[i],box.x,-252,box.width,25,section==i||box.Contains(mouse),A.MiddleCenter);
            if(section==i&&Event.current.type==EventType.Repaint)
                GUI.DrawTexture(new R(box.center.x-15,-222,30,1.5f),Texture2D.whiteTexture);
        }
        if(rows.Count==0)Write(section==6?"沿书库南侧弯梯上楼，看看两座桥尽头和北侧环廊的书柜。":"尚无记录",-400,12,800,26,false,A.MiddleCenter);
        else{
            int start=Mathf.Clamp(cursorIndex-4,0,Mathf.Max(0,rows.Count-9));
            for(int i=start;i<Mathf.Min(rows.Count,start+9);i++){
                var line=new R(-558,-176+(i-start)*51,387,49);
                if(Click(line)){if(cursorIndex==i)OpenRow();else cursorIndex=i;return;}
                if(i==cursorIndex&&Event.current.type==EventType.Repaint)GUI.DrawTexture(new R(-566,line.center.y,14,1.5f),Texture2D.whiteTexture);
                Write(RowLabel(rows[i]),line.x+(cursorIndex==i?28:12),line.center.y,355,25,cursorIndex==i||line.Contains(mouse));
            }
            var key=rows[cursorIndex];string label=RowLabel(key);
            Write(label,-102,-147,660,33,true);
            string info="";
            if(story.Docs.TryGetValue(key,out var d)){
                int i=story.S.collectedEvidence.IndexOf(key);
                info=story.IsLoft(key)?d.where:d.where+"　　"+(story.S.foundIn[i]==0?"序章":"第 "+story.S.foundIn[i]+" 章")+(story.Submitted(key)?"　　已出示":"");
            }
            if(info!="")Write(info,-102,-87,665,21);
            Copy(RowText(key),new R(-102,info==""?-108:-65,665,info==""?383:345),24);
        }
        Write("左右键　分类　　 上下键　选择　　 Y　查看　　 B　返回",-570,FooterY,1140,21,false,A.MiddleCenter);
        if(Click(new R(125,FooterY-30,215,60)))FinishPanel();
    }
}
