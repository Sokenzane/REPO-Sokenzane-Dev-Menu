"""Sokenzane mod icons, 3D "showcase" style (option C).

Every icon: the mod's object on the same worn steel plinth with a hazard-tape rim
in the mod's accent, in a dark room, one warm flashlight key from the top-left and
an accent rim light from behind. Same camera for all. The (S) stamp is added after.
Run: python icons... -> /tmp/bpyenv/bin/python render3d.py <outdir> [mod ...]
"""
import sys, os, math
import bpy, bmesh
from mathutils import Vector, Matrix

OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else sys.argv[1]
ONLY = sys.argv[sys.argv.index("--") + 2:] if "--" in sys.argv else sys.argv[2:]
RES = 512
SAMPLES = int(os.environ.get("SAMPLES", 96))

ACC = {
    "TaxmanContracts": (0.95, 0.62, 0.10),
    "CursedValuables": (0.48, 0.20, 1.00),
    "BlackMarket":     (0.95, 0.12, 0.08),
    "DevHub":          (0.08, 0.70, 0.85),
}
TOP = 0.35  # plinth top


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.device = "CPU"
    s.cycles.samples = SAMPLES
    s.cycles.use_denoising = True
    s.render.resolution_x = s.render.resolution_y = RES
    s.render.film_transparent = False
    s.view_settings.view_transform = "AgX"
    s.view_settings.look = "AgX - Medium High Contrast"
    return s


def mat(name, color, rough=0.5, metal=0.0, emit=None, estr=0.0, trans=0.0, ior=1.45, alpha=1.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (*color, 1)
    p.inputs["Roughness"].default_value = rough
    p.inputs["Metallic"].default_value = metal
    p.inputs["Transmission Weight"].default_value = trans
    p.inputs["IOR"].default_value = ior
    if emit:
        p.inputs["Emission Color"].default_value = (*emit, 1)
        p.inputs["Emission Strength"].default_value = estr
    return m


def link(obj, m):
    obj.data.materials.clear()
    obj.data.materials.append(m)
    return obj


def bevel(obj, w=0.02, seg=3, angle=True):
    md = obj.modifiers.new("bev", "BEVEL")
    md.width = w
    md.segments = seg
    if angle:
        md.limit_method = "ANGLE"
    return obj


def smooth(obj):
    for p in obj.data.polygons:
        p.use_smooth = True
    return obj


def cyl(r, h, loc, verts=64, name="cyl"):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=h, location=loc, vertices=verts)
    o = bpy.context.object
    o.name = name
    return o


def look_at(obj, target):
    d = Vector(target) - obj.location
    obj.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()


def hazard_mat(acc):
    m = bpy.data.materials.new("hazard")
    m.use_nodes = True
    nt = m.node_tree
    p = nt.nodes["Principled BSDF"]
    p.inputs["Roughness"].default_value = 0.55
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    add = nt.nodes.new("ShaderNodeMath"); add.operation = "ADD"
    mul = nt.nodes.new("ShaderNodeMath"); mul.operation = "MULTIPLY"; mul.inputs[1].default_value = 7.0
    fr = nt.nodes.new("ShaderNodeMath"); fr.operation = "FRACT"
    gt = nt.nodes.new("ShaderNodeMath"); gt.operation = "GREATER_THAN"; gt.inputs[1].default_value = 0.5
    mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"
    mix.inputs[6].default_value = (0.012, 0.010, 0.012, 1)
    mix.inputs[7].default_value = (*acc, 1)
    L = nt.links
    L.new(tc.outputs["Object"], sep.inputs[0])
    L.new(sep.outputs[0], add.inputs[0]); L.new(sep.outputs[2], add.inputs[1])
    L.new(add.outputs[0], mul.inputs[0]); L.new(mul.outputs[0], fr.inputs[0])
    L.new(fr.outputs[0], gt.inputs[0]); L.new(gt.outputs[0], mix.inputs[0])
    L.new(mix.outputs[2], p.inputs["Base Color"])
    return m


def stage(acc):
    s = bpy.context.scene
    w = bpy.data.worlds.new("w"); s.world = w
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (acc[0] * .012, acc[1] * .012, acc[2] * .012, 1)
    # floor
    bpy.ops.mesh.primitive_plane_add(size=30, location=(0, 0, 0))
    link(bpy.context.object, mat("floor", (0.035, 0.032, 0.03), rough=0.8))
    # backdrop catches the rim light
    bpy.ops.mesh.primitive_plane_add(size=30, location=(0, 6, 0), rotation=(math.radians(90), 0, 0))
    link(bpy.context.object, mat("wall", (0.03, 0.028, 0.03), rough=0.9))
    # plinth
    p = cyl(1.0, TOP - 0.06, (0, 0, (TOP - 0.06) / 2), name="plinth")
    link(bevel(p, 0.02), mat("steel", (0.09, 0.09, 0.095), rough=0.42, metal=0.85))
    band = cyl(1.015, 0.10, (0, 0, TOP - 0.11), name="band")
    link(bevel(band, 0.01), hazard_mat(acc))
    top = cyl(0.97, 0.06, (0, 0, TOP - 0.03), name="top")
    link(bevel(top, 0.02), mat("toppl", (0.06, 0.06, 0.065), rough=0.6, metal=0.6))
    # lights
    bpy.ops.object.light_add(type="SPOT", location=(-2.2, -3.0, 4.6))
    k = bpy.context.object; k.data.energy = 1000; k.data.color = (1.0, 0.86, 0.68)
    k.data.spot_size = math.radians(38); k.data.spot_blend = 0.6; k.data.shadow_soft_size = 0.25
    look_at(k, (0, 0, 0.9))
    bpy.ops.object.light_add(type="AREA", location=(0.6, 2.6, 2.6))
    r = bpy.context.object; r.data.energy = 650; r.data.color = acc; r.data.size = 1.6
    look_at(r, (0, 0, 1.0))
    bpy.ops.object.light_add(type="AREA", location=(1.5, -4, 1.4))
    f = bpy.context.object; f.data.energy = 60; f.data.color = (0.7, 0.75, 1.0); f.data.size = 3
    look_at(f, (0, 0, 0.9))
    bpy.ops.object.light_add(type="POINT", location=(0, 4, 0.4))
    g = bpy.context.object; g.data.energy = 120; g.data.color = acc; g.data.shadow_soft_size = 2
    # camera
    bpy.ops.object.camera_add(location=(0, -4.9, 2.2))
    c = bpy.context.object; c.data.lens = 68
    look_at(c, (0, 0, 0.98))
    s.camera = c


def text(body, size, loc, rot, extrude, m):
    bpy.ops.object.text_add(location=loc, rotation=rot)
    t = bpy.context.object
    t.data.body = body
    t.data.size = size
    t.data.extrude = extrude
    t.data.align_x = "CENTER"; t.data.align_y = "CENTER"
    t.data.bevel_depth = extrude * 0.25
    t.data.materials.append(m)
    return t


GOLD = None


def gold():
    return mat("gold", (0.95, 0.66, 0.25), rough=0.28, metal=1.0)


def taxman(acc):
    g = gold()
    # contract sheet, leaning behind the coins
    bpy.ops.mesh.primitive_plane_add(size=1, location=(-0.18, 0.2, TOP + 0.62),
                                     rotation=(math.radians(76), 0, math.radians(-10)))
    sh = bpy.context.object
    sh.scale = (0.95, 1.25, 1)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    sol = sh.modifiers.new("s", "SOLIDIFY"); sol.thickness = 0.012
    m = bpy.data.materials.new("paper"); m.use_nodes = True
    nt = m.node_tree; p = nt.nodes["Principled BSDF"]; p.inputs["Roughness"].default_value = 0.8
    tc = nt.nodes.new("ShaderNodeTexCoord"); sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    wv = nt.nodes.new("ShaderNodeMath"); wv.operation = "MULTIPLY"; wv.inputs[1].default_value = 9
    fr = nt.nodes.new("ShaderNodeMath"); fr.operation = "FRACT"
    gt = nt.nodes.new("ShaderNodeMath"); gt.operation = "GREATER_THAN"; gt.inputs[1].default_value = 0.8
    # only lines in the middle band of the sheet
    lo = nt.nodes.new("ShaderNodeMath"); lo.operation = "GREATER_THAN"; lo.inputs[1].default_value = 0.25
    hi = nt.nodes.new("ShaderNodeMath"); hi.operation = "LESS_THAN"; hi.inputs[1].default_value = 0.82
    xl = nt.nodes.new("ShaderNodeMath"); xl.operation = "LESS_THAN"; xl.inputs[1].default_value = 0.8
    xg = nt.nodes.new("ShaderNodeMath"); xg.operation = "GREATER_THAN"; xg.inputs[1].default_value = 0.15
    m1 = nt.nodes.new("ShaderNodeMath"); m1.operation = "MULTIPLY"
    m2 = nt.nodes.new("ShaderNodeMath"); m2.operation = "MULTIPLY"
    m3 = nt.nodes.new("ShaderNodeMath"); m3.operation = "MULTIPLY"
    m4 = nt.nodes.new("ShaderNodeMath"); m4.operation = "MULTIPLY"
    mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"
    mix.inputs[6].default_value = (0.82, 0.74, 0.58, 1); mix.inputs[7].default_value = (0.25, 0.22, 0.2, 1)
    L = nt.links
    L.new(tc.outputs["Generated"], sep.inputs[0])
    L.new(sep.outputs[1], wv.inputs[0]); L.new(wv.outputs[0], fr.inputs[0]); L.new(fr.outputs[0], gt.inputs[0])
    L.new(sep.outputs[1], lo.inputs[0]); L.new(sep.outputs[1], hi.inputs[0])
    L.new(sep.outputs[0], xl.inputs[0]); L.new(sep.outputs[0], xg.inputs[0])
    L.new(gt.outputs[0], m1.inputs[0]); L.new(lo.outputs[0], m1.inputs[1])
    L.new(m1.outputs[0], m2.inputs[0]); L.new(hi.outputs[0], m2.inputs[1])
    L.new(m2.outputs[0], m3.inputs[0]); L.new(xl.outputs[0], m3.inputs[1])
    L.new(m3.outputs[0], m4.inputs[0]); L.new(xg.outputs[0], m4.inputs[1])
    L.new(m4.outputs[0], mix.inputs[0]); L.new(mix.outputs[2], p.inputs["Base Color"])
    sh.data.materials.append(m)
    bd = sh.modifiers.new("b", "SIMPLE_DEFORM"); bd.deform_method = "BEND"; bd.angle = math.radians(18); bd.deform_axis = "Y"
    # wax seal with $ on the sheet
    seal = cyl(0.16, 0.04, (-0.02, 0.05, TOP + 0.38), name="seal")
    seal.rotation_euler = (math.radians(76), 0, math.radians(-10))
    link(bevel(seal, 0.015), mat("wax", (0.55, 0.06, 0.04), rough=0.35))
    # coin stack
    hs = 0.075
    for i, (dx, dy) in enumerate([(0, 0), (0.02, -0.015), (-0.015, 0.01), (0.01, 0.02), (0.0, -0.01)]):
        c = cyl(0.36, hs, (0.5 + dx, -0.22 + dy, TOP + hs / 2 + i * hs), name=f"coin{i}")
        link(smooth(bevel(c, 0.018)), g)
    # tipped coin leaning on the stack, with $
    c = cyl(0.36, hs, (-0.3, -0.5, TOP + 0.35), name="lean")
    c.rotation_euler = (math.radians(68), 0, math.radians(8))
    link(smooth(bevel(c, 0.018)), g)
    t = text("$", 0.5, (0, 0, 0), (0, 0, 0), 0.02, mat("gold2", (0.75, 0.48, 0.15), rough=0.35, metal=1))
    t.parent = c
    t.location = (0, 0.0, hs / 2 + 0.005)
    t.rotation_euler = (0, 0, 0)


def cursed(acc):
    # brilliant cut gem from a convex hull, hovering, wrapped in a chain with a padlock
    pts = []
    for i in range(8):
        a = i / 8 * math.tau + math.pi / 8
        pts.append((0.36 * math.cos(a), 0.36 * math.sin(a), 0.26))
    for i in range(16):
        a = i / 16 * math.tau
        pts.append((0.62 * math.cos(a), 0.62 * math.sin(a), 0.02))
        pts.append((0.62 * math.cos(a), 0.62 * math.sin(a), -0.03))
    for i in range(8):
        a = i / 8 * math.tau
        pts.append((0.3 * math.cos(a), 0.3 * math.sin(a), -0.42))
    pts.append((0, 0, -0.72))
    me = bpy.data.meshes.new("gem"); bm = bmesh.new()
    for p in pts:
        bm.verts.new(p)
    bmesh.ops.convex_hull(bm, input=bm.verts)
    bm.to_mesh(me); bm.free()
    gem = bpy.data.objects.new("gem", me); bpy.context.collection.objects.link(gem)
    gem.location = (0, 0, TOP + 1.05)
    gem.rotation_euler = (math.radians(-14), math.radians(6), math.radians(10))
    gm = mat("gemm", (0.26, 0.05, 0.7), rough=0.06, trans=0.35, ior=1.6, emit=(0.4, 0.1, 1.0), estr=0.35)
    link(gem, gm)
    # inner glow
    bpy.ops.object.light_add(type="POINT", location=(0, 0, TOP + 1.0))
    l = bpy.context.object; l.data.energy = 8; l.data.color = (0.6, 0.3, 1.0); l.data.shadow_soft_size = 0.1
    # eye on the front of the gem
    eye_w = mat("eyew", (0.95, 0.9, 0.8), rough=0.3, emit=(1.0, 0.92, 0.8), estr=5)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=1, location=(0, -0.6, TOP + 1.16))
    e = bpy.context.object; e.scale = (0.26, 0.07, 0.13); e.rotation_euler = (math.radians(-10), 0, 0)
    link(smooth(e), eye_w)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.085, location=(0, -0.665, TOP + 1.155))
    ir = bpy.context.object; ir.scale = (1, 0.5, 1)
    link(smooth(ir), mat("iris", (0.25, 0.05, 0.5), rough=0.2, emit=(0.5, 0.15, 1.0), estr=0.8))
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.04, location=(0, -0.71, TOP + 1.155))
    link(smooth(bpy.context.object), mat("pupil", (0.0, 0.0, 0.0), rough=0.1))
    # chain: one continuous chain of interlocked oval links. It starts in the padlock's
    # shackle, climbs to the gem, wraps around it, comes back to the front and ends
    # in the shackle again. Each link sits inside its neighbours, turned 90 degrees.
    steel = mat("chain", (0.55, 0.55, 0.58), rough=0.3, metal=1.0)
    LW, LS, LR = 0.06, 0.10, 0.02   # semicircle radius, straight length, wire radius
    cu = bpy.data.curves.new("linkc", "CURVE"); cu.dimensions = "3D"
    cu.bevel_depth = LR; cu.bevel_resolution = 3
    sp = cu.splines.new("POLY")
    pts = []
    for k in range(17):
        a = -math.pi / 2 + k / 16 * math.pi
        pts.append((LS / 2 + LW * math.cos(a), LW * math.sin(a), 0))
    for k in range(17):
        a = math.pi / 2 + k / 16 * math.pi
        pts.append((-LS / 2 + LW * math.cos(a), LW * math.sin(a), 0))
    sp.points.add(len(pts) - 1)
    for p_, co in zip(sp.points, pts):
        p_.co = (*co, 1)
    sp.use_cyclic_u = True
    proto = bpy.data.objects.new("linkproto", cu); bpy.context.collection.objects.link(proto)
    bpy.context.view_layer.objects.active = proto
    proto.select_set(True)
    bpy.ops.object.convert(target="MESH")
    proto = bpy.context.object
    link(smooth(proto), steel)
    link_mesh = proto.data
    bpy.data.objects.remove(proto)
    half = LS / 2 + LW            # centre to end-tube centre
    pitch0 = LS + 2 * LW - 2 * LR  # inner length: neighbours sit inside each other

    tilt = math.radians(24)

    def loop_pt(a):
        x, y = 0.7 * math.cos(a), 0.66 * math.sin(a)
        return Vector((x, y, TOP + 0.92 + x * math.tan(tilt) * 0.75))

    # the padlock hangs just in front of and below the front of the loop
    px, py = 0.0, -0.76
    arc_top = TOP + 0.72
    a0, a1 = math.radians(256), math.radians(284 - 360)
    hooks = []
    for sx, a in ((-1, a0), (1, a1)):
        h = Vector((px + sx * 0.028, py, arc_top - 0.024 - LR))  # end link wraps under the shackle top
        u = (loop_pt(a) - h).normalized()
        hooks.append(h + u * (half - LR))
    start_p, end_p = hooks
    path = []
    def bez(p0, c, p1, t):
        return p0 * (1 - t) ** 2 + c * (2 * t * (1 - t)) + p1 * t ** 2

    # smooth joins: the hanging ends leave the loop along its own direction
    c0 = loop_pt(a0) + (loop_pt(a0 + 0.01) - loop_pt(a0)).normalized() * 0.16
    c1 = loop_pt(a1) + (loop_pt(a1 - 0.01) - loop_pt(a1)).normalized() * 0.16
    for k in range(20):
        path.append(start_p.lerp(loop_pt(a0), k / 20))
    for k in range(161):
        path.append(loop_pt(a0 + (a1 - a0) * k / 160))
    for k in range(1, 21):
        path.append(loop_pt(a1).lerp(end_p, k / 20))
    # resample at equal arc length, with an even number of links
    acc_len = [0.0]
    for k in range(1, len(path)):
        acc_len.append(acc_len[-1] + (path[k] - path[k - 1]).length)
    total = acc_len[-1]
    nseg = round(total / (pitch0 * 0.94))
    if nseg % 2:
        nseg += 1
    pitch = total / nseg

    def at(t):
        for k in range(1, len(path)):
            if acc_len[k] >= t:
                f = (t - acc_len[k - 1]) / max(1e-9, acc_len[k] - acc_len[k - 1])
                return path[k - 1].lerp(path[k], f)
        return path[-1]

    centres = [at(k * pitch) for k in range(nseg + 1)]
    for k, c in enumerate(centres):
        if k == 0:
            d = centres[1] - c
        elif k == nseg:
            d = c - centres[k - 1]
        else:
            d = centres[k + 1] - centres[k - 1]
        d.normalize()
        ref = Vector((c.x, c.y, 0))
        if ref.length < 1e-3:
            ref = Vector((0, -1, 0))
        yv = (ref - d * d.dot(ref)).normalized()
        zv = d.cross(yv)
        if k % 2:
            yv, zv = zv, -yv
        o = bpy.data.objects.new(f"link{k}", link_mesh)
        bpy.context.collection.objects.link(o)
        o.matrix_world = Matrix.Translation(c) @ Matrix((d, yv, zv)).transposed().to_4x4()
    # padlock: rounded body, U shackle (straight legs, round top)
    zb = arc_top - 0.175
    brass = mat("lock", (0.55, 0.42, 0.2), rough=0.35, metal=1.0)
    bpy.ops.mesh.primitive_cube_add(size=1, location=(px, py, zb - 0.12))
    b = bpy.context.object; b.scale = (0.3, 0.12, 0.24)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    link(smooth(bevel(b, 0.04, 4, angle=False)), brass)
    cu = bpy.data.curves.new("shackle", "CURVE"); cu.dimensions = "3D"
    cu.bevel_depth = 0.024; cu.bevel_resolution = 4
    sp = cu.splines.new("POLY")
    pts = [(px - 0.075, py, zb - 0.03), (px - 0.075, py, zb + 0.1)]
    for k in range(1, 16):
        ang = math.pi - k / 16 * math.pi
        pts.append((px + 0.075 * math.cos(ang), py, zb + 0.1 + 0.075 * math.sin(ang)))
    pts += [(px + 0.075, py, zb + 0.1), (px + 0.075, py, zb - 0.03)]
    sp.points.add(len(pts) - 1)
    for p_, co in zip(sp.points, pts):
        p_.co = (*co, 1)
    sh = bpy.data.objects.new("shackle", cu); bpy.context.collection.objects.link(sh)
    cu.materials.append(steel)
    bpy.ops.mesh.primitive_cylinder_add(radius=0.024, depth=0.03, location=(px, py - 0.06, zb - 0.1),
                                        rotation=(math.radians(90), 0, 0))
    link(bpy.context.object, mat("hole", (0.01, 0.01, 0.01)))
    bpy.ops.mesh.primitive_cube_add(size=1, location=(px, py - 0.06, zb - 0.145))
    kh = bpy.context.object; kh.scale = (0.016, 0.03, 0.06)
    link(kh, mat("hole2", (0.01, 0.01, 0.01)))
    # purple glow pooled on the plinth
    bpy.ops.mesh.primitive_circle_add(radius=0.6, fill_type="NGON", location=(0, 0, TOP + 0.002))
    gl = bpy.context.object
    link(gl, mat("glow", (0.1, 0.03, 0.2), rough=0.9, emit=(0.45, 0.15, 1.0), estr=0.15))


def lathe(name, profile, segs=48, closed_top=True):
    """profile: list of (radius, z). Returns a mesh object revolved around Z."""
    bm = bmesh.new()
    rings = []
    for r, z in profile:
        ring = []
        for i in range(segs):
            a = i / segs * math.tau
            ring.append(bm.verts.new((r * math.cos(a), r * math.sin(a), z)))
        rings.append(ring)
    for j in range(len(rings) - 1):
        for i in range(segs):
            a, b = rings[j][i], rings[j][(i + 1) % segs]
            c, d = rings[j + 1][(i + 1) % segs], rings[j + 1][i]
            bm.faces.new((a, b, c, d))
    if closed_top:
        bm.faces.new(list(reversed(rings[-1])))
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    return o


def blackmarket(acc):
    cloth = mat("cloth", (0.06, 0.05, 0.07), rough=0.85)
    # cloak body
    body = lathe("cloak", [(0.78, TOP), (0.74, TOP + 0.25), (0.62, TOP + 0.65), (0.5, TOP + 0.95), (0.36, TOP + 1.12),
                           (0.2, TOP + 1.18)], closed_top=True)
    body.scale = (1, 0.75, 1)
    sub = body.modifiers.new("sub", "SUBSURF"); sub.levels = 2; sub.render_levels = 2
    dsp_t = bpy.data.textures.new("folds", "STUCCI"); dsp_t.noise_scale = 0.35
    dsp = body.modifiers.new("d", "DISPLACE"); dsp.texture = dsp_t; dsp.strength = 0.04
    link(smooth(body), cloth)
    # hood: lathe with a pointed top, pushed forward
    hood = lathe("hood", [(0.2, 0), (0.42, 0.08), (0.46, 0.3), (0.4, 0.52), (0.26, 0.7), (0.08, 0.84), (0.01, 0.9)])
    hood.location = (0, 0.02, TOP + 1.0)
    hood.scale = (1, 0.95, 1)
    hood.rotation_euler = (math.radians(-12), 0, 0)
    sub = hood.modifiers.new("sub", "SUBSURF"); sub.levels = 2; sub.render_levels = 2
    link(smooth(hood), cloth)
    # face opening: black void + hood lip
    bpy.ops.mesh.primitive_uv_sphere_add(radius=1, location=(0, -0.3, TOP + 1.3))
    v = bpy.context.object; v.scale = (0.27, 0.2, 0.33); v.rotation_euler = (math.radians(-12), 0, 0)
    link(smooth(v), mat("void", (0.0, 0.0, 0.0), rough=1.0))
    bpy.ops.mesh.primitive_torus_add(major_radius=1, minor_radius=0.12, location=(0, -0.36, TOP + 1.31),
                                     rotation=(math.radians(78), 0, 0))
    lip = bpy.context.object; lip.scale = (0.3, 0.38, 0.3)
    link(smooth(lip), cloth)
    # glowing eyes
    em = mat("eyes", acc, emit=(1.0, 0.25, 0.12), estr=18)
    for x in (-0.09, 0.09):
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.04, location=(x, -0.47, TOP + 1.3))
        e = bpy.context.object; e.scale = (1.3, 0.5, 0.7)
        link(smooth(e), em)
    bpy.ops.object.light_add(type="POINT", location=(0, -0.6, TOP + 1.3))
    l = bpy.context.object; l.data.energy = 6; l.data.color = (1, 0.3, 0.15)
    # hands holding a glowing red coin
    skin = mat("hand", (0.28, 0.24, 0.22), rough=0.7)
    for x in (-0.17, 0.17):
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.11, location=(x, -0.62, TOP + 0.62))
        h = bpy.context.object; h.scale = (1.1, 0.9, 0.65)
        link(smooth(h), skin)
    c = cyl(0.17, 0.05, (0, -0.68, TOP + 0.78), name="coin")
    c.rotation_euler = (math.radians(70), 0, 0)
    link(smooth(bevel(c, 0.012)), mat("rcoin", (0.9, 0.55, 0.2), rough=0.25, metal=1.0))
    t = text("$", 0.24, (0, 0, 0), (0, 0, 0), 0.012, mat("rg", (0.6, 0.3, 0.1), rough=0.3, metal=1))
    t.parent = c; t.location = (0, 0, 0.03)
    # sleeves
    for x in (-0.32, 0.32):
        bpy.ops.mesh.primitive_cylinder_add(radius=0.12, depth=0.5, location=(x * 0.9, -0.42, TOP + 0.66),
                                            rotation=(math.radians(80), 0, math.radians(-x * 60)))
        s = bpy.context.object
        sub = s.modifiers.new("sub", "SUBSURF"); sub.levels = 2
        link(smooth(s), cloth)


def devhub(acc):
    # keycap with a tapered top
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0.05, TOP + 0.26))
    k = bpy.context.object; k.scale = (1.0, 1.0, 0.48)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    for v in k.data.vertices:
        if v.co.z > 0:
            v.co.x *= 0.82; v.co.y *= 0.82
    k.location.z += 0.12
    k.rotation_euler = (math.radians(38), 0, math.radians(-8))
    link(smooth(bevel(k, 0.07, 4, angle=False)), mat("cap", tuple(c * 0.55 for c in acc), rough=0.3))
    t = text("F9", 0.42, (0, 0, 0), (0, 0, 0), 0.025, mat("legend", (0.02, 0.02, 0.025), rough=0.4))
    bpy.context.view_layer.update()
    t.parent = k; t.matrix_parent_inverse.identity(); t.location = (0, 0, 0.245); t.rotation_euler = (0, 0, 0)
    # three nodes in the other mods' colours, wired to the key
    cols = [ACC["TaxmanContracts"], ACC["CursedValuables"], ACC["BlackMarket"]]
    spots = [(-0.72, 0.5), (0.74, 0.45), (-0.62, -0.62)]
    rub = mat("cable", (0.02, 0.02, 0.02), rough=0.5)
    for (x, y), col in zip(spots, cols):
        bpy.ops.mesh.primitive_cube_add(size=0.26, location=(x, y, TOP + 0.13))
        n = bpy.context.object; n.rotation_euler = (0, 0, math.radians(20))
        link(smooth(bevel(n, 0.03, 3, angle=False)), mat("n", col, rough=0.3, emit=col, estr=1.2))
        cu = bpy.data.curves.new("c", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = 0.028
        sp = cu.splines.new("BEZIER"); sp.bezier_points.add(1)
        a, b = sp.bezier_points
        a.co = (x * 0.55, y * 0.55, TOP + 0.08); b.co = (x, y, TOP + 0.06)
        mid = ((x * 0.55 + x) / 2, (y * 0.55 + y) / 2, TOP + 0.22)
        a.handle_left = a.co; a.handle_right = mid
        b.handle_left = mid; b.handle_right = b.co
        o = bpy.data.objects.new("cable", cu); bpy.context.collection.objects.link(o)
        cu.materials.append(rub)


DRAW = {"TaxmanContracts": taxman, "CursedValuables": cursed, "BlackMarket": blackmarket, "DevHub": devhub}

os.makedirs(OUT, exist_ok=True)
for name, acc in ACC.items():
    if ONLY and name not in ONLY:
        continue
    s = reset()
    stage(acc)
    DRAW[name](acc)
    s.render.filepath = os.path.join(OUT, name + "-raw.png")
    bpy.ops.render.render(write_still=True)
    print("rendered", name)
