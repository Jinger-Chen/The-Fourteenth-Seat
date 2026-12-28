"""Build the portable GLB props used directly by the player, in metres.
Run python3 Tools/SeatInstruments.py from the repo root. No dependencies.
Each moving part is a root node with its origin on the mechanical pivot.
The viewer faces the +Z side, Y up. The Unity reader reflects Z on import.
"""
import json
from math import sin, cos, pi, sqrt, radians, dist, atan2
from pathlib import Path
from struct import pack

STORY = Path('Assets/StreamingAssets/Story')
PALETTE = {
    'Onyx': ('171B23', .48), 'Rubber': ('211F20', .06),
    'Nickel': ('D5D2C6', .90), 'Pewter': ('888986', .83),
    'Gold': ('D7A45A', .87), 'Light gold': ('FFE5A1', .79), 'Bronze': ('80502C', .82),
    'Ivory': ('FFF5D8', .14), 'Ink': ('151A2C', .16), 'Garnet': ('AE2630', .43),
    'Crimson': ('E3483F', .28), 'Merlot': ('621A28', .46), 'Pearl': ('F9EACE', .58),
    'Midnight': ('293951', .73), 'Coal': ('0B101B', .23),
    'Lapis': ('1B4376', .51), 'Ocean': ('197183', .44), 'Jade': ('39B3AB', .41),
    'Crystal': ('94DACF', .58), 'Abyss': ('092E3A', .42), 'Bakelite': ('302934', .15),
    'Plate': ('FFFDF4', .08), 'Slate': ('4E5F70', .72)
}
X, Y, Z, O = (1,0,0), (0,1,0), (0,0,1), (0,0,0)
def add(a,b): return tuple(x+y for x,y in zip(a,b))
def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def mul(a,f): return tuple(v*f for v in a)
def unit(v): return mul(v,1/dist(v,O))
def cross(a,b):
    x,y,z=a; u,v,w=b
    return (y*w-z*v,z*u-x*w,x*v-y*u)
def basis(n):
    y=unit(n)
    x=unit(cross(y, Z if abs(y[2])<.96 else (0,-1,0)))
    return x,y,cross(x,y)
def local(p,x,y,z,q):
    return add(p,add(mul(x,q[0]),add(mul(y,q[1]),mul(z,q[2]))))
def node(name,origin=O):
    global active,anchor
    assert name not in parts
    anchor=origin
    active={}
    parts[name]=(origin,active)

def face(m,*vs):
    # Flat faces on purpose. Narrow planar highlights match the gallery props.
    a,b,c=vs[:3]
    n=cross(sub(b,a),sub(c,a))
    if dist(n,O)<1e-11:
        if len(vs)>3: face(m,a,c,vs[3])
        return
    n=unit(n)
    bank,verts,ix=active.setdefault(m,({},[],[]))
    ids=[]
    for v in vs:
        data=tuple(round(x,7) for x in sub(v,anchor)+n)
        if data not in bank:
            bank[data]=len(verts); verts.append(data)
        ids.append(bank[data])
    ix.extend(ids[:3])
    if len(ids)==4 and ids[2]!=ids[3] and ids[0]!=ids[3]: ix.extend((ids[0],ids[2],ids[3]))
def band(m,a,b,wrap=True):
    for k in range(len(a) if wrap else len(a)-1):
        j=(k+1)%len(a)
        face(m,a[k],a[j],b[j],b[k])
def lathe(m,p,profile,n=32,axis=Y,stretch=1,turn=0):
    x,y,z=basis(axis)
    def ring(r,h):
        return [local(p,x,y,z,(sin(a)*r,h,cos(a)*r*stretch)) for a in (turn+2*pi*i/n for i in range(n))]
    rings=[ring(*rh) for rh in profile]
    for a,b in zip(rings,rings[1:]):band(m,a,b)
def disc(m,p,r,h,n=32,axis=Y,b=0):
    b=min(b,h*.49,r*.45)
    edges=[(r-b,-h/2),(r,-h/2+b),(r,h/2-b),(r-b,h/2)] if b else [(r,-h/2),(r,h/2)]
    lathe(m,p,[(0,-h/2)]+edges+[(0,h/2)],n,axis)
def ball(m,p,r,n=12,h=1):
    lathe(m,p,[(r*cos(a),r*h*sin(a)) for a in (pi*(i/(n//2)-.5) for i in range(n//2+1))],n)
def box(m,p,s,b=.001,rad=.002,frame=(X,Y,Z),steps=4):
    w,h,d=s; w/=2;h/=2;d/=2
    rad=min(rad,w*.999,d*.999)
    b=min(b,rad*.9,h*.85)
    def ring(v,y):
        q=[]
        for i,(u,t) in enumerate(((1,1),(1,-1),(-1,-1),(-1,1))):
            for j in range(steps+1):
                a=pi*.5*(i+j/steps)
                q.append(local(p,*frame,(u*(w-rad)+sin(a)*(rad-v),y,t*(d-rad)+cos(a)*(rad-v))))
        return q
    rings=[ring(b,-h),ring(0,-h+b),ring(0,h-b),ring(b,h)] if b else [ring(0,-h),ring(0,h)]
    for a,c in zip(rings,rings[1:]):band(m,a,c)
    for j in range(len(rings[0])):
        face(m,add(p,mul(frame[1],h)),rings[-1][j-1],rings[-1][j])
        face(m,add(p,mul(frame[1],-h)),rings[0][j],rings[0][j-1])
def tube(m,path,r,n=10):
    circles=[]
    for i,p in enumerate(path):
        axis=unit(sub(path[min(i+1,len(path)-1)],path[max(0,i-1)]))
        if not i: x,y,z=basis(axis)
        else: x=unit(cross(axis,z));z=cross(x,axis)
        rr=r[i] if isinstance(r,list) else r
        circles.append([add(p,add(mul(x,rr*sin(2*pi*j/n)),mul(z,rr*cos(2*pi*j/n)))) for j in range(n)])
        if i: band(m,circles[-2],circles[-1])
    for j in range(n):
        face(m,path[0],circles[0][j],circles[0][j-1])
        face(m,path[-1],circles[-1][j-1],circles[-1][j])
def curved(ctrl,n=12):
    out=[]
    for i in range(len(ctrl)-1):
        a=ctrl[max(i-1,0)];b=ctrl[i];c=ctrl[i+1];d=ctrl[min(i+2,len(ctrl)-1)]
        for j in range(n):
            t=j/n
            out.append(tuple(.5*(2*v+(w-u)*t+(2*u-5*v+4*w-q)*t*t+(3*v-3*w+q-u)*t**3)
                             for u,v,w,q in zip(a,b,c,d)))
    return out+[ctrl[-1]]
def bezel(m,p,r,thick,axis=Y,n=40):
    b=thick
    lathe(m,p,[(r-b,-b*.45),(r,-b*.45),(r+b*.2,0),(r-b*.13,b*.45),
               (r-b*.79,b*.45),(r-b,b*.20),(r-b,-b*.45)],n,axis)
def write(path, *, iridescent=None):
    blob=bytearray()
    doc={'asset':{'version':'2.0','generator':'The Fourteenth Seat / SeatInstruments'},
         'scene':0,'scenes':[{'nodes':list(range(len(parts)))}],
         'nodes':[],'materials':[],'meshes':[],'accessors':[],'bufferViews':[]}
    def put(data,components,kind):
        while len(blob)%4: blob.append(0)
        start=len(blob)
        fmt='<'+str(components)+('H' if kind==5123 else 'f')
        for row in data: blob.extend(pack(fmt,*row))
        i=len(doc['accessors'])
        doc['bufferViews'].append(dict(buffer=0,byteOffset=start,byteLength=len(blob)-start))
        acc=dict(bufferView=i,componentType=kind,count=len(data),type='VEC3' if components==3 else 'SCALAR')
        if components==3:acc.update(min=list(map(min,zip(*data))),max=list(map(max,zip(*data))))
        doc['accessors'].append(acc)
        return i
    colors={}
    for name,(pos,surfaces) in parts.items():
        primitives=[]
        doc['nodes'].append(dict(name=name,translation=pos,mesh=len(doc['meshes'])))
        doc['meshes'].append(dict(name=name,primitives=primitives))
        for m,(_,v,ix) in surfaces.items():
            if m not in colors:
                colors[m]=len(colors)
                hexval,metal=PALETTE[m]
                tint=[round(((c/255+.055)/1.055)**2.4,6) if c>10 else c/3294.6 for c in bytes.fromhex(hexval)]
                doc['materials'].append(dict(name=m,doubleSided=True,pbrMetallicRoughness=dict(baseColorFactor=tint+[1],
                    metallicFactor=metal,roughnessFactor=.24 if metal>.4 else .52)))
                if m==iridescent:
                    finish=doc['materials'][-1]
                    finish['pbrMetallicRoughness']['roughnessFactor']=.27
                    finish['extensions']={'KHR_materials_iridescence':dict(iridescenceFactor=.18,
                        iridescenceIor=1.33,iridescenceThicknessMaximum=390)}
                    doc['extensionsUsed']=list(finish['extensions'])
            assert max(ix)<65535 and len(ix)%3==0
            primitives.append(dict(material=colors[m],attributes=dict(POSITION=put([p[:3] for p in v],3,5126),
                    NORMAL=put([p[3:] for p in v],3,5126)),indices=put([(i,) for i in ix],1,5123)))
    while len(blob)%4:blob.append(0)
    doc['buffers']=[{'byteLength':len(blob)}]
    js=json.dumps(doc,separators=(',',':')).encode('utf8');js+=b' '*(-len(js)%4)
    path.write_bytes(pack('<4sIII4s',b'glTF',2,28+len(js)+len(blob),len(js),b'JSON')+js+pack('<I4s',len(blob),b'BIN\0')+blob)
    print(path.name,len(parts),'nodes',sum(len(d[2])//3 for _,g in parts.values() for d in g.values()),'triangles',path.stat().st_size,'bytes')

def radial(a):return (sin(a),0,cos(a))
def orbit(p,r,a):return add(p,mul(radial(a),r))
def scale_face(p,axis,r):
    frame=basis(axis)
    def at(a,h,t):return local(p,*frame,(r*h*sin(a),t,-r*h*cos(a)))
    disc('Pewter',p,r,.021,36,axis,.004)
    disc('Ivory',add(p,mul(axis,.011)),r*.91,.006,36,axis)
    bezel('Gold',add(p,mul(axis,.014)),r,.008,axis)
    for i in range(-10,11):
        a=radians(i*12)
        tube('Garnet' if i>6 else 'Ink',[at(a,.61 if i%5==0 else .70,.0155),at(a,.79,.0155)],.0013 if i%5==0 else .0008,5)
    tube('Garnet',[at(-2.12,.24,.017),at(1.03,.71,.017)],.003,7)
    disc('Gold',add(p,mul(axis,.019)),.007,.005,12,axis)

def trolley(silver):
    parts.clear()
    node('Chassis')
    # A low shoe with inset wheels, two nickel lips and a charcoal bumper.
    for x in (-.27,.27):
        for z in (-.18,.18):
            disc('Rubber',(x,.042,z),.042,.045,14,X,.006)
    lathe('Onyx',O,[(0,.031),(.41,.031),(.489,.047),(.497,.062),(.493,.079),(.461,.088),(0,.088)],48)
    bezel('Nickel',(0,.058,0),.495,.009,n=48)
    lathe('Pewter',O,[(.24,.078),(.34,.086),(.31,.105),(.29,.137)],40)
    shell='Nickel' if silver else 'Midnight'
    rr=.444;cy=.498
    def globe(lo,hi,count):
        return [(rr*cos(a),cy+rr*sin(a)) for a in (radians(lo+(hi-lo)*i/count) for i in range(count+1))]
    lathe('Nickel',O,globe(-65,-8,7),36)
    lathe(shell,O,globe(-1,90,10),36)
    lathe('Onyx',O,[(.437,.431),(.449,.441),(.449,.489),(.445,.498)],48)
    for y in (.438,.491):
        bezel('Gold' if silver else 'Nickel',(0,y,0),.454,.012,n=48)
    for i in range(48):
        a=pi*i/24;v=radial(a);p=orbit((0,.465,0),.452,a)
        if silver or i%2:
            disc('Gold' if silver else 'Pewter',p,.017,.01,10,v,.002)
            ball('Pearl' if silver else 'Crystal',add(p,mul(v,.005)),.014,10)
        else:
            # Bevel-set marquise inlays with individually cut facets.
            x,y,z=basis(v)
            def stone(width,height,lift):
                return [local(p,x,y,z,q) for q in ((width,lift,0),(0,lift,-height),(-width,lift,0),(0,lift,height))]
            band('Nickel',stone(.036,.019,-.003),stone(.031,.016,.005))
            band('Pearl',stone(.031,.016,.005),stone(.021,.008,.010))
            band('Crystal',stone(.021,.008,.010),[add(p,mul(v,.013))]*4)
    # Angled twin steel push rails with a black grip.
    for side in (-1,1):
        z=.167*side
        trace=[(.372,.484,z),(.438,.52,z),(.484,.591,z),(.519,.81,z),(.54,.911,z),(.575,.953,z),(.661,.962,z)]
        tube('Nickel',curved(trace,5),.019,10)
        ball('Nickel',trace[-1],.027)
        disc('Gold',(.654,.962,z*.94),.028,.023,18,Z,.003)
    disc('Rubber',(.655,.962,0),.028,.303,18,Z,.003)
    for i in range(-5,6):disc('Onyx',(.655,.962,i*.024),.0287,.0035,18,Z)
    # Softly rounded carrying fin. The vents are tangential to the sphere.
    disc('Pewter',(0,.93,0),.112,.023,32,Y,.006)
    disc('Nickel',(0,.945,0),.086,.02,28,Y,.005)
    tube('Nickel',curved([(-.102,.923,0),(-.066,.969,0),(.003,.999,0),(.108,1.006,0)],5),[.038-i*.00165 for i in range(16)],12)
    for i in range(3): box('Onyx',(-.085+i*.009,.944+i*.013,.036),(.048,.007,.008),.001,.003)
    for i in range(4):
        y=.354-.043*i;z=sqrt(rr**2-(y-cy)**2);width=.244-i*.018
        path=[(x,y,sqrt(z*z-x*x)) for x in [width*(j/16-.5) for j in range(17)]]
        tube('Pewter',[add(q,(0,-.006,.001)) for q in path],.012,8)
        tube('Onyx',[add(q,(0,.001,.003)) for q in path],.010,8)
    # Brush cassettes: conform the oval sockets to the curvature of the metal.
    def mount(a,u,v,lift):
        radius=rr+lift
        return orbit((0,v,0),sqrt(radius**2-(v-cy)**2),a+u/.405)
    for i,a in enumerate((.055,.437)):
        def capsule(w,l):
            edge=[]
            for sign,start in [(1,-pi/2),(-1,pi/2)]:
                for j in range(13):
                    t=start+j*pi/12
                    edge.append(mount(a,w*sin(t),.675+sign*.119+w*cos(t),l))
                for j in range(1,12):
                    edge.append(mount(a,w*sign,.675+sign*.119*(1-j/6),l))
            return edge
        band('Pewter',capsule(.079,.001),capsule(.076,.012))
        band('Nickel',capsule(.076,.012),capsule(.067,.014))
        band('Rubber',capsule(.067,.014),capsule(.063,.006))
        # Conformal black lining, tessellated along its height.
        for j in range(26):
            lo=-.181+j*.362/26;hi=lo+.362/26
            def strip(t):
                w=sqrt(.064**2-max(0,abs(t)-.119)**2)
                return [mount(a,w*(k/3-1),.675+t,.0065) for k in range(7)]
            band('Coal',strip(lo),strip(hi),False)
        peg=add(mount(a,0,.675,.035),mul(unit(add(Y,mul(radial(a),-.43))),.122))
        tube('Bronze',[mount(a,0,.786,.004),peg],.007)
        ball('Gold',peg,.012)
    d=unit((-.44,.41,.8))
    scale_face(add((0,cy,0),mul(d,.458)),d,.079)
    disc('Pewter',add((0,cy,0),mul(d,.443)),.076,.034,24,d,.004)
    # Corrugated suction hose from the bayonet fitting down into its shoe.
    nozzle=unit((-.86,.26,.40))
    inlet=add((0,cy,0),mul(nozzle,.437))
    for t,r,m in [(.002,.092,'Pewter'),(.023,.088,'Nickel'),(.044,.077,'Gold'),(.063,.073,'Rubber')]:
        disc(m,add(inlet,mul(nozzle,t)),r,.029,22,nozzle,.004)
    path=curved([add(inlet,mul(nozzle,.057)),(-.545,.616,.265),(-.605,.493,.293),
                 (-.615,.283,.30),(-.565,.171,.30),(-.485,.153,.29),(-.42,.208,.268),(-.394,.343,.243)],16)
    tube('Rubber',path,[.057+.006*cos(i*pi/2) for i in range(len(path))],14)
    joint=unit((.75,.50,-.46))
    tube('Pewter',curved([path[-1],add(path[-1],(0,.031,0)),add(path[-1],mul(joint,.107))],5),.056,14)
    disc('Pewter',path[-1],.07,.057,20,Y,.009)
    disc('Nickel',add(path[-1],(0,.017,0)),.071,.013,20,Y,.002)
    box('Onyx',(-.372,.10,.264),(.282,.109,.199),.022,.039)
    box('Nickel',(-.372,.055,.264),(.304,.023,.217),.007,.047)
    # Inset white work tag. Its changing inscription is supplied by the story.
    box('Gold',(-.372,.110,.366),(.214,.009,.068),.002,.012,basis(Z))
    box('Plate',(-.372,.110,.372),(.20,.005,.055),.001,.009,basis(Z))
    # Hoof switch: 200 by 240 mm at the outer rim, common to both finishes.
    p=(.185,.094,.417)
    disc('Pewter',(.185,.079,.317),.031,.148,14,X,.005)
    def shoe(w,l,y):
        angles=[radians(-144+288*j/32) for j in range(33)] + [-pi/2,pi/2]
        return [add(p,(w*sin(a),y,l*cos(a) if abs(a)<2.51 else -l)) for a in sorted(angles)]
    edges=[shoe(.095,.117,-.009),shoe(.10,.12,-.003),shoe(.10,.12,.004),
           shoe(.096,.117,.008),shoe(.074,.093,.008),shoe(.071,.09,.004),shoe(.071,.09,-.009)]
    for i,(a,b) in enumerate(zip(edges,edges[1:])):band('Light gold' if i==2 else 'Gold',a,b,False)
    for j in (0,-1):
        for k in range(1,len(edges)-1): face('Bronze',edges[0][j],edges[k][j],edges[k+1][j])
    lathe('Rubber',p,[(0,-.009),(.082,-.009),(.082,.002),(0,.002)],32,Y,1.23)
    for z in (-.036,0,.036):box('Gold',add(p,(0,.003,z)),(.115,.003,.007))
    for i,a in enumerate((.437,.055)):
        node('Brush' if i==0 else 'Spare',mount(a,0,.675,.035))
        x=radial(a+pi/2);front=radial(a)
        # A diagonal hanger that follows the sloping brush well.
        up=unit(add(Y,mul(front,-.43)));frame=(x,up,cross(x,up))
        def at(u,v,z=0):return local(anchor,*frame,(u,v,z))
        tube('Ivory',[at(0,-.085),at(0,.117)],.011,10)
        bezel('Ivory',at(0,.122),.021,.009,frame[2],16)
        box('Ivory',at(0,-.085),(.094,.024,.033),.004,.011,frame)
        for k in range(-4,5):
            box('Pearl',at(.009*k,-.122),(.0077,.055,.024),.001,.002,frame,1)
    write(STORY/('OrbitalSilver.glb' if silver else 'Orbital.glb'))

parts={}
# Four fixed reflector lips, three independently indexed drums and a sprung lid.
# Dimensions in metres. The little indices belong to the frame, not the drums.
def press():
    parts.clear()
    # Same neutral silver as the office shell. Shadow only inside the cuts.
    for label,tone in {'Argent':'E7','Recess':'6F','Flute':'94','Etch':'31','Hoof hollow':'56'}.items():
        PALETTE[label]=(tone*3,.42)
    signs=json.loads(Path('HouySigns.json').read_text())
    # Half-sector offset leaves a single uninterrupted facet at the front.
    def circle(r,h,n=24):
        return [orbit((0,h,0),r,(i-.5)*2*pi/n) for i in range(n)]
    def shell(points,mats):
        assert len(points)==len(mats)+1
        for a,b,m in zip(points,points[1:],mats):band(m,circle(*a),circle(*b))
    node('Case')
    disc('Recess',(0,.004,0),.245,.008,48,Y,.002)
    disc('Recess',(0,.139,0),.169,.274,48)
    for i in range(4):
        r=.27-.015*i
        h=.006+.081*i
        # Alternate bright and grey planes; the three narrow shelves catch the
        # shadow from the flutes. The upper rim leaves room for the seal to move.
        profile=[(.168,h),(r-.022,h),(r-.003,h+.006),(r,h+.010),
                 (r,h+.017),(r-.012,h+.031),(r-.027,h+.038)]
        mats=['Recess','Argent','Argent','Argent','Argent','Argent']
        if i==3:
            profile.extend([(.185,h+.041),(.177,h+.042),(.175,h+.041),(.175,h)])
            mats+=['Argent','Argent','Argent','Recess']
        else:
            profile.extend([(r-.040,h+.038),(.168,h+.038),(.168,h)])
            mats+=['Argent','Recess','Recess']
        shell(profile,mats)
        if i:
            box('Recess',(0,h+.0135,r*cos(pi/24)),(.003,.006,.001),.0001,.00025,steps=1)

    # Cut the actual alphabet used in the gallery into each moving plaque.
    # The three tracks are keyed to opinions, attachment and evidence in SeatPress.cs.
    def tile(a,kind):
        v=radial(a);tx=(cos(a),0,-sin(a))
        p=orbit((0,cy,0),radius+.009,a)
        def at(x,y,d):return local(p,tx,Y,v,(x,y,d))
        box('Recess',at(0,0,-.002),(.046,.039,.016),.001,.003,(tx,Y,v),2)
        box('Argent',at(0,0,.007),(.043,.036,.004),.001,.0018,(tx,Y,v),2)
        for stroke in signs[kind]:
            path=[at((x-6)*.00185,(8-y)*.00182,.0091) for x,y in stroke]
            for left,right in zip(path,path[1:]):
                tube('Etch',[left,right],.00162,6)
            for joint in path[1:-1]:disc('Etch',joint,.0016,.0016,8,v)
    for i,(name,marks) in enumerate((
            ('Opinion',('strike','brace','mirror')),('Filing',('absence','hold')),
            ('Evidence',('track','leaf','volume','threshold','countermark')))):
        cy=.2275-i*.081
        radius=.192+i*.015
        node(name,(0,cy,0))
        lathe('Flute',anchor,[(.170,-.0212),(radius,-.0212),(radius,.0212),(.170,.0212),(.170,-.0212)],60)
        for j in range(60):
            a=2*pi*j/60
            if min(j%(60//len(marks)),(-j)%(60//len(marks)))<=1:continue
            box('Argent',orbit(anchor,radius+.0018,a),(.0055,.041,.0065),
                .00032,.0004,((cos(a),0,-sin(a)),Y,radial(a)),1)
        for j,kind in enumerate(marks):tile(2*pi*j/len(marks),kind)

    # The horseshoe is an actual channel in a continuous top face. The 20 x 24
    # cm contact area shares the horse scale used by the other furniture.
    node('Seal',(0,.291,0))
    shell([(.170,.273),(.174,.275),(.174,.289),(.172,.291),(.151,.293)],
          ['Argent','Recess','Argent','Argent'])
    n=96
    outer=circle(.151,.293)
    # Interpolate around the 24-gon in four substeps to avoid T-shaped holes.
    perimeter=[]
    for j in range(n):
        q=(j+2)//4
        f=((j+2)%4)*.25
        perimeter.append(add(mul(outer[q%24],1-f),mul(outer[(q+1)%24],f)))
    # Full U with straight heel faces, a deep bevel and six nail seats.
    # Paired paths run from the right heel around the toe to the left heel.
    def shoe(side):
        return curved([(x,.293,z) for x,z in side]+[(-x,.293,z) for x,z in side[-2::-1]],8)
    rim=shoe([(.078,.108),(.096,.057),(.101,.0),(.091,-.057),(.055,-.101),(0,-.119)])
    core=shoe([(.04,.108),(.059,.050),(.063,.0),(.055,-.041),(.034,-.070),(0,-.080)])
    band('Argent',perimeter[8:89],rim,False)
    band('Argent',core,[(0,.293,0)]*len(core))
    front=[(-.078+.038*j/4,.293,.108) for j in range(4)]
    front+=[(-.04+.01*j,.293,.108) for j in range(8)]
    front+=[(.04+.038*j/4,.293,.108) for j in range(5)]
    band('Argent',perimeter[88:]+perimeter[:9],front,False)
    def rail(t,h):
        return [add(add(mul(a,1-t),mul(b,t)),(0,h-.293,0)) for a,b in zip(rim,core)]
    layers=[rim,rail(.09,.286),rail(.17,.286),rail(.23,.290),
            rail(.77,.290),rail(.83,.286),rail(.91,.286),core]
    for mat,a,b in zip(['Recess','Hoof hollow','Flute','Flute','Recess','Hoof hollow','Recess'],layers,layers[1:]):
        band(mat,a,b,False)
        for k in (0,-1):
            face('Recess',a[k],b[k],(b[k][0],.293,.108),(a[k][0],.293,.108))
    mid=rail(.5,.2901)
    for j in (6,14,22):
        for k in (j,-1-j):
            disc('Etch',mid[k],.0052,.0006,8,Y,.0002)
    write(STORY/'SeatPress.glb')

if __name__=='__main__':
    trolley(False)
    trolley(True)
    press()
