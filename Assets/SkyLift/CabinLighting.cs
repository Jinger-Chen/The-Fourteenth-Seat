using UnityEngine;
using System.Collections.Generic;

public sealed partial class SkyLift
{
    // Marquetry shades the cabin directly. The point lights alone cannot
    // illuminate its painted surfaces. Drive the actual glass above the HDR
    // bloom threshold and add the soft pool behind each bank of tubes.
    readonly List<Material> luminous=new List<Material>();
    void LightCabin(){
        var bloom=view.GetComponent<GalleryBloom>();
        if(bloom)bloom.SetLook(1.06f,.245f,1.85f);
        var template=lit;
        Material Glass(string name,float brightness){
            var m=new Material(template){name=name};
            m.SetFloat("_Lamp",brightness);m.SetFloat("_Metal",.025f);
            luminous.Add(m);return m;
        }
        var shade=Glass("乳白灯管",4.8f);
        var opal=Glass("蛋白石光带",3.6f);
        var bowl=Glass("吊灯内壁",2.5f);
        var disk=Glass("吊灯散光片",5.6f);
        lit=Glass("选中指示灯",3.65f);
        foreach(var renderer in GetComponentsInChildren<MeshRenderer>(true)){
            var mm=renderer.sharedMaterials;bool change=false;
            for(int i=0;i<mm.Length;i++){
                var m=mm[i];
                if(!m)continue;
                if(m.name=="磨砂灯罩")mm[i]=shade;
                else if(m.name=="蛋白石")mm[i]=opal;
                else if(m.name.StartsWith("PH · ")&&m.HasProperty("_Part")){
                    var part=m.GetFloat("_Part");
                    if(part==3)mm[i]=disk;
                    else if(part==2)mm[i]=bowl;
                }
                if(m!=mm[i])change=true;
            }
            if(change)renderer.sharedMaterials=mm;
        }
        var washShader=Shader.Find("Rotunda/Horse Contact");
        if(!washShader)return;
        var wash=new Material(washShader){name="壁灯反光",color=new Color(1f,.78f,.45f,.235f)};
        luminous.Add(wash);
        foreach(var t in GetComponentsInChildren<Transform>(true)){
            if(t.name!="束管乳白壁灯")continue;
            var glow=GameObject.CreatePrimitive(PrimitiveType.Quad);
            glow.name="壁灯 · 暖色反射";glow.layer=t.gameObject.layer;
            var hit=glow.GetComponent<Collider>();hit.enabled=false;Destroy(hit);
            glow.transform.SetParent(t,false);
            glow.transform.localPosition=new Vector3(0,.1f,.055f);
            glow.transform.localScale=new Vector3(1.48f,2.45f,1);
            glow.GetComponent<MeshRenderer>().sharedMaterial=wash;
        }
    }
    void ReleaseCabinLight(){
        foreach(var m in luminous)if(m)Destroy(m);
        luminous.Clear();
    }
}
