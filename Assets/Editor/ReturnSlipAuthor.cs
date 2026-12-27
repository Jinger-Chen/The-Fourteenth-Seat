using System.IO;
using System.Text;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static partial class ReadingRoomEditor {
 // Update an already populated gallery without rebuilding shelves, art or offices.
 public static void BuildInteractions(){
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/照片拱廊.unity");
  PositionReceipt();
  GallerySightlines.Inspect();
  EditorSceneManager.MarkSceneDirty(scene);
  EditorSceneManager.SaveScene(scene);
  AssetDatabase.SaveAssets();
  SkyLiftAuthor.Build();
 }
 // Only the paper, clip and pointing arm are re-posed. Always use the original
 // export as rest pose, so a rebuild never compounds rotations or shifts.
 static void PositionReceipt(){
  var furniture=GameObject.Find("沿廊家具与耶胡").transform;
  var desk=furniture.Find("流苏写字柜");
  var mat=furniture.Find("候检踏垫");
  var slip=desk.GetComponent<ReturnSlip>();
  if(!slip)slip=desk.gameObject.AddComponent<ReturnSlip>();
  slip.mat=mat;
  var pivot=new Vector3(-3.414f,1.683f,22.799f);
  var lean=Quaternion.Euler(-11,0,0);
  // The sheet now rests directly on the lacquer surface at y=1.644.
  Vector3 Tilt(Vector3 p)=>pivot+lean*(p-pivot)-.169f*Vector3.forward-.059f*Vector3.up;
  var center=Tilt(new Vector3(-3.414f,1.925f,22.775f));
  slip.paperCenter=desk.InverseTransformPoint(center);
  slip.paperRotation=Quaternion.Inverse(desk.rotation)*lean;
  var stamp=Tilt(new Vector3(-3.2335f,1.896f,22.773f));
  // The distal and proximal ring centres of the extended index finger
  // are measured from the unposed triangle soup, in gallery space.
  var tip=new Vector3(-2.51560f,1.53395f,22.30853f);
  var knuckle=new Vector3(-2.45615f,1.50325f,22.27430f);
  var shoulder=new Vector3(-2.02f,1.305f,22.12f);
  var elbow=new Vector3(-2.269f,1.356f,22.145f);
  var wrist=new Vector3(-2.391f,1.442f,22.238f);
  var raise=Quaternion.AngleAxis(-10,Vector3.forward);
  Vector3 Lift(Vector3 p)=>shoulder+raise*(p-shoulder);
  var axis=(tip-knuckle).normalized;
  var provisional=Lift(tip);
  Quaternion point=Quaternion.identity;
  for(int step=0;step<5;step++){
   point=Quaternion.FromToRotation(raise*axis,stamp-provisional)*raise;
   provisional=Lift(wrist)+point*(tip-wrist);
  }
  float miss=Vector3.Cross(point*axis,stamp-provisional).magnitude;
  if(miss>.002f)throw new InvalidDataException("Index misses stamp");
  int paperEnd=-1;
  using(var file=new BinaryReader(File.OpenRead("Furnishings.bin"))){
   string Str()=>Encoding.UTF8.GetString(file.ReadBytes(file.ReadInt32()));
   Vector3 V()=>new Vector3(file.ReadSingle(),file.ReadSingle(),file.ReadSingle());
   file.ReadInt32();
   for(int k=0;k<2;k++){
    var node=furniture.Find(Str());
    var mesh=node.GetComponent<MeshFilter>().sharedMesh;
    int groups=file.ReadInt32(),index=0;
    if(groups!=mesh.subMeshCount||(k==0?node!=desk:node.name!="耶胡"))throw new InvalidDataException(node.name);
    var pts=mesh.vertices;var normals=mesh.normals;var coords=mesh.uv;
    for(int g=0;g<groups;g++){
     string material=Str();Str();file.ReadBytes(20);
     int n=file.ReadInt32();
     if(k==0&&g==17&&material!="退回副联")throw new InvalidDataException(material);
     // Remove the old front strip, brass rim, and its floating number.
     // The printed case mark on the sheet is independent of the tray.
     if(k==0&&g>=14&&g<=16){
      if(g==14&&material!="磨砂铜")throw new InvalidDataException(material);
      mesh.SetTriangles(System.Array.Empty<int>(),g,false);
     }
     if(k==0&&g==25){
      if(!material.StartsWith("硬质夹")||n!=2*132)throw new InvalidDataException(material);
      paperEnd=index;
      mesh.SetTriangles(Enumerable.Range(index+132,132).ToArray(),g,false);
     }
     for(int j=0;j<n;j++,index++){
      var p=V();var normal=V();file.ReadBytes(8);
      if(k==0){
       if(g==13){
        // Reuse the existing bevelled dark liner as the back of the knee
        // recess, between the two pedestals, clear of the walkway.
        if(n!=132||material!="退件槽深色内壁")throw new InvalidDataException(material);
        p=new Vector3(-3.435f+(p.x+3.403f)*2.04f,.849f+(p.z-22.7485f)*3.87f,23.47f-(p.y-1.6695f));
        coords[index]=new Vector2((p.x+4.31f)/1.75f,(p.y-.322f)/1.087f);
        normal=new Vector3(normal.x/2.04f,normal.z/3.87f,-normal.y).normalized;
       }else if(g>=17){
        if(g==25&&j>=132){
         p.z-=.016f;
         p=Tilt(p);p.y+=.011f;
        }else p=Tilt(p);
        normal=lean*normal;
       }else continue;
      }else{
       if(p.x>=-2.02f||p.y<1.18f||g>3)continue;
       float upper=Mathf.SmoothStep(0,1,Mathf.InverseLerp(shoulder.x,elbow.x,p.x));
       float hand=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-2.315f,-2.395f,p.x));
       var rot=Quaternion.Slerp(Quaternion.identity,raise,upper);
       p=Vector3.Lerp(shoulder+rot*(p-shoulder),Lift(wrist)+point*(p-wrist),hand);
       normal=Quaternion.Slerp(rot,point,hand)*normal;
      }
      pts[index]=node.InverseTransformPoint(p);
      normals[index]=node.InverseTransformDirection(normal);
     }
    }
    if(index!=mesh.vertexCount)throw new InvalidDataException(node.name);
    mesh.vertices=pts;mesh.normals=normals;if(k==0)mesh.uv=coords;mesh.RecalculateBounds();
    EditorUtility.SetDirty(mesh);
   }
  }
  // Only the sheet and its printed marks belong in the reading view.
  var source=desk.GetComponent<MeshFilter>().sharedMesh;
  var tray=desk.GetComponent<MeshRenderer>();
  var mats=tray.sharedMaterials;
  for(int part=14;part<=16;part++)if(source.GetIndexCount(part)!=0)throw new InvalidDataException("Unexpected tray geometry");
  var deskVertices=source.vertices;
  float bottom=source.GetTriangles(17).Min(i=>desk.TransformPoint(deskVertices[i]).y);
  if(Mathf.Abs(bottom-1.644f)>.001f)throw new InvalidDataException("Paper edge "+bottom);
  Debug.Log("DESK PASS no tray, rim or nameplate. Sheet at "+bottom.ToString("F4"));
  // A recessed, non-emissive inner face, lit by the active gallery look.
  var recess=mats[13];
  recess.SetFloat("_Mode",4);
  recess.SetVector("_Tint",new Vector4(.206f,.198f,.198f,1));
  EditorUtility.SetDirty(recess);
  // Keep the rear foot dark and tucked behind the paper.
  mats[15]=mats[25]=mats[13];
  tray.sharedMaterials=mats;
  EditorUtility.SetDirty(tray);
  slip.heading=mats[18].mainTexture;
  slip.inks=mats.Skip(17).Take(8).ToArray();
  var proof=new Mesh{name="探视申请回执"};
  int start=source.GetTriangles(17).Min();
  int count=paperEnd-start;
  if(count<=0||source.GetTriangles(24).Max()!=paperEnd-1)throw new InvalidDataException("Receipt bounds");
  proof.vertices=source.vertices.Skip(start).Take(count).Select(p=>Quaternion.Inverse(slip.paperRotation)*(p-slip.paperCenter)).ToArray();
  proof.normals=source.normals.Skip(start).Take(count).Select(n=>Quaternion.Inverse(slip.paperRotation)*n).ToArray();
  proof.uv=source.uv.Skip(start).Take(count).ToArray();
  proof.subMeshCount=slip.inks.Length;
  for(int i=0;i<proof.subMeshCount;i++)proof.SetTriangles(source.GetTriangles(i+17).Select(j=>j-start).ToArray(),i);
  proof.RecalculateBounds();
  Debug.Log("RECEIPT PAPER only "+proof.subMeshCount+" layers, size "+proof.bounds.size);
  slip.document=Store(proof,"Receipt.asset");
  EditorUtility.SetDirty(slip);
  Debug.Log("RECEIPT ALIGN stamp "+stamp+" tip "+provisional+" miss mm "+(miss*1000).ToString("F2"));
 }
}
