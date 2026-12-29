using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Collections;
using System.Collections.Generic;
public sealed partial class GalleryReader {
    static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","probe24"));
    static string TraceFile=>Path.Combine(probeDir,"probe.log");
    static bool initProbe;
    static void Record(string s){File.AppendAllText(TraceFile,s+"\n");}
    static void BootProbe(){
        if(initProbe)return;initProbe=true;
        Directory.CreateDirectory(probeDir);
        File.WriteAllText(TraceFile,"Unity "+Application.unityVersion+"\n");
        Application.logMessageReceived+=(s,bt,t)=>{if(t==LogType.Exception||t==LogType.Error){Record(s+"\n"+bt);}};
        Application.runInBackground=true;
        Application.targetFrameRate=30;
        var test=new GameObject("Probe timer");
        DontDestroyOnLoad(test);
        test.AddComponent<TripObserver>();
        Record("runtime "+SystemInfo.graphicsDeviceType+" "+Screen.width+"x"+Screen.height);
    }
    static IEnumerator Shot(string s){
        for(int i=0;i<5;i++)yield return null;
        yield return new WaitForEndOfFrame();
        var tex=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(probeDir,s+".png"),tex.EncodeToPNG());Destroy(tex);Record("image "+s);
    }
    public class TripObserver:MonoBehaviour {
        void Update(){if(Time.realtimeSinceStartup>65){Record("TIMEOUT");Application.Quit();}}
    }
    void BeginProbe(){StartCoroutine(ProbeRun());}
    static void Require(bool ok,string name){if(!ok)throw new Exception(name);Record("PASS "+name);}
    // Local protocol fixture only, no model, external service or private saves.
    static void ReplyOnce(System.Net.Sockets.TcpListener listener){
        using(var connection=listener.AcceptTcpClient())
        using(var stream=connection.GetStream()){
            stream.ReadTimeout=15000;
            string header="";
            while(!header.EndsWith("\r\n\r\n")&&header.Length<6000)header+=(char)stream.ReadByte();
            if(header.ToLowerInvariant().Contains("100-continue")){
                byte[] interim=System.Text.Encoding.UTF8.GetBytes("HTTP/1.1 100 Continue\r\n\r\n");
                stream.Write(interim,0,interim.Length);
            }
            string len=System.Text.RegularExpressions.Regex.Match(header,@"(?i)Content-Length:\s*(\d+)").Groups[1].Value;
            byte[] bytes=new byte[int.Parse(len)];
            for(int i=0;i<bytes.Length;){int n=stream.Read(bytes,i,bytes.Length-i);if(n<=0)throw new EndOfStreamException();i+=n;}
            string body=System.Text.Encoding.UTF8.GetString(bytes);
            if(header.ToLowerInvariant().Contains("authorization:")||!header.StartsWith("POST /v1/chat/completions ")||!body.Contains("沙漏")||!body.Contains("慧骃屋主")||body.Contains("Y-12"))throw new Exception("unexpected context");
            byte[] data=System.Text.Encoding.UTF8.GetBytes("{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"慧骃，您看漏口，那是微粒珍珠。\"}}]}");
            byte[] start=System.Text.Encoding.UTF8.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nConnection: close\r\nContent-Length: "+data.Length+"\r\n\r\n");
            stream.Write(start,0,start.Length);stream.Write(data,0,data.Length);
        }
    }
    // No socket is opened for the cloud test, even when the request is invalid.
    sealed class FakeDeepSeek:HttpMessageHandler {
        public bool valid,roleHistory;
        public int status=200,delayMs,calls;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,System.Threading.CancellationToken token){
            calls++;
            if(delayMs>0)await Task.Delay(delayMs,token);
            string payload=await req.Content.ReadAsStringAsync();
            roleHistory=payload.Contains("\"role\":\"assistant\",\"content\":\"先前的回答\"")&&
                payload.Contains("\"role\":\"user\",\"content\":\"刚才的问题\"")&&
                payload.Contains("一下午")&&!payload.Contains("你能确认的情况")&&!payload.Contains("称呼用慧骃、耶胡");
            valid=req.Method==HttpMethod.Post&&req.RequestUri.AbsoluteUri=="https://api.deepseek.com/chat/completions"&&
                req.Headers.Authorization?.ToString()=="Bearer mock-only"&&!payload.Contains("mock-only")&&
                payload.Contains("\"model\":\"deepseek-flash\"")&&payload.Contains("\"thinking\":{\"type\":\"disabled\"}")&&
                payload.Contains("沙漏")&&payload.Contains("慧骃屋主")&&!payload.Contains("Y-12");
            return new HttpResponseMessage((System.Net.HttpStatusCode)status){
                Content=new StringContent(status==200?"{\"choices\":[{\"message\":{\"content\":\"慧骃，漏口只能容下一颗珍珠。\"}}]}":"mock-only")};
        }
    }
    IEnumerator ProbeRun(){
        while(LibraryDoor.IsTransitioning)yield return null;
        yield return null;yield return null;
        if(Room!=Hall)yield break;
        var listener=new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback,0);listener.Start();
        var port=((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        Environment.SetEnvironmentVariable("SEAT_CHAT_PROVIDER",null);
        Environment.SetEnvironmentVariable("DEEPSEEK_API_KEY","mock-only");
        Environment.SetEnvironmentVariable("SEAT_CHAT_MODEL","test-fixture");
        Environment.SetEnvironmentVariable("SEAT_CHAT_URL","http://127.0.0.1:"+port+"/v1/chat/completions");
        var task=System.Threading.Tasks.Task.Run(()=>ReplyOnce(listener));
        Talk("topics");BeginQuestion();Require(LocalDialogue.Enabled,"loopback enabled");
        questionInput="沙漏里是什么？";SubmitQuestion();
        while(pendingAnswer!=null)yield return null;
        listener.Stop();
        if(task.IsFaulted)Record(task.Exception.ToString());
        Require(reply=="您看漏口，那是微粒珍珠。"&&source=="本机模型","Chinese chat wire / fixture response only");
        questionInput="为什么沙漏里是珍珠？";SubmitQuestion();
        while(pendingAnswer!=null)yield return null;
        Require(source.StartsWith("本地案卷")&&reply.Contains("十七遍"),"fallback after service stops");
        questionInput="再说一次";SubmitQuestion();EndQuestion();
        Require(!asking&&pendingAnswer==null&&reply=="","cancel and erase");
        Environment.SetEnvironmentVariable("SEAT_CHAT_PROVIDER","deepseek");
        BeginQuestion();
        Require(source=="DeepSeek"&&LocalDialogue.Enabled,"explicit DeepSeek selected over configured loopback");
        Environment.SetEnvironmentVariable("SEAT_CHAT_PROXY_PORT","45432");
        using(var cloud=LocalDialogue.Handler(true))
        using(var local=LocalDialogue.Handler(false)){
            var proxy=cloud.Proxy?.GetProxy(new Uri("https://api.deepseek.com/chat/completions"));
            Require(proxy!=null&&proxy.Host=="127.0.0.1"&&proxy.Port==45432&&cloud.UseProxy&&!local.UseProxy,
                "only DeepSeek uses configured HTTPS proxy");
            Require(!cloud.AllowAutoRedirect&&!cloud.UseCookies,"no redirects or cookies");
        }
        Environment.SetEnvironmentVariable("SEAT_CHAT_PROXY_PORT",null);
        using(var local=LocalDialogue.CreateClient(false))Require(local.Timeout.TotalSeconds==12,"12s local timeout");
        var fake=new FakeDeepSeek();
        using(var transport=LocalDialogue.CreateClient(true,fake)){
            Require(transport.Timeout.TotalSeconds==60,"60s DeepSeek timeout");
            foreach(int code in new[]{200,401,402,429}){
                fake.status=code;fake.valid=false;
                var result=LocalDialogue.Ask(story,"刚才的问题","先前的回答","沙漏里是什么？",default,transport);
                while(!result.IsCompleted)yield return null;
                Require(fake.roleHistory,"host prompt and separate previous user and assistant messages");
                Require(fake.valid,"fixed HTTPS endpoint, authorization, no key in body, model and context");
                Require(result.IsCompletedSuccessfully,"mock request completed");
                var (line,issue)=result.Result;
                Require(code==200?line=="漏口只能容下一颗珍珠。"&&issue=="":line==""&&
                    issue==(code==401?"密钥验证失败":code==402?"账户余额不足":"请求过于频繁"),"mock DeepSeek status "+code);
            }
        }
        fake.status=200;fake.delayMs=13000;
        using(var slow=LocalDialogue.CreateClient(true,fake)){
            int sent=fake.calls;
            lastQuestion="沙漏里是什么？";
            reply="本地案卷";
            cancelAnswer=new System.Threading.CancellationTokenSource();
            questionSentAt=Time.realtimeSinceStartup;
            pendingAnswer=LocalDialogue.Ask(story,"","",lastQuestion,cancelAnswer.Token,slow);
            while(pendingAnswer!=null&&Time.realtimeSinceStartup-questionSentAt<12.1f)yield return null;
            Require(pendingAnswer!=null,"still waiting after the old 12s limit");
            yield return Shot("Waiting");
            while(pendingAnswer!=null)yield return null;
            Require(reply=="漏口只能容下一颗珍珠。"&&source=="DeepSeek"&&fake.calls==sent+1,"13s response shown once without retry");
            yield return Shot("Reply");
            using(var stop=new System.Threading.CancellationTokenSource()){
                var cancelled=LocalDialogue.Ask(story,"","","沙漏",stop.Token,slow);
                stop.Cancel();
                while(!cancelled.IsCompleted)yield return null;
                Require(cancelled.Result.issue=="已取消","manual cancellation is not timeout");
            }
        }
        using(var timeout=LocalDialogue.CreateClient(true,new FakeDeepSeek{delayMs=500})){
            timeout.Timeout=TimeSpan.FromMilliseconds(100);
            var failed=LocalDialogue.Ask(story,"","","沙漏",default,timeout);
            while(!failed.IsCompleted)yield return null;
            Require(failed.Result.issue=="等待超时","simulated network timeout");
        }
        EndQuestion();
        Environment.SetEnvironmentVariable("DEEPSEEK_API_KEY",null);
        Require(!LocalDialogue.Enabled,"no cloud or implicit loopback fallback without key");
        FinishPanel();
        var keys=new[]{"topics","hearing1","clerk","risk","membership","recall"};
        var unique=new HashSet<string>();
        for(int i=0;i<keys.Length;i++){
            story.S.currentChapter=i==0?0:i==1?1:i<4?2:3;
            story.S.currentQuest=i==0?"welcome":i==1?"hearing1":i<4?"invest2":"hearing3";
            story.S.firstCaseResolved=i>=2;
            if(i==4){story.S.residencyReviewStarted=true;story.S.verdict=1;story.S.signedExhibits.Add("E07");}
            Talk(keys[i]);BeginQuestion();Require(asking&&lastQuestion==""&&reply=="","clean start "+keys[i]);
            var save=JsonUtility.ToJson(story.S);
            questionInput="哦？你觉得我为什么不能留下来";SubmitQuestion();
            Require(source=="本地案卷"&&unique.Add(reply)&&reply.Length>10&&DialoguePrompt.Clean(reply)==reply,"offline "+keys[i]);
            yield return Shot("Role"+i);
            EndQuestion();Require(JsonUtility.ToJson(story.S)==save,"no save changes "+keys[i]);
            FinishPanel();
        }
        Record("MODEL FIXTURE COMPLETE");Application.Quit();
    }
}
