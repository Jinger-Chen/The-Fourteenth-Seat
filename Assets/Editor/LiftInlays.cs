using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public static partial class SkyLiftAuthor {
 static readonly Mesh[] inlays=new Mesh[LiftWriting.Signs.Length];
 // One solid inlay for each character. Mitred joints keep the original open cuts readable.
 static Mesh Engrave(int index){
  var verts=new List<Vector3>();
  var tris=new List<int>();
  void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
   int n=verts.Count;
   verts.Add(a);verts.Add(b);verts.Add(c);verts.Add(d);
   tris.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
  }
  Vector3 Point(Vector2 p)=>new Vector3(p.x-6,8-p.y,0)/16;
  var depth=Vector3.forward*.056f;
  foreach(var stroke in LiftWriting.Signs[index]){
   Vector3 prevA=default,prevB=default;
   for(int i=0;i<stroke.Length;i++){
    var p=Point(stroke[i]);
    var s=i==0?Point(stroke[1])-p:p-Point(stroke[i-1]);
    var t=i==stroke.Length-1?s:Point(stroke[i+1])-p;
    var bisector=(s.normalized+t.normalized).normalized;
    var delta=Vector3.Cross(Vector3.forward,bisector)*(.054f/Max(.55f,Vector3.Dot(bisector,s.normalized)));
    var a=p+delta;var b=p-delta;
    if(i==0)Face(a,b,b+depth,a+depth);
    else{
     Face(prevA,a,b,prevB);
     Face(prevB+depth,b+depth,a+depth,prevA+depth);
     Face(prevA,prevA+depth,a+depth,a);
     Face(prevB,b,b+depth,prevB+depth);
    }
    if(i==stroke.Length-1)Face(b,a,a+depth,b+depth);
    prevA=a;prevB=b;
   }
  }
  return Model("慧骃字形-"+LiftWriting.Names[index],verts.ToArray(),tris.ToArray());
 }
 static MeshRenderer Inscription(Transform holder,int index,float x,float y,float z,float size,Material finish){
  var sign=Place(holder,inlays[index],finish,"慧骃字形 · "+LiftWriting.Names[index],y,0);
  sign.localPosition=new Vector3(x,y,z);
  sign.localScale=Vector3.one*size;
  return sign.GetComponent<MeshRenderer>();
 }
}
