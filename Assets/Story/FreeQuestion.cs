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
    const int QuestionLimit=72;
    (string question,string answer,string topic,string provider) beforeSend;
    void StopWaiting(){
        if(pendingAnswer==null)return;
        cancelAnswer.Cancel();cancelAnswer.Dispose();cancelAnswer=null;pendingAnswer=null;
        questionInput=lastQuestion;
        (lastQuestion,reply,subject,source)=beforeSend;
        beforeSend=default;focusInput=true;
    }
    void EditQuestion(string draft){
        questionInput=draft;focusInput=true;
    }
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
        beforeSend=default;asking=false;openedOn=Time.frameCount;
        GUIUtility.keyboardControl=0;
        Input.imeCompositionMode=oldIme;
        spoken.Clear();measuredReply=null;
        subject=questionInput=lastQuestion=reply=source="";
    }
    void SubmitQuestion(){
        if(!asking||pendingAnswer!=null||string.IsNullOrWhiteSpace(questionInput))return;
        bool useModel=LocalDialogue.Enabled;
        if(useModel)beforeSend=(lastQuestion,reply,subject,source);
        string priorQuestion=lastQuestion,priorReply=reply;
        lastQuestion=questionInput.Trim().Replace("\n"," ").Replace("\r"," ");
        questionInput="";focusInput=true;
        reply=VisitorQuestions.Answer(story,lastQuestion,ref subject);
        if(!useModel){source="本地案卷";return;}
        source=LocalDialogue.Source;
        questionSentAt=Time.realtimeSinceStartup;
        cancelAnswer=new CancellationTokenSource();
        pendingAnswer=LocalDialogue.Ask(story,priorQuestion,priorReply,lastQuestion,cancelAnswer.Token);
    }
    void PollQuestion(){
        if(pendingAnswer==null||!pendingAnswer.IsCompleted)return;
        var (line,issue)=pendingAnswer.Status==TaskStatus.RanToCompletion?pendingAnswer.Result:("","未返回可用答复");
        pendingAnswer=null;cancelAnswer.Dispose();cancelAnswer=null;beforeSend=default;
        if(line=="")source="本地案卷 · "+LocalDialogue.Source+" "+issue;
        else{reply=line;source=LocalDialogue.Source;}
    }
    // The question may have 72 characters and its answer 90. Keep the line
    // breaks private to this exchange instead of caching player input in the reader.
    readonly System.Collections.Generic.List<string> spoken=new System.Collections.Generic.List<string>();
    string measuredReply;
    float spokenScale;
    void SpokenReply(string text,float x,float top,float width,float height){
        if(Event.current.type!=EventType.Repaint)return;
        if(text!=measuredReply||spokenScale!=DesignScale){
            measuredReply=text;spokenScale=DesignScale;spoken.Clear();
            foreach(var line in text.Split('\n'))
                if(!string.IsNullOrWhiteSpace(line))Compose(line,Face(29,false,A.MiddleLeft,true),width,spoken,false);
        }
        if(spoken.Count>3){Copy(text,new R(x,top,width,height),29);return;}
        float y=top+(height-(spoken.Count-1)*43)/2;
        foreach(var line in spoken){Write(line,x,y,width,29);y+=43;}
    }
    void PaintQuestion(){
        const string field="seat.free.question";
        Event ev=Event.current;
        if(!string.IsNullOrEmpty(Input.compositionString))composingFrame=Time.frameCount;
        bool composing=Time.frameCount-composingFrame<=1;
        if(ev.type==EventType.KeyDown){
            if(openedOn==Time.frameCount){ev.Use();return;}
            if(!composing&&ev.keyCode==KeyCode.Escape){if(pendingAnswer!=null)StopWaiting();else EndQuestion();ev.Use();return;}
            if(!composing&&(ev.keyCode==KeyCode.Return||ev.keyCode==KeyCode.KeypadEnter)){
                SubmitQuestion();ev.Use();return;
            }
        }
        const float x=-476,w=952;
        bool waiting=pendingAnswer!=null,first=lastQuestion=="";
        Write("自由提问",x,-326,350,40,true);
        Caption(source,x+350,-322,w-350,20,A.MiddleRight);
        ChapterRule(x,-273,w);
        if(!first){
            Caption("格列佛",x,-217,w,22);
            Copy(lastQuestion,new R(x,-186,w,88),27);
        }
        float top=first?-178:-50;
        Write(story.Who,x,top,w,27,true);
        if(waiting){
            float t=Mathf.Max(0,Time.realtimeSinceStartup-questionSentAt);
            for(int i=0;i<3;i++)Bead(x+6+i*19,top+69,7,.6f+.4f*Mathf.Cos(t*5-i*1.2f));
            Caption("等待答复　"+((int)t)+" 秒",x+80,top+69,w-80,23);
            Caption("取消后可以修改原问题。",x,197,w,21);
            if(FootAction(166,0,216,"Esc","取消等待"))StopWaiting();
            return;
        }
        SpokenReply(first?story.Body:reply,x,top+24,w,first?133:146);
        if(first&&questionInput.Length==0&&!composing){
            string suggestion=VisitorQuestions.Suggest(story);
            Caption("试着问",x,44,108,21);
            var sample=new R(x+108,13,Mathf.Min(w-108,suggestion.Length*24+28),62);
            Write(suggestion,sample.x+8,44,sample.width-8,24,sample.Contains(mouse));
            Underline(167,sample,sample.x+8,sample.width-24,67);
            if(Click(sample))EditQuestion(suggestion);
        }
        Write(first?"你的问题":"继续追问",x,165,230,22,true);
        Caption(questionInput.Length+"  /  "+QuestionLimit,x+w-145,165,145,20,A.MiddleRight,questionInput.Length>=QuestionLimit?1:.74f);
        if(!first&&source.StartsWith("本地案卷 · ")&&questionInput.Length==0){
            var edit=new R(162,139,176,53);
            Write("编辑原问题",edit.x,165,edit.width,20,false,A.MiddleCenter);
            Underline(168,edit,edit.center.x-50,100,186);
            if(Click(edit))EditQuestion(lastQuestion);
        }
        if(string.IsNullOrEmpty(questionInput)&&!composing)
            Caption(first?"在此输入，或点击上方示例":"接着刚才的话问下去",x+9,228,w-10,23,A.MiddleLeft,.57f);
        Rule(x,264,w,.55f);
        if(focusInput||GUI.GetNameOfFocusedControl()==field)Ink(new R(x,263,w,2),.94f);
        float k=DesignScale;
        var pos=GUI.matrix.MultiplyPoint3x4(new Vector3(x,200,0));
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
            questionInput=GUI.TextField(new R(pos.x,pos.y,w*k,56*k),questionInput,QuestionLimit,questionStyle);
            if(focusInput){GUI.FocusControl(field);focusInput=false;}
        }finally{GUI.skin.settings.cursorColor=caret;GUI.matrix=matrix;}
        bool ready=!composing&&!string.IsNullOrWhiteSpace(questionInput);
        if(FootAction(165,-112,202,"Enter",first?"提问":"追问",ready)){SubmitQuestion();return;}
        if(FootAction(166,112,202,"Esc","返回"))EndQuestion();
    }
}
