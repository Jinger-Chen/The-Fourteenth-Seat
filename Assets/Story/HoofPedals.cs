using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// The larger Silver front hoof at 1.125x is 161 x 200 mm at ground level.
// The rim adds about 20 mm all around. Never scale a whole prop or its legs.
internal static class HoofPedals
{
    internal const float Width = .20f, Length = .24f;

    // The lift FBX has separate, non-readable parts. Its tread plane is XY.
    // The part origins are at the chair origin, not at the centre of the pad.
    internal static void LiftSeat(Transform seat)
    {
        var parts = seat.GetComponentsInChildren<MeshFilter>();
        foreach (string name in new[] { "Forehoof rest -1", "Forehoof rest 1" })
        {
            var rim = Array.Find(parts, p => p.name == name);
            if (!rim) continue;
            var pins = Array.FindAll(parts, p => p.name.StartsWith(name + " rear hinge", StringComparison.Ordinal));
            if (pins.Length != 2) continue;
            Vector3 Centre(MeshFilter p) => p.transform.TransformPoint(p.sharedMesh.bounds.center);
            var hinge = (Centre(pins[0]) + Centre(pins[1])) * .5f;
            var size = Vector3.Scale(rim.sharedMesh.bounds.size, rim.transform.lossyScale);
            var scale = new Vector3(Width / Mathf.Abs(size.x), Length / Mathf.Abs(size.y), 1);
            foreach (var part in parts)
            {
                if (part != rim && !part.name.StartsWith(name + " ", StringComparison.Ordinal)) continue;
                var t = part.transform;
                var localHinge = t.InverseTransformPoint(hinge);
                t.localScale = Vector3.Scale(t.localScale, scale);
                t.position += hinge - t.TransformPoint(localHinge);
            }
        }
    }

    // Joined meshes contain both static hardware and moving parts. Fit only
    // the rim, tread, grip bars and hinge caps, in the prop's own tread axes.
    internal static void Fit(Mesh mesh, float scale, Action<Surface> edit)
    {
        var surface = new Surface(mesh, scale);
        edit(surface);
        mesh.vertices = surface.points;
        mesh.normals = surface.normals;
        mesh.RecalculateBounds();
    }

    internal sealed class Surface
    {
        internal readonly Vector3[] points, normals;
        readonly Mesh mesh;
        readonly float scale;
        internal Surface(Mesh mesh, float scale)
        {
            this.mesh = mesh;
            this.scale = scale;
            points = mesh.vertices;
            normals = mesh.normals;
        }
        internal IEnumerable<int> Part(int slot, Func<Vector3, bool> inside) =>
            mesh.GetTriangles(slot).Distinct().Where(i => inside(points[i]));

        // Use the hinge line for supported footrests. Free-ended pedals grow
        // out from the back edge, keeping their connecting rod in place.
        internal void Resize(IEnumerable<int> rim, IEnumerable<int> fittings, Vector3 toe, Vector3? hinge = null)
        {
            var ids = rim.ToArray();
            var across = Vector3.Cross(Vector3.up, toe);
            float X(int i) => Vector3.Dot(points[i], across);
            float Z(int i) => Vector3.Dot(points[i], toe);
            float left = ids.Min(X), right = ids.Max(X), back = ids.Min(Z), front = ids.Max(Z);
            float sx = Width / (scale * (right - left)), sz = Length / (scale * (front - back));
            float cx = (left + right) * .5f, cz = hinge.HasValue ? Vector3.Dot(hinge.Value, toe) : back;
            foreach (int i in ids.Concat(fittings).Distinct())
            {
                points[i] += across * ((X(i) - cx) * (sx - 1)) + toe * ((Z(i) - cz) * (sz - 1));
                var n = normals[i];
                normals[i] = (n + across * (Vector3.Dot(n, across) * (1 / sx - 1))
                                + toe * (Vector3.Dot(n, toe) * (1 / sz - 1))).normalized;
            }
        }

        internal void Canister()
        {
            var pad = Part(2, v => v.z < -.14f && v.y < .04f);
            var pins = Part(1, v => v.z < -.13f && v.y < .04f);
            Resize(Part(3, v => true), pad.Concat(pins), Vector3.back);
        }

        internal void Office()
        {
            // The two controls share a brass slot. Split between them,
            // leaving the transverse rails and the four wheels untouched.
            foreach (float z in new[] { .3298f, .6698f })
            {
                bool OnPedal(Vector3 v) => v.x > -.47f && v.x < -.18f && v.y > .09f &&
                    v.y < .14f && v.z > z - .21f && v.z < z + .04f;
                var pad = Part(0, v => OnPedal(v) && v.y < .124f && v.y > .093f);
                var pins = Part(1, v => OnPedal(v) && Mathf.Abs(v.z - z) < .012f && v.y > .119f);
                var rim = Part(7, OnPedal).ToArray();
                var fittings = pad.Concat(pins).ToArray();
                Resize(rim, fittings, Vector3.back, new Vector3(0, 0, z));
                // The first rail supports the low toe, the second the raised heel.
                // Seat each sloped underside on the top of the rail (y = .1615).
                float rise = z < .5f ? .0675f : .0493f;
                foreach (int i in rim.Concat(fittings)) points[i].y += rise;
            }
        }

        internal void TeaTable(bool tray)
        {
            // Tables are baked in different directions in Furnishings.bin.
            Vector3 toe = Quaternion.Euler(0, tray ? 109 : 191, 0) * Vector3.forward;
            var pad = Part(4, v => tray ? v.x > .22f && v.y < .92f : v.z < .008f && v.y < .91f);
            var pins = Part(tray ? 3 : 5, v => tray
                ? v.x > .20f && v.y > .913f && v.y < .922f
                : v.y > .901f && v.y < .914f);
            Resize(Part(6, v => v.y < .94f), pad.Concat(pins), toe);
            if (!tray) return;
            // Leave 2 cm to the edge of the round table. Slots 0–2 are
            // furniture. The tray, glasses, lever and tread move together.
            for (int slot = 3; slot <= 6; slot++)
                foreach (int i in Part(slot, v => true)) points[i] -= toe * (.06f / scale);
        }

        internal void Chair()
        {
            // Two export orders (glass first / steel first). The 4 silver
            // hinge caps lie above the crossbar and identify the chair yaw.
            int brass = mesh.GetIndexCount(4) == 1584 ? 4 : 2;
            var pins = Part(brass - 2, v => v.y > .1505f && v.y < .16f && Mathf.Abs(v.y - .1545f) > .0014f).ToArray();

            var rim = Part(brass, v => true).ToArray();
            if (pins.Length < 4 || pins.Length % 4 != 0 || rim.Length == 0)
            {
                Debug.LogWarning("Unrecognized chair hinge layout on " + mesh.name);
                return;
            }
            var firstPin = points[pins[0]];
            var axis = points[pins.OrderByDescending(i => (points[i] - firstPin).sqrMagnitude).First()] - firstPin;
            axis.y = 0;
            // The pins are circles. Use the midpoints of their bounds for
            // an exact axis even if the first vertex is off-centre.
            Vector3 Midpoint(IEnumerable<int> set)
            {
                var b = new Bounds(points[set.First()], Vector3.zero);
                foreach (int i in set) b.Encapsulate(points[i]);
                return b.center;
            }
            var lateral = axis.normalized;
            var mid = Midpoint(pins);
            var ordered = pins.OrderBy(i => Vector3.Dot(points[i] - mid, lateral)).ToArray();
            int count = ordered.Length / 4;
            var a = Midpoint(ordered.Take(count));
            var b = Midpoint(ordered.Skip(3 * count));
            lateral = (b - a).normalized;
            var toe = Vector3.Cross(lateral, Vector3.up);
            if (Vector3.Dot(toe, mid) < 0) toe = -toe;
            var pad = Part(brass - 1, v => v.y < .154f && Vector3.Dot(v - mid, toe) > 0).ToArray();
            foreach (int side in new[] { -1, 1 })
            {
                bool OnSide(int i) => Vector3.Dot(points[i] - mid, lateral) * side > 0;
                Resize(rim.Where(OnSide), pins.Concat(pad).Where(OnSide), toe, mid);
            }
        }
    }
}

public sealed partial class GalleryReader
{
    void FitGalleryPedals()
    {
        foreach (var filter in FindObjectsByType<MeshFilter>())
        {
            bool chair = filter.name.StartsWith("斑马纹扶手椅 · ", StringComparison.Ordinal);
            bool tray = filter.name == "圆几 · 左翼酒具";
            if (!chair && !tray && filter.name != "圆几 · 北环方壶") continue;
            var mesh = Instantiate(filter.sharedMesh);
            owned.Add(mesh);
            HoofPedals.Fit(mesh, filter.transform.lossyScale.x, s => {
                if (chair) s.Chair();
                else s.TeaTable(tray);
            });
            filter.sharedMesh = mesh;
        }
    }

    void FitHallPedals()
    {
        // The three identical offices can continue to share one mesh.
        Mesh office = null;
        foreach (var filter in FindObjectsByType<MeshFilter>())
        {
            if (!filter.name.StartsWith("旧银珠帘办公舱 · 展开 · ", StringComparison.Ordinal)) continue;
            if (!office)
            {
                office = Instantiate(filter.sharedMesh);
                owned.Add(office);
                HoofPedals.Fit(office, filter.transform.lossyScale.x, s => s.Office());
            }
            filter.sharedMesh = office;
        }

        // Static batching makes the individual pedal parts unreadable on Mac.
        // ExportCleaner.py preserves their original, unbatched geometry.
        using var input = new BinaryReader(File.OpenRead(CastFile("HoofControls.bytes")));
        if (input.ReadInt32() != 0x32504648) throw new InvalidDataException("Hoof controls header");
        Vector3 V() => new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
        for (int groups = input.ReadInt32(); groups > 0; groups--)
        {
            const int movingParts = 7;
            int pieces = input.ReadByte();
            var parts = new MeshRenderer[2, pieces];
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var faces = new int[pieces][];
            for (int k = 0; k < pieces; k++)
            {
                for (int j = 0; j < 2; j++)
                    parts[j,k] = GameObject.Find(input.ReadString())?.GetComponent<MeshRenderer>();
                int n = input.ReadInt32(), indexCount = input.ReadInt32(), start = vertices.Count;
                for (int i = 0; i < n; i++) { vertices.Add(V()); normals.Add(V()); }
                faces[k] = new int[indexCount];
                for (int i = 0; i < indexCount; i++) faces[k][i] = start + input.ReadUInt16();
            }
            Mesh plate = null;
            for (int j = 0; j < 2; j++)
            {
                var renderers = Enumerable.Range(0, pieces).Select(k => parts[j,k]).ToArray();
                if (renderers.Any(r => !r || !r.enabled)) continue;
                var root = renderers[0];
                if (!plate)
                {
                    plate = new Mesh { name = root.name + " · 蹄踏" };
                    owned.Add(plate);
                    plate.SetVertices(vertices);
                    plate.SetNormals(normals);
                    plate.subMeshCount = pieces;
                    for (int k = 0; k < pieces; k++) plate.SetTriangles(faces[k], k, false);
                    HoofPedals.Fit(plate, root.transform.lossyScale.x, s =>
                        s.Resize(faces[0], faces.Skip(1).Take(movingParts - 1).SelectMany(f => f), Vector3.back));
                }
                var go = new GameObject("蹄踏") { layer = root.gameObject.layer };
                go.transform.SetParent(root.transform, false);
                if (root.name.StartsWith("Hoof tray control", StringComparison.Ordinal))
                {
                    // Swing the control and its short link together around
                    // the circular tray, clearing both the shelf and its rim.
                    var centre = Vector3.forward * .0725f;
                    go.transform.localRotation = Quaternion.Euler(0, 58, 0);
                    go.transform.localPosition = centre - go.transform.localRotation * centre;
                }
                go.AddComponent<MeshFilter>().sharedMesh = plate;
                var visible = go.AddComponent<MeshRenderer>();
                visible.sharedMaterials = renderers.Select(r => r.sharedMaterial).ToArray();
                visible.shadowCastingMode = root.shadowCastingMode;
                visible.lightProbeUsage = root.lightProbeUsage;
                visible.reflectionProbeUsage = root.reflectionProbeUsage;
                foreach (var r in renderers) r.enabled = false;
            }
        }
    }
}
