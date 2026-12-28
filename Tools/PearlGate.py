"""Run python3 Tools/PearlGate.py. Art Deco gate in metres, with moving infill."""
from SeatInstruments import PALETTE, STORY, parts, node, face, box, lathe, write, pi, sin, cos

def build():
    parts.clear()
    PALETTE.update({'Office silver':('E7E7E7',.42),'Wire':('E7E7E7',.42),
                    'Nacre':('DAD7C7',.59),'Smoke':('718B9C',.72),'Amber':('BC966C',.68)})
    silver='Office silver'
    def block(x,y,z,w,h,d,b=.005):
        box(silver,(x,y,z),(w,h,d),b,b*1.5,steps=1)

    # Faceted, raised ribs. The central ridge catches light on both sides of the gate.
    def petal(x,y,z,angle,length,width,foot,rise):
        c,s=cos(angle),sin(angle)
        def point(dx,dy,dz=0):
            return (x+dx*c+dy*s,y+dy*c-dx*s,z+(dz if z>0 else -dz))
        a,b=point(-foot/2,0),point(foot/2,0)
        u,v=point(-width/2,length),point(width/2,length)
        p,q=point(0,.002,rise*.32),point(0,length-.012,rise)
        for tri in ((a,b,p),(a,p,q),(a,q,u),(p,b,v),(p,v,q),(u,q,v)):
            face(silver,*(tri if z<0 else tri[::-1]))
    def fan(x,y,z,scale,spread):
        for i in range(-3,4):
            angle=i*spread
            petal(x+.012*i*scale,y,z,angle,(.181-.018*abs(i))*scale,
                  (.053-.004*abs(i))*scale,.01*scale,.031*scale)
        block(x,y-.008*scale,z,.133*scale,.029*scale,.032*scale,.003)
    node('Piers')
    for x in (-1.40,1.40):
        block(x,.582,0,.284,1.095,.207,.012)
        for y,w,h,d in ((.03,.428,.060,.318),(.078,.372,.041,.269),(.167,.323,.144,.233),
                         (1.122,.323,.091,.247),(1.174,.369,.033,.285),(1.205,.306,.032,.242),
                         (1.237,.238,.035,.188),(1.269,.166,.032,.143)):
            block(x,y,0,w,h,d,.006)
        lathe(silver,(x,1.282,0),[(0,0),(.047,0),(.099,.128),(.022,.224),(0,.247)],8)
        for z in (-1,1):
            # An integral inscription field, on the left pillar only.
            if x<0:
                block(x,.771,z*.119,.290,.104,.046,.006)
                block(x,.771,z*.143,.263,.084,.009,.002)
            fan(x,.865,z*.106,1.25,.196)
            H=.345 if x<0 else .676
            for i in (-1,0,1):
                petal(x+i*.017,.843,z*.105,pi-i*.078,H*(1-.28*abs(i)),.016,.025,.022)
            for i in (-1,0,1):
                petal(x+i*.064,.102,z*.117,0,.21-.037*abs(i),.104 if not i else .067,.054,.026)
            for dx in (-.119,.119):
                block(x+dx,.661,z*.104,.012,.83,.013,.002)
    node('Portcullis')
    for y in (.13,1.058):
        block(0,y,0,2.547,.151,.077)
        for offset in (-.068,.068):block(0,y+offset,0,2.55,.032,.114)
        for z in (-1,1):
            fan(0,y-.048,z*.04,.69,.318)
            for side in (-1,1):
                for i in range(4):
                    h=.026*(4-i)
                    block(side*(1.227-.036*i),y-.053+h/2,z*.044,.038,h,.024,.002)
    # Same eight-sided profiles, offsets and material order as PearlArch.MakeCurtainStrand.
    # Group all strands into four draw calls, keeping the exported GLB self-contained.
    node('Strands')
    height=.760
    steps=int((height-.02)/.084)
    for j in range(-8,9):
        x=j*.143
        lathe('Wire',(x,.214,0),[(.0038,0),(.0038,height)],4)
        for i in range(steps):
            k=(i+abs(j)*3)%12
            end=i==steps-1
            mat='Amber' if not i or end or k==5 else 'Smoke' if k%3==1 else 'Nacre'
            r=.025*(1.15 if end else .82+.095*(k%4))
            h=r*(1.46 if end else .67 if mat=='Amber' else 1.03)
            y=.974-i*(height-.028)/steps-.032
            lathe(mat,(x,y,0),[(0,-h),(.32*r,-h),(r,-.55*h),(.94*r,.59*h),(.33*r,h),(0,h)],8)
    write(STORY/'PearlGate.glb')

if __name__=='__main__':build()
