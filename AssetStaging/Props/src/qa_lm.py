"""Re-check one exported prop's lightmap UVs at several raster resolutions.

If an overlap is real it grows with resolution^2; an edge/sliver artefact in
the checker stays flat. Usage:
    blender --background --factory-startup --python src/qa_lm.py -- Calendar
"""
import bpy
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import rid_core as R
import build_all as B

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["Calendar"]
name = argv[0]
path = os.path.join(R.FBX_DIR, name + ".fbx")
bpy.ops.import_scene.fbx(filepath=path)
for res in (96, 192, 384):
    total = 0
    for ob in bpy.data.objects:
        if ob.type == "MESH":
            ov, cov = B.uv_overlap(ob, res=res)
            total += max(0, ov)
    print("LM %s res=%d overlap_cells=%d (of %d)" % (name, res, total, res * res))
