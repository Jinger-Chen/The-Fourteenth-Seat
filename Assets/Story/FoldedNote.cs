using UnityEngine;
using System.Collections.Generic;

public sealed partial class GalleryReader
{
    // In actor space the thumb lies on the +X side of the fold. Hold the
    // short edge between the pads, leaving the index free when pointing.
    static readonly Vector3 PaperGrip=new Vector3(-.405f,1.478f,.155f);
    static Vector3 PinchPaper(Vector3 p,bool pointing){
        if(p.z<.12f)return p;
        if(p.x<-.424f&&p.y>1.51f){
            // Fold the extended index down towards the other knuckles.
            if(pointing)return p;
            p+=new Vector3(.038f,-.027f,.023f);
        }else if(p.x>-.4f&&p.y>1.46f&&p.y<1.502f&&p.z<.16f){
            float thumb=Mathf.InverseLerp(.131f,.151f,p.z);
            p.z+=.034f*thumb;
            p.x=Mathf.Lerp(p.x,-.395f+(p.x+.384f)*.52f,thumb);
        }
        if(p.z>.15f&&p.x<-.4f){
            float tip=Mathf.InverseLerp(.15f,.175f,p.z);
            p.x=Mathf.Lerp(p.x,-.416f+(p.x+.413f)*.45f,tip);
        }
        return p;
    }

    Transform FoldedNote(Transform actor,string label){
        // A compressed fold at the held edge, then two shallow creases.
        // Each panel has its own normal, including the reverse and thin edges.
        var vertices=new List<Vector3>();
        var indices=new List<int>();
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
            int n=vertices.Count;
            vertices.AddRange(new[]{a,b,c,d});
            indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        Vector3[] edge={
            Vector3.zero,new Vector3(0,0,.048f),new Vector3(-.009f,.004f,.108f),
            new Vector3(-.006f,.005f,.120f),new Vector3(-.024f,.011f,.211f)};
        var high=Vector3.up*.116f;
        var low=Vector3.down*.042f;
        var skin=Vector3.right*.0013f;
        for(int i=1;i<edge.Length;i++){
            var a=edge[i-1];var b=edge[i];
            Quad(a+low+skin,a+high+skin,b+high+skin,b+low+skin);
            Quad(a+low-skin,b+low-skin,b+high-skin,a+high-skin);
            Quad(a+high-skin,b+high-skin,b+high+skin,a+high+skin);
            Quad(a+low-skin,a+low+skin,b+low+skin,b+low-skin);
        }
        var end=edge[edge.Length-1];
        Quad(low-skin,high-skin,high+skin,low+skin);
        Quad(end+low-skin,end+low+skin,end+high+skin,end+high-skin);
        var mesh=new Mesh{name=label};owned.Add(mesh);
        mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
        var obj=new GameObject(label);
        obj.transform.SetParent(actor,false);obj.transform.localPosition=PaperGrip;
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=BookCloth();
        return obj.transform;
    }
}
