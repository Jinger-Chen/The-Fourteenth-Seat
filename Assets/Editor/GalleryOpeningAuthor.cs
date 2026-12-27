using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class GalleryOpeningAuthor
{
    private const string LibraryPath = "Assets/Scenes/穹顶书库.unity";
    private const string GalleryPath = "Assets/Scenes/照片拱廊.unity";
    private const string OpeningAssets = "Assets/GalleryOpening";
    private const string MaterialsPath = OpeningAssets + "/Materials";
    private const string HorsePath = OpeningAssets + "/OliveSuitHorse.fbx";
    private const string IvoryPath = OpeningAssets + "/IvoryCourtHorse";
    private const float HorseHeight = 1.92f;
    private const string WritingPath = OpeningAssets + "/Writing";
    private const string ExhibitName = "初入画廊 · 人物与公示";
    private const string OliveName = "橄榄西装马 · 静置角色";
    private const string Product = "慧骃国 - 画廊与圆厅";

    [Serializable]
    private sealed class HorsePalette
    {
        public HorseCounts counts;
        public HorseFinish[] materials;
        public float[] expected_mesh_bounds_unity_size;

        public Vector3 Size => new Vector3(expected_mesh_bounds_unity_size[0],
            expected_mesh_bounds_unity_size[1], expected_mesh_bounds_unity_size[2]);
    }

    [Serializable]
    private sealed class HorseCounts
    {
        public int parts;
    }

    [Serializable]
    private sealed class HorseFinish
    {
        public string name;
        public string base_color_sRGB_hex;
        public float metallic;
    }

    public static void InstallAndBuild()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-duetCharactersOnly") >= 0)
            UpdateGalleryCharacters();
        else
        {
            InstallOpening();
            CouncilAuthor.Connect();
        }
        BuildMac();
    }

    // The gallery controller references the original collider. Only swap its visual children.
    private static void UpdateGalleryCharacters()
    {
        UpdateIvoryPrefab();
        PrepareHorseImporter(HorsePath);
        Scene gallery = EditorSceneManager.OpenScene(GalleryPath);
        var stand = GameObject.Find(ExhibitName + "/" + OliveName);
        if (!stand || !stand.GetComponent<BoxCollider>() || !stand.transform.Find("OliveSuitHorse"))
            throw new InvalidOperationException("Could not locate the original gallery horse and collider.");

        var replacement = AddHorse(null).transform;
        for (int i = stand.transform.childCount - 1; i >= 0; i--)
        {
            var child = stand.transform.GetChild(i);
            if (child.name == "OliveSuitHorse" || child.name == "CoatShade" || child.name == "HoofShade")
                Object.DestroyImmediate(child.gameObject);
        }
        for (int remaining = replacement.childCount; remaining > 0; remaining--)
            replacement.GetChild(0).SetParent(stand.transform, false);
        if (replacement.childCount != 0)
            throw new InvalidOperationException("Could not transfer the gallery horse meshes.");
        Object.DestroyImmediate(replacement.gameObject);
        Save(gallery, GalleryPath);

        // Reload the saved scene to verify that nested FBX material overrides survived serialization.
        EditorSceneManager.OpenScene(GalleryPath);
        var saved = GameObject.Find(ExhibitName + "/" + OliveName);
        var visual = saved ? saved.transform.Find("OliveSuitHorse") : null;
        if (!visual || !saved.GetComponent<BoxCollider>())
            throw new InvalidDataException("Missing gallery horse after saving.");
        var parts = visual.GetComponentsInChildren<MeshRenderer>();
        CheckParts(parts, ReadHorsePalette(OpeningAssets + "/OliveSuitHorse"), out _, out _, out _);
        foreach (var part in parts)
            if (part.sharedMaterials.Length == 0 || Array.Exists(part.sharedMaterials, m =>
                !m || !m.shader || m.shader.name != "Rotunda/Horse Soft Light" ||
                !AssetDatabase.GetAssetPath(m).StartsWith(MaterialsPath + "/Horse-", StringComparison.Ordinal)))
                throw new InvalidDataException("Invalid gallery horse material on " + part.name);
        Debug.Log($"DUET VERIFIED gallery horse {parts.Length} parts at {saved.transform.position:F3}");
    }

    [MenuItem("慧骃国/从书库开始构建 Mac 试玩")]
    public static void BuildMac()
    {
        PlayerSettings.productName = Array.IndexOf(Environment.GetCommandLineArgs(), "-council-first") >= 0
            ? "慧骃国 - 议事厅通顶门" : Product;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "studio.rotunda.council");
        PlayerSettings.defaultScreenWidth = 1440;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;

        string path = Path.GetFullPath("../outputs/" + Product + ".app");
        string[] arguments = Environment.GetCommandLineArgs();
        int outputIndex = Array.IndexOf(arguments, "-openingBuildOutput");
        if (outputIndex >= 0 && outputIndex + 1 < arguments.Length)
            path = Path.GetFullPath(arguments[outputIndex + 1]);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        RotundaAuthor.BuildMacTo(path);
    }

    [MenuItem("慧骃国/布置入口公示与角色")]
    public static void InstallOpening()
    {
        Texture2D placeName = ReadMark("GalleryName");
        Texture2D noticeHeading = ReadMark("NoticeHeading");
        Texture2D noticeCode = ReadMark("NoticeCode");
        Texture2D noticeLine = ReadMark("NoticeLine");
        Texture2D noticeMeaning = ReadMark("NoticeMeaning");

        if (!AssetDatabase.IsValidFolder(MaterialsPath))
            AssetDatabase.CreateFolder(OpeningAssets, "Materials");

        PrepareHorseImporter(HorsePath);
        UpdateIvoryPrefab();

        Scene gallery = EditorSceneManager.OpenScene(GalleryPath);
        GameObject previousExhibit = GameObject.Find(ExhibitName);
        if (previousExhibit != null)
            Object.DestroyImmediate(previousExhibit);
        var exhibits = new GameObject(ExhibitName).transform;
        BoxCollider horse = AddHorse(exhibits);
        BoxCollider notice = AddNotice(exhibits, noticeHeading, noticeCode, out Transform noticeTarget);
        AttachOpening(true, noticeTarget, new[] { horse, notice })
            .Configure(placeName, noticeHeading, noticeCode, noticeLine, noticeMeaning);
        Save(gallery, GalleryPath);

        Scene library = EditorSceneManager.OpenScene(LibraryPath);
        AttachOpening(false, null, Array.Empty<BoxCollider>())
            .Configure(placeName, noticeHeading, noticeCode, noticeLine, noticeMeaning);
        Save(library, LibraryPath);
        AssetDatabase.SaveAssets();
    }

    private static GalleryEntryUI AttachOpening(bool gallery, Transform notice, BoxCollider[] exhibits)
    {
        LibraryWalker walker = Object.FindAnyObjectByType<LibraryWalker>();
        if (walker == null)
            throw new InvalidOperationException("Could not find the original first-person controller.");

        GalleryEntry entry = walker.GetComponent<GalleryEntry>();
        if (entry == null)
            entry = walker.gameObject.AddComponent<GalleryEntry>();

        entry.Configure(gallery, notice, exhibits);
        GalleryEntryUI ui = walker.GetComponent<GalleryEntryUI>();
        EditorUtility.SetDirty(entry);
        EditorUtility.SetDirty(ui);
        return ui;
    }

    private static void PrepareHorseImporter(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null)
            throw new InvalidOperationException("Missing character model " + path);
        if (importer.bakeAxisConversion) return;
        importer.bakeAxisConversion = true;
        importer.SaveAndReimport();
    }

    private static HorsePalette ReadHorsePalette(string path)
    {
        var json = AssetDatabase.LoadAssetAtPath<TextAsset>(path + ".json");
        if (!json) throw new FileNotFoundException(path + ".json");
        var palette = JsonUtility.FromJson<HorsePalette>(json.text);
        if (palette?.counts == null || palette.counts.parts <= 0 ||
            palette.materials == null || palette.materials.Length == 0 ||
            palette.expected_mesh_bounds_unity_size?.Length != 3 ||
            Array.Exists(palette.expected_mesh_bounds_unity_size, n => !(n > 0f) || float.IsInfinity(n)))
            throw new InvalidDataException("Missing horse counts, dimensions or palette in " + path);
        foreach (var finish in palette.materials)
            if (string.IsNullOrEmpty(finish?.name) ||
                !ColorUtility.TryParseHtmlString(finish.base_color_sRGB_hex, out _))
                throw new InvalidDataException("Invalid material in " + path);
        return palette;
    }

    private static void CheckParts(MeshRenderer[] meshes, HorsePalette palette,
        out MeshRenderer[] feet, out MeshRenderer head, out MeshRenderer tail)
    {
        feet = Array.FindAll(meshes, m => m.name.EndsWith("蹄", StringComparison.Ordinal));
        head = Array.Find(meshes, m => m.name.Contains("马头"));
        tail = Array.Find(meshes, m => m.name.Contains("长尾"));
        if (meshes.Length != palette.counts.parts || feet.Length != 4 || head == null || tail == null)
            throw new InvalidOperationException($"Incomplete horse: {meshes.Length}/{palette.counts.parts} parts, {feet.Length} feet, {head}, {tail}");
    }

    private static BoxCollider AddHorse(Transform parent, bool ivory = false)
    {
        string path = ivory ? IvoryPath : OpeningAssets + "/OliveSuitHorse";
        HorsePalette palette = ReadHorsePalette(path);
        var stand = new GameObject(ivory ? "象牙礼袍马 · 静置角色" : OliveName).transform;
        stand.SetParent(parent, false);

        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path + ".fbx");
        var horse = (GameObject)PrefabUtility.InstantiatePrefab(asset, stand);
        horse.transform.localPosition = Vector3.zero;
        horse.transform.localRotation = Quaternion.identity;
        horse.transform.localScale = Vector3.one;

        MeshRenderer[] meshes = horse.GetComponentsInChildren<MeshRenderer>();
        CheckParts(meshes, palette, out var feet, out var head, out var tail);
        Vector3 hooves = Vector3.zero;
        foreach (MeshRenderer foot in feet) hooves += foot.bounds.center * .25f;
        Vector3 toHead = head.bounds.center - hooves;
        if (Mathf.Abs(toHead.z) > Mathf.Abs(toHead.y))
            horse.transform.localRotation = Quaternion.Euler(toHead.z > 0f ? -90f : 90f, 0f, 0f);

        Vector3 heading = head.bounds.center - tail.bounds.center;
        if (heading.z < 0f)
            horse.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * horse.transform.localRotation;

        Bounds bounds = meshes[0].bounds;
        foreach (MeshRenderer mesh in meshes)
            bounds.Encapsulate(mesh.bounds);
        if ((bounds.size - palette.Size).magnitude > .01f ||
            head.bounds.center.y < bounds.center.y || head.bounds.center.z < tail.bounds.center.z)
            throw new InvalidOperationException($"The imported horse is not aligned upright: {bounds.size:F3}.");

        float scale = HorseHeight / bounds.size.y;
        horse.transform.localScale = Vector3.one * scale;
        horse.transform.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * scale;

        var collision = stand.gameObject.AddComponent<BoxCollider>();
        collision.size = new Vector3(bounds.size.x * scale * .86f, 1.4f, bounds.size.z * scale * .77f);
        collision.center = new Vector3(0f,.7f,-.12f);
        collision.isTrigger = true;
        Shader horseLight = Shader.Find("Rotunda/Horse Soft Light");
        if (horseLight == null)
            throw new InvalidOperationException("The horse lighting shader was not imported.");
        var finishes = new Dictionary<string, Material>(StringComparer.Ordinal);
        for (int i = 0; i < palette.materials.Length; i++)
        {
            HorseFinish finish = palette.materials[i];
            ColorUtility.TryParseHtmlString(finish.base_color_sRGB_hex, out Color color);
            var material = Finish((ivory ? "Ivory-" : "Horse-") + (i + 1).ToString("00"), color, finish.metallic, horseLight);
            finishes.Add(finish.name, material);
            AssetDatabase.SaveAssetIfDirty(material);
        }

        var materialNames = new HashSet<string>();
        int remapped = 0;
        foreach (MeshRenderer renderer in meshes)
        {
            Material[] original = renderer.sharedMaterials;
            if (original.Length == 0)
                throw new InvalidOperationException("No material on " + renderer.name);
            for (int i = 0; i < original.Length; i++)
            {
                if (original[i] == null)
                    throw new InvalidOperationException("Missing material on " + renderer.name);
                materialNames.Add(original[i].name);
                if (finishes.TryGetValue(original[i].name, out Material material))
                {
                    original[i] = material;
                    remapped++;
                }
                else throw new InvalidOperationException("Missing character material " + original[i].name);
            }
            renderer.sharedMaterials = original;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }

        Debug.Log($"OPENING HORSE {meshes.Length} parts, {bounds.size:F3} bounds, {remapped} mapped slots, " +
                  $"materials: {string.Join(", ", materialNames)}");
        Shader contact = Shader.Find("Rotunda/Horse Contact");
        // Both horses use the same two contact materials.
        var broad = AssetDatabase.LoadAssetAtPath<Material>(MaterialsPath + "/CoatShade.mat");
        var local = AssetDatabase.LoadAssetAtPath<Material>(MaterialsPath + "/HoofShade.mat");
        if (!broad) broad = Finish("CoatShade", new Color(.28f,.13f,.035f,.22f), 0, contact);
        if (!local) local = Finish("HoofShade", new Color(.18f,.09f,.03f,.58f), 0, contact);
        AddShade(stand, Vector3.back * .09f, 1.4f, 2.45f, broad);
        foreach (var foot in feet)
        {
            if (Mathf.Abs(foot.bounds.min.y) > .008f)
                throw new InvalidOperationException("Hoof out of contact " + foot.name + " " + foot.bounds);
            AddShade(stand, foot.bounds.center, .32f, .36f, local);
        }
        if (PrefabUtility.SaveAsPrefabAsset(stand.gameObject, path + ".prefab") == null)
            throw new IOException("Could not save character " + path);
        if (!ivory)
            stand.SetPositionAndRotation(new Vector3(-.88f, .003f, 9.5f), Quaternion.Euler(0f, 116f, 0f));
        return collision;
    }

    [MenuItem("慧骃国/更新珠饰礼袍马预制体")]
    public static void UpdateIvoryPrefab()
    {
        PrepareHorseImporter(IvoryPath + ".fbx");
        if (!AssetDatabase.IsValidFolder(MaterialsPath))
            AssetDatabase.CreateFolder(OpeningAssets, "Materials");
        IvoryStudio(true, null);
    }

    public static void PreviewIvoryPrefab()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-ivoryPreview");
        if (index < 0 || index + 1 >= args.Length)
            throw new ArgumentException("Expected -ivoryPreview <png path>");
        IvoryStudio(false, Path.GetFullPath(args[index + 1]));
    }

    // Never open, save, or add objects to a game scene when updating this optional character.
    private static void IvoryStudio(bool update, string preview)
    {
        Scene previous = SceneManager.GetActiveScene();
        bool freshBatch = Application.isBatchMode && string.IsNullOrEmpty(previous.path) && SceneManager.sceneCount <= 1;
        Scene studio = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
            freshBatch ? NewSceneMode.Single : NewSceneMode.Additive);
        try
        {
            if (SceneManager.GetActiveScene() != studio && !SceneManager.SetActiveScene(studio))
                throw new InvalidOperationException("Could not activate the temporary character scene.");
            const string path = IvoryPath + ".prefab";
            if (update)
            {
                Object.DestroyImmediate(AddHorse(null, true).gameObject);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) throw new FileNotFoundException(path);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, studio);
            VerifyIvory(model);
            if (preview != null) RenderIvory(model, preview);
        }
        finally
        {
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            if (!freshBatch) EditorSceneManager.CloseScene(studio, true);
            else
                foreach (var child in studio.GetRootGameObjects()) Object.DestroyImmediate(child);
        }
    }

    private static void VerifyIvory(GameObject model)
    {
        var palette = ReadHorsePalette(IvoryPath);
        var available = new HashSet<Material>();
        for (int i = 0; i < palette.materials.Length; i++)
        {
            string path = $"{MaterialsPath}/Ivory-{i + 1:00}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            ColorUtility.TryParseHtmlString(palette.materials[i].base_color_sRGB_hex, out Color expected);
            if (!material || !material.shader || material.shader.name != "Rotunda/Horse Soft Light" ||
                ColorUtility.ToHtmlStringRGB(material.color) != ColorUtility.ToHtmlStringRGB(expected))
                throw new InvalidDataException("Invalid ivory material " + path);
            available.Add(material);
        }
        var all = model.GetComponentsInChildren<MeshRenderer>();
        var meshes = Array.FindAll(all, m => m.transform.parent != model.transform);
        CheckParts(meshes, palette, out var feet, out var head, out var tail);
        if (all.Length != meshes.Length + 5)
            throw new InvalidDataException("The ivory prefab should have five contact shadows.");
        Bounds bounds = meshes[0].bounds;
        int slots = 0;
        foreach (var renderer in all)
        {
            var filter = renderer.GetComponent<MeshFilter>();
            var materials = renderer.sharedMaterials;
            if (!renderer.enabled || !filter || !filter.sharedMesh || filter.sharedMesh.vertexCount == 0 ||
                materials.Length == 0 || materials.Length != filter.sharedMesh.subMeshCount)
                throw new InvalidDataException("Missing mesh or material slots on " + renderer.name);
            if (renderer.transform.parent == model.transform)
            {
                var contact = renderer.sharedMaterial;
                if (!contact || !contact.shader || contact.shader.name != "Rotunda/Horse Contact")
                    throw new InvalidDataException("Invalid contact material on " + renderer.name);
                continue;
            }
            if (AssetDatabase.GetAssetPath(filter.sharedMesh) != IvoryPath + ".fbx" ||
                Array.Exists(materials, m => !m || !available.Contains(m)))
                throw new InvalidDataException("Unmapped ivory mesh or material on " + renderer.name);
            slots += materials.Length;
            bounds.Encapsulate(renderer.bounds);
        }
        float maxGap = 0f;
        foreach (var foot in feet) maxGap = Mathf.Max(maxGap, Mathf.Abs(foot.bounds.min.y));
        Vector3 size = palette.Size * (HorseHeight / palette.Size.y);
        if (maxGap > .008f || (bounds.size - size).magnitude > .01f ||
            (bounds.center - Vector3.up * (HorseHeight * .5f)).magnitude > .01f ||
            head.bounds.center.y < bounds.center.y || head.bounds.center.z < tail.bounds.center.z)
            throw new InvalidDataException($"Invalid ivory placement: {bounds}, hoof gap {maxGap:F5} m.");
        Debug.Log($"IVORY VERIFIED {meshes.Length} parts, {slots} slots, {available.Count} materials, " +
                  $"4 hooves (max gap {maxGap:F5} m), bounds {bounds.size:F3}");
    }

    private static void RenderIvory(GameObject model, string output)
    {
        bool spin = Array.IndexOf(Environment.GetCommandLineArgs(), "-ivoryTurntable") >= 0;
        bool face = Array.IndexOf(Environment.GetCommandLineArgs(), "-ivoryPortrait") >= 0;
        int width = spin ? 1280 : 2048, height = spin ? 800 : 1536;
        var camera = new GameObject("Ivory studio camera").AddComponent<Camera>();
        camera.enabled = false;
        camera.scene = model.scene;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.982f, .975f, .958f);
        camera.orthographic = true;
        camera.orthographicSize = 1.15f;
        camera.aspect = (float)width / height;
        model.transform.rotation = Quaternion.Euler(0, -110f, 0);
        Vector3 center = Vector3.up * .955f;
        camera.transform.position = center + model.transform.rotation * new Vector3(-5.6f, .68f, -1.83f);
        camera.transform.LookAt(center);
        var previous = RenderTexture.active;
        bool asyncShaders = ShaderUtil.allowAsyncCompilation;
        var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            camera.targetTexture = target;
            string dir = Path.GetDirectoryName(output);
            Directory.CreateDirectory(dir);
            int frames = spin ? 240 : 1;
            for (int i = 0; i < frames; i++)
            {
                if (spin)
                {
                    float angle = Mathf.PI * 2 * i / frames;
                    // Start at the reference angle. Reserve room for the ear tips and tail at the rear view.
                    float orbit = angle - .316f;
                    float lift = .1155f + .022f * Mathf.Sin(angle * 2f);
                    Vector3 local = new Vector3(-Mathf.Cos(orbit), lift, Mathf.Sin(orbit));
                    camera.orthographicSize = 1.18f;
                    camera.transform.position = center + model.transform.rotation * (local * 6f);
                    camera.transform.LookAt(center);
                }
                if (face)
                {
                    // Keep the same prefab under one light rig as we circle the head.
                    Vector3 eye = model.transform.TransformPoint(new Vector3(0f, 1.588f, .974f));
                    if (i < 160)
                    {
                        float az = Mathf.Lerp(-1.31f, .96f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4f,155f,i)));
                        camera.orthographic = true;
                        camera.orthographicSize = .453f;
                        camera.transform.position = eye + model.transform.rotation * new Vector3(Mathf.Sin(az), .048f, Mathf.Cos(az)) * 4f;
                        camera.transform.LookAt(eye);
                    }
                    else
                    {
                        // Gallery lens, standing player.
                        float az = Mathf.Lerp(.14f, 1.25f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(163f,234f,i)));
                        camera.orthographic = false;
                        camera.fieldOfView = 56f;
                        camera.transform.position = model.transform.TransformPoint(new Vector3(1.07f*Mathf.Sin(az),.94f,.974f+1.07f*Mathf.Cos(az)));
                        camera.transform.LookAt(eye - .145f * Vector3.up);
                    }
                }
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                if (spin)
                    File.WriteAllBytes(Path.Combine(dir, $"{i:D4}.jpg"), pixels.EncodeToJPG(96));
                else
                    File.WriteAllBytes(output, pixels.EncodeToPNG());
            }
            if (spin) File.WriteAllText(Path.Combine(dir, "frames.txt"), frames.ToString());
            Debug.Log("IVORY PREVIEW " + output);
        }
        finally
        {
            ShaderUtil.allowAsyncCompilation = asyncShaders;
            camera.targetTexture = null;
            RenderTexture.active = previous;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(pixels);
        }
    }

    private static void AddShade(Transform parent, Vector3 center, float width, float length, Material material)
    {
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.name = material.name;
        quad.transform.SetParent(parent, false);
        quad.transform.localPosition = new Vector3(center.x,.006f,center.z);
        quad.transform.localRotation = Quaternion.Euler(90f,0,0);
        quad.transform.localScale = new Vector3(width,length,1f);
        var renderer = quad.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.sharedMaterial = material;
    }

    private static BoxCollider AddNotice(Transform parent, Texture2D heading, Texture2D code,
                                         out Transform readingPoint)
    {
        var stand = new GameObject("Y-07 · 离岗公示").transform;
        stand.SetParent(parent, false);
        stand.SetPositionAndRotation(new Vector3(1.27f, 0f, 4.95f), Quaternion.Euler(0f, -154f, 0f));

        Material brass = Finish("Notice-Dark-Brass", new Color(.22f, .18f, .12f), .34f);
        Material paper = Finish("Notice-Ivory-Paper", new Color(.83f, .78f, .66f), 0f);
        Color ink = new Color(.12f, .10f, .07f);
        AddBlock(stand, "底座", new Vector3(0f, .026f, 0f), new Vector3(.48f, .052f, .34f), brass);
        AddBlock(stand, "立杆", new Vector3(0f, .69f, 0f), new Vector3(.033f, 1.36f, .033f), brass);
        AddBlock(stand, "薄边框", new Vector3(0f, 1.45f, 0f), new Vector3(.50f, .36f, .037f), brass);
        AddBlock(stand, "公示单", new Vector3(0f, 1.45f, .022f), new Vector3(.462f, .323f, .009f), paper);
        AddMark(stand, "案号符号", code, new Color(.20f, .16f, .105f), 1.508f, .109f);
        AddMark(stand, "公示题签", heading, ink, 1.407f, .276f);

        readingPoint = new GameObject("阅读焦点").transform;
        readingPoint.SetParent(stand, false);
        readingPoint.localPosition = new Vector3(0f, 1.46f, .027f);

        var collision = stand.gameObject.AddComponent<BoxCollider>();
        collision.size = new Vector3(.48f, 1.65f, .34f);
        collision.center = Vector3.up * .825f;
        collision.isTrigger = true;
        return collision;
    }

    private static void AddBlock(Transform parent, string name, Vector3 position, Vector3 size, Material finish)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.SetParent(parent, false);
        block.transform.localPosition = position;
        block.transform.localScale = size;
        block.GetComponent<MeshRenderer>().sharedMaterial = finish;
        Object.DestroyImmediate(block.GetComponent<BoxCollider>());
    }

    internal static Texture2D ReadMark(string label)
    {
        string path = $"{WritingPath}/{label}.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer != null && (importer.npotScale != TextureImporterNPOTScale.None ||
                                 importer.textureCompression != TextureImporterCompression.Uncompressed))
        {
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        Texture2D mark = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (mark == null)
            throw new InvalidOperationException("The gallery script artwork is missing: " + label);
        return mark;
    }

    private static void AddMark(Transform parent, string name, Texture2D mark, Color ink,
                                float height, float width)
    {
        GameObject stamp = GameObject.CreatePrimitive(PrimitiveType.Quad);
        stamp.name = name;
        stamp.transform.SetParent(parent, false);
        stamp.transform.localPosition = new Vector3(0f, height, .029f);
        stamp.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        stamp.transform.localScale = new Vector3(width, width * mark.height / mark.width, 1f);
        Object.DestroyImmediate(stamp.GetComponent<Collider>());

        Shader inkShader = Shader.Find("Rotunda/Gallery Ink");
        if (inkShader == null)
            throw new InvalidOperationException("The gallery ink shader is missing.");
        Material material = Finish("Sign-" + mark.name, ink, 0f, inkShader);
        material.mainTexture = mark;
        EditorUtility.SetDirty(material);
        stamp.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static Material Finish(string name, Color color, float metallic, Shader shader = null)
    {
        string path = $"{MaterialsPath}/{name}.mat";
        shader = shader != null ? shader : Shader.Find("Rotunda/Toon Lit");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        if (material.shader != shader)
            material.shader = shader;
        material.color = color;
        if (material.HasProperty("_Surface"))
            material.SetFloat("_Surface", metallic);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void Save(Scene scene, string path)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, path))
            throw new IOException($"Could not save the edited scene {path}.");
    }
}
