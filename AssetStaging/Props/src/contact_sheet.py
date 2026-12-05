"""Compose AssetStaging/Props/previews/_contact_sheet.png from the previews.

    blender.exe --background --factory-startup --python src/contact_sheet.py

Places every 512x512 preview on a labelled tile in one orthographic render so
the whole kit can be judged side by side.
"""

import bpy
import json
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import rid_core as R

COLS = 5
TILE_PX = 208
SPACING = 1.0
OUT = os.path.join(R.PREVIEW_DIR, "_contact_sheet.png")

MODULE_ORDER = {"p_kitchen": 0, "p_storage": 1, "p_power": 2, "p_living": 3, "p_misc": 4}


def quad(name, x, y, size, image=None):
    me = bpy.data.meshes.new(name)
    h = size * 0.5
    me.from_pydata([(x - h, y - h, 0), (x + h, y - h, 0), (x + h, y + h, 0), (x - h, y + h, 0)],
                   [], [(0, 1, 2, 3)])
    uv = me.uv_layers.new(name="UVMap")
    for i, co in enumerate([(0, 0), (1, 0), (1, 1), (0, 1)]):
        uv.data[i].uv = co
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    if image is not None:
        mat = bpy.data.materials.new("TILE_" + name)
        mat.use_nodes = True
        nt = mat.node_tree
        nt.nodes.clear()
        out = nt.nodes.new("ShaderNodeOutputMaterial")
        emi = nt.nodes.new("ShaderNodeEmission")
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = image
        nt.links.new(tex.outputs["Color"], emi.inputs["Color"])
        nt.links.new(emi.outputs["Emission"], out.inputs["Surface"])
        me.materials.append(mat)
    return ob


def main():
    with open(os.path.join(R.PROPS, "manifest.json"), encoding="utf-8-sig") as fh:
        manifest = json.load(fh)
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = [a for a in argv if not a.startswith("--")]
    names = [n for n in manifest if os.path.exists(os.path.join(R.PREVIEW_DIR, n + ".png"))]
    if only:
        names = [n for n in names if n in only]
    names.sort(key=lambda n: (MODULE_ORDER.get(manifest[n].get("module"), 9), n))
    if not names:
        print("no previews to sheet")
        return

    cols = COLS if len(names) > 12 else 4
    out_path = OUT if not only else os.path.join(R.LOG_DIR, "_review_sheet.png")

    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob, do_unlink=True)

    scn = bpy.context.scene
    scn.render.engine = "BLENDER_EEVEE"
    scn.view_settings.view_transform = "Standard"
    try:
        scn.eevee.taa_render_samples = 8
    except AttributeError:
        pass

    rows = math.ceil(len(names) / cols)
    width = cols * SPACING
    height = rows * SPACING * 1.02
    for i, name in enumerate(names):
        col = i % cols
        row = i // cols
        x = (col - (cols - 1) * 0.5) * SPACING
        y = ((rows - 1) * 0.5 - row) * SPACING * 1.02
        img = bpy.data.images.load(os.path.join(R.PREVIEW_DIR, name + ".png"))
        print("TILE %02d %-22s x=%+.3f y=%+.3f img=%s %s" % (i, name, x, y, img.name, img.size[:]))
        quad("T_%02d" % i, x, y + 0.04, 0.90, img)

        cu = bpy.data.curves.new("LBL_%02d" % i, type="FONT")
        cu.body = name
        cu.size = 0.115
        cu.align_x = "CENTER"
        cu.align_y = "CENTER"
        tob = bpy.data.objects.new("LBL_%02d" % i, cu)
        scn.collection.objects.link(tob)
        tob.location = (x, y - 0.44, 0.01)
        mat = bpy.data.materials.get("LBL_MAT")
        if mat is None:
            mat = bpy.data.materials.new("LBL_MAT")
            mat.use_nodes = True
            nt = mat.node_tree
            nt.nodes.clear()
            out = nt.nodes.new("ShaderNodeOutputMaterial")
            emi = nt.nodes.new("ShaderNodeEmission")
            emi.inputs["Color"].default_value = (0.02, 0.02, 0.02, 1)
            nt.links.new(emi.outputs["Emission"], out.inputs["Surface"])
        cu.materials.append(mat)

    world = bpy.data.worlds.new("SheetWorld")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.30, 0.30, 0.31, 1)
    scn.world = world

    cam_data = bpy.data.cameras.new("SheetCam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = width
    cam = bpy.data.objects.new("SheetCam", cam_data)
    scn.collection.objects.link(cam)
    cam.location = (0, 0, 6)
    scn.camera = cam

    scn.render.resolution_x = cols * TILE_PX
    scn.render.resolution_y = int(rows * SPACING * 1.02 * TILE_PX)
    scn.render.resolution_percentage = 100
    scn.render.film_transparent = False
    scn.render.image_settings.file_format = "PNG"
    scn.render.filepath = out_path
    bpy.ops.render.render(write_still=True)
    print("contact sheet: %s (%dx%d, %d props)"
          % (out_path, scn.render.resolution_x, scn.render.resolution_y, len(names)))


main()









