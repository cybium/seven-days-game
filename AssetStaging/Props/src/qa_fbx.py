"""Re-import every exported FBX and report hierarchy, slots, UV sets, bounds.

    blender.exe --background --factory-startup --python src/qa_fbx.py

Writes logs/fbx_check.txt. This is the check the Unity importer will mirror:
node names, material slot names, UV layer count, size in metres.
"""

import bpy
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import rid_core as R

out_lines = []
problems = 0
ALLOWED = set(R.MATS)


def clear():
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    # purge materials/meshes so the next import cannot get ".001" name suffixes
    for block in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
        for item in list(block):
            block.remove(item)


def tri(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons)


def main():
    global problems
    files = sorted(f for f in os.listdir(R.FBX_DIR) if f.endswith(".fbx"))
    out_lines.append("FBX re-import check (%d files)" % len(files))
    for fn in files:
        clear()
        bpy.ops.import_scene.fbx(filepath=os.path.join(R.FBX_DIR, fn),
                                 axis_forward="-Z", axis_up="Y")
        objs = [o for o in bpy.data.objects if o.type == "MESH"]
        roots = [o for o in bpy.data.objects if o.parent is None]
        tris = sum(tri(o) for o in objs)
        slots = []
        for o in objs:
            for m in o.data.materials:
                if m and m.name not in slots:
                    slots.append(m.name)
        bad_slots = [s for s in slots if s not in ALLOWED]
        uv0 = all(len(o.data.uv_layers) >= 2 for o in objs)
        lo = [1e9] * 3
        hi = [-1e9] * 3
        for o in objs:
            for c in o.bound_box:
                w = o.matrix_world @ __import__("mathutils").Vector(c)
                for i in range(3):
                    lo[i] = min(lo[i], w[i])
                    hi[i] = max(hi[i], w[i])
        dims = [round(hi[i] - lo[i], 3) for i in range(3)]
        line = ("%-22s roots=%d meshes=%d tris=%4d uv>=2=%s dims=%s slots=%s"
                % (fn.replace(".fbx", ""), len(roots), len(objs), tris, uv0, dims,
                   ",".join(slots)))
        if bad_slots:
            line += " BAD_SLOTS=" + ",".join(bad_slots)
            problems += 1
        if not uv0:
            line += " MISSING_UV1"
            problems += 1
        if len(roots) != 1:
            line += " ROOTS!=1"
            problems += 1
        out_lines.append(line)
    out_lines.append("problems: %d" % problems)
    text = "\n".join(out_lines)
    with open(os.path.join(R.LOG_DIR, "fbx_check.txt"), "w") as fh:
        fh.write(text + "\n")
    print(text)


main()
