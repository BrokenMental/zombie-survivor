"""Validate a pinned BVH against the study armature without saving or exporting it."""
import hashlib,math,re
from mathutils import Matrix,Quaternion

raw=Path(args[args.index('axis-check')+1]).read_bytes()
assert hashlib.sha1(b'blob '+str(len(raw)).encode()+bytes(1)+raw).hexdigest()=='295ce50ad42ace9ec726699533615da8b4a2d872'
layout,motion=raw.decode().split('MOTION')
links=re.findall(r'(?:ROOT|JOINT) (\w+)\s*\{\s*OFFSET ([^\r\n]+)',layout)
names=[n[0].upper()+n[1:] for n,_ in links]
assert len(names)==51 and set(names)==set(rig.pose.bones.keys())
assert layout.count('Zrotation Xrotation Yrotation')==51
# BVH left is -X, up is Y, toes point to +Z. This rig faces -Y with left on +X.
basis=Matrix(((-1,0,0),(0,0,-1),(0,1,0)))
offsets={n:basis@Vector(tuple(map(float,row.split()))) for n,(_,row) in zip(names,links)}
assert offsets['LeftUpperLeg'].x>0>offsets['RightUpperLeg'].x
assert offsets['Spine'].z>0 and offsets['LeftToes'].y<0
bones=rig.pose.bones
local={n:bones[n].bone.matrix_local.to_3x3() for n in names}
for name in ('LeftLowerArm','LeftLowerLeg','LeftToes','RightLowerArm','RightLowerLeg','RightToes'):
    parent=bones[name].parent
    angle=offsets[name].angle(bones[name].bone.head_local-parent.bone.head_local)
    print('Bind gap',name,round(math.degrees(angle),2))
# Preserve the new rest pose. Conjugation handles the change of handedness
# before conversion to the local roll axes of each bone.
frames=motion.strip().splitlines()[2:]
assert len(frames)==301
for i,line in enumerate(frames):
    row=list(map(float,line.split()))
    assert len(row)==156 and all(math.isfinite(x) for x in row)
    for j,n in enumerate(names):
        z,x,y=map(math.radians,row[3+j*3:6+j*3])
        q=Quaternion((0,0,1),z)@Quaternion((1,0,0),x)@Quaternion((0,1,0),y)
        rotation=basis@q.to_matrix()@basis.transposed()
        mapped=local[n].transposed()@rotation@local[n]
        assert abs(mapped.determinant()-1)<.0001
        bones[n].rotation_mode='QUATERNION'
        bones[n].rotation_quaternion=mapped.to_quaternion()
    if i%30==0:
        bpy.context.view_layer.update()
        assert all(math.isfinite(c) for b in bones for c in b.tail)
        mesh=body.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
        assert all(math.isfinite(c) for v in mesh.vertices for c in v.co)
print('Axis check',len(names),len(frames),'mesh samples',len(frames[::30]))
