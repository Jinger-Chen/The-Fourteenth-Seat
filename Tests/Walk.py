"""Static floor and interaction checks. Run from the Unity project root.
This is a grid/geometry test, not a replacement for a playthrough."""
import math, re, json, struct, pathlib, array, collections
P=pathlib.Path
eye=.80
yahoo=.82
places=json.loads(P('Assets/StreamingAssets/Story/places.json').read_text())
# Independent entrance text stays available in the library and chamber.
assert any(t["key"]=="dome" for t in places["hall"])
assert any(t["key"]=="door" for t in places["chamber"])
arcade={t["key"]for t in places["arcade"]}
assert not arcade.intersection({"dome","door","workRules","officeSign"})
assert {"clerk","backOffice","notice","passSign","station","gate"}<=arcade
nodes={t["id"]:t for t in json.loads(P("Assets/StreamingAssets/Story/visitor.json").read_text())["nodes"]}
assert "workRules" in nodes and any(c["to"]=="workRules" for c in nodes["clerkEarly"]["choices"])
print("PASS no consultation sign or floor signs, clerk dialogue and cabinet retained")
props=[p["key"] for p in places["hall"] if p.get("prop")]
assert len(props)==len(set(props))==21 and all(nodes[k]["text"] for k in props)
for file in ["Story/visitor.json","ReadingRoom/books.json","ReadingRoom/Dome/books.json","ReadingRoom/paintings.json"]:
    assert not re.search("[人马]",P("Assets/StreamingAssets/"+file).read_text()),file
print("PASS 21 unique exhibits and consistent terms")
dome=P("Assets/StreamingAssets/ReadingRoom/Dome")
rows=json.loads((dome/"books.json").read_text())["books"]
assert len(rows)==16 and {(b["shelf"],b["slot"]) for b in rows}=={(i,j) for i in range(1,16,2) for j in (1,3)}
assert len({b["id"] for b in rows})==16
for b in rows:
    for lang in [b,b["zh"]]:
        assert lang["title"] and len(lang["pages"])==2 and all(p["text"].strip() for p in lang["pages"])
    for suffix in [".jpg","_spine.jpg","_1.jpg","_2.jpg","_sign.png"]:
        assert (dome/(b["id"]+suffix)).stat().st_size and (dome/(b["id"]+suffix+".meta")).is_file()
print("PASS 16 bilingual dome books and 80 images")
def boxes():
    text=P('Assets/Scenes/照片拱廊.unity').read_text()
    parts={m[1]:m[2] for m in re.finditer(r'--- !u!\d+ &(\d+)\n(.*?)(?=--- !u!|\Z)',text,re.S)}
    def field(t,k):return re.search('  '+k+': (.*)',t)[1]
    def nums(t,k):return list(map(float,re.findall(r'[xyzw]: ([^},]+)',field(t,k))))
    comp=next(b for b in parts.values() if 'Assembly-CSharp::GalleryEntry\n' in b)
    tr={field(t,'m_GameObject'):t for t in parts.values() if t.startswith('Transform:') and 'm_LocalPosition' in t}
    for uid in re.findall('  - {fileID: ([0-9]+)}',comp.split('exhibits:')[1]):
        b=parts[uid];t=tr[field(b,'m_GameObject')]
        x,_,z=nums(t,'m_LocalPosition');_,q,_,w=nums(t,'m_LocalRotation')
        x1,_,z1=nums(b,'m_Center');h,_,l=nums(b,'m_Size')
        a=2*math.atan2(q,w);cs=math.cos(a);sn=math.sin(a)
        yield x+x1*cs+z1*sn,z+z1*cs-x1*sn,h/2+.12,l/2+.12,cs,sn
def chairs():
    for s in json.loads(P('Assets/Council/Delegates/Seating.json').read_text())['members']:
        a=math.radians(s['yaw']);yield s['x'],s['z'],s['sx']*.355+.12,s['sz']*.985+.12,math.cos(a),math.sin(a)
def verify(room,config,start,extra):
    data=json.loads(P(config+'.json').read_text())
    raw=P(('Assets/GalleryArt/GalleryRoundWalk' if room=='arcade' else config)+'.bytes').read_bytes()
    grid=array.array('h',raw);w=data['width'];o=data['origin'];s=data['step']
    targets=places[room];assert len(set(t['key'] for t in targets))==len(targets)
    block=list(boxes()) if room=='arcade' else list(chairs()) if room=='chamber' else []
    discs={'arcade':[(-1.22,24.76,.52),(-9.14,22.53,.32),(16.96,33.32,.52)],'hall':[(.96,5.43,.52)],'chamber':[]}[room]
    discs.extend((p['x'],p['z'],.65) for p in targets if room=='arcade' and p['key']=='station')
    def free(x,z):
        if room=='arcade' and abs(x-16.2)<2.6 and abs(z-32.12)<.125:return False
        if any((x-a)**2+(z-b)**2<r*r for a,b,r in discs):return False
        for a,b,h,l,c,d in block:
            if abs((x-a)*c-(z-b)*d)<h and abs((z-b)*c+(x-a)*d)<l:return False
        return True
    def index(x,z):return round((x-o)/s)+w*round((z-o)/s)
    origin=index(*start); q=collections.deque([origin]);seen={origin};points=[]
    while q:
        i=q.popleft();x=o+(i%w)*s;z=o+(i//w)*s
        if not free(x,z) or min(abs(grid[i]),abs(grid[i+w*w]))>230:continue
        points.append((x,z))
        for j in (i-1,i+1,i-w,i+w):
            if 0<=j<w*w and j not in seen and abs(j%w-i%w)<2:seen.add(j);q.append(j)
    assert points
    print(room,len(points),'reachable ground cells')
    if room=='hall':
        # Flood both layers using the same 23 cm maximum rise as LibraryWalker.
        size=w*w; stack=[origin]; reached={origin}
        for j in stack:
            idx=j%size
            for nb in (idx-1,idx+1,idx-w,idx+w):
                if not 0<=nb<size or abs(nb%w-idx%w)>1:continue
                step=min((nb,nb+size),key=lambda n:abs(grid[n]-grid[j]))
                if step in reached or abs(grid[step]-grid[j])>230:continue
                if grid[step]<250 and not free(o+(nb%w)*s,o+(nb//w)*s):continue
                reached.add(step);stack.append(step)
        upper=[(o+(j%w)*s,o+((j%size)//w)*s) for j in reached if grid[j]>4750]
        assert len(upper)>1000
        print('loft',len(upper),'reachable upper cells')
    for t in targets:
        x,y,z,r=t['x'],t['y'],t['z'],t['reach'];k=t['key']
        if k=='y09':y*=yahoo
        if k=='clerk':
            x+=math.sin(math.radians(167))*.48*1.125
            z+=math.cos(math.radians(167))*.48*1.125
        found=False
        loft=room=="hall" and y>4.75
        for a,b in (upper if loft else points):
            d2=(x-a)**2+(z-b)**2
            if not .21<d2<r*r-(y-(4.912+eye if loft else eye))**2:continue
            if k=='E10' and not(abs(a+3.435)<.72 and -.51<b-22.138<.22):continue
            if k=='backOffice' and a> -3.65:continue
            if room=='chamber' and k=='door' and (math.hypot(a,b+10.92)<2.46):continue
            if k=='desk' and b> -7.3:continue
            if k=='y07' and a<.8:continue
            if k in ('E02','E03') and a>.56:continue
            if k=='E09' and b>22.1:continue
            if k=='notice' and b<2.55:continue
            found=True;break
        assert found,k
    if room=='arcade':
        for x,z in ((-1.10,23.56),(-1.38,31.45),(1.24,24.71),(-5.05,20.15),(1.68,11.75),(-1.69,18.17),(-1.58,35.62)):
            assert free(x,z),("remaining prop collision",x,z)
            # Inspect from the central walk. Keep all pre-existing wall limits.
            assert min(math.hypot(x*.53-a,z-b) for a,b in points)<.2,("approach",x,z)
        print("PASS original 7 positions have no post and nearby aisle is reachable")
    for x,z in extra:
        d=min(math.hypot(x-a,z-b) for a,b in points)
        assert d<max(.16,s*1.4),(room,x,z,d)
    print('PASS',len(targets),'points plus',len(extra),'door/seat/book approaches')
verify('hall','Assets/Source/Walk',(0,2.85),[(0,6.2),(0,-6.76),(-1.81,4.62)])
verify('arcade','Assets/Source/GalleryWalk',(0,1.12),[(-1.1,23.56),(0,19.98),(0,23.38),(-6.01,21.38),(0,37.45),(-3.44,22.14),(-7.82,20.61),(-6.83,21.04),(0,21.6),(0,9.5),(.82,15.04),(.8,33.63),(16.2,30.0),(16.2,34.3),(32.4,21.6)])
verify('chamber','Assets/Council/Source/CouncilWalk',(0,-9.98),[(1.11,-5.68),(0,-7.4),(0,-5.43)])
