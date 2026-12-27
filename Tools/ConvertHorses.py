import sys,types,os,struct,json,zipfile
from pathlib import Path
import numpy as np
def objects():
 p=sys.modules['fbx']=types.ModuleType('fbx')
 p.__path__=[os.environ.get('BLENDER_FBX','/Applications/Blender.app/Contents/Resources/5.2/scripts/addons_core/io_scene_fbx')]
 from fbx.parse_fbx import parse
 root,v=parse(sys.argv[2])
 return {a.id:a.elems for a in root.elems}
def glb(b):
 s=struct.unpack_from('<I',b,12)[0];g=json.loads(b[20:20+s]);buf=memoryview(b)[28+s:]
 def a(idx):
  t=g['accessors'][idx];v=g['bufferViews'][t['bufferView']];off=v.get('byteOffset',0)+t.get('byteOffset',0)
  dt=np.dtype({5126:'<f',5125:'<I',5123:'<H',5121:'B'}[t['componentType']]);d={'VEC2':2,'VEC3':3,'SCALAR':1}[t['type']]
  return np.ndarray((t['count'],d),dt,buf,off,(v.get('byteStride',d*dt.itemsize),dt.itemsize))
 return g,a
# Rebuild from the supplied originals. Usage from the project root:
# python3 Tools/ConvertHorses.py path/to/Lite-V2-Pack.zip path/to/Silver.fbx
# Requires numpy and Blender's io_scene_fbx reader (BLENDER_FBX overrides path).
out=Path('Assets/StreamingAssets/Story')
def write(name,palette,blocks):
 # Both authored with nose towards -X. Keep Y up and use Unity forward.
 def orient(v):return v[:,[2,1,0]]*[-1,1,-1]
 points=[];normal=[];uv=[];surfaces=[[],[]];feet={};count=0
 for label,p,n,f,mat,t in blocks:
  p=orient(p);n=orient(n)
  if 'Hoof' in label:feet.setdefault(label,[]).extend(p)
  if t is not None:
   t=t.copy();t[:,1]=1-t[:,1]
  else:
   t=np.zeros((len(p),2));t[:,0]=(np.asarray(mat)+.5)/len(palette);t[:,1]=.5
  f=f.astype(np.int32)
  # Apply the handedness change once, including FBX parts with reversed normals.
  a,b,c=p[f].transpose((1,0,2))
  reverse=(np.cross(b-a,c-a)*n[f].mean(axis=1)).sum(axis=1)<0
  f[reverse]=f[reverse,::-1]
  surfaces[int(mat is None)].append(f+count)
  points.extend(p);normal.extend(n);uv.extend(t);count+=len(p)
 p=np.array(points);base=(p.max(0)+p.min(0))*.5;base[1]=p[:,1].min()
 scale=1.92/np.ptp(p[:,1]);p=(p-base)*scale
 feet=np.unique(np.round((np.array([np.mean(v,axis=0) for v in feet.values()])-base)*scale,4),axis=0)
 assert len(feet)==4,feet
 data=np.column_stack((p,normal,uv)).astype('<f')
 assert np.isfinite(data).all()
 print(name,'size',np.ptp(p,axis=0).round(3),'feet',feet[:,[0,2]].round(3).tolist())
 # Merge compatible vertices. A single point-filtered palette, plus a separate woven fabric.
 data,indices=np.unique(data,axis=0,return_inverse=True)
 assert len(data)<65536
 sub=[indices.ravel()[np.vstack(s)].astype('<H') for s in surfaces if s]
 print(len(data),'vertices, triangle counts',[len(s) for s in sub])
 with (out/(name+'.bytes')).open('wb') as f:
  f.write(b'HRS1'+struct.pack('<I',len(palette)))
  f.write(np.array(palette,'B').tobytes());f.write(feet[:,[0,2]].astype('<f').tobytes())
  f.write(struct.pack('<I',len(data)));f.write(data.tobytes())
  f.write(struct.pack('<I',len(sub)))
  for s in sub:f.write(struct.pack('<I',s.size));f.write(s.tobytes())
def tweed():
 with zipfile.ZipFile(sys.argv[1]) as z:
  g,a=glb(z.read('Model/DetectiveHorse-Lite-V2.glb'))
  (out/'Glencheck.png').write_bytes(z.read('Model/Glencheck.png'))
 pal=[];blocks=[]
 for m in g['materials']:
  c=np.array(m['pbrMetallicRoughness'].get('baseColorFactor',[1,1,1])[:3])
  pal.append(np.rint(255*np.where(c<.0031308,12.92*c,1.055*c**(1/2.4)-.055)))
 for node in g['nodes']:
  if 'mesh' not in node:continue
  assert set(node)<=set(['mesh','name','translation'])
  for prim in g['meshes'][node['mesh']]['primitives']:
   attr=prim['attributes'];v=a(attr['POSITION'])+np.array(node['translation'])
   m=prim['material'];cloth=g['materials'][m]['name']=='Glen check'
   blocks.append((node['name'],v,a(attr['NORMAL']),a(prim['indices']).reshape(-1,3),None if cloth else m,a(attr['TEXCOORD_0']) if cloth else None))
 write('HostTweed',pal,blocks)
def silver():
 d=objects();obs={e.props[0]:e for e in d[b'Objects'] if e.id in (b'Geometry',b'Material',b'Model')}
 links=[tuple(e.props[1:3]) for e in d[b'Connections'] if e.props[0]==b'OO']
 def fields(e):return {v.id:v for v in e.elems}
 def properties(e):return {v.props[0]:v.props[4:] for v in fields(e)[b'Properties70'].elems}
 mats=[k for k,e in obs.items() if e.id==b'Material']
 pal=[np.rint(np.array(properties(obs[k])[b'DiffuseColor'])*255) for k in mats]
 assert [obs[k].props[1].split(b'\0')[0].decode() for k in mats[29:]]==['Loden','Pine','Shade','Facing','Lining','Fern','Band','Visor','Welt','Silk','Fold']
 blocks=[]
 for k,e in obs.items():
  if e.id!=b'Geometry':continue
  model,=[y for x,y in links if x==k]
  slots=[mats.index(x) for x,y in links if y==model and x in mats]
  shift=np.zeros(3);cur=model
  while cur:
   props=properties(obs[cur]);shift+=props[b'Lcl Translation']
   assert props[b'Lcl Rotation']==[0,0,0] and props[b'Lcl Scaling']==[1,1,1]
   cur,=[y for x,y in links if x==cur]
  geom=fields(e);idx=np.asarray(geom[b'PolygonVertexIndex'].props[0]).reshape((-1,3)).copy()
  assert (idx[:,2]<0).all() and (idx[:,:2]>=0).all()
  idx[:,2]=~idx[:,2]
  pts=(np.array(geom[b'Vertices'].props[0]).reshape(-1,3)[idx.ravel()]+shift)/100
  normals=np.asarray(fields(geom[b'LayerElementNormal'])[b'Normals'].props[0]).reshape(-1,3)
  faces=np.arange(len(pts)).reshape(-1,3)
  mi=np.asarray(fields(geom[b'LayerElementMaterial'])[b'Materials'].props[0])
  colors=np.asarray(slots)[mi].repeat(3)
  blocks.append((e.props[1].decode(),pts,normals,faces,colors,None))
 write('Silver',pal,blocks)
tweed();silver()
