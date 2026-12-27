using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

public static partial class CouncilAuthor
{
    const string LightingGroup="议事厅 · 布光";

    [MenuItem("慧骃国/恢复议事厅灯光")]
    public static void RelightCouncil()
    {
        var scene=EditorSceneManager.OpenScene(HallPath);
        PlaceCouncilLights();
        AssetDatabase.SaveAssets();
        Save(scene,HallPath);
    }

    static void PlaceCouncilLights()
    {
        var previous=GameObject.Find(LightingGroup);
        if(previous) Object.DestroyImmediate(previous);
        var root=Group(LightingGroup);
        var all=GameObject.Find(SeatGroup);
        var horses=all.GetComponentsInChildren<MeshRenderer>(true);
        int count=0;
        foreach(var r in horses)
        {
            if(!r.name.StartsWith("Horse Part ")) continue;
            r.shadowCastingMode=ShadowCastingMode.On;
            r.receiveShadows=true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            ++count;
        }
        if(count!=53*13) throw new InvalidDataException("Horse meshes "+count);
        foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if(!r.sharedMaterial || !r.sharedMaterial.name.StartsWith("棋盘 ·")) continue;
            r.receiveShadows=true;
            r.shadowCastingMode=ShadowCastingMode.On;
            EditorUtility.SetDirty(r);
        }
        var shader=Shader.Find("Rotunda/Council Regalia");
        if(!shader||ShaderUtil.ShaderHasError(shader)) throw new InvalidDataException("Missing palette shader");
        Surface("桌面 · 细哑象牙石","Rotunda/Veined Table","5075B8");
        Surface("桌面放射纹 · 暖青灰银","Rotunda/Veined Table","355790");

        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=Hex("1B253F");
        RenderSettings.reflectionIntensity=.1f;
        Light Beam(string name,Vector3 source,Vector3 target,string rgb,float power,float reach,float cone)
        {
            var t=Group(name,root);
            t.SetPositionAndRotation(source,Quaternion.LookRotation(target-source));
            var l=t.gameObject.AddComponent<Light>();
            l.type=cone==0?LightType.Directional:LightType.Spot;
            l.lightmapBakeType=LightmapBakeType.Realtime;
            l.renderMode=LightRenderMode.ForcePixel;
            l.range=reach;
            if(cone>0) l.spotAngle=cone;
            l.color=Hex(rgb);
            l.intensity=power;
            return l;
        }
        var sun=Beam("暮日 · 斜照",new Vector3(-4.35f,3.22f,10),Vector3.zero,"FFA183",.485f,15,0);
        sun.shadows=LightShadows.Soft;
        sun.shadowBias=.022f; sun.shadowNormalBias=.14f;
        sun.shadowStrength=.94f;
        RenderSettings.sun=sun;
        Beam("悬环 · 桌心",new Vector3(0,6.8f,0),Vector3.zero,"D2E4FF",2.82f,12,76);
        for(int j=0;j<8;j++)
        {
            Vector3 ray=Quaternion.AngleAxis(j*45,Vector3.up)*Vector3.forward;
            Beam($"悬环 · 下照 {j+1:00}",ray*3.13f+Vector3.up*2.77f,ray*4.74f+Vector3.up*.85f,
                "ADC9FF",.76f,4.15f,99);
        }
        Beam("西窗 · 天光",new Vector3(-9.7f,3.1f,2.4f),new Vector3(-3.9f,1.25f,3.6f),"BDD2FF",.94f,10,90);
        Beam("东窗 · 余晖",new Vector3(9.8f,2.6f,-.4f),new Vector3(3.7f,1.12f,1.9f),"FFB197",.72f,10,93);
        Beam("悬环 · 主位侧光",new Vector3(-1.32f,2.73f,2.83f),new Vector3(-.06f,1.68f,4.32f),"A8D1FF",.52f,4.28f,42);
        // A disabled inspection lamp for comparing the original swatches in the editor.
        var study=Beam("校色 · 白光（默认关闭）",new Vector3(-1.8f,3.2f,2.68f),new Vector3(0,1.4f,5),"FFFFFF",1.41f,9,74);
        study.enabled=false;
        Debug.Log($"CHAMBER VERIFIED {root.childCount-1} active lights, 1 inspection light and {count} shadow receivers");
    }
}
