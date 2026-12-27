using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class CouncilAuthor
{
    public static void StageDelegates()
    {
        RelightCouncil();
        CaptureDelegates();
    }

    public static void CaptureDelegates()
    {
        EditorSceneManager.OpenScene(HallPath);
        var cam=Camera.main;
        var args=Environment.GetCommandLineArgs();
        int ix=Array.IndexOf(args,"-council-shots");
        string dir=Path.GetFullPath(ix>=0 && ix+1<args.Length ? args[ix+1] : "Temp/CouncilShots");
        Directory.CreateDirectory(dir);
        cam.GetComponent<GalleryBloom>().SetLook(1.1f,.41f,2.1f);
        void Shot(string key, Vector3 where, Vector3 at, float fov=48,int w=1920,int h=1080)
        {
            var last=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
            cam.transform.SetPositionAndRotation(where,Quaternion.LookRotation(at-where));
            cam.fieldOfView=fov;cam.aspect=(float)w/h;
            cam.targetTexture=rt;
            cam.Render();
            RenderTexture.active=rt;
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
            if (key=="door") File.WriteAllBytes(Path.Combine(dir,key+".jpg"),tex.EncodeToJPG(97));
            else File.WriteAllBytes(Path.Combine(dir,key+".png"),tex.EncodeToPNG());
            cam.targetTexture=null;
            RenderTexture.active=last;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(tex);
        }
        Shot("door",new Vector3(0,.94f,-9.98f),new Vector3(0,1.813f,0),60,960,780);
        Shot("entrance",new Vector3(0,.94f,-9.98f),new Vector3(0,1.87f,0),53);
        Shot("ring",new Vector3(0,2.66f,-10.65f),new Vector3(0,1.05f,-1.7f),47,2400,1350);
        Shot("seat",new Vector3(0,.94f,-4.48f),new Vector3(0,1.36f,1f),29);
        Shot("chair",new Vector3(-1.6f,1.21f,2.3f),new Vector3(0,1.4f,5.05f),30);
        Shot("across",new Vector3(1.18f,1.28f,-3.15f),new Vector3(-1,1.53f,3.65f),29);
        Shot("circle",new Vector3(0,2.48f,-9.1f),new Vector3(0,1.17f,-.9f),59);
        Shot("flank",new Vector3(2.85f,.94f,-8.11f),new Vector3(2.18f,1.1f,-4.5f),45);
        Shot("inside",new Vector3(0,1.55f,0),new Vector3(0,1.3f,5.15f),34);
        Shot("reverse",new Vector3(1.65f,1.25f,2.45f),new Vector3(0,1.41f,5.06f),30);
        Shot("portrait",new Vector3(-1.6f,1.21f,2.30f),new Vector3(.195f,1.586f,4.479f),20,1380,1380);
        Shot("window",new Vector3(-2.52f,1.25f,6.32f),new Vector3(0,1.51f,5.0f),33);
        // Reference exposure. Only the light changes, for this capture only.
        var check=GameObject.Find("校色 · 白光（默认关闭）").GetComponent<Light>();
        check.enabled=true;
        try { Shot("check",new Vector3(-1.6f,1.21f,2.3f),new Vector3(0,1.4f,5.05f),30); }
        finally { check.enabled=false; }
        Debug.Log("COUNCIL CAPTURED "+dir);
    }
}
