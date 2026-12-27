using UnityEngine;

// Horizontal reflection of the actual cabin. Exclude the stone inlay and any other loaded scene.
[RequireComponent(typeof(Camera))]
public sealed class CabinMirror : MonoBehaviour {
 Camera source,mirror;
 RenderTexture map;
 static readonly int Reflection=Shader.PropertyToID("_CabinReflection");
 static readonly int Strength=Shader.PropertyToID("_MirrorStrength");
 void OnPreCull(){
  if(!Application.isPlaying)return;
  source=GetComponent<Camera>();
  if(!mirror){
   var o=new GameObject("地面反射 · 辅助渲染",typeof(Camera));
   o.hideFlags=HideFlags.HideAndDontSave;
   o.transform.SetParent(source.transform,false);
   mirror=o.GetComponent<Camera>();mirror.enabled=false;
   o.AddComponent<Skybox>().material=source.GetComponent<Skybox>().material;
   map=new RenderTexture(480,320,24,RenderTextureFormat.ARGBHalf);
   map.useMipMap=true;map.autoGenerateMips=true;map.wrapMode=TextureWrapMode.Clamp;map.filterMode=FilterMode.Trilinear;
  }
  mirror.CopyFrom(source);
  mirror.cullingMask=1<<24;
  mirror.clearFlags=CameraClearFlags.SolidColor;
  mirror.backgroundColor=new Color(.06f,.14f,.19f);
  mirror.targetTexture=map;
  mirror.enabled=false;mirror.allowMSAA=false;
  var r=Matrix4x4.identity;
  float floor=transform.parent.position.y;
  r.m11=-1;r.m13=2*floor;
  mirror.transform.position=r.MultiplyPoint(transform.position);
  mirror.worldToCameraMatrix=source.worldToCameraMatrix*r;
  mirror.projectionMatrix=source.projectionMatrix;
  mirror.useOcclusionCulling=false;
  bool prev=GL.invertCulling;
  try{GL.invertCulling=!prev;mirror.Render();}finally{GL.invertCulling=prev;}
  Shader.SetGlobalTexture(Reflection,map); Shader.SetGlobalFloat(Strength,1);
 }
 void OnDisable(){
  Shader.SetGlobalFloat(Strength,0);
  if(mirror)Destroy(mirror.gameObject);
  if(map){map.Release();Destroy(map);}
 }
}
