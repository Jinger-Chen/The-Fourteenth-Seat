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
  var choice=opinion==0?"punish":opinion==2?"abstain":v.Has("E10")?"defend":"uncertain";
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
  if(v.Has("E10"))Go("contrast","ability","proof","silence","doubt","continue","challenge");
  else Go("language","listening","continue","challenge");
  Check(!v.Options.Any(x=>x.to=="code"),"unread code");
  if(reply==2){Pick("");v.Book("BOOK_06");v.Open(v.Council);Go("code","scope","continue","challenge");}
  Pick("final");
  if(ending==0){Go("stay","permit","");Check(v.S.hasResidentBadge&&!v.S.hasEnvoyBadge,"resident");v.Open("lastShift");}
  if(ending==1){Go("proposal","defer","");v.Open(v.Council);Check(v.Has("N02"),"proposal");}
  if(ending==2){Go("leave","again","returnBadge","");Check(!v.S.hasEnvoyBadge,"return badge");v.Open("exit");}
  Pick("ending"+ending);Pick("question");
  Check(v.S.endingType==VisitorStory.Endings[ending]&&snapshot==v.S.signedCaseRecord,"ending");
  Next();Check(v.Stage=="challenge"&&v.S.signedCaseRecord==snapshot&&!v.Has("N02"),"replay");
 }
 static void Minimum(){
  v=new VisitorStory(data);v.Open(v.Host(true));Go("topics","");v.Open(v.Host(true));Go("report","");
  v.Open(v.Council);Go("accept","check","");v.Open(v.Council);Go("@fault","");
  v.Inspect("E02");Next();v.Open(v.Council);Go("@fault","repair","verify","causation","weight","@weight","");
  v.Inspect("E03");Next();v.Open(v.Council);Go("@weight","weighed","ack","apology","thanks","badge","@E05","");
  Check(!v.Has("E04")&&!v.Has("E01"),"unnecessary evidence");
  v.Open(v.Host(false));Next();v.Open(v.Council);Go("risk","questions","permission","");
  v.Inspect("E07");Next();v.Open(v.Council);Go("file","opinion","punish","sign");Next();Next();Next();
  Reload();v.Open(v.Host(true));Go("@N01","");v.Open(v.Council);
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
  int count=0;
  for(int i=0;i<3;i++)for(int e=0;e<3;e++)for(int k=0;k<4;k++)for(int r=0;r<3;r++){Run(i,e,k,r);count++;}
  Minimum();Attachments();Corridor();
  Console.WriteLine("PASS minimum path without books or optional records, withdrawal, hearing-specific response.");
  Console.WriteLine("PASS "+count+" routes / "+checks+" assertions. 3 opinions x 3 endings x 4 receipt histories x 3 replies.");
  Console.WriteLine("PASS wrong order, retry, reload, no paper, signature preview, late receipt, optional book, replay.");
 }
}
