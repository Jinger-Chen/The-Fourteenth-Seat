using UnityEngine;
using System.Collections.Generic;
using R=UnityEngine.Rect;
using A=UnityEngine.TextAnchor;

// All commands are transparent text hit areas. No translated book content is drawn during the walk.
public sealed partial class GalleryReader {
 readonly Dictionary<int,GUIStyle> faces=new Dictionary<int,GUIStyle>();
 Vector2 mouse;
 bool hoverEnabled;
 // A replay can feed a pointer without moving the system cursor. The hook is
 // compiled out when no replay is linked into the player.
 partial void ReplayPointer(ref Vector2 point,ref bool focused);
 void ReadPointer(Event ev,Vector2 center,float scale){
  mouse=(ev.mousePosition-center)/scale;
  hoverEnabled=Cursor.lockState!=CursorLockMode.Locked&&Application.isFocused;
  ReplayPointer(ref mouse,ref hoverEnabled);
 }
 float measuredScale;
 // Lay out in design units, but rasterize at the actual pixel size. Scaling the
 // font atlas with GUI.matrix would soften the thin strokes on small screens.
 GUIStyle Face(int size,bool bold=false,A align=A.MiddleLeft,bool? useHan=null){
  bool chinese=useHan??!English;
  int px=Mathf.Max(11,Mathf.RoundToInt(size*DesignScale));
  bool title=bold && size>=34 && !chinese && px>=21;
  int key=(chinese?100000:0)+(title?200000:0)+px*32+(bold?16:0)+(int)align;
  if(!faces.TryGetValue(key,out var f)){
   f=new GUIStyle {font=title?GalleryType.Folio:GalleryType.For(chinese,bold),fontSize=px,
    fontStyle=chinese&&bold&&size<36?FontStyle.Bold:FontStyle.Normal,
    alignment=align,richText=false,wordWrap=false,clipping=TextClipping.Overflow,normal={textColor=Color.white}};
   faces.Add(key,f);
  }
  return f;
 }
 float Width(GUIStyle face,GUIContent c)=>face.CalcSize(c).x/DesignScale;
 void Write(string s,float x,float y,float width,int size,bool bold=false,A align=A.MiddleLeft){
  if(Event.current.type!=EventType.Repaint)return;
  bool han=GalleryType.HasHan(s);
  var f=Face(size,bold,align,han);var c=new GUIContent(s);
  while(size>14 && Width(f,c)>width)f=Face(--size,bold,align,han);
  var m=GUI.matrix;
  Vector3 p=m.MultiplyPoint3x4(new Vector3(x,y,0));
  var rect=new R(Mathf.Round(p.x),Mathf.Round(p.y)-f.fontSize,Mathf.Ceil(width*DesignScale),f.fontSize*2);
  GUI.matrix=Matrix4x4.identity;
  GUI.Label(rect,c,f);
  GUI.matrix=m;
 }
 // Animate only on repaint. A hidden panel must not keep its highlight when it returns.
 struct StrokeState {public int frame;public float amount;}
 readonly Dictionary<int,StrokeState> strokes=new Dictionary<int,StrokeState>();
 void Underline(int key,R hit,float left,float width,float y,bool selected=false,bool enabled=true){
  if(Event.current.type!=EventType.Repaint)return;
  strokes.TryGetValue(key,out var state);
  if(Time.frameCount-state.frame>1)state.amount=0;
  bool hot=enabled&&hoverEnabled&&hit.Contains(mouse);
  float goal=!enabled?0:hot?1:selected?.56f:0;
  if(state.frame!=Time.frameCount)state.amount=Mathf.MoveTowards(state.amount,goal,
   Mathf.Min(Time.unscaledDeltaTime,.05f)*(goal>state.amount?6.5f:9));
  state.frame=Time.frameCount;strokes[key]=state;
  if(state.amount<=0)return;
  float ease=Mathf.SmoothStep(0,1,state.amount);
  var tint=GUI.color;
  GUI.color=new Color(tint.r,tint.g,tint.b,tint.a*(.22f+.78f*ease));
  float height=hot&&Input.GetMouseButton(0)?3.4f:2;
  GUI.DrawTexture(new R(left,y,width*ease,Mathf.Max(height,1/DesignScale)),Texture2D.whiteTexture);
  GUI.color=tint;
 }
 bool Click(R r){
  if(openedOn==Time.frameCount||Event.current.type!=EventType.MouseDown||Event.current.button!=0||!r.Contains(mouse))return false;
  Event.current.Use();return true;
 }
 // Cache measured line breaks. Reflow on a language, font, text or column change.
 readonly Dictionary<(string,bool,int,int,int),(string[],int)> layoutCache
     =new Dictionary<(string,bool,int,int,int),(string[],int)>();
 // Avoid breaking the scene's proper names and recurring terms between lines.
 static readonly HashSet<string> Paired=new HashSet<string>(("慧骃 耶胡 理性 个体 争议 审视 原因 判断 文明 错误 位置 时间 维持 生活 研究 艺术 "+
  "建筑 社会 公共 劳动 管理 记录 设施 工作 许可 职责 保障 情感 诉求 适应 能力 审议 证据 访客 事件 画像 绘画 历史 观察 食物 行为 "+
  "制度 调配 意义 登记 窗口 申请 居留 承担 参与 审核 教育 指标 图书").Split(' '));
 void Compose(string paragraph,GUIStyle f,float width,List<string> lines,bool english){
  // Each possible break is marked once. Keep case references and punctuation together.
  var cuts=new List<int>{0};
  for(int i=0;i<paragraph.Length;){
   if(english){
    while(i<paragraph.Length&&paragraph[i]!=' ')i++;
   }else{
    if(paragraph[i]<128&&char.IsLetterOrDigit(paragraph[i])){
     i++;while(i<paragraph.Length&&paragraph[i]<128&&(char.IsLetterOrDigit(paragraph[i])||paragraph[i]=='-'))i++;
    }else i++;
    while(i<paragraph.Length&&"、，。！？：；）》”".IndexOf(paragraph[i])>=0)i++;
   }
   while(i<paragraph.Length && paragraph[i]==' ')i++;
   if(english||i>=paragraph.Length||!Paired.Contains(paragraph.Substring(i-1,2)))cuts.Add(i);
  }
  var cost=new float[cuts.Count];var next=new int[cuts.Count];
  for(int i=cuts.Count-2;i>=0;i--){
   float best=float.PositiveInfinity;
   for(int j=i+1;j<cuts.Count;j++){
    var candidate=paragraph.Substring(cuts[i],cuts[j]-cuts[i]).TrimEnd();
    float used=Width(f,new GUIContent(candidate))/width;
    if(used>1&&j!=i+1)break;
    bool last=j==cuts.Count-1;
    // A solo word or two trailing characters should not be left on the last line.
    float score=cost[j]+1.8f+(1-used)*(1-used)*(last?.51f:1);
    if(last&&i>0&&used<.30f)score+=.84f;
    if(!last&&!english&&"的和与及或在于对向将把被（《“".IndexOf(candidate[candidate.Length-1])>=0)score+=.08f;
    if(!last&&"。，；：,.".IndexOf(candidate[candidate.Length-1])>=0)score-=.053f;
    if(score<best){best=score;next[i]=j;}
   }
   cost[i]=best;
  }
  for(int i=0;i<cuts.Count-1;i=next[i])lines.Add(paragraph.Substring(cuts[i],cuts[next[i]]-cuts[i]).TrimEnd());
 }
 void Paragraph(string text,float x,float y,float width,float maxHeight,int size){
  if(Event.current.type!=EventType.Repaint)return;
  bool english=English&&!GalleryType.HasHan(text);
  var key=(text,english,(int)width,(int)maxHeight,size);
  if(!layoutCache.TryGetValue(key,out var layout)){
   var lines=new List<string>();
   for(;;){
    lines.Clear();int gaps=0;
    foreach(string p in text.Split('\n')){
     if(string.IsNullOrWhiteSpace(p)){lines.Add(null);gaps++;}
     else Compose(p,Face(size,false,A.MiddleLeft,!english),width,lines,english);
    }
    if((lines.Count-.42f*gaps)*size*1.48f<=maxHeight||size<=20)break;
    size--;
   }
   layout=(lines.ToArray(),size);layoutCache.Add(key,layout);
  }
  size=layout.Item2;
  foreach(string line in layout.Item1){
   if(line!=null)Write(line,x,y,width,size);
   y+=size*1.48f*(line==null?.58f:1);
  }
 }
 void OnGUI(){
  if(measuredScale!=DesignScale){measuredScale=DesignScale;layoutCache.Clear();faces.Clear();}
  if(campaign&&!LibraryDoor.IsTransitioning&&walker&&!starting&&story!=null){
   if(StoryOpen){PaintPanel();return;}
   if(!Open){PaintWalk();if(point!=null)return;}
  }
  if(!walker||LibraryDoor.IsTransitioning||(!Open&&(!HasBookPrompt||!walker.HudVisible)))return;
  var ev=Event.current;
  if(ev.type!=EventType.Repaint&&ev.type!=EventType.MouseDown&&ev.type!=EventType.MouseDrag&&ev.type!=EventType.MouseUp)return;
  var matrix=GUI.matrix;var depth=GUI.depth;var color=GUI.color;
  float scale=DesignScale;
  var center=new Vector2(Screen.width/2f,Screen.height/2f);
  ReadPointer(ev,center,scale);
  GUI.depth=-60;GUI.color=Color.white;
  GUI.matrix=Matrix4x4.TRS(center,Quaternion.identity,new Vector3(scale,scale,1));
  if(Open)PageShade();
  if(!Open)Cue();else if(InNews)PaintNews();else if(mode==Mode.Receipt)ReceiptView();else if(Inspecting)PictureView();else if(mode==Mode.Page)Spread();else Journal();
  GUI.matrix=matrix;GUI.depth=depth;GUI.color=color;
 }
 // Each command has a fixed slot. Text width changes with locale, the target does not.
 internal static float FooterY=>Screen.height*.5f/DesignScale-FooterInset;
 internal static Rect Slot(int i)=>new R((i-2)*226-109,FooterY-33,218,66);
 bool Command(int column,string title,bool available=true){
  var box=Slot(column);
  var key=BindingAt(column);
  string glyph=key==KeyCode.LeftArrow?"[←]":key==KeyCode.RightArrow?"[→]":
               key==KeyCode.UpArrow?"[↑]":key==KeyCode.DownArrow?"[↓]":
               key==KeyCode.Escape?"[Esc]":"["+key+"]";
  float cap=Width(Face(24,true,A.MiddleLeft,false),new GUIContent(glyph));
  float label=Width(Face(24,available&&box.Contains(mouse)),new GUIContent(title));
  // Anchor the key, independent of the label length and the current language.
  float left=box.center.x-(column==2?79:column==4?63:66);
  var color=GUI.color;
  if(!available)GUI.color=new Color(1,1,1,.46f);
  Write(glyph,left,FooterY,cap+2,24,true);
  Write(title,left+cap+13,FooterY,label+4,24,available&&box.Contains(mouse));
  GUI.color=color;
  Underline(10+column,box,left,cap+13+label,FooterY+22,false,available);
  return available&&Click(box)&&Dispatch(key);
 }
 bool SharedKeys(bool returning){
  if(Command(3,Local("切换语言","Language")))return true;
  return Command(4,returning?Local("返回","Back"):mode==Mode.Page?Local("合书","Close"):Local("关闭","Close"));
 }
 void Cue(){
  if(Event.current.type!=EventType.Repaint)return;
  var sign=BrowsingScreen?null:atReceipt?receipt.heading:GetSigns(FocusId);if(!sign&&!BrowsingScreen)return;
  float y=FooterY;
  bool active=Cursor.lockState!=CursorLockMode.Locked&&PromptArea.Contains(Input.mousePosition);
  float k=active?1.04f:1;
  // A fine offset shadow keeps white symbols legible over the lit floor. No panel.
  var normal=GUI.matrix;
  var tint=GUI.color;
  GUI.matrix=normal*Matrix4x4.Translate(new Vector3(1.25f,1.55f,0));
  GUI.color=new Color(.065f,.04f,.026f,.85f);
  DrawCue(sign,y,k);
  GUI.color=tint;GUI.matrix=normal;
  DrawCue(sign,y,k);
  Underline(20,new R(-158,y-34,322,68),-99,198,y+23);
  if(BrowsingScreen)for(int side=-1;side<=1;side+=2)
   Underline(22+side,new R(side*225-52,y-34,104,68),side*225-22,44,y+23);
 }
 void DrawCue(Texture sign,float y,float k){
  if(BrowsingScreen){
   Write("[←]",-270,y,90,24,true,A.MiddleCenter);
   Write(Local("点击照片或按 Y 阅读","Click photo or press Y"),-150,y,300,Mathf.RoundToInt(24*k),true,A.MiddleCenter);
   Write("[→]",180,y,90,24,true,A.MiddleCenter);
   return;
  }
  Write("[Y]",-148,y,54,24,true,A.MiddleCenter);
  GUI.DrawTexture(new R(26-105*k,y-25*k,210*k,50*k),sign);
  if(atReceipt)return;
  if(artwork?log.viewedArt.Contains(FocusId):log.Read(FocusId))GUI.DrawTexture(new R(140,y-11,22,22),GetSigns("Seen"));

  }
 void Spread(){
  var ev=Event.current;
  if(ev.type==EventType.Repaint)GUI.DrawTexture(new R(-681,-312,672,576),portrait.Picture);
  var handle=new R(-653,-250,616,450);
  if(ev.type==EventType.MouseDown&&Click(handle)){portrait.Grab(mouse);return;}
  if(portrait.Held){
   if(ev.type==EventType.MouseDrag){portrait.Drag(mouse);ev.Use();return;}
   if(ev.type==EventType.MouseUp){
    if(portrait.Release(mouse)&&handle.Contains(mouse)){
     if(portrait.Cover)portrait.ToggleCover();else Turn(mouse.x<handle.center.x?-1:1);
    }
    ev.Use();return;
   }
  }
  var p=Pages(current)[page];
  const float x=43,width=592;
  Caption(Credit(current),x,-238,455,22);
  Write((page+1)+"  /  2",x+472,-238,120,22,false,A.MiddleRight);
  Write(Title(current),x,-170,width,47,true);
  ChapterRule(x,-117,width);
  Write(p.heading,x,-68,width,English?29:31,true);
  Paragraph(p.text,x,-14,width,295,English?29:30);
  string bindingHint=portrait.Cover?Local("[C]　展开书页","[C]   Open book"):Local("[C]　查看封面","[C]   View cover");
  if(log.Has(current.evidence))bindingHint+=Local("　　 已存入调查笔记","      Evidence saved");
  Write(bindingHint,-638,269,586,20,false,A.MiddleCenter);
  Underline(25,new R(-548,244,406,50),-426,162,291);
  if(Click(new R(-548,244,406,50))){Dispatch(KeyCode.C);return;}
  if(Command(0,Local("上一页","Previous"),page>0))return;
  if(Command(1,Local("下一页","Next"),page<1))return;
  if(Command(2,Local("调查笔记","Notes")))return;
  if(SharedKeys(fromIndex))return;
  if(Click(new R(x,-258,width,558)))Turn(page==0?1:-1);
 }
 void Journal(){
  int count=NoteCount;

  if(count==0){
   Write(Local("调查笔记","Notes"),-500,-90,1000,46,true,A.MiddleCenter);
   Write(Local("读完的书和看过的画会保存在这里。","Books you finish and paintings you view will appear here."),-500,-8,1000,27,false,A.MiddleCenter);
   SharedKeys(returnToBook);
   return;
  }
  Write(Local("调查笔记","Notes"),-555,-277,340,46,true);
  int start=Mathf.Clamp(selection-4,0,Mathf.Max(0,count-9));
  if(count>9)Write((selection+1)+"  /  "+count,-220,-277,130,21,false,A.MiddleRight);
  for(int j=start;j<Mathf.Min(count,start+9);j++){
   bool picture=IsArt(j);
   string id=picture?NotePicture(j).id:log.readBooks[j];
   float y=-183+49*(j-start);
   var hit=new R(-568,y-24,521,48);
   if(Click(hit)){if(selection==j){Revisit();return;}selection=j;}
   bool active=j==selection;
   Underline(30+j-start,hit,-452,182,y+20,active);
   if(Event.current.type==EventType.Repaint)
    GUI.DrawTextureWithTexCoords(new R(-556,y-13,77,26),GetSigns(id),picture?new R(0,0,1,1):new R(.316f,0,.684f,1));
   Write(picture?PrintTitle(NotePicture(j)):Title(catalog[id]),active?-441:-456,y,406,26,active||hit.Contains(mouse));
  }
  if(IsArt(selection))PictureNote(NotePicture(selection));
  else{
  var b=catalog[log.readBooks[selection]];bool evidence=log.Has(b.evidence);
  Write(evidence?Local("调查证据","Evidence"):Local("原文摘录","Excerpt"),22,-274,525,21);
  Write(Title(b),22,-198,542,36,true);
  Write(Credit(b),22,-147,542,21);
  Write(Local(b.zh.zone,b.zone),22,-105,542,20);
  var pages=Pages(b);
  string passage=evidence && b.evidence=="deliberation_code"?pages[0].text:pages[1].text;
  string note=Local(b.zh.note,b.note);
  if(campaign&&b.id=="BOOK_04"&&!story.Has("E07"))note="";
  if(!string.IsNullOrWhiteSpace(note))passage=pages[0].text.Split('\n')[0]+"\n\n"+note;
  Paragraph(passage,22,-35,537,257,27);
  }
  if(Command(0,Local("上一项","Previous")))return;
  if(Command(1,Local("下一项","Next")))return;
  if(Command(2,IsArt(selection)?Local("查看画作","View art"):Local("重新阅读","Read again")))return;
  SharedKeys(returnToBook);
 }
}
