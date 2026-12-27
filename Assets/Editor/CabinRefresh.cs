using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static partial class SkyLiftAuthor {
 [MenuItem("慧骃国/观景电梯/仅更新轿厢")]
 public static void RefreshCabin(){
  var scene=EditorSceneManager.OpenScene(Lift);
  var ride=Object.FindAnyObjectByType<SkyLift>();
  Transform cabin=ride.transform;
  int Meshes()=>ride.GetComponentsInChildren<MeshRenderer>(true).Length;
  int Solids()=>ride.GetComponentsInChildren<BoxCollider>(true).Length;
  int CityCount()=>ride.roots.Sum(q=>q.GetComponentsInChildren<MeshRenderer>(true).Length);
  var cam=ride.view;
  int before=Meshes(), solids=Solids(), city=CityCount();
  foreach(var child in cabin.Cast<Transform>().ToArray())
   if(child!=cam.transform)Object.DestroyImmediate(child.gameObject);
  cabin.position=Vector3.zero;
  CabinPalette();
  Interior(cabin,ride);
  Rear(cabin,ride);
  FitOut(cabin,ride);
  foreach(var t in cabin.GetComponentsInChildren<Transform>(true))
   if(t.gameObject.layer==0&&t!=cam.transform)t.gameObject.layer=24;
  ride.PlaceForEditor(ride.previewHeight);
  Debug.Log($"SATIN cabin {before} -> {Meshes()}, BoxColliders {solids} -> {Solids()}, exterior {city} -> {CityCount()}, chairs {ride.seats.Length}, switches {ride.switches.Length}, traffic {ride.traffic.Length}");
  if(Solids()!=solids || city!=CityCount() || !ride.needle || !ride.gate || !ride.left || !ride.right ||
     ride.seats.Length!=2 || ride.switches.Length!=4 || ride.traffic.Length!=14 ||
     ride.switches.Concat(ride.seats).Concat(ride.traffic).Any(t=>!t) ||
     !cam.GetComponent<CabinMirror>() || !cam.GetComponent<GalleryBloom>() ||
     ride.GetComponentsInChildren<MeshRenderer>(true).Any(r=>r.sharedMaterials.Any(m=>!m||!m.shader)))
   throw new Exception("Cabin integrity check failed");
  var glyphs=ride.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name.StartsWith("慧骃字形 · ")).ToArray();
  for(int j=0;j<4;j++){
   if(glyphs.Count(f=>f.sharedMesh==inlays[j])!=(j==3?1:3) ||
      !ride.switches[j].GetComponentsInChildren<MeshFilter>().Any(f=>f.sharedMesh==inlays[j]) ||
      j<3 && ride.lintelSigns[j].GetComponent<MeshFilter>().sharedMesh!=inlays[j])
    throw new Exception("Inlay orientation or placement missing "+LiftWriting.Names[j]);
  }
  Debug.Log("INSCRIPTIONS PASS 3 dial, 4 controls, 3 overhead. "+glyphs.Length+" inlays, "+inlays.Distinct().Count()+" signs");
  EditorSceneManager.MarkSceneDirty(scene);
  if(!EditorSceneManager.SaveScene(scene,Lift))throw new Exception("Cabin save failed");
  AssetDatabase.SaveAssets();
  Debug.Log("SATIN refresh complete");
 }
}
