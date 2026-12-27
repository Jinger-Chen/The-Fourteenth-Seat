using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

public static partial class ReadingRoomEditor {
 // A small sloping rest, two sections of sewn paper and a continuous printed spread.
 // Its origin is at the centre of the binding. The feet bear on the measured surface.
 static Mesh Folio(float height,float angle,out float lift) {
  var v=new List<Vector3>(); var uv=new List<Vector2>();var layer=new List<Vector2>();var tris=new List<int>();
  float s=Mathf.Sin(angle*Mathf.Deg2Rad),c=Mathf.Cos(angle*Mathf.Deg2Rad);
  float y0=.5f*s+.086f; lift=y0*height;
  Vector3 P(float x,float y,float z)=>new Vector3(-x,y*s+z*c,-y*c+z*s);
  void Add(Vector3 q,float u,float y,float surface,float shade){
   v.Add(q*height);uv.Add(new Vector2(u,y));layer.Add(new Vector2(surface,shade));
  }
  void Quad(Vector3 a,Vector3 b,Vector3 e,Vector3 d,int mat,float shade=1,float left=0,float right=1){
   int k=v.Count;
   Add(a,left,0,mat,shade);Add(b,left,1,mat,shade);
   Add(e,right,1,mat,shade);Add(d,right,0,mat,shade);
   tris.AddRange(new[]{k,k+1,k+2,k+2,k+3,k});
  }
  void Block(Vector3 mid,Vector3 dx,Vector3 dy,Vector3 dz,int mat){
   for(int n=0;n<3;n++){
    for(int side=-1;side<=1;side+=2){
     var m=mid+side*dz;
     Quad(m-dx-dy,m-dx+dy,m+dx+dy,m+dx-dy,mat);
    }
    var k=dx;dx=dy;dy=dz;dz=k;
   }
  }
  void Board(float x,float y,float z,float w,float h,float depth,int mat){
   Block(P(x,y,z),P(w*.5f,0,0),P(0,h*.5f,0),P(0,0,depth*.5f),mat);
  }
  void Beam(Vector3 a,Vector3 b,float w,float thick,int mat){
   var normal=Vector3.Cross((b-a).normalized,Vector3.right);
   Block((a+b)*.5f,Vector3.right*(w/2),(b-a)/2,normal*(thick/2),mat);
  }
  // A compact easel with a walnut base, two braces and a brass ledge.
  Block(new Vector3(0,-y0+.021f,0),Vector3.right*.285f,Vector3.up*.021f,Vector3.forward*.166f,3);
  Block(new Vector3(0,-y0+.043f,0),Vector3.right*.286f,Vector3.up*.005f,Vector3.forward*.167f,4);
  for(int i=-1;i<=1;i+=2){
   var foot=new Vector3(i*.198f,-y0+.042f,-.104f);
   Beam(foot,P(-i*.198f,.282f,-.057f),.049f,.043f,3);
   Beam(new Vector3(i*.198f,-y0+.041f,.107f),P(-i*.198f,-.444f,-.07f),.052f,.046f,3);
   Board(i*.198f,-.086f,-.059f,.048f,.83f,.052f,3);
  }
  Board(0,-.528f,.012f,1.24f,.039f,.192f,3);
  Board(0,-.528f,.112f,1.245f,.04f,.011f,4);
  Board(0,0,-.006f,1.475f,1.02f,.041f,1);
  Board(0,0,-.032f,.084f,1.023f,.034f,1);
  for(int side=-1;side<=1;side+=2){
   float Top(float a)=>.042f+.048f*(1-Mathf.Exp(-13*a))+.035f*Mathf.Sin(a*Mathf.PI*.99f)-.016f*a;
   Vector3 Leaf(float a,float y)=>P(.708f*side*a,y,Top(a));
   int n=24;
   for(int i=0;i<n;i++){
    float a=i/(float)n,b=(i+1)/(float)n;
    Quad(Leaf(a,-.484f),Leaf(a,.484f),Leaf(b,.484f),Leaf(b,-.484f),0,
         .57f+.43f*Mathf.Min(1,(a+b)*4),.5f+.5f*side*a,.5f+.5f*side*b);
    foreach(float y in new[]{-.484f,.484f})
     Quad(P(.708f*side*a,y,.012f),Leaf(a,y),Leaf(b,y),P(.708f*side*b,y,.012f),2);
   }
   Quad(P(.708f*side,-.484f,.012f),Leaf(1,-.484f),Leaf(1,.484f),P(.708f*side,.484f,.012f),2);
   Board(side*.513f,-.47f,.114f,.033f,.126f,.014f,4);
   Board(side*.513f,-.411f,.106f,.034f,.015f,.025f,4);
  }
  var mesh=new Mesh{name="Open volume"};
  mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetUVs(1,layer);mesh.SetTriangles(tris,0);
  mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
 }
 static void Place(Transform root,VolumeInfo b,string name,Vector3 at,Quaternion facing,Mesh geometry,Material mat,
                   ShelfVolume.Kind kind,int order,Vector3 visitor){
  var go=new GameObject(name);go.transform.SetParent(root,false);go.transform.SetPositionAndRotation(at,facing);
  var r=go.AddComponent<ShelfVolume>();r.bookId=b.id;r.kind=kind;r.order=order;r.visit=visitor;
  go.AddComponent<MeshFilter>().sharedMesh=Store(geometry,name+".asset");
  var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=Store(mat,name+".mat");
  renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  Debug.Log("STATION "+go.name+" "+go.transform.position.ToString("F3")+" "+renderer.bounds.size.ToString("F3"));
 }
 static void Desk(Transform parent,VolumeInfo b,Vector3 foot,float h,float angle,int i,Vector3 standing){
  Mesh book=Folio(h,angle,out float rise);
  ColorUtility.TryParseHtmlString("#"+b.color,out var dye);
  var mat=new Material(Shader.Find("Rotunda/Reading desk")){color=dye};
  mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"Resources/Exhibits/"+b.id+"_leaf.png");
  if(!mat.mainTexture)throw new Exception("Missing spread "+b.id);
  Place(parent,b,"Lectern_"+b.id,foot+Vector3.up*rise,Quaternion.LookRotation(Vector3.left),book,mat,
        ShelfVolume.Kind.Desk,i,standing);
 }
 static void LibraryDisplays(VolumeInfo[] all){
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/穹顶书库.unity");
  const string station="办公舱 · 电子阅览";
  var old=GameObject.Find(station);if(old)Object.DestroyImmediate(old);
  var parent=new GameObject(station).transform;
  var pods=Object.FindObjectsByType<MeshFilter>().Where(x=>x.name.StartsWith("办公舱 · 白金箔球形电脑")).OrderBy(x=>x.name).ToArray();
  if(pods.Length!=3)throw new Exception("Terminal count "+pods.Length);
  var visitors=new[]{new Vector3(3.60f,0,4.16f),new Vector3(-5.44f,0,1.04f),new Vector3(1.84f,0,-5.28f)};
  for(int i=0;i<3;i++){
   var pod=pods[i];var source=pod.sharedMesh;
   // Duplicate just the convex glass surface, preserving the rim, shell, knobs and original mesh.
   int glass=Array.FindIndex(pod.GetComponent<MeshRenderer>().sharedMaterials,m=>AssetDatabase.GetAssetPath(m).EndsWith("Surface-070.mat"));
   if(glass<0)throw new Exception("No computer glass in "+pod.name);
   var points=source.vertices;var raw=source.GetTriangles(glass);var selected=raw.Distinct().ToArray();
   var lookup=new Dictionary<int,int>();var p=new List<Vector3>();var uv=new List<Vector2>();
   var t=pod.transform;Vector3 center=t.TransformPoint(new Vector3(-.065f,.775f,-.327f));
   var rotation=t.rotation*Quaternion.Euler(0,180,0);
   foreach(int idx in selected){
    var v=points[idx];lookup[idx]=p.Count;
    p.Add(Quaternion.Inverse(rotation)*(t.TransformPoint(v)-center)+Vector3.forward*.0012f);
    uv.Add(new Vector2(.5f+(v.x+.065f)/.772f,.5f+(v.y-.775f)/.714f));
   }
   var mesh=new Mesh{name="Curved glass print"};mesh.SetVertices(p);mesh.SetUVs(0,uv);
   mesh.SetTriangles(raw.Select(x=>lookup[x]).ToArray(),0);mesh.RecalculateNormals();mesh.RecalculateBounds();
   var b=all[new[]{8,2,0}[i]];
   var mat=new Material(Shader.Find("Rotunda/Library monitor"));
   mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"Resources/Exhibits/"+b.id+"_crt.png");
   Place(parent,b,"Office_"+(i+1),center,rotation,mesh,mat,ShelfVolume.Kind.Screen,i,visitors[i]);
  }
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
 }
}
