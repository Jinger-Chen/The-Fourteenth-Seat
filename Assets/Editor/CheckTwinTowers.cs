using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
public static class CheckTwinTowers {
 public static void Verify(){
 const string dir="Assets/HouyhnhnmTwinTowers";
 var outDir=Path.GetFullPath("../../outputs/暮色之城_近景双塔");
 var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
 var src=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"/TwinTowers.fbx");
 var city=(GameObject)PrefabUtility.InstantiatePrefab(src);
 var meshes=city.GetComponentsInChildren<MeshFilter>();
 var central=meshes.OrderByDescending(m=>m.GetComponent<Renderer>().bounds.max.y).First().GetComponent<Renderer>();
 Debug.Log("TWIN import "+meshes.Length+" tower "+central.name+" "+central.bounds+" top "+central.bounds.max.y);
 if(meshes.Length!=752 || Mathf.Abs(central.bounds.max.y-601.4f)>1f) throw new System.Exception("Check model dimensions");
 if(central.bounds.center.z<0) city.transform.rotation=Quaternion.Euler(0,180,0);
 PrefabUtility.RecordPrefabInstancePropertyModifications(city.transform);
 if(Mathf.Abs(central.bounds.center.z-1222)>1 || meshes.Any(m=>m.sharedMesh.subMeshCount!=m.GetComponent<Renderer>().sharedMaterials.Length))throw new System.Exception("Model transforms or materials");
 if(meshes.Any(q=>q.name.Contains("金翼")||q.name.Contains("列车")||q.name.Contains("日冕双厦")))throw new System.Exception("Unexpected mesh");
 foreach (var side in new[]{"东塔","西塔"}){
  var parts=meshes.Where(m=>m.name.StartsWith(side)).Select(m=>m.GetComponent<MeshRenderer>()).ToArray();
  Debug.Log("TWIN "+side+" "+parts.Length+" parts");
  if(parts.Length!=26 || parts.SelectMany(r=>r.sharedMaterials).Any(m=>!m))throw new System.Exception("Bad meshes "+side);
  var b=parts[0].bounds;
  foreach(var r in parts){b.Encapsulate(r.bounds);}
  Debug.Log("TWIN "+side+" "+b+" top "+b.max.y);
  if(Mathf.Abs(b.max.y-208.9f)>.03f || Mathf.Abs(Mathf.Abs(b.center.x)-88.15f)>.25f || Mathf.Abs(b.center.z-210.95f)>.4f)throw new System.Exception("Bad position "+side);
 }
 var cam=new GameObject("中轴全景").AddComponent<Camera>();
 cam.transform.position=new Vector3(0,100,0);
 cam.usePhysicalProperties=true;cam.sensorSize=new Vector2(36,24);cam.focalLength=25.8f;
 cam.lensShift=new Vector2(0,.0945f);cam.gateFit=Camera.GateFitMode.Overscan;
 cam.nearClipPlane=1;cam.farClipPlane=5200;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.88f,.88f,.88f);cam.tag="MainCamera";
 RenderSettings.skybox=null;
 RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.67f,.67f,.67f);
 var light=new GameObject("灰模检查用光").AddComponent<Light>();light.type=LightType.Directional;light.intensity=.9f;light.transform.rotation=Quaternion.Euler(38,40,0);
 if(!EditorSceneManager.SaveScene(scene,dir+"/TwinTowers.unity"))throw new System.Exception("Save failed");
 AssetDatabase.SaveAssets();
 AssetDatabase.ExportPackage(dir,Path.Combine(outDir,"近景双塔_灰模.unitypackage"),ExportPackageOptions.Recurse);
 RenderTexture rt=RenderTexture.GetTemporary(1440,960,24);
 cam.targetTexture=rt;cam.aspect=1.5f;cam.Render();RenderTexture.active=rt;
 var tex=new Texture2D(1440,960,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1440,960),0,0);tex.Apply();
 File.WriteAllBytes(Path.GetFullPath("../pair/unity.png"),tex.EncodeToPNG());
 cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);
 Debug.Log("TWIN VERIFIED");
 }
}
