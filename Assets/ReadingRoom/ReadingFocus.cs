using UnityEngine;

// Defocus only the camera image while reading, with a soft highlight roll-off for white type.
// Walking uses the original camera path and exposure.
[RequireComponent(typeof(Camera))]
public sealed class ReadingFocus:MonoBehaviour {
 Material focus;
 // A physical control must stay sharp next to a translated document.
 // Keep just a quarter-resolution copy while the split view is open.
 RenderTexture glass;
 internal bool SplitView {get;set;}
 void ClearGlass(){
  if(!glass)return;
  glass.Release();Destroy(glass);glass=null;
 }
 void OnDisable(){ClearGlass();}
 internal void DrawGlass(Rect area,float start){
  if(Event.current.type!=EventType.Repaint)return;
  var old=GUI.color;
  if(glass){
   // Tame the pale sheets directly behind the translated text.
   GUI.color=new Color(.36f,.36f,.36f,1);
   GUI.DrawTextureWithTexCoords(area,glass,new Rect(start,0,1-start,1),false);
  }else{
   GUI.color=new Color(0,0,0,.65f);
   GUI.DrawTexture(area,Texture2D.whiteTexture);
  }
  GUI.color=old;
 }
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
   Graphics.Blit(source,a);Graphics.Blit(a,b,focus,0);
   if(SplitView){
    if(!glass||glass.width!=a.width||glass.height!=a.height){
     ClearGlass();
     glass=new RenderTexture(a.descriptor){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
    }
    Graphics.Blit(b,glass,focus,1);
    Graphics.Blit(source,dest);
   }else{
    ClearGlass();
    Graphics.Blit(b,dest,focus,1);
   }
  }finally{RenderTexture.ReleaseTemporary(b);RenderTexture.ReleaseTemporary(a);}
 }
}
