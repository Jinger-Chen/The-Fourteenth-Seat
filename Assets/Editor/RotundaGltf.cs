using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

// Reads the geometry-only GLB source shipped in Assets/Source. The Blender
// export uses one buffer, indexed triangles, material colors and flat nodes.
internal sealed class RotundaGltf
{
    [Serializable] private sealed class Document
    {
        public Accessor[] accessors;
        public View[] bufferViews;
        public Surface[] materials;
        public GltfMesh[] meshes;
        public Node[] nodes;
        public GltfScene[] scenes;
        public int scene;
    }

    [Serializable] private sealed class Accessor
    {
        public int bufferView, byteOffset, count, componentType;
        public string type;
    }

    [Serializable] private sealed class View
    {
        public int buffer, byteOffset, byteStride;
    }

    [Serializable] internal sealed class Pbr
    {
        public float[] baseColorFactor;
    }

    [Serializable] internal sealed class Surface
    {
        public string name;
        public Pbr pbrMetallicRoughness;
        public float[] emissiveFactor;
    }

    [Serializable] private sealed class GltfMesh
    {
        public string name;
        public Primitive[] primitives;
    }

    [Serializable] private sealed class Primitive
    {
        public Attributes attributes;
        public int indices, material;
    }

    [Serializable] private sealed class Attributes
    {
        public int POSITION, NORMAL, COLOR_0;
    }

    [Serializable] internal sealed class Node
    {
        public string name;
        public int mesh;
        public float[] translation, rotation, scale;
    }

    [Serializable] private sealed class GltfScene
    {
        public int[] nodes;
    }

    private readonly byte[] data;
    private readonly Document document;
    private readonly int binaryStart;

    internal RotundaGltf(string source)
    {
        data = File.ReadAllBytes(source);
        if (U32(0) != 0x46546C67 || U32(4) != 2 || U32(8) != data.Length)
            throw new InvalidDataException("The scene source is not a complete GLB 2 asset.");
        if (U32(16) != 0x4E4F534A)
            throw new InvalidDataException("GLB JSON chunk missing.");
        int jsonLength = checked((int) U32(12));
        document = JsonUtility.FromJson<Document>(Encoding.UTF8.GetString(data, 20, jsonLength));
        binaryStart = 28 + jsonLength;
        if (U32(binaryStart - 4) != 0x004E4942 || document.nodes == null || document.meshes == null)
            throw new InvalidDataException("GLB mesh buffer missing.");
    }

    internal Surface[] Materials => document.materials;
    internal int MeshCount => document.meshes.Length;
    internal IEnumerable<Node> ActiveNodes => document.scenes[document.scene].nodes.Select(i => document.nodes[i]);

    internal (Mesh mesh, int[] materials) ReadMesh(int index, Func<Surface, bool> include = null)
    {
        var source = document.meshes[index];
        var positions = new List<Vector3>();
        var normals = new List<Vector3>();
        var colors = new List<Color>();
        var faces = new List<int[]>(source.primitives.Length);
        var materials = new List<int>(source.primitives.Length);
        foreach (var part in source.primitives)
        {
            if (include != null && !include(Materials[part.material]))
                continue;

            int offset = positions.Count;
            ReadVectors(part.attributes.POSITION, positions);
            ReadVectors(part.attributes.NORMAL, normals);
            if (positions.Count != normals.Count)
                throw new InvalidDataException(source.name + " has mismatched normal and position buffers.");
            if (part.attributes.COLOR_0 > 0)
            {
                var (color, start, stride) = Open(part.attributes.COLOR_0, 16);
                if (color.componentType != 5126 || color.type != "VEC4" || color.count != positions.Count - offset)
                    throw new InvalidDataException("Expected float RGBA sky colors.");
                for (int n = 0; n < color.count; ++n, start += stride)
                    colors.Add(new Color(BitConverter.ToSingle(data, start), BitConverter.ToSingle(data, start + 4),
                        BitConverter.ToSingle(data, start + 8), BitConverter.ToSingle(data, start + 12)));
            }
            faces.Add(ReadIndices(part.indices, offset));
            materials.Add(part.material);
        }

        var mesh = new Mesh { name = source.name, indexFormat = positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.SetVertices(positions);
        mesh.SetNormals(normals);
        if (colors.Count == positions.Count && colors.Count > 0) mesh.SetColors(colors);
        mesh.subMeshCount = faces.Count;
        for (int i = 0; i < faces.Count; ++i)
            mesh.SetIndices(faces[i], MeshTopology.Triangles, i, false);
        mesh.RecalculateBounds();
        return (mesh, materials.ToArray());
    }

    internal static void ApplyTransform(Node source, Transform target)
    {
        var t = source.translation;
        var r = source.rotation;
        var s = source.scale;
        if (t != null && t.Length == 3)
            target.localPosition = new Vector3(t[0], t[1], -t[2]);
        if (r != null && r.Length == 4)
            target.localRotation = new Quaternion(-r[0], -r[1], r[2], r[3]);
        if (s != null && s.Length == 3)
            target.localScale = new Vector3(s[0], s[1], s[2]);
    }

    private uint U32(int offset) => BitConverter.ToUInt32(data, offset);

    private (Accessor accessor, int start, int stride) Open(int index, int elementSize)
    {
        var accessor = document.accessors[index];
        var view = document.bufferViews[accessor.bufferView];
        if (view.buffer != 0)
            throw new InvalidDataException("Scene export must use a single binary buffer.");
        return (accessor, binaryStart + view.byteOffset + accessor.byteOffset,
                view.byteStride > 0 ? view.byteStride : elementSize);
    }

    private void ReadVectors(int index, List<Vector3> into)
    {
        var (a, start, stride) = Open(index, 12);
        if (a.type != "VEC3" || a.componentType != 5126)
            throw new InvalidDataException("Expected a VEC3 float buffer.");
        for (int n = 0; n < a.count; ++n, start += stride)
            into.Add(new Vector3(BitConverter.ToSingle(data, start), BitConverter.ToSingle(data, start + 4),
                                 -BitConverter.ToSingle(data, start + 8)));
    }

    private int[] ReadIndices(int index, int vertexOffset)
    {
        int type = document.accessors[index].componentType;
        int size = type == 5123 ? 2 : type == 5125 ? 4 : 0;
        var (a, start, stride) = Open(index, size);
        if (size == 0 || a.count % 3 != 0)
            throw new InvalidDataException("Expected unsigned triangle indices.");
        int[] result = new int[a.count];
        for (int n = 0; n < a.count; ++n, start += stride)
            result[n] = vertexOffset + (size == 2 ? BitConverter.ToUInt16(data, start) : checked((int)U32(start)));
        // Reflecting through Z reverses winding.
        for (int n = 0; n < result.Length; n += 3)
            (result[n+1], result[n+2]) = (result[n+2], result[n+1]);
        return result;
    }
}
