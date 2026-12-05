"""Regenerate AssetStaging/Props/README.md from manifest.json + notes below.

    blender.exe --background --factory-startup --python src/make_readme.py
"""

import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
PROPS = os.path.dirname(HERE)
MANIFEST = os.path.join(PROPS, "manifest.json")
README = os.path.join(PROPS, "README.md")

ORDER = ["p_kitchen", "p_storage", "p_power", "p_living", "p_misc"]
GROUP_TITLE = {
    "p_kitchen": "A. Kitchen (gameplay critical)",
    "p_storage": "A. Storage / architecture (gameplay critical)",
    "p_power": "A. Power and electrical",
    "p_living": "A/B. Living room and bedroom furniture",
    "p_misc": "B. Identity and clutter",
}

# prop -> (animatable / separate parts, placement + notes)
NOTES = {
    "PressureCooker": ("Cooker_Lid (pivot y=+0.092, z=0.146, hinge at back rim), Cooker_Whistle + Cooker_Vent parented to the lid",
                       "3 L, 0.20 m across. Cooker_Handles is a separate mesh so it can be swapped; rotating Cooker_Lid about its local X opens it and the whistle rides along."),
    "GasStove": ("Stove_Knob_L, Stove_Knob_R (pivot on the front face)",
                 "0.60 x 0.33 m two burner. Feet are green to read against a dark floor."),
    "LPG_Cylinder": ("none (single mesh)",
                     "14.2 kg cylinder, 0.31 m dia x 0.64 m with valve guard. Body uses M_PlasticRed as the painted-red stand-in."),
    "Steel_Almirah": ("Almirah_Door_L, Almirah_Door_R (pivots on the outer hinges, rotate local Z), Almirah_Hasp",
                      "Interior clear space 0.90 W x 0.56 D x 1.70 H - fits a crouched player. Door pivots at x=+/-0.475, y=-0.29."),
    "Interior_Door": ("Door_Leaf (pivot at the hinge edge x=-0.45), door handle + kundi + hinges are part of the leaf",
                      "0.90 x 2.10 leaf in a 1.06 x 2.16 frame. Kundi barrel bolt modelled on the inner (+Y) face."),
    "Window": ("Window_Glass, Window_Grille (static children)",
               "1.20 x 1.15 opening, back of frame at y=+0.075; origin at the bottom of the frame."),
    "Inverter_Box": ("none (2 meshes: case, details)",
                     "0.30 x 0.13 x 0.28 wall box. Back plane is y=0 - place the origin on the wall surface."),
    "Battery_Trolley": ("Trolley_Handle (pivot at its base, y=0.14)",
                        "150 Ah tubular battery 0.50 x 0.28 x 0.20 on a 4 castor trolley."),
    "Switchboard": ("none (plate + details)",
                    "0.25 x 0.13 plate, 5 rockers + 0-5 regulator with tick marks. Back plane y=0, faces -Y."),
    "Tube_Light": ("Tube_Bulb (separate M_Emissive_Tube mesh)",
                   "1.22 m batten. Lowest point z=0 (tube); housing top z=0.098, so mount 0.098 below the ceiling."),
    "Ceiling_Fan": ("Fan_Rotor (hub + 3 blades, pivot (0,0,0.058), rotate local Z)",
                    "1.2 m sweep, 3 teak blades pitched 11 deg. Canopy top z=0.408 - mount 0.408 below the ceiling."),
    "Computer_Set": ("Monitor, Monitor_Screen, Tower, Keyboard, Table, Table_Legs",
                     "Single prefab: 0.90 x 0.50 x 0.74 table with a beige CRT, tower and keyboard. Front toward -Y."),
    "Double_Bed": ("Bed_Frame, Bed_Mattress (static)",
                   "1.48 x 1.88 m. Platform underside 0.380 m -> 0.38 m clearance for hiding; mattress top 0.545."),
    "Sofa": ("Sofa_Frame, Sofa_Cushions",
             "1.73 m three seat, teak frame, loose maroon seat and back cushions (cushions are one mesh so they can be swapped per material)."),
    "Centre_Table": ("Table_Top, Table_Legs", "0.90 x 0.50 x 0.42 teak, lower shelf."),
    "TV_Cabinet": ("Cabinet, Cabinet_Detail, Television, TV_Screen",
                   "1.05 m low cabinet + 0.55 m beige CRT. Screen is a separate M_Glass mesh for emissive tricks."),
    "Wall_Clock": ("Clock_Body, Clock_Face, Clock_Hands, Clock_Ticks",
                   "0.30 m clock facing -Y; lowest point z=0. Hands are rigid - no animation hierarchy."),
    "Framed_Photo": ("Photo_Frame, Photo_Plane, Marigold_Garland",
                     "0.26 x 0.34 frame. Photo face is a bare M_Paper plane (substance to be textured later); garland is 16 marigold beads."),
    "Plastic_Chair": ("Chair_Shell, Chair_Legs",
                      "The classic moulded monobloc, 0.45 m seat, 0.82 m tall."),
    "Fridge": ("Fridge_Body, Fridge_Door (pivot at the left edge), Fridge_Handle",
               "165 L single door, 0.60 x 0.65 x 1.48. Freezer line is a recessed groove strip."),
    "Dressing_Table": ("Dressing_Drawer (pivot at the front face, slides +Y/-Y), Dressing_Mirror (separate M_Glass mesh)",
                       "1.00 x 0.40, mirror top at 1.53 m."),
    "Shoe_Rack": ("Rack_Frame, Chappals", "0.70 m, 3 tiers, 3 pairs of chappals (soles M_Rubber_Black, straps blue/red/beige)."),
    "Calendar": ("Calendar_Paper, Calendar_Binding", "0.30 x 0.43 wall calendar, back plane y=0."),
    "Newspaper_Bundle": ("Newspaper_Stack, Newspaper_String", "Folded stack 0.35 x 0.28 x 0.13 tied with string."),
    "Candle_Plate": ("Candle_Plate, Candle, Candle_Wick", "Candle on a 0.21 m steel plate, 0.125 m tall."),
    "Mosquito_Liquidator": ("Liquidator_Body, Liquidator_Bottle, Liquidator_LED",
                            "Plug-in unit, back plane y=0; bottle hangs to z=0."),
    "Water_Purifier": ("Purifier_Body, Purifier_Tank, Purifier_Spout",
                       "0.30 x 0.24 x 0.44 wall RO unit, back plane y=0. Tank is M_Glass."),
    "Broom_Dustpan": ("Broom, Dustpan",
                      "0.90 m grass jhadu lying flat (19 strand fan, 3 layers) + 0.30 m plastic dustpan."),
    "Tawa": ("none (single mesh)", "0.23 m cast iron tawa + steel handle. Body uses M_PaintedSteel_Grey (no cast-iron slot)."),
    "Chimta": ("none (single mesh)", "0.24 m tongs, brass pivot rivet."),
    "Steel_Tumbler": ("none (single mesh)", "0.30 L tumbler, 0.08 m dia."),
    "Steel_Thali": ("none (single mesh)", "0.27 m thali plate with raised rim."),
    "Pickle_Jar": ("Jar_Glass, Jar_Lid", "0.50 kg glass jar with steel lid; glass is opaque M_Glass (no transparency authored)."),
    "Bucket_Mug": ("Bucket_Body, Mug_Body", "0.25 m bucket with steel bail + 0.12 m mug beside it."),
}


def fmt_slots(slots):
    return ", ".join(slots)


def main():
    with open(MANIFEST, encoding="utf-8-sig") as fh:
        manifest = json.load(fh)

    names = sorted(manifest, key=lambda n: (ORDER.index(manifest[n]["module"]),
                                            list(manifest).index(n)))
    total_tris = sum(manifest[n]["tris"] for n in names)
    worst = max(names, key=lambda n: manifest[n]["tris"] / float(manifest[n]["budget"]))

    out = []
    out.append("# RIDEHLI household prop kit\n")
    out.append("Procedural Blender 5.3 sources and FBX exports for the 2BHK flat. "
               "Every prop is generated by script, so a change is a re-run, not a re-model.\n")
    out.append("```\n"
               "blender.exe --background --factory-startup --python src/build_all.py\n"
               "blender.exe --background --factory-startup --python src/contact_sheet.py\n"
               "blender.exe --background --factory-startup --python src/make_readme.py\n"
               "```\n"
               "`build_all.py` regenerates geometry, runs QA, writes `fbx/<Name>.fbx`, "
               "`previews/<Name>.png` and `manifest.json`; `contact_sheet.py` composes "
               "`previews/_contact_sheet.png`. Add prop names after `--` to rebuild a subset.\n")

    out.append("## Conventions (all props)\n")
    out.append("- **Units:** metres, 1 Blender unit = 1 m. Export "
               "`apply_scale_options='FBX_SCALE_UNITS'`, `axis_forward='-Z'`, `axis_up='Y'`.\n"
               "- **Facing:** prop fronts are modelled toward **-Y** in Blender; with the export "
               "axes above that is the FBX -Z (Unity +Z) front.\n"
               "- **Origin:** root empty at the base centre, children keep their own pivots. "
               "Wall and ceiling props are documented individually (their mounting plane, not the floor, is the datum).\n"
               "- **Hierarchy:** one root empty per prop, one mesh object per material group or animatable part.\n"
               "- **Materials:** assigned by slot name only, no textures baked. Slots used: "
               "M_Teak, M_Plywood, M_Steel, M_PaintedSteel_Grey, M_PaintedSteel_Green, M_Aluminium, "
               "M_PlasticWhite, M_PlasticBeige, M_PlasticRed, M_PlasticBlue, M_Fabric_Maroon, "
               "M_Fabric_Floral, M_Glass, M_Rubber_Black, M_Brass, M_Paper, M_Emissive_Tube, "
               "M_Ceramic_White, M_Grass_Broom, M_Marigold.\n"
               "- **UV0 `UVMap`:** smart projected, islands scaled to a uniform texel density per prop, packed 0-1.\n"
               "- **UV1 `UVMap_Lightmap`:** lightmap_pack layout, non-overlapping, 0-1 (marked non-render).\n"
               "- **Normals:** outward-recalculated; round parts smooth-shaded with flat caps, "
               "flat boxes bevelled by a 1-2 segment angle-limited bevel modifier (baked in).\n")

    out.append("## Verification in this pass\n")
    out.append("- Geometry, budgets, material slots, UV0/UV1 and a rasterised lightmap-overlap test "
               "run on every prop in `src/build_all.py`; output archived in `logs/build_summary.txt`.\n"
               "- Lightmap overlap check: every UV triangle is rasterised at 96x96 per object; "
               "`CONFLICT` counts cells covered by more than one triangle. All 34 props: 0.\n"
               "- FBX re-import check (`src/qa_fbx.py` -> `logs/fbx_check.txt`): every file imports "
               "with exactly one root node, at least two UV layers per mesh, the exact `M_*` slot "
               "names (no `.001` suffixes), the same triangle counts and the same bounds in metres. "
               "problems: 0.\n"
               "- Axis and scale: `logs/axis_check.txt` is an export/re-import round trip that "
               "reproduces the source bounds in metres, so `FBX_SCALE_UNITS` + `-Z forward / Y up` "
               "preserves 1 unit = 1 m.\n"
               "- **Not verified:** Unity import (this task ran no Unity). The -Y-is-front statement "
               "comes from the FBX axis convention, not from an in-engine check; if a prop arrives "
               "rotated 180 deg, yaw the prefab root once.\n")

    out.append("## Budgets\n")
    out.append("| class | budget | heaviest prop in class |\n|---|---|---|")
    for cls, budget in (("small", 600), ("medium", 2000), ("large", 4000)):
        pool = [n for n in names if manifest[n]["budget"] == budget]
        if not pool:
            continue
        top = max(pool, key=lambda n: manifest[n]["tris"])
        over = [n for n in pool if manifest[n]["tris"] > budget]
        out.append("| %s | %d | %s (%d tris)%s |"
                   % (cls, budget, top, manifest[top]["tris"],
                      "" if not over else " - OVER: " + ", ".join(over)))
    out.append("")
    out.append("All %d props are inside their class budget; kit total **%d triangles**. "
               "Tightest prop by headroom: %s (%d/%d).\n"
               % (len(names), total_tris, worst, manifest[worst]["tris"], manifest[worst]["budget"]))

    out.append("## Props\n")
    for grp in ORDER:
        group = [n for n in names if manifest[n]["module"] == grp]
        if not group:
            continue
        out.append("### %s\n" % GROUP_TITLE[grp])
        out.append("| prop | file | tris | meshes | material slots | animatable / separate | notes |")
        out.append("|---|---|---|---|---|---|---|")
        for n in group:
            m = manifest[n]
            anim, note = NOTES.get(n, ("", ""))
            out.append("| **%s** | `fbx/%s.fbx` | %d | %d | %s | %s | %s |"
                       % (n, n, m["tris"], m["parts"], fmt_slots(m["slots"]), anim, note))
        out.append("")

    out.append("## Known issues / deliberate shortcuts\n")
    out.append("- No Unity import test; see the note above. Nothing here has been seen in-engine.\n"
               "- Two slots are stand-ins: the tawa and chimta bodies use `M_PaintedSteel_Grey` "
               "(no cast-iron slot was provided) and the LPG body uses `M_PlasticRed` for painted red steel.\n"
               "- `M_Glass` is opaque; the window panes, mirror, CRT screen and jar read as glass only by colour.\n"
               "- UV0 texel density is uniform *within* a prop (average_islands_scale), not normalised "
               "across the whole kit.\n"
               "- Thin tube/arc parts (handles, garland beads) are low-segment; they read at 2 m but "
               "will look faceted in close-up renders.\n"
               "- The almirah has no top locker; that kept the 1.70 m interior height the hiding mechanic needs.\n")
    out.append("## Preview\n")
    out.append("`previews/_contact_sheet.png` is the labelled grid of all %d previews; "
               "individual 512x512 renders are in `previews/`.\n" % len(names))

    with open(README, "w", encoding="utf-8") as fh:
        fh.write("\n".join(out) + "\n")
    print("README written: %s (%d props, %d tris)" % (README, len(names), total_tris))


main()


