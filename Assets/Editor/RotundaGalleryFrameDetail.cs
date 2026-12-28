using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class RotundaAuthor
{
    // Recover the flat base plane of each print rather than estimating the
    // orientation of the picture frames from the shape of the tunnel.
    private static void AddGalleryFrameDetails(RotundaGltf source, Shader toon, string path,
                                               Dictionary<Vector2Int, RoundJunction> junctions, Transform galleryShell)
    {
        var root = Group("画框 · 银镶边与黄铜角扣");
        var pictureRoot = Group("拱廊 · 马主题画作");
        var nickel = FrameFinish("画框旧银棱边", "BBC3C8", .54f);
        var bevel = FrameFinish("画框蓝灰斜面", "A39F96", .34f);
        var recess = FrameFinish("画框内侧退台", "57534D", .13f);
        var brass = FrameFinish("画框香槟金角扣", "BBA686", .49f);
        var wood = FrameFinish("画框暖棕木基", "8E8173", .11f);
        var finishes = new[] { nickel, bevel, recess, brass, wood };
        var prints = new Material[7];
        for (int i = 0; i < prints.Length; ++i)
        {
            string texturePath = $"Assets/Source/HorseArt/{i + 1:00}.png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null)
                throw new System.IO.FileNotFoundException("Missing equestrian artwork.", texturePath);
            var print = new Material(toon) { name = $"马主题画作 {i + 1:00}", mainTexture = texture };
            print.SetFloat("_InteriorFill", GalleryNeutralFill);
            print.SetFloat("_PracticalFill", 0);
            AssetDatabase.CreateAsset(print, $"{path}/Materials/马主题画作-{i + 1:00}.mat");
            prints[i] = print;
        }

        var pictures = new List<GalleryPicture>();
        var bays = new List<(RotundaGltf.Node node, string label, bool junction, int start, int end)>();
        int roofFrames = 0;

        foreach (var node in source.ActiveNodes)
        {
            bool junction = node.name.StartsWith("Junction art ", StringComparison.Ordinal);
            if (!junction && !node.name.StartsWith("Art ", StringComparison.Ordinal))
                continue;
            string label = node.name.Substring(junction ? 13 : 4);
            var coordinates = label.Split('_');
            if (coordinates.Length != 2 || !int.TryParse(coordinates[0], out int x) ||
                !int.TryParse(coordinates[1], out int z))
                throw new InvalidOperationException("Could not locate the art bay: " + node.name);

            Vector3 aisle = new Vector3(x * 5.4f, 1.62f, z * 5.4f);
            int start = pictures.Count;
            if (junction)
            {
                if (!junctions.TryGetValue(new Vector2Int(x, z), out var bay))
                    throw new InvalidOperationException("Missing curved wall for: " + node.name);
                foreach (Vector2Int wall in bay.Walls)
                {
                    Vector2 side = new Vector2(-wall.y, wall.x);
                    foreach (float shift in new[] { -.61f, -.28f, .28f, .61f })
                    foreach (float height in new[] { .91f, 1.93f, 2.91f })
                    {
                        Vector2 ray = ((Vector2)wall + shift * side).normalized;
                        var surface = bay.Surface(ray, height);
                        Vector3 horizontal = Vector3.Cross(Vector3.up, surface.normal).normalized;
                        Vector3 vertical = Vector3.Cross(surface.normal, horizontal);
                        AddPortrait(surface.position + surface.normal * .078f,
                            horizontal, vertical, surface.normal, .221f, .322f);
                    }
                }
            }
            else
            {
                var (pictureMesh, slots) = source.ReadMesh(node.mesh);
                var vertices = pictureMesh.vertices;
                var roofTurns = new List<RoofFrameTurn>();
                for (int slot = 0; slot < slots.Length; ++slot)
                {
                    string material = source.Materials[slots[slot]].name;
                    if (!material.StartsWith("Print ", StringComparison.Ordinal) ||
                        !material.EndsWith(" / 0", StringComparison.Ordinal))
                        continue;
                    int[] faces = pictureMesh.GetIndices(slot);
                    if (faces.Length % 6 != 0)
                        throw new InvalidOperationException("Artwork is not composed of quads: " + node.name);
                    var cornerIds = new int[4];
                    for (int i = 0; i + 5 < faces.Length; i += 6)
                    {
                        int found = 0;
                        for (int j = 0; j < 6 && found <= 4; ++j)
                        {
                            int index = faces[i + j];
                            if (Array.IndexOf(cornerIds, index, 0, found) >= 0)
                                continue;
                            if (found < cornerIds.Length)
                                cornerIds[found] = index;
                            ++found;
                        }

                        if (found != 4)
                            throw new InvalidOperationException("Could not recover an artwork quad: " + node.name);
                        Vector3 a = vertices[cornerIds[0]];
                        Vector3 b = vertices[cornerIds[1]];
                        Vector3 c = vertices[cornerIds[2]];
                        Vector3 d = vertices[cornerIds[3]];
                        Vector3 edge1 = b - a, edge2 = c - a, edge3 = d - a;
                        if (edge1.sqrMagnitude > edge2.sqrMagnitude)
                            (edge1, edge2) = (edge2, edge1);
                        if (edge2.sqrMagnitude > edge3.sqrMagnitude)
                            (edge2, edge3) = (edge3, edge2);
                        if (edge1.sqrMagnitude > edge2.sqrMagnitude)
                            (edge1, edge2) = (edge2, edge1);
                        if (Mathf.Abs(edge1.magnitude - .47f) > .005f || Mathf.Abs(edge2.magnitude - .71f) > .005f)
                            throw new InvalidOperationException("Unexpected artwork aperture: " + node.name);

                        Vector3 center = (a + b + c + d) * .25f;
                        Vector3 horizontal = edge1.normalized, vertical = edge2.normalized;
                        bool onRoof = Mathf.Abs(vertical.y) <= .01f;
                        float up = onRoof ? -Vector3.Dot(vertical, Vector3.right + Vector3.forward) : vertical.y;
                        if (up < 0)
                            vertical = -vertical;
                        Vector3 normal = Vector3.Cross(horizontal, vertical).normalized;
                        if (Vector3.Dot(normal, aisle - center) < 0)
                        {
                            horizontal = -horizontal;
                            normal = -normal;
                        }
                        float halfWidth = edge1.magnitude * .5f, halfHeight = edge2.magnitude * .5f;
                        if (onRoof)
                        {
                            roofTurns.Add(new RoofFrameTurn(center, horizontal, vertical, normal, halfWidth, halfHeight));
                            (horizontal, vertical) = (vertical, -horizontal);
                        }
                        AddPortrait(center, horizontal, vertical, normal, halfWidth, halfHeight);
                    }
                }
                UnityEngine.Object.DestroyImmediate(pictureMesh);
                if (roofTurns.Count > 0)
                {
                    Mesh originalFrames = galleryShell.Find(node.name).GetComponent<MeshFilter>().sharedMesh;
                    TurnRoofBacking(originalFrames, roofTurns);
                    roofFrames += roofTurns.Count;
                }
            }

            if (pictures.Count > start)
                bays.Add((node, label, junction, start, pictures.Count));

            void AddPortrait(Vector3 center, Vector3 right, Vector3 up, Vector3 normal, float width, float height)
            {
                pictures.Add(new GalleryPicture(center, right, up, normal, width, height));
            }
        }

        if (pictures.Count == 0)
            throw new InvalidOperationException("Could not recover the original art-frame dimensions.");
        int[] artwork = AssignGalleryArt(pictures, prints.Length);
        int mounted = 0;
        foreach (var (node, label, junction, start, end) in bays)
        {
            bool addTrim = label != "+00_+00";
            var picturePoints = new List<Vector3>();
            var pictureUv = new List<Vector2>();
            var pictureFaces = Enumerable.Range(0, prints.Length).Select(_ => new List<int>()).ToArray();
            var bandPoints = new List<Vector3>();
            var bandFaces = Enumerable.Range(0, finishes.Length).Select(_ => new List<int>()).ToArray();
            for (int i = start; i < end; ++i)
            {
                GalleryPicture picture = pictures[i];
                Vector3 center = picture.Center;
                Vector3 halfWidth = picture.Right * picture.Width, halfHeight = picture.Up * picture.Height;
                PearlArch.AddQuad(picturePoints, pictureFaces[artwork[i]], center - halfWidth - halfHeight,
                    center + halfWidth - halfHeight, center + halfWidth + halfHeight, center - halfWidth + halfHeight);
                // The profile's right vector points left when viewed from the aisle.
                pictureUv.AddRange(new[] { Vector2.right, Vector2.zero, Vector2.up, Vector2.one });
                if (addTrim)
                {
                    AddPhotoMount(bandPoints, bandFaces, center, picture.Right, picture.Up,
                        picture.Normal, picture.Width, picture.Height, junction);
                    mounted++;
                }
            }

            StoreDetail(pictureRoot, "画芯", picturePoints, pictureFaces, prints, pictureUv);
            if (addTrim)
                StoreDetail(root, "画框", bandPoints, bandFaces, finishes);

            void StoreDetail(Transform parent, string detail, List<Vector3> points, List<int>[] indices,
                             Material[] materials, List<Vector2> uvs = null)
            {
                var mesh = new Mesh
                {
                    name = detail + " " + label,
                    indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16
                };
                mesh.SetVertices(points);
                if (uvs != null)
                    mesh.SetUVs(0, uvs);
                mesh.subMeshCount = indices.Length;
                for (int i = 0; i < indices.Length; ++i)
                    mesh.SetTriangles(indices[i], i, false);
                mesh.RecalculateBounds();
                mesh.RecalculateNormals();
                AssetDatabase.CreateAsset(mesh, $"{path}/Meshes/{detail}-{label}.asset");
                var item = Group(node.name + " · " + detail, parent).gameObject;
                RotundaGltf.ApplyTransform(node, item.transform);
                item.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = item.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = true;
                // Preserve the texture slots on each picture mesh. The trim can
                // use static batching independently of the artwork.
                if (uvs == null)
                    GameObjectUtility.SetStaticEditorFlags(item, StaticEditorFlags.BatchingStatic);
            }
        }

        Debug.Log($"GALLERY ARTWORK {pictures.Count} prints across {pictureRoot.childCount} bays, {prints.Length} artworks; {mounted} frames with raised liners; {roofFrames} roof frames turned 90 degrees.");

        Material FrameFinish(string name, string color, float metallic)
        {
            var material = new Material(toon) { name = name };
            material.SetColor("_Color", Hex(color));
            material.SetFloat("_Surface", metallic);
            material.SetFloat("_InteriorFill", GalleryNeutralFill);
            material.SetFloat("_PracticalFill", 0);
            AssetDatabase.CreateAsset(material, $"{path}/Materials/{name}.mat");
            return material;
        }
    }

    private readonly struct GalleryPicture
    {
        public readonly Vector3 Center, Right, Up, Normal;
        public readonly float Width, Height;

        public GalleryPicture(Vector3 center, Vector3 right, Vector3 up, Vector3 normal, float width, float height)
        {
            (Center, Right, Up, Normal, Width, Height) = (center, right, up, normal, width, height);
        }
    }

    private static int[] AssignGalleryArt(List<GalleryPicture> pictures, int artworkCount)
    {
        // The gallery GLB stores the picture centers in scene coordinates.
        // Include neighbors on the next bay and the next arch facet.
        const float minSeparation = 1.65f;
        int count = pictures.Count;
        var neighbors = Enumerable.Range(0, count).Select(_ => new List<int>()).ToArray();
        for (int a = 0; a < count; ++a)
        for (int b = a + 1; b < count; ++b)
        {
            if ((pictures[a].Center - pictures[b].Center).sqrMagnitude > minSeparation * minSeparation)
                continue;
            neighbors[a].Add(b);
            neighbors[b].Add(a);
        }

        var assigned = Enumerable.Repeat(-1, count).ToArray();
        var forbidden = new int[count];
        var forbiddenCount = new int[count];
        var useCount = new int[artworkCount];
        for (int step = 0; step < count; ++step)
        {
            // Prioritize pictures with the fewest remaining choices, then use the
            // least frequent portrait available for that picture.
            int next = -1;
            for (int i = 0; i < count; ++i)
            {
                if (assigned[i] >= 0)
                    continue;
                if (next < 0 || forbiddenCount[i] > forbiddenCount[next] ||
                    (forbiddenCount[i] == forbiddenCount[next] && neighbors[i].Count > neighbors[next].Count))
                    next = i;
            }
            int choice = -1;
            for (int i = 0; i < artworkCount; ++i)
                if ((forbidden[next] & (1 << i)) == 0 && (choice < 0 || useCount[i] < useCount[choice]))
                    choice = i;
            if (choice < 0)
                throw new InvalidOperationException($"Insufficient artwork choices near {pictures[next].Center}.");

            assigned[next] = choice;
            useCount[choice]++;
            int choiceBit = 1 << choice;
            foreach (int other in neighbors[next])
            {
                if ((forbidden[other] & choiceBit) != 0)
                    continue;
                forbidden[other] |= choiceBit;
                forbiddenCount[other]++;
            }
        }

        int checkedPairs = 0;
        for (int a = 0; a < count; ++a)
        foreach (int b in neighbors[a])
        {
            if (a >= b)
                continue;
            if (assigned[a] == assigned[b])
                throw new InvalidOperationException("Neighboring frames share an illustration.");
            checkedPairs++;
        }

        Debug.Log($"GALLERY ARRANGEMENT: {checkedPairs} neighboring pairs checked; " +
                  $"no repeats within {minSeparation} m. Copies per artwork: {string.Join(", ", useCount)}.");
        return assigned;
    }

    private readonly struct RoofFrameTurn
    {
        public readonly Vector3 Center, Right, Up, Normal;
        private readonly float width, height;

        public RoofFrameTurn(Vector3 center, Vector3 right, Vector3 up, Vector3 normal,
                             float halfWidth, float halfHeight)
        {
            (Center, Right, Up, Normal) = (center, right, up, normal);
            // The original frame extends 65 mm beyond the print on all four sides.
            (width, height) = (halfWidth + .066f, halfHeight + .066f);
        }

        public bool Contains(Vector3 offset) =>
            Mathf.Abs(Vector3.Dot(offset, Right)) <= width &&
            Mathf.Abs(Vector3.Dot(offset, Up)) <= height &&
            Mathf.Abs(Vector3.Dot(offset, Normal)) <= .049f;

        public Vector3 Rotate(Vector3 delta) =>
            Up * Vector3.Dot(delta, Right) - Right * Vector3.Dot(delta, Up) +
            Normal * Vector3.Dot(delta, Normal);
    }

    private static void TurnRoofBacking(Mesh wood, List<RoofFrameTurn> turns)
    {
        Vector3[] vertices = wood.vertices, normals = wood.normals;
        int[] owners = new int[vertices.Length];
        for (int i = 0; i < vertices.Length; ++i)
        for (int frame = 0; frame < turns.Count; ++frame)
        {
            RoofFrameTurn turn = turns[frame];
            Vector3 offset = vertices[i] - turn.Center;
            if (!turn.Contains(offset))
                continue;
            owners[i] = frame + 1;
            vertices[i] = turn.Center + turn.Rotate(offset);
            normals[i] = turn.Rotate(normals[i]);
            break;
        }

        var faceCounts = new int[turns.Count];
        for (int slot = 0; slot < wood.subMeshCount; ++slot)
        {
            int[] indices = wood.GetIndices(slot);
            for (int i = 0; i < indices.Length; i += 3)
            {
                int owner = owners[indices[i]];
                if (owner != owners[indices[i + 1]] || owner != owners[indices[i + 2]])
                    throw new InvalidOperationException($"A ceiling frame in {wood.name} has a split face.");
                if (owner > 0)
                    ++faceCounts[owner - 1];
            }
        }
        foreach (int count in faceCounts)
            if (count != 48)
                throw new InvalidOperationException($"Expected 48 triangles per ceiling frame in {wood.name}, found {count}.");
        wood.SetVertices(vertices);
        wood.SetNormals(normals);
        wood.RecalculateBounds();
        EditorUtility.SetDirty(wood);
    }

    private static void AddPhotoMount(List<Vector3> points, List<int>[] faces, Vector3 center,
                                      Vector3 right, Vector3 up, Vector3 front, float halfWidth, float halfHeight, bool addBacking)
    {
        Vector3 At(Vector2 p, float depth) => center + right * p.x + up * p.y + front * depth;
        Vector2[] Profile(float margin)
        {
            float w = halfWidth + margin, h = halfHeight + margin;
            const float cut = .011f;
            return new[]
            {
                new Vector2(-w + cut,-h), new Vector2(w - cut,-h), new Vector2(w,-h + cut),
                new Vector2(w,h - cut), new Vector2(w - cut,h), new Vector2(-w + cut,h),
                new Vector2(-w,h - cut), new Vector2(-w,-h + cut)
            };
        }

        // The original wooden face is .047m proud of the artwork. Keep the new
        // trim over the outer wood and in the inset margin, clear of the print.
        Vector2[] outer = Profile(.036f), ridge = Profile(.026f);
        Vector2[] inner = Profile(.012f), edge = Profile(.003f);
        if (addBacking)
        {
            Vector2[] backing = Profile(.060f);
            Ring(backing, backing, -.120f, .042f, 4);
            Ring(backing, Profile(.027f), .042f, .038f, 4);
        }
        Ring(outer, ridge, .049f, .059f, 0);
        Ring(ridge, inner, .059f, .023f, 1);
        Ring(inner, edge, .023f, .010f, 2);

        for (int sx = -1; sx <= 1; sx += 2)
        for (int sy = -1; sy <= 1; sy += 2)
        {
            Vector2 p = new Vector2(sx * (halfWidth + .040f), sy * (halfHeight + .040f));
            const float radius = .021f;
            Vector2[] cap = { p + Vector2.down * radius, p + Vector2.right * radius,
                              p + Vector2.up * radius, p + Vector2.left * radius };
            Vector3 peak = At(p, .074f);
            for (int i = 0; i < cap.Length; ++i)
            {
                int first = points.Count;
                points.Add(At(cap[i], .053f));
                points.Add(At(cap[(i + 1) % cap.Length], .053f));
                points.Add(peak);
                faces[3].AddRange(new[] { first, first + 1, first + 2 });
            }
        }

        void Ring(Vector2[] outside, Vector2[] inside, float depthOut, float depthIn, int material)
        {
            for (int i = 0; i < outside.Length; ++i)
            {
                int j = (i + 1) % outside.Length;
                PearlArch.AddQuad(points, faces[material], At(outside[i], depthOut), At(outside[j], depthOut),
                        At(inside[j], depthIn), At(inside[i], depthIn));
            }
        }
    }
}
