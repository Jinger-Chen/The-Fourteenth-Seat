using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
public static class CheckAvenue {
 public static void Verify(){
 const string dir="Assets/HouyhnhnmAvenue";
 var outDir=Path.GetFullPath("../../outputs/暮色之城_三栋新楼");
 var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
 var src=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"/City.fbx");
 var city=(GameObject)PrefabUtility.InstantiatePrefab(src);
 var meshes=city.GetComponentsInChildren<MeshFilter>();
 var tower=meshes.OrderByDescending(m=>m.GetComponent<Renderer>().bounds.max.y).First().GetComponent<Renderer>();
 Debug.Log("CITY import "+meshes.Length+" tower "+tower.name+" "+tower.bounds+" top "+tower.bounds.max.y);
 if(meshes.Length!=714 || Mathf.Abs(tower.bounds.max.y-601.4f)>1f) throw new System.Exception("Check model dimensions");
 if(tower.bounds.center.z<0)city.transform.rotation=Quaternion.Euler(0,180,0);
 PrefabUtility.RecordPrefabInstancePropertyModifications(city.transform);
 Debug.Log("CITY facing "+tower.bounds.center+" triangles "+meshes.Sum(m=>m.sharedMesh.triangles.Length/3));
 int i=0;
 foreach(var f in new [] {"Palmette","Arcade","Corner"}){
  var model=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"/"+f+".fbx");
  var obj=PrefabUtility.InstantiatePrefab(model) as GameObject;
  var parts=obj.GetComponentsInChildren<MeshRenderer>();
  float h=parts.Max(r=>r.bounds.max.y);
  Debug.Log("MASTER "+f+" mesh count "+parts.Length+" height "+h);
  if(parts.Length!=new int[]{26,30,11}[i] || Mathf.Abs(h-new float[]{300,304,20.09f}[i])>0.02f || parts.SelectMany(r=>r.sharedMaterials).Any(m=>!m))throw new System.Exception("Bad master file "+f);
  Object.DestroyImmediate(obj); i++;
 }
  if(Mathf.Abs(tower.bounds.center.z-1222)>1 || meshes.Any(m=>m.sharedMesh.subMeshCount!=m.GetComponent<Renderer>().sharedMaterials.Length))throw new System.Exception("model transforms or materials");
 var nodes=city.GetComponentsInChildren<Transform>();
 if(nodes.Any(q=>q.name.Contains("迎面") || q.name.Contains("金翼")||q.name.Contains("编组") || q.name.Contains("列车")))throw new System.Exception("Train found");
 Debug.Log("AVENUE towers "+meshes.Count(m=>m.name.Contains("大厦"))+" street "+meshes.Count(m=>m.name.Contains("街角楼")));
 if(meshes.Count(m=>m.name.Contains("大厦"))!=6 || meshes.Count(m=>m.name.Contains("街角楼"))!=10)throw new System.Exception("Unexpected row counts");
  var cam=new GameObject("中轴全景").AddComponent<Camera>();
 cam.transform.position=new Vector3(0,100,0); cam.fieldOfView=2*Mathf.Atan(512f/1200)*Mathf.Rad2Deg;
 cam.nearClipPlane=1;cam.farClipPlane=5200;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.88f,.88f,.88f);cam.tag="MainCamera";
 RenderSettings.skybox=null;
 RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight=new Color(.67f,.67f,.67f);
 var light=new GameObject("灰模检查用光").AddComponent<Light>();light.type=LightType.Directional;light.intensity=.9f;light.transform.rotation=Quaternion.Euler(38,40,0);
 EditorSceneManager.SaveScene(scene,dir+"/CityView.unity");
 AssetDatabase.SaveAssets();
 AssetDatabase.ExportPackage(dir,Path.Combine(outDir,"城市与三栋单体.unitypackage"),ExportPackageOptions.Recurse);
 RenderTexture rt=RenderTexture.GetTemporary(1350,900,24);
 cam.targetTexture=rt;cam.aspect=1.5f;cam.Render();RenderTexture.active=rt;
 var tex=new Texture2D(1350,900,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1350,900),0,0);tex.Apply();
 File.WriteAllBytes(Path.GetFullPath("../duo/unity.png"),tex.EncodeToPNG());
 cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);
 Debug.Log("CITY VERIFIED");
 }
}
