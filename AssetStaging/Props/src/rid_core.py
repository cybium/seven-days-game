"""RIDEHLI prop kit - shared Blender helpers.

Blender 5.3, run headless:
    blender.exe --background --factory-startup --python src/build_all.py

Conventions (all props):
  * metres, 1 Blender unit = 1 m
  * Z up in Blender, prop FRONT authored toward -Y  (FBX export uses
    forward=-Z / up=Y so -Y becomes Unity +Z, i.e. the front faces the
    player-looking direction in Unity; verified in logs/axis_check.txt)
  * root empty at base centre, origin (0,0,0)
  * one mesh object per material/animatable part, object scale = 1
  * UV0  = smart-projected, uniform texel density (average_islands_scale)
  * UV1  = "UVMap_Lightmap", non-overlapping packed 0..1 (lightmap_pack)
"""

import bpy
import bmesh
import math
import os
import json

from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
PROPS = os.path.dirname(HERE)
FBX_DIR = os.path.join(PROPS, "fbx")
PREVIEW_DIR = os.path.join(PROPS, "previews")
LOG_DIR = os.path.join(PROPS, "logs")

for _d in (FBX_DIR, PREVIEW_DIR, LOG_DIR):
    os.makedirs(_d, exist_ok=True)

# --------------------------------------------------------------------------
# palette:  name -> (linear rgba, roughness, metallic)
# Unity replaces these with real authored materials; colours only drive the
# Blender previews and give sensible fallbacks.
# --------------------------------------------------------------------------
MATS = {
    "M_Teak":              ((0.150, 0.072, 0.032, 1.0), 0.42, 0.0),
    "M_Plywood":           ((0.330, 0.205, 0.110, 1.0), 0.55, 0.0),
    "M_Steel":             ((0.560, 0.575, 0.600, 1.0), 0.28, 1.0),
    "M_PaintedSteel_Grey": ((0.235, 0.250, 0.265, 1.0), 0.45, 0.15),
    "M_PaintedSteel_Green":((0.075, 0.170, 0.110, 1.0), 0.48, 0.15),
    "M_Aluminium":         ((0.660, 0.675, 0.695, 1.0), 0.32, 1.0),
    "M_PlasticWhite":      ((0.780, 0.780, 0.765, 1.0), 0.35, 0.0),
    "M_PlasticBeige":      ((0.640, 0.560, 0.415, 1.0), 0.40, 0.0),
    "M_PlasticRed":        ((0.420, 0.045, 0.032, 1.0), 0.38, 0.0),
    "M_PlasticBlue":       ((0.035, 0.115, 0.330, 1.0), 0.38, 0.0),
    "M_Fabric_Maroon":     ((0.165, 0.030, 0.042, 1.0), 0.85, 0.0),
    "M_Fabric_Floral":     ((0.360, 0.195, 0.150, 1.0), 0.88, 0.0),
    "M_Glass":             ((0.560, 0.610, 0.630, 1.0), 0.06, 0.0),
    "M_Rubber_Black":      ((0.014, 0.014, 0.016, 1.0), 0.75, 0.0),
    "M_Brass":             ((0.520, 0.330, 0.085, 1.0), 0.30, 1.0),
    "M_Paper":             ((0.760, 0.735, 0.650, 1.0), 0.65, 0.0),
    "M_Emissive_Tube":     ((0.900, 0.930, 0.960, 1.0), 0.20, 0.0),
    "M_Ceramic_White":     ((0.830, 0.830, 0.810, 1.0), 0.14, 0.0),
    "M_Grass_Broom":       ((0.320, 0.235, 0.075, 1.0), 0.90, 0.0),
    "M_Marigold":          ((0.760, 0.240, 0.012, 1.0), 0.70, 0.0),
}


def get_mat(name):
    """Return the shared material with this exact slot name, creating it once."""
    mat = bpy.data.materials.get(name)
    if mat is not None:
        return mat
    if name not in MATS:
        raise KeyError("unknown material slot name: %r" % name)
    col, rough, metal = MATS[name]
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = col
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    if name == "M_Emissive_Tube":
        bsdf.inputs["Emission Color"].default_value = (1.0, 0.97, 0.90, 1.0)
        bsdf.inputs["Emission Strength"].default_value = 6.0
    mat.diffuse_color = col          # workbench / material-colour previews
    mat.metallic = metal
    mat.roughness = rough
    return mat


# --------------------------------------------------------------------------
# scene helpers
# --------------------------------------------------------------------------
def reset_scene():
    """Empty the file (objects, meshes, actions) but keep the material cache."""
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    for block in (bpy.data.meshes, bpy.data.lights, bpy.data.cameras):
        for item in list(block):
            if item.users == 0:
                block.remove(item)
    bpy.context.scene.collection.children.link  # touch collection
    for col in list(bpy.data.collections):
        if col.users == 0:
            bpy.data.collections.remove(col)


def new_root(name):
    """Root empty at the origin; every prop gets one so Unity sees one prefab root."""
    root = bpy.data.objects.new(name, None)
    root.empty_display_type = "PLAIN_AXES"
    root.empty_display_size = 0.15
    bpy.context.scene.collection.objects.link(root)
    return root


def _link(ob):
    bpy.context.scene.collection.objects.link(ob)


def _activate(ob):
    for o in bpy.data.objects:
        o.select_set(False)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.context.view_layer.update()


# --------------------------------------------------------------------------
# Part: geometry accumulator that becomes exactly one mesh object
# --------------------------------------------------------------------------
class Part:
    def __init__(self, name, parent=None, pivot=(0.0, 0.0, 0.0),
                 bevel=0.0, bevel_segments=1, angle_limit=35.0, recalc=True,
                 dz=0.0):
        self.name = name
        self.parent = parent
        self.pivot = Vector(pivot) + Vector((0.0, 0.0, dz))
        self.dz = dz
        self.bevel = bevel
        self.bevel_segments = bevel_segments
        self.angle_limit = angle_limit
        self.do_recalc = recalc
        self.verts = []
        self.faces = []
        self.fmat = []
        self.fsmooth = []
        self.slots = []          # material names, in slot order

    # -- low level -------------------------------------------------------
    def _slot(self, mat):
        if mat not in self.slots:
            self.slots.append(mat)
        return self.slots.index(mat)

    def add(self, verts, faces, mat, smooth=False):
        """Append geometry. `smooth` may be a bool or a per-face list."""
        base = len(self.verts)
        si = self._slot(mat)
        self.verts.extend([(v[0], v[1], v[2] + self.dz) for v in verts])
        per_face = isinstance(smooth, (list, tuple))
        for k, f in enumerate(faces):
            self.faces.append(tuple(base + i for i in f))
            self.fmat.append(si)
            self.fsmooth.append(smooth[k] if per_face else smooth)
        return base

    # -- primitives ------------------------------------------------------
    def box(self, center, size, mat, smooth=False):
        """Axis-aligned box: center (x,y,z), size (sx,sy,sz)."""
        cx, cy, cz = center
        hx, hy, hz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
        v = [(cx - hx, cy - hy, cz - hz), (cx + hx, cy - hy, cz - hz),
             (cx + hx, cy + hy, cz - hz), (cx - hx, cy + hy, cz - hz),
             (cx - hx, cy - hy, cz + hz), (cx + hx, cy - hy, cz + hz),
             (cx + hx, cy + hy, cz + hz), (cx - hx, cy + hy, cz + hz)]
        f = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4),
             (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
        return self.add(v, f, mat, smooth)

    def boxmm(self, lo, hi, mat, smooth=False):
        """Box from two opposite corners."""
        c = ((lo[0] + hi[0]) * 0.5, (lo[1] + hi[1]) * 0.5, (lo[2] + hi[2]) * 0.5)
        s = (abs(hi[0] - lo[0]), abs(hi[1] - lo[1]), abs(hi[2] - lo[2]))
        return self.box(c, s, mat, smooth)

    def cyl(self, center, radius, height, mat, seg=16, axis="Z",
            r_top=None, smooth=True, caps=True):
        """Cylinder / cone frustum, flat caps."""
        r_top = radius if r_top is None else r_top
        h = height * 0.5
        ring0, ring1 = [], []
        for i in range(seg):
            a = 2.0 * math.pi * i / seg
            ca, sa = math.cos(a), math.sin(a)
            ring0.append((ca * radius, sa * radius, -h))
            ring1.append((ca * r_top, sa * r_top, h))
        v = ring0 + ring1
        faces = []
        smooth_flags = []
        for i in range(seg):
            j = (i + 1) % seg
            faces.append((i, j, seg + j, seg + i))
            smooth_flags.append(smooth)
        if caps:
            faces.append(tuple(range(seg - 1, -1, -1)))
            smooth_flags.append(False)
            faces.append(tuple(range(seg, 2 * seg)))
            smooth_flags.append(False)
        self.add(self._xform(center, axis, v), faces, mat, smooth_flags)

    def _xform(self, center, axis, verts):
        cx, cy, cz = center
        out = []
        for x, y, z in verts:
            if axis == "Z":
                p = (x, y, z)
            elif axis == "Y":
                p = (x, z, y)
            else:  # X
                p = (z, x, y)
            out.append((p[0] + cx, p[1] + cy, p[2] + cz))
        return out

    def revolve(self, profile, mat, seg=24, center=(0.0, 0.0, 0.0),
                closed=False, smooth=True, cap_bottom=True, cap_top=True,
                axis="Z"):
        """Lathe a (radius, z) profile around Z (or Y/X after re-orientation).

        profile: list of (r, z), ordered bottom -> top for open shapes.
        A point with r == 0 becomes a pole. `closed=True` treats the profile
        as a closed loop (torus-like shells) and needs no caps.
        """
        cx, cy, cz = center
        rings = []
        for (r, z) in profile:
            if abs(r) < 1e-6:
                rings.append([(0.0, 0.0, z)])
            else:
                ring = []
                for i in range(seg):
                    a = 2.0 * math.pi * i / seg
                    ring.append((math.cos(a) * r, math.sin(a) * r, z))
                rings.append(ring)
        verts = []
        index = []
        for ring in rings:
            index.append(list(range(len(verts), len(verts) + len(ring))))
            verts.extend(ring)

        faces = []
        for k in range(len(rings) - 1):
            a, b = index[k], index[k + 1]
            if len(a) == 1 and len(b) == 1:
                continue
            if len(a) == 1:
                for i in range(seg):
                    j = (i + 1) % seg
                    faces.append((a[0], b[j], b[i]))
            elif len(b) == 1:
                for i in range(seg):
                    j = (i + 1) % seg
                    faces.append((a[i], a[j], b[0]))
            else:
                for i in range(seg):
                    j = (i + 1) % seg
                    faces.append((a[i], a[j], b[j], b[i]))

        sides = list(faces)
        flags = [smooth] * len(sides)
        if closed and len(index[0]) > 1 and len(index[-1]) > 1:
            a, b = index[-1], index[0]
            for i in range(seg):
                j = (i + 1) % seg
                faces.append((a[i], a[j], b[j], b[i]))
                flags.append(smooth)
        if not closed:
            if cap_bottom and len(index[0]) > 1:
                faces.append(tuple(reversed(index[0])))
                flags.append(False)
            if cap_top and len(index[-1]) > 1:
                faces.append(tuple(index[-1]))
                flags.append(False)
        self.add(self._xform(center, axis, verts), faces, mat, flags)
        return None

    def tube(self, center, r_out, r_in, height, mat, seg=20, axis="Z",
             smooth=True):
        """Open-ended tube (rings + inner wall)."""
        h = height * 0.5
        v = []
        for z in (-h, h):
            for r in (r_out, r_in):
                for i in range(seg):
                    a = 2.0 * math.pi * i / seg
                    v.append((math.cos(a) * r, math.sin(a) * r, z))
        def idx(z, r, i):
            return (z * 2 + r) * seg + i
        faces = []
        for i in range(seg):
            j = (i + 1) % seg
            faces.append((idx(0, 0, i), idx(0, 0, j), idx(1, 0, j), idx(1, 0, i)))   # outer
            faces.append((idx(0, 1, j), idx(0, 1, i), idx(1, 1, i), idx(1, 1, j)))   # inner
            faces.append((idx(1, 0, i), idx(1, 0, j), idx(1, 1, j), idx(1, 1, i)))   # top
            faces.append((idx(0, 1, i), idx(0, 1, j), idx(0, 0, j), idx(0, 0, i)))   # bottom
        self.add(self._xform(center, axis, v), faces, mat, smooth)

    def torus(self, center, r_major, r_minor, mat, seg=20, rseg=6, axis="Z"):
        v = []
        for i in range(seg):
            a = 2.0 * math.pi * i / seg
            ca, sa = math.cos(a), math.sin(a)
            for k in range(rseg):
                b = 2.0 * math.pi * k / rseg
                rr = r_major + math.cos(b) * r_minor
                v.append((ca * rr, sa * rr, math.sin(b) * r_minor))
        faces = []
        for i in range(seg):
            i2 = (i + 1) % seg
            for k in range(rseg):
                k2 = (k + 1) % rseg
                faces.append((i * rseg + k, i2 * rseg + k, i2 * rseg + k2, i * rseg + k2))
        self.add(self._xform(center, axis, v), faces, mat, True)

    def arc(self, center, r_major, r_minor, mat, a0=0.0, a1=math.pi,
            seg=8, rseg=6, axis="Z"):
        """Arc of tube (handle, hook, bracket). Angles in radians, CCW."""
        v = []
        for i in range(seg + 1):
            a = a0 + (a1 - a0) * i / seg
            ca, sa = math.cos(a), math.sin(a)
            for k in range(rseg):
                b = 2.0 * math.pi * k / rseg
                rr = r_major + math.cos(b) * r_minor
                v.append((ca * rr, sa * rr, math.sin(b) * r_minor))
        faces = []
        for i in range(seg):
            for k in range(rseg):
                k2 = (k + 1) % rseg
                faces.append((i * rseg + k, (i + 1) * rseg + k,
                              (i + 1) * rseg + k2, i * rseg + k2))
        flags = [True] * len(faces)
        # end caps so the arc reads as a solid bar
        faces.append(tuple(range(rseg)))
        flags.append(False)
        faces.append(tuple(range(seg * rseg + rseg - 1, seg * rseg - 1, -1)))
        flags.append(False)
        self.add(self._xform(center, axis, v), faces, mat, flags)

    def boxr(self, center, size, rot_z, mat, smooth=False):
        """Axis-aligned box rotated about Z by rot_z radians at its centre."""
        cx, cy, cz = center
        hx, hy, hz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
        raw = [(-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz),
               (-hx, -hy, hz), (hx, -hy, hz), (hx, hy, hz), (-hx, hy, hz)]
        c, s = math.cos(rot_z), math.sin(rot_z)
        v = [(cx + x * c - y * s, cy + x * s + y * c, cz + z) for (x, y, z) in raw]
        f = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4),
             (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
        return self.add(v, f, mat, smooth)

    def boxrt(self, center, size, rot_z, rot_x, mat, smooth=False):
        """Box pitched about X then yawed about Z (fan blades, louvres)."""
        cx, cy, cz = center
        hx, hy, hz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
        raw = [(-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz),
               (-hx, -hy, hz), (hx, -hy, hz), (hx, hy, hz), (-hx, hy, hz)]
        cx_, sx_ = math.cos(rot_x), math.sin(rot_x)
        cz_, sz_ = math.cos(rot_z), math.sin(rot_z)
        v = []
        for (x, y, z) in raw:
            y, z = y * cx_ - z * sx_, y * sx_ + z * cx_
            v.append((cx + x * cz_ - y * sz_, cy + x * sz_ + y * cz_, cz + z))
        f = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4),
             (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
        return self.add(v, f, mat, smooth)

    def frustum(self, center, s0, s1, z0, z1, mat, smooth=False):
        """Tapered box (chair legs, table legs). s0/s1 = (sx, sy) at z0/z1."""
        cx, cy = center[0], center[1]
        v = []
        for (sx, sy, z) in ((s0[0], s0[1], z0), (s1[0], s1[1], z1)):
            hx, hy = sx * 0.5, sy * 0.5
            v.extend([(cx - hx, cy - hy, z), (cx + hx, cy - hy, z),
                      (cx + hx, cy + hy, z), (cx - hx, cy + hy, z)])
        f = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4),
             (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
        return self.add(v, f, mat, smooth)

    # -- build -----------------------------------------------------------
    def build(self):
        me = bpy.data.meshes.new(self.name)
        me.from_pydata(self.verts, [], self.faces)
        me.validate(verbose=False)
        for m in self.slots:
            me.materials.append(get_mat(m))
        n = len(me.polygons)
        if n != len(self.faces):
            print("  ! %s: %d/%d faces survived validate" % (self.name, n, len(self.faces)))
        for i, p in enumerate(me.polygons):
            if i < len(self.fmat):
                p.material_index = self.fmat[i]
                p.use_smooth = self.fsmooth[i]
        me.update()

        ob = bpy.data.objects.new(self.name, me)
        _link(ob)
        if self.parent is not None:
            ob.parent = self.parent
        _activate(ob)
        if self.do_recalc:
            bm = bmesh.new()
            bm.from_mesh(me)
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
            bm.to_mesh(me)
            bm.free()

        if self.bevel > 0.0:
            mod = ob.modifiers.new("bevel", "BEVEL")
            mod.width = self.bevel
            mod.segments = self.bevel_segments
            mod.limit_method = "ANGLE"
            mod.angle_limit = math.radians(self.angle_limit)
            mod.miter_outer = "MITER_ARC" if hasattr(mod, "miter_outer") else None
            mod.use_clamp_overlap = True
            bpy.ops.object.modifier_apply(modifier=mod.name)

        unwrap(ob)
        set_pivot(ob, self.pivot)
        if self.parent is not None and hasattr(self.parent, "matrix_world"):
            # keep the authored prop-space position when parented to an
            # off-origin part (e.g. whistle on the cooker lid)
            bpy.context.view_layer.update()
            ob.matrix_parent_inverse = self.parent.matrix_world.inverted()
        return ob


def set_pivot(ob, pivot):
    """Move the object origin to `pivot` (prop space) keeping geometry in place."""
    p = Vector(pivot)
    if p.length < 1e-9:
        return
    me = ob.data
    for v in me.vertices:
        v.co -= p
    ob.location = p
    me.update()
    bpy.context.view_layer.update()


def unwrap(ob):
    """UV0 = smart project (uniform density); UV1 = packed lightmap layout."""
    _activate(ob)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.02,
                             correct_aspect=True, scale_to_bounds=False)
    bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(rotate=True, margin=0.01)
    bpy.ops.object.mode_set(mode="OBJECT")

    me = ob.data
    me.uv_layers.new(name="UVMap_Lightmap")
    me.uv_layers.active_index = len(me.uv_layers) - 1
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.lightmap_pack(PREF_CONTEXT="ALL_FACES", PREF_MARGIN_DIV=0.02)
    bpy.ops.object.mode_set(mode="OBJECT")
    me.uv_layers[0].active_render = True
    me.uv_layers["UVMap_Lightmap"].active_render = False
    me.uv_layers.active_index = 0


# --------------------------------------------------------------------------
# measurement + export + preview
# --------------------------------------------------------------------------
def tri_count(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons)


def prop_stats(root):
    """Stats for the root and all mesh descendants."""
    bpy.context.view_layer.update()
    objs = mesh_parts(root)
    tris = sum(tri_count(o) for o in objs)
    slots = []
    for o in objs:
        for m in o.data.materials:
            if m.name not in slots:
                slots.append(m.name)
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for o in objs:
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            for i in range(3):
                lo[i] = min(lo[i], w[i])
                hi[i] = max(hi[i], w[i])
    return {
        "tris": tris,
        "parts": len(objs),
        "slots": slots,
        "dims": [round(hi[i] - lo[i], 4) for i in range(3)],
        "min": [round(lo[i], 4) for i in range(3)],
        "max": [round(hi[i], 4) for i in range(3)],
    }


def mesh_parts(root):
    out = []
    stack = [root]
    while stack:
        ob = stack.pop()
        if ob.type == "MESH":
            out.append(ob)
        stack.extend(ob.children)
    out.sort(key=lambda o: o.name)
    return out


def select_prop(root):
    bpy.ops.object.select_all(action="DESELECT")
    root.select_set(True)
    for o in mesh_parts(root):
        o.select_set(True)
    bpy.context.view_layer.objects.active = root
    return True


def export_fbx(root, path):
    select_prop(root)
    for ob in mesh_parts(root):
        if ob.data.uv_layers.get("UVMap_Lightmap") is None:
            print("  ! %s missing lightmap UV" % ob.name)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"EMPTY", "MESH"},
        apply_scale_options="FBX_SCALE_UNITS",
        apply_unit_scale=True,
        global_scale=1.0,
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="FACE",
        use_mesh_modifiers=True,
        use_custom_props=False,
        bake_anim=False,
        add_leaf_bones=False,
        path_mode="STRIP",
        embed_textures=False,
    )
    return path


# ---- preview render --------------------------------------------------
def setup_preview_world():
    scn = bpy.context.scene
    scn.render.engine = "BLENDER_EEVEE"
    scn.render.resolution_x = 512
    scn.render.resolution_y = 512
    scn.render.resolution_percentage = 100
    scn.render.film_transparent = False
    scn.render.image_settings.file_format = "PNG"
    scn.render.image_settings.color_mode = "RGB"
    scn.render.image_settings.compression = 20
    scn.view_settings.view_transform = "Standard"
    scn.view_settings.look = "None"
    scn.view_settings.exposure = -0.35
    try:
        scn.eevee.taa_render_samples = 32
    except AttributeError:
        pass

    world = bpy.data.worlds.get("PropPreviewWorld")
    if world is None:
        world = bpy.data.worlds.new("PropPreviewWorld")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = (0.34, 0.34, 0.35, 1.0)
    bg.inputs[1].default_value = 1.0
    scn.world = world

    for name, loc, rot, energy, size in (
        ("Key", (2.4, -3.2, 3.4), (math.radians(48), 0.0, math.radians(36)), 95.0, 4.0),
        ("Fill", (-3.0, -1.6, 1.4), (math.radians(74), 0.0, math.radians(-58)), 40.0, 5.0),
        ("Rim", (-0.6, 3.0, 2.6), (math.radians(58), 0.0, math.radians(190)), 55.0, 3.0),
    ):
        lamp = bpy.data.lights.get(name)
        if lamp is None:
            lamp = bpy.data.lights.new(name, "AREA")
        lamp.energy = energy
        lamp.size = size
        ob = bpy.data.objects.get("L_" + name)
        if ob is None:
            ob = bpy.data.objects.new("L_" + name, lamp)
            scn.collection.objects.link(ob)
        ob.location = loc
        ob.rotation_euler = rot
        ob.hide_render = False


def render_preview(root, out_png, label=None):
    scn = bpy.context.scene
    setup_preview_world()
    st = prop_stats(root)
    center = Vector([(st["min"][i] + st["max"][i]) * 0.5 for i in range(3)])
    radius = 0.5 * math.sqrt(sum(d * d for d in st["dims"])) * 1.18

    cam = bpy.data.objects.get("PreviewCam")
    if cam is None:
        cam_data = bpy.data.cameras.new("PreviewCam")
        cam_data.lens = 55.0
        cam = bpy.data.objects.new("PreviewCam", cam_data)
        scn.collection.objects.link(cam)
    scn.camera = cam
    half_fov = math.atan(cam.data.sensor_width * 0.5 / cam.data.lens)
    d = Vector((0.60, -0.92, 0.66)).normalized()
    dist = radius / math.sin(half_fov)
    cam.location = center + d * dist
    cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()

    scn.render.filepath = out_png
    bpy.ops.render.render(write_still=True)
    return out_png








