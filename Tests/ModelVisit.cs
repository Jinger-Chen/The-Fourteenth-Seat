using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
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
            if(!header.StartsWith("POST /v1/chat/completions ")||!body.Contains("沙漏")||!body.Contains("慧骃屋主")||body.Contains("Y-12"))throw new Exception("unexpected context");
            byte[] data=System.Text.Encoding.UTF8.GetBytes("{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"您看漏口，那是微粒珍珠。\"}}]}");
            byte[] start=System.Text.Encoding.UTF8.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nConnection: close\r\nContent-Length: "+data.Length+"\r\n\r\n");
            stream.Write(start,0,start.Length);stream.Write(data,0,data.Length);
        }
    }
    IEnumerator ProbeRun(){
        while(LibraryDoor.IsTransitioning)yield return null;
        yield return null;yield return null;
        if(Room!=Hall)yield break;
        var listener=new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback,0);listener.Start();
        var port=((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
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
        Record("MODEL FIXTURE COMPLETE");Application.Quit();
    }
}
