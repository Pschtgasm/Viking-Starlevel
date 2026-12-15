"""Baut die leere Champion-Plakette fuer den Mod (Models/Trophies/) aus einem alten Tripo-Modell in Trophaeen/Alt_Modelle/:
der Kopf in der Mitte wird herausgeschnitten, das Loch mit einer flachen Holzscheibe gefuellt.
Im Spiel sitzt davor der echte Vanilla-Trophaeenkopf (src/TrophyItems.cs).

Ausgabe (Unity-Koordinaten: Y oben, Vorderseite +Z, Rueckseite bei z=0, Hoehe 1):
  Plaque.bin, Plaque_c.jpg, Plaque_n.jpg      Rand, Krone, Rune (Tripo-Textur)
  PlaqueFill.bin, PlaqueFill_c.jpg            Holzscheibe in der Mitte
.bin: int Vertexzahl, int Indexzahl, dann je Vertex float3 Position, float3 Normale, float2 UV, dann int Indizes.

Aufruf: blender -b --factory-startup -P tools/make_plaque.py -- [Quellmodell, Standard Gjall]"""
import bpy, bmesh, os, struct, math, sys, random
from mathutils import Matrix

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
SRC = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv and len(sys.argv) > sys.argv.index('--') + 1 else 'Gjall'
OUT = os.path.join(ROOT, 'Models', 'Trophies')
os.makedirs(OUT, exist_ok=True)
CUT = 0.84      # Radius (Anteil am Plakettenradius), innerhalb dessen der Kopf entfernt wird
FILL = 0.87     # Radius der Holzscheibe

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ROOT, 'Trophaeen', 'Alt_Modelle', SRC + '.glb'))
obj = [o for o in bpy.context.scene.objects if o.type == 'MESH'][0]
me = obj.data
me.transform(obj.matrix_world)
me.transform(Matrix.Rotation(math.radians(90), 4, 'Z'))   # Vorderseite +X -> +Y (Blender: y = Tiefe, z = oben)
xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
me.transform(Matrix.Scale(1.0 / (max(zs) - min(zs)), 4) @ Matrix.Translation((-(max(xs) + min(xs)) / 2, -min(ys), -min(zs))))

R = max(v.co.x for v in me.vertices)
CZ = R                                                    # Unterkante der Scheibe bei z=0
def radial(co): return math.hypot(co.x, co.z - CZ) / R

# Tiefe der Holzflaeche: nach vorn zeigende Punkte im Ring 0.6-0.85 R, unteres Viertel der Tiefen
face = sorted(v.co.y for v in me.vertices if v.normal.y > 0.6 and 0.6 < radial(v.co) < 0.85)
DEPTH = face[len(face) // 4]
print('Radius %.3f, Holzflaeche bei %.3f' % (R, DEPTH))

bm = bmesh.new(); bm.from_mesh(me)
def is_rune(c): return abs(c.x) < 0.17 * R and c.z < CZ - 0.6 * R   # violette Rune unten behalten
kill = [f for f in bm.faces if (radial(f.calc_center_median()) < 0.72 or radial(f.calc_center_median()) < CUT and f.calc_center_median().y > DEPTH + 0.006)
        and not is_rune(f.calc_center_median())]
bmesh.ops.delete(bm, geom=kill, context='FACES')
# lose Reste (kleine Inseln) entfernen
bm.faces.ensure_lookup_table()
seen = set(); islands = []
for f in bm.faces:
    if f in seen: continue
    stack = [f]; isl = []; seen.add(f)
    while stack:
        g = stack.pop(); isl.append(g)
        for e in g.edges:
            for h in e.link_faces:
                if h not in seen: seen.add(h); stack.append(h)
    islands.append(isl)
islands.sort(key=len, reverse=True)
small = [f for isl in islands[1:] if len(isl) < 0.05 * len(islands[0]) and radial(isl[0].calc_center_median()) < CUT
         and not is_rune(isl[0].calc_center_median()) for f in isl]
bmesh.ops.delete(bm, geom=small, context='FACES')
bmesh.ops.triangulate(bm, faces=bm.faces)
bm.to_mesh(me); bm.free()
print('entfernt: %d Kopf-Flaechen, %d Splitter' % (len(kill), len(small)))


def write_bin(path, tris):
    """tris: Liste von Dreiecken aus je 3 (pos, normal, uv) in Blender-Koordinaten."""
    verts = {}; vdata = []; idx = []
    for tri in tris:
        face_i = []
        for co, n, u in tri:
            key = (round(co[0], 5), round(co[2], 5), round(co[1], 5), round(n[0], 3), round(n[2], 3), round(n[1], 3), round(u[0], 5), round(u[1], 5))
            if key not in verts: verts[key] = len(vdata); vdata.append(key)
            face_i.append(verts[key])
        idx += [face_i[0], face_i[2], face_i[1]]   # Blender (x,y,z) -> Unity (x,z,y): Spiegelung, Dreiecke umdrehen
    with open(path, 'wb') as f:
        f.write(struct.pack('<ii', len(vdata), len(idx)))
        for k in vdata: f.write(struct.pack('<8f', *k))
        f.write(struct.pack('<%di' % len(idx), *idx))
    return len(vdata), len(idx) // 3


me.calc_loop_triangles()
uv = me.uv_layers.active.data
tris = []
for t in me.loop_triangles:
    tris.append([(me.vertices[me.loops[li].vertex_index].co, me.corner_normals[li].vector, uv[li].uv) for li in t.loops])
print('Plaque', *write_bin(os.path.join(OUT, 'Plaque.bin'), tris))

mat = obj.active_material
def tex(socket_name):
    stack = [mat.node_tree.nodes['Principled BSDF'].inputs[socket_name]]
    while stack:
        s = stack.pop()
        for link in s.links:
            if link.from_node.type == 'TEX_IMAGE': return link.from_node.image
            stack += list(link.from_node.inputs)
    return None
color = tex('Base Color')
# Holzfarbe der Scheibe: Mittel der Texel unter den Holzflaechen-Punkten (vor dem Verkleinern messen)
W, H = color.size; px = color.pixels[:]
samples = []
for t in me.loop_triangles:
    for li in t.loops:
        co = me.vertices[me.loops[li].vertex_index].co
        if 0.6 < radial(co) < 0.85 and abs(co.y - DEPTH) < 0.01:
            u, v = uv[li].uv; i = (int(v * (H - 1)) * W + int(u * (W - 1))) * 4
            samples.append(px[i:i + 3])
samples.sort(key=sum)
mid = samples[len(samples) // 4: 3 * len(samples) // 4] or samples
wood = [sum(s[c] for s in mid) / len(mid) for c in range(3)]
print('Holzfarbe', [round(c, 3) for c in wood], 'aus', len(samples), 'Proben')
# neutral und heller, damit die Biomfarbe im Spiel (Material-Farbe) gut sichtbar wird
lum = 0.3 * wood[0] + 0.59 * wood[1] + 0.11 * wood[2]
wood = [0.55 * (0.8 * lum + 0.2 * c) / max(lum, 0.01) for c in wood]

for img, suffix in ((color, '_c'), (tex('Normal'), '_n')):
    if img is None: continue
    img.scale(1024, 1024)
    img.filepath_raw = os.path.join(OUT, 'Plaque' + suffix + '.jpg'); img.file_format = 'JPEG'
    img.save()

# ---- Holzscheibe -------------------------------------------------------------------------------
SEG = 72; rf = FILL * R; d = DEPTH - 0.004
ftris = []
for i in range(SEG):
    a0 = 2 * math.pi * i / SEG; a1 = 2 * math.pi * (i + 1) / SEG
    p = [(0.0, d, CZ), (math.cos(a1) * rf, d, CZ + math.sin(a1) * rf), (math.cos(a0) * rf, d, CZ + math.sin(a0) * rf)]
    ftris.append([(q, (0, 1, 0), (0.5 + q[0] / (2 * rf), 0.5 + (q[2] - CZ) / (2 * rf))) for q in p])
print('PlaqueFill', *write_bin(os.path.join(OUT, 'PlaqueFill.bin'), ftris))

# Textur: Holzfarbe mit Maserung, zwei eingeschnitzte Ringe, zum Rand hin dunkler
N = 512; random.seed(7)
img = bpy.data.images.new('fill', N, N)
grain = [random.uniform(-1, 1) for _ in range(N)]
for k in range(3):   # Maserung glaetten
    grain = [(grain[i - 1] + grain[i] + grain[(i + 1) % N]) / 3 for i in range(N)]
pix = [0.0] * (N * N * 4)
for y in range(N):
    for x in range(N):
        dx = (x + 0.5) / N * 2 - 1; dy = (y + 0.5) / N * 2 - 1; rr = math.hypot(dx, dy)
        f = 1.0 + 0.22 * grain[(x + int(6 * math.sin(y * 0.03))) % N] + random.uniform(-0.04, 0.04)
        for ring in (0.93, 0.62):
            f *= 1 - 0.45 * max(0.0, 1 - abs(rr - ring) / 0.018)
        f *= 1 - 0.25 * max(0.0, rr - 0.7) / 0.3
        i = (y * N + x) * 4
        pix[i:i + 4] = [min(1, wood[0] * f), min(1, wood[1] * f), min(1, wood[2] * f), 1]
img.pixels = pix
img.filepath_raw = os.path.join(OUT, 'PlaqueFill_c.jpg'); img.file_format = 'JPEG'
img.save()

print('Scheibenmitte y=%.3f, Holzflaeche z=%.3f' % (CZ, DEPTH))
