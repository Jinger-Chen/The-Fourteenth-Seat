using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// Restore the sky globals on opening the scene without modifying saved assets.
[InitializeOnLoad]
public static class SkyLiftPreview{
 static SkyLiftPreview(){
  EditorSceneManager.sceneOpened+=(scene,mode)=>Apply(scene);
  EditorApplication.delayCall+=()=>Apply(SceneManager.GetActiveScene());
 }
 static void Apply(Scene scene){
  if(scene.name!=SkyLift.SceneName||EditorApplication.isPlayingOrWillChangePlaymode)return;
  var l=Object.FindAnyObjectByType<SkyLift>();
  if(!l)return;
  var t=l.previewHeight;
  Shader.SetGlobalVector("_CabinPivot",new Vector4(0,l.transform.position.y,0,0));
  Shader.SetGlobalVector("_Vista",SkyLift.Lighting(l.previewLook));
 }
}
[CustomEditor(typeof(SkyLift))]
public sealed class SkyLiftInspector:Editor{
 public override void OnInspectorGUI(){
  DrawDefaultInspector();
  if(Application.isPlaying)return;
  var l=(SkyLift)target;
  EditorGUILayout.Space();
  if(GUILayout.Button("按当前行程预览"))l.PlaceForEditor(l.previewHeight);
  using(new EditorGUILayout.HorizontalScope()){
   if(GUILayout.Button("流金晴光")){l.previewLook=SkyLift.CityLook.流金晴光;l.PlaceForEditor(l.previewHeight);}
   if(GUILayout.Button("墨绿中轴")){l.previewLook=SkyLift.CityLook.墨绿中轴;l.PlaceForEditor(l.previewHeight);}
   if(GUILayout.Button("蓝夜星灯")){l.previewLook=SkyLift.CityLook.蓝夜星灯;l.PlaceForEditor(l.previewHeight);}
  }
 }
}
