using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static partial class RotundaAuthor
{
    private static void CreatePhotoGallery(Shader toon,RotundaGltf library)
    {
        const string path = "Assets/GalleryArt";
        if (AssetDatabase.IsValidFolder(path))
            AssetDatabase.DeleteAsset(path);
        EnsureFolder("Assets", "GalleryArt");
        EnsureFolder(path, "Meshes");
        EnsureFolder(path, "Materials");
        var source = new RotundaGltf("Assets/Source/Gallery.glb");
        var nodes = source.ActiveNodes.ToArray();
        if (!nodes.Any(n => n.name.StartsWith("Art ", StringComparison.Ordinal)) ||
            !nodes.Any(n => n.name.StartsWith("Books ", StringComparison.Ordinal)) ||
            nodes.Any(n => n.name.Contains("Horse", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("The photo gallery source does not match the requested arrangement.");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var junctions = FindRoundJunctions(source);
        Transform galleryShell = ImportMeshes(source, toon, path, true, KeepGalleryNode);
        AddRoundJunctions(source, toon, path, junctions);
        AddGalleryFloorDetails(source, toon, path);
        Light[] stripLights = AddGalleryRibDetails(source, toon, path, junctions);
        AddGalleryFrameDetails(source, toon, path, junctions, galleryShell);
        AddGalleryMetalLines(source, toon, path);
        Light[] sconces = AddGallerySconces(source, library, toon, path, junctions);
        AddDoor(true, toon, path);
        AddWalker(true);
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = GalleryAmbient;
        var camera = Camera.main;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = GalleryBackground;

        var rig = Group("拱廊 · 柔和顶光与暖色灯带");
        var light = Group("拱廊整体顶光", rig).gameObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.LookRotation(new Vector3(.30f, -.54f, .69f));
        light.shadows = LightShadows.None;
        ApplyGalleryLighting(light, null);

        var bounce = new List<Light>();
        foreach (var node in nodes.Where(n => n.name.StartsWith("Floor ", StringComparison.Ordinal)))
        {
            if (!TryGalleryBay(node.name,"Floor ",out Vector2Int bay))
                continue;
            var practical = Group("拱廊灯带反射 · "+node.name.Substring(6), rig).gameObject.AddComponent<Light>();
            practical.transform.localPosition = new Vector3(bay.x*FloorBayLength, 3.36f, bay.y*FloorBayLength);
            practical.type = LightType.Point;
            practical.range = 5.8f;
            practical.shadows = LightShadows.None;
            ApplyGalleryLighting(null, practical);
            practical.intensity *= .60f;
            bounce.Add(practical);
        }

        Transform displayLights = Group("拱廊 · 书架与画作重点光", rig);
        var accents = new List<Light>();
        foreach (Light sconce in sconces)
        {
            Transform mount = sconce.transform.parent;
            Vector3 target = mount.position + Vector3.up * .36f + mount.right * .80f;
            Transform lamp = Group("展品侧上方暖光", displayLights);
            lamp.position = mount.position + mount.forward * 1.72f + Vector3.up * 1.13f + mount.right * .82f;
            lamp.rotation = Quaternion.LookRotation(target - lamp.position);
            var accent = lamp.gameObject.AddComponent<Light>();
            accent.type = LightType.Spot;
            accent.range = 4.4f;
            accent.spotAngle = 47f;
            accent.innerSpotAngle = 25f;
            accent.color = Hex("FFDEAB");
            accent.renderMode = LightRenderMode.ForcePixel;
            accent.shadows = LightShadows.None;
            accent.enabled = false;
            accents.Add(accent);
        }
        Shader bloomShader = Shader.Find("Hidden/Rotunda/Gallery Bloom");
        CheckShader(bloomShader, "Hidden/Rotunda/Gallery Bloom");
        var glow = camera.gameObject.AddComponent<GalleryBloom>();
        glow.Configure(bloomShader);
        rig.gameObject.AddComponent<GalleryAtmosphere>().Configure(light, bounce.ToArray(),
            sconces, accents.ToArray(), stripLights, camera, glow);

        if (!EditorSceneManager.SaveScene(scene, GalleryPath))
            throw new IOException("Could not save the connected photo-gallery scene.");
        Debug.Log($"GALLERY IMPORT {nodes.Length} source objects with the original shelves and curved display bays.");

        bool KeepGalleryNode(RotundaGltf.Node node)
        {
            string name = node.name;
            return !name.StartsWith("Junction ", StringComparison.Ordinal) &&
                   (!TryGalleryBay(name, "Floor ", out var bay) || !junctions.ContainsKey(bay));
        }
    }

    private static GameObject Box(string label, Transform parent, Vector3 position, Vector3 size, Material material)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = label;
        cube.transform.SetParent(parent,false);
        cube.transform.localPosition = position;
        cube.transform.localScale = size;
        var collider = cube.GetComponent<BoxCollider>();
        if (collider != null)
            UnityEngine.Object.DestroyImmediate(collider);
        var renderer = cube.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.receiveShadows = true;
        return cube;
    }
}
