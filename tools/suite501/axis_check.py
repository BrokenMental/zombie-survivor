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
# Compare source and target upper/lower arm directions in armature space.
# For these chains use a swing correction, leaving axial twist untouched.
targets={side+a:side+b for side in ('Left','Right')
         for a,b in (('UpperArm','LowerArm'),('LowerArm','Hand'))}
correction={}
for name,child in targets.items():
    rest=bones[child].bone.head_local-bones[name].bone.head_local
    correction[name]=rest.rotation_difference(offsets[child]).to_matrix()
# BVH lengths are centimetres. Compare wrist-relative endpoints in millimetres.
ends=re.findall(r'JOINT (\w+Distal)\s*\{[^{}]*End Site\s*\{\s*OFFSET ([^\r\n]+)',layout)
tips={n[0].upper()+n[1:]:basis@Vector(tuple(map(float,row.split()))) for n,row in ends}
assert len(tips)==10
for side in ('Left','Right'):
    hand=side+'Hand'
    middle=side+'MiddleProximal'
    forward=bones[middle].bone.head_local-bones[hand].bone.head_local
    correction[hand]=forward.rotation_difference(offsets[middle]).to_matrix()
for tip,end in tips.items():
    joint=tip
    while not joint.endswith('Hand'):
        bone=bones[joint].bone
        correction[joint]=(bone.tail_local-bone.head_local).rotation_difference(end).to_matrix()
        end=offsets[joint]
        joint=bones[joint].parent.name
twists=[]
reach=[]
errors=[[],[]]
for i,line in enumerate(frames):
    source_world={}
    previous_world={}
    solved_world={}
    row=list(map(float,line.split()))
    assert len(row)==156 and all(math.isfinite(x) for x in row)
    for j,n in enumerate(names):
        z,x,y=map(math.radians,row[3+j*3:6+j*3])
        q=Quaternion((0,0,1),z)@Quaternion((1,0,0),x)@Quaternion((0,1,0),y)
        rotation=basis@q.to_matrix()@basis.transposed()
        parent=bones[n].parent
        key=parent.name if parent else None
        identity=Matrix.Identity(3)
        source_world[n]=source_world.get(key,identity)@rotation
        previous_world[n]=previous_world.get(key,identity)@rotation
        desired=source_world[n]@correction.get(n,identity)
        relative=solved_world.get(key,identity).transposed()@desired
        mapped=local[n].transposed()@relative@local[n]
        solved_world[n]=(solved_world.get(key,identity)@local[n]@mapped@local[n].transposed()).to_quaternion().normalized().to_matrix()
        assert abs(mapped.determinant()-1)<.0001
        bones[n].rotation_mode='QUATERNION'
        bones[n].rotation_quaternion=mapped.to_quaternion()
    if i%30==0:
        bpy.context.view_layer.update()
        assert all(math.isfinite(c) for b in bones for c in b.tail)
        for n,child in targets.items():
            expected=source_world[n]@offsets[child]
            old=previous_world[n]@(bones[child].bone.head_local-bones[n].bone.head_local)
            actual=bones[child].head-bones[n].head
            for bucket,direction in zip(errors,(old,actual)):
                bucket.append(math.degrees(expected.angle(direction)))
        for side in ('Left','Right'):
            hand=side+'Hand'
            arm=side+'LowerArm'
            def delta(n):
                return bones[n].matrix.to_3x3()@local[n].transposed()
            original=source_world[arm].transposed()@source_world[hand]
            actual=delta(arm).transposed()@delta(hand)
            # Project the residual rotation onto the source forearm axis.
            q=(actual@original.transposed()).to_quaternion()
            axial=abs(Vector((q.x,q.y,q.z)).dot(offsets[hand].normalized()))
            twists.append(math.degrees(2*math.atan2(axial,abs(q.w))))
            for tip,end in tips.items():
                if not tip.startswith(side):continue
                point=source_world[tip]@end
                joint=tip
                while joint!=hand:
                    parent=bones[joint].parent.name
                    point+=source_world[parent]@offsets[joint]
                    joint=parent
                reach.append(((bones[tip].tail-bones[hand].head)*1000-point*10).length)
        mesh=body.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
        assert all(math.isfinite(c) for v in mesh.vertices for c in v.co)
assert len(twists)==22 and len(reach)==110 and all(map(math.isfinite,twists+reach))
for title,samples in [('Wrist twist deg',twists),('Tip error mm',reach)]:
    print(title,len(samples),sum(samples)/len(samples),max(samples))
print('Arm angle mean/max in degrees',[(round(sum(b)/len(b),4),round(max(b),4)) for b in errors])
assert max(errors[1])<.1
print('Axis check',len(names),len(frames),'mesh samples',len(frames[::30]))
