"""
がらがらどん — キャラクターと背景の モデル生成。

    blender --background --factory-startup --python tools/blender/build_assets.py

Assets/Resources/Models/ に Goat / Troll / Bridge / Terrain の FBX を書き出す。
マテリアルは名前だけを運び、実際の色は Unity 側（ModelPostprocessor）で
Ggd.cs のパレットから割り当てる。色の出どころを一つに保つため。

座標は Unity の流儀（Y-up、+X が前）で書き、U()/US() で Blender の Z-up に移す。
"""

import bpy
import bmesh
import math
import os
import random
from mathutils import Vector, Euler

OUT_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(
    os.path.abspath(__file__)))), "Assets", "Resources", "Models")

# ---------------------------------------------------------------- 座標変換
def U(x, y, z):
    """Unity の いち → Blender の いち。"""
    return (x, -z, y)


def US(x, y, z):
    """Unity の おおきさ → Blender の おおきさ。"""
    return (x, z, y)


def roll(deg):
    """Unity の Z まわり（まえのめり）→ Blender の Y まわり。"""
    return Euler((0.0, math.radians(-deg), 0.0), 'XYZ')


def yaw(deg):
    """Unity の Y まわり → Blender の Z まわり。"""
    return Euler((0.0, 0.0, math.radians(-deg)), 'XYZ')


# ---------------------------------------------------------------- マテリアル
MATERIALS = [
    "M_Fleece", "M_FleeceDim", "M_Hoof", "M_Horn", "M_Eye",
    "M_TrollSkin", "M_TrollSkinDark", "M_Moss", "M_Saucer", "M_Pupil",
    "M_Iron", "M_Nail", "M_Wood", "M_WoodDark", "M_Rock", "M_RockLit",
    "M_Grass", "M_GrassLit", "M_Pier",
]

# Blender の ビューポート用の あたり。ほんばんの 色は Unity で つけなおす。
PREVIEW = {
    "M_Fleece": "e6ddc6", "M_FleeceDim": "bdb49c", "M_Hoof": "2a2118",
    "M_Horn": "cfc3a4", "M_Eye": "15120c", "M_TrollSkin": "47553a",
    "M_TrollSkinDark": "2d3726", "M_Moss": "5f7a43", "M_Saucer": "efe7d2",
    "M_Pupil": "1a1408", "M_Iron": "4a4a52", "M_Nail": "c9bda0",
    "M_Wood": "6b4a2c", "M_WoodDark": "3a2614", "M_Rock": "141a30",
    "M_RockLit": "222a4a", "M_Grass": "3f6b44", "M_GrassLit": "57894f",
    "M_Pier": "1d2440",
}


def srgb_to_linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def ensure_materials():
    for name in MATERIALS:
        if name in bpy.data.materials:
            continue
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        hexv = PREVIEW[name]
        rgb = [srgb_to_linear(int(hexv[i:i + 2], 16) / 255.0) for i in (0, 2, 4)]
        for node in m.node_tree.nodes:
            if node.type == 'BSDF_PRINCIPLED':
                node.inputs["Base Color"].default_value = (rgb[0], rgb[1], rgb[2], 1.0)
                node.inputs["Roughness"].default_value = 0.88
                break


def put_material(ob, name):
    ob.data.materials.clear()
    ob.data.materials.append(bpy.data.materials[name])


# ---------------------------------------------------------------- 基本のかたち
def _finish(ob, name, mat, bevel, segments=2, smooth=False):
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0.0:
        mod = ob.modifiers.new("Bevel", 'BEVEL')
        mod.width = bevel
        mod.segments = segments
        mod.limit_method = 'ANGLE'
        mod.angle_limit = math.radians(40)
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if smooth:
        bpy.ops.object.shade_smooth()
    else:
        bpy.ops.object.shade_flat()
    ob.name = name
    if mat:
        put_material(ob, mat)
    return ob


def box(name, size, loc=(0, 0, 0), rot=None, mat=None, bevel=0.02, segments=2):
    """Unity の おおきさ・いち で ちょくほうたい を おく。"""
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0))
    ob = bpy.context.object
    ob.scale = US(*size)
    _finish(ob, name, mat, bevel, segments)
    ob.location = U(*loc)
    if rot:
        ob.rotation_euler = rot
    return ob


def ball(name, size, loc=(0, 0, 0), mat=None, subdiv=2):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdiv, radius=0.5, location=(0, 0, 0))
    ob = bpy.context.object
    ob.scale = US(*size)
    _finish(ob, name, mat, 0.0, smooth=False)
    ob.location = U(*loc)
    return ob


def cyl(name, radius, height, loc=(0, 0, 0), rot=None, mat=None, verts=10):
    """たての つつ（Unity の Y ほうこう が たかさ）。"""
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=height, location=(0, 0, 0))
    ob = bpy.context.object
    _finish(ob, name, mat, 0.012, 1)
    ob.location = U(*loc)
    if rot:
        ob.rotation_euler = rot
    return ob


def tapered(name, size, top_scale, loc=(0, 0, 0), rot=None, mat=None, bevel=0.02):
    """うえが すぼまった はこ。あし や くび に。"""
    ob = box(name, size, loc, rot, mat, bevel)
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    zs = [v.co.z for v in bm.verts]
    hi = max(zs)
    for v in bm.verts:
        if v.co.z > hi - 1e-4:
            v.co.x *= top_scale
            v.co.y *= top_scale
    bm.to_mesh(me)
    bm.free()
    me.update()
    return ob


def empty(name, loc=(0, 0, 0)):
    bpy.ops.object.empty_add(type='PLAIN_AXES', radius=0.1, location=U(*loc))
    ob = bpy.context.object
    ob.name = name
    return ob


def parent_to(child, parent):
    child.parent = parent
    child.matrix_parent_inverse = parent.matrix_world.inverted()
    return child


def join(objects, name, mat=None):
    """たくさんの こまかい ものを 一まいの メッシュに まとめる。"""
    objects = [o for o in objects if o is not None]
    if not objects:
        return None
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    ob = bpy.context.object
    ob.name = name
    if mat:
        put_material(ob, mat)
    return ob


def roughen(ob, amount, seed):
    """いわ・がけ の ごつごつ。ちょうてんを ずらす。"""
    rs = random.Random(seed)
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    for v in bm.verts:
        v.co.x += (rs.random() - 0.5) * amount
        v.co.y += (rs.random() - 0.5) * amount
        v.co.z += (rs.random() - 0.5) * amount
    bm.to_mesh(me)
    bm.free()
    me.update()
    return ob


def subdivide(ob, cuts):
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.subdivide(number_cuts=cuts)
    bpy.ops.object.mode_set(mode='OBJECT')
    return ob


def horn(name, loc, length=0.62, base_r=0.075, segs=9, curl=80.0, mirror=False, mat="M_Horn"):
    """さきほそりの らせんづの。リングを おしだして つくる。"""
    ring = 7
    verts, faces = [], []
    p = Vector((0.0, 0.0, 0.0))
    direction = Vector((-0.30, 0.0, 0.95)).normalized()   # Blender: -X うしろ / +Z うえ
    for s in range(segs + 1):
        t = s / segs
        r = base_r * (1.0 - t * 0.86)
        side = direction.cross(Vector((0.0, 1.0, 0.0)))
        if side.length < 1e-5:
            side = Vector((1.0, 0.0, 0.0))
        side.normalize()
        up = side.cross(direction).normalized()
        for i in range(ring):
            a = i / ring * math.tau
            verts.append(p + (side * math.cos(a) + up * math.sin(a)) * r)
        if s < segs:
            p = p + direction * (length / segs)
            direction = direction.copy()
            direction.rotate(Euler((0.0, math.radians(curl / segs), 0.0), 'XYZ'))
    for s in range(segs):
        for i in range(ring):
            a = s * ring + i
            b = s * ring + (i + 1) % ring
            faces.append((a, b, b + ring, a + ring))
    faces.append(tuple(range(segs * ring, segs * ring + ring)))

    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    me.update()
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.ops.object.shade_flat()
    put_material(ob, mat)
    ob.location = U(*loc)
    if mirror:
        ob.scale = (1.0, -1.0, 1.0)
    return ob


def peak(name, loc, radius, height, sides=7, jitter=0.45, seed=0, mat="M_Rock"):
    """とおくの やま。そこの わ から いただき へ はりつめる。"""
    rs = random.Random(seed)
    verts = []
    for i in range(sides):
        a = i / sides * math.tau
        r = radius * (1.0 - jitter * 0.5 + rs.random() * jitter)
        verts.append((math.cos(a) * r, math.sin(a) * r, 0.0))
    apex = ((rs.random() - 0.5) * radius * 0.3, (rs.random() - 0.5) * radius * 0.3, height)
    verts.append(apex)
    faces = [(i, (i + 1) % sides, sides) for i in range(sides)]
    faces.append(tuple(range(sides)))

    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.ops.object.shade_flat()
    put_material(ob, mat)
    ob.location = U(*loc)
    return ob


# ---------------------------------------------------------------- 書き出し
def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ensure_materials()


def export(name):
    os.makedirs(OUT_DIR, exist_ok=True)
    path = os.path.join(OUT_DIR, name + ".fbx")
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=False,
        apply_unit_scale=True,
        global_scale=1.0,
        apply_scale_options='FBX_SCALE_NONE',
        object_types={'MESH', 'EMPTY'},
        use_mesh_modifiers=True,
        mesh_smooth_type='FACE',
        add_leaf_bones=False,
        bake_anim=False,
        axis_forward='-Z',
        axis_up='Y',
    )
    print("EXPORTED:", path)


# ================================================================ やぎ
def build_goat():
    reset_scene()
    root = empty("Goat", (0, 0, 0))

    # ---- どうたい ----
    body = empty("Body", (0, 0.96, 0))
    parent_to(body, root)

    torso = box("Torso", (1.02, 0.60, 0.56), (0, 0.96, 0), None, "M_Fleece", bevel=0.09, segments=3)
    parent_to(torso, body)
    rump = box("Rump", (0.42, 0.58, 0.54), (-0.42, 1.00, 0), None, "M_Fleece", bevel=0.10, segments=3)
    parent_to(rump, body)

    # せなかの ふさ。シルエットに ざらつきを だす。
    tufts = []
    for i, (tx, tz) in enumerate([(-0.24, 0.16), (0.02, -0.14), (0.26, 0.1), (-0.06, 0.2)]):
        tufts.append(box("T%d" % i, (0.2, 0.12, 0.18), (tx, 1.28, tz), roll(8), "M_Fleece", bevel=0.04))
    fleece = join(tufts, "Fleece", "M_Fleece")
    parent_to(fleece, body)

    tail = tapered("Tail", (0.18, 0.26, 0.14), 0.4, (-0.70, 1.16, 0), roll(-32), "M_FleeceDim", bevel=0.03)
    parent_to(tail, body)

    neck = tapered("Neck", (0.30, 0.46, 0.34), 0.78, (0.46, 1.14, 0), roll(20), "M_Fleece", bevel=0.05)
    parent_to(neck, body)

    # ---- あたま ----
    head = empty("Head", (0.66, 1.40, 0))
    parent_to(head, body)

    skull = box("Skull", (0.40, 0.34, 0.36), (0.66, 1.40, 0), None, "M_Fleece", bevel=0.07, segments=3)
    parent_to(skull, head)
    muzzle = tapered("Muzzle", (0.26, 0.22, 0.26), 0.82, (0.90, 1.32, 0), None, "M_FleeceDim", bevel=0.05)
    parent_to(muzzle, head)
    beard = tapered("Beard", (0.10, 0.26, 0.12), 0.3, (0.78, 1.12, 0), None, "M_FleeceDim", bevel=0.02)
    parent_to(beard, head)

    ears = []
    for s in (1, -1):
        ears.append(box("Ear%d" % s, (0.10, 0.09, 0.22), (0.58, 1.46, s * 0.25), roll(-24), "M_FleeceDim", bevel=0.03))
    parent_to(join(ears, "Ears", "M_FleeceDim"), head)

    eyes = []
    for s in (1, -1):
        eyes.append(ball("Eye%d" % s, (0.11, 0.13, 0.09), (0.80, 1.46, s * 0.16), "M_Eye", subdiv=1))
    parent_to(join(eyes, "Eyes", "M_Eye"), head)

    parent_to(horn("HornL", (0.68, 1.58, 0.13)), head)
    parent_to(horn("HornR", (0.68, 1.58, -0.13), mirror=True), head)

    # ---- あし ----
    for i, (lx, lz) in enumerate([(0.30, 0.20), (0.30, -0.20), (-0.30, 0.20), (-0.30, -0.20)]):
        hip = empty("Hip%d" % i, (lx, 0.66, lz))
        parent_to(hip, root)
        leg = tapered("Leg%d" % i, (0.15, 0.64, 0.15), 1.35, (lx, 0.34, lz), None, "M_FleeceDim", bevel=0.035)
        parent_to(leg, hip)
        hoof = box("Hoof%d" % i, (0.17, 0.11, 0.18), (lx, 0.055, lz), None, "M_Hoof", bevel=0.025)
        parent_to(hoof, hip)

    export("Goat")


# ================================================================ トロル
def build_troll():
    reset_scene()
    root = empty("Troll", (0, 0, 0))

    # ---- あし ----
    for i, s in enumerate((1, -1)):
        hip = empty("Hip%d" % i, (-0.05, 1.00, s * 0.42))
        parent_to(hip, root)
        thigh = tapered("Thigh%d" % i, (0.50, 1.02, 0.52), 1.25, (-0.05, 0.50, s * 0.42),
                        None, "M_TrollSkinDark", bevel=0.07, )
        parent_to(thigh, hip)
        foot = box("Foot%d" % i, (0.78, 0.26, 0.54), (0.16, 0.13, s * 0.42), None, "M_TrollSkinDark", bevel=0.06)
        parent_to(foot, hip)
        toes = []
        for t in range(3):
            toes.append(box("Toe%d" % t, (0.16, 0.12, 0.12), (0.52, 0.09, s * 0.42 - 0.16 + t * 0.16),
                            None, "M_Nail", bevel=0.02))
        parent_to(join(toes, "Toes%d" % i, "M_Nail"), hip)

    # ---- どうたい（はしの したで うずくまっていた まるみ）----
    body = empty("Body", (0, 1.72, 0))
    parent_to(body, root)

    belly = ball("Belly", (1.52, 1.44, 1.32), (0.06, 1.62, 0), "M_TrollSkin", subdiv=2)
    parent_to(belly, body)
    shoulders = box("Shoulders", (0.92, 0.52, 1.36), (-0.08, 2.20, 0), roll(-8), "M_TrollSkinDark",
                    bevel=0.12, segments=3)
    parent_to(shoulders, body)

    moss = []
    for i, (mx, my, mz) in enumerate([(-0.30, 2.36, 0.50), (-0.42, 2.22, -0.42), (0.1, 2.4, -0.1)]):
        moss.append(box("Moss%d" % i, (0.46, 0.09, 0.32), (mx, my, mz), yaw(i * 34), "M_Moss", bevel=0.02))
    parent_to(join(moss, "Moss", "M_Moss"), body)

    # ---- ながい うで ----
    for i, s in enumerate((1, -1)):
        sh = empty("Shoulder%d" % i, (-0.02, 2.12, s * 0.74))
        parent_to(sh, body)
        upper = tapered("Upper%d" % i, (0.38, 1.08, 0.40), 0.8, (0.04, 1.60, s * 0.74),
                        roll(10), "M_TrollSkin", bevel=0.07)
        parent_to(upper, sh)
        fore = tapered("Fore%d" % i, (0.34, 0.90, 0.36), 0.85, (0.22, 0.74, s * 0.74),
                       None, "M_TrollSkinDark", bevel=0.06)
        parent_to(fore, sh)
        fist = ball("Fist%d" % i, (0.48, 0.44, 0.46), (0.28, 0.28, s * 0.74), "M_TrollSkinDark", subdiv=1)
        parent_to(fist, sh)
        nails = []
        for n in range(3):
            nails.append(box("Nail%d" % n, (0.18, 0.08, 0.09), (0.52, 0.22, s * 0.74 - 0.16 + n * 0.16),
                             None, "M_Nail", bevel=0.015))
        parent_to(join(nails, "Nails%d" % i, "M_Nail"), sh)

    # ---- あたま ----
    # 「目玉は おさらの よう、はなは ひかきぼうの よう」——原典の 描写を そのまま かたちに。
    head = empty("Head", (0.12, 2.80, 0))
    parent_to(head, body)

    skull = ball("Skull", (1.26, 1.14, 1.22), (0.12, 2.80, 0), "M_TrollSkin", subdiv=2)
    parent_to(skull, head)
    brow = box("Brow", (0.52, 0.22, 1.18), (0.50, 3.10, 0), roll(12), "M_TrollSkinDark", bevel=0.06)
    parent_to(brow, head)

    saucers = []
    for s in (1, -1):
        saucers.append(ball("Saucer%d" % s, (0.20, 0.54, 0.54), (0.52, 2.88, s * 0.33), "M_Saucer", subdiv=2))
    parent_to(join(saucers, "Saucers", "M_Saucer"), head)
    pupils = []
    for s in (1, -1):
        pupils.append(ball("Pupil%d" % s, (0.12, 0.26, 0.26), (0.60, 2.88, s * 0.33), "M_Pupil", subdiv=1))
    parent_to(join(pupils, "Pupils", "M_Pupil"), head)

    poker = cyl("Poker", 0.11, 0.52, (0.90, 2.70, 0), Euler((0, 0, math.radians(90)), 'XYZ'),
                "M_TrollSkinDark", verts=8)
    parent_to(poker, head)

    mouth = box("Mouth", (0.26, 0.18, 0.68), (0.60, 2.40, 0), None, "M_Pupil", bevel=0.02)
    parent_to(mouth, head)
    teeth = []
    for i in range(4):
        teeth.append(box("Tooth%d" % i, (0.11, 0.17, 0.09), (0.66, 2.47, -0.24 + i * 0.16),
                         None, "M_Nail", bevel=0.015))
    parent_to(join(teeth, "Teeth", "M_Nail"), head)

    ears = []
    for s in (1, -1):
        ears.append(box("Ear%d" % s, (0.15, 0.44, 0.27), (-0.10, 2.92, s * 0.66), roll(-18),
                        "M_TrollSkinDark", bevel=0.04))
    parent_to(join(ears, "Ears", "M_TrollSkinDark"), head)

    # ---- こんぼう ----
    club = empty("Club", (0.40, 0.62, 0.95))
    parent_to(club, root)
    shaft = cyl("Shaft", 0.13, 1.5, (0.40, 0.90, 0.95), roll(24), "M_WoodDark", verts=8)
    parent_to(shaft, club)
    knot = ball("Knot", (0.46, 0.44, 0.46), (0.70, 1.60, 0.95), "M_WoodDark", subdiv=1)
    parent_to(knot, club)
    spikes = []
    for i in range(4):
        a = i * math.pi / 2
        spikes.append(box("Spike%d" % i, (0.13, 0.13, 0.13),
                          (0.70 + math.cos(a) * 0.2, 1.60 + math.sin(a) * 0.2, 0.95),
                          yaw(i * 45), "M_Iron", bevel=0.02))
    parent_to(join(spikes, "Spikes", "M_Iron"), club)

    export("Troll")


# ================================================================ はし
BRIDGE_HALF = 6.5
BRIDGE_HALF_Z = 1.35
PLANKS = 34


def build_bridge():
    reset_scene()
    root = empty("Bridge", (0, 0, 0))
    rs = random.Random(4)

    span = BRIDGE_HALF * 2.0
    step = span / PLANKS
    for i in range(PLANKS):
        x = -BRIDGE_HALF + step * (i + 0.5)
        # いたごとに ほんの すこし ずれ・そり を いれる。きちんと ならびすぎない ように。
        p = box("Plank%02d" % i,
                (step * 0.86, 0.18, BRIDGE_HALF_Z * 2.0 - rs.random() * 0.08),
                (x, -0.09 + (rs.random() - 0.5) * 0.02, (rs.random() - 0.5) * 0.04),
                roll((rs.random() - 0.5) * 3.0),
                "M_Wood" if i % 2 == 0 else "M_WoodDark",
                bevel=0.018)
        parent_to(p, root)

    frame = []
    for s in (1, -1):
        frame.append(box("Beam%d" % s, (span + 0.6, 0.24, 0.30),
                         (0, -0.26, s * (BRIDGE_HALF_Z - 0.18)), None, "M_WoodDark", bevel=0.03))

    # てすりは むこうがわ（+Z）だけ。てまえに たてると、カメラと やぎの あいだを
    # よこぎって しまう。かた がわ だけの はし は、じおらま の ように よく 見える。
    frame.append(box("Rail", (span + 0.4, 0.13, 0.13),
                     (0, 1.02, BRIDGE_HALF_Z), None, "M_Wood", bevel=0.03))
    for i in range(7):
        x = -BRIDGE_HALF + span * (i / 6.0)
        frame.append(box("Post%d" % i, (0.15, 1.16, 0.15),
                         (x, 0.50, BRIDGE_HALF_Z), roll((rs.random() - 0.5) * 5.0),
                         "M_Wood", bevel=0.02))
    parent_to(join(frame, "Frame", "M_Wood"), root)

    piers = []
    for s in (1, -1):
        pr = box("Pier%d" % s, (1.7, 2.7, BRIDGE_HALF_Z * 2.6),
                 (s * (BRIDGE_HALF + 0.35), -1.4, 0), None, "M_Pier", bevel=0.06)
        subdivide(pr, 2)
        roughen(pr, 0.1, 20 + s)
        piers.append(pr)
    parent_to(join(piers, "Piers", "M_Pier"), root)

    export("Bridge")


# ================================================================ たにと おか
def build_terrain():
    reset_scene()
    root = empty("Terrain", (0, 0, 0))
    edge = BRIDGE_HALF + 0.6

    # ---- りょうぎしの いわば ----
    cliffs = []
    for side in (-1, 1):
        cx = side * (edge + 13.0)
        c = box("Cliff%d" % side, (26.0, 22.0, 46.0), (cx, -11.0, 0), None, "M_Rock", bevel=0.0)
        subdivide(c, 4)
        roughen(c, 0.9, 100 + side)
        cliffs.append(c)
        for i, (ly, lz, lw) in enumerate([(-3.2, 0.0, 34.0), (-6.6, 4.0, 20.0), (-9.4, -6.0, 16.0)]):
            l = box("Ledge%d_%d" % (side, i), (2.4 + i * 0.6, 1.1, lw),
                    (side * (edge + 0.9 + i * 1.4), ly, lz), None, "M_RockLit", bevel=0.06)
            subdivide(l, 2)
            roughen(l, 0.16, 200 + side * 10 + i)
            cliffs.append(l)
    parent_to(join(cliffs, "Cliffs", "M_Rock"), root)

    # ---- じめんの くさ ----
    turf = []
    for side in (-1, 1):
        cx = side * (edge + 13.0)
        turf.append(box("Turf%d" % side, (26.0, 0.32, 46.0), (cx, -0.14, 0), None, "M_Grass", bevel=0.04))
    parent_to(join(turf, "Turf", "M_Grass"), root)

    # ---- いわ ----
    rocks = []
    for side in (-1, 1):
        rs = random.Random(31 * side + 5)
        for i in range(11):
            x = side * (edge + 1.2 + rs.random() * 12.0)
            z = rs.random() * 22.0 - 11.0
            s = 0.35 + rs.random() * 1.0
            r = ball("Rock%d_%d" % (side, i), (s * 1.3, s * 0.8, s * 1.2), (x, s * 0.26, z),
                     "M_RockLit", subdiv=1)
            roughen(r, s * 0.24, 300 + side * 20 + i)
            rocks.append(r)
    # たにそこの いわ
    rs = random.Random(91)
    for i in range(12):
        s = 0.6 + rs.random() * 1.8
        r = ball("GorgeRock%d" % i, (s * 1.2, s * 0.8, s), (rs.random() * 11.0 - 5.5, -15.6, rs.random() * 44.0 - 12.0),
                 "M_Rock", subdiv=1)
        roughen(r, s * 0.3, 400 + i)
        rocks.append(r)
    parent_to(join(rocks, "Rocks", "M_RockLit"), root)

    # ---- むこうぎしの おか ----
    # きしの わく（x は edge+26 まで、z は ±23）から はみださない ように おさえる。
    # はみだすと、がけの よこっぱらに みどりの いたが つきぬけて 見える。
    hills = []
    for i, (hx, hz, hw, hh) in enumerate([(17.0, 5.0, 13.0, 2.2),
                                          (24.0, -3.0, 16.0, 3.4),
                                          (30.0, 6.0, 18.0, 4.6)]):
        b = ball("Hill%d" % i, (hw, hh * 2.0, hw), (hx, -hh * 0.62, hz), "M_Grass", subdiv=2)
        roughen(b, 0.4, 500 + i)
        hills.append(b)
    parent_to(join(hills, "Hills", "M_Grass"), root)

    # ---- あまい くさの ふさ ----
    rs = random.Random(5)
    tufts = []
    for i in range(44):
        x = BRIDGE_HALF + 1.5 + rs.random() * 18.0
        z = rs.random() * 26.0 - 10.0
        h = 0.22 + rs.random() * 0.3
        tufts.append(box("Tuft%d" % i, (0.13, h, 0.13), (x, h * 0.5, z),
                         yaw(rs.random() * 180.0), "M_GrassLit", bevel=0.0))
    parent_to(join(tufts, "Tufts", "M_GrassLit"), root)

    # ---- とおくの やまなみ（三そう）----
    peaks = []
    layers = [(62.0, 26.0, 26.0, 5, 3), (96.0, 34.0, 34.0, 4, 17), (132.0, 44.0, 42.0, 3, 29)]
    for zpos, hh, rr, n, seed in layers:
        rs = random.Random(seed)
        for i in range(n):
            x = -rr * (n - 1) * 0.6 + i * rr * 1.2 + (rs.random() * 10.0 - 5.0)
            h = hh * (0.7 + rs.random() * 0.6)
            peaks.append(peak("Peak%d_%d" % (int(zpos), i), (x, -2.0, zpos), rr * 0.55, h,
                              sides=7, jitter=0.45, seed=seed * 7 + i))
    parent_to(join(peaks, "Mountains", "M_Rock"), root)

    export("Terrain")


# ================================================================
if __name__ == "__main__":
    build_goat()
    build_troll()
    build_bridge()
    build_terrain()
    print("ALL ASSETS BUILT ->", OUT_DIR)
