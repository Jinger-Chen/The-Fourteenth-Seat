"""Validate the shipped meshes and the three editable glTFs without Unity."""
from pathlib import Path
import json
import struct
import sys
import tempfile

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"Tools"))
from YahooForms import ROOT, STORY, Figure, original, sub, cross, dot

def validate_glb(path,model):
    b=path.read_bytes()
    magic,version,total,n,kind=struct.unpack_from('<4sIII4s',b)
    assert (magic,version,total,kind)==(b'glTF',2,len(b),b'JSON')
    doc=json.loads(b[20:20+n])
    length,kind=struct.unpack_from('<I4s',b,20+n)
    buf=b[28+n:]
    assert kind==b'BIN\0' and len(buf)==length==doc['buffers'][0]['byteLength']
    def attribute(index):
        accessor=doc['accessors'][index]
        view=doc['bufferViews'][accessor['bufferView']]
        start=view['byteOffset']
        stop=start+view['byteLength']
        assert start%4==0 and stop<=length and view['byteLength']==accessor['count']*12
        assert accessor['type']=='VEC3' and accessor['componentType']==5126
        return list(struct.iter_unpack('<3f',buf[start:stop]))
    size=0
    for part in doc['meshes'][0]['primitives']:
        p=attribute(part['attributes']['POSITION'])
        n=attribute(part['attributes']['NORMAL'])
        assert len(p)==len(n) and len(p)%3==0
        assert 0<=part['material']<len(doc['materials'])
        for j in range(0,len(p),3):
            assert dot(cross(sub(p[j+1],p[j]),sub(p[j+2],p[j])),n[j])>0
            assert abs(dot(n[j],n[j])-1)<.00001
        size+=len(p)//3
    assert size==len(model.faces)
    print('PASS',path.name,size,'triangles, shading normals and winding')

def check():
    body=list(original())
    with tempfile.TemporaryDirectory() as tmp:
        dst=Path(tmp)
        for number in (7,9,15):
            label='Y-%02d.glb'%number
            standing=Figure(number,body,True)
            action=Figure(number,body,False)
            assert [(i,v) for i,h,v,_ in standing.faces if h]==[(i,v) for i,h,v,_ in action.faces if h]
            for suffix,model in [('Idle',standing),('Action',action)]:
                if (number,suffix) in [(9,'Idle'),(15,'Action')]:continue
                name='Yahoo%02d%s'%(number,suffix)
                model.game(name,dst)
                f=name+'.bytes'
                assert (dst/f).read_bytes()==(STORY/f).read_bytes()
                y=[pt[1] for _,_,v,_ in model.faces for pt in v]
                assert abs(min(y))<.002 and 1.60<max(y)<2
                if suffix=='Action':
                    fingers=[p for i,h,t in body if i<5 for p in t if p[0]<-315 and p[1]>1400]
                    assert fingers and all(model.shape(p,False)==tuple(p) for p in fingers)
            standing.glb(dst)
            assert (dst/label).read_bytes()==(ROOT/'SourceModels'/'Yahoos'/label).read_bytes()
            validate_glb(dst/label,standing)
    print('PASS reproducible assets, common head across poses, floor levels and fingertip anchors')

if __name__=='__main__':check()
