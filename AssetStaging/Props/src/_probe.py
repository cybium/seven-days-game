# Capability probe: headless UV ops + render engine + fbx export flags in Blender 5.3
import bpy, sys, os, math
from mathutils import Vector

out = r"C:\Users\Cybium\Desktop\Game\SevenDays\AssetStaging\Props\logs"
os.makedirs(out, exist_ok=True)

for ob in list(bpy.data.objects):
    bpy.data.objects.remove(ob, do_unlink=True)

print("PROBE blender", bpy.app.version_string)

# --- clear scene & build a beveled cube
bpy.ops.mesh.primitive_cube_add(size=0.5)
ob = bpy.context.active_object
ob.name = "ProbeCube"
m = ob.modifiers.new("bev", 'BEVEL')
m.width = 0.02
m.segments = 2
bpy.context.view_layer.objects.active = ob
bpy.ops.object.modifier_apply(modifier=m.name)
print("PROBE cube tris", sum(len(p.vertices) - 2 for p in ob.data.polygons))

# --- uv ops headless?
try:
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(island_margin=0.02, scale_to_bounds=False)
    print("PROBE smart_project OK")
    bpy.ops.uv.average_islands_scale()
    print("PROBE average_islands_scale OK")
    bpy.ops.object.mode_set(mode='OBJECT')
except Exception as e:
    print("PROBE smart_project FAIL", repr(e))

try:
    ob.data.uv_layers.new(name="UVMap_Lightmap")
    ob.data.uv_layers.active_index = 1
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.select_all(action='SELECT')
    bpy.ops.uv.lightmap_pack(PREF_CONTEXT='ALL_FACES', PREF_MARGIN_DIV=0.2)
    bpy.ops.object.mode_set(mode='OBJECT')
    print("PROBE lightmap_pack OK", [l.name for l in ob.data.uv_layers])
    uv = ob.data.uv_layers['UVMap_Lightmap'].data
    xs = [d.uv.x for d in uv]; ys = [d.uv.y for d in uv]
    print("PROBE lm bounds", round(min(xs),4), round(max(xs),4), round(min(ys),4), round(max(ys),4))
except Exception as e:
    print("PROBE lightmap_pack FAIL", repr(e))

# --- material with slot name
mat = bpy.data.materials.new("M_Steel")
mat.diffuse_color = (0.6, 0.62, 0.65, 1.0)
ob.data.materials.append(mat)

# --- render: try workbench
scn = bpy.context.scene
scn.render.resolution_x = 128
scn.render.resolution_y = 128
scn.render.engine = 'BLENDER_WORKBENCH'
print("PROBE engines", [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items])
bpy.ops.object.camera_add(location=(1, -1, 1))
cam = bpy.context.active_object
scn.camera = cam
scn.render.filepath = os.path.join(out, "probe_workbench.png")
try:
    bpy.ops.render.render(write_still=True)
    print("PROBE workbench render OK", os.path.exists(scn.render.filepath))
except Exception as e:
    print("PROBE workbench render FAIL", repr(e))

# --- fbx export signature check
import inspect
props = bpy.ops.export_scene.fbx.get_rna_type().properties.keys()
print("PROBE fbx props sample", [p for p in props if 'scale' in p or 'axis' in p or 'smooth' in p])
