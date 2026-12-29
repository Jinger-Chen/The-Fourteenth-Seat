using UnityEngine;
using System;
using System.IO;
using System.Collections;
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
    public class TripObserver:MonoBehaviour{
        void Update(){if(Time.realtimeSinceStartup>65){Record("TIMEOUT");Application.Quit();}}
    }
    void BeginProbe(){StartCoroutine(ProbeRun());}
    static void Verify(bool ok,string name){Record((ok?"PASS ":"FAIL ")+name);}
    // One material, white and jade swatches. Each individual bead must stay
    // in its own swatch while the U coordinate varies with its facets.
    static int Swatches(Mesh mesh,int slot){
        int mask=0;
        var uv=mesh.uv;
        foreach(int v in mesh.GetTriangles(slot))mask|=1<<Mathf.FloorToInt(uv[v].y*2);
        return mask;
    }
    static bool CheckCuts(Mesh mesh){
        var p=mesh.vertices;var uv=mesh.uv;
        var ix=mesh.GetTriangles(1);
        const int bead=8*10*3;
        float min=1,max=0;
        if(ix.Length%bead!=0)return false;
        for(int t=0;t<ix.Length;t+=bead){
            var box=new Bounds(p[ix[t]],Vector3.zero);
            for(int k=t;k<t+bead;k++){
                if(uv[ix[k]].y!=uv[ix[t]].y)return false;
                box.Encapsulate(p[ix[k]]);
            }
            max=Mathf.Max(max,box.size.x);
            min=Mathf.Min(min,box.size.x);
        }
        return min>.02f&&max>2*min;
    }
    static int crossings;
    IEnumerator Cross(LibraryDoor door){
        bool entered=walker.ShowCurtain()&&door.TryEnter(walker);
        Verify(entered,Room+" curtain pass");
        if(!entered){Application.Quit();yield break;}
        crossings++;
        var middle=door.transform.Find("旧银珠串 14");
        while(LibraryDoor.IsTransitioning&&Quaternion.Angle(middle.localRotation,Quaternion.identity)<.2f)
            yield return null;
        Verify(Quaternion.Angle(middle.localRotation,Quaternion.identity)>=.2f,Room+" moving strands");
    }
    IEnumerator ProbeRun(){
        while(LibraryDoor.IsTransitioning)yield return null;
        yield return null;yield return null;
        taskUntil=noticeUntil=0;walker.enabled=false;walker.HudVisible=false;
        void View(Vector3 p,Vector3 q,float fov){
            transform.position=p;transform.LookAt(q);eye.fieldOfView=fov;
        }
        void Act(string key){
            story.S.currentChapter=story.Quests[key].chapter;story.S.currentQuest=key;
            SyncStops();taskUntil=noticeUntil=0;
        }
        bool hall=Room==Hall;
        string side=hall?"Library":"Arcade";
        if(crossings==2){
            Verify(hall,"return from arcade through curtain");
            Record("COMPLETE");Application.Quit();yield break;
        }
        Act(hall?"welcome":"invest1");
        if(hall){
            // Verify the authored colours as loaded, without applying a preview palette.
            var covers=new System.Collections.Generic.Dictionary<string,string>();
            foreach(var renderer in FindObjectsByType<MeshRenderer>())
                foreach(var mat in renderer.sharedMaterials)
                    if(mat && mat.name.StartsWith("Surface-",StringComparison.Ordinal))
                        covers[mat.name]=ColorUtility.ToHtmlStringRGB(mat.color);
            int[] ids={15,16,17,18,19,20,45,47,48,49,50,51};
            string[] umber={"6C5E40","644F3E","4D402A","7D694F","5B4634","4B4431",
                            "473E2A","43352A","4C3F2A","5C4D3A","705640","877A58"};
            for(int i=0;i<ids.Length;i++)
                Verify(covers.TryGetValue($"Surface-{ids[i]:000}",out var hex)&&hex==umber[i],
                    $"book cover {ids[i]} {umber[i]}");
            foreach(string tone in new[]{"4C422D","685240","3D3222","453A2B","604A37","3A3426","5A4E35","FFFFFF"})
                Verify(cloth.TryGetValue(tone,out var mat)&&ColorUtility.ToHtmlStringRGB(mat.color)==tone,
                    "loft binding "+tone);
            Verify(covers.TryGetValue("Surface-046",out var paper)&&paper=="D3C09E","ivory page edges preserved");
            View(new Vector3(0,1.45f,3.05f),new Vector3(.33f,1.9f,7.52f),52);
            yield return Shot("Arch");
            View(new Vector3(-3.78f,1.56f,1.12f),new Vector3(-5.34f,2.12f,6.08f),54);
            yield return Shot("Corner");
            View(new Vector3(-6.93f,6.17f,-.86f),new Vector3(-8.22f,6.15f,.07f),45);
            yield return Shot("Loft");
            View(new Vector3(-2.25f,1.58f,1.98f),new Vector3(-4.55f,4.16f,5.73f),75);
            yield return Shot("Rotunda");
        }
        var door=Array.Find(FindObjectsByType<LibraryDoor>(),item=>!item.IsPanelDoor);
        Record("door "+door.name+" "+door.transform.position);
        var pearl=curtains[door.transform].finish;
        int count=0,swatches=0;
        foreach(Transform strand in door.transform){
            if(!strand.name.StartsWith("旧银珠串 ")||!strand.gameObject.activeSelf)continue;
            var slots=strand.GetComponent<MeshRenderer>().sharedMaterials;
            swatches|=Swatches(strand.GetComponent<MeshFilter>().sharedMesh,1);
            if(slots.Length==2&&slots[0]==OfficeSilver()&&slots[1]==pearl)count++;
        }
        Verify(count==27,side+" arch 27 nacre strands with silver wires ("+count+")");
        Verify(swatches==3&&CheckCuts(door.transform.Find("旧银珠串 14").GetComponent<MeshFilter>().sharedMesh),
            side+" mixed diameters and white and jade pearls");
        var center=door.transform.position+Vector3.up*1.21f;
        View(center+door.transform.forward*3.05f,center,54);
        yield return Shot(side);
        var white=pearl.GetVector("_Tint");
        View(center+door.transform.forward*.79f+Vector3.right*.86f,center,46);
        yield return Shot(side+"Detail");
        var sideLight=pearl.GetVector("_Tint");
        Vector3 front=white,oblique=sideLight;
        Verify((front.normalized-oblique.normalized).magnitude<.0001f,side+" stable hue with viewing angle");
        float shift=(white-sideLight).magnitude;
        Verify(shift>.001f&&shift<.12f,side+" angle-dependent sheen "+shift);
        if(hall){
            for(int i=1;i<=3;i++){
                var pod=GameObject.Find($"旧银珠帘办公舱 · 展开 · {i:00}").GetComponent<MeshRenderer>();
                var ms=pod.sharedMaterials;
                var fitted=pod.GetComponent<MeshFilter>().sharedMesh;
                int shades=0;
                for(int k=0;k<ms.Length;k++)if(ms[k]==curtains[pod.transform].finish)shades|=Swatches(fitted,k);
                Verify(shades==3,"pod "+i+" white and jade pearls");
                Verify(Array.FindAll(ms,m=>m==curtains[pod.transform].finish).Length==4&&ms[4]==OfficeSilver(),
                    "pod "+i+" beads coated and office silver preserved");
            }
            View(new Vector3(4.39f,1.47f,4.31f),new Vector3(3.45f,1.54f,4.83f),60);
            yield return Shot("Inside");
            View(new Vector3(4.45f,1.34f,2.06f),new Vector3(3.24f,1.3f,4.37f),47);
            yield return Shot("Office");
            yield return Cross(door);yield break;
        }
        var strands=bar.Find("Strands");
        var gateSlots=strands.GetComponent<MeshRenderer>().sharedMaterials;
        var mesh=strands.GetComponent<MeshFilter>().sharedMesh;
        Verify(gateSlots.Length==2&&gateSlots[0]==OfficeSilver()&&gateSlots[1]==curtains[bar.parent].finish,
            "gate silver wire and nacre");
        Verify(gateSlots[1].mainTexture==pearl.mainTexture&&mesh.uv.Length==mesh.vertexCount,
            "shared nacre ramp and gate facet coordinates");
        Verify(mesh.GetIndexCount(0)==31*5*6&&mesh.GetIndexCount(1)==31*12*8*10*3,"31 wires and 372 faceted beads");
        Verify(Swatches(mesh,1)==3&&CheckCuts(mesh),"gate mixed diameters and white and jade pearls");
        var uv=mesh.uv;
        var ix=mesh.GetTriangles(1);
        int jade=0;
        for(int k=0;k<ix.Length;k+=8*10*3)if(uv[ix[k]].y>.5f)jade++;
        Verify(jade==62,"gate 310 white shell and 62 jade beads");
        var gate=At("gate").pos;
        var aim=new Vector3(gate.x,.84f,gate.z);
        View(aim+new Vector3(.01f,.32f,-3.14f),aim,41);
        yield return Shot("Gate");
        View(aim+new Vector3(1.63f,.33f,-2.7f),aim,43);
        yield return Shot("Angle");
        View(aim+new Vector3(-1.40f,.34f,-2.96f),aim-Vector3.right*.33f,42);
        yield return Shot("ThreeQuarter");
        View(aim+new Vector3(-1.72f,-.05f,-1.16f),aim+new Vector3(-1.04f,-.12f,0),42);
        yield return Shot("Mark");
        View(aim+new Vector3(.72f,-.15f,-.94f),aim-Vector3.up*.23f,42);
        yield return Shot("GateDetail");
        yield return Cross(door);
    }
}
