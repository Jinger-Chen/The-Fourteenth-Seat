using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class CouncilAuthor
{
    const string Seats = "Assets/Council/Delegates/";
    const string SeatGroup = "圆桌议员";
    const string IvoryPrefab = "Assets/GalleryOpening/IvoryCourtHorse.prefab";

    #pragma warning disable CS0649
    [Serializable] class SeatPlan { public Seat[] members; }
    [Serializable] class Seat
    {
        public string label;
        public float x, z, yaw, sx, sy, sz;
        public int kind;
        public string[] colors;
    }
    #pragma warning restore CS0649

    // The imported meshes have up to 21 material slots. Store the palette address
    // per face corner instead. Each of the 53 editable pieces needs only one pass
    // and all the council members share its geometry.
    static Mesh WovenMesh(MeshRenderer r, int count)
    {
        var source = r.GetComponent<MeshFilter>().sharedMesh;
        string path=Seats+"Parts/"+r.name.Substring(11,2)+".asset";
        var mats=r.sharedMaterials;
        var pos=source.vertices;
        var nor=source.normals;
        var col=source.colors32;
        var vertex=new List<Vector3>(); var normal=new List<Vector3>();
        var ao=new List<Color32>(); var ink=new List<Vector2>();
        var indices=new List<int>();
        if (source.subMeshCount!=mats.Length || nor.Length!=pos.Length)
            throw new InvalidDataException(r.name+" has invalid attributes");
        for (int k=0;k<mats.Length;k++)
        {
            if (!mats[k].name.StartsWith("Ivory-") ||
                !int.TryParse(mats[k].name.Substring(6),out int id) || id<1 || id>count)
                throw new InvalidDataException("Unmapped swatch: "+mats[k].name);
            float spec = id>=20 && id<=25 ? 1f : id==8 || id==39 ? .68f : .025f;
            var remap=new Dictionary<int,int>();
            foreach (int j in source.GetTriangles(k))
            {
                if (!remap.TryGetValue(j, out int v))
                {
                    remap.Add(j,v=vertex.Count);
                    vertex.Add(pos[j]);normal.Add(nor[j]);
                    ao.Add(col.Length==pos.Length?col[j]:new Color32(255,255,255,255));
                    ink.Add(new Vector2((id-.5f)/64f,spec));
                }
                indices.Add(v);
            }
        }
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh) { mesh=new Mesh(); AssetDatabase.CreateAsset(mesh,path); }
        mesh.Clear(); mesh.name=r.name;
        if (vertex.Count>=65535) mesh.indexFormat=IndexFormat.UInt32;
        mesh.SetVertices(vertex); mesh.SetNormals(normal); mesh.SetColors(ao);
        mesh.SetUVs(0,ink); mesh.SetTriangles(indices,0);
        if (mesh.bounds.size!=source.bounds.size && (mesh.bounds.size-source.bounds.size).magnitude>.0005f)
            throw new InvalidDataException("Incomplete geometry "+r.name);
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static Material Livery(Seat seat,int number)
    {
        string id=Seats+"Livery-"+number.ToString("00");
        var swatch=AssetDatabase.LoadAssetAtPath<Texture2D>(id+".asset");
        if (!swatch)
        {
            swatch=new Texture2D(64,1,TextureFormat.RGBA32,false,false);
            AssetDatabase.CreateAsset(swatch,id+".asset");
        }
        swatch.filterMode=FilterMode.Point;
        swatch.wrapMode=TextureWrapMode.Clamp;
        for (int i=0;i<64;i++) swatch.SetPixel(i,0,Hex(seat.colors[Math.Min(i,seat.colors.Length-1)]));
        swatch.Apply(false);
        EditorUtility.SetDirty(swatch);
        var program=Shader.Find("Rotunda/Council Regalia");
        if (!program || ShaderUtil.ShaderHasError(program)) throw new InvalidDataException("Council shader missing");
        var m=AssetDatabase.LoadAssetAtPath<Material>(id+".mat");
        if (!m) {m=new Material(program);AssetDatabase.CreateAsset(m,id+".mat");}
        m.shader=program; m.SetTexture("_Livery",swatch);m.color=Hex(seat.colors[4]);
        EditorUtility.SetDirty(m);
        return m;
    }

    static bool HiddenPart(string label,int kind)
    {
        return ((kind==1 || kind==3) && label.Contains("内层珠帘"))
            || (kind==2 && (label.Contains("尾饰") || label.Contains("珠穗间饰")))
            || (kind==3 && label.Contains("面帘"));
    }

    static void SeatCouncil()
    {
        var src=AssetDatabase.LoadAssetAtPath<GameObject>(IvoryPrefab);
        var rows=JsonUtility.FromJson<SeatPlan>(File.ReadAllText(Seats+"Seating.json")).members;
        if (!src || rows.Length!=13) throw new InvalidDataException("Missing seats or base horse.");
        if (!AssetDatabase.IsValidFolder(Seats+"Parts")) AssetDatabase.CreateFolder(Seats.TrimEnd('/'),"Parts");
        Transform old=GameObject.Find(SeatGroup)?.transform;
        if (old) Object.DestroyImmediate(old.gameObject);
        var group=Group(SeatGroup);
        var shared=new Dictionary<string,Mesh>();
        var boxes=new List<BoxCollider>();
        int total=0;
        for (int i=0;i<rows.Length;i++)
        {
            var seat=rows[i];
            var m=Livery(seat,i+1);
            var horse=(GameObject)PrefabUtility.InstantiatePrefab(src,group);
            horse.name=$"{i+1:00} · {seat.label}";
            horse.transform.SetPositionAndRotation(new Vector3(seat.x,0,seat.z),Quaternion.Euler(0,seat.yaw,0));
            horse.transform.localScale=new Vector3(seat.sx,seat.sy,seat.sz);
            var box=horse.GetComponent<BoxCollider>();
            box.center=new Vector3(0,.94f,0);
            box.size=new Vector3(.71f,1.88f,1.97f);
            boxes.Add(box);
            PrefabUtility.RecordPrefabInstancePropertyModifications(horse);
            PrefabUtility.RecordPrefabInstancePropertyModifications(horse.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(box);
            foreach (var r in horse.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.transform.parent==horse.transform) continue;
                if (!r.name.StartsWith("Horse Part ")) throw new InvalidDataException("Unrecognized mesh "+r.name);
                if (!shared.TryGetValue(r.name,out Mesh mesh))
                {
                    mesh=WovenMesh(r,seat.colors.Length);
                    shared.Add(r.name,mesh);
                }
                var filter=r.GetComponent<MeshFilter>();
                filter.sharedMesh=mesh; r.sharedMaterials=new[]{m};
                r.shadowCastingMode=ShadowCastingMode.On;
                r.receiveShadows=true;
                r.enabled=!HiddenPart(r.name,seat.kind);
                if (r.enabled) total++;
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
        }
        if (shared.Count!=53) throw new InvalidDataException("Expected final wig and robe model");
        var walker=Object.FindAnyObjectByType<GalleryEntry>();
        walker.Configure(false,null,boxes.ToArray(),true);
        EditorUtility.SetDirty(walker);
        PlaceCouncilLights();
        AssetDatabase.SaveAssets();
        Debug.Log($"SEATING {boxes.Count} members, {shared.Count} shared meshes, {total} visible parts");
    }

    [MenuItem("慧骃国/布置十三席圆桌议员")]
    public static void InstallDelegates()
    {
        var sc=EditorSceneManager.OpenScene(HallPath);
        SeatCouncil();
        Save(sc,HallPath);
        EditorSceneManager.OpenScene(HallPath);
        var group=GameObject.Find(SeatGroup).transform;
        if (group.childCount!=13) throw new InvalidDataException("Lost seats on reload");
        var mats=new HashSet<Material>();
        foreach (Transform member in group)
        {
            var meshes=member.GetComponentsInChildren<MeshRenderer>();
            if (meshes.Length!=58 || meshes.Count(r=>r.name.EndsWith("蹄") && Mathf.Abs(r.bounds.min.y)<.008f)!=4)
                throw new InvalidDataException("Ground contact at "+member.name);
            foreach (var r in meshes.Where(x=>x.transform.parent!=member))
            {
                if (r.sharedMaterials.Length!=1 || !r.sharedMaterial || !r.sharedMaterial.GetTexture("_Livery")
                    || r.GetComponent<MeshFilter>().sharedMesh.subMeshCount!=1)
                    throw new InvalidDataException("Invalid livery on "+r.name);
                mats.Add(r.sharedMaterial);
            }
        }
        if (mats.Count!=13) throw new InvalidDataException("Unexpected palette reuse");
        Debug.Log("CHAMBER VERIFIED 13 linked members and palettes / 52 grounded hooves");
    }
}
