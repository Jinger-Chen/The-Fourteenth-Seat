using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Off by default. Record the same controller, collisions, interaction and scene loads as normal play.
public sealed class CouncilPassagePreview : MonoBehaviour
{
    private string output;
    private int count;
    private const int Fps = 24;
    private const float Dt = 1f / Fps;
    private static readonly WaitForEndOfFrame End = new WaitForEndOfFrame();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Requested()
    {
        var args=Environment.GetCommandLineArgs();
        int flag=Array.IndexOf(args,"-council-preview");
        if (flag<0 || flag+1>=args.Length) return;
        var c=new GameObject("Passage preview").AddComponent<CouncilPassagePreview>();
        DontDestroyOnLoad(c.gameObject);
        c.output=Path.GetFullPath(args[flag+1]);
        Directory.CreateDirectory(c.output);
        c.StartCoroutine(c.Walk());
    }

    private void Snap()
    {
        var frame=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(output,count.ToString("D4")+".jpg"),frame.EncodeToJPG(95));
        Destroy(frame);
        count++;
    }

    private static float Ease(float value,float from,float to) =>
        Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,value));

    private static void Aim(LibraryWalker p, Vector3 start, Vector3 end, float t)
    {
        Vector3 eye=p.transform.position;
        p.FacePoint(eye+Vector3.Slerp((start-eye).normalized,(end-eye).normalized,t));
    }

    private IEnumerator Walk()
    {
        Time.captureFramerate=Fps;
        for(int j=0;j<6;j++) yield return null;
        LibraryWalker p=FindAnyObjectByType<LibraryWalker>();
        for (int j=0;j<140;j++)
        {
            if (p && j>11 && !LibraryDoor.IsTransitioning)
                p.WalkTowards(new Vector2(0,7.53f),Dt);
            yield return End;
            Snap();
            if (SceneManager.GetActiveScene().name=="照片拱廊") break;
        }
        if(SceneManager.GetActiveScene().name!="照片拱廊") {Application.Quit(2);yield break;}
        p=FindAnyObjectByType<LibraryWalker>();

        // Follow the main corridor, turning towards the horse as it comes into view.
        Vector3 body=new Vector3(-.88f,1f,9.5f);
        Vector3 face=new Vector3(-.12f,1.51f,9.13f);
        for (int j=0;j<130;j++)
        {
            float z=p.transform.position.z;
            float speed=1-.77f*Ease(z,4.85f,6.65f);
            bool reached=j>8 && p.WalkTowards(new Vector2(-.10f,6.65f),Dt*speed);
            Aim(p,new Vector3(0,1.19f,z+7),body,Ease(z,2.2f,6.55f));
            yield return End;
            Snap();
            if(reached) break;
        }
        // Move gently to the open side of the aisle. Keep the original lens and eye height.
        for (int j=0;j<100;j++)
        {
            float x=Mathf.Lerp(-.10f,1.12f,Ease(j,8,78));
            float z=Mathf.Lerp(6.65f,8.08f,Ease(j,10,87));
            p.WalkTowards(new Vector2(x,z),Dt);
            p.FacePoint(Vector3.Lerp(body,face,Ease(j,25,83)));
            yield return End;
            Snap();
        }

        for (int j=0;j<435;j++)
        {
            float z=p.transform.position.z;
            float x=1.12f*(1-Ease(z,8.2f,15));
            p.WalkTowards(new Vector2(x,Mathf.Min(z+.31f,37.04f)),Dt*Ease(j,27,60));
            float lift=Ease(z,27,37);
            Aim(p,face,new Vector3(0,1.23f+.28f*lift,Mathf.Min(39.33f,z+7f)),Ease(j,0,40));
            yield return End;
            Snap();
            if (p.transform.position.z>=37.038f) break;
        }
        if(p.transform.position.z<37.038f) {Application.Quit(5);yield break;}
        for(int j=0;j<11;j++) {yield return End;Snap();}
        if(!p.TryUseDoor()) {Application.Quit(3);yield break;}
        for(int j=0;j<70;j++)
        {
            yield return End;
            Snap();
            if (SceneManager.GetActiveScene().name=="议事厅") break;
        }
        if(SceneManager.GetActiveScene().name!="议事厅") { Application.Quit(4);yield break; }
        p=FindAnyObjectByType<LibraryWalker>();
        for(int j=0;j<161;j++)
        {
            float t=Ease(j,26,151);
            float r=9.98f-1.45f*t;
            p.WalkTowards(new Vector2(r*Mathf.Sin(.72f*t),-r*Mathf.Cos(.72f*t)),Dt);
            p.FacePoint(new Vector3(0,1.812f+.24f*t,0));
            yield return End;
            Snap();
        }
        File.WriteAllText(Path.Combine(output,"frames.txt"),count.ToString());
        Application.Quit(0);
    }
}
