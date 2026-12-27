using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static partial class RotundaAuthor
{
    private const string Generated = "Assets/LibraryArt";
    private const string ScenePath = "Assets/Scenes/穹顶书库.unity";
    private const string GalleryPath = "Assets/Scenes/照片拱廊.unity";
    private static readonly Vector3 Sun = new Vector3(.40f, .85f, -.24f).normalized;

    public static void CreateAndBuild()
    {
        GenerateScene();
        BuildMac();
    }

    [MenuItem("穹顶书库/构建 Mac 漫游")]
    public static void BuildMac()
    {
        if (!File.Exists(ScenePath))
            throw new FileNotFoundException("请先生成书库场景。", ScenePath);
        string[] args = Environment.GetCommandLineArgs();
        int location = Array.IndexOf(args, "-rotundaOutput");
        string path = location >= 0 && location + 1 < args.Length ? args[location+1] :
            "../穹顶书库_圆拱廊灯带石雕版_Mac/RotundaLibrary.app";
        BuildMacTo(path);
    }

    internal static void BuildMacTo(string path)
    {
        path = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        EditorUserBuildSettings.SetPlatformSettings("Standalone", "Architecture", "arm64");
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = Array.IndexOf(Environment.GetCommandLineArgs(), "-council-first") >= 0
                ? new [] {CouncilAuthor.ScenePaths[2],CouncilAuthor.ScenePaths[0],CouncilAuthor.ScenePaths[1],CouncilAuthor.ScenePaths[3]}
                : CouncilAuthor.ScenePaths,
            locationPathName = path,
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Rotunda Mac build failed: {report.summary.result}");
        Debug.Log($"ROTUNDA BUILD {path} ({report.summary.totalSize} bytes)");
    }

    [MenuItem("穹顶书库/从源模型重建场景")]
    public static void GenerateScene()
    {
        var toon = Shader.Find("Rotunda/Toon Lit");
        var skyShader = Shader.Find("Rotunda/Painted Sky");
        CheckShader(toon, "Rotunda/Toon Lit");
        CheckShader(skyShader, "Rotunda/Painted Sky");

        var source = new RotundaGltf("Assets/Source/Library.glb");
        var readScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        ConfigureProject();
        EnsureFolder("Assets", "Scenes");
        if (AssetDatabase.IsValidFolder(Generated))
            AssetDatabase.DeleteAsset(Generated);
        EnsureFolder("Assets", "LibraryArt");
        EnsureFolder(Generated, "Meshes");
        EnsureFolder(Generated, "Materials");

        ImportMeshes(source, toon, Generated, false);
        AddLightRig(skyShader);
        AddWalker();
        AddDoor(false, toon, Generated);
        EditorSceneManager.MarkSceneDirty(readScene);
        if (!EditorSceneManager.SaveScene(readScene, ScenePath))
            throw new IOException("Could not save the native Unity scene.");
        CreatePhotoGallery(toon,source);
        EditorSceneManager.OpenScene(ScenePath);
        GalleryOpeningAuthor.InstallOpening();
        CouncilAuthor.Connect();
        AssetDatabase.SaveAssets();

        var all = source.ActiveNodes.ToArray();
        int pods = all.Count(n => n.name.StartsWith("旧银珠帘办公舱 · 展开", StringComparison.Ordinal));
        int desks = all.Count(n => n.name.StartsWith("马蹄桌 · ", StringComparison.Ordinal));
        int computers = all.Count(n => n.name.StartsWith("办公舱 · 白金箔球形电脑", StringComparison.Ordinal));
        int vacuums = all.Count(n => n.name.StartsWith("复古筒式吸尘器 · 马蹄桌", StringComparison.Ordinal));
        if (pods != 3 || desks != 3 || computers != 3 || vacuums != 2)
            throw new InvalidDataException($"Unexpected furniture in revision: {pods}, {desks}, {computers}, {vacuums}.");
        Debug.Log($"ROTUNDA IMPORT {all.Length} objects, {source.Materials.Length} materials, {pods} pods, {desks} desks, {computers} computers, {vacuums} on-table vacuums");
    }

    private static void CheckShader(Shader shader, string name)
    {
        if (shader == null)
            throw new InvalidOperationException($"Missing shader: {name}");
        if (ShaderUtil.ShaderHasError(shader))
        {
            var messages = ShaderUtil.GetShaderMessages(shader)
                .Select(msg => $"{msg.platform} {msg.file}:{msg.line} {msg.message}");
            throw new InvalidOperationException($"{name} failed to compile.\n{string.Join("\n", messages)}");
        }
    }

    private static Transform ImportMeshes(RotundaGltf source, Shader shader, string path, bool gallery,
                                     Func<RotundaGltf.Node, bool> keepNode = null)
    {
        Transform root = Group(gallery ? "照片拱廊 · 原模型" : "穹顶书库 · 导入的场景模型");
        var shell = Group(gallery ? "拱廊与书架" : "建筑与书架", root);
        Transform furnishings = gallery ? null : Group("家具与道具", root);
        Transform lightingGeometry = gallery ? null : Group("灯具与饰件", root);
        Material[] materials = new Material[source.Materials.Length];
        var meshes = new (Mesh mesh, Material[] surfaces)[source.MeshCount];
        Func<RotundaGltf.Surface, bool> include = gallery
            ? surface => !surface.name.StartsWith("Print ", StringComparison.Ordinal)
            : null;
        AssetDatabase.StartAssetEditing();
        try
        {
            for (int i = 0; i < materials.Length; ++i)
            {
                var surface = source.Materials[i];
                if (include != null && !include(surface))
                    continue;
                var material = ReadMaterial(shader, surface, gallery);
                AssetDatabase.CreateAsset(material, $"{path}/Materials/Surface-{i:D3}.mat");
                materials[i] = material;
            }
            foreach (var node in source.ActiveNodes)
            {
                if (keepNode != null && !keepNode(node))
                    continue;
                if (meshes[node.mesh].mesh == null)
                {
                    var (mesh, slots) = source.ReadMesh(node.mesh, include);
                    AssetDatabase.CreateAsset(mesh, $"{path}/Meshes/Mesh-{node.mesh:D3}.asset");
                    meshes[node.mesh] = (mesh, slots.Select(i => materials[i]).ToArray());
                }
                var item = new GameObject(node.name);
                item.transform.SetParent(gallery ? shell : ParentFor(node.name, shell, furnishings, lightingGeometry), false);
                RotundaGltf.ApplyTransform(node, item.transform);
                item.AddComponent<MeshFilter>().sharedMesh = meshes[node.mesh].mesh;
                var renderer = item.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = meshes[node.mesh].surfaces;
                renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
                renderer.receiveShadows = true;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                GameObjectUtility.SetStaticEditorFlags(item, StaticEditorFlags.BatchingStatic);
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        return shell;
    }

    private static Material ReadMaterial(Shader toon, RotundaGltf.Surface input, bool gallery)
    {
        var material = new Material(toon) { name = input.name };
        float[] rgba = input.pbrMetallicRoughness?.baseColorFactor;
        if (rgba != null && rgba.Length == 4)
            material.SetColor("_Color", new Color(rgba[0], rgba[1], rgba[2], rgba[3]).gamma);
        float[] emission = input.emissiveFactor;
        if (emission != null && emission.Length == 3)
        {
            float scale = gallery ? .78f : 1f;
            material.SetVector("_EmissionColor", new Vector4(emission[0]*scale, emission[1]*scale, emission[2]*scale, 1));
        }
        string key = input.name.ToLowerInvariant();
        if (key.Contains("unlit opal glass"))
            material.SetVector("_EmissionColor", new Vector4(.18f,.115f,.060f,1));
        float metallic = key.Contains("polished") || key.Contains("chrome") || key.Contains("磨亮银边") ? .78f :
            key.Contains("nickel") || key.Contains("银箔") || key.Contains("brass") || key.Contains("白金箔") ? .42f : 0;
        material.SetFloat("_Surface", metallic);
        if (gallery)
            ApplyGalleryMaterial(material, input.name);
        return material;
    }

    private static void AddLightRig(Shader skyShader)
    {
        Transform rig = Group("晴天 · 硬边日光与暖灯");
        var sky = new Material(skyShader) { name = "分色蓝天、云与太阳" };
        sky.SetVector("_SunDirection", Sun);
        sky.SetColor("_HorizonColor", Hex("A8DEE5"));
        sky.SetColor("_SkyColor", Hex("76B6DB"));
        sky.SetColor("_ZenithColor", Hex("507FBF"));
        sky.SetColor("_CloudColor", Hex("FFF1D7"));
        sky.SetColor("_CloudShadow", Hex("C1D6E3"));
        sky.SetFloat("_SunRadius", .031f);
        AssetDatabase.CreateAsset(sky, Generated+"/Materials/Painted-Sky.mat");
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Hex("B1BFCE");
        RenderSettings.fog = false;
        var key = new GameObject("太阳 · 实时硬阴影");
        key.transform.SetParent(rig);
        key.transform.rotation = Quaternion.LookRotation(-Sun);
        var sun = key.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = Hex("FFF0D8");
        sun.intensity = 1.12f;
        sun.shadows = LightShadows.Hard;
        sun.shadowStrength = .94f;
        sun.shadowResolution = LightShadowResolution.VeryHigh;
        sun.shadowBias = .034f;
        sun.shadowNormalBias = .14f;
        sun.shadowNearPlane = .16f;
        RenderSettings.sun = sun;

        var lamps = new Light[16];
        for (int i = 0; i < 8; ++i)
        {
            float angle = Mathf.PI * i / 4;
            Vector3 hanging = new Vector3(6.80f*Mathf.Cos(angle), 3.59f, 6.80f*Mathf.Sin(angle));
            var shade = new GameObject($"PH 吊灯暖光 {i+1:00}");
            shade.transform.SetParent(rig);
            shade.transform.position = hanging;
            shade.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            var light = shade.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = 115;
            light.innerSpotAngle = 69;
            light.color = Hex("FFD59E");
            light.range = 4.25f;
            light.intensity = .68f;
            light.shadows = LightShadows.None;
            lamps[i] = light;

            float bearing = angle + Mathf.PI/16f;
            Vector3 outward = new Vector3(Mathf.Cos(bearing),0,Mathf.Sin(bearing));
            var sconce = new GameObject($"半球壁灯暖光 {i+1:00}");
            sconce.transform.SetParent(rig);
            sconce.transform.position = outward * 7.45f + Vector3.up * 3.13f;
            sconce.transform.rotation = Quaternion.LookRotation(-outward + Vector3.down*.48f);
            var wallLight = sconce.AddComponent<Light>();
            wallLight.type = LightType.Spot;
            wallLight.spotAngle = 107;
            wallLight.innerSpotAngle = 52;
            wallLight.color = Hex("FFD59E");
            wallLight.range = 2.98f;
            wallLight.intensity = .40f;
            lamps[8+i] = wallLight;
        }
        rig.gameObject.AddComponent<LibraryWeather>().Configure(sun, lamps, sky);
    }

    private static void AddWalker(bool gallery = false)
    {
        var player = new GameObject("第一人称漫游");
        player.tag = "MainCamera";
        player.transform.SetPositionAndRotation(gallery ? GalleryEntry : new Vector3(.24f, 1.62f, -6.95f),
                                                gallery ? Quaternion.identity : Quaternion.Euler(-6.3f, 21.77f, 0));
        var camera = player.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.fieldOfView = 56f;
        camera.nearClipPlane = .035f;
        camera.farClipPlane = 95;
        camera.renderingPath = RenderingPath.Forward;
        camera.allowMSAA = true;
        player.AddComponent<AudioListener>();
        var walk = player.AddComponent<LibraryWalker>();
        var interfaceFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Typography/Resources/Press/HuiwenMinchoGBK.ttf");
        if (interfaceFont == null)
            throw new FileNotFoundException("The packaged Chinese interface font is missing.");
        string navigation = gallery ? "Assets/Source/GalleryWalk" : "Assets/Source/Walk";
        var config = AssetDatabase.LoadAssetAtPath<TextAsset>(navigation+".json");
        var grid = AssetDatabase.LoadAssetAtPath<TextAsset>(gallery
            ? "Assets/GalleryArt/GalleryRoundWalk.bytes" : navigation + ".bytes");
        if (config == null || grid == null)
            throw new FileNotFoundException("Missing navigation assets for "+navigation);
        walk.Configure(config, grid, interfaceFont, gallery);
    }

    private static void ConfigureProject()
    {
        PlayerSettings.productName = "Rotunda Library";
        PlayerSettings.companyName = "Studio";
        PlayerSettings.bundleVersion = "1.6.0";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "studio.rotunda.library");
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.defaultScreenWidth = 1440;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneOSX, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneOSX, new[] { GraphicsDeviceType.Metal });
        for (int i = 0; i < QualitySettings.names.Length; ++i)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.shadows = ShadowQuality.HardOnly;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowDistance = 30f;
            QualitySettings.antiAliasing = 4;
            QualitySettings.pixelLightCount = 4;
            QualitySettings.vSyncCount = 1;
        }
        QualitySettings.SetQualityLevel(QualitySettings.names.Length-1, false);
    }

    private static void EnsureFolder(string parent, string folder)
    {
        if (!AssetDatabase.IsValidFolder(parent+"/"+folder))
            AssetDatabase.CreateFolder(parent, folder);
    }

    private static Transform Group(string name, Transform parent = null)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    private static Transform ParentFor(string name, Transform shell, Transform furniture, Transform lighting)
    {
        if (name.StartsWith("PH ", StringComparison.Ordinal) || name.Contains("壁灯"))
            return lighting;
        if (name.Contains("办公舱") || name.Contains("马蹄桌") || name.Contains("吸尘器") ||
            name.Contains("台灯") || name.Contains("球形电视") || name.Contains("桌翼"))
            return furniture;
        return shell;
    }

    private static Color Hex(string value)
    {
        if (!ColorUtility.TryParseHtmlString("#"+value, out Color result))
            throw new ArgumentException(value);
        return result;
    }
}
