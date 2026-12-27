using UnityEngine;
using System.Collections.Generic;

// In local coordinates +x is the right leaf, +y the head and -z faces the reader.
// The profile is sampled all the way from the sewn joint out to the cut edge.
internal static class OpenVolume {
 const int Steps=48;
 const float W=.689f, H=.485f;
 static float Stock(float t)=>.044f+.064f*t-.018f*Mathf.Sin(t*Mathf.PI);
 static float Face(float t)=>Stock(t)-.077f-.092f*(1-Mathf.Exp(-t*13))-.012f*Mathf.Sin(t*Mathf.PI);
 internal static Mesh Make(){
  var xyz=new List<Vector3>();var tex=new List<Vector2>();var part=new List<Vector2>();var tri=new List<int>();
  void Point(Vector3 v,float u,float y,float kind,float tone) {
   xyz.Add(v);tex.Add(new Vector2(u,y));part.Add(new Vector2(kind,tone));
  }
  void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int k,float tone=1,float start=0,float end=1){
   int n=xyz.Count;
   Point(a,start,0,k,tone);Point(b,start,1,k,tone);Point(c,end,1,k,tone);Point(d,end,0,k,tone);
   tri.AddRange(new[]{n,n+1,n+2,n+2,n+3,n});
  }
  for(int side=-1;side<=1;side+=2){
   Vector3 Board(float t,float y,float z)=>new Vector3(side*.714f*t,y,.046f+.064f*t+z);
   // Wrapped boards and two bevels along the outside edge.
   float[] bx={0,.981f,.996f,1,1,.995f,0},bz={0,0,0,.005f,.024f,.029f,.029f};
   float[] shade={1,.94f,1.28f,.76f,.74f,.65f};
   for(int i=0;i<shade.Length;i++){
    Quad(Board(bx[i],-.505f,bz[i]),Board(bx[i],.505f,bz[i]),Board(bx[i+1],.505f,bz[i+1]),Board(bx[i+1],-.505f,bz[i+1]),2,shade[i]);
   }
   foreach(float y in new[]{-.505f,.505f})
    Quad(Board(0,y,0),Board(0,y,.029f),Board(1,y,.029f),Board(1,y,0),2,.79f);
   for(int i=0;i<Steps;i++){
    float a=i/(float)Steps,b=(i+1)/(float)Steps;
    // Four thin signatures fan outward above a thicker page block.
    float[] layers={0,.034f,.073f,.125f,1};
    Vector3 Sheet(float t,int layer,float edge,float y){
     float z=Mathf.Lerp(Face(t),Stock(t),layers[layer]);
     return new Vector3(side*t*(W+edge*.0026f),y*(H+edge*.00165f),z);
    }
    for(int k=0;k<4;k++){
     Quad(Sheet(a,k,k,-1),Sheet(a,k,k,1),Sheet(b,k,k,1),Sheet(b,k,k,-1),
       k==0?0:3,1-.06f*k,.5f+side*a*.5f,.5f+side*b*.5f);
     foreach(int y in new[]{-1,1})
      Quad(Sheet(a,k,k,y),Sheet(a,k+1,k,y),Sheet(b,k+1,k,y),Sheet(b,k,k,y),1,y<0?.85f:1);
     if(i==Steps-1)Quad(Sheet(b,k,k,-1),Sheet(b,k+1,k,-1),Sheet(b,k+1,k,1),Sheet(b,k,k,1),1,.96f);
    }
   }
  }
  // A short silk register folded between the signatures, with a cut tail.
  Vector3 Ribbon(float t,float x)=>new Vector3(.126f+.026f*x+.028f*t,-.46f-.142f*t+.019f*t*(1-Mathf.Abs(x)),.019f-.022f*t*t);
  for(int i=0;i<2;i++)
   Quad(Ribbon(1,i-1),Ribbon(0,i-1),Ribbon(0,i),Ribbon(1,i),4,i==0?1:.77f);
  var mesh=new Mesh{name="Open volume · sewn sections"};
  mesh.SetVertices(xyz);mesh.SetUVs(0,tex);mesh.SetUVs(1,part);mesh.SetTriangles(tri,0);
  mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
 }
 // Bend a separate recto/verso sheet around the binding. The fixed pages below it
 // show the old left and new right sheet until the turn has finished.
 internal sealed class Leaf {
  public readonly Mesh mesh=new Mesh{name="Leaf · recto and verso"};
  readonly Vector3[] xyz=new Vector3[2*(Steps+1)];
  public Leaf(){
   var uv=new Vector2[xyz.Length];var part=new Vector2[xyz.Length];var ids=new int[6*Steps];
   for(int i=0;i<=Steps;i++){
    int n=i*2;
    uv[n]=new Vector2(i/(float)Steps,0);uv[n+1]=new Vector2(uv[n].x,1);
    part[n]=part[n+1]=new Vector2(5,1);
    if(i==Steps)break;
    int j=i*6;
    ids[j]=n;ids[j+1]=n+1;ids[j+2]=n+2;ids[j+3]=n+2;ids[j+4]=n+1;ids[j+5]=n+3;
   }
   mesh.MarkDynamic();mesh.vertices=xyz;mesh.uv=uv;mesh.uv2=part;mesh.triangles=ids;
  }
  public void Set(float p){
   float theta=p*Mathf.PI,arc=Mathf.Sin(theta);
   for(int i=0;i<=Steps;i++){
    float a=i/(float)Steps;
    for(int j=0;j<2;j++){
     float bend=theta+arc*((.5f-a)*.92f+.095f*(j-.5f));
     float depth=Mathf.Lerp(Face(a),Face(0),arc);
     xyz[2*i+j]=new Vector3(W*a*Mathf.Cos(bend),(j*2-1)*H,depth-W*a*Mathf.Sin(bend)-.0015f);
    }
   }
   mesh.vertices=xyz;mesh.RecalculateNormals();mesh.RecalculateBounds();
  }
 }
}
