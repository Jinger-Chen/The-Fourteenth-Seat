import AppKit
import Foundation
typealias C = NSColor
typealias D = CGFloat
typealias R = CGRect
struct Tome:Decodable {let id,color:String;let titleSigns,imprintSigns:[String]}
struct Index:Decodable {let books:[Tome]}
let root=FileManager.default.fileExists(atPath:"Unity/Assets") ? "Unity/" : ""
let dir=root+"Assets/ReadingRoom/Resources/Volumes/"
let titles=try! JSONDecoder().decode(Index.self,from:Data(contentsOf:URL(fileURLWithPath:root+"Assets/StreamingAssets/ReadingRoom/books.json"))).books
func color(_ hex:String,_ a:D=1)->C{
 let x=Int(hex,radix:16)!
 return C(srgbRed:D((x>>16)&255)/255,green:D((x>>8)&255)/255,blue:D(x&255)/255,alpha:a)
}
func bitmap(_ w:Int,_ h:Int,_ dest:String,jpeg:Bool=false,_ painter:()->Void){
 let b=NSBitmapImageRep(bitmapDataPlanes:nil,pixelsWide:w,pixelsHigh:h,bitsPerSample:8,samplesPerPixel:4,hasAlpha:true,isPlanar:false,colorSpaceName:.deviceRGB,bytesPerRow:0,bitsPerPixel:0)!
 NSGraphicsContext.saveGraphicsState()
 let ctx=NSGraphicsContext(bitmapImageRep:b)!
 NSGraphicsContext.current=NSGraphicsContext(cgContext:ctx.cgContext,flipped:true)
 let g=ctx.cgContext;g.translateBy(x:0,y:D(h));g.scaleBy(x:1,y:-1)
 painter()
 NSGraphicsContext.restoreGraphicsState()
 let encoded=b.representation(using:jpeg ? .jpeg : .png,properties:jpeg ? [.compressionFactor:0.92] : [:])!
 try! encoded.write(to:URL(fileURLWithPath:dest+(jpeg ? ".jpg":".png")))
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
func openBook(_ x:D,_ y:D,_ k:D){
 transform(x,y,k){
  for side:D in [-1,1] {
   transform(0,0,side,1){
    path([CGPoint(x:0,y:11),CGPoint(x:6,y:8),CGPoint(x:15,y:8),CGPoint(x:15,y:-11),CGPoint(x:6,y:-11),CGPoint(x:0,y:-8),CGPoint(x:0,y:11)],2)
   }
  }
 }
}
let exhibits=root+"Assets/ReadingRoom/Resources/Exhibits/"
try! FileManager.default.createDirectory(atPath:exhibits,withIntermediateDirectories:true)
let alphabet=signs.keys.sorted()
// A left and right forme for each opening, printed exclusively from the gallery sign paths.
// The two language views share the exact same plates. Marks have no phonetic assignments.
let folios=root+"Assets/ReadingRoom/Resources/Folios/"
try! FileManager.default.createDirectory(atPath:folios,withIntermediateDirectories:true)
struct Compositor {
 var seed:UInt64
 mutating func pick(_ n:Int)->Int {
  seed = (seed &* 6364136223846793005) &+ 1442695040888963407
  return Int(seed >> 32) % n
 }
 mutating func group(_ count:Int)->[String]{
  var row=[String]()
  for _ in 0..<count {
   var letter=alphabet[pick(alphabet.count)]
   if row.last==letter{letter=alphabet[pick(alphabet.count)]}
   row.append(letter)
  }
  return row
 }
 // Set a ragged right margin. Three to five signs form each unit with a gap between units.
 mutating func paragraph(_ x:D,_ y:D,_ rows:Int,_ last:Int){
  for row in 0..<rows {
   let count = row==rows-1 ? last : 13-pick(2)
   var start=0
   var groups=[[String]]()
   while start<count {
    let n=count-start<6 ? count-start : 3+pick(3)
    groups.append(group(n));start+=n
   }
   let advance:D=51
   let word:D = count<12 ? 30 : (D(728-(count-1)*51)-D(pick(38)))/D(groups.count-1)
   var cursor=x
   for block in groups {
    for sign in block {
     glyph(sign,cursor,y+88*D(row),40,49,5.65)
     cursor+=advance
    }
    cursor+=word
   }
  }
 }
}
func printing(_ b:Tome,_ index:Int,_ opening:Int) {
 var face=Compositor(seed:UInt64(index*373+opening*971+821))
 let brown=color("553923"), rust=color("924929")
 for side in 0...1 {
  let x=D(side*960)+(side==0 ? -15:15)
  let cx=x+480
  let left=x+121
  ink=rust
  if side==0 && opening==0 {
   line(b.imprintSigns,cx,155,44,24,6)
   ink=brown
   line(b.titleSigns,cx,344,109,32,13.2)
   face.paragraph(left,545,4,7+face.pick(3))
   face.paragraph(left,964,3,6+face.pick(4))
  }else{
   let head = side==0 ? b.titleSigns : face.group(3+face.pick(2))
   line(head,cx,163,73,28,9.2)
   ink=brown
   let n=4+face.pick(3)
   face.paragraph(left,324,n,7+face.pick(3))
   face.paragraph(left,324+D(n)*88+62,10-n,5+face.pick(4))
  }
  ink=rust
  line([b.imprintSigns[0],alphabet[opening*2+side]],cx,1251,30,12,4.3)
 }
}
func setSpread(_ b:Tome,_ i:Int){
 for opening in 0...1{
  bitmap(1920,1344,folios+b.id+"_\(opening+1)"){
   box(0,0,1920,1344,color("F1DFB9"))
   printing(b,i,opening)
  }
 }
 if b.id=="BOOK_02" || b.id=="BOOK_07" {
  bitmap(1440,1000,exhibits+b.id+"_leaf"){
   box(0,0,1440,1000,color("E2C995"))
   transform(0,0,0.75,1000/1344.0){printing(b,i,0)}
  }
 }
}
// swift Bindings.swift --dome   (leave the gallery and news plates untouched)
if CommandLine.arguments.contains("--dome") {
 let folder=root+"Assets/StreamingAssets/ReadingRoom/Dome/"
 let collection=try JSONDecoder().decode(Index.self,from:Data(contentsOf:URL(fileURLWithPath:folder+"books.json"))).books
 precondition(Set((titles+collection).map{$0.titleSigns}).count==titles.count+collection.count)
 for (i,b) in collection.enumerated(){
  let base=folder+b.id
  let silver=color("89999C"), dark=color("273C45")
  bitmap(500,720,base,jpeg:true){
   box(0,0,500,720,color(b.color))
   box(0,0,33,720,silver)
   for x:D in [45,50,472]{box(x,0,2,720,silver)}
   ink=silver
   for side:D in [1,-1]{
    transform(260,360,1,side){
     for dy:D in [0,8] {
      path([CGPoint(x:-210,y:289+dy),CGPoint(x:-45,y:289+dy),CGPoint(x:0,y:244+dy),CGPoint(x:45,y:289+dy),CGPoint(x:212,y:289+dy)],2)
     }
     for k in -3...3{path([CGPoint(x:0,y:235),CGPoint(x:D(k*13),y:D(188+abs(k)*6))],4)}
    }
   }
   ink=dark
   line(b.imprintSigns,260,265,25,12,3)
   line(b.titleSigns,260,365,65,19,8)
   ink=silver
   for j in -3...3{
    let size:D=j==0 ? 11:6
    g.setFillColor(ink.cgColor)
    g.fillEllipse(in:R(x:260+D(j*20)-size/2,y:460-size/2,width:size,height:size))
   }
  }
  bitmap(192,720,base+"_spine",jpeg:true){
   box(0,0,192,720,color(b.color));ink=dark
   for y:D in [40,51,668,679]{box(0,y,192,3,silver)}
   for (n,sign) in b.titleSigns.enumerated(){glyph(sign,96,150+140*D(n),83,104,11)}
  }
  for opening in 0...1{
   bitmap(1280,896,base+(opening==0 ? "_1":"_2"),jpeg:true){
    box(0,0,1280,896,color("F1DFB9"))
    transform(0,0,2.0/3){printing(b,titles.count+i,opening)}
   }
  }
  bitmap(840,200,base+"_sign"){
   ink=C.white;openBook(113,100,5.2);line(b.titleSigns,535,100,100,38,12)
  }
 }
 exit(0)
}
precondition(Set(titles.map{$0.titleSigns}).count==9)
for (index,b) in titles.enumerated() {
 ink=color("DECC9F")
 precondition(b.titleSigns.count==4)
 bitmap(750,1080,dir+b.id){
  box(0,0,750,1080,color(b.color))
  line(b.imprintSigns,375,348,44,19,5.7)
  line(b.titleSigns,375,525,89,26,9.6)
 }
 bitmap(320,1080,dir+b.id+"_spine"){
  box(0,0,320,1080,color(b.color))
  for (i,sign) in b.titleSigns.enumerated(){glyph(sign,160,216+216*D(i),136,165,16)}
 }
 setSpread(b,index)
 bitmap(768,704,exhibits+b.id+"_crt"){
  box(0,0,768,704,color("223C36"))
  ink=color("F0D79E")
  openBook(384,199,6.1)
  line(b.titleSigns,384,369,81,28,9.8)
  ink=color("B4BB8C")
  for x:D in [-1,1]{
   transform(384+x*289,369,x,1){
    path([CGPoint(x:-17,y:-31),CGPoint(x:12,y:0),CGPoint(x:-17,y:31)],7)
   }
  }
  for t in 0..<titles.count {
    let active=t==index
    let cx=384+D(t-4)*37, sz:D=active ? 14:8
    box(cx-sz/2,513-sz/2,sz,sz,color(active ? "F4DEA6":"839476"))
  }
 }
 ink=C.white
 bitmap(840,200,prompts+b.id){
  openBook(113,100,5.2)
  line(b.titleSigns,535,100,100,38,12)
 }
}
for (name,ids) in [("GalleryName",["arch","leaf","track","threshold","mirror"]),("CouncilName",["arch","brace","volume","hold","countermark"])] {
 bitmap(840,200,prompts+name){line(ids,420,100,106,30,11)}
}
bitmap(144,144,prompts+"Seen"){
 path([CGPoint(x:20,y:70),CGPoint(x:57,y:107),CGPoint(x:127,y:34)],14)
}
bitmap(840,200,prompts+"Notice"){
 openBook(113,100,5.2)
 line(["ribbon","track","hold","strike"],535,100,100,38,12)
}
bitmap(840,200,prompts+"Enter"){
 let p:[(D,D)]=[(338,172),(338,28),(482,28),(482,172)]
 path(p.map{CGPoint(x:$0.0,y:$0.1)},11)
 path([CGPoint(x:370,y:106),CGPoint(x:554,y:106)],11)
 path([CGPoint(x:510,y:66),CGPoint(x:554,y:106),CGPoint(x:510,y:146)],11)
}
bitmap(2460,2532,"九册装帧"){
 box(0,0,2460,2532,color("EDECE8"))
 for (j,b) in titles.enumerated(){
  let x=68+D(j%3)*788,y=64+D(j/3)*828
  for (s,dx,w) in [("",D(0),D(520)),("_spine",D(532),D(222))]{
   let img=NSImage(contentsOfFile:dir+b.id+s+".png")!
   img.draw(in:R(x:x+dx,y:y,width:w,height:749),from:.zero,operation:.sourceOver,fraction:1,respectFlipped:true,hints:[.interpolation:NSImageInterpolation.high])
  }
 }
}

struct Plates:Decodable {struct Plate:Decodable{let id:String;let signs:[String]};let works:[Plate]}
let list=try! JSONDecoder().decode(Plates.self,from:Data(contentsOf:URL(fileURLWithPath:root+"Assets/StreamingAssets/ReadingRoom/paintings.json"))).works
for p in list{
 bitmap(840,200,prompts+p.id){
  ink=C.white
  transform(112,100,4.45){
   path([CGPoint(x:-17,y:-14),CGPoint(x:17,y:-14),CGPoint(x:17,y:14),CGPoint(x:-17,y:14),CGPoint(x:-17,y:-14)],2.2)
   path([CGPoint(x:-16,y:8),CGPoint(x:-4,y:-4),CGPoint(x:6,y:6),CGPoint(x:11,y:1),CGPoint(x:16,y:6)],2.1)
   g.setFillColor(C.white.cgColor);g.fillEllipse(in:R(x:5,y:-9,width:5,height:5))
  }
  line(p.signs,535,100,100,38,12)
 }
 bitmap(720,176,prompts+p.id+"_metal"){
  box(0,0,720,176,color("604931"))
  box(5,5,710,166,color("CEB07B"))
  box(10,10,700,156,color("826548"))
  box(17,17,686,142,color("DAC190"))
  ink=color("593F2B")
  for x:D in [72,648] {
   path([CGPoint(x:x,y:67),CGPoint(x:x+18,y:88),CGPoint(x:x,y:109),CGPoint(x:x-18,y:88),CGPoint(x:x,y:67)],5)
  }
  line(p.signs,360,88,76,29,10)
 }
}
