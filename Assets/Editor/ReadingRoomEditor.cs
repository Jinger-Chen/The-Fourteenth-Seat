using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Object=UnityEngine.Object;
public static partial class ReadingRoomEditor {
 const string dir="Assets/ReadingRoom/";
 const string root="画廊藏书 · 可阅读";
 static T Store<T>(T a,string path) where T:Object {
  string name=dir+"Bindings/"+path;
  var prior=AssetDatabase.LoadAssetAtPath<T>(name);
  if(prior){EditorUtility.CopySerialized(a,prior);EditorUtility.SetDirty(prior);return prior;}
  AssetDatabase.CreateAsset(a,name);return a;
 }
 static void Add(Transform parent,VolumeInfo b){
  string original="Mesh-"+b.shelf.ToString("000");
  var shelf=Object.FindObjectsByType<MeshFilter>().Single(f=>f.name.StartsWith("Books ") && AssetDatabase.GetAssetPath(f.sharedMesh).EndsWith("/"+original+".asset"));
  var geo=shelf.sharedMesh;
  int a=b.axis;
  var corners=geo.vertices.Skip(b.slot*24).Take(24).Distinct().Select(v=>shelf.transform.TransformPoint(v)).OrderBy(v=>v[a]*b.side).Take(4).OrderBy(v=>v.y).ToArray();
  if(corners.Length!=4)throw new InvalidDataException(b.id);
  Vector3 low=(corners[0]+corners[1])*.5f, high=(corners[2]+corners[3])*.5f;
  Vector3 up=(high-low).normalized;
  Vector3 facing=Vector3.ProjectOnPlane((a==0?Vector3.right:Vector3.forward)*(-b.side),up).normalized;
  float h=(high-low).magnitude,w=Vector3.Distance(corners[0],corners[1]);
  if(h<.28f||h>.58f||w>.17f||w<.09f)throw new InvalidDataException(b.id+" shelf size "+w+" "+h);
  var obj=new GameObject(b.id+"  ·  "+b.title);obj.transform.SetParent(parent,false);
  obj.transform.SetPositionAndRotation((low+high)*.5f+facing*.098f,Quaternion.LookRotation(facing,up));
  obj.AddComponent<ShelfVolume>().bookId=b.id;
  var mesh=BookForm.Make(h,w+.0005f,true);mesh.name=b.id;
  obj.AddComponent<MeshFilter>().sharedMesh=Store(mesh,b.id+".asset");
  var jacket=new Material(Shader.Find("Rotunda/Plain volume")){name=b.id+"Spine"};
  Texture2D Print(string suffix)=>AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"Resources/Volumes/"+b.id+suffix+".png");
  BookForm.Dress(jacket,b,Print("_spine"),Print(""));
  obj.AddComponent<MeshRenderer>().sharedMaterial=Store(jacket,b.id+"Spine.mat");
  Debug.Log("BIND "+b.id+" "+shelf.name+" "+obj.transform.position+" "+obj.transform.forward);
 }
 [MenuItem("慧骃国/画廊藏书/按书位数据装帧")]
 public static void Install(){
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/照片拱廊.unity");
  var prior=GameObject.Find(root);if(prior)Object.DestroyImmediate(prior);
  if(!AssetDatabase.IsValidFolder(dir+"Bindings"))AssetDatabase.CreateFolder(dir.TrimEnd('/'),"Bindings");
  foreach(string path in Directory.GetFiles(dir+"Resources","*.png",SearchOption.AllDirectories)){
   var imp=(TextureImporter)AssetImporter.GetAtPath(path);
   bool spine=path.Contains("/Volumes/")||path.Contains("/Exhibits/")||path.Contains("/Folios/"),sign=path.Contains("/Signs/");
   if(imp.npotScale==TextureImporterNPOTScale.None&&imp.textureCompression==TextureImporterCompression.Uncompressed&&imp.mipmapEnabled==(spine||sign)&&(!sign||imp.alphaIsTransparency))continue;
   imp.npotScale=TextureImporterNPOTScale.None;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.mipmapEnabled=spine||sign;imp.alphaIsTransparency=sign;imp.wrapMode=TextureWrapMode.Clamp;imp.maxTextureSize=2048;imp.filterMode=spine?FilterMode.Trilinear:FilterMode.Bilinear;imp.SaveAndReimport();
  }
  var holder=new GameObject(root);
  var all=VolumeCatalog.Load().books;
  foreach(var b in all)Add(holder.transform,b);
  Desk(holder.transform,all[1],new Vector3(1.924f,1.028f,25.97f),.444f,57f,0,new Vector3(.37f,0,25.96f));
  Desk(holder.transform,all[6],new Vector3(44.484f,.950f,21.011f),.269f,48f,1,new Vector3(43.48f,0,21.14f));
  PositionReceipt();
  MountPictures();
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  LibraryDisplays(all);
 }
 public static void Build(){Install();SkyLiftAuthor.Build();}
}
