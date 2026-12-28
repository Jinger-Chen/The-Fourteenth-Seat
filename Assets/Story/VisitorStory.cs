// Pure story rules. The player and the route tests execute the same code.
using System;
using System.Collections.Generic;
using System.Linq;

[Serializable] public sealed class StoryData
{
    public StoryNode[] nodes;
    public StoryDocument[] docs;
    public StoryQuest[] quests;
    public string[] roles, opinions, outcomes;
}
[Serializable] public sealed class StoryQuest { public string id, title, task; public int chapter; }
[Serializable] public sealed class StoryDocument { public string id, title, body, note, where, uses; }
[Serializable] public sealed class StoryNode
{
    public string id, who, text, act, gesture;
    public StoryOption[] choices;
}
[Serializable] public sealed class StoryOption
{
    public string label, to, when, act;
    public StoryOption() {}
    public StoryOption(string label, string to="", string act=""){this.label=label; this.to=to; this.act=act;}
}
[Serializable] public sealed class VisitorSave
{
    public int version=1, currentChapter;
    public string currentQuest="welcome", lastRoom="穹顶书库", hint="";
    public List<string> collectedEvidence=new List<string>(), submittedEvidence=new List<string>(),
        completedDialogueNodes=new List<string>(), readBooks=new List<string>(),
        hearingExhibits=new List<string>(), signedExhibits=new List<string>();
    public List<string> loftRead=new List<string>();
    public List<int> foundIn=new List<int>();
    public bool firstCaseResolved, hasEnvoyBadge, hasResidentBadge, residencyReviewStarted;
    public string secondCaseDecision="",secondCaseOutcome="",signedCaseRecord="",finalDecision="",endingType="";
    public int verdict=-1;
    public bool showedDrawing, spokeToClerk, authorizedEast, sawPassage, comparedReceipt;
    public string workStatus="", eastAccess="";
}

public sealed class VisitorStory
{
    public static readonly string[] Opinions={"SUPPORT_PUNISHMENT","DEFEND_YAHOO","ABSTAIN"};
    public static readonly string[] Endings={"STAY_AS_EXCEPTION","REQUEST_EQUAL_REVIEW","LEAVE_COUNTRY"};
    public readonly StoryData Data;
    public readonly Dictionary<string,StoryDocument> Docs;
    public readonly Dictionary<string,StoryNode> Nodes;
    public readonly Dictionary<string,StoryQuest> Quests;
    public VisitorSave S {get;private set;}
    // Display legacy wording in current terminology without modifying the signed original.
    public string SignedText=>(S.signedCaseRecord??"").Replace("无人受伤","未造成伤亡").Replace("劳动人员调配登记","耶胡调配登记");
    public bool BadgeReturned=>S.endingType==Endings[2];
    public string Stage=>S.currentQuest;
    public StoryQuest Quest=>Quests[Stage];
    public string Id {get;private set;}="";
    public string Who {get;private set;}="";
    public string Body {get;private set;}="";
    public string Gesture {get;private set;}="";
    public readonly List<StoryOption> Options=new List<StoryOption>();
    public Action Changed;
    public Action<string> Collected;
    int draft=-1;
    public int DraftIndex=>draft;
    public VisitorStory(StoryData data,VisitorSave save=null)
    {
        Data=data; Docs=data.docs.ToDictionary(d=>d.id); Nodes=data.nodes.ToDictionary(n=>n.id);
        Quests=data.quests.ToDictionary(q=>q.id); S=save??new VisitorSave();
        S.loftRead??=new List<string>();
        // Earlier saves could be between returning the badge and reaching the
        // old exit. Resume at the same closing beat as a new playthrough.
        if(Stage=="leave"){
            S.endingType=S.finalDecision=Endings[2];
            S.hasEnvoyBadge=S.hasResidentBadge=false;
            Go("end");
        }
        if(Stage=="end"&&BadgeReturned)S.lastRoom="议事厅";
        if(S.version!=1||!Quests.ContainsKey(Stage)||S.foundIn.Count!=S.collectedEvidence.Count||
           S.collectedEvidence.Any(k=>!Docs.ContainsKey(k))||S.verdict>2||S.verdict< -1||
           (S.currentChapter==3&&(S.verdict<0||string.IsNullOrEmpty(S.signedCaseRecord))))
            throw new ArgumentException("Invalid visitor checkpoint");
        S.showedDrawing |= S.completedDialogueNodes.Contains("show")||S.hint=="board";
        S.spokeToClerk |= S.completedDialogueNodes.Contains("clerk");
        S.comparedReceipt |= S.completedDialogueNodes.Contains("contrast")||
            (Submitted("E10")&&!S.signedExhibits.Contains("E10"));
        RefreshGallery();
    }
    // Work assignments depend on the sealed record. Access depends on today's hearing.
    public bool PortFiles=>Stage=="hearing1"||Stage=="invest1"||Stage=="weight";
    public bool CanPass=>S.eastAccess=="authorized"||S.eastAccess=="resident";
    public string PassSign=>CanPass?"passOpen":S.eastAccess=="suspended"?"passPaused":"passCheck";
    public string GateNode=>S.eastAccess=="suspended"?"hold":S.hasResidentBadge?"resident":CanPass?"admitted":"pass";
    public string StationNode=>S.verdict<0?"stationBusy":S.verdict==1?"stationReview":S.verdict==0?"stationVacant":"stationHeld";
    public void RefreshGallery(){
        S.workStatus=S.verdict<0?(S.currentChapter<2?"working":"hearing"):
            S.verdict==1?"awaiting_review":S.verdict==0?"restricted":"committee_restriction";
        S.eastAccess=S.hasResidentBadge?"resident":
            S.residencyReviewStarted&&(string.IsNullOrEmpty(S.finalDecision)||S.finalDecision==Endings[1])?"suspended":
            S.hasEnvoyBadge?(S.authorizedEast?"authorized":"show_badge"):"public";
    }
    public void MarkPassage(){if(!S.sawPassage){S.sawPassage=true;Changed?.Invoke();}}
    public bool IsLoft(string key)=>Docs.TryGetValue(key,out var doc)&&doc.uses=="loft";
    public bool Has(string key)=>IsLoft(key)?S.loftRead.Contains(key):S.collectedEvidence.Contains(key);
    public bool Submitted(string key)=>S.submittedEvidence.Contains(key);
    public bool HasPortPair=>Has("E02")&&Has("E03");
    // Extra leads never change the documents required to give an opinion.
    public string WestLead {
        get {
            if((Stage!="invest2"&&Stage!="challenge")||Has("E10"))return "";
            if(S.hint=="receipt")return "E10";
            if(Has("E09"))return "clerk";
            if(S.showedDrawing||S.hint=="board")return "E09";
            return Has("E06")?"y09":"";
        }
    }
    public string Task {
        get {
            if(Stage=="invest1"){
                if(HasPortPair)return "两份记录已齐，可以在议事厅当场出示。";
                if(Has("E02"))return "查阅靠蹄形桌那把椅子上的货物重量清单。";
                if(Has("E03"))return "查阅靠珠帘那把椅子上的设备维修登记册。";
            }
            if(Stage=="invest2"||Stage=="challenge"){
                if(Stage=="invest2"&&!Has("E07"))
                    return Has("E06")?"去画廊南端看离岗公示。路过西廊时，可以把画给 Y-09 看。":Quest.task;
                string next=Stage=="invest2"?"可回厅陈述意见":"可回厅继续答辩";
                switch(WestLead){
                    case "E10":return next+"，也可站上写字柜前的踏垫，抬头看回执。";
                    case "clerk":return next+"，也可向登记员追问调配记录。";
                    case "E09":return next+"，也可去看 Y-09 指过的登记册。";
                    case "y09":return next+"，也可把画给西廊的清洁工 Y-09 看。";
                }
                if(Has("E10"))return Stage=="invest2"?"已找到探视回执。回到记录席，决定是否把它和你的意见一起提交。":
                    "可在圆桌前对照港口复核报告与探视回执，或陈述最后的选择。";
                if(Stage=="invest2")return "已读公示。可以回厅陈述意见，或再去西廊找找线索。";
            }
            return Quest.task;
        }
    }
    public string ExhibitStatus(string key){
        if(key=="E06"||key=="E07"||key=="E08"||key=="E09"||key=="E10"){
            if(S.verdict<0)return S.hearingExhibits.Contains(key)?"草稿已附上":"草稿未附上";
            string filed=S.signedExhibits.Contains(key)?"原案已附":"原案未附";
            return key=="E10"&&S.comparedReceipt ? filed+" · 第三案已对照" : filed;
        }
        if(key=="E05"&&S.comparedReceipt)return "第三案已对照";
        return Submitted(key)?"已出示":"";
    }
    public void Collect(string id)
    {
        if(Has(id))return;
        if(!Docs.ContainsKey(id))throw new ArgumentException(id);
        if((id=="E09"&&S.hint=="board")||(id=="E10"&&S.hint=="receipt"))S.hint="";
        if(IsLoft(id))S.loftRead.Add(id);
        else {S.collectedEvidence.Add(id); S.foundIn.Add(S.currentChapter);}
        Collected?.Invoke(id); Changed?.Invoke();
    }
    public void Book(string id)
    {
        if(S.readBooks.Contains(id))return;
        S.readBooks.Add(id);
        if(id=="BOOK_04")Collect("E08");
        if(id=="BOOK_06")Collect("E11");
        Changed?.Invoke();
    }
    public bool IsLabor=>Stage=="invest2"||Stage=="challenge"||Stage=="notice"||Stage=="hearing3";
    public string Council {
        get {
            switch(Stage){
                case "invest1":return "fault";
                case "invest2":return Has("E07")?"labor":"missing";
                case "hearing1":case "hearing2":case "hearing3":case "weight":case "challenge":return Stage;
                case "proposal":return "petition";
                case "end":return "question";
                default:return "table";
            }
        }
    }
    public string Host(bool dome)
    {
        if(Stage=="welcome"||Stage=="dock"||Stage=="invite"||(Stage=="notice"&&dome))return Stage;
        if(S.currentChapter==3)return "guide3";
        if(Stage=="invest2"||Stage=="hearing2")return "guide2";
        return "guide1";
    }
    public string DocText(string id)
    {
        var d=Docs[id];
        string text=d.body;

        if(id=="E08"&&!Has("E07"))return text;
        return text+"\n\n"+d.note;
    }
    public string ListNames(List<string> ids)=>string.Join("、",ids.Select(k=>Docs[k].title));
    // The notice is a required exhibit. A dial edits only the current hearing,
    // never the evidence inventory or an already signed case.
    public bool ToggleSupplement(string id)
    {
        if(Id!="opinion"||Stage!="invest2"||S.verdict>=0||
           !S.hearingExhibits.Contains("E07")||!Has(id)||
           !(id=="E06"||id=="E08"||id=="E09"||id=="E10"))return false;
        if(!S.hearingExhibits.Remove(id))Apply("file:"+id);
        Open("opinion"); // recompute the two conditional defence variants and save
        return true;
    }
    string Draft(bool sign)
    {
        if(draft<0)throw new InvalidOperationException("No opinion");
        return "Y-07 未经许可离岗。运输通道发生险情，未造成伤亡。\n\n提交材料　"+ListNames(S.hearingExhibits)+
            "\n记录意见　"+Data.opinions[draft]+
            (sign?"\n处理结果　"+Data.outcomes[draft]:
                (Has("E10")&&!S.hearingExhibits.Contains("E10")?"\n你读过探视回执，但没有附上它。":
                S.hearingExhibits.Count==1?"\n本案只附了离岗公示。您仍可离席调查。":"")+
                "\n签署后，意见和所附材料都不能再改。")+
            "\n\n记录员　"+(sign?"Lemuel Gulliver":"Lemuel Gulliver　（待签署）");
    }
    bool Allowed(string when)
    {
        if(string.IsNullOrEmpty(when))return true;
        foreach(var raw in when.Split(' ')){
            bool no=raw.StartsWith("!");string key=raw.TrimStart('!');
            bool val=key=="interested"?S.completedDialogueNodes.Contains("reside"):
                key=="inquiry"?IsLabor:key=="envoy"?S.hasEnvoyBadge:key=="extra"?S.hearingExhibits.Count>1:key.StartsWith("+")?S.hearingExhibits.Contains(key.Substring(1)):
                key.StartsWith("signed:")?S.signedExhibits.Contains(key.Substring(7)):Has(key);
            if(no==val)return false;
        }
        return true;
    }
    public void Close(){Id=Who=Body=Gesture="";Options.Clear();}
    public void Open(string id)
    {
        Close();
        if(string.IsNullOrEmpty(id))return;
        if(id=="@branch")id="branch"+S.verdict;
        if(id=="@verdict")id="result"+S.verdict;
        Id=id;
        if(id=="@fault"||id=="@weight"){
            bool first=id=="@fault";
            Who="出示证据";Body=first?"设备在抵达前一直正常吗？":"货物是否超过了承载上限？";
            foreach(var k in S.collectedEvidence.Where(v=>v=="E01"||v=="E02"||v=="E03"||v=="E04")){
                bool ok=k==(first?"E02":"E03");
                string next=ok?(first?"repair":"weighed"):(first&&k=="E03"?"wrongWeight":"wrong_"+id.Substring(1));
                if(first&&k=="E04")next="gearLead";
                Options.Add(new StoryOption(Docs[k].title,next,ok?"submit:"+k:""));
            }
            Options.Add(new StoryOption("返回调查"));return;
        }
        if(id.StartsWith("@")){
            string key=id.Substring(1);
            if(!Has(key))throw new InvalidOperationException(key);
            Who=Docs[key].title;Body=DocText(key);Options.Add(new StoryOption(IsLoft(key)?"合上":"收好"));return;
        }
        var n=Nodes[id];Who=n.who;Gesture=n.gesture;Body=n.text;
        Apply(n.act);
        RefreshGallery();
        if(id=="sign")Body=Draft(false);
        Body=Body.Replace("{file}",ListNames(S.hearingExhibits)).Replace("{signed}",SignedText)
            .Replace("{outcome}",S.secondCaseOutcome).Replace("{petition}",Docs["N02"].body);
        Options.AddRange(n.choices.Where(x=>Allowed(x.when)));
        if(Options.Count==0)throw new InvalidOperationException("No transition from "+id);
        Changed?.Invoke();
    }
    public void Choose(int index)
    {
        var o=Options[index];
        if(Nodes.ContainsKey(Id)&&!S.completedDialogueNodes.Contains(Id))S.completedDialogueNodes.Add(Id);
        Apply(o.act);RefreshGallery();Open(o.to);Changed?.Invoke();
    }
    public void Inspect(string key){Collect(key);Open("@"+key);}
    void Submit(string k)
    {
        if(!Has(k))throw new InvalidOperationException(k);
        if(!Submitted(k))S.submittedEvidence.Add(k);
    }
    void Go(string key){S.currentQuest=key;S.currentChapter=Quests[key].chapter;S.hint="";}
    void Apply(string action)
    {
        if(string.IsNullOrEmpty(action))return;
        var t=action.Split(':');string a=t.Length>1?t[1]:"";
        switch(t[0]){
            case "shown":if(!Has("E06"))throw new InvalidOperationException("Drawing missing");S.showedDrawing=true;break;
            case "clerk":S.spokeToClerk=true;break;
            case "review":S.residencyReviewStarted=true;break;
            case "permit":
                if(!S.hasEnvoyBadge||S.eastAccess=="suspended")throw new InvalidOperationException("No access");
                S.authorizedEast=true;break;
            case "met":if(Stage=="welcome")Go("dock");break;
            case "go":Go(a);break;
            case "get":Collect(a);break;
            case "hint":S.hint=a;break;
            case "submit":Submit(a);if(a=="E02")Go("weight");break;
            case "compare":Submit("E05");Submit("E10");S.comparedReceipt=true;break;
            case "resolved":
                if(!Submitted("E02")||!Submitted("E03"))throw new InvalidOperationException("Incomplete hearing");
                S.firstCaseResolved=S.hasEnvoyBadge=true;Collect("E05");Go("invite");break;
            case "file":
                if(Stage!="invest2"||!Has(a))throw new InvalidOperationException(a);
                if(!S.hearingExhibits.Contains(a))S.hearingExhibits.Add(a);
                break;
            case "revise":
                if(Stage!="invest2")throw new InvalidOperationException("Closed hearing");
                S.hearingExhibits.RemoveAll(k=>k!="E07");break;
            case "draft":draft=int.Parse(a);break;
            case "sign":
                if(S.verdict>=0||Stage!="invest2"||!S.hearingExhibits.Contains("E07"))
                    throw new InvalidOperationException("Invalid signature");
                S.signedCaseRecord=Draft(true);
                S.signedExhibits=new List<string>(S.hearingExhibits);
                foreach(var k in S.signedExhibits)Submit(k);
                S.verdict=draft;S.secondCaseDecision=Opinions[draft];S.secondCaseOutcome=Data.outcomes[draft];
                Go("notice");break;
            case "notify":Collect("N01");Go("hearing3");break;
            case "respond":Go("challenge");break;
            case "end":
                int e=int.Parse(a);S.finalDecision=Endings[e];S.endingType=S.finalDecision;
                S.hasEnvoyBadge=e==1; S.hasResidentBadge=e==0;
                Go(new[]{"stay","proposal","end"}[e]);break;
            case "finish":Go("end");break;
            case "resume":case "replay":
                S.hasResidentBadge=false;S.hasEnvoyBadge=true;S.finalDecision=S.endingType="";
                int pos=S.collectedEvidence.IndexOf("N02");
                if(pos>=0){S.collectedEvidence.RemoveAt(pos);S.foundIn.RemoveAt(pos);}
                Go("challenge");break;
            case "journal":break;
            case "reset":S=new VisitorSave();draft=-1;break;
            default:throw new InvalidOperationException(action);
        }
    }
}
