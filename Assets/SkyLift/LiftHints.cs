using UnityEngine;

// The walk and cabin share the reader's baseline and fonts. Key names stay
// in Alegreya so the brackets and Latin letters have the same proportions.
static class LiftHints {
 static GUIStyle style;
 static string T(string cn,string us)=>GalleryReader.English?us:cn;
 static float Scale=>GalleryReader.DesignScale;
 static float Bottom=>Screen.height-GalleryReader.FooterInset*Scale;
 static float Mid=>Screen.width*.5f;
 static GUIStyle Face(Font font,float size){
  if(style==null)style=new GUIStyle {alignment=TextAnchor.MiddleCenter,richText=false,normal={textColor=Color.white}};
  style.font=font;
  style.fontSize=Mathf.Max(11,Mathf.RoundToInt(size*Scale));
  return style;
 }
 static void Text(float cx,float cy,float width,string s,Font font,float size){
  var f=Face(font,size);var content=new GUIContent(s);
  while(f.fontSize>10 && f.CalcSize(content).x>width)f.fontSize--;
  var rect=new Rect(Mathf.Round(cx-width*.5f),Mathf.Round(cy-f.fontSize),Mathf.Ceil(width),2*f.fontSize);
  // Keep white lettering legible over moving lamps without covering the view.
  float step=Mathf.Max(1,Mathf.Round(1.4f*Scale));
  var ink=GUI.color;
  GUI.color=new Color(.07f,.055f,.04f,.65f);
  GUI.Label(new Rect(rect.x,rect.y+step,rect.width,rect.height),content,f);
  GUI.color=ink;
  GUI.Label(rect,content,f);
 }
 static void Item(float x,float w,string key,string label){
  var font=GalleryType.For(!GalleryReader.English,false);
  float k=Face(GalleryType.Display,24).CalcSize(new GUIContent(key)).x;
  float t=Mathf.Min(w*Scale-k-12*Scale,Face(font,24).CalcSize(new GUIContent(label)).x+2);
  float mid=Mid+x*Scale,sep=9*Scale;
  Text(mid-(t+sep)/2,Bottom,k+2,key,GalleryType.Display,24);
  Text(mid+(k+sep)/2,Bottom,t,label,font,24);
 }
 static void Mark(int index,float offset,float y,float size,bool selected=false){
  float w=Mathf.Round(size*Scale);
  var rect=new Rect(Mathf.Round(Mid+offset*Scale-w*.5f),Mathf.Round(y-w*.5f),w,w);
  GUI.DrawTexture(rect,LiftWriting.Sprite(index));
  if(selected)GUI.DrawTexture(new Rect(rect.x,rect.yMax+5*Scale,w,Mathf.Max(1,1.5f*Scale)),Texture2D.whiteTexture);
 }
 public static void Lobby(){
  var old=GUI.color;GUI.color=Color.white;
  Item(-217,208,"[Q]",T("切换窗景","Cycle view"));
  for(int i=0;i<3;i++)Mark(i,(i-1)*62,Bottom,31,i==(int)SkyLift.NextLook);
  Item(217,208,"[E]",T("观景电梯","Ride lift"));
  if(GalleryReader.Campaign)Item(433,185,"[F]",T("直达","Express"));
  GUI.color=old;
 }
 public static void Cabin(SkyLift lift,bool locked,int focus,bool hint,bool feedback){
  var old=GUI.color;GUI.color=Color.white;
  if(locked && Mathf.Abs(Vector3.Dot(lift.view.transform.forward,lift.transform.right))>.35f){
   float w=focus<0?3:7;
   GUI.DrawTexture(new Rect((Screen.width-w)/2,(Screen.height-w)/2,w,w),Texture2D.whiteTexture);
  }
  if(feedback||focus>=0&&focus<3){
   var font=GalleryType.For(!GalleryReader.English,false);
   float line=Bottom-51*Scale;
   Text(Mid-109*Scale,line,80*Scale,T("本趟","Now"),font,23);
   Mark((int)lift.ThisRide,-55,line,28);
   Text(Mid+54*Scale,line,80*Scale,T("下趟","Next"),font,23);
   Mark((int)SkyLift.NextLook,108,line,28);
  }
  if(lift.Holding||focus>=0||lift.Seated||lift.Paused||hint||!locked||feedback){
   Item(-491,246,"[Arrows]",T("移动","Move"));
   if(locked)Item(-237,244,"[R]",T("视角回正","Recenter"));
   else Item(-237,244,"[Mouse]",T("继续环顾","Look"));
   Item(0,219,"[Space]",lift.Paused?T("继续","Resume"):T("暂停","Pause"));
   string act=lift.Seated?T("起身","Stand"):focus>=4?T("坐下","Sit"):focus==3?(lift.Paused?T("继续","Resume"):T("暂停","Pause")):focus>=0?T("预选","Select"):T("长按直达","Hold to skip");
   bool choosing=focus>=0&&focus<3&&!lift.Seated;
   Item(choosing?238:258,238,"[E]",act);
   if(lift.Holding){
    float width=150*Scale;
    GUI.DrawTexture(new Rect(Mid+258*Scale-width*.5f,Bottom+21*Scale,width*lift.HoldFraction,Mathf.Max(1,2*Scale)),Texture2D.whiteTexture);
   }
   if(choosing)Mark(focus,312,Bottom,28);
   Item(515,213,"[Esc]",T("释放鼠标","Release"));
  }
  GUI.color=old;
 }
}
