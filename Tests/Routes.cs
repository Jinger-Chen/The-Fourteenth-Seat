// Standalone C# integration tests. No UnityEngine dependency or input mocks.
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;
class Routes {
 static JsonSerializerOptions opt=new JsonSerializerOptions{IncludeFields=true};
 static StoryData data;
 static VisitorStory v;
 static int checks;
 static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(v?.Id+" / "+v?.Stage+": "+message);}
 static void Pick(string next){
  int k=v.Options.FindIndex(x=>x.to==next);
  Check(k>=0,"Missing destination "+next);v.Choose(k);
 }
 static void Go(params string[] route){foreach(var key in route)Pick(key);}
 static void Next(){v.Choose(0);}
 static void Reload(){
  var s=JsonSerializer.Deserialize<VisitorSave>(JsonSerializer.Serialize(v.S,opt),opt);
  v=new VisitorStory(data,s);
 }
 static void Start(){
  v=new VisitorStory(data);v.Open(v.Host(true));Go("topics","why","topics","architecture","topics","workers","topics","reside","topics","");
  v.Open(v.Host(true));Go("report","");v.Open(v.Council);Go("accept","check","");
  Check(v.Stage=="invest1","first quest");v.Inspect("E01");Next();v.Inspect("E03");Next();
  v.Open(v.Council);Go("@fault","wrongWeight","@fault","wrong_fault","");
  Check(!v.S.firstCaseResolved&&!v.Submitted("E03"),"wrong evidence");v.Inspect("E02");Next();
  v.Open(v.Council);Go("@fault","repair","verify","causation","weight","@weight","wrong_weight","");
  Reload();Check(v.Stage=="weight","repair checkpoint");v.Inspect("E04");Next();
  v.Open(v.Council);Go("@weight","weighed","wear","ack","apology","thanks","badge","@E05","");
  Check(v.Has("E05")&&v.S.hasEnvoyBadge&&v.S.firstCaseResolved,"badge");
  v.Open(v.Host(false));Next();v.Open(v.Council);
  Go("risk","questions","motive","questions","hurt","questions","record","questions","permission","");
  Check(v.Council=="missing","requires E07");v.Open("cleaner");Check(!v.Options.Any(o=>o.to=="show"),"no drawing");
 }
 static void Run(int opinion,int ending,int slip,int reply){
  Start();
  if(slip==1||slip==3){
   v.Open("paper");Go("point","empty","offer","@E06","");
   v.Open("cleaner");Go("show","");v.Inspect("E09");Next();
   v.Open("clerk");Go("transfer","gesture","reason","order","appeal","original","");
   v.Inspect("E10");Next();v.Book("BOOK_04");v.Book("BOOK_04");
   Check(v.S.collectedEvidence.Count(k=>k=="E08")==1,"duplicate");
  }
  v.Inspect("E07");Next();v.Open(v.Council);Pick("file");
  if(slip==1)Go("movelist","file","manual","file","drawing","file","rebuke","objection","clarify","file");
  Pick("opinion");
  var choice=opinion==0?"punish":opinion==2?"abstain":slip==1?"defend":"uncertain";
  Go(choice,"sign","opinion",choice,"sign");
  Check(v.S.signedCaseRecord==""&&v.S.verdict==-1,"draft committed");
  Next();Check(v.Id=="result"+opinion,"verdict");Next();Next();
  var snapshot=v.S.signedCaseRecord;
  Check(snapshot.Contains("Lemuel Gulliver")&&snapshot.Contains(data.opinions[opinion]),"signature");
  Check(snapshot.Contains("非工作区域访问申请")==(slip==1),"filed vs collected");
  Reload();
  Check(v.StationNode==new[]{"stationVacant","stationReview","stationHeld"}[opinion],"station result");
  Check(v.S.workStatus==new[]{"restricted","awaiting_review","committee_restriction"}[opinion],"assignment");
  v.Open(v.Host(true));Go("@N01","");v.Open(v.Council);
  Check(v.GateNode=="hold"&&!v.CanPass,"residency freeze");
  Go("membership","recall","archive");Check(snapshot==v.Body,"snapshot");
  Next();Check(v.Id=="branch"+opinion,"wrong branch");Next();
  Check(v.Options.Any(x=>x.to=="priorReceipt")==(slip==1&&opinion==1),"prior receipt");
  Go("answer"+opinion+reply,"challenge");
  Check(v.Options.Any(x=>x.to=="contrast")==v.Has("E10"),"contrast guard");
  if(slip==2){
   Pick("");Reload();v.Inspect("E10");Next();Reload();
   Check(v.S.signedCaseRecord==snapshot&&!v.S.signedExhibits.Contains("E10"),"late receipt");
   v.Open(v.Council);
  }
  string counsel=DialoguePrompt.Build(v);
  Check(counsel.Contains(new[]{"他支持处罚。","他为 Y-07 辩护。","他保留意见。"}[opinion]),"one signed opinion");
  string[] timings={"尚未查阅探视回执","当时已附回执","签署后才找到回执","签署前已读回执"};
  Check(counsel.Contains(timings[slip])&&timings.Count(t=>counsel.Contains(t))==1,"only actual receipt history");
  Check(counsel.Contains("三次申请")==v.Has("E10"),"no unseen count");
  if(v.Has("E10"))Go("contrast","ability","proof","silence","doubt","continue","challenge");
  else Go("language","listening","continue","challenge");
  Check(!v.Options.Any(x=>x.to=="code"),"unread code");
  if(reply==2){Pick("");v.Book("BOOK_06");v.Open(v.Council);Go("code","scope","continue","challenge");}
  Pick("final");
  if(ending==0){Go("stay","permit","");Check(v.S.hasResidentBadge&&!v.S.hasEnvoyBadge,"resident");v.Open("lastShift");}
  if(ending==1){Go("proposal","defer","");v.Open(v.Council);Check(v.Has("N02"),"proposal");}
  if(ending==2){Go("leave","again","returnBadge");Check(v.S.hasEnvoyBadge,"keep badge until confirmed");}
  Pick("ending"+ending);
  if(ending==2){
   Check(v.Stage=="end"&&v.BadgeReturned&&!v.S.hasEnvoyBadge,"badge ends hearing");
   v.S.currentQuest="leave";v.S.lastRoom="穹顶书库";Reload();
   Check(v.Stage=="end"&&v.S.lastRoom=="议事厅"&&v.BadgeReturned,"resume old departure save");
   v.Open("ending2");
  }
  Pick("question");
  Check(v.S.endingType==VisitorStory.Endings[ending]&&snapshot==v.S.signedCaseRecord,"ending");
  Next();Check(v.Stage=="challenge"&&v.Id=="final"&&v.S.signedCaseRecord==snapshot&&!v.Has("N02"),"direct replay");
 }
 static void Minimum(){
  v=new VisitorStory(data);v.Open(v.Host(true));Go("topics","");v.Open(v.Host(true));Go("report","");
  v.Open(v.Council);Go("accept","check","");v.Open(v.Council);Go("@fault","");
  v.Inspect("E02");Next();v.Open(v.Council);Go("@fault","repair","verify","causation","weight","@weight","");
  v.Inspect("E03");Next();v.Open(v.Council);Go("@weight","weighed","ack","apology","thanks","badge","@E05","");
  Check(!v.Has("E04")&&!v.Has("E01"),"unnecessary evidence");
  v.Open(v.Host(false));Next();v.Open(v.Council);Go("risk","questions","permission","");
  v.Inspect("E07");Next();v.Open(v.Council);Go("file","opinion","punish","sign");Next();Next();Next();
  Reload();v.Open(v.Host(true));Check(v.Options[0].label.Contains("了解居留条件"),"unsolicited invitation");Go("@N01","");v.Open(v.Council);
  Go("membership","recall","archive","@branch","ask0","answer00","challenge","final","stay","permit","");
  v.Open("lastShift");Go("ending0","question");
  Check(v.S.readBooks.Count==0&&v.S.signedExhibits.SequenceEqual(new[]{"E07"}),"minimum case");
  Next();Check(v.Stage=="challenge","minimum replay");
  v.Open("resetVisit");v.Choose(1);Check(v.Stage=="welcome"&&!v.Has("E07")&&v.S.verdict==-1,"new run");
 }
 static void Attachments(){
  Start();v.Inspect("E07");Next();v.Inspect("E09");Next();v.Open(v.Council);Go("file","movelist","file");
  Check(!v.Options.Any(o=>o.to=="rebuke"),"unread receipt");
  Pick("file");Check(v.S.hearingExhibits.SequenceEqual(new[]{"E07"}),"withdrawal");
  v.Open("clerk");Go("transfer","gesture","reason","order","original","");
  Check(!v.Has("E10"),"speaking to clerk cannot grant document");
  v.Inspect("E10");Next();v.Open(v.Council);Go("file","rebuke","objection","clarify","file","opinion","defend","sign");
  Next();Next();Next();Reload();v.Open(v.Host(true));Go("@N01","");v.Open(v.Council);
  Go("membership","recall","archive","@branch","ask1","priorReceipt","challenge");
  Check(v.S.signedExhibits.SequenceEqual(new[]{"E07","E10"}),"signed list");
 }
 static void Corridor(){
  Start();Check(v.S.workStatus=="hearing"&&!v.CanPass,"initial restriction");
  Check(v.PassSign=="passCheck","badge required");v.Open(v.PassSign);
  Check(v.Body=="凭证通行"&&!v.CanPass,"read sign without granting permission");Next();
  v.Open(v.GateNode);Go("badgeAccess","");Reload();
  v.Open(v.PassSign);Check(v.Body=="可以通行","approved sign");Next();Check(v.CanPass&&v.GateNode=="admitted","badge restored");
  v.Open("clerk");Check(!v.Options.Any(o=>o.to=="transfer"),"unread board");Pick("");
  v.Open("paper");Go("point","empty","offer","@E06","");v.Open("cleaner");Pick("show");
  Check(v.S.showedDrawing&&!v.Has("E09"),"gesture never collects board");Next();Reload();
  Check(v.S.showedDrawing&&v.S.spokeToClerk&&!v.Has("E10")&&v.S.hint=="board","independent checkpoints");
  v.MarkPassage();v.Inspect("E09");Next();Reload();v.Open("clerk");
  Check(v.S.sawPassage&&v.Options.Any(o=>o.to=="transfer")&&!v.Has("E10"),"board to window");
  v.Inspect("E07");Next();v.Open(v.Council);Go("file","opinion","uncertain","sign");Next();Next();Next();
  Reload();Check(v.CanPass,"gate before review");
  v.Open(v.Host(true));Go("@N01","");v.Open(v.Council);Reload();Check(!v.CanPass&&v.GateNode=="hold","gate suspended");
  v.Open(v.PassSign);Check(v.Body=="通行暂停"&&!v.CanPass,"paused sign");Next();v.Open(v.GateNode);Go("bypass","");
  Check(CorridorRules.Crossing(16.2f,30,34)&&CorridorRules.Crossing(16.2f,34,30)&&!CorridorRules.Crossing(32.4f,30,34),"gate geometry");
  var rules=new CorridorRules();var phases=new List<CorridorRules.Motion>();
  for(int j=0;j<72;j++){
   var motion=rules.Tick(.05f,true,false,true,false,false);
   if(phases.Count==0||phases.Last()!=motion)phases.Add(motion);
  }
  Check(string.Join(",",phases)=="Stop,FacePlayer,ReadPaper,FaceBoard,Point","gesture order");
  Check(rules.Tick(.05f,true,false,false,false,false)==CorridorRules.Motion.Yield,"step aside");
  for(int i=0;i<150;i++)rules.Tick(.05f,true,false,false,false,false);
  Check(rules.Tick(.05f,true,true,false,false,false)==CorridorRules.Motion.Clean,"return to work");
  Console.WriteLine("PASS corridor gesture, yield, clerk, station, permission, suspension, bypass and reload.");
 }
 static void Review(){
  for(int mask=0;mask<4;mask++){
   v=new VisitorStory(data);v.Open(v.Host(true));v.Close();
   Check(v.Stage=="welcome","cancel greeting");
   v.Open(v.Host(true));Go("topics","");v.Open(v.Host(true));Go("report","");
   if((mask&1)!=0){v.Inspect("E02");Next();}
   if((mask&2)!=0){v.Inspect("E03");Next();}
   v.Open(v.Council);Go("accept","check");
   Check(v.Options.Count==(mask==3?2:1),"early options");
   var target=v.Options[0];
   if(mask==1)Check(target.label.Contains("重量清单"),"missing weight");
   if(mask==2)Check(target.label.Contains("维修登记册"),"missing repairs");
   Next();Check(v.Stage=="invest1"&&v.Id==(mask==3?"fault":""),"early hand-in");
   if(mask==0){v.Inspect("E04");Next();v.Open(v.Council);Go("@fault","gearLead","@fault","");
    Check(!v.Submitted("E04"),"gear is a lead, not a verdict");}
  }
  Start();v.Inspect("E07");Next();
  v.Open("paper");Go("point","empty","offer","@E06","");Check(v.WestLead=="y09","drawing lead");
  v.Open("cleaner");Go("show","");Check(v.WestLead=="E09","board lead");
  v.Inspect("E09");Next();Check(v.WestLead=="clerk","window lead");
  v.Open("clerk");Go("transfer","gesture","reason","order","original","");Check(v.WestLead=="E10","slip lead");
  v.Inspect("E10");Next();Reload();Check(v.WestLead==""&&v.S.hint=="","clear stale hints");
  v.Open(v.GateNode);Go("badgeAccess","");
  v.Open(v.Council);Go("file","rebuke","objection","clarify","file","file","opinion");
  Check(!v.Options.Any(o=>o.to=="defend"),"withdrawal must affect argument");
  Go("uncertain","sign");Check(v.Body.Contains("没有附上")&&!v.Body.Contains("处理结果"),"review draft");
  Go("file","opinion","uncertain","sign","@verdict");v.Close();Reload();
  Check(v.ExhibitStatus("E10")=="原案未附","unsigned receipt");
  v.Open(v.Host(true));Check(v.Options[0].label.Contains("通知"),"reside selected");Go("@N01","");
  v.Open(v.Council);Go("membership","recall","archive","@branch","ask1");
  Check(!v.Options.Any(o=>o.to=="priorReceipt"),"no unfiled quotation");
  Go("answer10","challenge","contrast","ability","proof","silence","doubt","continue","final","proposal","defer","");
  Check(!v.CanPass&&v.GateNode=="hold","pending review must not restore access");
  v.Open(v.Council);Go("ending1","question");Pick("");Reload();
  Check(v.Stage=="challenge"&&v.ExhibitStatus("E10")=="原案未附 · 第三案已对照"&&!v.Has("N02"),"resume investigation");
  Check(data.nodes.Where(x=>x.id.StartsWith("answer")).Select(x=>x.text).Distinct().Count()==9,"distinct responses");
  using var b=JsonDocument.Parse(File.ReadAllText("Assets/StreamingAssets/ReadingRoom/books.json"));
  var pages=b.RootElement.GetProperty("books").EnumerateArray().Single(x=>x.GetProperty("id").GetString()=="BOOK_04").GetProperty("zh").GetProperty("pages");
  Check(string.Join("\n",pages.EnumerateArray().Select(x=>x.GetProperty("text").GetString().Replace("\n\n","\n")))==v.Docs["E08"].body,"verbatim labor rules");
  Console.WriteLine("PASS early evidence, optional leads, withdrawn receipt, direct replay, pending gate, book and record.");
 }
 // Each optional document has three states: unseen, read only, or attached.
 static void RotaryFiling(){
  Start();v.Inspect("E07");Next();v.Inspect("E10");Next();
  v.Open("paper");Go("point","empty","offer","@E06","");
  v.Open(v.Council);Go("file","opinion");
  Check(!v.ToggleSupplement("E07")&&!v.ToggleSupplement("E08")&&!v.ToggleSupplement("E01"),"protect fixed, unseen and unrelated records");
  Check(v.ToggleSupplement("E10")&&v.Options[1].to=="defend","attach and recompute defence");
  Check(v.ToggleSupplement("E06")&&v.ToggleSupplement("E10")&&v.Options[1].to=="uncertain","withdraw and recompute defence");
  Check(v.S.hearingExhibits.SequenceEqual(new[]{"E07","E06"}),"unrelated attachment unchanged");
  Check(v.ToggleSupplement("E10"),"re-file receipt");
  Go("defend","sign","@verdict");
  Check(v.S.verdict==1&&!v.ToggleSupplement("E10"),"signature locks receipt");
  Reload();
  Check(v.S.signedExhibits.SequenceEqual(new[]{"E07","E06","E10"})&&!v.ToggleSupplement("E06"),"signed selection persists");
  Console.WriteLine("PASS rotary filing, defence with and without receipt, fixed evidence, sealing and reload.");
 }
 static void EvidenceMatrix(){
  Start();v.Inspect("E07");Next();
  var saved=JsonSerializer.Serialize(v.S,opt);
  var ids=new[]{"E06","E08","E09","E10"};
  var pick=new[]{"drawing","manual","movelist","rebuke"};
  int runs=0;
  for(int config=0;config<81;config++)
  for(int opinion=0;opinion<3;opinion++)
  for(int reply=0;reply<3;reply++)
  for(int end=0;end<3;end++){
   v=new VisitorStory(data,JsonSerializer.Deserialize<VisitorSave>(saved,opt));
   int n=config;var filed=new List<string>{"E07"};
   for(int h=0;h<4;h++,n/=3){
    if(n%3==0)continue;
    if(h==1)v.Book("BOOK_04");
    else if(h==0){v.Open("paper");Go("point","empty","offer","@E06","");}
    else {v.Inspect(ids[h]);Next();}
    if(n%3==2)filed.Add(ids[h]);
   }
   v.Open(v.Council);Pick("file");
   for(int h=0;h<4;h++)if(filed.Contains(ids[h])){
    Pick(pick[h]);if(h==3)Go("objection","clarify");Pick("file");
   }
   bool attached=filed.Contains("E10");
   Pick("opinion");
   Check(v.Options.Any(x=>x.to=="defend")==attached,"argument must match receipt");
   Go(opinion==0?"punish":opinion==2?"abstain":attached?"defend":"uncertain","sign");
   Check(v.S.verdict==-1,"unsigned");
   Pick("@verdict");Check(v.S.verdict==opinion&&v.S.signedExhibits.SequenceEqual(filed),"signed exhibits");
   string snap=v.S.signedCaseRecord;Reload();
   v.Open(v.Host(true));Go("@N01","");v.Open(v.Council);Go("membership","recall","archive");
   Check(v.Body==snap,"archive");Go("@branch","ask"+opinion);
   Check(v.Options.Any(x=>x.to=="priorReceipt")==(opinion==1&&attached),"receipt citation");
   Go("answer"+opinion+reply,"challenge","final");Check(v.Options.Count==4,"final menu");
   if(end==0){Go("stay","permit","");v.Open("lastShift");}
   if(end==1){Go("proposal","defer","");v.Open(v.Council);}
   if(end==2){Go("leave","again","returnBadge");}
   Go("ending"+end,"question");Check(VisitorStory.Endings[end]==v.S.endingType,"end");
   Pick("final");Check(v.Id=="final"&&v.S.signedCaseRecord==snap&&!v.Has("N02"),"direct replay");
   runs++;
  }
  Console.WriteLine("PASS "+runs+" combinations of 81 evidence histories, 3 opinions, 3 replies and 3 endings.");
 }
 static void Conversation(){
  v=new VisitorStory(data);v.Open("topics");
  string subject="";
  string Ask(string text)=>VisitorQuestions.Answer(v,text,ref subject);
  Check(Ask("杯子旁边是什么").Contains("前蹄一踩")&&Ask("谁来倒水").Contains("值班的耶胡"),"water service");
  Check(Ask("谁给耶胡倒水").Contains("有空喝"),"water room");
  Check(Ask("沙漏里装了什么").Contains("微粒珍珠"),"pearl");
  Check(!Ask("Y-07 申请几次").Contains("三次"),"unseen case");
  Start();v.Open("clerk");
  Check(!Ask("Y-07申请探视几次").Contains("三次"),"unseen slip");
  v.Collect("E10");
  string saved=JsonSerializer.Serialize(v.S,opt);
  Check(Ask("他申请过多少次探视？").Contains("三次"),"known visits");
  Check(Ask("为什么？").Contains("必需"),"follow-up");
  Check(Ask("他想探视谁？").Contains("Y-12"),"companion");
  Check(Ask("那他还能向谁申诉？").Contains("未设置"),"appeal");
  Check(Ask("为什么我却可以申辩？").Contains("撤销"),"contrast");
  Check(v.Id=="clerk"&&JsonSerializer.Serialize(v.S,opt)==saved,"question must not update save");
  foreach(string id in new[]{"cleaner","paper","archive","proposal","sign","glass0"})Check(!VisitorQuestions.CanAsk(v.Nodes[id].who),"ineligible "+id);
  Console.WriteLine("PASS side conversation, visible evidence, follow-up and no save changes.");
 }
 static void Speakers(){
  string[] ids={"topics","hearing1","clerk","risk","membership","recall"};
  string[] traits={"一下午","断口","手势和翻到哪一页","急性子","深信不疑","优雅、冷静"};
  var answers=new HashSet<string>();
  const string q="哦？你觉得我为什么不能留下来";
  for(int i=0;i<ids.Length;i++){
   v=new VisitorStory(data);
   if(i>=1){v.S.currentChapter=i==1?1:i<4?2:3;v.S.currentQuest=i==1?"hearing1":i<4?"invest2":"hearing3";}
   if(i>=2)v.S.firstCaseResolved=true;
   if(i>=4){v.S.residencyReviewStarted=true;v.S.verdict=1;v.S.signedExhibits.Add("E07");}
   v.Open(ids[i]);
   var state=JsonSerializer.Serialize(v.S,opt);
   var system=DialoguePrompt.Build(v);
   string subject="";
   var line=VisitorQuestions.Answer(v,q,ref subject);
   Check(VisitorQuestions.CanAsk(v.Who)&&system.Contains(traits[i])&&traits.Count(t=>system.Contains(t))==1,"one character");
   Check(system.Contains("绝不用作呼语")&&!system.Contains("称呼用慧骃、耶胡")&&!system.Contains("你能确认的情况"),"no conflicting address rule");
   Check(answers.Add(line)&&DialoguePrompt.Clean(line)==line&&line!=v.Nodes["reside"].text&&!system.Contains(line),"independent answer "+v.Who);
   Check(state==JsonSerializer.Serialize(v.S,opt),"read only");
   if(i==0)Check(!system.Contains("Y-07")&&!system.Contains("Y-12")&&!system.Contains("离岗")&&!system.Contains("六月十二日"),"no spoilers");
   if(i==1){
    Check(!system.Contains("四百六十")&&!system.Contains("六月十二日"),"port undiscovered");
    v.Collect("E02");system=DialoguePrompt.Build(v);
    Check(system.Contains("六月十二日")&&!system.Contains("四百六十"),"repair without weight");
    v.Collect("E03");Check(DialoguePrompt.Build(v).Contains("四百六十"),"weight discovered");
   }
  }
  foreach(var prefix in new[]{"慧骃，","耶胡, ","慧骃屋主：慧骃，","【慧骃屋主】","耶胡先生，","慧骃："})
   Check(DialoguePrompt.Clean(prefix+"我想听听您怎么说。")=="我想听听您怎么说。","strip "+prefix);
  foreach(var line in new[]{"慧骃国的图上没有英格兰。","耶胡也会惦念同伴。","慧骃也有看错的时候。","我问过那名耶胡，他没回答。"})
   Check(DialoguePrompt.Clean(line)==line,"preserve subject");
  Check(DialoguePrompt.Clean("慧骃，")==""&&DialoguePrompt.Clean("“慧骃，我记得。”")=="我记得。","empty and quoted");
  Console.WriteLine("PASS six distinct voices on the same residency question, greeting cleanup, phase and evidence isolation.");
 }
 static void Main(){
  data=JsonSerializer.Deserialize<StoryData>(File.ReadAllText("Assets/StreamingAssets/Story/visitor.json"),opt);
  v=new VisitorStory(data);
  foreach(var n in data.nodes)foreach(var x in n.choices)Check(x.to==""||x.to.StartsWith("@")||v.Nodes.ContainsKey(x.to),n.id+" -> "+x.to);
  v=new VisitorStory(data,new VisitorSave{loftRead=null});
  foreach(string id in new[]{"L03","L02","L01","L03"}){
   v.Inspect(id);Check(v.Id=="@"+id&&v.Body.Contains(v.Docs[id].body),"loft reading");Next();Reload();
   Check(v.Has(id)&&v.Stage=="welcome"&&v.S.collectedEvidence.Count==0&&v.S.foundIn.Count==0,"private notes stay separate");
  }
  Check(v.S.loftRead.Count==3,"unique notes");
  Console.WriteLine("PASS loft notes in reverse order, revisit, old save, reload, no evidence.");
  Conversation();Speakers();
  int count=0;
  for(int i=0;i<3;i++)for(int e=0;e<3;e++)for(int k=0;k<4;k++)for(int r=0;r<3;r++){Run(i,e,k,r);count++;}
  Minimum();Attachments();Corridor();Review();RotaryFiling();
  Console.WriteLine("PASS minimum path without books or optional records, withdrawal, hearing-specific response.");
  Console.WriteLine("PASS "+count+" routes / "+checks+" assertions. 3 opinions x 3 endings x 4 receipt histories x 3 replies.");
  EvidenceMatrix();
  Console.WriteLine("PASS wrong order, retry, reload, no paper, signature preview, late receipt, optional book, replay.");
 }
}
