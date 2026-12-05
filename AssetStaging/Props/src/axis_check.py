"""Verify what the FBX exporter actually writes for axis conversion.

Exports a marker whose vertices sit on the Blender axes, then re-imports the
file *without* the Unity axis convention so the raw stored coordinates can be
read back and printed. Result goes to logs/axis_check.txt.
"""

import bpy
import os
import sys
import math

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import rid_core as R

OUT_TXT = os.path.join(R.LOG_DIR, "axis_check.txt")
FBX = os.path.join(R.LOG_DIR, "_axis_probe.fbx")


def build_marker():
    from rid_core import Part, new_root
    R.reset_scene()
    root = new_root("AxisProbe")
    p = Part("Probe", root, bevel=0.0)
    # vertical stick along Z, a stick along -Y (prop FRONT), and along +X
    p.boxmm((-0.01, -0.01, 0.0), (0.01, 0.01, 1.0), "M_Steel")      # up
    p.boxmm((-0.01, -0.40, 0.10), (0.01, -0.30, 0.12), "M_Steel")   # front (-Y)
    p.boxmm((0.20, -0.01, 0.10), (0.22, 0.01, 0.12), "M_Steel")     # right (+X)
    p.build()
    return root


def raw_import(path, fwd, up):
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    bpy.ops.import_scene.fbx(filepath=path, axis_forward=fwd, axis_up=up,
                             automatic_bone_orientation=False)
    lo = [1e9] * 3
    hi = [-1e9] * 3
    for ob in bpy.data.objects:
        if ob.type != "MESH":
            continue
        for v in ob.data.vertices:
            w = ob.matrix_world @ v.co
            for i in range(3):
                lo[i] = min(lo[i], w[i])
                hi[i] = max(hi[i], w[i])
    return [round(x, 4) for x in lo], [round(x, 4) for x in hi]


def main():
    lines = []
    build_marker()
    R.export_fbx(bpy.data.objects["AxisProbe"], FBX)
    lines.append("Blender source bounds  lo=(0.0, -0.4, 0.0)  hi=(0.22, 0.01, 1.0)")
    lines.append("(up stick 0..1 m on +Z, front marker at y=-0.35, right marker at x=+0.21)")
    for fwd, up in (("Y", "Z"), ("-Z", "Y")):
        lo, hi = raw_import(FBX, fwd, up)
        lines.append("import axis_forward=%s axis_up=%s -> lo=%s hi=%s" % (fwd, up, lo, hi))
    with open(OUT_TXT, "w") as fh:
        fh.write("\n".join(lines) + "\n")
    print("\n".join(lines))
    os.remove(FBX)


main()
