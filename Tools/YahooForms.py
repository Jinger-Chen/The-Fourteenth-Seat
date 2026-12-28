"""Build the three Yahoos from the original Furnishings.bin. Python 3, no dependencies.
Sculpt in mm around the existing floor pivot. Forward is -X, Y is up.
Run from any directory. --glb DIR also writes the relaxed, editable models.
"""
from pathlib import Path
from math import cos, sin, tau, sqrt, radians
import argparse
import json
import struct

ROOT = Path(__file__).resolve().parents[1]
STORY = ROOT / "Assets/StreamingAssets/Story"

def sub(a,b): return tuple(i-j for i,j in zip(a,b))
def cross(a,b):
    x,y,z=a
    u,v,w=b
    return y*w-z*v,z*u-x*w,x*v-y*u
def dot(a,b): return sum(i*j for i,j in zip(a,b))
def unit(a):
    length=sqrt(dot(a,a))
    return tuple(i/length for i in a) if length else (0,0,0)
def ramp(a,b,x):
    t=max(0,min(1,(x-a)/(b-a)))
    return t*t*(3-2*t)

def original():
    # Keep the pivot from FurnishGallery.cs even when the new hairstyle is taller.
    with (ROOT/'Furnishings.bin').open('rb') as f:
        def count(): return struct.unpack('<I',f.read(4))[0]
        def name(): return f.read(count()).decode()
        for _ in range(count()):
            obj=name()
            parts=[]
            for _ in range(count()):
                label=name()
                name()
                f.read(20)
                size=count()*32
                if obj=='耶胡':
                    parts.append((label,list(struct.iter_unpack('<fff20x',f.read(size)))))
                else: f.seek(size,1)
            if obj=='耶胡': break
    if len(parts)!=24 or 'Umber' not in parts[14][0] or 'Cedar' not in parts[18][0]:
        raise ValueError("Unexpected body or material layout")
    px,_,pz=[(min(a)+max(a))/2 for a in zip(*(v for _,ps in parts for v in ps))]
    for index,(_,ps) in enumerate(parts):
        for k in range(0,len(ps),3):
            tri=[((x-px)*1000,y*1000,(z-pz)*1000) for x,y,z in ps[k:k+3]]
            head=5<=index<20 or (index<=3 and min(p[1] for p in tri)>1415 and min(p[0] for p in tri)>39)
            yield index,head,tri

# 0–13 skin and face, 14–17 hair, 18–19 beard, 20–23 hide, 24–26 cloth.
DYESTUFF={
 7: """B97450 C88257 D38F62 D99366 A86141 D99061 C37856 B36947 EEDCBF 3C291D 603729 CE7B56 B26644 784333
       612F21 995939 82442B 723522 6A3424 81462C 264847 304D49 406560 698276 B9823B E7B85C 80512C""",
 9: """9D583B B06A44 C17B4B C98656 945237 C57F50 B86142 9F5336 EBD2AE 36231F 40271F BD6F43 A55635 59311F
       33211E 563429 4C3025 412820 452A21 593527 574529 49422B 65633A 8A8154 AA532E DC8E40 713323""",
 15:"""925A43 A96D50 B87E60 C28A67 864E39 BD8060 B6674C A4553B DACDB3 322728 63594F B97658 97533A 593728
       57544F 999181 797669 66645D 948C7D BDB3A0 542D25 60362D 844637 A66246 5B4331 B58E59 412C23"""
}

class Figure:
    def __init__(self,number,body,relaxed):
        self.number=number
        self.palette=[bytes.fromhex(c) for c in DYESTUFF[number].split()]
        self.faces=[]
        self.relaxed=relaxed
        for slot,head,tri in body:
            if number!=9 and 14<=slot<=19: continue
            if slot==10:  # eyebrows pivot up at the inner end on 07, heavier on 15
                if number==7:
                    tri=[(x,1621+(y-1621)*.75+12-abs(z)*.21,z) for x,y,z in tri]
                if number==15:
                    tri=[(x-6,1620+(y-1620)*1.2-abs(z)*.07,z*1.06) for x,y,z in tri]
            if slot in (8,9):
                if number==15:tri=[(x,1584+(y-1584)*.83,z) for x,y,z in tri]
                if number==7:tri=[(x-1,1584+(y-1584)*1.06,z) for x,y,z in tri]
            if slot in (6,7):
                tri=[(x+(6 if number==7 else -5 if number==15 else 0)*(1-ramp(0,60,x)),y,z) for x,y,z in tri]
            if slot==13 and number==7:
                tri=[(x,y-abs(z)*.14,z) for x,y,z in tri]
            if number==9 and slot in (18,19):
                tri=[(x,1493+(y-1493)*.88,z*1.1) for x,y,z in tri]
            self.face(slot,tri,head)
        if number==7:self.apprentice()
        if number==9:self.cleaner()
        if number==15:self.elder()

    def shape(self,p,head):
        x,y,z=p
        if head:
            if self.number==7:
                z*=.95-.075*(1-ramp(1430,1550,y))
                x=190+(x-190)*.96
            elif self.number==15:
                z*=1.06
                a=radians(6)
                x,y=202+(x-230)*cos(a)-(y-1360)*sin(a),1343+(x-230)*sin(a)+(y-1360)*cos(a)
            return x,y,z
        # Preserve fingers and all attachment points on the two animated actors.
        raised=ramp(48,-72,x)*ramp(1090,1250,y)
        if self.relaxed and raised:
            # Relax the index finger, leaving the pointing pose intact in the action copy.
            curl=ramp(-410,-464,x)*ramp(1495,1520,y)
            x+=17*curl
            y-=25*curl
            z+=7*curl
            # Rotate the free arm down, with a slight bend towards the waist.
            angle=radians({7:86,9:78,15:98}[self.number]*raised)
            a,b=x-29,y-1304
            x=29+cos(angle)*a-sin(angle)*b
            y=1304+sin(angle)*a+cos(angle)*b
            angle=radians({7:48,9:53,15:44}[self.number]*raised)
            a,b=y-1304,z+61
            y=1304+cos(angle)*a-sin(angle)*b
            z=-61+sin(angle)*a+cos(angle)*b
            x+=(94 if self.number==15 else 74)*raised*ramp(1280,945,y)
        bulk=ramp(340,820,y)*(1-ramp(1220,1420,y))*(1-raised)
        width={7:-.095,9:.105,15:.19}[self.number]
        x+=(x-221)*width*bulk
        z+=(z+21)*width*bulk
        if self.number==15:
            x-=49*ramp(830,1030,y)*(1-ramp(1060,1220,y))*ramp(242,110,x)
            x-=28*ramp(1090,1400,y)
            y-=17*ramp(1100,1430,y)
        if self.number==9:
            z+=(z+15)*.105*ramp(1000,1200,y)*(1-ramp(1270,1400,y))*(1-raised)
        return x,y,z

    def face(self,slot,points,head=True):
        v=[tuple(c*.001 for c in self.shape(pt,head)) for pt in points]
        n=unit(cross(sub(v[1],v[0]),sub(v[2],v[0])))
        if dot(n,n)>.99:self.faces.append((slot,head,v,n))

    def rings(self,rows,colors,head=True):
        # Closed faceted section loft. Vary the radii to taper individual locks.
        count=len(rows[0])
        for k,(row,nxt) in enumerate(zip(rows,rows[1:])):
            for i in range(count):
                j=(i+1)%count
                shade=colors[(i+k)%len(colors)]
                self.face(shade,[row[i],row[j],nxt[j]],head)
                self.face(shade,[row[i],nxt[j],nxt[i]],head)
        for ring in (rows[0][::-1],rows[-1]):
            for j in range(1,count-1): self.face(colors[0],[ring[0],ring[j],ring[j+1]],head)

    def loft(self,profiles,colors,n=9,head=True):
        self.rings([[(x+rx*cos(i*tau/n),y,z-rz*sin(i*tau/n)) for i in range(n)]
                    for x,y,z,rx,rz in profiles],colors,head)

    def lock(self,a,b,c,r,s,colors,n=6,head=True):
        axis=unit(sub(c,a))
        u=unit(cross(axis,(1,0,0) if abs(axis[0])<.8 else (0,1,0)))
        v=cross(axis,u)
        def ring(center,radius):
            return [tuple(k+radius*(p*cos(i*tau/n)+q*sin(i*tau/n))
                          for k,p,q in zip(center,u,v)) for i in range(n)]
        self.rings([ring(a,r),ring(b,s),[c]*n],colors,head)

    def apprentice(self):
        # Lift hair off the ears into a knotted crest, with two uneven loose bangs.
        self.loft([(265,1476,-12,50,52),(241,1554,-9,112,119),(212,1632,-8,137,141),
                   (205,1680,-8,151,145),(217,1735,-9,121,109),(250,1776,-8,57,54)], [14,16,17,16,17],12)
        for side in (-1,1):
            def p(x,y,z):return (x,y,side*z-6)
            self.lock(p(106,1681,70),p(126,1615,101),p(118,1532,98),35,23,[14,17,16])
            self.lock(p(135,1685,97),p(225,1683,116),p(318,1730,47),29,35,[16,15,17,16])
            self.lock(p(186,1592,108),p(283,1629,105),p(345,1697,35),21,31,[14,17,16])
            self.lock(p(231,1568,92),p(315,1557,74),p(358,1505,73),28,27,[14,17,16])
        self.lock((179,1725,-24),(82,1688,-41),(48,1613,-22),47,32,[17,16,15,16])
        self.lock((197,1734,13),(94,1696,51),(67,1636,77),40,29,[17,15,16])
        self.loft([(248,1751,-8,62,58),(255,1773,-8,56,51),(259,1798,-8,50,47)],[24,25,24],10)
        self.loft([(260,1791,-8,42,42),(275,1828,-10,93,82),(292,1888,-13,83,66),
                   (293,1921,-17,39,29)],[16,14,17,16,15],10)
        self.lock((240,1818,29),(301,1877,59),(390,1863,30),26,29,[16,17,15])
        self.lock((249,1815,-56),(324,1841,-69),(383,1790,-46),32,27,[16,17,14])
        self.lock((265,1844,4),(243,1895,-13),(275,1938,-58),36,31,[16,15,17])
        self.lock((135,1715,31),(88,1680,61),(78,1591,82),26,18,[16,15,17])
        self.lock((273,1820,-37),(359,1815,-38),(412,1732,-9),25,25,[16,14,17])
        self.lock((247,1789,-12),(270,1847,54),(332,1875,68),33,35,[17,16,15])
        self.wrap(7)
        self.lock((109,969,-81),(90,939,-99),(96,782,-140),19,28,[20,22,23],5,False)
        self.lock((109,963,-79),(78,926,-65),(85,851,-32),20,24,[20,22,23],5,False)

    def wrap(self,role):
        # A sloping, close fitting belt. Preserve the hand-cut hem of the base hide.
        rows=[]
        for dy,rx,rz in ((-32,134,124),(-8,130,116),(5,125,112)):
            row=[]
            for i in range(12):
                a=i*tau/12
                row.append((228+rx*cos(a),978+dy+15*sin(a)+6*cos(a*2),-30-rz*sin(a)))
            rows.append(row)
        self.rings(rows,[20] if role==7 else [20,20,24],False)
        # Overlapping hide panels cover the open hip on the original mesh.
        for side in (-1,1):
            x=228+side*116
            panels=[[(x,958,-109),(x+side*13,949,-60),(x+side*15,946,-1),(x-side*18,939,43)],
                    [(x+side*19,888,-119),(x+side*27,873,-59),(x+side*28,881,3),(x+side*13,865,55)],
                    [(x+side*34,812,-107),(x+side*51,731 if role==7 else 688,-44),
                     (x+side*40,788,9),(x+side*31,825,40)]]
            for k in range(2):
                a,b=panels[k:k+2]
                for j in range(3):
                    t=[a[j],b[j],a[j+1]]
                    u=[a[j+1],b[j],b[j+1]]
                    self.face([21,22,21][j],t[::(-side)],False)
                    self.face([21,22,23][j],u[::(-side)],False)

    def moustache(self,old):
        for side in (-1,1):
            def p(x,y,z):return (x,y,side*z)
            self.lock(p(46,1516,4),p(36,1509,36),p(42,1462 if old else 1482,84 if old else 67),
                      12,22 if old else 15,[19,18,18],6)

    def cleaner(self):
        self.moustache(False)
        # A double wrap around the forearm. The fingertips still close on the grip.
        axis=unit((-155,84,94))
        u=unit(cross(axis,(0,1,0)))
        v=cross(axis,u)
        def ring(t,r):
            return [tuple(k+t*d+r*(a*cos(i*tau/10)+b*sin(i*tau/10))
                          for k,d,a,b in zip((-311,1429,90),axis,u,v)) for i in range(10)]
        self.rings([ring(-32,39),ring(-17,39),ring(2,36),ring(11,35)],[24],False)
        self.rings([ring(-21,40),ring(-13,40)],[25],False)
        self.rings([ring(1,37),ring(6,37)],[25],False)
        self.lock((-311,1423,119),(-304,1397,128),(-274,1343,116),12,13,[24,26,24],5,False)

    def elder(self):
        # A receding crown, swept temples and a forked beard built from separate wedges.
        self.loft([(278,1462,-10,59,81),(274,1546,-8,95,108),(262,1635,-7,108,126),
                   (254,1699,-10,91,94),(252,1735,-10,49,47)],[14,16,17,17],12)
        for s in (-1,1):
            def p(x,y,z):return (x,y,z*s-7)
            self.lock(p(136,1633,81),p(228,1671,109),p(355,1704,101),28,42,[16,17,15,16])
            self.lock(p(157,1590,98),p(269,1613,127),p(402,1638,95),31,44,[17,16,15])
            self.lock(p(238,1576,100),p(335,1562,101),p(405,1513,76),30,43,[14,17,16])
            self.lock(p(235,1532,68),p(308,1492,84),p(360,1412,39),39,36,[14,17,16])
            self.lock(p(141,1624,96),p(125,1547,102),p(86,1468,76),30,22,[17,16,15])
            self.lock(p(128,1527,88),p(75,1464,75),p(70,1372,48),22,37,[16,18,17])
            self.lock(p(87,1475,51),p(51,1418,58),p(18,1336,37),36,38,[18,19,18])
            self.lock(p(85,1468,28),p(36,1383,24),p(7,1297 if s==1 else 1320,26),49,37,[18,19,18,15])
        self.loft([(41,1329,1,23,26),(55,1396,0,51,65),(73,1469,0,58,76),
                   (72,1490,0,34,62)],[18,15,18,19],10)
        self.moustache(True)
        self.wrap(15)
        self.lock((53,1446,18),(20,1402,5),(-3,1322,-16),31,29,[19,18,19])
        self.lock((187,1647,97),(279,1672,97),(349,1712,77),23,30,[15,16,17])
        self.lock((247,1693,-63),(292,1723,-28),(355,1726,3),23,20,[17,16,15])
        self.lock((116,967,61),(95,941,60),(103,812,97),24,25,[24,26,21],6,False)

    def game(self,name,directory=STORY):
        with (directory/(name+'.bytes')).open('wb') as f:
            f.write(struct.pack('<4sBI',b'YAH1',len(self.palette),len(self.faces)))
            f.write(b''.join(self.palette))
            for material,head,points,_ in self.faces:
                f.write(struct.pack('<BB9f',material,head,*sum(points,())))
        print(name,len(self.faces),'triangles')

    def glb(self,directory):
        # Independent face normals and named materials survive a Blender import.
        # Exchange axes and reverse the winding for glTF's right-handed space.
        def convert(v):return -v[2],v[1],-v[0]
        def linear(x):
            s=x/255
            return s/12.92 if s<=.04045 else ((s+.055)/1.055)**2.4
        label='Y-%02d'%self.number
        scene={'asset':{'version':'2.0','generator':'The Fourteenth Seat / YahooForms'},
               'scene':0,'scenes':[{'nodes':[0]}],'nodes':[{'mesh':0,'name':label}],
               'meshes':[{'name':label,'primitives':[]}],'materials':[],'bufferViews':[],'accessors':[]}
        names='Shadow Copper Skin Honey Ochre Face Nose Nostril Ivory Iris Brows Ear EarInset Mouth HairRoot HairLight HairMid HairDark Beard BeardLight Belt Hide Wrap Fold Tie Trim Knot'.split()
        data=bytearray()
        def vectors(points):
            idx=len(scene['accessors'])
            scene['bufferViews'].append({'buffer':0,'target':34962,'byteOffset':len(data),'byteLength':12*len(points)})
            for p in points:data.extend(struct.pack('<3f',*p))
            scene['accessors'].append({'bufferView':idx,'componentType':5126,'type':'VEC3','count':len(points),
                                       'min':list(map(min,zip(*points))),'max':list(map(max,zip(*points)))})
            return idx
        for i,tint in enumerate(self.palette):
            tris=[(v,n) for slot,_,v,n in self.faces if slot==i]
            if not tris:continue
            mat=len(scene['materials'])
            scene['materials'].append({'name':label+' '+names[i],'doubleSided':True,
                'pbrMetallicRoughness':{'baseColorFactor':[*map(linear,tint),1],'metallicFactor':0,'roughnessFactor':.9}})
            pos=vectors([convert(p) for v,_ in tris for p in reversed(v)])
            norm=vectors([convert(n) for _,n in tris for _ in range(3)])
            scene['meshes'][0]['primitives'].append({'attributes':{'POSITION':pos,'NORMAL':norm},'material':mat})
        scene['buffers']=[{'byteLength':len(data)}]
        doc=json.dumps(scene,separators=(',',':')).encode()
        doc+=b' '*(-len(doc)%4)
        with (directory/(label+'.glb')).open('wb') as f:
            f.write(struct.pack('<4sIII4s',b'glTF',2,28+len(doc)+len(data),len(doc),b'JSON'))
            f.write(doc)
            f.write(struct.pack('<I4s',len(data),b'BIN\0'))
            f.write(data)

if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--glb',type=Path)
    out=parser.parse_args().glb
    source=list(original())
    for number in (7,9,15):
        key='Yahoo%02d'%number
        standing=Figure(number,source,True)
        if number!=9:standing.game(key+'Idle')
        if number!=15:Figure(number,source,False).game(key+'Action')
        if out:
            out.mkdir(parents=True,exist_ok=True)
            standing.glb(out)
