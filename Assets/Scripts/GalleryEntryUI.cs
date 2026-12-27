using UnityEngine;

[DisallowMultipleComponent]
public sealed class GalleryEntryUI : MonoBehaviour
{
    double openingEnd,arrivalEnd;
    bool promptVisible,doorPrompt,noticeVisible;
    GUIStyle type;
    GalleryReader reader;
    // Compatibility with the original gallery authoring tool. Its fixed marks remain on the stand.
    public void Configure(Texture2D place,Texture2D heading,Texture2D code,Texture2D message,Texture2D pictogram) {}
    public void ShowOpening(float seconds) => openingEnd=Time.unscaledTimeAsDouble+seconds;
    public void ShowArrival(float seconds){
        openingEnd=0;
        arrivalEnd=Time.unscaledTimeAsDouble+seconds;
    }
    public void SetPrompt(bool visible,bool doorway=false){
        doorPrompt=doorway;promptVisible=visible;
        if(visible)arrivalEnd=0;
    }
    public void SetNotice(bool visible) => noticeVisible=visible;
    void Line(string message,float y,int size){
        type.font=GalleryType.For(GalleryType.HasHan(message),size>30);
        type.fontSize=Mathf.RoundToInt(size*Mathf.Clamp(Mathf.Min(Screen.width/1350f,Screen.height/900f),.65f,2.8f));
        GUI.Label(new Rect(0,y-type.fontSize,Screen.width,2*type.fontSize),message,type);
    }
    float Bottom=>Screen.height-GalleryReader.FooterInset*GalleryReader.DesignScale;
    void Sign(string id,bool interactive=false){
        if(!reader)return;
        var texture=reader.GetSigns(id);
        if(!texture)return;
        float scale=GalleryReader.DesignScale;
        float offset=0;
        if(interactive){
            bool door=id=="Enter";
            type.fontSize=Mathf.RoundToInt(24*scale);type.font=GalleryType.Display;
            GUI.Label(new Rect(Screen.width*.5f-(door?62:148)*scale,Bottom-25*scale,54*scale,50*scale),"[E]",type);

            offset=26;
        }
        var r=new Rect(Screen.width*.5f+(offset-105)*scale,Bottom-25*scale,210*scale,50*scale);
        GUI.DrawTexture(r,texture);
    }
    void OnGUI(){
        if(GalleryReader.Campaign || GalleryReader.Modal || LibraryDoor.IsTransitioning || Event.current.type!=EventType.Repaint)return;
        if(!reader)reader=GetComponent<GalleryReader>();
        if(reader && reader.HasBookPrompt){arrivalEnd=0;return;}
        if(type==null)type=new GUIStyle{font=GalleryType.Roman,alignment=TextAnchor.MiddleCenter,normal={textColor=Color.white}};
        if(noticeVisible){
            Line(GalleryReader.English?"Notice":"离岗公示",Screen.height*.39f,40);
            Line(GalleryReader.English?"Y-07    Absent from assigned post":"Y-07    已离开指定岗位",Screen.height*.49f,26);
            float scale=GalleryReader.DesignScale;
            type.fontSize=Mathf.RoundToInt(24*scale);type.alignment=TextAnchor.MiddleLeft;
            type.font=GalleryType.Display;
            GUI.Label(new Rect(Screen.width*.5f+389*scale,Bottom-25*scale,185*scale,50*scale),
                "[Esc]",type);
            type.font=GalleryType.For(!GalleryReader.English,false);
            GUI.Label(new Rect(Screen.width*.5f+458*scale,Bottom-25*scale,128*scale,50*scale),
                GalleryReader.English?"Close":"关闭",type);
            type.alignment=TextAnchor.MiddleCenter;
        }else if(promptVisible){
            if(doorPrompt) LiftHints.Lobby();
            else Sign("Notice",true);
        }else if(Time.unscaledTimeAsDouble<openingEnd){
            Line("[Arrows]  Move         [Mouse]  Look",Bottom,23);
        }else if(Time.unscaledTimeAsDouble<arrivalEnd && !GalleryReader.Tour){
            Sign(gameObject.scene.name=="议事厅"?"CouncilName":"GalleryName");
        }
    }
}
