using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class RotundaAuthor
{
    private static void AddGalleryMetalLines(RotundaGltf source, Shader toon, string path)
    {
        var root = Group("照片拱廊 · 连续三道镍银饰线");
        var finishes = new[]
        {
            Finish("枪灰金属底衬", "6B665F", .44f),
            Finish("磨亮镍银凸棱", "D7DEE2", .79f),
            Finish("拉丝镍银侧棱", "B4B2AA", .63f),
            Finish("旧香槟金阶端", "BDA886", .51f)
        };

        var shelves = new Dictionary<string,List<RotundaGltf.Node>>();
        foreach (var node in source.ActiveNodes)
        {
            const string prefix = "Curved shelves ";
            if (!node.name.StartsWith(prefix, StringComparison.Ordinal))
                continue;
            string bay = node.name.Substring(prefix.Length, 7);
            if (!shelves.TryGetValue(bay, out var list))
                shelves.Add(bay, list = new List<RotundaGltf.Node>());
            list.Add(node);
        }

        int bayCount = 0;
        int sectionCount = 0;
        foreach (var node in source.ActiveNodes)
        {
            const string prefix = "Tunnel ";
            if (!node.name.StartsWith(prefix, StringComparison.Ordinal))
                continue;

            string bay = node.name.Substring(prefix.Length);
            var cells = bay.Split('_');
            if (!int.TryParse(cells[0], out int x) || !int.TryParse(cells[1], out int z))
                throw new InvalidDataException($"Unexpected gallery tunnel label: {node.name}");
            var tunnel = source.ReadMesh(node.mesh).mesh;
            bool eastWest = tunnel.bounds.size.x > tunnel.bounds.size.z;
            Object.DestroyImmediate(tunnel);

            float axisCenter = (eastWest ? x : z) * FloorBayLength;
            var plinths = new List<(float start, float end)>();
            if (shelves.TryGetValue(bay, out var units))
            {
                foreach (var unit in units)
                {
                    var shelf = source.ReadMesh(unit.mesh).mesh;
                    var box = shelf.bounds;
                    Object.DestroyImmediate(shelf);
                    int axis = eastWest ? 0 : 2;
                    plinths.Add((box.min[axis] - axisCenter + .042f, box.max[axis] - axisCenter - .042f));
                }
                plinths.Sort((a, b) => a.start.CompareTo(b.start));
            }

            var batch = new GalleryMetalMesh();
            if (x == 0 && z == 0)
            {
                // The circle portal is at z=.03. Leave its front and the first rib entirely clear.
                BuildRun(.30f, 2.39f);
            }
            else
            {
                // Each bay has a structural rib on the seam and through the center.
                BuildRun(-2.48f, -.17f);
                BuildRun(.17f, 2.49f);
            }

            var trim = batch.Create("三道镍银 · " + bay);
            AssetDatabase.CreateAsset(trim, $"{path}/Meshes/墙脚镍银线-{bay}.asset");
            var item = Group(trim.name, root);
            item.localPosition = new Vector3(x * FloorBayLength, 0f, z * FloorBayLength);
            if (eastWest)
                item.localRotation = Quaternion.Euler(0, 90f, 0);
            item.gameObject.AddComponent<MeshFilter>().sharedMesh = trim;
            var renderer = item.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = finishes;
            renderer.receiveShadows = true;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(item.gameObject, StaticEditorFlags.BatchingStatic);
            ++bayCount;

            void BuildRun(float start, float end)
            {
                float cursor = start;
                foreach (var plinth in plinths)
                {
                    float a = Mathf.Max(start, plinth.start);
                    float b = Mathf.Min(end, plinth.end);
                    if (b <= a)
                        continue;
                    AddSection(cursor, a - .035f, false);
                    AddSection(a, b, true);
                    cursor = b + .035f;
                }
                AddSection(cursor, end, false);
            }

            void AddSection(float start, float end, bool onPlinth)
            {
                if (end - start < .32f)
                    return;
                batch.TripleTrim(start, end, onPlinth);
                ++sectionCount;
            }
        }

        Debug.Log($"GALLERY METAL LINES: {sectionCount} paired stepped runs in {bayCount} straight bays; wall fixtures and artwork clear.");

        Material Finish(string name, string hex, float metal)
        {
            var material = new Material(toon) { name = name };
            material.SetColor("_Color", Hex(hex));
            material.SetFloat("_Surface", metal);
            material.SetFloat("_InteriorFill", GalleryNeutralFill);
            material.SetFloat("_PracticalFill", 0f);
            AssetDatabase.CreateAsset(material, $"{path}/Materials/墙线-{name}.mat");
            return material;
        }
    }

    private sealed class GalleryMetalMesh
    {
        private const int Facets = 18;
        private const float TunnelRadius = 2.55f;
        private const float CircleHeight = 1.62f;
        private static readonly float PlinthFace = 2.16f * Mathf.Cos(Mathf.Asin(CircleHeight / TunnelRadius)) - .055f;
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<int>[] surfaces =
        {
            new List<int>(), new List<int>(), new List<int>(), new List<int>()
        };

        public void TripleTrim(float start, float end, bool onPlinth)
        {
            float first = onPlinth ? .060f : .119f;
            float gap = onPlinth ? .062f : .104f;
            float width = onPlinth ? .031f : .047f;
            float shoulder = Mathf.Min(.083f, (end - start) * .143f);

            for (int side = -1; side <= 1; side += 2)
            {
                // A dark rebate beneath the silver keeps its three highlights distinct.
                Strip(side, start, end, first + gap, gap * 2 + width + .044f,
                      -.002f, .009f, 0, onPlinth);
                for (int level = 0; level < 3; ++level)
                {
                    float y = first + level * gap;
                    float setback = level * shoulder;
                    float a = start + .022f + setback, b = end - .022f - setback;
                    float crown = level == 1 ? .039f : .030f;
                    Strip(side, a, b, y, width, .008f, crown, level == 1 ? 1 : 2, onPlinth);

                    // The offset lengths and shallow brass caps create the stepped ends.
                    float cap = Mathf.Min(.063f, (b - a) * .24f);
                    Strip(side, a, a + cap, y, width, crown + .001f, crown + .005f, 3, onPlinth);
                    Strip(side, b - cap, b, y, width, crown + .001f, crown + .005f, 3, onPlinth);
                }
            }
        }

        private static float WallFace(float height)
        {
            // The Blender barrel is faceted. Project onto the actual plane of the
            // facet at this height so the trim meets it without a floating seam.
            float first = -Mathf.Asin(CircleHeight / TunnelRadius);
            float step = (Mathf.PI - 2f * first) / Facets;
            float angle = Mathf.Asin((height - CircleHeight) / TunnelRadius);
            int facet = Mathf.FloorToInt((angle - first) / step);
            float a = first + facet * step, b = a + step;
            float t = (height - CircleHeight - TunnelRadius * Mathf.Sin(a)) /
                      (TunnelRadius * (Mathf.Sin(b) - Mathf.Sin(a)));
            return Mathf.Lerp(TunnelRadius * Mathf.Cos(a), TunnelRadius * Mathf.Cos(b), t);
        }

        private void Strip(int side, float start, float end, float center, float width,
                           float back, float front, int finish, bool onPlinth)
        {
            float low = center - width * .5f;
            float high = center + width * .5f;
            float shoulder = Mathf.Lerp(back, front, .48f);
            float bevel = width * .19f;
            var profile = new[]
            {
                new Vector2(back, low), new Vector2(shoulder, low),
                new Vector2(front, low + bevel), new Vector2(front, high - bevel),
                new Vector2(shoulder, high), new Vector2(back, high)
            };
            for (int i = 0; i < profile.Length; ++i)
            {
                int j = (i + 1) % profile.Length;
                int a = points.Count;
                points.Add(At(profile[i], start));
                points.Add(At(profile[j], start));
                points.Add(At(profile[j], end));
                points.Add(At(profile[i], end));
                Tri(a, a + 1, a + 2, side == 1);
                Tri(a, a + 2, a + 3, side == 1);
            }

            foreach (float endZ in new[] { start, end })
            {
                int a = points.Count;
                foreach (Vector2 p in profile)
                    points.Add(At(p, endZ));
                for (int i = 1; i < profile.Length - 1; ++i)
                    Tri(a, a + i, a + i + 1, side == 1 ? endZ == end : endZ == start);
            }

            Vector3 At(Vector2 p, float z)
            {
                float abutment = onPlinth ? PlinthFace : WallFace(p.y);
                return new Vector3(side * (abutment - p.x), p.y, z);
            }

            void Tri(int a, int b, int c, bool flip)
            {
                var list = surfaces[finish];
                list.Add(a);
                list.Add(flip ? c : b);
                list.Add(flip ? b : c);
            }
        }

        public Mesh Create(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.subMeshCount = surfaces.Length;
            for (int i = 0; i < surfaces.Length; ++i)
                mesh.SetTriangles(surfaces[i], i, false);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
