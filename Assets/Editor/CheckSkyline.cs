using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
public static class CheckSkyline {
 public static void Verify(){
 const string dir="Assets/HouyhnhnmSkyline";
 var outDir=Path.GetFullPath("../../outputs/暮色之城_群楼版");
 var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
 var src=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"/City.fbx");
 var city=(GameObject)PrefabUtility.InstantiatePrefab(src);
 var meshes=city.GetComponentsInChildren<MeshFilter>();
 var tower=meshes.OrderByDescending(m=>m.GetComponent<Renderer>().bounds.max.y).First().GetComponent<Renderer>();
 Debug.Log("CITY import "+meshes.Length+" tower "+tower.name+" "+tower.bounds+" top "+tower.bounds.max.y);
 if(meshes.Length!=708 || Mathf.Abs(tower.bounds.max.y-601.4f)>1f) throw new System.Exception("Check model dimensions");
 if(tower.bounds.center.z<0)city.transform.rotation=Quaternion.Euler(0,180,0);
 PrefabUtility.RecordPrefabInstancePropertyModifications(city.transform);
 Debug.Log("CITY facing "+tower.bounds.center+" triangles "+meshes.Sum(m=>m.sharedMesh.triangles.Length/3));
 var src2=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"/DawnTower.fbx");
 var single=src2.GetComponentsInChildren<MeshFilter>();
 int tris=single.Sum(m=>m.sharedMesh.triangles.Length/3);
 var mats=src2.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).Distinct().ToArray();
 Debug.Log("DAWN meshes "+single.Length+" tris "+tris+" materials "+mats.Length);
 if(single.Length!=55 || tris!=72672 || mats.Any(m=>!m) || mats.Length!=10)throw new System.Exception("Check standalone");
 if(Mathf.Abs(tower.bounds.center.z-1222)>1 || meshes.Any(m=>m.sharedMesh.subMeshCount!=m.GetComponent<Renderer>().sharedMaterials.Length))throw new System.Exception("model transforms or materials");
 var nodes=city.GetComponentsInChildren<Transform>();
 if(nodes.Any(q=>q.name.Contains("迎面") || q.name.Contains("金翼")||q.name.Contains("编组") || q.name.Contains("列车")))throw new System.Exception("Train found");
 var rows=meshes.Count(q=>q.name.Contains(" · 针塔") || q.name.Contains(" · 阶冠 ") || q.name.Contains(" · 平冠") || q.name.Contains(" · 短尖顶"));
 Debug.Log("SKYLINE buildings "+rows+" tracks "+meshes.Count(q=>q.name.Contains("双轨与桥墩")));
 if(rows!=38 || meshes.Count(q=>q.name.Contains("双轨与桥墩"))!=2)throw new System.Exception("Unexpected groups");
 var cam=new GameObject("中轴全景").AddComponent<Camera>();
 cam.transform.position=new Vector3(0,100,0); cam.fieldOfView=2*Mathf.Atan(512f/1200)*Mathf.Rad2Deg;
 cam.nearClipPlane=1;cam.farClipPlane=5200;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.88f,.88f,.88f);cam.tag="MainCamera";
 RenderSettings.skybox=null;
 RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight=new Color(.67f,.67f,.67f);
 var light=new GameObject("灰模检查用光").AddComponent<Light>();light.type=LightType.Directional;light.intensity=.9f;light.transform.rotation=Quaternion.Euler(38,40,0);
 EditorSceneManager.SaveScene(scene,dir+"/CityView.unity");
 AssetDatabase.SaveAssets();
 AssetDatabase.ExportPackage(dir,Path.Combine(outDir,"慧骃国_城市外景_群楼版.unitypackage"),ExportPackageOptions.Recurse);
 RenderTexture rt=RenderTexture.GetTemporary(1350,900,24);
 cam.targetTexture=rt;cam.aspect=1.5f;cam.Render();RenderTexture.active=rt;
 var tex=new Texture2D(1350,900,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1350,900),0,0);tex.Apply();
 File.WriteAllBytes(Path.GetFullPath("../spire/skyline.png"),tex.EncodeToPNG());
 cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);
 Debug.Log("CITY VERIFIED");
 }
}
