"""Build ten original outfits around the game's chest pivot, in millimetres."""
from math import cos, sin, pi
from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.dont_write_bytecode = True
from build_traveler import Part, X, Y, export_parts, signed_pow

OUT = Path(__file__).resolve().parents[1] / "Assets/_Game/Resources/UndeadOutfits.fbx"
INK, DENIM, JADE, PINE, IVORY, BLACK = 0, 1, 2, 4, 5, 6
SAND, RUST, OCHRE, NAVY, STEEL, SILVER, AMBER = 7, 8, 9, 11, 13, 14, 15

# Garment, waist radius, shoulder radius, chest depth, hump, hem length, lateral lean.
CUTS = {
    "Walker":   (JADE,  163, 225, 153,  12, 332, -12),
    "Runner":   (RUST,  134, 211, 130,   0, 302,  12),
    "Brute":    (RUST,  253, 339, 226,  32, 361,  -9),
    "Ambusher": (BLACK, 143, 197, 142,  50, 407, -18),
    "Croucher": (OCHRE, 164, 222, 174, 105, 349,  16),
    "Tracker":  (NAVY,  159, 227, 150,  63, 420,  -6),
    "Brawler":  (PINE,  172, 273, 167,  11, 318,  11),
    "Charger":  (AMBER, 183, 272, 179,  23, 345,  -9),
    "Armored":  (STEEL, 230, 332, 213,  12, 360,   0),
    "Lunger":   (RUST,  130, 192, 129,  17, 384,  21),
}


def outfit(name, cut):
    color, waist, shoulder, depth, hump, length, drift = cut
    heavy = name in ("Armored", "Brute")
    hood = name in ("Tracker", "Ambusher")
    high = 180 if heavy else 123
    neck = 266 if heavy else 232
    power = .74 if heavy else .91
    # Each row holds the height, width, front and back distances, and centre offset.
    long_coat = hood or name == "Lunger"
    hem = max(231, waist+55) if long_coat else waist+26
    rows = [
        (-length, hem, 176 if long_coat else depth*.85, 186 if long_coat else depth*.83, -drift*.4),
        (-251, 213 if long_coat else waist+13, 155 if long_coat else depth*.84,
         163 if long_coat else depth*.78, -drift*.4),
        (-202, waist, depth*.79, depth*.76, 0),
        (-123, waist+3, depth*.88, depth*.78, drift*.4),
        (-36, waist*.54 + shoulder*.46, depth, depth*.84, drift),
        (57, shoulder*.92, depth*1.1, depth*.87+hump*.5, drift*.6),
        (high, shoulder, depth*1.06, depth*.82+hump, 0),
        (high+46, shoulder*.91, depth*.96, depth*.72+hump, -drift*.3),
        (neck-14, 137, 143, 65+hump, 0),
        (neck+15, 92, 132, 48+hump*.3, 0),
    ]
    body = Part(name)
    loops = []
    for j, (y, w, front, back, shift) in enumerate(rows):
        ring = []
        for i in range(16):
            angle = i*pi/8
            dx, dz = signed_pow(sin(angle), power), signed_pow(cos(angle), power)
            z = (front-back + dz*(front+back))*.5
            drop = 0
            if j == 0:
                drop = (9 if heavy else 27)*sin(5*angle+drift) + (32 if hood else 9)*dz
                if name in ("Lunger", "Ambusher") and i in (2, 9, 14):
                    drop -= 84
            elif j == 2:
                drop = 12*dx
            ring.append((shift+w*dx, y+drop, z))
        loops.append(ring)
    body.rings(loops, color)

    # Conform sewn panels to the same contour as the coat, including its back.
    def panel(paint, start, end, left, right, lift=6):
        strips = []
        for j in range(start, end+1):
            a, b = loops[j][left % 16], loops[j][right % 16]
            strips.append([(p[0] + sin(i*pi/8)*h, p[1], p[2] + cos(i*pi/8)*h)
                           for i,p,h in [(left,a,-2),(right,b,-2),(right,b,lift),(left,a,lift)]])
        body.rings(strips, paint)

    def band(paint, row, thickness):
        y, w, front, back, shift = rows[row]
        body.loft(paint, [(shift,y+dy,(front-back)/2,w+11,(front+back)/2+10)
                          for dy in (-thickness/2,thickness/2)], power, 16)

    def strap(paint, column, start, end, width):
        points = []
        for j in range(start, end+1):
            x, y, z = loops[j][column % 16]
            points.append((x, y, z+(6 if z>0 else -6), width, 6))
        body.sweep(paint, X, points, 6, .46)

    if name == "Walker":
        strap(PINE, 0, 1, 8, 9)
        body.loft(PINE, [(83,10,139,42,17),(84,19,141,49,23),(85,92,141,50,24)], .43, 12)
        body.sweep(SAND, Y, [(36,91,168,9,6),(88,88,171,9,6),(131,82,161,9,6)], 6)
    elif name == "Runner":
        for side in (-1, 1):
            strap(INK, side*2, 1, 7, 20)
            strap(SAND, 8+side, 3, 7, 9)
        body.sweep(IVORY, Y, [(-99,6,121,8,4),(11,56,148,9,5),(92,105,130,8,4)], 6)
    elif heavy:
        # Shaped bib and broad suspenders distinguish the apron from the plated vest.
        armored = name == "Armored"
        for col in (-2,-1,0,1):
            panel(NAVY if armored else STEEL, 2 if armored else 0, 6, col, col+1, 13)
        for side in (-1,1):
            strap(INK, side*2, 2, 7, 28)
            strap(INK, 8+side*2, 1, 7, 26)
            x, y, z = loops[6][side*2]
            body.loft(SILVER, [(x,y-18,z+9,25,15),(x,y+8,z+9,25,15)], .53, 8)
        band(INK, 1, 54)
        if armored:
            for row in (3,4,5):
                y,w,front,_,_ = rows[row]
                body.sweep(STEEL, Y, [(f*w, y, front+25-abs(f)*63, 24, 13)
                                      for f in (-.60,-.33,0,.33,.60)], 6, .38)
            for col in (7,8):
                panel(NAVY, 3, 7, col, col+1, 15)
    elif hood:
        scarf = STEEL if name == "Tracker" else DENIM
        body.loft(scarf, [(0,79,68,105,93),(0,131,52,171,139),
                          (0,188,49,161,138),(0,227,50,125,111)], .94)
        body.loft(color, [(0,100,-59,165,138),(0,189,-48,183,144),
                          (0,265,-45,150,126),(0,331,-29,112,105)], .9)
        for col in (7,8):
            panel(scarf, 0, 7, col, col+1)
        if name == "Tracker":
            for side in (-1,1):
                strap(SILVER, side, 2, 6, 10)
        else:
            band(DENIM, 2, 36)
            strap(DENIM, 0, 0, 6, 14)
    elif name == "Croucher":
        body.loft(PINE, [(0,72,-106,131,120),(0,177,-92,178,162),
                         (0,257,-71,140,135),(0,295,-39,75,94)], .96)
        for side in (-1,1):
            strap(RUST, side, 1, 7, 15)
        band(RUST, 2, 36)
    elif name == "Brawler":
        band(SAND, 1, 65)
        for col in (-1,0,7,8):
            panel(JADE, 4, 7, col, col+1, 8)
        strap(INK, 0, 3, 8, 17)
    elif name == "Charger":
        for side in (-1,1):
            strap(IVORY, side, 1, 8, 26)
            strap(IVORY, 8+side, 1, 8, 26)
        band(SAND, 3, 42)
        band(INK, 1, 30)
    elif name == "Lunger":
        for col in (-2,-1,7):
            panel(INK, 0, 7, col, col+1)
        body.sweep(SAND, Y, [(-132,95,103,18,8),(-58,46,149,18,7),(16,-19,147,18,7),
                             (89,-70,121,18,7),(141,-129,51,17,7)], 6)
    body.finish()


if __name__ == "__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for name, cut in CUTS.items():
        outfit(name, cut)
    export_parts(OUT)
