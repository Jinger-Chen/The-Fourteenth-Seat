using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class RotundaAuthor
{
    private const float HalfBay = FloorBayLength * .5f;
    private const float GalleryRadius = 2.55f;
    private const float GalleryAxisHeight = 1.62f;
    private const int BarrelFacets = 18;
    private const int QuadrantSamples = 32;
    private static readonly Vector2Int[] RoundDirections = {
        Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down
    };

    private sealed class RoundJunction
    {
        public Vector2Int Cell { get; }
        public Vector2 Center => (Vector2)Cell * FloorBayLength;
        public Vector2Int[] Exits { get; }
        public IEnumerable<Vector2Int> Walls => RoundDirections.Except(Exits);

        public RoundJunction(Vector2Int cell, Vector2Int[] exits)
        {
            Cell = cell;
            Exits = exits;
        }

        // At a corridor mouth the section is exactly the original circular barrel's
        // 18 chords. Between mouths the perimeter blends into the rounded end walls.
        public Vector2[][] Outline(float height)
        {
            float width = BarrelWidth(height);
            float round = width + .28f * (HalfBay - width) * width / GalleryRadius;
            var outline = new Vector2[4][];
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2Int from = RoundDirections[i], to = RoundDirections[(i + 1) % 4];
                bool openA = Exits.Contains(from), openB = Exits.Contains(to);
                var points = outline[i] = new Vector2[QuadrantSamples + 1];
                for (int j = 0; j < points.Length; j++)
                {
                    float t = j / (float)QuadrantSamples;
                    Vector2 point;
                    if (openA && openB)
                    {
                        // A true circular fillet joins two adjacent barrel walls.
                        float radius = Mathf.Min(HalfBay - width, width * .36f);
                        float straight = HalfBay - width - radius;
                        if (j <= 8)
                            point = new Vector2(HalfBay - straight * j / 8f, width);
                        else if (j >= 24)
                            point = new Vector2(width, width + radius + straight * (j - 24) / 8f);
                        else
                        {
                            float a = Mathf.PI * .5f * (j - 8) / 16f;
                            point = Vector2.one * (width + radius) -
                                new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * radius;
                        }
                    }
                    else if (openA || openB)
                    {
                        float u = openA ? t : 1f - t;
                        float v = 1f - u;
                        float along = HalfBay * (v * v * v + 2f * v * v * u + .78f * v * u * u);
                        float across = Mathf.Lerp(width, round, u * u * (3f - 2f * u));
                        point = openA ? new Vector2(along, across) : new Vector2(across, along);
                    }
                    else
                    {
                        float angle = t * Mathf.PI * .5f;
                        point = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * round;
                    }
                    points[j] = point.x * (Vector2)from + point.y * (Vector2)to;
                }
            }
            return outline;
        }

        public (Vector3 position, Vector3 normal) Surface(Vector2 direction, float height)
        {
            Vector2 left = new Vector2(-direction.y, direction.x);
            Vector2 point = RayOnOutline(Outline(height), direction);
            Vector2 before = RayOnOutline(Outline(height), (direction - .014f * left).normalized);
            Vector2 after = RayOnOutline(Outline(height), (direction + .014f * left).normalized);
            Vector2 higher = RayOnOutline(Outline(height + .035f), direction);
            Vector2 lower = RayOnOutline(Outline(height - .035f), direction);
            Vector2 across = after - before;
            Vector2 gradient = higher - lower;
            Vector3 inward = Vector3.Cross(new Vector3(across.x, 0, across.y),
                new Vector3(gradient.x, .07f, gradient.y)).normalized;
            return (new Vector3(Center.x + point.x, height, Center.y + point.y), inward);
        }

        private static Vector2 RayOnOutline(Vector2[][] outline, Vector2 direction)
        {
            float best = float.PositiveInfinity;
            foreach (Vector2[] quadrant in outline)
            for (int i = 1; i < quadrant.Length; i++)
            {
                Vector2 a = quadrant[i - 1], b = quadrant[i], edge = b - a;
                float det = Cross(direction, edge);
                if (Mathf.Abs(det) < 1e-6f)
                    continue;
                float alongEdge = Cross(a, direction) / det;
                float alongRay = Cross(a, edge) / det;
                if (alongEdge >= -.0001f && alongEdge <= 1.0001f && alongRay > 0)
                    best = Mathf.Min(best, alongRay);
            }
            if (float.IsPositiveInfinity(best))
                throw new InvalidDataException("Gallery fixture direction points through a corridor opening.");
            return best * direction;
        }

        public bool ContainsPlayer(Vector2 location, Vector2[][][] slices)
        {
            return Contains(location, slices[0], 0f) &&
                   slices.Skip(1).All(slice => Contains(location, slice, .34f));
        }

        private bool Contains(Vector2 point, Vector2[][] slice, float clearance)
        {
            bool inside = false;
            for (int q = 0; q < slice.Length; q++)
            {
                Vector2[] side = slice[q];
                for (int i = 1; i < side.Length; i++)
                {
                    Vector2 a = side[i - 1], b = side[i], edge = b - a;
                    if (edge.sqrMagnitude > 1e-10f && clearance > 0)
                    {
                        Vector2 nearest = a + edge * Mathf.Clamp01(Vector2.Dot(point - a, edge) / edge.sqrMagnitude);
                        if ((nearest - point).sqrMagnitude < clearance * clearance)
                            return false;
                    }
                    CountCrossing(a, b);
                }
                // A portal chord closes the floor polygon but has no collision wall.
                Vector2 end = side[^1], next = slice[(q + 1) % 4][0];
                if (end != next)
                    CountCrossing(end, next);
            }
            return inside;

            void CountCrossing(Vector2 a, Vector2 b)
            {
                if ((a.y > point.y) != (b.y > point.y) &&
                    point.x < Mathf.Lerp(a.x, b.x, (point.y - a.y) / (b.y - a.y)))
                    inside = !inside;
            }
        }
    }

    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    private static float[] BarrelHeights()
    {
        float first = -Mathf.Asin(GalleryAxisHeight / GalleryRadius);
        var y = Enumerable.Range(0, BarrelFacets / 2 + 1)
            .Select(i => GalleryAxisHeight + GalleryRadius *
                Mathf.Sin(Mathf.Lerp(first, Mathf.PI * .5f, i / (BarrelFacets * .5f)))).ToArray();
        y[0] = 0f;
        return y;
    }

    private static float BarrelWidth(float height)
    {
        float first = -Mathf.Asin(GalleryAxisHeight / GalleryRadius);
        float step = (Mathf.PI * .5f - first) / (BarrelFacets * .5f);
        float angle = Mathf.Asin(Mathf.Clamp((height - GalleryAxisHeight) / GalleryRadius, -1f, 1f));
        int segment = Mathf.Clamp(Mathf.FloorToInt((angle - first) / step), 0, BarrelFacets / 2 - 1);
        float a = first + segment * step, b = a + step;
        float y0 = GalleryAxisHeight + GalleryRadius * Mathf.Sin(a);
        float y1 = GalleryAxisHeight + GalleryRadius * Mathf.Sin(b);
        float x0 = GalleryRadius * Mathf.Cos(a), x1 = Mathf.Max(0f, GalleryRadius * Mathf.Cos(b));
        return Mathf.Lerp(x0, x1, Mathf.InverseLerp(y0, y1, height));
    }

    private static Dictionary<Vector2Int, RoundJunction> FindRoundJunctions(RotundaGltf source)
    {
        var cells = new HashSet<Vector2Int>();
        foreach (var node in source.ActiveNodes)
            if (TryGalleryBay(node.name, "Floor ", out var cell))
                cells.Add(cell);
        var settings = JsonUtility.FromJson<GalleryFloorGrid>(File.ReadAllText("Assets/Source/GalleryWalk.json"));
        var grid = File.ReadAllBytes("Assets/Source/GalleryWalk.bytes");
        var junctions = new Dictionary<Vector2Int, RoundJunction>();
        foreach (var node in source.ActiveNodes)
        {
            if (!TryGalleryBay(node.name, "Junction ", out var cell))
                continue;
            Vector2 center = (Vector2)cell * FloorBayLength;
            var exits = RoundDirections.Where(dir => cells.Contains(cell + dir) &&
                WalkIndex(center + (Vector2)dir * (HalfBay - .26f)) &&
                WalkIndex(center + (Vector2)dir * (HalfBay + .26f))).ToArray();
            if (exits.Length == 0)
                throw new InvalidDataException("Missing travel connection at junction " + cell);
            junctions.Add(cell, new RoundJunction(cell, exits));
        }
        return junctions;

        bool WalkIndex(Vector2 point)
        {
            int x = Mathf.RoundToInt((point.x - settings.origin) / settings.step);
            int z = Mathf.RoundToInt((point.y - settings.origin) / settings.step);
            return BitConverter.ToInt16(grid, 2 * (z * settings.width + x)) == 0;
        }
    }

    private static void AddRoundJunctions(RotundaGltf source, Shader toon, string path,
                                           Dictionary<Vector2Int, RoundJunction> junctions)
    {
        var root = Group("圆拱廊 · 弧形转角、分岔与尽端");
        var plaster = ReadMaterial(toon, source.Materials.First(m => m.name == "Moss plaster 0"), true);
        var stone = ReadMaterial(toon, source.Materials.First(m => m.name == "Olive floor"), true);
        AssetDatabase.CreateAsset(plaster, path + "/Materials/连续圆拱石材.mat");
        AssetDatabase.CreateAsset(stone, path + "/Materials/圆拱廊地面.mat");
        var silver = ReadMaterial(toon, source.Materials.First(m => m.name == "Peach arch"), true);
        silver.name = "圆拱廊 · 弧形镍银墙脚";
        silver.SetColor("_Color", Hex("BBC3C8"));
        silver.SetFloat("_Surface", .60f);
        AssetDatabase.CreateAsset(silver, path + "/Materials/弧形镍银墙脚.mat");

        var config = JsonUtility.FromJson<GalleryFloorGrid>(File.ReadAllText("Assets/Source/GalleryWalk.json"));
        byte[] walk = File.ReadAllBytes("Assets/Source/GalleryWalk.bytes");
        foreach (RoundJunction junction in junctions.Values)
        {
            string id = $"{junction.Cell.x:+00;-00;00}_{junction.Cell.y:+00;-00;00}";
            var bay = Group("弧形节点 " + id, root);
            bay.localPosition = new Vector3(junction.Center.x, 0, junction.Center.y);
            float[] heights = BarrelHeights();
            var shell = new RoundSurfaceMesh();
            for (int i = 1; i < heights.Length; i++)
            {
                float y0 = heights[i - 1], y1 = heights[i];
                Vector2[][] low = junction.Outline(y0), high = junction.Outline(y1);
                for (int q = 0; q < low.Length; q++)
                for (int k = 1; k < low[q].Length; k++)
                {
                    Vector3 a = Position(low[q][k - 1], y0), b = Position(low[q][k], y0);
                    Vector3 c = Position(high[q][k], y1), d = Position(high[q][k - 1], y1);
                    shell.Face(a, b, c);
                    shell.Face(a, c, d);
                }
            }
            Store("连续圆弧壳体", id, shell, plaster, bay);
            var trim = new RoundSurfaceMesh();
            foreach (float height in new[] { .119f, .223f, .327f })
            {
                Vector2[][] low = junction.Outline(height - .013f);
                Vector2[][] high = junction.Outline(height + .013f);
                for (int q = 0; q < low.Length; q++)
                for (int k = 1; k < low[q].Length; k++)
                {
                    Vector2 edge = low[q][k] - low[q][k - 1];
                    Vector2 inward = new Vector2(-edge.y, edge.x).normalized * .017f;
                    Vector3 a = Position(low[q][k - 1] + inward, height - .013f);
                    Vector3 b = Position(low[q][k] + inward, height - .013f);
                    Vector3 c = Position(high[q][k] + inward, height + .013f);
                    Vector3 d = Position(high[q][k - 1] + inward, height + .013f);
                    trim.Face(a, b, c);
                    trim.Face(a, c, d);
                }
            }
            Store("弧形三道银线", id, trim, silver, bay);

            var floor = new RoundSurfaceMesh();
            Vector2[] outline = junction.Outline(0).SelectMany(row => row).ToArray();
            for (int i = 0; i < outline.Length; i++)
                floor.Face(Vector3.zero, Position(outline[(i + 1) % outline.Length], 0), Position(outline[i], 0));
            Store("弧形地坪", id, floor, stone, bay);

            Vector2[][][] clearance = new[] { 0f, .32f, .72f, 1.14f, 1.60f }
                .Select(junction.Outline).ToArray();
            Vector2 offset = junction.Center - Vector2.one * config.origin;
            int minX = Mathf.CeilToInt((offset.x - HalfBay) / config.step);
            int maxX = Mathf.FloorToInt((offset.x + HalfBay) / config.step);
            int minZ = Mathf.CeilToInt((offset.y - HalfBay) / config.step);
            int maxZ = Mathf.FloorToInt((offset.y + HalfBay) / config.step);
            for (int z = minZ; z <= maxZ; z++)
            for (int x = minX; x <= maxX; x++)
            {
                Vector2 local = new Vector2(x, z) * config.step - offset;
                // Keep the shared grid row on both sides of a portal. Points on
                // the floor polygon's boundary can otherwise round outside it.
                bool inClearAisle = junction.Exits.Any(dir =>
                {
                    float distance = Vector2.Dot(local, dir);
                    float width = distance >= HalfBay - config.step * 1.8f ? 1.45f : .68f;
                    return distance >= -.025f && Mathf.Abs(Cross(dir, local)) < width;
                });
                if (inClearAisle || junction.ContainsPlayer(local, clearance))
                    continue;
                int index = 2 * (z * config.width + x);
                walk[index] = 0;
                walk[index + 1] = 128;
            }
        }
        const string navigation = "Assets/GalleryArt/GalleryRoundWalk.bytes";
        File.WriteAllBytes(navigation, walk);
        ValidateWalk();
        AssetDatabase.ImportAsset(navigation, ImportAssetOptions.ForceSynchronousImport);
        Debug.Log($"GALLERY ROUND SHELL: {junctions.Count} curvature-matched junctions, bends and dead ends.");

        void ValidateWalk()
        {
            int Index(Vector2 world)
            {
                Vector2 grid = (world - Vector2.one * config.origin) / config.step;
                return Mathf.RoundToInt(grid.y) * config.width + Mathf.RoundToInt(grid.x);
            }
            int count = config.width * config.width;
            var reached = new bool[count];
            var queue = new Queue<int>();
            Add(Index(new Vector2(0, 1.12f)));
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                if (current % config.width > 0) Add(current - 1);
                if (current % config.width < config.width - 1) Add(current + 1);
                Add(current - config.width);
                Add(current + config.width);
            }
            int bays = 0;
            foreach (var node in source.ActiveNodes)
            {
                if (!TryGalleryBay(node.name, "Floor ", out var cell))
                    continue;
                Vector2 location = cell == Vector2Int.zero ? new Vector2(0, 1.12f) : (Vector2)cell * FloorBayLength;
                if (!reached[Index(location)])
                    throw new InvalidDataException($"Rounded gallery walk does not reach bay {cell}.");
                bays++;
            }
            Debug.Log($"GALLERY NAVIGATION: all {bays} bays are connected.");

            void Add(int index)
            {
                if (index >= 0 && index < count && !reached[index] && BitConverter.ToInt16(walk, 2 * index) == 0)
                {
                    reached[index] = true;
                    queue.Enqueue(index);
                }
            }
        }

        Vector3 Position(Vector2 point, float height) => new Vector3(point.x, height, point.y);

        void Store(string name, string id, RoundSurfaceMesh builder, Material material, Transform parent)
        {
            var mesh = builder.Create(name + " " + id);
            AssetDatabase.CreateAsset(mesh, $"{path}/Meshes/{mesh.name}.asset");
            var item = Group(name, parent).gameObject;
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
            renderer.receiveShadows = true;
            GameObjectUtility.SetStaticEditorFlags(item, StaticEditorFlags.BatchingStatic);
        }
    }

    private sealed class RoundSurfaceMesh
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<int> faces = new List<int>();
        private readonly Dictionary<Vector3Int, int> lookup = new Dictionary<Vector3Int, int>();

        public void Face(Vector3 a, Vector3 b, Vector3 c)
        {
            if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-12f)
                return;
            faces.Add(Index(a));
            faces.Add(Index(b));
            faces.Add(Index(c));
        }

        private int Index(Vector3 point)
        {
            var key = Vector3Int.RoundToInt(point * 100000);
            if (lookup.TryGetValue(key, out int result))
                return result;
            result = vertices.Count;
            vertices.Add(point);
            lookup.Add(key, result);
            return result;
        }

        public Mesh Create(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
