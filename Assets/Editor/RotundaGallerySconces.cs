using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class RotundaAuthor
{
    private static Light[] AddGallerySconces(RotundaGltf gallery,RotundaGltf library,Shader toon,string path,
                                              Dictionary<Vector2Int, RoundJunction> junctions)
    {
        // Reuse the modeled fixture from the original wall-lamp reference.
        // Blender baked its nominal position into the east pillar's mesh.
        const float bearing = Mathf.PI/16f;
        Vector3 radial = new Vector3(Mathf.Cos(bearing),0,Mathf.Sin(bearing));
        Vector3 mountingPlane = radial*(10.349f*.74f) + Vector3.up*(4.06f*4.92f/6.18f);
        Quaternion canonical = Quaternion.Inverse(Quaternion.LookRotation(-radial,Vector3.up));
        var original=library.ActiveNodes.Single(n=>n.name.StartsWith("圆鼓壁灯 01.",StringComparison.Ordinal));
        var (mesh,slots)=library.ReadMesh(original.mesh);
        Vector3[] positions=mesh.vertices;
        Vector3[] normals=mesh.normals;
        for (int i=0;i<positions.Length;i++)
        {
            positions[i]=canonical*(positions[i]-mountingPlane);
            normals[i]=canonical*normals[i];
        }
        mesh.SetVertices(positions);
        mesh.SetNormals(normals);
        mesh.RecalculateBounds();
        mesh.name="乳白半球与四道银纹 · 原壁灯模型";
        AssetDatabase.CreateAsset(mesh,$"{path}/Meshes/参考半球壁灯.asset");

        Material[] finishes=slots.Select((index,slot)=>
        {
            RotundaGltf.Surface surface=library.Materials[index];
            Material face=ReadMaterial(toon,surface,false);
            face.name="壁灯 · "+surface.name.Split('·')[1].Trim();
            face.SetFloat("_PracticalFill",0);
            face.SetFloat("_InteriorFill",GalleryNeutralFill);
            if (surface.name.StartsWith("Glass",StringComparison.Ordinal))
            {
                face.SetColor("_Color",Hex("F2E8D1"));
                face.SetFloat("_GalleryOpal", 1f);
                face.SetVector("_EmissionColor",new Vector4(.22f,.149f,.083f,1));
            }
            AssetDatabase.CreateAsset(face,$"{path}/Materials/半球壁灯-{slot:00}.mat");
            return face;
        }).ToArray();
        var socket=new Material(toon) {name="石墨金属壁灯座"};
        socket.SetColor("_Color",Hex("6F6860"));
        socket.SetFloat("_Surface",.38f);
        socket.SetFloat("_PracticalFill",0);
        socket.SetFloat("_InteriorFill",GalleryNeutralFill);
        AssetDatabase.CreateAsset(socket,$"{path}/Materials/石墨金属壁灯座.mat");

        var plate = new RoundSurfaceMesh();
        for (int i = 0; i < 40; i++)
        {
            float a = i * Mathf.PI * 2 / 40, b = (i + 1) * Mathf.PI * 2 / 40;
            Vector3 frontA = Point(a, .020f, .88f), frontB = Point(b, .020f, .88f);
            Vector3 backA = Point(a, -.21f, 1f), backB = Point(b, -.21f, 1f);
            plate.Face(new Vector3(0, -.025f, .02f), frontA, frontB);
            plate.Face(frontA, backB, frontB);
            plate.Face(frontA, backA, backB);
        }
        var plateMesh = plate.Create("半球壁灯 · 椭圆灯座");
        AssetDatabase.CreateAsset(plateMesh, $"{path}/Meshes/椭圆灯座.asset");

        Vector3 Point(float angle, float depth, float rim) =>
            new Vector3(.192f * rim * Mathf.Cos(angle), -.025f + .44f * rim * Mathf.Sin(angle), depth);

        Transform root=Group("拱廊 · 乳白半球壁灯");
        var installed = new List<Light>();
        foreach (var node in gallery.ActiveNodes)
        {
            if (!TryGalleryBay(node.name,"Tunnel ",out var bay))
                continue;
            var bayMesh=gallery.ReadMesh(node.mesh).mesh;
            bool eastWest=bayMesh.bounds.size.x > bayMesh.bounds.size.z;
            UnityEngine.Object.DestroyImmediate(bayMesh);
            Vector3 across=eastWest ? Vector3.forward : Vector3.right;
            Vector3 center=new Vector3(bay.x*FloorBayLength,1.93f,bay.y*FloorBayLength);
            if (bay==Vector2Int.zero)
                center.z=2.71f;

            for (int side=-1;side<=1;side+=2)
            {
                Vector3 inward=-side*across;
                Install($"{bay.x:+00;-00;00}_{bay.y:+00;-00;00} {(side<0 ? "甲" : "乙")}",
                    center-inward*2.417f, inward);
            }
        }
        foreach (RoundJunction junction in junctions.Values)
        foreach (Vector2Int wall in junction.Walls)
        {
            var surface = junction.Surface(wall, 2.07f);
            Vector3 inward = Vector3.ProjectOnPlane(surface.normal, Vector3.up).normalized;
            Install($"弧墙 {junction.Cell.x}_{junction.Cell.y} {wall}",
                surface.position + inward * .075f, inward);
        }

        void Install(string label, Vector3 position, Vector3 inward)
        {
            Transform mount = Group("半球壁灯 " + label, root);
            mount.localPosition = position;
            mount.localRotation = Quaternion.LookRotation(inward, Vector3.up);
            var baseplate = Group("椭圆金属灯座", mount).gameObject;
            baseplate.AddComponent<MeshFilter>().sharedMesh = plateMesh;
            var plateRenderer = baseplate.AddComponent<MeshRenderer>();
            plateRenderer.sharedMaterial = socket;
            plateRenderer.shadowCastingMode = ShadowCastingMode.Off;

            var fixture = Group("原半球壁灯 · 灯罩与银件", mount).gameObject;
            fixture.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = fixture.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = finishes;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            GameObjectUtility.SetStaticEditorFlags(fixture, StaticEditorFlags.BatchingStatic);

            var glow = Group("暖光 · 沿墙下照", mount);
            glow.localPosition = new Vector3(0, -.035f, .43f);
            glow.localRotation = Quaternion.LookRotation(new Vector3(0,-.82f,-.62f));
            var light = glow.gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.range = 2.48f;
            light.spotAngle = 116;
            light.innerSpotAngle = 57;
            light.color = Hex("FFDAAD");
            light.intensity = 1.24f;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            installed.Add(light);
        }
        if (installed.Count == 0)
            throw new InvalidOperationException("No gallery pairs were available for the reference sconces.");
        Debug.Log($"GALLERY SCONCES {installed.Count} original opal hemisphere models.");
        return installed.ToArray();
    }
}
