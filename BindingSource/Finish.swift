import AppKit
import Foundation
typealias C = NSColor
typealias D = CGFloat
typealias R = CGRect
struct Tome:Decodable {let id,color:String;let titleSigns,imprintSigns:[String]}
struct Index:Decodable {let books:[Tome]}
let root=FileManager.default.fileExists(atPath:"Unity/Assets") ? "Unity/" : ""
let dir=root+"Assets/StreamingAssets/Bindings/"
let titles=try! JSONDecoder().decode(Index.self,from:Data(contentsOf:URL(fileURLWithPath:root+"Assets/StreamingAssets/ReadingRoom/books.json"))).books
func color(_ hex:String,_ a:D=1)->C{
 let x=Int(hex,radix:16)!
 return C(srgbRed:D((x>>16)&255)/255,green:D((x>>8)&255)/255,blue:D(x&255)/255,alpha:a)
}
func bitmap(_ w:Int,_ h:Int,_ dest:String,_ painter:()->Void){
 let b=NSBitmapImageRep(bitmapDataPlanes:nil,pixelsWide:w,pixelsHigh:h,bitsPerSample:8,samplesPerPixel:4,hasAlpha:true,isPlanar:false,colorSpaceName:.deviceRGB,bytesPerRow:0,bitsPerPixel:0)!
 NSGraphicsContext.saveGraphicsState()
 let ctx=NSGraphicsContext(bitmapImageRep:b)!
 NSGraphicsContext.current=NSGraphicsContext(cgContext:ctx.cgContext,flipped:true)
 let g=ctx.cgContext;g.translateBy(x:0,y:D(h));g.scaleBy(x:1,y:-1)
 painter()
 NSGraphicsContext.restoreGraphicsState()
 try! b.representation(using:.jpeg,properties:[.compressionFactor:0.948])!.write(to:URL(fileURLWithPath:dest+".jpg"))
}
var g:CGContext{NSGraphicsContext.current!.cgContext}
func transform(_ x:D,_ y:D,_ k:D=1,_ ky:D?=nil,_ fn:()->Void){g.saveGState();g.translateBy(x:x,y:y);g.scaleBy(x:k,y:ky ?? k);fn();g.restoreGState()}
func box(_ x:D,_ y:D,_ w:D,_ h:D,_ c:C){g.setFillColor(c.cgColor);g.fill(R(x:x,y:y,width:w,height:h))}

// These are the actual writing paths from GalleryOpening/Writing/Source.
// The source assigns no phonetic values. Each title has a stable four-sign sequence.
let signs=try! JSONDecoder().decode([String:[[[Int]]]].self,from:Data(contentsOf:URL(fileURLWithPath:"HouySigns.json")))
let prompts=root+"Assets/ReadingRoom/Resources/Signs/"
try! FileManager.default.createDirectory(atPath:prompts,withIntermediateDirectories:true)
var ink=C.white
func path(_ points:[CGPoint],_ thickness:D) {
 g.beginPath()
 g.move(to:points[0])
 for p in points.dropFirst(){g.addLine(to:p)}
 g.setLineWidth(thickness);g.setLineCap(.butt);g.setLineJoin(.round)
 g.setStrokeColor(ink.cgColor);g.strokePath()
}
func glyph(_ id:String, _ cx:D,_ cy:D,_ w:D,_ h:D,_ pen:D) {
 for trace in signs[id]!{
  path(trace.map{CGPoint(x:cx+(D($0[0])/12-0.5)*w,y:cy+(D($0[1])/16-0.5)*h)},pen)
 }
}
func line(_ ids:[String],_ cx:D,_ cy:D,_ w:D,_ gap:D,_ pen:D){
 for (i,id) in ids.enumerated(){
  let x=cx+(D(i)-D(ids.count-1)/2)*(w+gap)
  glyph(id,x,cy,w,w*1.2,pen)
 }
}
let all=titles+[
 Tome(id:"L01",color:"192F50",titleSigns:["volume","track","countermark"],imprintSigns:["arch","track"]),
 Tome(id:"L02",color:"642333",titleSigns:["notch","volume","track"],imprintSigns:["arch","track"])]
func jewel(_ x:D,_ y:D,_ r:D,_ col:C){
 g.beginPath();g.move(to:CGPoint(x:x,y:y-r*1.4))
 for p in [CGPoint(x:x+r,y:y),CGPoint(x:x,y:y+r*1.4),CGPoint(x:x-r,y:y)]{g.addLine(to:p)}
 g.closePath();g.setFillColor(col.cgColor);g.fillPath()
}
func horseshoe(_ x:D,_ y:D,_ scale:D,_ metal:C) {
 transform(x,y,scale) {
  for direction:D in [-1,1] {
   transform(0,0,direction,1) {
    g.beginPath()
    g.move(to:CGPoint(x:-0.5,y:23))
    g.addCurve(to:CGPoint(x:19,y:-24),control1:CGPoint(x:28,y:23),control2:CGPoint(x:27,y:-2))
    g.addLine(to:CGPoint(x:10,y:-20))
    g.addCurve(to:CGPoint(x:-0.5,y:13),control1:CGPoint(x:17,y:-3),control2:CGPoint(x:17,y:13))
    g.closePath()
    g.setFillColor(metal.cgColor);g.fillPath()
    for p in [(17.6,-12.3),(18.4,-1.6),(15.5,9.1)] {
     g.setFillColor(color("1E1216").cgColor)
     g.fillEllipse(in:R(x:p.0-1.7,y:p.1-1.7,width:3.4,height:3.4))
    }
   }
  }
 }
}
let tones=["F3D495","F3C397","EFC78C","E7C178","C6E2DC","ECD194","E7DCBF","C8D8E0","F3D393","CADAEC","F5C689"].map{color($0)}
let sheet=NSImage(contentsOfFile:"BindingSource/Equine.png")!.cgImage(forProposedRect:nil,context:nil,hints:nil)!
func stamp(_ rect:R,_ x:D,_ y:D,_ maxWidth:D,_ maxHeight:D,_ tone:C){
 let img=sheet.cropping(to:rect)!
 let w=img.width,h=img.height
 var cells=[UInt8](repeating:0,count:w*h)
 let gray=CGColorSpaceCreateDeviceGray()
 let buffer=CGContext(data:&cells,width:w,height:h,bitsPerComponent:8,bytesPerRow:w,space:gray,bitmapInfo:0)!
 buffer.draw(img,in:R(x:0,y:0,width:w,height:h))
 var minX=w,minY=h,maxX=0,maxY=0
 for j in 0..<h{for i in 0..<w{
  let k=j*w+i
  if cells[k]>88 {minX=min(minX,i);minY=min(minY,j);maxX=max(maxX,i);maxY=max(maxY,j)}
  if cells[k]<35{cells[k]=0}
 }}
 let masked=buffer.makeImage()!.cropping(to:R(x:minX,y:minY,width:maxX-minX+1,height:maxY-minY+1))!
 let s=min(maxWidth/D(masked.width),maxHeight/D(masked.height))
 let fw=s*D(masked.width),fh=s*D(masked.height)
 transform(x,y,1,-1){
  let b=R(x:-fw/2,y:-fh/2,width:fw,height:fh)
  g.clip(to:b,mask:masked);g.setFillColor(tone.cgColor);g.fill(b)
 }
}
func stroke(_ pts:[(D,D)],_ weight:D,_ tone:C) {
 ink=tone;path(pts.map{CGPoint(x:$0.0,y:$0.1)},weight)
}
func frame(_ t:Int,_ tone:C){
 for u:D in [-1,1]{for v:D in [-1,1]{
  transform(u>0 ? 0:750,v>0 ? 0:1080,u,v){
   switch t {
   case 0:
    stroke([(375,55),(124,55),(124,75),(93,75),(93,100),(57,100),(57,540)],3,tone)
    stroke([(50,177),(50,92),(84,92),(84,67),(115,67),(115,47),(200,47)],2,tone)
   case 1:
    stroke([(375,55),(134,55),(58,131),(58,540)],3,tone)
    for j in 0..<3{let d=D(j)*15;stroke([(57,113-d),(115-d,55)],j==1 ? 5:2,tone)}
   default:
    stroke([(375,56),(54,56),(54,540)],3,tone)
    stroke([(64,164),(64,77),(77,77),(77,64),(167,64)],3,tone)
    stroke([(54,112),(112,112),(112,56)],2,tone)
    jewel(94,93,5,tone)
   }
  }
 }}
}
for (idx,b) in all.enumerated(){
 let tone=tones[idx],bg=color(b.color),t=[0,1,2,3,4,5,6,7,8,7,5][idx]
 bitmap(750,1080,dir+b.id){
  box(0,0,750,1080,bg)
  frame([0,2,1,0,1,2,0,1,2,0,2][idx],tone)
  let r=R(x:D(t%3)*D(sheet.width)/3+4,y:D(t/3)*D(sheet.height)/3+4,width:D(sheet.width)/3-8,height:D(sheet.height)/3-8)
  stamp(r,375,300,idx>=9 ? 217:250,idx>=9 ? 178:208,tone)
  ink=tone
  line(b.titleSigns,375,555,b.titleSigns.count==3 ? 110:95,29,10)
  for side:D in [-1,1]{
   transform(375,693,side,1){
    box(19,-1.5,86,3,tone)
    if t%3==0{box(24,7,52,2,tone)}
   }
  }
  jewel(375,693,7,tone)
  ink=tone;line(b.imprintSigns,375,888,37,17,4.6)
 }
 bitmap(320,1080,dir+b.id+"_spine"){
  box(0,0,320,1080,bg)
  for side:D in [-1,1]{
   transform(160,540,side,1){
    stroke([(114,-462),(114,-423),(98,-423),(98,-406),(82,-406),(82,406),(98,406),(98,423),(114,423),(114,462)],3,tone)
   }
   transform(160,540,1,side){
    box(-148,462,296,5,tone);box(-148,474,296,2,tone)
    if side<0 {jewel(0,395,10,tone)}else{horseshoe(0,396,1.3,tone)}
   }
  }
  ink=tone
  for (j,id) in b.titleSigns.enumerated(){
   glyph(id,160,540+171*(D(j)-D(b.titleSigns.count-1)*0.5),109,135,12)
  }
 }
}

// Reading-room stationery and the curved catalogue screens.
func drawAsset(_ filename:String,_ rect:R) {
 let src=NSImage(contentsOfFile:filename)!.cgImage(forProposedRect:nil,context:nil,hints:nil)!
 transform(rect.minX,rect.maxY,1,-1){
  g.interpolationQuality = .high
  g.draw(src,in:R(origin:.zero,size:rect.size))
 }
}
func fillShape(_ points:[(D,D)],_ c:C) {
 g.beginPath();g.move(to:CGPoint(x:points[0].0,y:points[0].1))
 for (x,y) in points.dropFirst(){g.addLine(to:CGPoint(x:x,y:y))}
 g.closePath();g.setFillColor(c.cgColor);g.fillPath()
}
bitmap(1640,1056,dir+"L03"){
 let brown=color("925B32"), gold=color("AF793E"), light=color("FFEDB9")
 box(0,0,1640,1056,color("E4C794"))
 fillShape([(0,1056),(820,358),(1640,1056)],color("F1D9AC"))
 for side:D in [-1,1] {
  transform(820,0,side,1){
   stroke([(166,500),(748,995)],4,color("B78A56"))
   stroke([(166,507),(739,993)],3,light)
  }
 }
 g.saveGState()
 g.setShadow(offset:CGSize(width:0,height:-11),blur:23,color:color("502211",0.34).cgColor)
 fillShape([(0,0),(1640,0),(1640,68),(850,641),(790,641),(0,68)],color("F9E5BF"))
 g.restoreGState()
 for side:D in [-1,1] {
  transform(820,0,side,1){
   stroke([(820,68),(30,641)],4.2,brown)
   stroke([(820,42),(30,615)],4,gold)
   stroke([(820,30),(30,603)],2.3,gold)
   stroke([(0,38),(727,38),(727,54),(748,54),(748,82)],4,gold)
   stroke([(782,96),(782,969),(751,969),(751,987),(730,987),(730,1018),(0,1018)],4,gold)
   stroke([(0,52),(712,52),(712,69),(733,69),(733,93)],2.3,gold)
   stroke([(768,106),(768,956),(737,956),(737,974),(716,974),(716,1004),(0,1004)],2.3,gold)
   jewel(792,1027,7,gold)
   stroke([(137,852),(291,852)],4,brown)
   stroke([(161,866),(242,866)],2.3,gold)
   jewel(312,852,7,gold)
   stroke([(0,152),(0,207)],3,gold)
  }
 }
 jewel(820,117,13,gold)
 fillShape([(820,212),(832,260),(864,271),(832,282),(820,330),(808,282),(776,271),(808,260)],gold)
 g.saveGState()
 // The top facet touches the lower point of the star. The visible wax
 // occupies one quarter of the envelope width, excluding transparent padding.
 g.setShadow(offset:CGSize(width:2,height:-13),blur:15,color:color("52210F",0.39).cgColor)
 drawAsset("BindingSource/CrimsonSeal.png",R(x:601,y:315,width:438,height:438))
 g.restoreGState()
 ink=color("74472C");line(["threshold","track"],820,852,72,32,8)
}
// Computer catalogue: the small mark is shared with the binding.
// All other elements are drawn separately, in the terminal's own coordinates.
for (index,b) in titles.enumerated(){
 bitmap(960,888,dir+b.id+"_screen"){
  box(0,0,960,888,color("FFFFFF"))
  let black=color("101114")
  let cellWidth=D(sheet.width)/3, cellHeight=D(sheet.height)/3
  let rect=R(x:D(index%3)*cellWidth+4,y:D(index/3)*cellHeight+4,
             width:cellWidth-8,height:cellHeight-8)
  stamp(rect,480,235,172,134,black)
  ink=black
  line(b.titleSigns,480,457,96,36,12)
  for side:D in [-1,1] {
   transform(480,457,side,1){
    stroke([(329,-33),(360,0),(329,33)],8,black)
   }
  }
  for i in titles.indices {
   let r:D=i==index ? 10:6
   let x=480+D(i)*46-D(titles.count-1)*23
   g.setFillColor((i==index ? black:color("ADB0B4")).cgColor)
   g.fillEllipse(in:R(x:x-r,y:657-r,width:2*r,height:2*r))
  }
 }
}
