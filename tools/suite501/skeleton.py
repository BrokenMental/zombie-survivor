"""Bind the traveler in place, keeping facial detail rigid and blending joint rings."""
body_parts=list(actor.objects)
rig=link(bpy.data.objects.new('Traveler501',bpy.data.armatures.new('Human')))
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
bones=rig.data.edit_bones
def bone(key,a,b,parent=None):
    joint=bones.new(key)
    joint.head=a
    joint.tail=b
    if parent:
        joint.parent=bones[parent]
    joint.align_roll(Vector((0,1,0)))

bone('Hips',(0,0,.84),(0,0,.99))
bone('Spine',(0,0,.99),(0,0,1.21),'Hips')
bone('Chest',(0,0,1.21),(0,0,1.435),'Spine')
bone('Neck',(0,0,1.435),(0,0,1.535),'Chest')
bone('Head',(0,0,1.535),(0,0,1.765),'Neck')
for s,side in [(-1,'Right'),(1,'Left')]:
    bone(side+'Shoulder',(s*.04,0,1.384),(s*.196,0,1.364),'Chest')
    bone(side+'UpperArm',(s*.196,0,1.364),(s*.263,-.027,1.112),side+'Shoulder')
    bone(side+'LowerArm',(s*.263,-.027,1.112),(s*.274,-.104,.849),side+'UpperArm')
    bone(side+'Hand',(s*.274,-.104,.849),(s*.268,-.116,.733),side+'LowerArm')
    bone(side+'UpperLeg',(s*.09,0,.865),(s*.105,-.021,.487),'Hips')
    bone(side+'LowerLeg',(s*.105,-.021,.487),(s*.126,.012,.119),side+'UpperLeg')
    bone(side+'Foot',(s*.126,.012,.119),(s*.126,-.14,.056),side+'LowerLeg')
    bone(side+'Toes',(s*.126,-.14,.056),(s*.126,-.192,.047),side+'Foot')
# Derive the joint chain from each finger's own Bezier guides in rest space.
digits=('Index','Middle','Ring','Little','Thumb')
chains={}
for part in body_parts:
    name=part.name.split('.')[0]
    if name not in digits: continue
    points=[v.co.copy() for v in part.data.splines[0].bezier_points]
    side='Left' if points[0].x>0 else 'Right'
    parent=side+'Hand'
    labels=('Metacarpal','Proximal','Distal') if name=='Thumb' else ('Proximal','Intermediate','Distal')
    chain=[]
    for level,label in enumerate(labels):
        child=side+name+label
        bone(child,points[level],points[level+1],parent)
        chain.append(child)
        parent=child
    chains[side,name]=(points,chain)
assert len(chains)==10 and len(bones)==51
bpy.ops.object.mode_set(mode='OBJECT')
def blend(z,below,above,center,width):
    v=max(0,min(1,.5+.5*(z-center)/width))
    v=v*v*(3-2*v)
    return [(below,1-v),(above,v)]

def weights(name,x,y,z):
    side='Left' if x>0 else 'Right'
    if name in digits:
        guide,joints=chains[side,name]
        # Project onto the nearest segment to avoid twisting the short thumb tip.
        p=Vector((x,y,z))
        def distance(i):
            a,b=guide[i:i+2]
            t=max(0,min(1,(p-a).dot(b-a)/(b-a).length_squared))
            return (p-a.lerp(b,t)).length_squared,i+t
        position=min(distance(i) for i in range(3))[1]
        for i in range(3):
            if position<i+.31:
                return blend(position,side+'Hand' if i==0 else joints[i-1],joints[i],i,.31)
        return [(joints[-1],1)]
    if name in ('Sleeve','Rolled cuff','Forearm','Palm') or name.startswith('Watch'):
        if z>1.29:
            return blend(z,side+'UpperArm',side+'Shoulder',1.365,.078)
        if z>1:
            return blend(z,side+'LowerArm',side+'UpperArm',1.115,.055)
        return blend(z,side+'Hand',side+'LowerArm',.844,.043)
    if name in ('Boot welt','Lace boot','Boot laces'):
        return blend(z,side+'Foot',side+'LowerLeg',.124,.051)
    if name in ('Field trousers','Gusset pocket','Pocket flap','Outseam'):
        if z>.666:
            return blend(z,side+'UpperLeg','Hips',.842,.073)
        return blend(z,side+'LowerLeg',side+'UpperLeg',.49,.071)
    if name=='Trouser yoke':
        return [('Hips',1)]
    if name=='Neck':
        return blend(z,'Chest','Neck',1.46,.055)
    if name=='Pack loop': return [('Chest',1)]
    if z>1.485:
        return [('Head',1)]
    if name in ('Daypack','Strap','Slider','Buckle','Map pocket','Storm flap','Harness'):
        return [('Chest',1)]
    return blend(z,'Hips','Spine',1,.078) if z<1.105 else blend(z,'Spine','Chest',1.19,.09)

bpy.ops.object.select_all(action='DESELECT')
for o in body_parts:
    o.select_set(True)
bpy.context.view_layer.objects.active=body_parts[0]
bpy.ops.object.convert(target='MESH')
for o in body_parts:
    groups={}
    for vertex in o.data.vertices:
        p=o.matrix_world@vertex.co
        for key,w in weights(o.name.split('.')[0],*p):
            if w<1e-6:
                continue
            if key not in groups:
                groups[key]=o.vertex_groups.new(name=key)
            groups[key].add([vertex.index],w,'REPLACE')
bpy.ops.object.join()
body=bpy.context.object
body.name='Traveler skin'
body.parent=rig
body.modifiers.new('Skeleton','ARMATURE').object=rig
rig.location=(.36,.60,.023)
rig.rotation_euler.z=.5
def pose(key,x,y,z):
    b=rig.pose.bones[key]
    b.rotation_mode='XYZ'
    b.rotation_euler=(x,y,z)

pose('Head',.03,-.15,.034)
pose('Spine',-.038,.03,.028)
pose('LeftLowerArm',.43,0,-.06)
pose('RightLowerArm',.16,0,.05)
pose('RightUpperLeg',.063,0,.062)
pose('RightLowerLeg',-.115,0,.009)
pose('LeftUpperLeg',-.056,0,-.036)
pose('LeftLowerLeg',.038,0,0)
assert all(v.groups and abs(sum(g.weight for g in v.groups)-1)<.0001 for v in body.data.vertices)
print('Skin:',len(body.data.vertices),'vertices,',len(rig.data.bones),'bones')
cameras['figure']=view('Full height',(.96,-3.01,1.28),(.36,.6,.92),39)
cameras['back']=view('Pack',(1.08,3.05,1.48),(.36,.6,1.258),46)
