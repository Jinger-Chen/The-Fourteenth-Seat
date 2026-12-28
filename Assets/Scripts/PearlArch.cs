using System.Collections.Generic;
using UnityEngine;

// The two ends of one doorway have the same profile, bead pattern and sill.
// Only the surround connecting the arch to the tunnel depends on the room.
public static class PearlArch
{
    const int ArchSegments=60;
    public const int Count=27;
    static readonly CircleSection Outer=new CircleSection(1.32f,.93f);
    static readonly CircleSection Opening=Outer.Inset(.135f);
    public static float SillWidth=>Opening.AboveFloor(.01f)[0].x*2f+.095f;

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

    public static void Frame(bool gallery,Material frame,Material silver,Material brass,Material recess,Material cords,
                             System.Action<string,Mesh,Material> emit)
    {
        var outer=Outer;
        var opening=Opening;
        if (gallery)
        {
            var closure = new CircleSection(2.61f,1.62f);
            Band("沿拱廊壳体封边", closure.AboveFloor(0), outer.Inset(.014f).AboveFloor(0),-.095f,.143f,frame);
        }

        Band("连续圆拱门框",outer.AboveFloor(.006f),opening.AboveFloor(.006f),-.100f,.143f,frame);
        Band("外圈旧银凸条",outer.Inset(.026f).AboveFloor(.014f),outer.Inset(.052f).AboveFloor(.014f),.144f,.164f,silver);
        Band("内圈香槟金细条",opening.Inset(-.031f).AboveFloor(.014f),
             opening.Inset(-.019f).AboveFloor(.014f),.144f,.161f,brass);

        var behind = opening.Inset(-.035f).AboveFloor(.024f);
        var backdrop = new List<Vector3> { new Vector3(0,opening.Center,-.21f) };
        var triangles = new List<int>();
        foreach (Vector2 position in behind)
            backdrop.Add(new Vector3(position.x,position.y,-.21f));
        for (int i=1;i<backdrop.Count;++i)
            triangles.AddRange(new[]{0,i,i+1<backdrop.Count ? i+1 : 1});
        Store("拱口内侧暗面",recess,backdrop,triangles);
        Band("帘后银灰弧边",opening.AboveFloor(.025f),opening.Inset(.050f).AboveFloor(.025f),-.18f,-.13f,cords);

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
            Store(name,material,vertices,faces);

            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float z)
            {
                AddQuad(vertices,faces,P(a,z),P(b,z),P(c,z),P(d,z));
            }
            void Wall(Vector2 a,Vector2 b)
            {
                AddQuad(vertices,faces,P(a,back),P(b,back),P(b,front),P(a,front));
            }
        }

        void Store(string name,Material material,List<Vector3> vertices,List<int> indices)
        {
            var mesh = new Mesh {name=name};
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            emit(name,mesh,material);
        }
    }

    public static Mesh Strand(int i,out Vector3 position)
    {
        var curtainProfile=Opening.Inset(.039f);
        float across=(i/(float)(Count-1)*2-1)*curtainProfile.Radius*.974f;
        float rise=curtainProfile.VerticalReach(across);
        float top=curtainProfile.Center+rise-.055f;
        float bottom=Mathf.Max(.052f,curtainProfile.Center-rise+.100f);
        position=new Vector3(across,top,.124f);
        return MakeCurtainStrand(top-bottom,.078f,i);
    }

    private static Mesh MakeCurtainStrand(float length,float interval,int order)
    {
        var points = new List<Vector3>();
        var faces = new[] { new List<int>(),new List<int>() };
        float thread = .0038f;
        for (int side=0;side<4;++side)
        {
            float a=side*Mathf.PI/2, b=(side+1)*Mathf.PI/2;
            var p=new Vector3(thread*Mathf.Cos(a),0,thread*Mathf.Sin(a));
            var q=new Vector3(thread*Mathf.Cos(b),0,thread*Mathf.Sin(b));
            AddQuad(points,faces[0],p,q,q+Vector3.down*length,p+Vector3.down*length);
        }

        // Treat the pearls as objects of unequal height. The residual cord
        // is divided irregularly, leaving the pendant above the original sill.
        var rng=new System.Random(731+order*73);
        int steps=Mathf.Max(3,Mathf.RoundToInt(length/interval));
        var cuts=new (float radius,float halfHeight,int tone,float gap)[steps];
        float free=length,weight=1;
        for(int i=0;i<steps;i++){
            bool end=i==steps-1;
            int pick=rng.Next(100);
            float r=end?.031f:pick<24?.013f:pick<42?.019f:pick<71?.025f:.031f;
            if(i>0&&r==cuts[i-1].radius&&!end)r=r>.023f?.016f:.029f;
            float h=end?.042f:r*(.87f+.28f*(float)rng.NextDouble());
            float gap=.4f+(float)rng.NextDouble();
            if(r<.015f)gap*=.48f;
            int tone=PearlFinish.Shade(rng.Next(100));
            if(i>0&&cuts[i-1].tone!=0)tone=0;
            cuts[i]=(r,h,tone,gap);
            free-=2*h;
            weight+=gap;
        }
        float drop=0;
        var tintStart=new List<(int index,int row)>();
        for(int i=0;i<steps;i++){
            var cut=cuts[i];
            drop+=free*cut.gap/weight+cut.halfHeight;
            tintStart.Add((points.Count,cut.tone));
            AddBead(drop,cut.radius,cut.halfHeight,(float)rng.NextDouble()*Mathf.PI/4);
            drop+=cut.halfHeight;
        }

        var mesh=new Mesh {name="独立串珠 · "+(order+1)};
        mesh.SetVertices(points);
        mesh.subMeshCount=faces.Length;
        for (int i=0;i<faces.Length;++i)
            mesh.SetTriangles(faces[i],i,false);
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();
        var uv=new Vector2[points.Count];
        var normals=mesh.normals;
        for(int i=0;i<tintStart.Count;i++){
            int end=i+1<tintStart.Count?tintStart[i+1].index:points.Count;
            for(int v=tintStart[i].index;v<end;v++)uv[v]=PearlFinish.Facet(normals[v],tintStart[i].row);
        }
        mesh.uv=uv;
        return mesh;

        void AddBead(float drop,float radius,float height,float turn)
        {
            var vertical = new[]{1f,.58f,-.07f,-.64f,-1f};
            var profile = new[]{.33f,.86f,1f,.83f,.32f};
            Vector3 At(int level,int side)
            {
                float angle=turn+side*Mathf.PI/4;
                float width=radius*profile[level];
                return new Vector3(width*Mathf.Cos(angle),vertical[level]*height-drop,width*Mathf.Sin(angle));
            }
            for (int side=0;side<8;++side)
            {
                int next=(side+1)%8;
                for (int row=0;row<vertical.Length-1;++row)
                    AddQuad(points,faces[1],At(row,side),At(row,next),At(row+1,next),At(row+1,side));
                Cap(new Vector3(0,height-drop,0),At(0,next),At(0,side));
                Cap(new Vector3(0,-height-drop,0),At(4,side),At(4,next));
            }
            void Cap(Vector3 a,Vector3 b,Vector3 c)
            {
                int baseIndex=points.Count;
                points.Add(a);
                points.Add(b);
                points.Add(c);
                faces[1].AddRange(new[]{baseIndex,baseIndex+1,baseIndex+2});
            }
        }
    }

    private static Vector3 P(Vector2 point,float depth) => new Vector3(point.x,point.y,depth);

    public static void AddQuad(List<Vector3> vertices,List<int> indices,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
    {
        int start=vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        vertices.Add(d);
        indices.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
    }
}
