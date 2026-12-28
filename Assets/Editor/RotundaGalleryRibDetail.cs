using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class RotundaAuthor
{
    private static Light[] AddGalleryRibDetails(RotundaGltf source, Shader toon, string path,
                                             Dictionary<Vector2Int, RoundJunction> junctions)
    {
        const float baySize = 5.4f;
        var root = Group("照片拱廊 · 镍银拱肋与日芒接头");
        var silver = MakeRibMaterial("缎面旧银", "BBC3C8", .64f);
        var gold = MakeRibMaterial("古银间的香槟金线", "B8A384", .43f);
        var dark = MakeRibMaterial("深镍接头", "6F6B64", .15f);
        var pearl = MakeRibMaterial("珍珠灰镶嵌", "D9DDE0", .63f);
        var materials = new[] { silver, gold, dark, pearl };
        Mesh relief = new GalleryRibMesh().CreateMesh();
        AssetDatabase.CreateAsset(relief, path + "/Meshes/双面拱肋饰条.asset");

        Mesh stoneRelief = CreateGalleryStoneRelief("拱肩扇雕",
            (point, depth, side) => PlaceOnRib(point, depth, side, .338f, 1f), true);
        Mesh footRelief = CreateGalleryStoneRelief("拱脚扇雕",
            (point, depth, side) => PlaceOnRib(point, depth, side, -.514f, .78f), true);
        AssetDatabase.CreateAsset(stoneRelief, path + "/Meshes/扇形石雕.asset");
        AssetDatabase.CreateAsset(footRelief, path + "/Meshes/扇形石雕拱脚.asset");
        var stone = new[]
        {
            MakeRibMaterial("扇雕石灰岩基座", "ACA69A", .02f),
            MakeRibMaterial("扇叶浅象牙石", "D3CAB9", .04f),
            MakeRibMaterial("刻面与石钉", "E0D5C0", .06f),
            MakeRibMaterial("刻槽深暖灰", "776F63", .02f),
        };

        Mesh stripMesh = CreateArchLightStrip();
        AssetDatabase.CreateAsset(stripMesh, path + "/Meshes/连续拱环灯带.asset");
        var channel = MakeRibMaterial("灯带金属嵌槽", "86745C", .43f);
        var diffuser = MakeRibMaterial("灯带乳白透光罩", "E1CAB0", .02f);
        diffuser.SetFloat("_GalleryStrip", 1f);
        diffuser.SetVector("_EmissionColor", new Vector4(.55f, .34f, .16f, 1));
        var stripMaterials = new[] { channel, diffuser };
        Transform stripGroup = Group("拱环灯带 · 乳白灯罩与暗藏光槽");
        var stripLights = new List<Light>();

        int count = 0;
        foreach (var node in source.ActiveNodes)
        {
            if (!node.name.StartsWith("Tunnel ", StringComparison.Ordinal))
                continue;
            string[] coordinates = node.name.Substring(7).Split('_');
            if (coordinates.Length != 2 || !int.TryParse(coordinates[0], out int x) ||
                !int.TryParse(coordinates[1], out int z))
                continue;

            // The imported straight shaft spans one full bay along its axis.
            // Infer that axis from its mesh, so details also face the east-west passages.
            var original = source.ReadMesh(node.mesh).mesh;
            Vector3 bounds = original.bounds.size;
            Object.DestroyImmediate(original);
            bool eastWest = bounds.x > bounds.z;
            var section = Group($"双面银条 · {node.name.Substring(7)}", root).gameObject;
            section.transform.localPosition = new Vector3(x * baySize, 0, x == 0 && z == 0 ? 2.60f : z * baySize);
            if (eastWest)
                section.transform.localRotation = Quaternion.Euler(0, 90f, 0);

            section.AddComponent<MeshFilter>().sharedMesh = relief;
            var renderer = section.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.receiveShadows = true;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(section, StaticEditorFlags.BatchingStatic);
            InstallGalleryStoneRelief(section.transform, stoneRelief, stone, "双侧扇形石雕 · 竖槽与圆钉");
            InstallGalleryStoneRelief(section.transform, footRelief, stone, "双侧拱脚扇形石雕");
            if (x != 0 || z != 0)
            {
                // Follow the original bay seam behind the carved rib. The two elements
                // alternate along the gallery and keep the reliefs clear on both sides.
                Transform strip = Group($"拱环灯带 · {node.name.Substring(7)}", stripGroup);
                strip.SetPositionAndRotation(section.transform.TransformPoint(0, 0, -2.65f), section.transform.rotation);
                strip.gameObject.AddComponent<MeshFilter>().sharedMesh = stripMesh;
                var stripRenderer = strip.gameObject.AddComponent<MeshRenderer>();
                stripRenderer.sharedMaterials = stripMaterials;
                stripRenderer.shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(strip.gameObject, StaticEditorFlags.BatchingStatic);

                Transform spill = Group("灯带柔光反射", strip);
                spill.localPosition = new Vector3(0, 3.05f, 0);
                var bounceLight = spill.gameObject.AddComponent<Light>();
                bounceLight.type = LightType.Point;
                bounceLight.range = 4.0f;
                bounceLight.shadows = LightShadows.None;
                bounceLight.renderMode = LightRenderMode.Auto;
                stripLights.Add(bounceLight);
            }
            ++count;
        }
        Debug.Log($"GALLERY RIB DETAIL {count} bays, {count * 4} fan reliefs fit to the curved ribs.");
        AddJunctionStoneReliefs(junctions, path, stone);
        Debug.Log($"GALLERY LIGHT STRIPS: {stripLights.Count} continuous opal arch rings.");
        return stripLights.ToArray();

        Vector3 PlaceOnRib(Vector2 point, float depth, int side, float start, float scale)
        {
            const float archRadius = 2.48f;
            float angle = start + point.y * scale / archRadius;
            float radius = archRadius - depth * Mathf.Sqrt(scale);
            return new Vector3(side * Mathf.Cos(angle) * radius, 1.62f + Mathf.Sin(angle) * radius,
                point.x * Mathf.Sqrt(scale));
        }

        Material MakeRibMaterial(string name, string color, float metal)
        {
            var material = new Material(toon) { name = name };
            material.SetColor("_Color", Hex(color));
            material.SetFloat("_Surface", metal);
            material.SetFloat("_InteriorFill", GalleryNeutralFill);
            material.SetFloat("_PracticalFill", 0);
            AssetDatabase.CreateAsset(material, $"{path}/Materials/拱肋-{name}.mat");
            return material;
        }
    }

    private static Mesh CreateArchLightStrip()
    {
        const float centerHeight = 1.62f;
        const float radius = 2.385f;
        const int segments = 64;
        float lowest = Mathf.Asin((.087f - centerHeight) / radius);
        // Radial depth and axial offset of a recessed metal channel and a domed opal lens.
        var profile = new[]
        {
            new Vector2(.083f, -.056f), new Vector2(.008f, -.056f),
            new Vector2(0, -.033f), new Vector2(-.012f, -.023f),
            new Vector2(-.016f, 0), new Vector2(-.012f, .023f),
            new Vector2(0, .033f), new Vector2(.008f, .056f), new Vector2(.083f, .056f),
        };
        var vertices = new List<Vector3>();
        var faces = new[] { new List<int>(), new List<int>() };
        for (int segment = 0; segment < segments; ++segment)
        {
            float a = Mathf.Lerp(lowest, Mathf.PI - lowest, segment / (float)segments);
            float b = Mathf.Lerp(lowest, Mathf.PI - lowest, (segment + 1f) / segments);
            for (int i = 1; i < profile.Length; ++i)
            {
                int material = i >= 3 && i <= 6 ? 1 : 0;
                PearlArch.AddQuad(vertices, faces[material], At(a, profile[i - 1]), At(b, profile[i - 1]),
                    At(b, profile[i]), At(a, profile[i]));
            }
        }
        // Close the ends of the diffuser and channel at the floor.
        for (int i = 1; i < profile.Length - 1; ++i)
        {
            int start = vertices.Count;
            vertices.Add(At(lowest, profile[0]));
            vertices.Add(At(lowest, profile[i]));
            vertices.Add(At(lowest, profile[i + 1]));
            vertices.Add(At(Mathf.PI - lowest, profile[0]));
            vertices.Add(At(Mathf.PI - lowest, profile[i + 1]));
            vertices.Add(At(Mathf.PI - lowest, profile[i]));
            faces[0].AddRange(new[] { start, start + 1, start + 2, start + 3, start + 4, start + 5 });
        }
        var mesh = new Mesh { name = "连续拱环 · 带槽乳白灯带" };
        mesh.SetVertices(vertices);
        mesh.subMeshCount = faces.Length;
        for (int i = 0; i < faces.Length; ++i)
            mesh.SetTriangles(faces[i], i, false);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;

        Vector3 At(float angle, Vector2 edge)
        {
            float r = radius + edge.x;
            return new Vector3(Mathf.Cos(angle) * r, centerHeight + Mathf.Sin(angle) * r, edge.y);
        }
    }

    private sealed class GalleryRibMesh
    {
        // The source barrel vault and ribs share this faceted profile.
        private const int Segments = 18;
        private const float TunnelRadius = 2.55f;
        private const float VaultCenter = 1.62f;
        private const float RibHalfWidth = .065f;
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<int>[] triangles =
        {
            new List<int>(), new List<int>(), new List<int>(), new List<int>()
        };

        public Mesh CreateMesh()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                // The inner nickel bead projects a little below the existing lip.
                // The two separated highlights use the same arc nodes as the underlying rib.
                MoldedStripe(side, 2.432f, 2.474f, RibHalfWidth, .092f, 0);
                MoldedStripe(side, 2.500f, 2.519f, RibHalfWidth, .085f, 0);
                MoldedStripe(side, 2.536f, 2.547f, RibHalfWidth, .078f, 1);
                AddCrown(side);
            }
            var mesh = new Mesh { name = "旧银拱肋 · 双面挤出装饰" };
            mesh.SetVertices(points);
            mesh.subMeshCount = triangles.Length;
            for (int i = 0; i < triangles.Length; i++)
                mesh.SetTriangles(triangles[i], i, false);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Vector2 ArcPoint(float angle, float radius) =>
            new Vector2(Mathf.Cos(angle) * radius, VaultCenter + Mathf.Sin(angle) * radius);

        private void MoldedStripe(int side, float inner, float outer, float backing, float top, int material)
        {
            float start = -Mathf.Asin(VaultCenter / TunnelRadius);
            float sweep = Mathf.PI - 2 * start;
            float middle = (inner + outer) * .5f;
            for (int i = 0; i < Segments; i++)
            {
                float first = start + i * sweep / Segments;
                float last = start + (i + 1) * sweep / Segments;
                Vector3 a = Place(ArcPoint(first, inner), backing, side);
                Vector3 b = Place(ArcPoint(last, inner), backing, side);
                Vector3 c = Place(ArcPoint(first, middle), top, side);
                Vector3 d = Place(ArcPoint(last, middle), top, side);
                Vector3 e = Place(ArcPoint(first, outer), backing, side);
                Vector3 f = Place(ArcPoint(last, outer), backing, side);
                Quad(a, c, d, b, side, material);
                Quad(c, e, f, d, side, material);
            }
        }

        private void AddCrown(int side)
        {
            Vector2[] foot =
            {
                new Vector2(-.190f, 4.086f), new Vector2(-.190f, 3.984f),
                new Vector2(-.141f, 3.984f), new Vector2(-.141f, 3.904f),
                new Vector2(0, 3.757f), new Vector2(.141f, 3.904f),
                new Vector2(.141f, 3.984f), new Vector2(.190f, 3.984f), new Vector2(.190f, 4.086f)
            };
            Relief(foot, .083f, .107f, side, 1);
            Vector2[] insert =
            {
                new Vector2(-.164f, 4.071f), new Vector2(-.164f, 4.002f),
                new Vector2(-.119f, 4.002f), new Vector2(-.119f, 3.919f),
                new Vector2(0, 3.789f), new Vector2(.119f, 3.919f),
                new Vector2(.119f, 4.002f), new Vector2(.164f, 4.002f), new Vector2(.164f, 4.071f)
            };
            Relief(insert, .107f, .123f, side, 2);
            for (int ray = -2; ray <= 2; ray++)
            {
                var low = new Vector2(ray * .012f, 3.848f + Mathf.Abs(ray) * .016f);
                var high = new Vector2(ray * .059f, 4.046f - Mathf.Abs(ray) * .016f);
                Relief(Bar(low, high, ray == 0 ? .022f : .016f), .124f, .143f, side, ray == 0 ? 3 : 0);
            }
        }

        private static Vector2[] Bar(Vector2 start, Vector2 end, float width)
        {
            Vector2 difference = end - start;
            Vector2 normal = new Vector2(-difference.y, difference.x).normalized * (width * .5f);
            return new[] { start - normal, end - normal, end + normal, start + normal };
        }

        private static Vector3 Place(Vector2 point, float depth, int side) =>
            new Vector3(point.x, point.y, depth * side);

        private void Relief(Vector2[] outline, float back, float front, int side, int slot)
        {
            Vector2 center = Vector2.zero;
            foreach (Vector2 point in outline)
                center += point;
            center /= outline.Length;
            int index = points.Count;
            points.Add(Place(center, front, side));
            foreach (Vector2 point in outline)
                points.Add(Place(point, front, side));

            for (int i = 0; i < outline.Length; i++)
            {
                int next = (i + 1) % outline.Length;
                Triangle(index, index + 1 + i, index + 1 + next, side, slot);
                Quad(Place(outline[i], back, side), Place(outline[next], back, side),
                     Place(outline[next], front, side), Place(outline[i], front, side), side, slot);
            }
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int side, int slot)
        {
            int index = points.Count;
            points.Add(a);
            points.Add(b);
            points.Add(c);
            points.Add(d);
            Triangle(index, index + 1, index + 2, side, slot);
            Triangle(index, index + 2, index + 3, side, slot);
        }

        private void Triangle(int a, int b, int c, int direction, int slot)
        {
            List<int> index = triangles[slot];
            index.Add(a);
            index.Add(direction > 0 ? b : c);
            index.Add(direction > 0 ? c : b);
        }
    }
}
