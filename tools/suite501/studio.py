"""Build the independent 501 art study from an empty Blender file (metres, Z up)."""
from math import sin, cos, pi, exp, sqrt, copysign
from pathlib import Path
import random
import sys
import bpy
from mathutils import Vector

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
rng = random.Random(501)
out = Path(__file__).resolve().parents[2] / "Builds/Suite501"
if 'axis-check' in sys.argv:
    out=Path(sys.argv[sys.argv.index('axis-check')+1]).parent
if 'campaign' in sys.argv:
    out=Path(sys.argv[sys.argv.index('campaign')+1])
out.mkdir(parents=True, exist_ok=True)
args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
tau = 2*pi

def group(label):
    global collection
    collection = bpy.data.collections.new(label)
    scene.collection.children.link(collection)
    return collection

def link(o):
    collection.objects.link(o)
    return o

def rgb(h):
    return tuple((int(h[i:i+2], 16)/255)**2.2 for i in (0,2,4))+(1,)

def material(label, h, rough=.55, metal=0, texture=None, glow=0):
    m = bpy.data.materials.new(label)
    m.diffuse_color = rgb(h)
    m.use_nodes = True
    tree = m.node_tree
    bs = tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value = rgb(h)
    bs.inputs['Roughness'].default_value = rough
    bs.inputs['Metallic'].default_value = metal
    if glow:
        bs.inputs['Emission Color'].default_value = rgb(h)
        bs.inputs['Emission Strength'].default_value = glow
    if texture:
        def node(kind, x, y):
            n = tree.nodes.new('ShaderNode'+kind)
            n.location = (x,y)
            return n
        coord = node('TexCoord',-1250,0)
        stretch = node('VectorMath',-1020,0)
        stretch.operation = 'MULTIPLY'
        stretch.inputs[1].default_value = dict(oak=(2,38,27),floor=(35,2,31),
            cloth=(160,160,160),stone=(4,4,4),sea=(.6,5,1),skin=(280,280,280))[texture]
        noise = node('TexNoise',-820,0)
        noise.inputs['Scale'].default_value = 2.1
        noise.inputs['Detail'].default_value = 5
        noise.inputs['Roughness'].default_value = .61
        ramp = node('ValToRGB',-550,120)
        strength = dict(oak=.59,floor=.46,cloth=.17,stone=.22,sea=.32,skin=.06)[texture]
        for el,v in zip(ramp.color_ramp.elements,(-1,1)):
            el.position = .5+.28*v
            el.color = tuple(min(1,c*(1+strength*v)) for c in rgb(h)[:3])+(1,)
        bump = node('Bump',-325,-170)
        bump.inputs['Strength'].default_value = .22
        bump.inputs['Distance'].default_value = {'sea':.16,'skin':.00016,'cloth':.0009}.get(texture,.002)
        for a,b in [(coord.outputs['Object'],stretch.inputs[0]),(stretch.outputs[0],noise.inputs[0]),
                    (noise.outputs['Fac'],ramp.inputs[0]),(ramp.outputs[0],bs.inputs['Base Color']),
                    (noise.outputs['Fac'],bump.inputs['Height']),(bump.outputs[0],bs.inputs['Normal'])]:
            tree.links.new(a,b)
    return m

def mesh(name,points,faces,mat,smooth=True):
    data = bpy.data.meshes.new(name)
    data.from_pydata(points,[],faces)
    data.update()
    data.materials.append(mat)
    if smooth:
        for p in data.polygons:
            p.use_smooth=True
    return link(bpy.data.objects.new(name,data))

def bevel(o,r):
    if r:
        b=o.modifiers.new('Milled radius','BEVEL')
        b.width=r
        b.segments=4
        b.harden_normals=True
        o.modifiers.new('Planar normals','WEIGHTED_NORMAL')
    return o

def slab(name,at,dims,mat,r=.004,rot=(0,0,0)):
    x,y,z=[v*.5 for v in dims]
    verts=[(a*x,b*y,c*z) for c in (-1,1) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    faces=[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,i+4) for i in range(4)]
    o=mesh(name,verts,faces,mat,False)
    o.location=at
    o.rotation_euler=rot
    return bevel(o,r)

def surface(name,m,n,fn,mat,loop=False,cap=False):
    verts=[fn(i/m if loop else i/(m-1),j/(n-1)) for j in range(n) for i in range(m)]
    faces=[]
    for j in range(n-1):
        for i in range(m if loop else m-1):
            a=j*m+i
            b=j*m+(i+1)%m
            faces.append((a,b,b+m,a+m))
    if cap:
        faces.extend((tuple(reversed(range(m))),tuple(range(m*(n-1),m*n))))
    return mesh(name,verts,faces,mat)

def signed(x,p):
    return copysign(abs(x)**p,x)

def loft(name,rows,mat,sides=32,power=1,warp=None,sub=1):
    # Each horizontal section specifies height, radii and centre in metres.
    def vertex(u,v):
        z,rx,ry,x,y=rows[round(v*(len(rows)-1))]
        a=tau*u
        q=(x+rx*signed(cos(a),power),y+ry*signed(sin(a),power),z)
        return warp(*q,a) if warp else q
    o=surface(name,sides,len(rows),vertex,mat,True,True)
    if sub:
        s=o.modifiers.new('Continuous sections','SUBSURF')
        s.levels=s.render_levels=sub
    return o

def ell(name,at,radii,mat,rot=(0,0,0),m=24,n=15):
    def fn(u,v):
        t=(v-.5)*(pi-.001)
        return radii[0]*cos(t)*cos(tau*u),radii[1]*cos(t)*sin(tau*u),radii[2]*sin(t)
    o=surface(name,m,n,fn,mat,True,True)
    o.location=at
    o.rotation_euler=rot
    return o

def rod(name,a,b,r,mat,end=None,n=20):
    d=Vector(b)-Vector(a)
    end=r if end is None else end
    o=loft(name,[(0,r,r,0,0),(d.length,end,end,0,0)],mat,n,sub=0)
    o.location=a
    o.rotation_euler=d.to_track_quat('Z','Y').to_euler()
    return o

def stroke(name,pts,r,mat,taper=None):
    data=bpy.data.curves.new(name,'CURVE')
    data.dimensions='3D'
    data.resolution_u=5
    data.bevel_depth=r
    data.bevel_resolution=2
    data.use_fill_caps=True
    spline=data.splines.new('BEZIER')
    spline.bezier_points.add(len(pts)-1)
    for i,(p,co) in enumerate(zip(spline.bezier_points,pts)):
        p.co=co
        p.handle_left_type=p.handle_right_type='AUTO'
        if taper:
            p.radius=taper[i]
    data.materials.append(mat)
    return link(bpy.data.objects.new(name,data))

def light(name,at,aim,power,color,size,kind='AREA'):
    data=bpy.data.lights.new(name,kind)
    data.energy=power
    data.color=rgb(color)[:3]
    if kind=='AREA':
        data.size=size
    elif kind=='SUN':
        data.angle=size
    else:
        data.shadow_soft_size=size
    o=link(bpy.data.objects.new(name,data))
    o.location=at
    o.rotation_euler=(Vector(aim)-Vector(at)).to_track_quat('-Z','Y').to_euler()
    return o

def view(name,at,aim,lens):
    data=bpy.data.cameras.new(name)
    o=link(bpy.data.objects.new(name,data))
    o.location=at
    o.rotation_euler=(Vector(aim)-Vector(at)).to_track_quat('-Z','Y').to_euler()
    data.lens=lens
    data.clip_end=3000
    return o

def include(name):
    path=Path(__file__).with_name(name+'.py')
    exec(compile(path.read_text(encoding='utf8'),str(path),'exec'),globals())

include('interior')
if 'room' not in args:
    include('traveler')
if 'axis-check' in args:
    include('axis_check')
    sys.exit(0)
if 'motion-check' in args:
    include('motion_check')
    sys.exit(0)
if 'campaign' in args:
    sys.exit(0)
scene.render.engine='CYCLES'
scene.cycles.samples=12 if 'draft' in args else 56
scene.cycles.use_denoising=True
scene.cycles.max_bounces=7
scene.cycles.sample_clamp_indirect=4
prefs=bpy.context.preferences.addons['cycles'].preferences
if any(d[0]=='OPTIX' for d in prefs.get_device_types(bpy.context)):
    prefs.compute_device_type='OPTIX'
    prefs.refresh_devices()
    for dev in prefs.devices:
        dev.use=dev.type=='OPTIX'
    if any(dev.use for dev in prefs.devices):
        scene.cycles.device='GPU'
scene.render.resolution_x=1600
scene.render.resolution_y=960
scene.render.resolution_percentage=55 if 'draft' in args else 100
scene.render.image_settings.file_format='JPEG'
scene.render.image_settings.quality=95
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
scene.camera=cameras['suite']
if 'save' in args:
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'Seaview501.blend'),compress=True)
for key in args:
    if key in cameras:
        scene.camera=cameras[key]
        scene.render.filepath=str(out/(key+'.jpg'))
        bpy.ops.render.render(write_still=True)
if 'export' in args:
    include('exchange')
