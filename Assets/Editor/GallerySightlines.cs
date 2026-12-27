using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;

// Check the rendered triangles. Decorative shelves, portals and the frames themselves
// have no movement colliders and would be missed by a gameplay raycast.
public static class GallerySightlines {
 sealed class Surface {
  public MeshFilter source;
  public Bounds bounds;
  Vector3[] vertices; int[] indices;
  public bool Covers(Vector3 eye, Vector3[] samples, Bounds volume, bool[] blocked) {
   if(!bounds.Intersects(volume))return false;
   if(vertices==null){
    var mesh=source.sharedMesh;
    vertices=mesh.vertices; indices=mesh.triangles;
    var world=source.transform.localToWorldMatrix;
    for(int i=0;i<vertices.Length;i++)vertices[i]=world.MultiplyPoint3x4(vertices[i]);
   }
   bool hit=false;
   for(int t=0;t<indices.Length;t+=3){
    var a=vertices[indices[t]];var b=vertices[indices[t+1]];var c=vertices[indices[t+2]];
    var box=new Bounds(a,Vector3.zero);box.Encapsulate(b);box.Encapsulate(c);
    if(!box.Intersects(volume))continue;
    var u=b-a;var v=c-a;var s=eye-a;var q=Vector3.Cross(s,u);
    for(int j=0;j<samples.Length;j++){
     if(blocked[j])continue;
     var ray=samples[j]-eye;
     var p=Vector3.Cross(ray,v);float det=Vector3.Dot(u,p);
     if(Mathf.Abs(det)<1e-8f)continue;
     float x=Vector3.Dot(s,p)/det;if(x<0||x>1)continue;
     float y=Vector3.Dot(ray,q)/det;if(y<0||x+y>1)continue;
     float f=Vector3.Dot(v,q)/det;
     if(f>.001f&&f<.9999f)hit=blocked[j]=true;
    }
   }
   return hit;
  }
 }
 public static void Test(){
  EditorSceneManager.OpenScene("Assets/Scenes/照片拱廊.unity");
  Inspect();
 }
 [MenuItem("慧骃国/画廊藏书/检查各幅画的遮挡")]
 public static void Inspect(){
  var filters=Object.FindObjectsByType<MeshFilter>().Where(m=>m.sharedMesh && m.TryGetComponent<MeshRenderer>(out var r)&&r.enabled).ToArray();
  var works=filters.Where(m=>m.name.EndsWith(" · 画芯")).ToArray();
  var geometry=filters.Except(works).Select(m=>new Surface{source=m,bounds=m.GetComponent<MeshRenderer>().bounds}).ToArray();
  int total=0,covered=0,obstructed=0;
  foreach(var wall in works){
   var mesh=wall.sharedMesh;var v=mesh.vertices;
   foreach(int k in mesh.triangles.Select(i=>i/4*4).Distinct()){
    total++;
    var origin=wall.transform.TransformPoint(v[k]);
    var right=wall.transform.TransformVector(v[k+1]-v[k]);var up=wall.transform.TransformVector(v[k+3]-v[k]);
    var centre=origin+(right+up)*.5f;
    var normal=Vector3.ProjectOnPlane(Vector3.Cross(right,up),Vector3.up).normalized;
    var eye=centre+normal*1.65f;eye.y=.94f;
    var volume=new Bounds(eye,Vector3.zero);
    var samples=new Vector3[49];var blocked=new bool[49];var objects=new List<string>();
    for(int i=0;i<49;i++){
     samples[i]=centre+right*((i%7-3)*.16f)+up*((i/7-3)*.16f);
     volume.Encapsulate(samples[i]);
    }
    // A distant view can be obscured by a horse or desk. Distinguish this
    // from a wall or fitting that cuts directly into the paper.
    var near=centre+Vector3.Cross(right,up).normalized*.12f;
    volume.Encapsulate(near);
    foreach(var obj in geometry)if(obj.Covers(near,samples,volume,blocked))objects.Add(obj.source.name);
    if(objects.Count>0){
     obstructed++;
     Debug.LogWarning($"PRINT CONFLICT {wall.name} slot {k/4}: {string.Join(", ",objects.Distinct())}");
    }
    System.Array.Clear(blocked,0,blocked.Length);objects.Clear();
    foreach(var obj in geometry)if(obj.Covers(eye,samples,volume,blocked))objects.Add(obj.source.name);
    int count=blocked.Count(x=>x);
    if(count>0){
     covered++;
     Debug.Log($"OCCLUDED {wall.name} slot {k/4} at {centre:F2} samples {count}/49 by {string.Join(", ",objects.Distinct())}");
    }
   }
  }
  if(obstructed>0)throw new System.InvalidOperationException("Resolve print conflicts before building the gallery");
  Debug.Log($"SIGHTLINES {works.Length} bays, {total} prints, {obstructed} near conflicts, {covered} foreground occlusions");
 }
}
