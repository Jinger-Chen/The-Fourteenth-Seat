using UnityEngine;

// A single transparent still of the original renderers, including static batches.
// The walking camera and its full-frame reading blur never move.
internal sealed class ExhibitPortrait {
    const int Layer=31;
    readonly Camera lens;
    readonly RenderTexture view,print;
    readonly Material ink;
    public Texture Picture=>print?print:view;
    public ExhibitPortrait(){
        var stage=new GameObject("Exhibit study lens"){hideFlags=HideFlags.HideAndDontSave};
        lens=stage.AddComponent<Camera>();lens.enabled=false;lens.cullingMask=1<<Layer;
        lens.backgroundColor=Color.clear;lens.clearFlags=CameraClearFlags.SolidColor;
        lens.nearClipPlane=.01f;lens.farClipPlane=5;lens.orthographic=true;
        lens.allowHDR=false;lens.useOcclusionCulling=false;
        view=new RenderTexture(1344,1152,24,RenderTextureFormat.ARGB32){antiAliasing=2,wrapMode=TextureWrapMode.Clamp};
        lens.targetTexture=view;
        if(QualitySettings.activeColorSpace==ColorSpace.Linear){
            print=new RenderTexture(view.width,view.height,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
            ink=new Material(Resources.Load<Shader>("Ink"));
        }
    }
    public void Show(MeshRenderer[] parts,Quaternion pose){
        var inverse=Quaternion.Inverse(pose);
        var frame=new Bounds(inverse*parts[0].bounds.center,Vector3.zero);
        foreach(var part in parts){
            var box=part.bounds;
            for(int n=0;n<8;n++){
                var corner=new Vector3((n&1)==0?-1:1,(n&2)==0?-1:1,(n&4)==0?-1:1);
                frame.Encapsulate(inverse*(box.center+Vector3.Scale(box.extents,corner)));
            }
        }
        lens.transform.SetPositionAndRotation(pose*(frame.center-Vector3.forward*2.5f),pose);
        lens.orthographicSize=Mathf.Max(frame.extents.y,frame.extents.x*view.height/view.width)*1.08f;
        var old=RenderTexture.active;
        var layers=new int[parts.Length];
        int count=0;
        try{
            foreach(var part in parts){
                layers[count++]=part.gameObject.layer;
                part.gameObject.layer=Layer;
            }
            lens.Render();
            if(print)Graphics.Blit(view,print,ink);
        }finally{
            while(count>0){count--;parts[count].gameObject.layer=layers[count];}
            RenderTexture.active=old;
        }
    }
    public void Dispose(){
        lens.targetTexture=null;Object.Destroy(lens.gameObject);
        if(ink)Object.Destroy(ink);
        view.Release();Object.Destroy(view);
        if(print){print.Release();Object.Destroy(print);}
    }
}
