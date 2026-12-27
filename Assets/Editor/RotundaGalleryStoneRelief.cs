using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class RotundaAuthor
{
    private static Mesh CreateGalleryStoneRelief(string name, Func<Vector2, float, int, Vector3> place, bool paired)
    {
        var vertices = new List<Vector3>();
        var faces = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };

        for (int side = paired ? -1 : 1; side <= 1; side += 2)
        {
            Bevel(new[] { new Vector2(-.182f, .02f), new Vector2(.182f, .02f), new Vector2(.182f, .9f),
                new Vector2(.148f, .9f), new Vector2(.148f, 1.04f), new Vector2(.111f, 1.04f),
                new Vector2(.111f, 1.17f), new Vector2(-.111f, 1.17f), new Vector2(-.111f, 1.04f),
                new Vector2(-.148f, 1.04f), new Vector2(-.148f, .9f), new Vector2(-.182f, .9f) },
                -.087f, .058f, .93f, 0, side, subdivide: true);

            // A narrow recessed field behind the fan blades creates the shadow in each flute.
            Bevel(Rectangle(0, .588f, .224f, 1.10f), .057f, .065f, .98f, 3, side, subdivide: true);
            for (int flute = -2; flute <= 2; ++flute)
                Bevel(Rectangle(flute * .032f, .605f, .016f, 1.045f),
                    .063f, .079f, .73f, 1, side, subdivide: true);

            for (int row = 0; row < 5; ++row)
            {
                float bottom = .19f + row * .18f;
                for (int blade = -2; blade <= 2; ++blade)
                {
                    float root = blade * .014f;
                    float top = blade * .0375f;
                    float height = .238f - .019f * Mathf.Abs(blade);
                    var shape = new[]
                    {
                        new Vector2(root - .006f, bottom), new Vector2(root + .006f, bottom),
                        new Vector2(top + .017f, bottom + height - .019f),
                        new Vector2(top + .006f, bottom + height),
                        new Vector2(top - .009f, bottom + height - .002f),
                        new Vector2(top - .018f, bottom + height - .020f),
                    };
                    Bevel(shape, .078f, .144f - .009f * Mathf.Abs(blade), .86f, 1, side);
                }
            }

            for (int flank = -1; flank <= 1; flank += 2)
            {
                float u = flank * .151f;
                Bevel(Rectangle(u, .453f, .039f, .826f), .056f, .099f, .85f, 0, side, subdivide: true);
                Bevel(Rectangle(u, .467f, .014f, .784f), .098f, .106f, .80f, 3, side, subdivide: true);
                for (int i = 0; i < 5; i++)
                    Stud(u, .163f + .151f * i, .016f, side);
            }
        }

        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.subMeshCount = faces.Length;
        for (int i = 0; i < faces.Length; ++i)
            mesh.SetTriangles(faces[i], i, false);
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();
        return mesh;

        void Stud(float u, float y, float radius, int side)
        {
            var outline = new Vector2[10];
            for (int i = 0; i < outline.Length; ++i)
            {
                float angle = 2f * Mathf.PI * i / outline.Length;
                outline[i] = new Vector2(u + Mathf.Cos(angle) * radius, y + Mathf.Sin(angle) * radius);
            }
            Bevel(outline, .103f, .126f, .70f, 2, side);
        }

        void Bevel(Vector2[] outline, float back, float front, float inset, int slot, int side, bool subdivide = false)
        {
            Vector2 center = Vector2.zero;
            foreach (Vector2 point in outline)
                center += point;
            center /= outline.Length;

            if (subdivide)
            {
                var perimeter = new List<Vector2>();
                for (int i = 0; i < outline.Length; ++i)
                {
                    Vector2 a = outline[i], b = outline[(i + 1) % outline.Length];
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(a.y - b.y) / .10f));
                    for (int j = 0; j < steps; ++j)
                        perimeter.Add(Vector2.Lerp(a, b, j / (float)steps));
                }
                outline = perimeter.ToArray();
            }

            for (int i = 0; i < outline.Length; ++i)
            {
                int j = (i + 1) % outline.Length;
                Vector2 a = outline[i], b = outline[j];
                Vector2 c = Vector2.LerpUnclamped(center, b, inset);
                Vector2 d = Vector2.LerpUnclamped(center, a, inset);
                float shoulder = front - Mathf.Min(.012f, (front - back) * .35f);
                Quad(place(a, back, side), place(b, back, side), place(b, shoulder, side),
                    place(a, shoulder, side), slot, side);
                Quad(place(a, shoulder, side), place(b, shoulder, side), place(c, front, side),
                    place(d, front, side), slot == 1 ? 2 : slot, side);
                Triangle(place(center, front, side), place(d, front, side), place(c, front, side), slot, side);
            }
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int slot, int side)
        {
            Triangle(a, b, c, slot, side);
            Triangle(a, c, d, slot, side);
        }

        void Triangle(Vector3 a, Vector3 b, Vector3 c, int slot, int side)
        {
            int first = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            faces[slot].Add(first);
            faces[slot].Add(first + (side < 0 ? 1 : 2));
            faces[slot].Add(first + (side < 0 ? 2 : 1));
        }

        static Vector2[] Rectangle(float u, float v, float width, float height) => new[]
        {
            new Vector2(u - width * .5f, v - height * .5f), new Vector2(u + width * .5f, v - height * .5f),
            new Vector2(u + width * .5f, v + height * .5f), new Vector2(u - width * .5f, v + height * .5f),
        };
    }

    private static void AddJunctionStoneReliefs(Dictionary<Vector2Int, RoundJunction> junctions,
                                                string path, Material[] stone)
    {
        var root = Group("弧墙扇形石雕 · 分岔与尽端");
        int count = 0;
        foreach (RoundJunction junction in junctions.Values)
        foreach (Vector2Int wall in junction.Walls)
        {
            Vector2 direction = wall;
            var group = Group("弧墙石雕 " + ++count, root);
            group.position = new Vector3(junction.Center.x, 0, junction.Center.y);
            var sections = new Dictionary<float, (Vector3 position, Vector3 normal)>();
            Mesh relief = CreateGalleryStoneRelief($"弧墙扇雕-{count:D2}", Place, false);
            AssetDatabase.CreateAsset(relief, $"{path}/Meshes/{relief.name}.asset");
            InstallGalleryStoneRelief(group, relief, stone, "壁灯上方扇雕");

            Vector3 Place(Vector2 point, float depth, int side)
            {
                if (!sections.TryGetValue(point.y, out var section))
                {
                    section = junction.Surface(direction, 2.58f + point.y * .78f);
                    sections.Add(point.y, section);
                }
                Vector3 inward = Vector3.ProjectOnPlane(section.normal, Vector3.up).normalized;
                Vector3 tangent = Vector3.Cross(Vector3.up, inward);
                return section.position - group.position - tangent * (point.x * .82f) + inward * depth * .83f;
            }
        }
        Debug.Log($"GALLERY STONE RELIEF: {count} additional panels around rounded junction walls.");
    }

    private static void InstallGalleryStoneRelief(Transform parent, Mesh relief, Material[] stone, string name)
    {
        var carved = Group(name, parent).gameObject;
        carved.AddComponent<MeshFilter>().sharedMesh = relief;
        var renderer = carved.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = stone;
        renderer.receiveShadows = true;
        renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
        GameObjectUtility.SetStaticEditorFlags(carved, StaticEditorFlags.BatchingStatic);
    }
}
