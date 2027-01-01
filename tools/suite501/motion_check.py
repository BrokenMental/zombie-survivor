"""Offline compatibility check; never executes source code from the sample directories."""
import json,struct,hashlib,math,re
from mathutils import Quaternion
folder=Path(args[args.index('motion-check')+1])
def read(file):
    raw=(folder/file).read_bytes()
    assert hashlib.sha1(b'blob '+str(len(raw)).encode()+b'\0'+raw).hexdigest()==expected[file]
    return raw
expected={'handcraft-hands.glb':'fd656368a4281c9d2240cb136e260bca3b71a00f',
          'ajian-motion-firstwalk.bvh':'295ce50ad42ace9ec726699533615da8b4a2d872'}
def joint(name):
    return name[0].upper()+name[1:]
text=read('ajian-motion-firstwalk.bvh').decode()
layout,frames=text.split('MOTION')
names=[joint(n) for n in re.findall(r'(?:ROOT|JOINT) (\w+)',layout)]
assert len(names)==51 and set(names)==set(rig.pose.bones.keys())
assert layout.count('Zrotation Xrotation Yrotation')==51
rows=frames.strip().splitlines()[2:]
assert len(rows)==301
# Compare changes in local elbow flexion; do not transfer a foreign root or bind pose.
arms=[side+'LowerArm' for side in ('Left','Right')]
def rotations(row):
    values=list(map(float,row.split()))
    assert len(values)==156 and all(math.isfinite(v) for v in values)
    for name in arms:
        start=3+3*names.index(name)
        z,x,y=map(math.radians,values[start:start+3])
        yield Quaternion((0,0,1),z)@Quaternion((1,0,0),x)@Quaternion((0,1,0),y)
source=[list(rotations(row)) for row in rows]
raw=read('handcraft-hands.glb')
magic,ver,total,n,label=struct.unpack_from('<5I',raw)
assert magic==0x46546c67 and ver==2 and total==len(raw) and label==0x4e4f534a
g=json.loads(raw[20:20+n])
tracks={}
for side,suffix in [('Left','l'),('Right','r')]:
    clip=next(c for c in g['animations'] if c['name']=='TakeHold_'+suffix)
    for c in clip['channels']:
        digit,segment,_=g['nodes'][c['target']['node']]['name'].split('_')
        digit='Little' if digit=='pinky' else digit.title()
        labels=('Metacarpal','Proximal','Distal') if digit=='Thumb' else ('Proximal','Intermediate','Distal')
        name=side+digit+labels[int(segment)-1]
        sample=clip['samplers'][c['sampler']]
        o=g['accessors'][sample['output']]
        view=g['bufferViews'][o['bufferView']]
        assert o['componentType']==5126 and o['type']=='VEC4' and view.get('byteStride',16)==16
        pos=n+28+view.get('byteOffset',0)+o.get('byteOffset',0)
        values=[]
        for frame in range(o['count']):
            x,y,z,w=struct.unpack_from('<4f',raw,pos+16*frame)
            values.append(Quaternion((w,x,y,z)).normalized())
        assert len(values)==91
        tracks[name]=values
assert len(tracks)==30 and all(name in rig.pose.bones for name in tracks)
# Stress the new chains with rotation amplitudes on their own curl axes.
# This checks deformation coverage only. It is not full motion retargeting.
def bend(name,angle):
    b=rig.pose.bones[name]
    b.rotation_mode='QUATERNION'
    axis=b.bone.matrix_local.to_quaternion().inverted()@Vector((0,1 if name.startswith('Left') else -1,0))
    b.rotation_quaternion=Quaternion(axis,angle)
def evaluated():
    bpy.context.view_layer.update()
    obj=body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    return [v.co.copy() for v in obj.data.vertices]
before=evaluated()
def delta(a,b):return 2*math.acos(min(1,abs(a.dot(b))))
for i in range(91):
    for name,values in tracks.items():bend(name,delta(values[0],values[i]))
    if i==45: middle=evaluated()
end=evaluated()
for name in tracks:
    group=body.vertex_groups[name].index
    assert any(g.group==group and g.weight>.25 for v in body.data.vertices for g in v.groups)
for frame in source:
    for index,name in enumerate(arms):
        angle=delta(source[0][index],frame[index])
        b=rig.pose.bones[name]
        b.rotation_mode='QUATERNION'
        b.rotation_quaternion=Quaternion((1,0,0),angle)
assert all(math.isfinite(x) for v in evaluated() for x in v)
print('Mapped joints',len(names),'walk frames',len(rows),'hand channels',len(tracks),'samples',len(values))
print('Hand deformation mm',*[round(1000*max((p-q).length for p,q in zip(before,state)),2) for state in (middle,end)])
