using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class RotundaAuthor
{
    private const float FloorBayLength = 5.4f;
    private static readonly Vector2Int[] FloorDirections = {
        Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left
    };

    #pragma warning disable CS0649 // Fields deserialized from GalleryWalk.json.
    [Serializable]
    private sealed class GalleryFloorGrid
    {
        public int width;
        public float origin, step;
    }
    #pragma warning restore CS0649

    private static bool TryGalleryBay(string name,string prefix,out Vector2Int cell)
    {
        cell = default;
        if (!name.StartsWith(prefix,StringComparison.Ordinal))
            return false;
        string[] coordinates = name.Substring(prefix.Length).Split('_');
        if (coordinates.Length != 2 || !int.TryParse(coordinates[0],out int x) ||
            !int.TryParse(coordinates[1],out int z))
            return false;
        cell = new Vector2Int(x,z);
        return true;
    }

    private static void AddGalleryFloorDetails(RotundaGltf source,Shader toon,string path)
    {
        var cells = new HashSet<Vector2Int>();
        foreach (var node in source.ActiveNodes)
            if (TryGalleryBay(node.name,"Floor ",out Vector2Int cell))
                cells.Add(cell);

        var config = JsonUtility.FromJson<GalleryFloorGrid>(File.ReadAllText("Assets/Source/GalleryWalk.json"));
        byte[] grid = File.ReadAllBytes("Assets/Source/GalleryWalk.bytes");
        bool HasFlatFloor(Vector2 position)
        {
            int x=Mathf.RoundToInt((position.x-config.origin)/config.step);
            int z=Mathf.RoundToInt((position.y-config.origin)/config.step);
            if (x<0 || z<0 || x>=config.width || z>=config.width)
                return false;
            int offset=(z*config.width+x)*2;
            return grid[offset] == 0 && grid[offset+1] == 0;
        }

        Material Stone(string label,string color,float metal)
        {
            var mat = new Material(toon) {name=label};
            mat.SetColor("_Color",Hex(color));
            mat.SetFloat("_InteriorFill",GalleryNeutralFill);
            mat.SetFloat("_PracticalFill",0);
            mat.SetFloat("_Surface",metal);
            AssetDatabase.CreateAsset(mat,$"{path}/Materials/地面-{label}.mat");
            return mat;
        }
        var finishes = new[] {
            Stone("暖灰石材收缝","A79B88",0),
            Stone("石墨双线","6C655D",.13f),
            Stone("香槟金嵌条","BDA884",.44f),
            Stone("暖灰石罗盘","837F75",.14f),
            Stone("贝母几何嵌片","DCD1BB",.32f),
        };
        var decorations = Group("地面细节 · 石材分缝与铜镶嵌花");
        int tracedBays=0;
        foreach (Vector2Int cell in cells.OrderBy(c=>c.y).ThenBy(c=>c.x))
        {
            Vector2 center=(Vector2)cell*FloorBayLength;
            Vector2Int[] exits=FloorDirections.Where(dir=>cells.Contains(cell+dir) &&
                HasFlatFloor(center+(Vector2)dir*(FloorBayLength*.5f-.24f)) &&
                HasFlatFloor(center+(Vector2)dir*(FloorBayLength*.5f+.24f))).ToArray();
            if (exits.Length == 0)
                continue;
            var inlay = new GalleryInlay();
            if (exits.Length == 2 && exits[0] == -exits[1])
            {
                AddRails(inlay,exits[0],-2.695f,2.695f);
                AddServiceSeam(inlay,exits[0],0);
                foreach (float offset in new[]{-1.8f,1.8f})
                    Mark(inlay,exits[0],offset,.075f);
            }
            else
            {
                bool entry=cell==Vector2Int.zero;
                foreach (Vector2Int exit in exits)
                {
                    AddRails(inlay,exit,entry ? .28f : 1.54f,2.695f);
                    AddServiceSeam(inlay,exit,1.69f);
                }
                if (entry)
                {
                    Mark(inlay,Vector2.up,1.51f,.19f);
                }
                else
                {
                    AddCompass(inlay,exits);
                }
            }

            string id=$"{cell.x:+00;-00;00}_{cell.y:+00;-00;00}";
            var mesh=inlay.Create("石材铺地 "+id);
            AssetDatabase.CreateAsset(mesh,$"{path}/Meshes/Inlay-{id}.asset");
            var item=Group(mesh.name,decorations);
            item.localPosition=new Vector3(center.x,0,center.y);
            item.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var surface=item.gameObject.AddComponent<MeshRenderer>();
            surface.sharedMaterials=finishes;
            surface.shadowCastingMode=ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(item.gameObject,StaticEditorFlags.BatchingStatic);
            tracedBays++;
        }
        Debug.Log($"GALLERY MILLWORK: inlaid stone and brass in {tracedBays} bays.");
    }

    private static void AddRails(GalleryInlay mesh,Vector2 axis,float begin,float end)
    {
        foreach (float side in new[]{-1f,1f})
        {
            mesh.Strip(axis,side*1.18f,begin,end,.090f,1,.008f);
            mesh.Strip(axis,side*1.29f,begin,end,.021f,2,.008f);
            mesh.Strip(axis,side*1.42f,begin,end,.016f,0,.007f);
        }
    }

    private static void AddServiceSeam(GalleryInlay mesh,Vector2 axis,float distance)
    {
        mesh.Strip(new Vector2(-axis.y,axis.x),-distance,-1.53f,1.53f,.014f,0,.004f);
    }

    private static void Mark(GalleryInlay mesh,Vector2 axis,float distance,float radius)
    {
        Vector2 position=axis*distance;
        mesh.Diamond(position,radius,2,.009f);
        mesh.Diamond(position,radius*.69f,3,.012f);
        mesh.Diamond(position,radius*.27f,4,.016f);
    }

    private static void AddCompass(GalleryInlay mesh,Vector2Int[] exits)
    {
        mesh.Disc(.744f,1,.009f);
        mesh.Disc(.693f,2,.012f);
        mesh.Disc(.669f,3,.015f);
        foreach (Vector2 direction in FloorDirections)
        {
            var share=new Vector2(direction.y,-direction.x);
            bool open=exits.Contains(Vector2Int.RoundToInt(direction));
            mesh.Face(open ? 4 : 1,.021f,
                      direction*.07f-share*.138f,direction*.532f,direction*.07f+share*.138f);
        }
        mesh.Disc(.161f,2,.027f);
        mesh.Disc(.102f,4,.030f);
    }

    private sealed class GalleryInlay
    {
        private readonly List<Vector3> vertices=new List<Vector3>();
        private readonly List<int>[] faces=Enumerable.Range(0,5).Select(_=>new List<int>()).ToArray();

        public void Strip(Vector2 axis,float side,float start,float end,float width,int material,float height)
        {
            var cross = new Vector2(axis.y,-axis.x);
            Vector2 left=cross*(side-width*.5f),right=cross*(side+width*.5f);
            Face(material,height,left+axis*start,left+axis*end,right+axis*end,right+axis*start);
        }

        public void Disc(float radius, int material, float height)
        {
            var perimeter = new Vector2[48];
            for (int i = 0; i < perimeter.Length; i++)
            {
                float angle = -2f * Mathf.PI * i / perimeter.Length;
                perimeter[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }
            Face(material, height, perimeter);
        }

        public void Diamond(Vector2 c,float r,int material,float height) =>
            Face(material,height,c+Vector2.down*r,c+Vector2.left*r,c+Vector2.up*r,c+Vector2.right*r);

        public void Face(int material,float height,params Vector2[] polygon)
        {
            int start=vertices.Count;
            foreach(Vector2 p in polygon)
                vertices.Add(new Vector3(p.x,height,p.y));
            Vector2 a=polygon[1]-polygon[0],b=polygon[2]-polygon[0];
            bool front=a.x*b.y-a.y*b.x<0;
            for(int i=1;i<polygon.Length-1;++i)
            {
                faces[material].Add(start);
                faces[material].Add(start+(front ? i : i+1));
                faces[material].Add(start+(front ? i+1 : i));
            }
        }

        public Mesh Create(string name)
        {
            var mesh=new Mesh {name=name};
            mesh.SetVertices(vertices);
            mesh.SetNormals(Enumerable.Repeat(Vector3.up,vertices.Count).ToArray());
            mesh.subMeshCount=faces.Length;
            for(int i=0;i<faces.Length;++i)
                mesh.SetTriangles(faces[i],i,false);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
