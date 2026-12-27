using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Offline capture, only when explicitly requested from the command line.
public sealed class CouncilFilm : MonoBehaviour
{
    private static readonly WaitForEndOfFrame End = new WaitForEndOfFrame();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartIfRequested()
    {
        var args=Environment.GetCommandLineArgs();
        int i=Array.IndexOf(args, "-roundtable-film");
        if (i<0 || i+1>=args.Length) return;
        var director=new GameObject("Round table camera").AddComponent<CouncilFilm>();
        DontDestroyOnLoad(director.gameObject);
        director.StartCoroutine(director.Film(args[i+1]));
    }

    IEnumerator Film(string folder)
    {
        if (SceneManager.GetActiveScene().name!="议事厅") SceneManager.LoadScene("议事厅");
        yield return null;
        yield return new WaitForSecondsRealtime(.6f);
        var cam=Camera.main;
        cam.GetComponent<GalleryEntryUI>().enabled=false;
        cam.GetComponent<LibraryWalker>().enabled=false;
        if (GameObject.Find("圆桌议员").transform.childCount!=13) {Application.Quit(5);yield break;}
        Directory.CreateDirectory(folder);
        int count=0;
        void Aim(Vector3 p, Vector3 target, float angle)
        {
            cam.transform.SetPositionAndRotation(p,Quaternion.LookRotation(target-p));
            cam.fieldOfView=angle;
        }
        // Establish the opening in the ring, travel beside the robes,
        // face the chair, and pull back to reveal the whole table.
        foreach(int length in new[]{96,96,96,96})
        {
            int cut=count/96;
            for(int f=0;f<length;f++)
            {
                float t=Mathf.SmoothStep(0,1,f/(length-1f));
                switch(cut)
                {
                    case 0:
                        Aim(new Vector3(0,.94f,-9.98f+3.18f*t),new Vector3(0,1.76f-.32f*t,0),54-9*t);
                        break;
                    case 1:
                        float u=.105f+.45f*t;
                        Aim(new Vector3(8.16f*Mathf.Sin(u),1.18f,-8.16f*Mathf.Cos(u)),
                            new Vector3(2.85f+t*1.14f,1.14f,-3.45f+t*.88f),38);
                        break;
                    case 2:
                        Aim(new Vector3(-2.08f+.85f*t,1.22f+.11f*t,2.58f-.43f*t),
                            new Vector3(.04f*t,1.4f+.095f*t,5.06f-.18f*t),30-5*t);
                        break;
                    default:
                        Aim(new Vector3(0,1.92f+.74f*t,-8.22f-2.43f*t),
                            new Vector3(0,1.20f-.15f*t,-1.7f),43+8*t);
                        break;
                }
                yield return End;
                var frame=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder,count.ToString("D4")+".jpg"),frame.EncodeToJPG(97));
                Destroy(frame);count++;
            }
        }
        File.WriteAllText(Path.Combine(folder,"frames.txt"),count.ToString());
        Debug.Log("ROUND TABLE frames "+count);
        Application.Quit(0);
    }
}
