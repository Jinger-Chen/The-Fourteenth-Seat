using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
public sealed partial class GalleryReader {
    static string probeDir=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","probe28"));
    static string TraceFile=>Path.Combine(probeDir,"probe.log");
    static bool initProbe;
    static void Record(string s){File.AppendAllText(TraceFile,s+"\n");}
    static void BootProbe(){
        if(initProbe)return;initProbe=true;
        Directory.CreateDirectory(probeDir);
        File.WriteAllText(TraceFile,"Unity "+Application.unityVersion+"\n");
        Application.logMessageReceived+=(s,bt,t)=>{if(t==LogType.Exception||t==LogType.Error){Record(s+"\n"+bt);if(t==LogType.Exception)Application.Quit();}};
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
        void Update(){if(Time.realtimeSinceStartup>100){Record("TIMEOUT");Application.Quit();}}
    }
    void BeginProbe(){StartCoroutine(ProbeRun());}
    IEnumerator ProbeRun(){
        while(LibraryDoor.IsTransitioning)yield return null;
        yield return null;yield return null;
        if(Room==Arcade){
            taskUntil=0;
            for(int i=0;i<9;i++){
                if(!Visit(i))throw new Exception("shelf "+i);
                yield return Shot("spine"+i);
                if(Vector3.Distance(focus.Rest,focus.transform.position)>.0001f || focus.GetComponent<MeshRenderer>().sharedMaterial!=BookCloth())throw new Exception("flush white spine "+i);
                if(!ReadAt(new Vector2(Screen.width/2f,Screen.height/2f),false))throw new Exception("pick "+i);
                Back();UpdateFocus();
                if(!Read()||!portrait.Cover||current.id!=books[i].id)throw new Exception("cover "+i);
                for(int f=0;f<14;f++)yield return null;
                if(i==0||i==5)yield return Shot(current.id);
                if(i==0){
                    portrait.Grab(Vector2.zero);portrait.Drag(new Vector2(132,4));
                    yield return Shot("drag");
                    portrait.Cancel();
                }
                Dispatch(KeyCode.C);
                if(portrait.Cover||page!=0)throw new Exception("toggle "+i);
                if(i==1)yield return Shot("opened");
                Dispatch(KeyCode.C);
                if(!portrait.Cover)throw new Exception("toggle back "+i);
                Dispatch(KeyCode.RightArrow);
                for(int f=0;f<18;f++)yield return null;
                if(portrait.Cover||page!=1||portrait.Progress!=1)throw new Exception("turn "+i);
                Dispatch(KeyCode.LeftArrow);
                Dispatch(KeyCode.B);
                Record("PASS "+books[i].id+" cover, open, cover, turn, return");
            }
            Record("PASS all covers");
            for(int d=9;d<=10;d++){
                if(!Visit(d))throw new Exception("desk "+d);
                yield return Shot("desk"+d);
                var mesh=focus.GetComponent<MeshFilter>().sharedMesh;
                if(mesh.bounds.size.y>.1f||focus.GetComponent<MeshRenderer>().sharedMaterial!=BookCloth())throw new Exception("desk shape "+d);
                if(!ReadAt(new Vector2(Screen.width*.5f,Screen.height*.5f),false))throw new Exception("desk click "+d);
                Back();UpdateFocus();
                Record("PASS flat white desk "+d);
            }
            foreach(var label in labels)if(label.GetComponent<MeshRenderer>().sharedMaterial!=BookCloth())throw new Exception("plaque");
            if(!VisitArtwork(0))throw new Exception("art visit");
            yield return Shot("art-label");
            if(!Read())throw new Exception("read art");
            Back();
            if(!receipt || receipt.GetComponent<MeshRenderer>().sharedMaterials[17]!=BookCloth())throw new Exception("receipt paper");
            if(!gateSign||!gateReverse||!workSign)throw new Exception("signs");
            Record("PASS "+labels.Length+" white labels, art visit, receipt and signs");
            if(BookCloth().GetVector("_Tint")!=Vector4.one)throw new Exception("tint");
            var sheet=GameObject.Find("公示单");
            if(!sheet||sheet.GetComponent<MeshRenderer>().sharedMaterial!=BookCloth())throw new Exception("notice");
            Record("PASS notice sheet");
            foreach(var pair in displays){
                if(pair.Key=="E04"){
                    var mesh=pair.Value.transform.Find("缺齿传动轮");
                    if(!mesh||mesh.GetComponent<MeshRenderer>().sharedMaterial!=BookCloth())throw new Exception("gear paper");
                    continue;
                }
                var copy=pair.Value.transform;
                if(posts.Contains(copy)||copy.childCount!=0||copy.GetComponent<Collider>()||
                   copy.GetComponent<MeshRenderer>().sharedMaterial!=BookCloth()||
                   copy.GetComponent<MeshFilter>().sharedMesh.name!="Clothbound volume"||
                   copy.position!=At(pair.Key).pos)throw new Exception("seat book "+pair.Key);
                Record("PASS document "+pair.Key);
            }
            if(!walker.TryPlace(new Vector3(15.15f,1.62f,30.7f),Quaternion.identity))throw new Exception("gate position");
            walker.FacePoint(At("passSign").pos);UpdateFocus();
            yield return Shot("gate");
            if(point?.key!="passSign"||StopKey(point)!=KeyCode.Y)throw new Exception("gate prompt");
            UseStop(point);
            if(story.Id!=story.PassSign)throw new Exception("translation");
            Record("PASS notice, registration sheets, gate Y translation");
            SceneManager.LoadScene(Chamber);yield break;
        }
        if(Room==Chamber){
            if(folder.GetComponent<MeshRenderer>().sharedMaterial!=BookCloth()||slipInHand.GetComponent<MeshRenderer>().sharedMaterial!=BookCloth())throw new Exception("council papers");
            Record("PASS council papers");
            Record("WHITE TEST COMPLETE");Application.Quit();yield break;
        }
        if(Room!=Hall)yield break;
        taskUntil=noticeUntil=0;
        int screens=0;
        foreach(var monitor in shelf)if(monitor.kind==ShelfVolume.Kind.Screen){
            screens++;
            if(monitor.GetComponent<MeshRenderer>().sharedMaterial==BookCloth())throw new Exception("white assigned to screen");
        }
        Record("PASS "+screens+" unchanged terminal materials");
        walker.ResetToEntrance();
        if(!walker.TryPlanUpperWalk(out var route))throw new Exception("no path");
        void Walk(Vector2 p){
            for(int i=0;i<120;i++)if(walker.WalkTowards(p,.04f))return;
            throw new Exception("blocked at "+transform.position+" -> "+p);
        }
        foreach(var p in route)Walk(p);
        Record("PASS stairs to east bridge "+route.Count+" steps at "+transform.position);
        string stage=story.Stage;
        string evidence=string.Join(",",story.S.collectedEvidence);
        Record("Before reading: "+evidence);
        foreach(string k in new[]{"L01","L03","L02"}){
            if(k!="L01"){
                int first=k=="L03"?0:90;
                for(int j=first;j<=first+90;j++){
                    float a=j*Mathf.Deg2Rad;
                    Walk(new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(j==first+90?7.28f:7.50f));
                }
            }
            var item=At(k);
            taskUntil=noticeUntil=0;walker.FacePoint(item.pos);UpdateFocus();
            Record(k+" at "+transform.position+" focus "+point?.key);
            if(point?.key!=k||StopKey(point)!=KeyCode.Y)throw new Exception("bad focus");
            yield return Shot(k+"-shelf");
            var row=GameObject.Find("阁楼书列 · "+k);
            if(!row||GameObject.Find("托板")||GameObject.Find("马蹄火漆封缄"))throw new Exception("stray display "+k);
            int white=0;
            foreach(Transform book in row.transform)if(book.name=="白色书脊"){
                white++;
                if(book.GetComponent<MeshRenderer>().sharedMaterial!=BookCloth())throw new Exception("cloth "+k);
            }
            if(white<3)throw new Exception("missing white cloth "+k);
            Record("PASS "+k+" "+white+" white spines and no stand");
            UseStop(item);
            if(story.Id!="@"+k||!story.Has(k))throw new Exception("read "+k);
            yield return Shot(k+"-text");
            if(!prints.ContainsKey(k)||!prints[k])throw new Exception("missing read plate "+k);
            Advance(0);
        }
        story=null;LoadStory();
        if(story.S.loftRead.Count!=3||string.Join(",",story.S.collectedEvidence)!=evidence||story.Stage!=stage)throw new Exception("save");
        Record("After reload: "+string.Join(",",story.S.collectedEvidence));
        OpenJournal();SetSection(6);
        if(rows.Count!=3)throw new Exception("journal");
        yield return Shot("loft-notes");
        cursorIndex=1;OpenRow();
        if(story.Id!="@L03"||story.S.loftRead.Count!=3)throw new Exception("revisit");
        Record("PASS notes reload, revisit and isolation");
        SceneManager.LoadScene(Arcade);
    }
}
