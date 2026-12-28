using System.Collections.Generic;
using UnityEngine;

// Resolve looks from the case, never from visit counts. Backtracking for a
// document or resuming a save must bring back the same room.
public sealed partial class GalleryReader
{
    int appliedLook=-1;
    static int liftCase=-1;
    readonly Dictionary<MeshFilter,Mesh> skyPaint=new Dictionary<MeshFilter,Mesh>();

    void SyncLight(){
        if(!campaign)return;
        int act=Mathf.Clamp(story.S.currentChapter-1,0,2);
        if(act!=liftCase){
            liftCase=act;
            SkyLift.Choose(act+1);
        }
        // Keep the defendant's lighting through the signed result. The next
        // arrival, after collecting the notice, is Gulliver's hearing.
        if(Room==Chamber&&story.Stage=="notice")act=1;
        int look=Room!=Hall?act:act<2?act:story.Stage=="notice"?2:3;
        if(look==appliedLook)return;
        appliedLook=look;
        if(Room==Hall)FindAnyObjectByType<LibraryWeather>()?.SetMode(look);
        else if(Room==Arcade)FindAnyObjectByType<GalleryAtmosphere>()?.SetMode(look);
        else if(Room==Chamber)LightChamber(look);
    }
    static Color Ink(string hex){
        ColorUtility.TryParseHtmlString("#"+hex,out Color c);
        return c;
    }
    // The original cobalt room uses cel-shaded stone, vertex-painted skies
    // and thirteen separately modelled clouds. Re-light them independently
    // of the delegates, white paper, type and silver controls.
    void LightChamber(int look){
        bool mint=look==1,blue=look==2;
        var hall=GameObject.Find("议事厅 · 朱红火烧云与钴蓝圆厅");
        if(!hall)return;
        var block=new MaterialPropertyBlock();
        Color tone=Ink(mint?"75AE94":"98B2D0");
        Color white=Ink(mint?"AEFFCB":"CAEEFF");
        foreach(var r in hall.GetComponentsInChildren<MeshRenderer>(true)){
            var slots=r.sharedMaterials;
            for(int i=0;i<slots.Length;i++){
                Material m=slots[i];
                if(!m)continue;
                string shader=m.shader.name,name=m.name;
                if(shader=="Rotunda/Council Sky"){
                    PaintSky(r.GetComponent<MeshFilter>(),name,look);
                    continue;
                }
                if(blue){r.SetPropertyBlock(null,i);continue;}
                block.Clear();
                if(shader=="Rotunda/Council Cloud"){
                    block.SetColor("_Dark",Ink(mint?"76AB9A":"A9BFD4"));
                    block.SetColor("_Color",Ink(mint?"A6D5B3":"E5DFDB"));
                    block.SetColor("_Bright",Ink(mint?"DEFFCA":"FFFAED"));
                }else if(shader=="Rotunda/Veined Table"){
                    bool centre=name.StartsWith("桌面 ·");
                    block.SetColor("_Color",Ink(mint?(centre?"8DC6AE":"577B72"):(centre?"D3C8B7":"8B9B9F")));
                }else if(shader=="Rotunda/Council Stone"){
                    Color c=m.color;
                    float value=c.g*.68f+c.b*.32f;
                    var stone=Color.LerpUnclamped(Ink(mint?"020D0D":"08111F"),tone,value*1.44f);
                    if(m.GetFloat("_Lamp")>.1f)stone=white;
                    if(name.StartsWith("棋盘 · 浅"))stone=Ink(mint?"8DC3A5":"DACFB8");
                    if(name.StartsWith("棋盘 · 深"))stone=Ink(mint?"153D33":"3A3638");
                    block.SetColor("_Color",stone);
                }else continue;
                r.SetPropertyBlock(block,i);
            }
        }
        RenderSettings.ambientLight=Ink(blue?"1B253F":mint?"24443F":"374350");
        var bank=GameObject.Find("议事厅 · 布光");
        if(!bank)return;
        foreach(var lamp in bank.GetComponentsInChildren<Light>()){
            if(!lamp.enabled)continue;
            bool key=lamp.type==LightType.Directional;
            bool centre=lamp.name=="悬环 · 桌心";
            if(blue){
                lamp.color=Ink(key?"FFA183":centre?"D2E4FF":lamp.name.StartsWith("西窗")?"BDD2FF":
                    lamp.name.StartsWith("东窗")?"FFB197":lamp.name.Contains("主位")?"A8D1FF":"ADC9FF");
            }else lamp.color=key?Ink(mint?"D2EBD2":"FFF4E0"):white;
            if(key)lamp.intensity=blue?.485f:mint?.41f:.62f;
            if(centre)lamp.intensity=blue?2.82f:mint?2.30f:2.15f;
        }
    }
    void PaintSky(MeshFilter filter,string name,int look){
        if(!skyPaint.TryGetValue(filter,out Mesh original)){
            if(look==2)return;
            original=filter.sharedMesh;
            skyPaint[filter]=original;
        }
        if(filter.sharedMesh!=original)Destroy(filter.sharedMesh);
        filter.sharedMesh=original;
        if(look==2)return;
        bool green=look==1;
        var mesh=Instantiate(original);
        filter.sharedMesh=mesh;
        var colors=mesh.colors;var v=mesh.vertices;
        Color high=Ink(green?"469786":"629AD4").linear;
        Color horizon=Ink(green?"DAF6C9":"DBEBF6").linear;
        Color low=Ink(green?"8ACAB6":"75AFD6").linear;
        Color cloud=Ink(green?"B0DAC3":"FFE4D5").linear;
        Color disc=Ink(green?"FF9846":"FFEDAC").linear;
        for(int k=0;k<colors.Length;k++){
            var c=colors[k];
            float height=filter.transform.TransformPoint(v[k]).y;
            Color ink=name.StartsWith("中轴")?disc:name.StartsWith("远云")?cloud:
                Color.Lerp(horizon,height<2?low:high,Mathf.SmoothStep(0,1,Mathf.Abs(height-2f)/25f));
            ink.a=c.a;colors[k]=ink;
        }
        mesh.colors=colors;
    }
}
