// Tách tư thế cầm súng (char_x_shooter.png) thành 3 lớp để súng xoay được theo hướng ngắm:
//   char_x_aim_body.png : thân, đã xoá súng và vẽ bù chỗ bị súng che
//   char_x_aim_gun.png  : súng + tay phía xa, xoay quanh cổ tay
//   char_x_aim_hand.png : cẳng tay phía gần, nằm đè lên súng
// Chạy: swiftc -O cut_gun_arm.swift -o cut && ./cut <thư mục Characters> <thư mục ra> [ảnh xem thử.png]
// Toạ độ theo ảnh 512×512, gốc ở góc trên bên trái.
import AppKit
typealias P = (Double, Double)
struct Cut { let id: String; let gun: [P]; let hand: [P]; let edge: [P]; let pivot: P; let angle: Double }
let N = 512
let cuts: [Cut] = [
 Cut(id:"bear", gun:[(268,292),(270,268),(285,246),(305,234),(335,228),(338,210),(380,198),(400,196),(450,185),(500,190),(505,280),(430,300),(432,350),(395,372),(358,366),(352,372),(305,374),(296,362)],
  hand:[(200,290),(275,277),(300,280),(318,294),(326,315),(322,338),(308,352),(290,372),(200,385)], edge:[(376,190),(373,235),(350,275),(332,300),(340,335),(350,374)], pivot:(305,328), angle:13),
 Cut(id:"boy", gun:[(316,325),(316,300),(326,285),(345,276),(362,272),(366,258),(395,256),(450,258),(495,270),(495,335),(440,350),(412,365),(406,396),(380,408),(345,406),(340,398)],
  hand:[(250,340),(300,333),(330,331),(350,338),(358,352),(357,375),(355,392),(342,402),(300,408),(250,405)], edge:[(371,255),(366,290),(345,318),(325,335),(318,375),(314,408)], pivot:(335,368), angle:9.5),
 Cut(id:"bunny", gun:[(280,350),(281,330),(295,310),(318,295),(326,285),(328,266),(352,256),(365,262),(400,250),(455,255),(465,300),(440,330),(395,345),(388,400),(340,402),(330,412),(305,412),(298,404)],
  hand:[(230,340),(290,333),(318,336),(332,348),(336,366),(328,386),(310,398),(290,406),(230,412)], edge:[(343,252),(341,285),(328,312),(315,335),(325,375),(333,414)], pivot:(312,368), angle:13),
 Cut(id:"cat", gun:[(290,322),(292,305),(312,295),(318,275),(340,258),(350,250),(352,232),(378,222),(405,215),(450,205),(505,210),(505,265),(430,310),(420,335),(420,375),(385,392),(362,398),(355,402),(300,404),(296,395)],
  hand:[(220,330),(285,318),(312,318),(328,325),(339,345),(333,368),(316,380),(298,395),(270,405),(220,408)], edge:[(389,212),(385,245),(365,290),(345,315),(358,360),(368,405)], pivot:(315,352), angle:15.5),
 Cut(id:"dog", gun:[(296,350),(298,325),(310,310),(335,305),(350,295),(358,290),(360,275),(395,266),(402,274),(412,276),(440,262),(490,262),(508,280),(508,335),(480,352),(425,362),(426,385),(404,404),(372,406),(364,420),(335,430),(318,425),(312,416)],
  hand:[(240,355),(288,348),(320,341),(340,345),(352,360),(355,382),(346,398),(325,412),(300,420),(240,424)], edge:[(405,266),(398,300),(370,330),(350,350),(352,390),(362,424)], pivot:(328,378), angle:10.7),
 Cut(id:"duck", gun:[(290,310),(290,280),(300,262),(318,250),(342,243),(345,222),(370,212),(390,210),(440,208),(480,200),(505,215),(505,270),(440,290),(440,330),(425,360),(390,382),(352,384),(340,382),(310,382),(300,375),(296,368)],
  hand:[(200,310),(270,298),(300,299),(317,308),(326,325),(321,345),(308,358),(298,372),(280,385),(200,400)], edge:[(378,200),(375,240),(355,285),(335,310),(340,345),(352,388)], pivot:(302,335), angle:15),
 Cut(id:"fox", gun:[(316,332),(317,318),(328,308),(336,296),(358,288),(360,276),(385,266),(402,268),(420,260),(450,250),(485,243),(508,258),(508,305),(480,318),(440,330),(435,345),(430,360),(430,385),(410,402),(385,404),(378,412),(355,410),(345,400)],
  hand:[(240,340),(318,328),(350,327),(368,334),(379,350),(376,368),(362,382),(345,391),(300,400),(240,410)], edge:[(410,256),(405,285),(385,315),(365,335),(370,375),(374,412)], pivot:(348,358), angle:17),
 Cut(id:"frog", gun:[(264,305),(264,278),(275,258),(288,244),(312,234),(318,214),(335,204),(370,198),(385,206),(408,200),(430,195),(480,195),(508,220),(508,290),(460,306),(405,315),(402,350),(394,374),(366,384),(345,368),(340,364),(306,364)],
  hand:[(210,330),(255,305),(275,297),(295,298),(308,308),(312,330),(309,347),(298,358),(270,370),(210,380)], edge:[(408,190),(402,235),(378,285),(352,315),(348,345),(357,380)], pivot:(288,332), angle:14),
 Cut(id:"koala", gun:[(268,350),(269,330),(280,312),(300,304),(306,290),(320,280),(335,279),(345,286),(365,282),(390,277),(410,272),(450,275),(452,320),(420,340),(372,352),(378,370),(376,395),(355,412),(335,412),(325,420),(290,420),(280,410)],
  hand:[(200,360),(250,348),(280,348),(298,355),(308,372),(305,390),(292,402),(275,414),(200,418)], edge:[(352,274),(350,300),(335,325),(318,345),(330,380),(336,418)], pivot:(285,378), angle:12),
 Cut(id:"monkey", gun:[(290,318),(291,298),(303,282),(325,265),(355,256),(368,248),(370,232),(390,222),(412,216),(425,228),(445,215),(480,210),(505,230),(505,290),(470,310),(410,322),(416,345),(410,370),(385,384),(370,385),(370,400),(330,403),(305,402),(299,390)],
  hand:[(220,330),(288,315),(318,309),(336,314),(347,330),(342,350),(326,362),(308,373),(296,385),(220,396)], edge:[(402,208),(392,245),(370,270),(350,300),(340,325),(345,365),(350,402)], pivot:(318,340), angle:15),
 Cut(id:"mouse", gun:[(276,322),(278,305),(290,295),(308,288),(318,268),(335,256),(355,247),(370,243),(400,234),(420,222),(445,212),(490,212),(508,235),(508,285),(470,298),(430,312),(418,325),(412,350),(390,370),(350,376),(345,396),(310,402),(290,398),(288,385)],
  hand:[(220,335),(285,321),(312,318),(327,326),(334,342),(328,360),(312,372),(292,380),(270,392),(220,398)], edge:[(368,236),(363,262),(345,295),(325,320),(330,355),(343,400)], pivot:(308,348), angle:14),
 Cut(id:"panda", gun:[(284,312),(284,282),(290,258),(302,242),(330,232),(332,218),(345,210),(368,208),(378,222),(388,226),(408,218),(412,200),(430,188),(445,190),(480,192),(505,220),(505,270),(470,283),(430,290),(440,320),(430,350),(400,370),(385,372),(368,376),(340,378),(328,372)],
  hand:[(220,315),(285,302),(318,297),(336,303),(349,325),(346,345),(336,360),(322,374),(290,388),(220,398)], edge:[(389,216),(384,245),(365,285),(352,310),(368,345),(388,374)], pivot:(322,338), angle:14),
 Cut(id:"penguin", gun:[(292,305),(293,285),(305,267),(325,252),(355,245),(362,232),(364,215),(390,206),(412,205),(418,222),(440,212),(470,205),(505,220),(505,275),(470,295),(425,308),(430,330),(422,350),(400,372),(370,382),(352,380),(340,376),(320,380),(303,378),(300,370)],
  hand:[(200,320),(262,302),(290,300),(312,310),(329,330),(325,345),(313,360),(300,372),(280,385),(200,396)], edge:[(379,200),(376,235),(360,275),(342,305),(350,345),(370,388)], pivot:(302,340), angle:15),
 Cut(id:"pig", gun:[(288,308),(290,288),(302,270),(320,258),(345,248),(352,240),(354,225),(380,216),(402,212),(412,222),(440,212),(480,208),(508,235),(508,280),(470,295),(422,308),(420,330),(410,345),(408,370),(395,385),(365,394),(350,392),(345,398),(310,396),(300,388)],
  hand:[(220,325),(280,303),(312,300),(332,307),(347,330),(342,348),(328,362),(306,378),(285,390),(220,398)], edge:[(387,208),(383,240),(365,280),(348,310),(345,350),(352,398)], pivot:(320,338), angle:13),
 Cut(id:"tiger", gun:[(266,335),(267,308),(280,290),(300,280),(312,275),(314,262),(340,253),(360,250),(370,262),(392,258),(410,252),(430,248),(470,262),(478,310),(465,332),(410,345),(410,375),(395,395),(365,402),(352,406),(345,416),(310,418),(295,412),(290,404)],
  hand:[(220,336),(265,331),(300,330),(318,338),(326,355),(323,378),(312,392),(298,404),(270,412),(220,414)], edge:[(396,250),(390,275),(365,305),(345,330),(350,370),(355,412)], pivot:(300,365), angle:10.5),
]

func ctx(_ w: Int, _ h: Int) -> CGContext { CGContext(data:nil,width:w,height:h,bitsPerComponent:8,bytesPerRow:w*4,space:CGColorSpace(name:CGColorSpace.sRGB)!,bitmapInfo:CGImageAlphaInfo.premultipliedLast.rawValue)! }
func load(_ p: String) -> [Double] {
  let im = NSBitmapImageRep(data: try! Data(contentsOf: URL(fileURLWithPath:p)))!.cgImage!
  let c = ctx(N,N); c.draw(im,in:CGRect(x:0,y:0,width:N,height:N))
  let d = c.data!.assumingMemoryBound(to:UInt8.self); return (0..<N*N*4).map{Double(d[$0])}
}
func image(_ a: [Double]) -> CGImage { let c = ctx(N,N); let d = c.data!.assumingMemoryBound(to:UInt8.self); for i in 0..<a.count { d[i]=UInt8(max(0,min(255,a[i].rounded()))) }; return c.makeImage()! }
func save(_ im: CGImage, _ p: String) { try! NSBitmapImageRep(cgImage:im).representation(using:.png,properties:[:])!.write(to:URL(fileURLWithPath:p)) }
func smooth(_ p: [P]) -> [P] { var o:[P]=[]; for i in 0..<p.count-1 { let a=p[max(0,i-1)],b=p[i],c=p[i+1],d=p[min(p.count-1,i+2)]
  for s in 0..<16 { let t=Double(s)/16; func f(_ a:Double,_ b:Double,_ c:Double,_ d:Double)->Double{0.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t*t*t)}
   o.append((f(a.0,b.0,c.0,d.0),f(a.1,b.1,c.1,d.1))) } }; o.append(p.last!); return o }
/// Vẽ đa giác hoặc nét thành mặt nạ 0..1
func mask(_ p: [P], stroke: Double = 0) -> [Double] {
  let c = ctx(N,N); c.setFillColor(CGColor(red:1,green:1,blue:1,alpha:1)); c.setStrokeColor(CGColor(red:1,green:1,blue:1,alpha:1)); c.setLineWidth(stroke); c.setLineCap(.butt); c.setLineJoin(.round)
  c.move(to:CGPoint(x:p[0].0,y:Double(N)-p[0].1)); for q in p.dropFirst() { c.addLine(to:CGPoint(x:q.0,y:Double(N)-q.1)) }
  if stroke>0 { c.strokePath() } else { c.closePath(); c.fillPath() }
  let d = c.data!.assumingMemoryBound(to:UInt8.self); return (0..<N*N).map{Double(d[$0*4+3])/255}
}
func blur(_ m: [Double]) -> [Double] { var o=m; for y in 1..<N-1 { for x in 1..<N-1 { var s=0.0; for j in -1...1 { for i in -1...1 { s+=m[(y+j)*N+x+i]*(i==0&&j==0 ? 4:(i==0||j==0 ? 2:1)) } }; o[y*N+x]=s/16 } }; return o }
let near4 = [1,-1,N,-N]
var previews:[CGImage]=[]
let args = CommandLine.arguments
for c in cuts {
  let px = load("\(args[1])/char_\(c.id)_shooter.png")
  func lum(_ i:Int)->Double { let a=px[i*4+3]; if a<8 {return 255}; return (0.3*px[i*4]+0.59*px[i*4+1]+0.11*px[i*4+2])*255/a }
  let g = mask(c.gun).map{$0>0.5}, h = mask(c.hand).map{$0>0.5}
  // từ mép đa giác lan vào tới nét viền đậm: phần lan tới không thuộc súng / tay
  // (không đi qua màu xanh của súng, và không đi sâu quá 10 điểm ảnh)
  func blue(_ i:Int)->Bool { px[i*4+3]>128 && px[i*4+2]>px[i*4]*1.9 && px[i*4+2]>90 }
  func trim(_ m:[Bool], _ seedOK:(Int)->Bool) -> [Bool] { var o=m, q:[Int]=[]
    func can(_ i:Int)->Bool { o[i] && lum(i)>=62 && !blue(i) }
    for i in N..<N*N-N where m[i] && near4.contains(where:{ !m[i+$0] && seedOK(i+$0) }) && can(i) { q.append(i) }
    for i in q { o[i]=false }
    for _ in 0..<10 { var nx:[Int]=[]; for i in q { for d in near4 { let j=i+d; if can(j) { o[j]=false; nx.append(j) } } }; q=nx }
    return o }
  let hand = trim(h){ g[$0] && !h[$0] }
  var u = g; for i in 0..<N*N where hand[i] { u[i]=true }
  var gunB = trim(u){ !u[$0] && !hand[$0] }; for i in 0..<N*N where hand[i] || !g[i] { gunB[i]=false }
  // viền và phần xanh của súng lỡ nằm ngoài đa giác thì lấy thêm vào
  let e0 = c.edge.last!, line = smooth(c.edge + [(e0.0+2,e0.1+14)]), stroke = mask(line, stroke: 9), inside = mask([(0,line[0].1)] + line + [(0,line.last!.1)])
  let low = c.gun.map{$0.1}.max()! + 3
  for k in 0..<12 { let t=gunB; for i in N..<N*N-N where !t[i] && !hand[i] && Double(i/N)<low && px[i*4+3]>0 && near4.contains(where:{t[i+$0]}) {
    if blue(i) || (k<3 && stroke[i]==0 && Double(i/N)<low-10 && (lum(i)<62 || (inside[i]==0 && px[i*4+3]<250))) { gunB[i]=true } } }
  // mảnh vụn của súng còn sót ngoài đa giác (không dính vào thân) thì trả về cho súng
  var seen=[Bool](repeating:false,count:N*N), big:[Int]=[]
  var parts:[[Int]]=[]
  for i0 in 0..<N*N where !seen[i0] && !gunB[i0] && px[i0*4+3]>0 { var st=[i0], comp:[Int]=[]; seen[i0]=true
    while let i=st.popLast() { comp.append(i); for d in near4 { let j=i+d; if j>=0 && j<N*N && !seen[j] && !gunB[j] && px[j*4+3]>0 { seen[j]=true; st.append(j) } } }
    parts.append(comp); if comp.count>big.count { big=comp } }
  for comp in parts where comp.count<big.count && comp.allSatisfy({ $0%N>290 && Double($0/N)<low }) { for i in comp { gunB[i]=true } }
  let gm = blur(gunB.map{$0 ? 1:0}), hm = blur(hand.map{$0 ? 1:0})
  var gun = px, hnd = px, body = px
  for i in 0..<N*N { for k in 0..<4 {
    // dưới bàn tay, súng kéo dài thêm một chút để khi xoay không hở
    gun[i*4+k] = px[i*4+k]*gm[i]; hnd[i*4+k] = px[i*4+k]*hm[i] } }
  // vùng phải vẽ bù
  var hole = gunB
  for _ in 0..<3 { let s=hole; for i in N..<N*N-N where !s[i] && !hand[i] && near4.contains(where:{s[i+$0]}) { hole[i]=true } }
  // phía trong thân: bên trái đường viền thân
  var fill=[Double](repeating:0,count:N*N*3), known=[Bool](repeating:false,count:N*N)
  // không lấy màu sát nét viền đậm, kẻo chỗ vẽ bù bị xám
  var inkNear=(0..<N*N).map{ px[$0*4+3]<250 || lum($0)<62 }
  for _ in 0..<4 { let t=inkNear; for i in N..<N*N-N where !t[i] && near4.contains(where:{t[i+$0]}) { inkNear[i]=true } }
  for i in 0..<N*N where !hole[i] && !inkNear[i] { let r=px[i*4],g0=px[i*4+1],b=px[i*4+2]
    if hand[i] || blue(i) || inside[i]<0.5 { continue }; if max(r,g0,b)<75 {continue}
    known[i]=true; fill[i*3]=r; fill[i*3+1]=g0; fill[i*3+2]=b }
  // lan màu từ thân vào chỗ trống
  var dom:[Int]=[]; for y in 150..<460 { for x in 200..<470 { let i=y*N+x; if !known[i] && (hole[i] || hand[i] || inside[i]>0) { dom.append(i) } } }
  var has=known; var front=dom
  while !front.isEmpty { var nx:[Int]=[],set:[(Int,Double,Double,Double)]=[]
    for i in front { var s=(0.0,0.0,0.0),n=0.0; for d in near4 where has[i+d] { let j=(i+d)*3; s.0+=fill[j]; s.1+=fill[j+1]; s.2+=fill[j+2]; n+=1 }
      if n>0 { set.append((i,s.0/n,s.1/n,s.2/n)) } else { nx.append(i) } }
    if set.isEmpty {break}; for t in set { has[t.0]=true; fill[t.0*3]=t.1; fill[t.0*3+1]=t.2; fill[t.0*3+2]=t.3 }; front=nx }
  for _ in 0..<500 { for i in dom { var n=0.0, s=(0.0,0.0,0.0); for d in near4 where has[i+d] { let j=(i+d)*3; n+=1; s.0+=fill[j]; s.1+=fill[j+1]; s.2+=fill[j+2] }
    if n>0 { fill[i*3]=s.0/n; fill[i*3+1]=s.1/n; fill[i*3+2]=s.2/n } } }
  let hs = blur(hole.map{$0 ? 1:0}), ink=[62.0,30.0,18.0]
  for i in 0..<N*N where hs[i]>0 { let a=max(inside[i],stroke[i]), s=stroke[i], w=hs[i]
    for k in 0..<3 { let col=(fill[i*3+k]*(1-s)+ink[k]*s)*a; body[i*4+k]=px[i*4+k]*(1-w)+col*w }
    body[i*4+3]=px[i*4+3]*(1-w)+255*a*w }
  // chỗ nối sát bàn tay giữ nguyên bàn tay
  let ib=image(body), ig=image(gun), ih=image(hnd)
  save(ib,"\(args[2])/char_\(c.id)_aim_body.png"); save(ig,"\(args[2])/char_\(c.id)_aim_gun.png"); save(ih,"\(args[2])/char_\(c.id)_aim_hand.png")
  if args.count>3 { for e in [-25.0,c.angle,45,75] { let t=ctx(N,N); let r=CGRect(x:0,y:0,width:N,height:N)
    t.setFillColor(CGColor(red:0.6,green:0.66,blue:0.75,alpha:1)); t.fill(r); t.draw(ib,in:r); t.saveGState()
    t.translateBy(x:c.pivot.0,y:Double(N)-c.pivot.1); t.rotate(by:(e-c.angle) * .pi/180); t.translateBy(x: -c.pivot.0,y:c.pivot.1-Double(N)); t.draw(ig,in:r); t.restoreGState(); t.draw(ih,in:r); previews.append(t.makeImage()!) } 
    let t=ctx(N,N); let r=CGRect(x:0,y:0,width:N,height:N); t.setFillColor(CGColor(red:0.6,green:0.66,blue:0.75,alpha:1)); t.fill(r); t.draw(ib,in:r); previews.append(t.makeImage()!) }
}
if args.count>3 { let s=290, per=25; var k=0
  while k*per<previews.count { let part=Array(previews[k*per..<min(previews.count,(k+1)*per)]); let rows=(part.count+4)/5; let t=ctx(5*s,rows*s); t.interpolationQuality = .high
    for (i,im) in part.enumerated() { t.draw(im,in:CGRect(x:(i%5)*s,y:(rows-1-i/5)*s,width:s,height:s)) }
    save(t.makeImage()!, args[3].replacingOccurrences(of:".png",with:"\(k).png")); k+=1 } }
