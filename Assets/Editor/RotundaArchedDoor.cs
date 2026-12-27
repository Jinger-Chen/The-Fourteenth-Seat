using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class RotundaAuthor
{
    private const int ArchSegments = 60;
    private static readonly Vector3 GalleryEntry = new Vector3(0,1.62f,1.12f);
    private static readonly Vector3 LibraryCurtainApproach = new Vector3(0,1.62f,6.20f);

    private readonly struct CircleSection
    {
        public readonly float Radius, Center;

        public CircleSection(float radius, float center)
        {
            Radius = radius;
            Center = center;
        }

        public CircleSection Inset(float depth) => new CircleSection(Radius-depth,Center);
        public float VerticalReach(float x) => Mathf.Sqrt(Mathf.Max(0,Radius*Radius-x*x));
        public Vector2[] AboveFloor(float floor)
        {
            var path = new Vector2[ArchSegments+1];
            float start = Mathf.Asin((floor-Center)/Radius);
            for (int i=0; i<path.Length; ++i)
            {
                float angle = Mathf.Lerp(start,Mathf.PI-start,i/(float)ArchSegments);
                path[i] = new Vector2(Radius*Mathf.Cos(angle),Center+Radius*Mathf.Sin(angle));
            }
            path[0].y = path[^1].y = floor;
            return path;
        }
    }

    private static void AddDoor(bool gallery, Shader toon, string path)
    {
        var root = Group(gallery ? "返回穹顶书库 · 圆拱珠帘" : "通往照片拱廊 · 北侧圆拱珠帘");
        root.position = gallery ? new Vector3(0,0,.03f) : new Vector3(0,0,7.58f);
        root.rotation = Quaternion.Euler(0,gallery ? 0 : 180,0);
        // Keep the opening concentric with the tunnel. Inset it enough for
        // the full silver circle to clear the book and frame edges in this bay.
        var outer = gallery ? new CircleSection(2.25f,1.62f) : new CircleSection(1.32f,.93f);
        float frameWidth = gallery ? .186f : .135f;
        var opening = outer.Inset(frameWidth);
        var curtainProfile = opening.Inset(.039f);

        var frame = DoorMaterial("蓝黑色门框", "272D38", .18f);
        var silver = DoorMaterial("凸起旧银条", "BAC4CA", .62f);
        var brass = DoorMaterial("香槟金细饰", "BD9A68", .47f);
        var cords = DoorMaterial("细银丝", "677C91", .4f);
        var pearl = DoorMaterial("贝母珍珠", "DAD7C7", .59f);
        var blue = DoorMaterial("烟蓝玻璃珠", "718B9C", .72f);
        var amber = DoorMaterial("浅琥珀隔珠", "BC966C", .68f);
        var recess = DoorMaterial("拱口后方阴影", "161F2A", 0);
        pearl.SetVector("_EmissionColor",new Vector4(.038f,.035f,.027f,1));
        cords.SetVector("_EmissionColor",new Vector4(.010f,.013f,.017f,1));
        if (gallery)
        {
            var closure = new CircleSection(2.61f,1.62f);
            Band("沿拱廊壳体封边", closure.AboveFloor(0), outer.Inset(.014f).AboveFloor(0),-.095f,.143f,frame);
        }

        Band("连续圆拱门框",outer.AboveFloor(.006f),opening.AboveFloor(.006f),-.100f,.143f,frame);
        Band("外圈旧银凸条",outer.Inset(.026f).AboveFloor(.014f),outer.Inset(.052f).AboveFloor(.014f),.144f,.164f,silver);
        Band("内圈香槟金细条",opening.Inset(-.031f).AboveFloor(.014f),
             opening.Inset(-.019f).AboveFloor(.014f),.144f,.161f,brass);
        float sillWidth = opening.AboveFloor(.01f)[0].x*2f+.095f;
        Box("拱门门槛",root,new Vector3(0,.014f,.012f),new Vector3(sillWidth,.026f,.32f),silver);

        var behind = opening.Inset(-.035f).AboveFloor(.024f);
        var backdrop = new List<Vector3> { new Vector3(0,opening.Center,-.21f) };
        var triangles = new List<int>();
        foreach (Vector2 position in behind)
            backdrop.Add(new Vector3(position.x,position.y,-.21f));
        for (int i=1;i<backdrop.Count;++i)
            triangles.AddRange(new[]{0,i,i+1<backdrop.Count ? i+1 : 1});
        Store("拱口内侧暗面",root,recess,backdrop,triangles);
        Band("帘后银灰弧边",opening.AboveFloor(.025f),opening.Inset(.050f).AboveFloor(.025f),-.18f,-.13f,cords);

        int count=gallery ? 45 : 27;
        float interval=gallery ? .111f : .084f;
        var strands = new Transform[count];
        for (int i=0;i<count;++i)
        {
            float across = (i/(float)(count-1)*2-1)*curtainProfile.Radius*.974f;
            float rise = curtainProfile.VerticalReach(across);
            float top = curtainProfile.Center+rise-.055f;
            float bottom = Mathf.Max(.052f,curtainProfile.Center-rise+.100f);
            float length=top-bottom;
            var strand=Group($"旧银珠串 {i+1:00}",root);
            strand.localPosition=new Vector3(across,top,.124f);
            var mesh=MakeCurtainStrand(length,interval,i,gallery);
            AssetDatabase.CreateAsset(mesh,$"{path}/Meshes/珠帘-{i+1:00}.asset");
            strand.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=strand.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=new[]{cords,pearl,blue,amber};
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=true;
            strands[i]=strand;
        }

        var connect=root.gameObject.AddComponent<LibraryDoor>();
        connect.Configure(strands,
            gallery ? GalleryEntry : LibraryCurtainApproach,
            gallery ? "穹顶书库" : "照片拱廊",
            gallery ? LibraryCurtainApproach : GalleryEntry,
            gallery ? 180 : 0,sillWidth*.5f-.19f,gallery);

        Material DoorMaterial(string name,string color,float metallic)
        {
            var mat=new Material(toon) {name=name};
            mat.SetColor("_Color",Hex(color));
            mat.SetFloat("_Surface",metallic);
            if (gallery)
                mat.SetFloat("_InteriorFill",GalleryNeutralFill);
            AssetDatabase.CreateAsset(mat,$"{path}/Materials/门-{name}.mat");
            return mat;
        }

        void Band(string name,Vector2[] outside,Vector2[] inside,float back,float front,Material material)
        {
            var vertices = new List<Vector3>(outside.Length*8);
            var faces = new List<int>(outside.Length*24);
            for (int i=0;i<outside.Length-1;++i)
            {
                int j=i+1;
                Quad(outside[i],outside[j],inside[j],inside[i],front);
                Quad(inside[i],inside[j],outside[j],outside[i],back);
                Wall(outside[j],outside[i]);
                Wall(inside[i],inside[j]);
            }
            Wall(outside[0],inside[0]);
            Wall(inside[^1],outside[^1]);
            Store(name,root,material,vertices,faces);

            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float z)
            {
                AddQuad(vertices,faces,P(a,z),P(b,z),P(c,z),P(d,z));
            }
            void Wall(Vector2 a,Vector2 b)
            {
                AddQuad(vertices,faces,P(a,back),P(b,back),P(b,front),P(a,front));
            }
        }

        void Store(string name,Transform parent,Material material,List<Vector3> vertices,List<int> indices)
        {
            var mesh = new Mesh {name=name};
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh,$"{path}/Meshes/门-{name}.asset");
            var obj=Group(name,parent).gameObject;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.receiveShadows=true;
        }
    }

    private static Mesh MakeCurtainStrand(float length,float interval,int order,bool gallery)
    {
        var points = new List<Vector3>();
        var faces = new[] { new List<int>(),new List<int>(),new List<int>(),new List<int>() };
        float thread = gallery ? .0045f : .0038f;
        for (int side=0;side<4;++side)
        {
            float a=side*Mathf.PI/2, b=(side+1)*Mathf.PI/2;
            var p=new Vector3(thread*Mathf.Cos(a),0,thread*Mathf.Sin(a));
            var q=new Vector3(thread*Mathf.Cos(b),0,thread*Mathf.Sin(b));
            AddQuad(points,faces[0],p,q,q+Vector3.down*length,p+Vector3.down*length);
        }

        int steps=Mathf.Max(2,Mathf.FloorToInt((length-.02f)/interval));
        float period=(length-.028f)/steps;
        int pattern=Mathf.Abs(order-(gallery ? 22 : 13));
        for (int i=0;i<steps;++i)
        {
            bool end=i==steps-1;
            bool collar=i==0;
            int variation=(i+pattern*3)%12;
            int slot=collar || end || variation==5 ? 3 : variation%3==1 ? 2 : 1;
            float radius=(gallery ? .033f : .025f)*(end ? 1.15f : ((variation%4)*.095f+.82f));
            float height=radius*(end ? 1.46f : slot==3 ? .67f : 1.03f);
            AddBead(i*period+.032f,radius,height,slot,i%2*Mathf.PI/8);
        }

        var mesh=new Mesh {name="独立串珠 · "+(order+1)};
        mesh.SetVertices(points);
        mesh.subMeshCount=faces.Length;
        for (int i=0;i<faces.Length;++i)
            mesh.SetTriangles(faces[i],i,false);
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();
        return mesh;

        void AddBead(float drop,float radius,float height,int slot,float turn)
        {
            var vertical = new[]{1f,.59f,-.55f,-1f};
            var profile = new[]{.33f,.94f,1f,.32f};
            Vector3 At(int level,int side)
            {
                float angle=turn+side*Mathf.PI/4;
                float width=radius*profile[level];
                return new Vector3(width*Mathf.Cos(angle),vertical[level]*height-drop,width*Mathf.Sin(angle));
            }
            for (int side=0;side<8;++side)
            {
                int next=(side+1)%8;
                for (int row=0;row<3;++row)
                    AddQuad(points,faces[slot],At(row,side),At(row,next),At(row+1,next),At(row+1,side));
                Cap(new Vector3(0,height-drop,0),At(0,next),At(0,side));
                Cap(new Vector3(0,-height-drop,0),At(3,side),At(3,next));
            }
            void Cap(Vector3 a,Vector3 b,Vector3 c)
            {
                int baseIndex=points.Count;
                points.Add(a);
                points.Add(b);
                points.Add(c);
                faces[slot].AddRange(new[]{baseIndex,baseIndex+1,baseIndex+2});
            }
        }
    }

    private static Vector3 P(Vector2 point,float depth) => new Vector3(point.x,point.y,depth);

    private static void AddQuad(List<Vector3> vertices,List<int> indices,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
    {
        int start=vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        vertices.Add(d);
        indices.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
    }
}
