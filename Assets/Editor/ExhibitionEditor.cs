using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Object=UnityEngine.Object;

public static partial class ReadingRoomEditor {
 [Serializable] class Walls {public Wall[] bays;}
 [Serializable] class Wall {public string code,wood;public Hang[] prints;}
 [Serializable] class Hang {public int slot,art,feature;}
 const string masters="Assets/GalleryArt/Meshes/";
 const string hung="Assets/ReadingRoom/Hanging/";
 const int Singles=7,Sheets=3,Columns=4,Rows=3,Cells=Columns*Rows,Subjects=Singles+Sheets*Cells;
 // Seams measured from the top left of the original 1182 x 1330 sheets.
 // The final sheet has a shorter top row and a taller bottom row.
 static readonly int[,] XEdges={{0,294,591,888,1182},{0,296,591,887,1182},{0,295,591,888,1182}};
 static readonly int[,] YEdges={{0,443,886,1330},{0,443,887,1330},{0,404,839,1330}};
 static Rect Region(int art){
  if(art<1||art>Subjects)throw new InvalidDataException("Unknown print "+art);
  if(art<=Singles)return ExhibitionImages.Ink(art);
  int tile=art-Singles-1,sheet=tile/Cells,col=tile%Columns,row=(tile%Cells)/Columns;
  const float bleed=4f;
  return Rect.MinMaxRect((XEdges[sheet,col]+bleed)/1182f,1-(YEdges[sheet,row+1]-bleed)/1330f,
                         (XEdges[sheet,col+1]-bleed)/1182f,1-(YEdges[sheet,row]+bleed)/1330f);
 }
 static int PrintCell(int art,Vector2[] uv,Vector4[] cells,int k,Vector3[] v,Matrix4x4[] fits){
  Rect rect=Region(art);
  if(art<=Singles&&rect.height==1)return art-1;
  for(int i=k;i<k+4;i++){
   uv[i]=rect.min+Vector2.Scale(uv[i],rect.size);
   cells[i]=new Vector4(rect.xMin,rect.yMin,rect.xMax,rect.yMax);
  }
  // Fit within the existing footprint. Move the print, moulding and wood
  // together in local frame coordinates. Never enlarge a frame into a doorway.
  var u=v[k+1]-v[k];var w=v[k+3]-v[k];
  float sourceRatio=art==4?1122f/1683:art==7?1199f/1798:1182f/1330;
  float ratio=sourceRatio*rect.width/rect.height;
  float factor=ratio/(u.magnitude/w.magnitude);
  if(Mathf.Abs(factor-1)>.045f){
   Vector3 center=(v[k]+v[k+2])*.5f;
   var axes=Matrix4x4.TRS(center,Quaternion.LookRotation(Vector3.Cross(u,w),w),Vector3.one);
   var fit=axes*Matrix4x4.Scale(new Vector3(Mathf.Min(1,factor),Mathf.Min(1,1/factor),1))*axes.inverse;
   fits[k/4]=fit;
   for(int i=k;i<k+4;i++)v[i]=fit.MultiplyPoint3x4(v[i]);
  }
  return art<=Singles?art-1:Singles+(art-Singles-1)/Cells;
 }
 public static void BuildArtEdges(){
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/照片拱廊.unity");
  MountPictures(true);
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  AssetDatabase.SaveAssets();
  SkyLiftAuthor.Build();
 }
 static T Keep<T>(T obj,string file) where T:Object{
  var path=hung+file;
  var old=AssetDatabase.LoadAssetAtPath<T>(path);
  if(!old){AssetDatabase.CreateAsset(obj,path);return obj;}
  EditorUtility.CopySerialized(obj,old);EditorUtility.SetDirty(old);Object.DestroyImmediate(obj);return old;
 }
 // Each bay has three separate meshes for wood, the nickel moulding and the images.
 // Read from the untouched masters on each build so the hanging is reversible.
 static void Remount(MeshFilter holder,string asset,Vector3[] centres,bool[] chosen,Matrix4x4[] fits,int expected,string output){
  Mesh original=AssetDatabase.LoadAssetAtPath<Mesh>(masters+asset);
  Mesh m=Object.Instantiate(original);m.name=original.name;
  var v=m.vertices;var owner=Enumerable.Repeat(-1,v.Length).ToArray();var populations=new int[chosen.Length];
  for(int s=0;s<m.subMeshCount;s++){
   var tris=original.GetIndices(s);var keep=new List<int>();
   for(int t=0;t<tris.Length;t+=3){
    var point=(v[tris[t]]+v[tris[t+1]]+v[tris[t+2]])/3;
    float best=float.MaxValue;int ind=-1;
    for(int j=0;j<centres.Length;j++){
     float d=(centres[j]-point).sqrMagnitude;
     if(d<best){best=d;ind=j;}
    }
    populations[ind]++;
    for(int c=t;c<t+3;c++){
     int id=tris[c];
     if(owner[id]>=0&&owner[id]!=ind)throw new InvalidDataException(asset+" cross-frame vertex");
     owner[id]=ind;
    }
    if(chosen[ind]){keep.Add(tris[t]);keep.Add(tris[t+1]);keep.Add(tris[t+2]);}
   }
   m.SetTriangles(keep,s,false);
  }
  if(populations.Any(x=>x!=expected))throw new Exception(asset+" frame partition "+string.Join(",",populations));
  for(int i=0;i<v.Length;i++)if(owner[i]>=0&&fits[owner[i]]!=Matrix4x4.identity)v[i]=fits[owner[i]].MultiplyPoint3x4(v[i]);
  m.vertices=v;m.RecalculateBounds();
  holder.sharedMesh=Keep(m,output+".asset");
 }
 static void MountPictures(bool refresh=false){
  const string title="画廊 · 七件展签";
  var old=GameObject.Find(title);if(!refresh&&old)Object.DestroyImmediate(old);
  var folder=refresh?old.transform:new GameObject(title).transform;
  if(!AssetDatabase.IsValidFolder(hung.TrimEnd('/')))AssetDatabase.CreateFolder(dir.TrimEnd('/'),"Hanging");
  var boards=JsonUtility.FromJson<Walls>(File.ReadAllText("Assets/Editor/HangingPlan.json")).bays;
  var works=Exhibition.Load();
  var sources=ScriptableObject.CreateInstance<ExhibitionImages>();
  var materials=new Material[Singles+Sheets];
  var originals=new Texture2D[Singles];
  var shader=Shader.Find("Rotunda/Gallery print");
  float[] wash={.035f,.13f,.105f,.095f,.14f,.32f,.105f,.19f,.195f,.205f};
  float[] exposure={1.14f,.96f,.96f,.97f,.94f,.8f,.96f,.86f,.86f,.85f};
  for(int i=0;i<materials.Length;i++){
   string filename=i<Singles?(i+1).ToString("00"):"Salon-"+(i-Singles+1);
   string source="Assets/Source/HorseArt/"+filename+".png";
   if(i>=Singles){
    var imp=(TextureImporter)AssetImporter.GetAtPath(source);
    if(imp.npotScale!=TextureImporterNPOTScale.None || imp.textureCompression!=TextureImporterCompression.Uncompressed || !imp.mipmapEnabled){
     imp.npotScale=TextureImporterNPOTScale.None;imp.textureCompression=TextureImporterCompression.Uncompressed;
     imp.mipmapEnabled=true;imp.anisoLevel=8;imp.filterMode=FilterMode.Trilinear;imp.wrapMode=TextureWrapMode.Clamp;imp.SaveAndReimport();
    }
   }
   var item=AssetDatabase.LoadAssetAtPath<Texture2D>(source);
   if(!item)throw new Exception("Art source missing "+source);
   if(i<Singles)originals[i]=item;
   var mat=new Material(shader){mainTexture=item,name=item.name};
   mat.SetFloat("_Wash",wash[i]);mat.SetFloat("_Paper",exposure[i]);
   materials[i]=Keep(mat,"Paper-"+item.name+".mat");
  }
  sources.prints=originals;
  string imagePath=dir+"Resources/ExhibitionImages.asset";
  var saved=AssetDatabase.LoadAssetAtPath<ExhibitionImages>(imagePath);
  if(saved){EditorUtility.CopySerialized(sources,saved);EditorUtility.SetDirty(saved);Object.DestroyImmediate(sources);}
  else AssetDatabase.CreateAsset(sources,imagePath);
  var surfaces=Object.FindObjectsByType<MeshFilter>().Where(x=>x.name.EndsWith(" · 画芯")).ToArray();
  int totals=0,tagged=0;var prints=new List<(int art,Vector3 p)>();
  foreach(var wall in boards){
   string label=wall.code;
   var holder=surfaces.Single(x=>x.name.EndsWith(label+" · 画芯"));
   var master=AssetDatabase.LoadAssetAtPath<Mesh>(masters+"画芯-"+label+".asset");
   var m=Object.Instantiate(master);m.name="展陈 "+label;
   Vector3[] v=m.vertices;
   var uv=m.uv;
   var present=new HashSet<int>();
   int n=v.Length/4;
   var centres=Enumerable.Range(0,n).Select(j=>(v[j*4]+v[j*4+2])*.5f).ToArray();
   var cells=new Vector4[v.Length];var fits=Enumerable.Repeat(Matrix4x4.identity,n).ToArray();
   var chosen=new bool[n];var faces=materials.Select(x=>new List<int>()).ToArray();
   foreach(var mount in wall.prints){
    int k=mount.slot*4;
    if(!present.Add(mount.art)||chosen[mount.slot])throw new InvalidDataException("Duplicate print or mount in "+label);
    // Masters predate the two doorways. Check the entire image, including
    // the outer corners where the round curtain surround crosses the wall.
    for(int j=0;j<4;j++){
     var corner=holder.transform.TransformPoint(v[k+j]);
     if((label=="+00_+00" && corner.z<.23f) ||
        (label=="+00_+07" && corner.z>39.33f && Mathf.Abs(corner.x)<1.85f))
      throw new InvalidDataException($"Doorway reserved: {label}, slot {mount.slot}");
    }
    chosen[mount.slot]=true;
    faces[PrintCell(mount.art,uv,cells,k,v,fits)].AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
    Vector3 p=holder.transform.TransformPoint(centres[mount.slot]);
    prints.Add((mount.art,p));
    if(mount.feature==0)continue;
    var desc=works[mount.feature-1];
    if(desc.image!=mount.art)throw new Exception(desc.id+" title mismatch");
    Vector3 a=holder.transform.TransformVector(v[k+1]-v[k]);
    Vector3 b=holder.transform.TransformVector(v[k+3]-v[k]);
    string id=desc.id+" · "+desc.title;
    var go=refresh?folder.Find(id).gameObject:new GameObject(id);
    if(!refresh)go.transform.SetParent(folder,false);
    go.transform.SetPositionAndRotation(p,Quaternion.LookRotation(Vector3.Cross(a,b).normalized,b.normalized));
    var point=refresh?go.GetComponent<GalleryPlaque>():go.AddComponent<GalleryPlaque>();
    point.index=mount.feature-1;point.size=new Vector2(a.magnitude/2,b.magnitude/2);
    EditorUtility.SetDirty(point);MakeLabel(point,desc.id,shader);tagged++;
   }
   m.vertices=v;m.uv=uv;m.SetUVs(1,cells);
   var used=Enumerable.Range(0,materials.Length).Where(i=>faces[i].Count>0).ToArray();
   m.subMeshCount=used.Length;
   for(int i=0;i<used.Length;i++)m.SetTriangles(faces[used[i]],i,false);
   m.RecalculateBounds();
   holder.sharedMesh=Keep(m,"Art-"+label+".asset");
   holder.GetComponent<MeshRenderer>().sharedMaterials=used.Select(i=>materials[i]).ToArray();
   if(label!="+00_+00"){
    var moulding=GameObject.Find(holder.name.Replace(" · 画芯"," · 画框")).GetComponent<MeshFilter>();
    Remount(moulding,"画框-"+label+".asset",centres,chosen,fits,wall.wood==""?96:64,"Trim-"+label);
   }
   if(wall.wood!="")Remount(GameObject.Find("Art "+label).GetComponent<MeshFilter>(),wall.wood,centres,chosen,fits,48,"Backing-"+label);
   totals+=n;
  }
  float near=100;
  for(int a=0;a<prints.Count;a++)for(int b=0;b<a;b++)if(prints[a].art==prints[b].art)
   near=Mathf.Min(near,Vector3.Distance(prints[a].p,prints[b].p));
  if(tagged!=7||near<4.5f||surfaces.Length!=boards.Length||prints.Select(p=>p.art).Distinct().Count()!=Subjects)throw new Exception("Gallery spacing or count invalid "+near);
  Debug.Log($"HANGING PASS {totals} -> {prints.Count}, bays {surfaces.Length}, nearest duplicate {near:F3}, plaques {tagged}");
  GallerySightlines.Inspect();
 }
 static void MakeLabel(GalleryPlaque plate,string id,Shader shader){
  var g=plate.gameObject;
  var v=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
  float y=-plate.size.y-.132f;
  void Plane(float w,float h,float z,float crop){
   int n=v.Count;
   v.AddRange(new[]{new Vector3(w,y-h,z),new Vector3(w,y+h,z),new Vector3(-w,y+h,z),new Vector3(-w,y-h,z)});
   uv.AddRange(new[]{new Vector2(crop,crop),new Vector2(crop,1-crop),new Vector2(1-crop,1-crop),new Vector2(1-crop,crop)});
   triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
   if(n==0)return;
   for(int i=0;i<4;i++){
    int a=n+i,b=n+(i+1)%4;
    triangles.AddRange(new[]{a-4,b-4,b,a-4,b,a});
   }
  }
  Plane(.189f,.050f,.012f,.004f);Plane(.189f,.050f,.060f,.004f);Plane(.183f,.044f,.068f,0);
  var m=new Mesh{name=id+" · 黄铜铭牌"};m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(triangles,0);
  m.RecalculateNormals();m.RecalculateBounds();
  var filter=g.GetComponent<MeshFilter>();if(!filter)filter=g.AddComponent<MeshFilter>();filter.sharedMesh=Keep(m,id+".asset");
  var plateMat=new Material(shader){mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"Resources/Signs/"+id+"_metal.png"),name=id};
  plateMat.SetFloat("_Metal",1);
  var renderer=g.GetComponent<MeshRenderer>();if(!renderer)renderer=g.AddComponent<MeshRenderer>();renderer.sharedMaterial=Keep(plateMat,id+".mat");
 }
}
