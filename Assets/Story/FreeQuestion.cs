using UnityEngine;
using System.Threading;
using System.Threading.Tasks;
using R=UnityEngine.Rect;
using A=UnityEngine.TextAnchor;

public sealed partial class GalleryReader
{
    bool asking,focusInput;
    string questionInput="",lastQuestion="",reply="",subject="",source="";
    IMECompositionMode oldIme;
    GUIStyle questionStyle;
    Task<(string line,string issue)> pendingAnswer;
    CancellationTokenSource cancelAnswer;
    int composingFrame=-10;
    float questionSentAt;
    bool CanQuestion=>StoryOpen&&!journal&&!KeepView&&!atPress&&examining==null&&VisitorQuestions.CanAsk(story.Who);
    void BeginQuestion(){
        if(asking||!CanQuestion)return;
        CancelSigning();
        asking=focusInput=true;
        openedOn=Time.frameCount;
        oldIme=Input.imeCompositionMode;
        Input.imeCompositionMode=IMECompositionMode.On;
        source=LocalDialogue.Enabled?LocalDialogue.Source:"本地案卷";
    }
    void EndQuestion(){
        if(!asking)return;
        cancelAnswer?.Cancel();cancelAnswer?.Dispose();cancelAnswer=null;pendingAnswer=null;
        asking=false;openedOn=Time.frameCount;
        GUIUtility.keyboardControl=0;
        Input.imeCompositionMode=oldIme;
        subject=questionInput=lastQuestion=reply=source="";
    }
    void SubmitQuestion(){
        if(!asking||pendingAnswer!=null||string.IsNullOrWhiteSpace(questionInput))return;
        var previous=lastQuestion==""?"":"上次问："+lastQuestion+"\n上次答："+reply;
        lastQuestion=questionInput.Trim().Replace("\n"," ").Replace("\r"," ");
        questionInput="";focusInput=true;
        reply=VisitorQuestions.Answer(story,lastQuestion,ref subject);
        if(!LocalDialogue.Enabled){source="本地案卷";return;}
        source=LocalDialogue.Source;
        questionSentAt=Time.realtimeSinceStartup;
        cancelAnswer=new CancellationTokenSource();
        pendingAnswer=LocalDialogue.Ask(story.Who,story.Body,reply,previous,lastQuestion,cancelAnswer.Token);
    }
    void PollQuestion(){
        if(pendingAnswer==null||!pendingAnswer.IsCompleted)return;
        var (line,issue)=pendingAnswer.Status==TaskStatus.RanToCompletion?pendingAnswer.Result:("","未返回可用答复");
        pendingAnswer=null;cancelAnswer.Dispose();cancelAnswer=null;
        if(line=="")source="本地案卷 · "+LocalDialogue.Source+" "+issue;
        else{reply=line;source=LocalDialogue.Source;}
    }
    void PaintQuestion(){
        const string field="seat.free.question";
        Event ev=Event.current;
        if(!string.IsNullOrEmpty(Input.compositionString))composingFrame=Time.frameCount;
        bool composing=Time.frameCount-composingFrame<=1;
        if(ev.type==EventType.KeyDown){
            if(openedOn==Time.frameCount){ev.Use();return;}
            if(!composing&&ev.keyCode==KeyCode.Escape){EndQuestion();ev.Use();return;}
            if(!composing&&(ev.keyCode==KeyCode.Return||ev.keyCode==KeyCode.KeypadEnter)){
                SubmitQuestion();ev.Use();return;
            }
        }
        const float x=-454,w=908;
        Write("格列佛",x,-271,300,23,true);
        int elapsed=Mathf.Max(0,(int)(Time.realtimeSinceStartup-questionSentAt));
        Write(pendingAnswer==null?source:source+" · 等待答复 "+elapsed+" 秒",x,-271,w,19,false,A.MiddleRight);
        Copy(lastQuestion==""?"我想问……":lastQuestion,new R(x,-238,w,92),30);
        Write(story.Who,x,-89,w,23,true);
        Copy(pendingAnswer!=null?"……":reply==""?story.Body:reply,new R(x,-64,w,157),29);
        Write(lastQuestion==""?"提问":"追问",x,159,130,22,true);
        if(lastQuestion=="")Write("例如　"+VisitorQuestions.Suggest(story),x+120,159,w-120,20,false,A.MiddleRight);
        if(ev.type==EventType.Repaint)GUI.DrawTexture(new R(x,246,w,1.4f),Texture2D.whiteTexture);
        float k=DesignScale;
        var pos=GUI.matrix.MultiplyPoint3x4(new Vector3(x,184,0));
        var matrix=GUI.matrix;
        GUI.matrix=Matrix4x4.identity;
        int px=Mathf.Max(12,Mathf.RoundToInt(28*k));
        if(questionStyle==null||questionStyle.fontSize!=px)
            questionStyle=new GUIStyle{font=GalleryType.Chinese,fontSize=px,alignment=A.MiddleLeft,
                clipping=TextClipping.Clip,richText=false,normal={textColor=Color.white},
                focused={textColor=Color.white},hover={textColor=Color.white},active={textColor=Color.white}};
        var caret=GUI.skin.settings.cursorColor;
        GUI.skin.settings.cursorColor=Color.white;
        try{
            GUI.SetNextControlName(field);
            questionInput=GUI.TextField(new R(pos.x,pos.y,w*k,56*k),questionInput,72,questionStyle);
            if(focusInput){GUI.FocusControl(field);focusInput=false;}
        }finally{GUI.skin.settings.cursorColor=caret;GUI.matrix=matrix;}
        Write(pendingAnswer==null?"回车　提问":"等待答复",x,FooterY,430,21,false,A.MiddleRight);
        Write(pendingAnswer==null?"Esc　返回":"Esc　取消",24,FooterY,430,21);
        bool ready=!composing&&pendingAnswer==null&&!string.IsNullOrWhiteSpace(questionInput);
        Underline(165,new R(-173,FooterY-32,169,64),-129,104,FooterY+20,false,ready);
        Underline(166,new R(4,FooterY-32,169,64),24,102,FooterY+20);
        if(ready&&Click(new R(-173,FooterY-32,169,64)))SubmitQuestion();
        if(Click(new R(4,FooterY-32,169,64)))EndQuestion();
    }
}
