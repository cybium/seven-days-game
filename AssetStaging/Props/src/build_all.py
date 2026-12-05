"""Build every staged prop: geometry -> QA -> FBX -> 512 preview.

    blender.exe --background --factory-startup --python src/build_all.py
    ... --python src/build_all.py -- PressureCooker Tawa     (subset by name)
    ... --python src/build_all.py -- --no-preview            (geometry only)

Writes AssetStaging/Props/manifest.json (consumed by README + contact sheet).
"""

import bpy
import json
import os
import sys
import traceback

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)

import rid_core as R

MODULES = ["p_kitchen", "p_storage", "p_power", "p_living", "p_misc"]

MANIFEST = os.path.join(R.PROPS, "manifest.json")


# ---------------------------------------------------------------------------
# QA
# ---------------------------------------------------------------------------
def uv_overlap(ob, res=96, layer="UVMap_Lightmap"):
    """Rasterised lightmap check. Returns (overlap_cells, coverage_fraction)."""
    import numpy as np
    me = ob.data
    if layer not in me.uv_layers:
        return -1, 0.0
    uvs = me.uv_layers[layer].data
    grid = np.zeros((res, res), dtype=np.int16)
    step = 1.0 / res
    xs = (np.arange(res) + 0.5) * step
    X, Y = np.meshgrid(xs, xs)
    for poly in me.polygons:
        pts = [uvs[li].uv for li in poly.loop_indices]
        for k in range(1, len(pts) - 1):
            ax, ay = pts[0].x, pts[0].y
            bx, by = pts[k].x, pts[k].y
            cx, cy = pts[k + 1].x, pts[k + 1].y
            d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
            if abs(d) < 1e-12:
                continue
            x0, x1 = min(ax, bx, cx), max(ax, bx, cx)
            y0, y1 = min(ay, by, cy), max(ay, by, cy)
            i0 = max(0, int(x0 / step) - 1)
            i1 = min(res - 1, int(x1 / step) + 1)
            j0 = max(0, int(y0 / step) - 1)
            j1 = min(res - 1, int(y1 / step) + 1)
            if i1 < i0 or j1 < j0:
                continue
            sx = X[j0:j1 + 1, i0:i1 + 1]
            sy = Y[j0:j1 + 1, i0:i1 + 1]
            l1 = ((by - cy) * (sx - cx) + (cx - bx) * (sy - cy)) / d
            l2 = ((cy - ay) * (sx - cx) + (ax - cx) * (sy - cy)) / d
            l3 = 1.0 - l1 - l2
            # ignore cells near an edge: adjacent triangles of the same island
            # share edges, and counting those cells would fake an overlap
            eps = 0.5 / res
            inside = (l1 > eps) & (l2 > eps) & (l3 > eps)
            grid[j0:j1 + 1, i0:i1 + 1] += inside.astype(np.int16)
    cells = grid.size
    return int((grid > 1).sum()), round(float((grid > 0).sum()) / cells, 3)


def uv0_bounds(ob):
    me = ob.data
    if not me.uv_layers:
        return None
    uvs = me.uv_layers[0].data
    if not len(uvs):
        return None
    xs = [d.uv.x for d in uvs]
    ys = [d.uv.y for d in uvs]
    return [round(min(xs), 3), round(max(xs), 3), round(min(ys), 3), round(max(ys), 3)]


def qa_prop(root, budget):
    st = R.prop_stats(root)
    issues = []
    overlaps = 0
    coverage = []
    for ob in R.mesh_parts(root):
        ov, cov = uv_overlap(ob)
        overlaps += max(0, ov)
        coverage.append(cov)
        if ov < 0:
            issues.append("missing UV1 on " + ob.name)
        if len(ob.data.uv_layers) < 2:
            issues.append("only UV0 on " + ob.name)
    if st["tris"] > budget:
        issues.append("tris %d > budget %d" % (st["tris"], budget))
    if abs(st["min"][2]) > 0.006:
        issues.append("base not on z=0 (min z %.3f)" % st["min"][2])
    if overlaps > 0:
        issues.append("lightmap UV overlap cells: %d" % overlaps)
    st["budget"] = budget
    st["overlap_cells"] = overlaps
    st["lm_coverage"] = round(sum(coverage) / max(1, len(coverage)), 3)
    st["uv0"] = uv0_bounds(R.mesh_parts(root)[0])
    st["part_tris"] = {o.name: R.tri_count(o) for o in R.mesh_parts(root)}
    st["issues"] = issues
    return st


# ---------------------------------------------------------------------------
def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    no_preview = "--no-preview" in argv
    only = [a for a in argv if not a.startswith("--")]

    registry = []
    for mname in MODULES:
        try:
            mod = __import__(mname)
        except ModuleNotFoundError:
            print("SKIP module %s (not written yet)" % mname)
            continue
        for name, (fn, budget) in mod.PROPS.items():
            registry.append((mname, name, fn, budget))

    manifest = {}
    if os.path.exists(MANIFEST):
        try:
            with open(MANIFEST, encoding="utf-8-sig") as fh:
                manifest = json.load(fh)
        except Exception:
            manifest = {}

    failed = []
    for mname, name, fn, budget in registry:
        if only and name not in only:
            continue
        print("\n=== %s (%s, budget %d)" % (name, mname, budget))
        try:
            R.reset_scene()
            root = fn()
            st = qa_prop(root, budget)
            st["module"] = mname
            st["parts_list"] = [o.name for o in R.mesh_parts(root)]
            st["hierarchy"] = [o.name + " <- " + (o.parent.name if o.parent else "-")
                               for o in R.mesh_parts(root)]
            R.export_fbx(root, os.path.join(R.FBX_DIR, name + ".fbx"))
            if not no_preview:
                R.render_preview(root, os.path.join(R.PREVIEW_DIR, name + ".png"))
            manifest[name] = st
            print("   tris %d/%d  parts %d  dims %s  slots %s"
                  % (st["tris"], budget, st["parts"], st["dims"], ",".join(st["slots"])))
            print("   part tris: %s" % st["part_tris"])
            print("   lm overlap %d cells, coverage %s, UV0 %s"
                  % (st["overlap_cells"], st["lm_coverage"], st["uv0"]))
            if st["issues"]:
                print("   ISSUES: " + "; ".join(st["issues"]))
        except Exception:
            failed.append(name)
            print("   FAILED:\n" + traceback.format_exc())

        with open(MANIFEST, "w") as fh:
            json.dump(manifest, fh, indent=1, sort_keys=True)

    print("\n=== done: %d props, %d failed %s" % (len(manifest), len(failed), failed))

    # drop previews whose prop no longer exists (renamed/removed)
    keep = {n + ".png" for n in manifest} | {"_contact_sheet.png"}
    for fn in os.listdir(R.PREVIEW_DIR):
        if fn.endswith(".png") and fn not in keep:
            os.remove(os.path.join(R.PREVIEW_DIR, fn))
            print("   pruned stale preview " + fn)


if __name__ == "__main__":
    main()

