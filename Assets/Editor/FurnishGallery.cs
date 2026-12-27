using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using Object=UnityEngine.Object;
public static class FurnishGallery {
 const string dir="Assets/GalleryFurnishings/";
 const string label="沿廊家具与耶胡";
 static string Str(BinaryReader r)=>Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
 static Vector3 Vec(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
 static T Asset<T>(T obj,string name) where T:Object{
 string path=dir+name;
 T old=AssetDatabase.LoadAssetAtPath<T>(path);
 if(old){EditorUtility.CopySerialized(obj,old);EditorUtility.SetDirty(old);return old;}
 AssetDatabase.CreateAsset(obj,path);return obj;
 }
 static void Contact(Transform target,Vector3 size,Material material){
 var shade=GameObject.CreatePrimitive(PrimitiveType.Quad);
 shade.name="落地阴影";
 Object.DestroyImmediate(shade.GetComponent<Collider>());
 shade.transform.SetParent(target,false);shade.transform.localPosition=new Vector3(0,.023f,0);
 shade.transform.localRotation=Quaternion.Euler(90,0,0);
 shade.transform.localScale=new Vector3(size.x*1.69f,size.z*1.61f,1);
 var rnd=shade.GetComponent<MeshRenderer>();rnd.sharedMaterial=material;rnd.shadowCastingMode=ShadowCastingMode.Off;
 }
 public static void Install(){
 var scene=EditorSceneManager.OpenScene("Assets/Scenes/照片拱廊.unity");
 ClearHangings();var entry=Object.FindAnyObjectByType<GalleryEntry>();
 var props=new SerializedObject(entry);var list=props.FindProperty("exhibits");
 var old=GameObject.Find(label);
 for(int i=list.arraySize-1;i>=0;i--){
 var col=list.GetArrayElementAtIndex(i).objectReferenceValue as BoxCollider;
 if(!col || (old && col.transform.IsChildOf(old.transform))){list.GetArrayElementAtIndex(i).objectReferenceValue=null;list.DeleteArrayElementAtIndex(i);}
 }
 if(old)Object.DestroyImmediate(old);
 var root=new GameObject(label);
 var sh=Shader.Find("Rotunda/Gallery furnishings");
 if(!sh)throw new Exception("shader missing");
 var shade=Asset(new Material(Shader.Find("Rotunda/Horse Contact")){name="落地阴影",color=new Color(.14f,.09f,.04f,.54f)},"Contact.mat");
 var materials=new Dictionary<string,Material>();
 using(var r=new BinaryReader(File.OpenRead("Furnishings.bin"))){
 int count=r.ReadInt32();
 for(int i=0;i<count;i++){
 string name=Str(r);var go=new GameObject(name);go.transform.SetParent(root.transform,false);
 int n=r.ReadInt32();
 var points=new List<Vector3>();var norms=new List<Vector3>();var uv=new List<Vector2>();
 var indices=new List<int[]>();var mats=new List<Material>();
 for(int j=0;j<n;j++){
 string mn=Str(r),file=Str(r);var tint=Vec(r);float metal=r.ReadSingle();int mode=r.ReadInt32(),nv=r.ReadInt32();
 if(!materials.TryGetValue(mn,out var m)){
 m=new Material(sh){name=mn};m.SetVector("_Tint",new Vector4(tint.x,tint.y,tint.z,1));m.SetFloat("_Metal",metal);m.SetFloat("_Mode",mode);
 if(mode==1||mode==2){m.renderQueue=mode==1?3005:3000;m.SetInt("_Depth",0);m.SetOverrideTag("RenderType","Transparent");}
 if(file!=""){m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+file);if(!m.mainTexture)throw new Exception(file);}
 m=Asset(m,"Finish"+materials.Count.ToString("000")+".mat");materials.Add(mn,m);
 }
 mats.Add(m);int[] ids=new int[nv];
 for(int h=0;h<nv;h++){
 ids[h]=points.Count;points.Add(Vec(r));norms.Add(Vec(r));uv.Add(new Vector2(r.ReadSingle(),r.ReadSingle()));
 }
 indices.Add(ids);
 }
 var bounds=new Bounds(points[0],Vector3.zero);foreach(var pt in points)bounds.Encapsulate(pt);
 var origin=new Vector3(bounds.center.x,0,bounds.center.z);
 go.transform.position=origin;
 for(int k=0;k<points.Count;k++)points[k]-=origin;
 var mesh=new Mesh{name=name};mesh.SetVertices(points);mesh.SetNormals(norms);mesh.SetUVs(0,uv);mesh.subMeshCount=n;
 for(int j=0;j<n;j++)mesh.SetTriangles(indices[j],j);
 mesh.RecalculateBounds();
 go.AddComponent<MeshFilter>().sharedMesh=Asset(mesh,"Object"+i.ToString("00")+".asset");
 var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterials=mats.ToArray();renderer.shadowCastingMode=ShadowCastingMode.Off;
 if(name!="候检踏垫"){
 var box=go.AddComponent<BoxCollider>();box.center=bounds.center-origin;box.size=bounds.size;
 int len=list.arraySize++;list.GetArrayElementAtIndex(len).objectReferenceValue=box;
 Contact(go.transform,bounds.size,shade);
 }
 Debug.Log("FURNITURE "+name+" "+bounds);
 }
 }
 props.ApplyModifiedPropertiesWithoutUndo();
 if(list.arraySize!=16)throw new Exception("Check blockers "+list.arraySize);
 EditorUtility.SetDirty(entry);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
 Debug.Log("FURNISHED "+root.transform.childCount+" groups, "+list.arraySize+" colliders");
 }
 static bool Hidden(Vector3 p){
 float x=p.x,z=p.z,h=p.y;
 return (x<-5.41f && x>-8.15f && z>23.30f && z<24.45f && h<1.31f)
 || (x>=-5.41f && x<-2.7f && z>23.25f && z<24.42f && h<2.40f)
 || (x>2.1f && x<2.75f && z>19 && z<24.28f && h<1.30f)
 || (x< -18.09f && z>24.3f && z<29.7f && h<1.30f)
 || (z>39.7f && x>20.42f && x<24.3f && h<1.30f)
 || (x>45.1f && z>18.9f && z<21.61f && h<1.30f);
 }
 static void ClearHangings(){
 foreach(var mf in Object.FindObjectsByType<MeshFilter>()){
 if(new[]{"Art -01_+04","Art +08_+04","Art -03_+05","Art +04_+07"}.Contains(mf.name)){
 var original=mf.GetComponent<MeshRenderer>();
 if(original){original.enabled=false;EditorUtility.SetDirty(original);Debug.Log("Suppressed backing "+mf.name);}
 continue;
 }
 if(!mf.name.EndsWith("· 画框")&&!mf.name.EndsWith("· 画芯"))continue;
 string key=mf.name.Substring(mf.name.Length-2)+"-"+mf.name.Split('·')[0].Trim().Split(' ').Last();
 Mesh src=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/GalleryArt/Meshes/"+key+".asset");if(!src)continue;
 var mask=src.vertices.Select(v=>Hidden(mf.transform.TransformPoint(v))).ToArray();
 if(!mask.Any(k=>k))continue;
 var mesh=Object.Instantiate(src);mesh.name=key;
 for(int i=0;i<src.subMeshCount;i++){
 var tris=src.GetTriangles(i);var kept=new List<int>();
 for(int t=0;t<tris.Length;t+=3){
 if(mask[tris[t]]||mask[tris[t+1]]||mask[tris[t+2]])continue;
 kept.Add(tris[t]);kept.Add(tris[t+1]);kept.Add(tris[t+2]);
 }
 mesh.SetTriangles(kept,i);
 }
 mf.sharedMesh=Asset(mesh,key+".asset");EditorUtility.SetDirty(mf);
 Debug.Log("Rehung "+key);
 }
 }
 public static void Finish(){
 var scene=EditorSceneManager.OpenScene("Assets/Scenes/照片拱廊.unity");
 ClearHangings();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
 SkyLiftAuthor.Build();
 }
 public static void Run(){Install();SkyLiftAuthor.Build();}
}
