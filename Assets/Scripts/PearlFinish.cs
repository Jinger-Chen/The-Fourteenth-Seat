using System.Collections.Generic;
using UnityEngine;

// All curtains share one texture. U selects the nacre reflection on a facet,
// V selects the body colour of the whole bead, independent of the camera.
internal static class PearlFinish
{
    // The shell stays white at grazing angles. Only the brightness of the
    // polished facets changes. Silver wire and hardware use the pod metal.
    static readonly Color[] tints={Color.white,new Color(.052f,.405f,.221f)};
    internal static Texture2D MakeRamp(){
        float[] sheen={.80f,.86f,.78f,.95f,.91f,1f,.88f,.97f};
        var map=new Texture2D(sheen.Length,tints.Length,TextureFormat.RGBA32,false,true){
            name="贝母光泽",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var pixels=new Color[sheen.Length*tints.Length];
        for(int row=0;row<tints.Length;row++)
            for(int i=0;i<sheen.Length;i++){
                var color=sheen[i]*tints[row];
                color.a=1;
                pixels[row*sheen.Length+i]=color;
            }
        map.SetPixels(pixels);
        map.Apply(false,true);
        return map;
    }
    internal static Vector2 Facet(Vector3 n,int row)=>
        new Vector2(.5f+.44f*n.y+.21f*n.x,(row+.5f)/tints.Length);
    internal static int Shade(int pick)=>pick<17?1:0;

    // The portable GLB stores white shell and jade separately. Fold them back
    // into one draw in Unity without depending on the order of the colours.
    internal static void Gate(Mesh mesh,Material[] slots){
        var uv=new Vector2[mesh.vertexCount];
        var normals=mesh.normals;
        var beads=new List<int>();
        for(int i=1;i<slots.Length;i++){
            int row=slots[i].name=="Jade"?1:0;
            int[] ix=mesh.GetTriangles(i);
            foreach(int v in ix)uv[v]=Facet(normals[v],row);
            beads.AddRange(ix);
        }
        mesh.subMeshCount=2;
        mesh.SetTriangles(beads,1);
        mesh.uv=uv;
    }

    // Pod curtains are baked into the office. Join vertices split at flat
    // edges by position, then resize each bead about its own string.
    internal static void Office(Mesh mesh,Material[] slots,Material pearl){
        var points=mesh.vertices;
        var normals=mesh.normals;
        var uv=mesh.uv;
        if(uv.Length==0)uv=new Vector2[points.Length];
        var roots=new int[points.Length];
        var painted=new bool[points.Length];
        var weld=new Dictionary<Vector3,int>();
        int Root(int v){
            while(roots[v]!=v){roots[v]=roots[roots[v]];v=roots[v];}
            return v;
        }
        var random=new System.Random(1729);
        for(int i=0;i<slots.Length;i++){
            if(slots[i]!=pearl)continue;
            var ix=mesh.GetTriangles(i);
            weld.Clear();
            foreach(var v in ix){
                if(!weld.TryGetValue(points[v],out var first)){first=v;weld.Add(points[v],v);}
                roots[v]=first;
            }
            for(int k=0;k<ix.Length;k+=3){
                int a=Root(ix[k]);
                roots[Root(ix[k+1])]=a;
                roots[Root(ix[k+2])]=a;
            }
            var groups=new Dictionary<int,List<int>>();
            foreach(int v in ix){
                int root=Root(v);
                if(!groups.TryGetValue(root,out var group))groups[root]=group=new List<int>();
                group.Add(v);
            }
            foreach(var group in groups.Values){
                var bounds=new Bounds(points[group[0]],Vector3.zero);
                foreach(int v in group)bounds.Encapsulate(points[v]);
                // The six-sided beads have 36 triangles. Skip rails, knots,
                // pendants and other fittings in the same material slots.
                if(group.Count!=108){
                    foreach(int v in group)uv[v]=Facet(normals[v],0);
                    continue;
                }
                int tone=Shade(random.Next(100));
                Vector3 c=bounds.center;
                float diameter=bounds.size.y;
                bool spacer=diameter<.01f;
                float width=spacer?.84f:random.Next(5) switch {0=>.60f,1=>.81f,2=>1.22f,_=>1f};
                // Keep room for the original tiny spacers on 11 mm centres.
                float height=spacer?width:Mathf.Min(width,.015f/diameter);
                var scale=new Vector3(width,height,width);
                // Neighbouring beads move together. Taper the offset at the fixings.
                float phase=Mathf.Sin(c.x*58+c.z*37);
                float edge=Mathf.Clamp01((1.503f-c.y)*16)*Mathf.Clamp01((c.y-.122f)*16);
                c.y+=edge*.004f*phase*Mathf.Sin((c.y-.10f)*15);
                foreach(int v in group){
                    if(painted[v])continue;
                    painted[v]=true;
                    points[v]=c+Vector3.Scale(points[v]-bounds.center,scale);
                    var n=normals[v];
                    normals[v]=new Vector3(n.x/width,n.y/height,n.z/width).normalized;
                    uv[v]=Facet(normals[v],tone);
                }
            }
        }
        mesh.vertices=points;
        mesh.normals=normals;
        mesh.uv=uv;
        mesh.RecalculateBounds();
    }
}
