"""Run in Blender with the final 小顶灯与柱灯柔光.blend. No changes to the .blend."""
from pathlib import Path
from collections import defaultdict
import bpy, json, re, struct, numpy as np
from mathutils import Matrix
out = Path(__file__).resolve().parent
scene=bpy.data.scenes["05 朱红火烧云与钴蓝圆厅"]
bpy.context.window.scene=scene
bpy.context.view_layer.update()
assert sum(ob.name.startswith("斜顶灯 ") and "乳白半球" in ob.name for ob in scene.objects)==56
assert sum(ob.name.startswith("壁灯 ") and "乳白半球" in ob.name for ob in scene.objects)==24
assert not any(ob.name.startswith("高台 ·") for ob in scene.objects)
def clean(label):
    return re.sub(r'\.\d{3}$','',label)
dg=bpy.context.evaluated_depsgraph_get()
groups=defaultdict(lambda:defaultdict(list))
axis=Matrix.Rotation(-np.pi/2,4,'X')
def group(ob):
    c=clean(ob.users_collection[0].name)
    n=clean(ob.name)
    if c.startswith(('薄雾','体积光','环灯 · 空气','窗侧浮尘')):return None
    if c.startswith(('天体 ·','暮云错层','窗外 ·')):return n
    if n.startswith(('圆桌 ·','穹顶中轴 ·','悬环 ·')):return n
    if n.startswith('悬索 '):return '悬索 · '+n.split(' · ')[1]
    if c.startswith('斜顶'):return c+' · '+('灯芯' if '乳白半球' in n else '灯座')
    if n.startswith('壁灯 '):return '柱灯 · '+n.split(' · ')[1]
    if n.startswith('棋盘地面 ·'):return '地面 · 圆桌周围细银镶线'
    if n.startswith(('桌缘','桌底','桌面','圆桌 ·','桌座','桌裙')): return '圆桌 · '+n.split(' ·')[0]
    if '悬环' in c:return '悬环 · 边框与接缝'
    if '环窗' in c:return '窗格 · 折角拱肩'
    if '立柱与' in c:return '石柱 · '+n.split('.')[0]
    if '棋盘' in c or n.startswith('棋盘'):return '地面 · 棋盘石与嵌线'
    return c
total=0
for ob in scene.objects:
    if ob.type not in {'MESH','CURVE'} or ob.hide_render: continue
    k=group(ob)
    if not k:continue
    ev=ob.evaluated_get(dg)
    m=ev.to_mesh()
    if not m or not len(m.polygons):
        ev.to_mesh_clear()
        continue
    m.transform(axis @ ev.matrix_world)
    m.calc_loop_triangles()
    def get(items,key,dims,dtype='f'):
        arr=np.empty((len(items),dims),dtype=dtype)
        items.foreach_get(key,arr.ravel())
        return arr
    co=get(m.vertices,"co",3)
    tris=get(m.loop_triangles,'vertices',3,'i')
    slots=get(m.loop_triangles,'material_index',1,'i').ravel()
    normals=get(m.loop_triangles,'normal',3)
    smooth=get(m.vertices,'normal',3) if ob.name.startswith("暮云 ") or '乳白半球' in ob.name else None
    colors=m.color_attributes.get('天空画色')
    rgba=get(colors.data,'color',4) if colors else None
    for slot in np.unique(slots):
        mask=slots==slot
        ids=tris[mask].ravel()
        a=[co[ids],smooth[ids] if smooth is not None else np.repeat(normals[mask],3,axis=0)]
        if rgba is not None: a.append(rgba[ids])
        name=ob.material_slots[int(slot)].name
        groups[k][name].append(np.concatenate(a,axis=1))
    total+=len(tris)
    ev.to_mesh_clear()
glb=dict(asset={'version':'2.0','generator':'Council Hall / cobalt sunset, 56 roof lamps and 24 column lamps'},scene=0,scenes=[dict(nodes=[])],nodes=[],meshes=[],materials=[],accessors=[],bufferViews=[])
buf=bytearray()
def add(a,typ,component=5126,vertex=False):
    i=len(glb['accessors'])
    view=dict(buffer=0,byteLength=a.nbytes,byteOffset=len(buf))
    buf.extend(a.tobytes())
    acc=dict(bufferView=i,componentType=component,type=typ,count=len(a))
    if vertex: acc.update(min=a.min(axis=0).tolist(),max=a.max(axis=0).tolist())
    glb['bufferViews'].append(view)
    glb['accessors'].append(acc)
    return i
mats={}
for groupname,entries in groups.items():
    index=len(glb['meshes'])
    glb['scenes'][0]['nodes'].append(index)
    glb['nodes'].append(dict(name=groupname,mesh=index))
    chunks=[]
    for material,parts in entries.items():
        if material not in mats:
            mats[material]=len(mats)
            glb['materials'].append(dict(name=clean(material), pbrMetallicRoughness=dict(baseColorFactor=list(bpy.data.materials[material].diffuse_color))))
        v=np.concatenate(parts)
        v[:,3:6]=np.round(v[:,3:6],5)
        vert,idx=np.unique(v,axis=0,return_inverse=True)
        attrs=dict(POSITION=add(vert[:,:3],'VEC3',vertex=True),NORMAL=add(vert[:,3:6],'VEC3'))
        if v.shape[1]==10: attrs['COLOR_0']=add(vert[:,6:],'VEC4')
        chunks.append(dict(attributes=attrs,indices=add(idx.ravel().astype('<u4'),'SCALAR',5125),material=mats[material]))
    glb['meshes'].append(dict(name=groupname,primitives=chunks))
glb['buffers']=[dict(byteLength=len(buf))]
doc=json.dumps(glb,ensure_ascii=False,separators=(',',':')).encode()
doc+=b' '*(-len(doc)%4)
(out/'Council.glb').write_bytes(struct.pack('<4sIII4s',b'glTF',2,28+len(doc)+len(buf),len(doc),b'JSON')+doc+struct.pack('<I4s',len(buf),b'BIN\0')+buf)
print('COUNCIL',len(groups),'groups',total,'triangles',len(buf),'bytes',len(mats),'materials')
