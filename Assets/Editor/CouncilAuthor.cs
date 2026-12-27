using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static partial class CouncilAuthor
{
    const string Hall = "议事厅";
    const string Gallery = "照片拱廊";
    const string HallPath = "Assets/Scenes/" + Hall + ".unity";
    const string GalleryPath = "Assets/Scenes/" + Gallery + ".unity";
    const string Base = "Assets/Council";
    const string Meshes = Base + "/Meshes";
    const string Materials = Base + "/Materials";
    const string PortalName = "议事厅 · 通顶双扇门";
    const float HallEntry = -9.98f;
    const float GalleryEntryZ = 37.45f;
    internal static readonly string[] ScenePaths = { "Assets/Scenes/穹顶书库.unity", GalleryPath, HallPath, "Assets/Scenes/观景电梯.unity" };

    [MenuItem("慧骃国/重建议事厅与双向入口")]
    public static void Connect()
    {
        if (!AssetDatabase.IsValidFolder(Meshes)) AssetDatabase.CreateFolder(Base, "Meshes");
        if (!AssetDatabase.IsValidFolder(Materials)) AssetDatabase.CreateFolder(Base, "Materials");
        var mark = GalleryOpeningAuthor.ReadMark("CouncilName");
        var galleryMark = GalleryOpeningAuthor.ReadMark("GalleryName");
        Scene gallery = EditorSceneManager.OpenScene(GalleryPath);
        var previous = GameObject.Find(PortalName);
        if (previous) Object.DestroyImmediate(previous);
        ClearDoorWall();
        Portal(true, mark);
        Save(gallery,GalleryPath);
        Scene hall = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Hex("647FB2");
        RenderSettings.fog = false;
        RenderSettings.skybox = null;
        BuildHall();
        Portal(false,galleryMark);
        MakeWalker(mark);
        SeatCouncil();
        Save(hall,HallPath);
        EditorBuildSettings.scenes = ScenePaths.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ScenePaths[0]);
    }

    static void Save(Scene scene,string path)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene,path)) throw new IOException(path);
    }

    static Transform Group(string label, Transform parent = null)
    {
        var t=new GameObject(label).transform;
        t.SetParent(parent,false);
        return t;
    }

    static Color Hex(string hex)
    {
        if (!ColorUtility.TryParseHtmlString("#"+hex,out var color))
            throw new FormatException(hex);
        return color;
    }

    static Material Surface(string name, string shader, string hex, float metal = 0, float glow = 0)
    {
        string path=Materials+"/"+name+".mat";
        Shader program=Shader.Find(shader);
        if (!program || ShaderUtil.ShaderHasError(program)) throw new InvalidDataException(shader);
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m=new Material(program){name=name};
            AssetDatabase.CreateAsset(m,path);
        }
        m.shader=program;
        if (m.HasProperty("_Color")) m.color=Hex(hex);
        if (m.HasProperty("_Metal")) m.SetFloat("_Metal",metal);
        if (m.HasProperty("_Lamp")) m.SetFloat("_Lamp",glow);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Mesh SaveMesh(Mesh source, string name)
    {
        string path=Meshes+"/"+name+".asset";
        Mesh old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!old)
        {
            AssetDatabase.CreateAsset(source,path);
            return source;
        }
        EditorUtility.CopySerialized(source,old);
        EditorUtility.SetDirty(old);
        Object.DestroyImmediate(source);
        return old;
    }

    static void Render(Transform item, Mesh mesh, params Material[] surfaces)
    {
        item.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=item.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterials=surfaces;
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.receiveShadows=false;
        r.lightProbeUsage=LightProbeUsage.Off;
        r.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }

    // These inks correspond to the 05 sunset scene saved as the active view of
    // 圆形会议室_小顶灯与柱灯柔光.blend. Keys are source material names so
    // reordering the meshes in Blender does not repaint the rest of the room.
    static readonly System.Collections.Generic.Dictionary<string,string> Cobalt = new()
    {
        ["梁间 · 深墨绿暗面"]="060C21",
        ["圆拱 · 灰玉绿石"]="102148",
        ["细柱 · 磨光深灰绿石"]="0D1739",
        ["圆拱 · 淡玉绿受光面"]="29478A",
        ["扇形梁脚 · 氧化浅青铜"]="263D78",
        ["棋盘 · 极细石缝"]="121937",
        ["棋盘 · 浅象牙抛光石"]="496BA8",
        ["棋盘 · 深绿抛光石"]="142344",
        ["地面 · 淡金中轴线"]="61799D",
        ["圆桌 · 深色木围板"]="090D27",
        ["厚石桌缘 · 暗面"]="1C3568",
        ["桌面 · 细哑象牙石"]="5075B8",
        ["环灯 · 低反黑绿金属"]="111D45",
        ["环灯 · 浅翡翠乳白扩散面"]="CCDAFF",
        ["圆桌精修 · 缎面旧银"]="384B72",
        ["圆桌精修 · 凹缝色"]="03081B",
        ["圆桌精修 · 香槟铜"]="455A86",
        ["圆桌精修 · 暗胡桃木"]="080E2B",
        ["圆桌精修 · 胡桃木内嵌板"]="0A1031",
        ["桌面放射纹 · 暖青灰银"]="355790",
        ["环形地面 · 灰银细镶条"]="3E5781",
        ["环形地面 · 小香槟铜刻度"]="586D90",
        ["窗台 · 半哑暖灰绿石"]="111B3A",
        ["窗台 · 烟灰石槽"]="0A1230",
        ["窗带 · 亚光旧镍银"]="344470",
        ["灯座 · 浅氧化镍银"]="394A7C",
        ["壁灯 · 暖乳白玻璃"]="B1CDFF",
        ["缎面镍银 · 放射嵌条"]="2D477B",
        ["墨绿发黑钢 · 嵌条底衬"]="09112A",
        ["旧银亮面 · 悬挂件倒角"]="39549A",
        ["窗下墙裙 · 暖炭灰石"]="0F193B",
        ["窗台压檐 · 温灰色磨光石"]="25335A",
        ["窗下镶条 · 缎面旧镍银"]="3A5075",
        ["窗下小铜件 · 淡香槟金"]="475F89",
        ["墙裙板槽 · 烟灰金属"]="08112B",
        ["木板收角 · 哑光浅胡桃"]="112248",
        ["窗下墙裙 · 烟褐胡桃木"]="0A1730",
        ["柱顶斜面 · 石墨灰绿清水混凝土"]="0B122D",
        ["柱顶斜面 · 分段阴缝"]="070D26",
        ["柱顶斜面 · 暗旧银接边"]="16254A",
        ["梁脚 · 深色硫化青铜"]="0D1938",
        ["梁脚 · 墨绿氧化接缝"]="070F26",
        ["梁脚 · 暗镍银倒角"]="1A2B50",
        ["梁脚 · 青铜凹面销"]="33496D",
        ["窗台 · 烟灰色玻璃托缘"]="1B2744",
        ["窗台 · 冷镍银过渡面"]="354D70",
        ["环窗拱肩 · 石墨旧银 · fairness"]="1B2845",
        ["环窗花格 · 折边旧金属 · fairness"]="455679",
        ["环窗花格 · 细压线 · fairness"]="7786A5",
        ["斜顶灯 · 雾面乳白玻璃"]="C5D9FF"
    };

    static Material HallFinish(RotundaGltf.Surface source)
    {
        string label=source.name;
        if (label.StartsWith("远空") || label.StartsWith("远云"))
        {
            var sky=Surface(label,"Rotunda/Council Sky","FFFFFF");
            sky.renderQueue=label.StartsWith("远空") ? 2940 : 2960;
            return sky;
        }
        if (label.StartsWith("暮云 "))
        {
            // Match the Blender cloud material's three cel levels. Its central
            // pigment is preserved by the GLB even when node graphs are absent.
            Color32 tone=new Color(source.pbrMetallicRoughness.baseColorFactor[0],
                source.pbrMetallicRoughness.baseColorFactor[1],source.pbrMetallicRoughness.baseColorFactor[2]).gamma;
            bool far=tone.g>60, near=tone.r<180;
            var cloud=Surface(label,"Rotunda/Council Cloud",far?"C84860":near?"A52449":"C92D40");
            cloud.SetColor("_Dark",Hex(far?"883658":near?"552348":"712249"));
            cloud.SetColor("_Bright",Hex(far?"FA7867":near?"F45142":"FF6049"));
            return cloud;
        }
        if (!Cobalt.TryGetValue(label,out string hex)) throw new InvalidDataException("Missing palette entry for "+label);
        bool metal=label.Contains("银") || label.Contains("铜") || label.Contains("金") || label.Contains("灯座");
        float power=label.StartsWith("环灯 · 浅") ? 2.15f : label.StartsWith("壁灯 ·") ? 2.85f :
                    label.StartsWith("斜顶灯 ·") ? .69f : 0;
        var m=Surface(label,"Rotunda/Council Stone",hex,metal ? .3f : 0,power);
        m.SetFloat("_Hall",1f);
        m.SetFloat("_Tile",label.StartsWith("棋盘 ·") ? 1 : 0);
        return m;
    }

    static void BuildHall()
    {
        var glb=new RotundaGltf(Base+"/Source/Council.glb");
        Material[] surfaces=glb.Materials.Select(HallFinish).ToArray();
        Transform room=Group("议事厅 · 朱红火烧云与钴蓝圆厅");
        Transform dome=Group("窗外 · 暮蓝天幕、暮日与三层实体云",room);
        Transform interior=Group("环窗、梁架与棋盘石",room);
        Transform desk=Group("圆桌 · 平地",room);
        Transform lamps=Group("低位悬环、双排顶灯与柱灯",room);
        Material disc=Surface("中轴暮日","Rotunda/Council Sky","FFFFFF");
        disc.renderQueue=2950;
        int triangles=0, cloudCount=0;
        bool levelTable=false;
        foreach (var item in glb.ActiveNodes)
        {
            var (mesh, slots)=glb.ReadMesh(item.mesh);
            bool sky=surfaces[slots[0]].shader.name=="Rotunda/Council Sky";
            bool cloud=item.name.StartsWith("暮云 ");
            bool light=item.name.StartsWith("柱灯") || item.name.StartsWith("斜顶") ||
                       item.name.StartsWith("悬环") || item.name.StartsWith("悬索");
            Transform parent=sky || cloud ? dome : light ? lamps :
                item.name.StartsWith("圆桌") ? desk : interior;
            Transform t=Group(item.name,parent);
            RotundaGltf.ApplyTransform(item,t);
            if (sky && mesh.colors.Length!=mesh.vertexCount) throw new InvalidDataException("Missing sky paint.");
            if (item.name.StartsWith("圆桌 · 平整"))
                levelTable=Mathf.Abs(mesh.bounds.max.y-.901f)<.001f;
            if (cloud)
            {
                cloudCount++;
                Vector3 sun=new Vector3(-mesh.bounds.center.x*.41f,43,-16).normalized;
                surfaces[slots[0]].SetVector("_Sun",new Vector4(sun.x,sun.y,sun.z,0));
            }
            triangles+=mesh.triangles.Length/3;
            bool sunDisc=item.name.StartsWith("中轴暮日") && item.name.EndsWith("圆轮");
            var finishes=sunDisc ? new[]{disc} : slots.Select(slot=>surfaces[slot]).ToArray();
            Render(t,SaveMesh(mesh,$"Council-{item.mesh:00}"),finishes);
        }
        if (!levelTable || cloudCount!=13) throw new InvalidDataException("Expected the ground-level sunset hall.");
        // The player's 0.94 m view needs a clear line of sight above the tabletop.
        dome.localPosition=Vector3.up*6.8f;
        Debug.Log($"COUNCIL {triangles} triangles, {cloudCount} sunset clouds, level floor, 0.901 m tabletop");
    }

    static void MakeWalker(Texture2D mark)
    {
        const int count=601;
        const float scale=.04f;
        string path=Base+"/Source/CouncilWalk";
        File.WriteAllText(path+".json", "{\"width\":601,\"origin\":-12,\"step\":0.04,\"invalid\":-32768,\"spawn\":[0,-9.98],\"waypoints\":{\"pod\":[],\"table\":[]}}");
        using (var writer=new BinaryWriter(File.Create(path+".bytes")))
        {
            for(int k=0;k<count*count;k++)
            {
                Vector2 pos=new Vector2(k%count-300,k/count-300)*scale;
                float r=pos.magnitude;
                int height=r<4.40f || r>10.73f ? short.MinValue : 0;
                writer.Write((short)height);
            }
            for(int k=0;k<count*count;k++) writer.Write(short.MinValue);
        }
        AssetDatabase.ImportAsset(path+".json",ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.ImportAsset(path+".bytes",ImportAssetOptions.ForceSynchronousImport);
        var player=Group("第一人称漫游").gameObject;
        player.tag="MainCamera";
        player.transform.SetPositionAndRotation(new Vector3(0,.94f,HallEntry),Quaternion.Euler(-5f,0,0));
        Camera cam=player.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=Hex("354872");
        cam.nearClipPlane=.035f;
        cam.farClipPlane=170;
        cam.fieldOfView=60;
        cam.allowHDR=true;
        cam.allowMSAA=true;
        cam.renderingPath=RenderingPath.Forward;
        player.AddComponent<AudioListener>();
        player.AddComponent<GalleryBloom>().Configure(Shader.Find("Hidden/Rotunda/Gallery Bloom"));
        player.AddComponent<CouncilLight>();
        player.AddComponent<LibraryWalker>().Configure(AssetDatabase.LoadAssetAtPath<TextAsset>(path+".json"),
            AssetDatabase.LoadAssetAtPath<TextAsset>(path+".bytes"),null,true);
        player.AddComponent<GalleryEntry>().Configure(false,null,Array.Empty<BoxCollider>(),true);
        player.GetComponent<GalleryEntryUI>().Configure(mark,null,null,null,null);
    }
}
