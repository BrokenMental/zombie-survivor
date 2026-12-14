"""Original traveler parts. Run with Blender in factory/background mode. No external inputs."""
from math import cos, sin, pi, copysign
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector

OUT = Path(__file__).resolve().parents[1] / "Assets/_Game/Resources/TravelerDetails.fbx"
# Swatches in TravelerFabrics, shared with ArenaModels.Paint.
INK, CANVAS, JADE, PINE, CREAM = 0, 1, 2, 4, 5
SAND, CLAY, COPPER, BLUE, STEEL, SUN = 7, 8, 9, 11, 13, 15
HAIR, SHADE = 17, 18

def signed_pow(value, power):
    return copysign(abs(value) ** power, value)


class Part:
    """Dimensions in millimetres, Y up. Disconnected shells share one atlas and one mesh."""

    def __init__(self, name):
        self.name = name
        self.points, self.faces, self.swatches = [], [], []

    def rings(self, loops, color):
        n = len(loops[0])
        start = len(self.points)
        for row, loop in enumerate(loops):
            base = len(self.points)
            for point in loop:
                x, y, z = point
                self.points.append((-x / 1000, -z / 1000, y / 1000))
                self.swatches.append(color)
            if row:
                for i in range(n):
                    a, b = base + i, base + (i + 1) % n
                    self.faces.append((a - n, b - n, b, a))
        self.faces += [tuple(reversed(range(start, start + n))), tuple(range(base, base + n))]

    def loft(self, color, sections, power=.55, sides=16):
        loops = []
        for x, y, z, rx, rz in sections:
            loops.append([(x + rx * signed_pow(cos(i * 2*pi/sides), power), y,
                           z + rz * signed_pow(sin(i * 2*pi/sides), power)) for i in range(sides)])
        self.rings(loops, color)

    def sweep(self, color, guide, path, sides=8, power=1):
        """Parallel cross sections along the spine, with a user-specified width direction."""
        points = [Vector(row[:3]) for row in path]
        loops = []
        for i, (_, _, _, w, d) in enumerate(path):
            axis = (points[min(i+1, len(path)-1)] - points[max(i-1, 0)]).normalized()
            v = axis.cross(Vector(guide)).normalized()
            u = v.cross(axis)
            assert u.length > .99
            loops.append([points[i] + u * (w * signed_pow(cos(j * 2*pi/sides), power))
                          + v * (d * signed_pow(sin(j * 2*pi/sides), power)) for j in range(sides)])
        self.rings(loops, color)

    def finish(self, subdivide=False):
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.points, [], self.faces)
        assert not mesh.validate()
        bm = bmesh.new()
        bm.from_mesh(mesh)
        assert all(e.is_manifold for e in bm.edges)
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        bm.to_mesh(mesh)
        bm.free()
        layer = mesh.uv_layers.new(name="TravelerFabrics")
        for face in mesh.polygons:
            face.use_smooth = True
            for index in face.loop_indices:
                vi = mesh.loops[index].vertex_index
                paint = self.swatches[vi]
                x, _, y = self.points[vi]
                u, v = ((paint % 16) + .5) / 16, .125 if paint >= 16 else .5
                if paint in (CANVAS, BLUE, JADE):
                    u += x * .105
                    v += y * .50
                layer.data[index].uv = (u, v)
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.collection.objects.link(obj)
        if subdivide:
            bpy.context.view_layer.objects.active = obj
            smooth = obj.modifiers.new("Round the locks", "SUBSURF")
            smooth.levels = smooth.render_levels = 1
            bpy.ops.object.modifier_apply(modifier=smooth.name)
            reduce = obj.modifiers.new("Keep the silhouette", "DECIMATE")
            reduce.ratio = .52
            bpy.ops.object.modifier_apply(modifier=reduce.name)
            # A lock uses one palette cell. Avoid UV splits from interpolation roundoff.
            for loop in obj.data.uv_layers.active.data:
                loop.uv = ((int(loop.uv.x * 16) + .5) / 16, .125)
        print(self.name, len(obj.data.vertices), "vertices")


X, Y, Z = (1, 0, 0), (0, 1, 0), (0, 0, 1)


def daypack():
    bag = Part("Daypack")
    bag.loft(CANVAS, [(0,-151,-210,108,69), (0,-146,-212,146,99), (0,-125,-213,164,112),
                      (0,-72,-215,170,119), (0,68,-218,163,113), (0,164,-211,157,114),
                      (0,209,-207,143,99), (0,235,-198,114,78), (0,239,-194,67,55)], .48, 24)
    # Reinforced base, storm flap and bulging front pocket.
    bag.loft(INK, [(0,-159,-215,106,73), (0,-153,-214,151,102), (0,-130,-214,168,115),
                   (0,-103,-215,172,120), (0,-98,-215,171,121)], .48)
    bag.loft(BLUE, [(0,-129,-317,87,32), (0,-119,-320,118,45), (0,-90,-322,126,50),
                    (0,-19,-322,127,51), (0,7,-322,117,44), (0,13,-319,102,37)], .47)
    bag.loft(BLUE, [(0,52,-301,97,43), (0,62,-298,138,55), (0,94,-283,159,69),
                    (0,175,-235,167,103), (0,212,-205,153,110), (0,241,-200,124,89),
                    (0,249,-199,83,62)], .50, 24)
    bag.sweep(INK, Z, [(-62,221,-198,12,10), (-56,274,-195,12,10),
                        (-41,285,-193,12,10), (41,285,-193,12,10), (56,274,-195,12,10),
                        (62,221,-198,12,10)])
    bag.sweep(COPPER, Y, [(-136,80,-326,4,4), (-86,60,-346,4,4), (0,55,-349,4,4),
                          (86,60,-346,4,4), (136,80,-326,4,4)])
    bag.sweep(INK, Y, [(-121,-24,-348,6,5),(-88,-18,-369,6,5),(0,-17,-375,6,5),
                       (88,-18,-369,6,5),(121,-24,-348,6,5)])
    bag.sweep(SUN, X, [(65,-17,-375,5,5),(66,-26,-380,5,4),(58,-50,-380,8,4)])
    for s in (-1, 1):
        x = 93*s
        bag.sweep(CLAY, X, [(x,238,-251,14,5),(x,211,-312,15,6),(x,170,-341,15,6),
                            (x,113,-351,15,6),(x,62,-346,15,6),(x,26,-340,11,5)], power=.42)
        bag.loft(STEEL, [(x,64,-349,19,8),(x,69,-349,22,11),(x,93,-349,22,11),
                         (x,98,-349,19,8)], .38, 12)
        bag.loft(INK, [(x,73,-359,14,3),(x,89,-359,14,4)], .38, 12)
        bag.sweep(INK, Z, [(s*135,-38,-280,14,6),(s*169,-38,-248,14,6),
                           (s*171,-38,-185,14,6),(s*144,-38,-145,14,6)], power=.5)
    # Original sun and two ridges, stitched on a small oval patch.
    for color, z, w, h in [(SAND,-347,53,40), (PINE,-351,47,34)]:
        bag.sweep(color, X, [(0,134,z+17,w,h),(0,134,z,w,h),(0,134,z-3,w-2,h-2)], 20)
    bag.sweep(SUN, X, [(-16,144,-352,10,10),(-16,144,-357,10,10)], 12)
    bag.sweep(CREAM, Z, [(-32,119,-358,2,3),(-6,140,-358,2,4),(3,130,-358,2,4),
                         (14,149,-358,2,4),(34,120,-358,2,3)], 6)
    bag.finish()


def hair():
    hair = Part("Waves")
    # Locks sweep away from an off-centre part. The existing fitted scalp supports the tips.
    for i in range(6):
        t = i / 5
        hair.sweep(HAIR if i % 3 else SHADE, Z, [
            (-39,592,63-137*t,10,9), (-14,625-20*t,66-152*t,26,19),
            (24,636-19*t,78-167*t,29,22), (69,618-23*t,82-172*t,28,21),
            (97,589-22*t,76-168*t,26,20), (118-27*t,564-26*t,56-156*t,23,15),
            (121-43*t,502-42*t,34-148*t,3,3)], 6)
    for i in range(5):
        t = i/4
        hair.sweep(HAIR if i % 2 else SHADE, Z, [
            (-25,590,53-110*t,8,7), (-52,624-19*t,66-140*t,20,18),
            (-86,602-16*t,75-163*t,23,21), (-116+9*t,566-20*t,61-175*t,21,17),
            (-129+34*t,517-10*t,42-155*t,14,9), (-115+37*t,474-12*t,30-136*t,2,2)], 6)
    for i in range(4):
        hair.sweep(HAIR if i % 2 else SHADE, X, [
            (-52+8*i,563,45,13,10),(-45+12*i,610+4*i,96,29,26),
            (-15+17*i,590+7*i,124-8*i,25,22),(14+21*i,552+7*i,137-9*i,20,12),
            (36+21*i,524+9*i,122-14*i,7,5),(42+21*i,512+7*i,111-16*i,2,2)], 6)
    for i in range(7):
        a = (i-3)*.33
        path = []
        for y, r, width, depth, twist in [(600,61,10,8,.48),(598,100,21,14,.37),
                                          (564,121,28,16,.21),(529,131,27,12,0),
                                          (502,130,21,8,-.16),(465+12*abs(a)+8*(i%3),116,2,2,-.27)]:
            path.append((r*sin(a+twist),y,-r*cos(a+twist),width,depth))
        hair.sweep(SHADE if i%4==2 else HAIR, (cos(a),0,sin(a)), path, 6)
    hair.finish(subdivide=True)


def shoe():
    shoe = Part("Hiker")
    shoe.loft(INK, [(0,-65,3,71,130),(0,-61,3,81,144),(0,-47,2,83,148)], .62)
    shoe.loft(SAND, [(0,-48,2,83,148),(0,-35,2,83,148),(0,-30,2,80,145)], .62)
    shoe.loft(CANVAS, [(0,-33,2,80,145),(0,-7,2,80,143),(0,17,-6,76,133),
                       (0,34,-21,70,112),(0,64,-47,66,85),(0,96,-60,62,69)], .68)
    shoe.loft(INK, [(0,69,-57,66,73),(0,84,-58,69,74),(0,101,-60,64,69),
                    (0,106,-60,58,65)], .85)
    shoe.loft(CLAY, [(0,56,-127,13,7),(0,105,-126,14,8),(0,114,-122,12,8)], .45, 10)
    for i in range(3):
        y, z = 39+i*12, 83-i*22
        for s in (-1, 1):
            shoe.sweep(CREAM, Y, [(s*40,y-9,z-1,4,4),(0,y+3,z,4,4),(-s*40,y+3,z-15,4,4)], 6)
    for s in (-1, 1):
        shoe.sweep(COPPER, Z, [(s*68,3,85,6,3),(s*78,-3,33,10,4),
                               (s*76,15,-27,10,4),(s*67,46,-86,6,4)], 6)
    shoe.finish()


def export_parts(path):
    result = bpy.ops.export_scene.fbx(filepath=str(path), object_types={'MESH'}, bake_anim=False,
                                      axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                      use_tspace=False, add_leaf_bones=False, path_mode='STRIP')
    if result != {'FINISHED'}:
        raise RuntimeError(f"FBX export failed: {result}")


if __name__ == "__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    daypack()
    hair()
    shoe()
    export_parts(OUT)
