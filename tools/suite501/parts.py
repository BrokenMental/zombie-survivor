"""Bake the study directly into the campaign's metre and palette space."""
import struct
from collections import defaultdict

parts=defaultdict(list)
def collect(key,names,paint,convert,ratio=1,step=1):
    count=0
    for obj in objects:
        name=obj.name.split('.')[0]
        if name not in names.split('|'): continue
        count+=1
        if (count-1)%step: continue
        if obj.type=='CURVE':
            obj.data.resolution_u=2
            obj.data.bevel_resolution=0
        for mod in obj.modifiers:
            if mod.type=='BEVEL': mod.segments=2
            if mod.type=='SUBSURF': mod.levels=min(1,mod.levels)
        if ratio<1 and obj.type=='MESH':
            mod=obj.modifiers.new('Game density','DECIMATE')
            mod.ratio=ratio
        evaluated=obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
        data=evaluated.to_mesh()
        data.calc_loop_triangles()
        points=[convert(*(obj.matrix_world@v.co)) for v in data.vertices]
        triangles=[tuple(t.vertices) for t in data.loop_triangles]
        if points and triangles: parts[key].append((paint,points,triangles))
        evaluated.to_mesh_clear()
    assert count,key
objects=list(actor.objects)
def head(x,y,z):
    # Keep the crown and facial patches aligned while bringing the chin closer to the collar.
    return x*1.08,.36+(z-1.509)*.98,-y*.97
def torso(x,y,z):
    # Ease the shirt hem up to the waistband, away from the thigh sockets.
    return x*.95,(z-1.11)*.91+.019*bell(z-1.414,.069)+.119*max(0,min(1,(1.15-z)/.255)),-y
collect('face','Face',16,head,.53)
collect('face','Ear',16,head,.35)
collect('face','Concha',8,head,.35)
collect('mouth','Lips',8,head,.72)
collect('face','Nostril',6,head)
collect('mouth','Lip line',6,head)
collect('eyes','Brow',6,head)
include('eyelids')
collect('face','Helix',16,head)
collect('hair','Hairline|Hair cap',17,lambda x,y,z:head(x*1.035,y*1.03,z+.002),.20)
collect('hair','Fringe|Crown',21,head,step=4)
collect('neck','Neck',16,lambda x,y,z:(x*(1+.18*bell(z-1.44,.05)),.24+(z-1.354)*.94,-y))
collect('shirt','Henley',2,torso,.4)
collect('shirt','Crew rib|Placket',4,torso,.58)
collect('shirt','Horn button',15,torso)
collect('pack','Daypack|Harness',4,torso,.46)
collect('pack','Map pocket|Storm flap|Strap|Pack loop',0,torso)
collect('pack','Slider|Buckle',14,torso)
# Canonical right leg as a signed cross section around the thigh and shin.
# Its longitudinal coordinate becomes a joint fraction at runtime.
def trouser(x,y,z):
    t=(.865-z)/.378 if z>=.487 else 1+(.487-z)/.368
    f=max(0,min(1,t))
    g=max(0,min(1,t-1))
    return (x-.09-.015*f-.021*g)*.91,t,(-y-.021*f+.033*g)*.86
def shoe(x,y,z):
    return (x-.126)*.91,z-.073,(-y-.063)*.88
objects=[o for o in objects if o.name.split('.')[0] in ('Field trousers','Gusset pocket','Pocket flap','Outseam','Boot welt','Lace boot','Boot laces')
         and (o.location.x>0 if o.location.x else (o.data.vertices[0].co.x>0 if o.type=='MESH' else o.data.splines[0].bezier_points[0].co.x>0))]
collect('trousers','Field trousers|Gusset pocket',1,trouser,.36)
collect('trousers','Pocket flap|Outseam',11,trouser)
collect('shoe','Boot welt',0,shoe)
collect('shoe','Lace boot',8,shoe,.51)
collect('shoe','Boot laces',7,shoe)
objects=list(desk.objects)
def chair(x,y,z):
    # Taper the bent back into the 55 cm backrest collider without narrowing the seat.
    back=max(0,min(1,(z-.51)/.17))
    return (y-.07)*(.815-.047*back),z*1.079,max(-.29,(x-2.09)*.85)
collect('chair','Chair seat|Bent upholstered shell',9,chair,.26)
collect('chair','Splayed leg',8,chair)
objects=list(wall.objects)
bed=lambda x,y,z:((.1-y)*.969,z*1.15,-(x+1.76)*1.4)
collect('bed','Recessed bed plinth',8,bed)
collect('bed','Bed surround',4,bed)
collect('bed','Fitted sheet',5,bed)
objects=[o for o in objects if o.location.x < -2.55]
collect('bed','Feather bolster',7,lambda x,y,z:(.1-y,.76+(z-.68)*.58,-(x+1.76)*1.24),.082)
# Anatomical landmarks are local to the rotating head. Use a separate hollow-cheeked
# skull so the shape and jaw can change independently of the traveler's face.
def infected(x,y,z):
    a=bell(z-1.60,.023)*bell(abs(x)-.045,.021)
    return x*(1.27+.04*sin(31*z)),.393+(z-1.509)*1.12,-1.16*y-.014*a
objects=list(actor.objects)
collect('infected','Face',3,infected,.32)
collect('infected','Ear',3,infected,.32)
collect('infected','Brow|Nostril',6,infected)
collect('infected','Eye',7,infected,.19)
collect('infected','Lid',4,infected)
collect('infected','Hairline|Hair cap',0,infected,.095)
collect('infected','Fringe',0,infected,step=9)
def dimensions(key):
    axes=tuple(zip(*(p for _,points,_ in parts[key] for p in points)))
    return [(min(a),max(a)) for a in axes]
for key in parts:
    print('Bounds',key,dimensions(key))
    assert all(-4<lo<=hi<4 for lo,hi in dimensions(key)),key
assert abs(dimensions('shoe')[1][0]+.069)<.001
assert min(dimensions('trousers')[1])<0 and 1.95<max(dimensions('trousers')[1])<2.05
assert .59<dimensions('hair')[1][1]<.65
assert max(map(abs,dimensions('chair')[0]))<.29
assert max(map(abs,dimensions('chair')[2]))<.295
assert max(map(abs,dimensions('bed')[0]))<1.05
assert .85<dimensions('chair')[1][1]<1.08
assert 1.46<dimensions('bed')[2][1]<1.78
assert sum(len(p) for key in ('face','eyes','mouth','hair','neck','shirt','pack') for _,p,_ in parts[key])<16000
with (out/'Coast.bytes').open('wb') as stream:
    def put(fmt,*data):stream.write(struct.pack('<'+fmt,*data))
    put('I',len(parts))
    for key,sections in parts.items():
        print('Coast',key,sum(len(p) for _,p,_ in sections))
        put('B',len(key))
        stream.write(key.encode('ascii'))
        put('I',len(sections))
        for paint,points,triangles in sections:
            put('BII',paint,len(points),len(triangles))
            for point in points:put('fff',*point)
            for face in triangles:put('III',*face)
