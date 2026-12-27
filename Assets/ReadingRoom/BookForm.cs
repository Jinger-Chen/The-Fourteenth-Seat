using UnityEngine;
using System.Collections.Generic;

// A single set of profiles is used at the shelf and in hand. Coordinates are in units
// of book height. The local x axis runs from the curved spine to the fore edge.
public static class BookForm {
 const float half=.34722f, bind=.0125f;
 const float paper=0, cloth=1, spine=2, board=3;
 public static Mesh Make(float h,float width,bool shelf){
  var verts=new List<Vector3>();var uv=new List<Vector2>();var faces=new List<int>();
  var surface=new List<Vector2>();
  float d=width/(2*h);
  Vector3 P(float x,float y,float z)=>h*(shelf?new Vector3(z,y,-x-half):new Vector3(x,y,z));
  void Vertex(Vector3 v,float u,float t,float part,float light){
   verts.Add(v);uv.Add(new Vector2(u,t));surface.Add(new Vector2(part,light));
  }
  void Face(Vector3 a, Vector3 b,Vector3 c,Vector3 e,float part,float shade=1,float ul=0,float ur=1){
   int k=verts.Count;
   Vertex(a,ul,0,part,shade);Vertex(b,ul,1,part,shade);
   Vertex(c,ur,1,part,shade);Vertex(e,ur,0,part,shade);
   faces.AddRange(new[]{k,k+1,k+2,k+2,k+3,k});
  }
  // Cover the sewn section with a single rounded strip. No ornament is added.
  var section=new List<Vector2>();
  float radius=Mathf.Min(shelf?.056f:.037f,d*.45f);
  for(int i=0;i<=12;i++){
   float angle=(i-6)*Mathf.PI/12f;
   float z=d*Mathf.Sin(angle);
   section.Add(new Vector2(-half+radius*(1-Mathf.Cos(angle)),z));
  }
  float fit=.5f/d;
  for(int i=1;i<section.Count;i++){
   var a=section[i-1];var b=section[i];
   float t0=.5f-b.y*fit,t1=.5f-a.y*fit;
   Face(P(b.x,-.5f,b.y),P(b.x,.5f,b.y),P(a.x,.5f,a.y),P(a.x,-.5f,a.y),spine,1,t0,t1);
   foreach(int sign in new[]{-1,1}){
    float y=sign*.5f;
    Face(P(a.x,y,a.y),P(b.x,y,b.y),P(-half+radius,y,b.y),P(-half+radius,y,a.y),cloth,.84f);
   }
  }
  // A small cloth hinge, bevelled at the fold, and two overhanging cover boards.
  float start=-half+radius, f=half;
  float[] xs={start,start+.008f,start+.015f,start+.023f,start+.033f,f-.005f,f};
  float[] lift={0,0,-.006f,-.0065f,0,0,-.004f};
  float[] tone={1,.82f,.66f,.94f,1,1.06f};
  foreach(int sign in new[]{-1,1}){
   float inner=sign*(d-bind);
   for(int i=1;i<xs.Length;i++){
    float a=xs[i-1],b=xs[i],za=sign*(d+lift[i-1]),zb=sign*(d+lift[i]);
    Face(P(a,-.5f,za),P(a,.5f,za),P(b,.5f,zb),P(b,-.5f,zb),sign<0?board:cloth,
      tone[i-1],Mathf.InverseLerp(xs[4],f,a),Mathf.InverseLerp(xs[4],f,b));
    foreach(float y in new[]{-.5f,.5f})
     Face(P(a,y,za),P(b,y,zb),P(b,y,inner),P(a,y,inner),cloth,.86f);
   }
   Face(P(f,-.5f,inner),P(f,.5f,inner),P(f,.5f,sign*(d-.004f)),P(f,-.5f,sign*(d-.004f)),cloth,.74f);
   Face(P(start,-.5f,inner),P(start,.5f,inner),P(f,.5f,inner),P(f,-.5f,inner),cloth,.58f);
  }
  // Recessed page block. The paper edge UV runs across the signatures.
  float edge=d-bind-.0004f,end=f-.017f,top=.484f;
  foreach(int side in new[]{-1,1}){
   float y=side*top;
   Face(P(start,y,-edge),P(end,y,-edge),P(end,y,edge),P(start,y,edge),paper,side<0?.53f:.94f);
   Face(P(start,y,edge),P(start,y,-edge),P(start,side*.5f,-edge),P(start,side*.5f,edge),cloth,.48f);
  }
  Face(P(end,-top,-edge),P(end,top,-edge),P(end,top,edge),P(end,-top,edge),paper,.86f);
  var mesh=new Mesh{name="Clothbound volume"};
  mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetUVs(1,surface);mesh.SetTriangles(faces,0);
  mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
 }
 // Square spine, sized to the existing book. Origin stays on the pick face.
 public static Mesh ShelfBlock(float width,float height,float depth=.16f,bool centred=false){
  var vertices=new List<Vector3>();var tris=new List<int>();
  var centre=centred?Vector3.zero:Vector3.back*(depth*.5f);
  var a=Vector3.right*(width*.5f);var b=Vector3.up*(height*.5f);var c=Vector3.forward*(depth*.5f);
  for(int i=0;i<3;i++){
   for(int side=-1;side<=1;side+=2){
    var mid=centre+side*c;var u=a*side;
    int k=vertices.Count;
    vertices.AddRange(new[]{mid-u-b,mid+u-b,mid+u+b,mid-u+b});
    tris.AddRange(new[]{k,k+1,k+2,k+2,k+3,k});
   }
   var swap=a;a=b;b=c;c=swap;
  }
  var mesh=new Mesh{name="Flush white spine"};
  mesh.SetVertices(vertices);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
  return mesh;
 }
 // Folio() stores the easel and brass as layers 3 and 4. Preserve the
 // curved leaves and boards, flatten the spread and align it to the table.
 public static Mesh OnTable(Mesh source,float angle,float scale){
  var turn=Quaternion.Euler(-angle,0,0);
  var vertices=source.vertices;var layer=source.uv2;var indices=source.triangles;
  var tris=new List<int>();
  for(int i=0;i<indices.Length;i+=3){
   if(layer[indices[i]].x>2.5f)continue;
   tris.Add(indices[i]);tris.Add(indices[i+1]);tris.Add(indices[i+2]);
  }
  for(int i=0;i<vertices.Length;i++)vertices[i]=layer[i].x>2.5f?Vector3.zero:turn*vertices[i]*scale;
  var mesh=new Mesh{name="White open volume",vertices=vertices};
  mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
  return mesh;
 }
 public static void Dress(Material m,VolumeInfo b,Texture spinePrint,Texture coverPrint){
  ColorUtility.TryParseHtmlString("#"+b.color,out var dye);
  m.color=dye;m.mainTexture=spinePrint;m.SetTexture("_Jacket",coverPrint);
 }
}
