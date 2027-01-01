"""Write FBX geometry and a linear colour/material manifest for the Unity study."""
import json
import math
def select(items):
    bpy.ops.object.select_all(action='DESELECT')
    for o in items:
        o.select_set(True)
    bpy.context.view_layer.objects.active=items[0]

def fbx(name,items):
    select(items)
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,
        object_types={'MESH','ARMATURE','OTHER'},apply_scale_options='FBX_SCALE_UNITS',
        add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',
        use_mesh_modifiers=True,mesh_smooth_type='OFF',use_custom_props=False)

rig.location=(0,0,0)
rig.rotation_euler.z=0
for b in rig.pose.bones:
    b.matrix_basis.identity()
bpy.context.view_layer.update()
fbx('Visitor',[rig,body])
# Keep objects separate so handles and panels can be animated independently.
fbx('Suite',[o for c in (shell,wall,desk,world) for o in c.objects if o.type in ('MESH','CURVE')])
rows=[]
for m in bpy.data.materials:
    if not m.use_nodes:
        continue
    node=m.node_tree.nodes.get('Principled BSDF')
    if node is None:
        continue
    def read(k):
        return node.inputs[k].default_value
    rows.append(dict(name=m.name,color=list(m.diffuse_color[:3]),rough=read('Roughness'),
                     metal=read('Metallic'),light=read('Emission Strength')))
(out/'Surfaces.json').write_text(json.dumps({'items':rows},indent=2),encoding='utf8')
