"""Run python3 Tools/PearlGate.py. Art Deco gate in metres, with moving infill."""
from random import Random
from SeatInstruments import PALETTE, STORY, parts, node, face, box, lathe, write, pi, sin, cos

def build():
    parts.clear()
    shells={'Nacre':'F1F1EF','Jade':'338664'}
    PALETTE.update({'Office silver':('E7E7E7',.42),'Wire':('E7E7E7',.42)})
    PALETTE.update({name:(color,.21) for name,color in shells.items()})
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
    # The wires stay taut. Fit the pearls by their physical heights, sharing
    # the leftover wire between groups of beads rather than aligning rows.
    node('Strands')
    height=.760
    # Radius and half-height, in millimetres. The last cut is an oval drop.
    cuts=[(12,10),(17,15),(23,22),(28,27),(32,33),(28,38)]
    for j in range(-15,16):
        x=j*.0795
        lathe('Wire',(x,.214,0),[(.0031,0),(.0031,height)],5)
        rng=Random(1729+j)
        # One focal bead per group, separated by a pair of smaller pearls.
        groups=[[0,2,4,1],[3,0,2,3],[1,5,2,0]]
        rng.shuffle(groups)
        order=[]
        for group in groups:
            order.extend(group if rng.random()<.5 else reversed(group))
        phase=rng.randrange(len(order))
        order=order[phase:]+order[:phase]
        # Prevent repeated tiny spacers at the joins.
        for i in range(1,len(order)):
            if order[i]==order[i-1]==0:order[i]=2
        gap=[rng.uniform(.38,1.42) for _ in range(len(order)+1)]
        for i,cut in enumerate(order):
            if cut==0:gap[i]*=.48
        slack=height-sum(.002*cuts[k][1] for k in order)
        assert slack>0
        # Two separated jade accents per strand. Keep the previous angles
        # and geometry by drawing the same two values per bead as before.
        finish=[(rng.random(),rng.random()*pi/4) for _ in order]
        priority=sorted(range(len(order)),key=lambda i:finish[i][0])
        first=priority[0]
        second=next(i for i in priority if abs(i-first)>=4)
        y=.974
        for i,cut in enumerate(order):
            r,h=(m*.001 for m in cuts[cut])
            y-=slack*gap[i]/sum(gap)+h
            assert .214<y-h<y+h<.974
            tone='Jade' if i in (first,second) else 'Nacre'
            profile=[(0,-h),(.32*r,-h),(.83*r,-.64*h),(r,-.07*h),(.86*r,.58*h),(.33*r,h),(0,h)]
            lathe(tone,(x,y,0),profile,8,turn=finish[i][1])
            y-=h
    write(STORY/'PearlGate.glb',polished=shells)

if __name__=='__main__':build()
