using UnityEngine;
using R=UnityEngine.Rect;
using A=UnityEngine.TextAnchor;

// Shared by the book reader, the investigation notebook and the hearing.
// Every line and glyph uses the same centred design space as the hit areas.
public sealed partial class GalleryReader {
    Texture2D shade;
    void PageShade(){
        if(Event.current.type!=EventType.Repaint)return;
        if(!shade){
            const int height=96;
            shade=new Texture2D(1,height,TextureFormat.RGBA32,false){
                name="阅览时的边缘遮光",wrapMode=TextureWrapMode.Clamp,
                filterMode=FilterMode.Bilinear,hideFlags=HideFlags.HideAndDontSave};
            for(int i=0;i<height;i++){
                float t=Mathf.Abs(2f*i/(height-1)-1f);
                shade.SetPixel(0,i,new Color(.018f,.032f,.052f,.14f+.35f*t*t*t));
            }
            shade.Apply(false,true);
        }
        float w=Screen.width/DesignScale,h=Screen.height/DesignScale;
        GUI.DrawTexture(new R(-w/2,-h/2,w,h),shade);
    }
    static void Ink(R area,float opacity){
        if(Event.current.type!=EventType.Repaint||area.width<=0||area.height<=0)return;
        var old=GUI.color;
        GUI.color=new Color(1,1,1,old.a*opacity);
        GUI.DrawTexture(area,Texture2D.whiteTexture);GUI.color=old;
    }
    static void Rule(float x,float y,float width,float opacity=.34f){
        Ink(new R(x,y,width,Mathf.Max(1/DesignScale,1)),opacity);
    }
    static void Bead(float x,float y,float side,float opacity){
        if(Event.current.type!=EventType.Repaint)return;
        var m=GUI.matrix;
        GUI.matrix=m*Matrix4x4.TRS(new Vector2(x,y),Quaternion.Euler(0,0,45),Vector3.one);
        Ink(new R(-side*.5f,-side*.5f,side,side),opacity);
        GUI.matrix=m;
    }
    static void ChapterRule(float x,float y,float width){
        float mid=x+width*.5f;
        Rule(x,y,width*.5f-27);Rule(mid+27,y,width*.5f-27);
        Bead(mid-14,y,3.6f,.57f);Bead(mid,y,7.5f,.94f);Bead(mid+14,y,3.6f,.57f);
    }
    void Caption(string value,float x,float y,float width,int size=20,A align=A.MiddleLeft,float opacity=.8f){
        var old=GUI.color;
        GUI.color=new Color(1,1,1,old.a*opacity);
        Write(value,x,y,width,size,false,align);GUI.color=old;
    }
    // A keyboard caption, its rollover stroke and its click target share a centre.
    bool FootAction(int id,float center,float width,string key,string label,bool enabled=true){
        var r=new R(center-width/2,FooterY-31,width,62);
        var caption="["+key+"]";
        float cap=Width(Face(22,true,A.MiddleCenter,false),new GUIContent(caption));
        float text=Width(Face(22,false,A.MiddleCenter,true),new GUIContent(label));
        float full=Mathf.Min(width-6,cap+13+text),left=center-full/2;
        var old=GUI.color;
        if(!enabled)GUI.color=new Color(1,1,1,.44f);
        Write(caption,left,FooterY,cap+2,22,true);
        Write(label,left+cap+13,FooterY,full-cap-11,22,enabled&&r.Contains(mouse));
        GUI.color=old;
        Underline(id,r,left,full,FooterY+21,false,enabled);
        return enabled&&Click(r);
    }
}
