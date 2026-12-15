"""Wandelt die Tripo-GLBs aus Trophaeen/Modelle/ (Dateiname = Prefab, z. B. Troll.glb) in das Mod-Format (Models/Trophies/):
<Name>.bin  : int Vertexzahl, int Indexzahl, dann float3 Position, float3 Normale, float2 UV je Vertex, int Indizes
              (Unity-Koordinaten: Y oben, Vorderseite zeigt nach +Z, Rueckseite der Plakette bei z=0, Hoehe 1)
<Name>_c.jpg: Farbtextur 1024, <Name>_n.jpg: Normal-Map 1024
Aufruf: blender -b --factory-startup -P tools/convert_trophies.py"""
import bpy, bmesh, os, struct, math
from mathutils import Matrix
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
SRC = os.path.join(ROOT, 'Trophaeen', 'Modelle'); OUT = os.path.join(ROOT, 'Models', 'Trophies')
os.makedirs(OUT, exist_ok=True)
for fn in sorted(os.listdir(SRC)):
    if not fn.lower().endswith('.glb'): continue
    name = fn[:-4]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(SRC, fn))
    obj = [o for o in bpy.context.scene.objects if o.type == 'MESH'][0]
    me = obj.data
    me.transform(obj.matrix_world)
    me.transform(Matrix.Rotation(math.radians(90), 4, 'Z'))   # Vorderseite +X -> +Y
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    h = max(zs) - min(zs)
    me.transform(Matrix.Scale(1.0 / h, 4) @ Matrix.Translation((-(max(xs) + min(xs)) / 2, -min(ys), -min(zs))))
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    me.calc_loop_triangles()
    uv = me.uv_layers.active.data
    verts = {}; vdata = []; idx = []
    for tri in me.loop_triangles:
        face = []
        for li in tri.loops:
            l = me.loops[li]; co = me.vertices[l.vertex_index].co
            n = me.corner_normals[li].vector
            u = uv[li].uv
            # Blender (x,y,z) -> Unity (x,z,y): Spiegelung, darum Dreiecke umdrehen
            key = (round(co.x, 5), round(co.z, 5), round(co.y, 5), round(n.x, 3), round(n.z, 3), round(n.y, 3), round(u.x, 5), round(u.y, 5))
            if key not in verts:
                verts[key] = len(vdata); vdata.append(key)
            face.append(verts[key])
        idx += [face[0], face[2], face[1]]
    with open(os.path.join(OUT, name + '.bin'), 'wb') as f:
        f.write(struct.pack('<ii', len(vdata), len(idx)))
        for k in vdata: f.write(struct.pack('<8f', *k))
        f.write(struct.pack('<%di' % len(idx), *idx))
    mat = obj.active_material
    def tex(socket_name):
        stack = [mat.node_tree.nodes['Principled BSDF'].inputs[socket_name]]
        while stack:
            s = stack.pop()
            for link in s.links:
                if link.from_node.type == 'TEX_IMAGE': return link.from_node.image
                stack += list(link.from_node.inputs)
        return None
    for sock, suffix in (('Base Color', '_c'), ('Normal', '_n')):
        img = tex(sock)
        if img is None: print('keine Textur', name, sock); continue
        img.scale(1024, 1024)
        img.filepath_raw = os.path.join(OUT, name + suffix + '.jpg'); img.file_format = 'JPEG'
        img.save()  # Rohdaten ohne Farbumrechnung
    print('OK', name, len(vdata), 'Vertices', len(idx) // 3, 'Dreiecke')
