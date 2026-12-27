using System.Collections.Generic;
using UnityEngine;

public sealed partial class GalleryReader
{
    // A turned boss, keyed bore, six spokes and sixteen tooth positions.
    // Radius and face depth are in metres. The broken sector is at eleven o'clock.
    static Mesh TransmissionGear(){
        const int count=16*12;
        var points=new List<Vector3>();
        var triangles=new List<int>();
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
            int k=points.Count;
            points.Add(a);points.Add(b);points.Add(c);points.Add(d);
            triangles.Add(k);triangles.Add(k+1);triangles.Add(k+2);
            triangles.Add(k);triangles.Add(k+2);triangles.Add(k+3);
        }
        float[] tooth={.174f,.174f,.178f,.196f,.211f,.215f,.215f,.215f,.211f,.196f,.178f,.174f};
        float[] fracture={.174f,.173f,.172f,.177f,.175f,.170f,.172f,.166f,.168f,.171f,.170f,.174f};
        Vector3[] Section(int i){
            i%=count;
            float a=2*Mathf.PI*(i+6)/count;
            float r=tooth[i%12];
            if(i/12==1)r=fracture[i%12];
            if(i/12==2)r=Mathf.Min(r,.184f+.0013f*(i%12));
            float bore=i>=38&&i<=46?.043f:.0325f;
            // Radius at each end of a window curls back towards the spoke.
            int edge=16-Mathf.Abs(i%32-16);
            float fillet=edge<=5?.012f:edge==6?.005f:edge==7?.002f:0;
            float u=.073f+fillet,v=.135f-fillet;
            Vector3 P(float radius,float depth)=>new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,depth);
            return new[]{
                P(bore,.040f),P(bore+.004f,.044f),P(.055f,.044f),P(.06f,.039f),
                P(.06f,.022f),P(.067f,.015f),P(u,.015f),P(v,.015f),P(.141f,.015f),
                P(.146f,.021f),P(.146f,.027f),P(.15f,.031f),
                P(.155f,.031f),P(.157f,.029f),P(.159f,.031f),
                P(r-.004f,.031f),P(r,.027f)
            };
        }
        Vector3 Back(Vector3 v)=>new Vector3(v.x,v.y,-v.z);
        var p=Section(0);
        for(int i=0;i<count;i++){
            var q=Section(i+1);
            bool window=i%32>=5&&i%32<27;
            int last=p.Length-1;
            for(int j=0;j<last;j++){
                if(j==6&&window)continue;
                Quad(p[j],p[j+1],q[j+1],q[j]);
                Quad(Back(p[j]),Back(q[j]),Back(q[j+1]),Back(p[j+1]));
            }
            Quad(p[0],q[0],Back(q[0]),Back(p[0]));
            Quad(p[last],Back(p[last]),Back(q[last]),q[last]);
            if(window){
                Quad(p[6],Back(p[6]),Back(q[6]),q[6]);
                Quad(p[7],q[7],Back(q[7]),Back(p[7]));
                if(i%32==5)Quad(p[6],p[7],Back(p[7]),Back(p[6]));
                if(i%32==26)Quad(q[6],Back(q[6]),Back(q[7]),q[7]);
            }
            p=q;
        }
        var m=new Mesh{name="缺齿传动轮"};
        m.SetVertices(points);m.SetTriangles(triangles,0);m.RecalculateNormals();
        return m;
    }
    void DamagedGear(VisitPoint p){
        var root=Group(p.label,new Vector3(p.x,0,p.z),18);
        displays.Add(p.key,root.gameObject);
        var wheel=new GameObject("缺齿传动轮");
        var t=wheel.transform;t.SetParent(root,false);
        t.localRotation=Quaternion.Euler(-25,0,11.25f);
        var mesh=TransmissionGear();owned.Add(mesh);
        Vector3 foot=Vector3.zero;
        foreach(var v in mesh.vertices){
            Vector3 w=t.localRotation*v;
            if(w.y<foot.y)foot=w;
        }
        p.y=-foot.y;t.localPosition=Vector3.up*p.y;
        wheel.AddComponent<MeshFilter>().sharedMesh=mesh;
        wheel.AddComponent<MeshRenderer>().sharedMaterial=BookCloth();
        FloorShade(root,new Vector3(0,0,foot.z),.46f,.18f);
        FloorShade(root,new Vector3(0,0,foot.z),.26f,.072f);
    }
}
