using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Offline preview of the two faces of the door. Only used with -portal-film <folder>.
public sealed class PortalFilm : MonoBehaviour
{
    string folder;
    int frame;
    const int rate=24;
    internal static bool Recording { get; private set; }
    readonly WaitForEndOfFrame eof=new WaitForEndOfFrame();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RunIfRequested()
    {
        var args=Environment.GetCommandLineArgs();
        int i=Array.IndexOf(args,"-portal-film");
        if(i<0 || i+1>=args.Length) return;
        var film=new GameObject("Door preview").AddComponent<PortalFilm>();
        film.folder=args[i+1]; Directory.CreateDirectory(film.folder);
        DontDestroyOnLoad(film.gameObject);
        film.StartCoroutine(film.Record());
    }
    void Take()
    {
        var tex=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(folder,frame.ToString("D4")+".jpg"),tex.EncodeToJPG(97));
        Destroy(tex); frame++;
    }
    void Tour(Camera cam,Vector3 p, Vector3 target,float fov)
    {
        cam.transform.SetPositionAndRotation(p,Quaternion.LookRotation(target-p));
        cam.fieldOfView=fov;
    }
    static float Ease(float value,int a,int b) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,value));
    IEnumerator Record()
    {
        Recording=true;
        Time.captureFramerate=rate;
        Application.runInBackground=true;
        if(SceneManager.GetActiveScene().name!="议事厅") SceneManager.LoadScene("议事厅");
        for(int i=0;i<10;i++)yield return null;
        var cam=Camera.main;
        var p=cam.GetComponent<LibraryWalker>();
        p.enabled=false;
        cam.GetComponent<GalleryEntryUI>().enabled=false;
        for(int j=0;j<96;j++) {
            float t=Ease(j,0,90);
            Tour(cam,new Vector3(4.12f*(1-t),1.71f-.16f*t,-6.20f+1.38f*t),new Vector3(0,2.36f-.03f*t,-10.85f),56-2*t);
            yield return eof;Take();
        }
        for(int j=0;j<72;j++) {
            float t=Ease(j,3,70);
            Tour(cam,new Vector3(-.61f+.92f*t,2.88f-1.47f*t,-7.82f-.52f*t),new Vector3(0,4.13f-2.39f*t,-10.84f),42-4*t);
            yield return eof;Take();
        }
        Debug.Log("PORTAL WALK "+frame);
        p.enabled=true;cam.fieldOfView=60;
        if(!p.TryPlace(new Vector3(0,1.62f,-5.76f),Quaternion.Euler(0,180,0))) {Application.Quit(11);yield break;}
        for(int j=0;j<66;j++) {
            float z=-5.76f-2.89f*Ease(j,0,61);
            p.WalkTowards(new Vector2(0,z),1f/rate);
            p.FacePoint(new Vector3(0,2.13f-.56f*Ease(j,0,60),-10.92f));
            yield return eof;Take();
        }
        if(!p.TryUseDoor()) {Application.Quit(12);yield break;}
        for(int j=0;j<128;j++) {
            yield return eof;Take();
            if(SceneManager.GetActiveScene().name=="照片拱廊")break;
        }
        if(SceneManager.GetActiveScene().name!="照片拱廊") {Application.Quit(13);yield break;}
        cam=Camera.main;
        cam.GetComponent<GalleryEntryUI>().enabled=false;
        for(int j=0;j<28;j++){yield return eof;Take();}
        Debug.Log("PORTAL GALLERY "+frame);
        p=cam.GetComponent<LibraryWalker>();
        if(!p.TryPlace(new Vector3(0,1.62f,34.45f),Quaternion.identity)) {Application.Quit(14);yield break;}
        for(int j=0;j<75;j++) {
            float z=34.45f+2.64f*Ease(j,14,70);
            p.WalkTowards(new Vector2(0,z),1f/rate);
            p.FacePoint(new Vector3(0,1.78f-.47f*Ease(j,13,71),39.33f));
            yield return eof;Take();
        }
        if(!p.TryUseDoor()) {Application.Quit(15);yield break;}
        for(int j=0;j<128;j++) {
            yield return eof; Take();
            if(SceneManager.GetActiveScene().name=="议事厅")break;
        }
        if(SceneManager.GetActiveScene().name!="议事厅") {Application.Quit(16);yield break;}
        Debug.Log("PORTAL HOME "+frame);
        cam=Camera.main;
        cam.GetComponent<GalleryEntryUI>().enabled=false;
        cam.GetComponent<LibraryWalker>().enabled=false;
        for(int j=0;j<64;j++) {
            float t=Ease(j,4,62);
            Tour(cam,new Vector3(0,.94f+.81f*t,-9.98f+1.3f*t),new Vector3(0,1.813f-.49f*t,0),60-8*t);
            yield return eof;Take();
        }
        File.WriteAllText(Path.Combine(folder,"frames.txt"),frame.ToString());
        Debug.Log("PORTAL FILM COMPLETE "+frame);
        Application.Quit(0);
    }
}
