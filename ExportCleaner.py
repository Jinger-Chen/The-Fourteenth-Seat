"""Export the canister and the unbatched pedal parts from Library.glb.
Run from the project root with Python 3. All placements remain in Unity.
"""
import json
from pathlib import Path
import struct

with Path('Assets/Source/Library.glb').open('rb') as stream:
    magic, version, size, count, kind = struct.unpack('<4sIIII', stream.read(20))
    assert magic == b'glTF' and version == 2 and kind == 0x4E4F534A
    library = json.loads(stream.read(count))
    size, kind = struct.unpack('<II', stream.read(8))
    assert kind == 0x004E4942
    data = stream.read(size)

def values(index):
    attr = library['accessors'][index]
    view = library['bufferViews'][attr['bufferView']]
    base = view.get('byteOffset', 0) + attr.get('byteOffset', 0)
    fmt = struct.Struct({5126:'<3f',5123:'<H',5125:'<I',5121:'<B'}[attr['componentType']])
    stride = view.get('byteStride', fmt.size)
    return [fmt.unpack_from(data, base + n*stride) for n in range(attr['count'])]

asset = next(n for n in library['nodes'] if n['name']=='复古筒式吸尘器 · 马蹄桌 · 02')
parts = library['meshes'][asset['mesh']]['primitives']
surface = ('Black pebbled cover','Polished chrome','Charcoal rubber','Hoof controls brass','Dark oxblood enamel')
assert len(parts)==len(surface)
result = bytearray(b'VGC1')
for p, name in zip(parts,surface):
    mat=library['materials'][p['material']]
    assert mat['name'].startswith(name)
    vp = values(p['attributes']['POSITION'])
    vn = values(p['attributes']['NORMAL'])
    indices = [v[0] for v in values(p['indices'])]
    assert len(vp)==len(vn) and max(indices)<len(vp) and len(indices)%3==0
    print(name, len(vp),len(indices)//3)
    result += struct.pack('<II3f',len(vp),len(indices),*mat['pbrMetallicRoughness']['baseColorFactor'][:3])
    for (x,y,z),(nx,ny,nz) in zip(vp,vn):
        result += struct.pack('<6f', x,y,-z,nx,ny,-nz)
    for i in range(0,len(indices),3):
        a,b,c = indices[i:i+3]
        result += struct.pack('<3H',a,c,b)
Path('Assets/StreamingAssets/Story/Canister.bytes').write_bytes(result)

# The Mac hall batches the small, separate meshes into read-only room buffers.
# Retain their source geometry and both instance names, including the pad,
# three grip strips and two hinge caps. Only the tray also needs its short link to pivot on the shelf.
controls = {
    'Hoof floor light switch': ('Cube.052', 'Cube.053', 'Cube.054', 'Cube.059', 'Cylinder.071', 'Cylinder.072'),
    'Hoof pump pedal': ('Cube.036', 'Cube.037', 'Cube.038', 'Cube.039', 'Cylinder.048', 'Cylinder.049'),
    'Hoof tray control': ('Cube.046', 'Cube.047', 'Cube.048', 'Cube.049', 'Cylinder.057', 'Cylinder.058', 'Cylinder.063'),
}
nodes = {n['name']: n for n in library['nodes']}
result = bytearray(b'HFP2')
result += struct.pack('<I', len(controls))
for title, children in controls.items():
    result.append(1 + len(children))
    for key in (title + '.003', *children):
        node = nodes[key]
        instances = [n for n in nodes.values() if n.get('mesh') == node['mesh']]
        assert len(instances) == 2 and instances[0] == node
        for instance in instances:
            label = instance['name'].encode('ascii')
            assert len(label) < 128
            result += bytes([len(label)]) + label
        part, = library['meshes'][node['mesh']]['primitives']
        vertices = values(part['attributes']['POSITION'])
        normals = values(part['attributes']['NORMAL'])
        triangles = [x for x, in values(part['indices'])]
        assert len(vertices) == len(normals) and max(triangles) < len(vertices)
        result += struct.pack('<II', len(vertices), len(triangles))
        for (x,y,z),(nx,ny,nz) in zip(vertices,normals):
            result += struct.pack('<6f', x,y,-z,nx,ny,-nz)
        for i in range(0,len(triangles),3):
            a,b,c = triangles[i:i+3]
            result += struct.pack('<3H',a,c,b)
Path('Assets/StreamingAssets/Story/HoofControls.bytes').write_bytes(result)
