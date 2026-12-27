using UnityEngine;

// Defocus only the camera image while reading, with a soft highlight roll-off for white type.
// Walking uses the original camera path and exposure.
[RequireComponent(typeof(Camera))]
public sealed class ReadingFocus:MonoBehaviour {
 Material focus;
 void Awake(){
  var shader=Resources.Load<Shader>("ReadingLens");
  if(shader && shader.isSupported)focus=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
  enabled=false;
 }
 void OnDestroy(){if(focus)Destroy(focus);}
 void OnRenderImage(RenderTexture source, RenderTexture dest){
  if(!focus){Graphics.Blit(source,dest);return;}
  var d=source.descriptor;d.depthBufferBits=0;d.msaaSamples=1;
  d.width=Mathf.Max(1,d.width/4);d.height=Mathf.Max(1,d.height/4);
  var a=RenderTexture.GetTemporary(d);
  d.width=Mathf.Max(1,d.width/2);d.height=Mathf.Max(1,d.height/2);
  var b=RenderTexture.GetTemporary(d);
  try{
   a.filterMode=b.filterMode=FilterMode.Bilinear;
   a.wrapMode=b.wrapMode=TextureWrapMode.Clamp;
   Graphics.Blit(source,a);Graphics.Blit(a,b,focus,0);Graphics.Blit(b,dest,focus,1);
  }finally{RenderTexture.ReleaseTemporary(b);RenderTexture.ReleaseTemporary(a);}
 }
}
