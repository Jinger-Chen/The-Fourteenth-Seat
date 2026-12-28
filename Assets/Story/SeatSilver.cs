using System.Collections.Generic;
using UnityEngine;

public sealed partial class GalleryReader
{
    // Broad strip lights mirrored across the flat silver bevels. Project the
    // reflection into the existing furnishings shader's texture channel so that
    // the original standalone player and a fresh Unity build use identical light.
    sealed class SilverSurface {
        public Transform part;
        public Mesh mesh;
        public Vector3[] points,normals;
        public Vector2[] uv;
        public Vector3 lastEye=new Vector3(0,-50,0);
    }
    readonly List<SilverSurface> silver=new List<SilverSurface>();
    void SetSilver(){
        const int n=256;
        var map=new Texture2D(n,n,TextureFormat.RGBA32,false,true){
            name="银面 · 环形天窗",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        owned.Add(map);
        var pixels=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float u=x*2f/(n-1)-1,v=y*2f/(n-1)-1;
            float Window(float centre,float half,float blur)=>
                Mathf.SmoothStep(1,0,Mathf.InverseLerp(half,half+blur,Mathf.Abs(u-centre)));
            float c=.39f+.116f*(v+1)+.49f*Window(.045f,.024f,.17f)+.35f*Window(-.72f,.06f,.18f)
                +.56f*Window(.84f,.055f,.10f)-.07f*Window(-.34f,.13f,.14f);
            pixels[y*n+x]=new Color(c,c,c,1);
        }
        map.SetPixels32(pixels);map.Apply(false,true);
        // A narrow strip of light bounces off each shelf onto the base of the flutes.
        var bounce=new Texture2D(1,n,TextureFormat.RGBA32,false,true){
            name="银面 · 层间反光",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        owned.Add(bounce);
        for(int j=0;j<n;j++){
            float h=j/(n-1f);
            float c=.96f-.56f*Mathf.SmoothStep(0,1,h)-.18f*Mathf.Exp(-24*h);
            bounce.SetPixel(0,j,new Color(c,c,c,1));
        }
        bounce.Apply(false,true);
        foreach(var filter in pressRoot.GetComponentsInChildren<MeshFilter>()){
            var t=filter.transform;
            if(t.name!="Case"&&t!=sealKey&&System.Array.IndexOf(drums,t)<0)continue;
            var renderer=t.GetComponent<MeshRenderer>();
            if(t==sealKey){
                var finishes=renderer.sharedMaterials;
                for(int j=0;j<finishes.Length;j++)if(finishes[j].name=="Argent"){
                    finishes[j]=new Material(finishes[j]){name="Argent"};
                    owned.Add(finishes[j]);
                }
                renderer.sharedMaterials=finishes;
            }
            foreach(var m in renderer.sharedMaterials){
                float tone;
                switch(m.name){
                    case "Argent":tone=t==sealKey ? .711f : .617f;break;
                    case "Edge":tone=.831f;break;
                    case "Skirt":tone=.946f;break;
                    case "Reveal":tone=.54f;break;
                    case "Recess":tone=.265f;break;
                    case "Flute":tone=.407f;m.mainTexture=bounce;break;
                    case "Reed":tone=.824f;m.mainTexture=bounce;break;
                    case "Ivory gold":m.SetVector("_Tint",new Vector4(.86f,.82f,.80f,1));continue;
                    case "Hoof hollow":tone=.351f;break;
                    case "Opal":m.SetVector("_Tint",new Vector4(.6f,.85f,.76f,1));continue;
                    default:continue;
                }
                m.SetFloat("_Metal",.47f);
                m.SetVector("_Tint",new Vector4(tone,1.121f*tone,1.586f*tone,1));
                if(t.name=="Case"||t==sealKey)m.mainTexture=map;
            }
            if(t.name=="Case"||t==sealKey){
                var mesh=filter.sharedMesh;
                mesh.MarkDynamic();
                silver.Add(new SilverSurface{part=t,mesh=mesh,points=mesh.vertices,normals=mesh.normals,uv=new Vector2[mesh.vertexCount]});
            }else{
                var mesh=filter.sharedMesh;
                var points=mesh.vertices;
                var uv=new Vector2[points.Length];
                for(int j=0;j<points.Length;j++)
                    uv[j]=new Vector2(.5f,Mathf.InverseLerp(-.0212f,.0212f,points[j].y));
                mesh.uv=uv;
            }
        }
        ReflectSilver();
    }
    void ReflectSilver(){
        foreach(var s in silver){
            var view=s.part.InverseTransformPoint(eye.transform.position);
            if((view-s.lastEye).sqrMagnitude<.000001f)continue;
            s.lastEye=view;
            for(int i=0;i<s.points.Length;i++){
                var r=Vector3.Reflect((s.points[i]-view).normalized,s.normals[i]);
                s.uv[i]=new Vector2(.5f+.5f*r.x,.5f+.5f*r.y);
            }
            s.mesh.uv=s.uv;
        }
    }
}
