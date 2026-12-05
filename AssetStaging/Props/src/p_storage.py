"""Storage / architecture props: steel almirah, interior door, window."""

import math

from rid_core import Part, new_root

S = "M_Steel"
AL = "M_Aluminium"
GR = "M_PaintedSteel_Grey"
GN = "M_PaintedSteel_Green"
TE = "M_Teak"
PL = "M_Plywood"
PA = "M_Paper"
RU = "M_Rubber_Black"
BR = "M_Brass"
PW = "M_PlasticWhite"
PB = "M_PlasticBeige"
GL = "M_Glass"
CW = "M_Ceramic_White"


# ---------------------------------------------------------------------------
def steel_almirah():
    """2-door painted steel almirah. Interior 0.90 x 0.55 x 1.70 m.

    Doors are separate objects hinged on their outer vertical edges (pivot
    at x = +/-0.475) so they can swing open for the hiding mechanic.
    """
    W, D = 0.95, 0.60
    H = 1.86                      # shell height (no crown)
    T = 0.025                     # side wall
    zf = 0.060                    # interior floor
    zi = zf + 1.70                # interior ceiling
    yb = 0.280                    # back panel inner face
    yf = -0.280                   # front opening plane (doors to -0.30)

    root = new_root("Steel_Almirah")

    body = Part("Almirah_Body", root, bevel=0.005, bevel_segments=2)
    body.boxmm((-W * 0.5, yb, 0.0), (W * 0.5, yb + 0.020, H), GR)          # back
    body.boxmm((-W * 0.5, yb, 0.0), (-W * 0.5 + T, yf, H), GR)             # left
    body.boxmm((W * 0.5 - T, yb, 0.0), (W * 0.5, yf, H), GR)               # right
    body.boxmm((-W * 0.5, yb, 0.0), (W * 0.5, yf, zf), GR)                 # floor
    body.boxmm((-W * 0.5, yb, zi), (W * 0.5, yf, H), GR)                   # ceiling
    body.boxmm((-W * 0.5 - 0.006, yb + 0.02, H), (W * 0.5 + 0.006, yf + 0.01, H + 0.035), GR)
    for z in (0.60, 1.18):                                                 # shelves
        body.boxmm((-W * 0.5 + T, yb, z), (W * 0.5 - T, yf + 0.010, z + 0.014), GR)
    body.boxmm((-W * 0.5 + 0.004, yf - 0.004, 0.0), (-W * 0.5 + T, yf, H), GN)
    body.boxmm((W * 0.5 - T, yf - 0.004, 0.0), (W * 0.5 - 0.004, yf, H), GN)
    body.boxmm((-W * 0.5 + T, yf - 0.004, zf - 0.02), (W * 0.5 - T, yf, zf), GN)
    body.build()

    for sx, tag in ((-1.0, "L"), (1.0, "R")):
        x0 = sx * 0.475
        x1 = sx * 0.025
        door = Part("Almirah_Door_" + tag, root, bevel=0.004, bevel_segments=2,
                    pivot=(x0, -0.290, 0.0))
        door.boxmm((min(x0, x1), -0.302, zf), (max(x0, x1), -0.282, zi), GR)
        # pressed panel + edge frame read
        door.boxmm((min(x0, x1) + 0.030, -0.308, zf + 0.045),
                   (max(x0, x1) - 0.030, -0.302, zi - 0.045), GR)
        hx = sx * 0.070
        door.boxmm((hx - 0.012, -0.330, 1.010), (hx + 0.012, -0.302, 1.130), S)
        door.boxmm((hx - 0.012, -0.330, 1.010), (hx - 0.045 * sx, -0.315, 1.030), S)
        for z in (0.30, 0.98, 1.66):                                       # hinges
            door.boxmm((x0 - 0.004 * sx, -0.302, z), (x0 + 0.004 * sx, -0.286, z + 0.075), S)
        door.build()

    lock = Part("Almirah_Hasp", root, bevel=0.002, bevel_segments=1)
    lock.boxmm((-0.055, -0.312, 1.045), (0.055, -0.302, 1.095), BR)
    lock.cyl((0.0, -0.322, 1.070), 0.012, 0.024, BR, seg=10, axis="Y")
    lock.boxmm((-0.012, -0.340, 1.048), (0.012, -0.312, 1.056), BR)
    lock.build()
    return root


# ---------------------------------------------------------------------------
def interior_door():
    """0.90 x 2.10 m plywood flush door, teak frame, lever handle + kundi."""
    W, H = 0.90, 2.10
    root = new_root("Interior_Door")

    fr = Part("Door_Frame", root, bevel=0.004, bevel_segments=2)
    for sx in (-1.0, 1.0):
        fr.boxmm((sx * 0.50, -0.045, 0.0), (sx * 0.45, 0.045, H + 0.05), TE)
        fr.boxmm((sx * 0.53, -0.055, 0.0), (sx * 0.47, 0.055, H + 0.06), TE)
    fr.boxmm((-0.53, -0.055, H + 0.005), (0.53, 0.055, H + 0.06), TE)
    fr.build()

    leaf = Part("Door_Leaf", root, bevel=0.0035, bevel_segments=1,
                pivot=(-0.45, 0.0, 0.0))
    leaf.boxmm((-0.45, -0.020, 0.012), (0.45, 0.020, H), PL)
    # lever handles both faces
    for sy in (-1.0, 1.0):
        leaf.cyl((0.375, sy * 0.020, 1.02), 0.026, 0.014, S, seg=12, axis="Y")
        leaf.boxmm((0.375, sy * 0.034, 1.010), (0.455, sy * 0.014, 1.030), S)
    # kundi: sliding bolt on the inner face
    leaf.boxmm((0.250, 0.020, 1.230), (0.380, 0.045, 1.270), S)
    leaf.boxmm((0.230, 0.026, 1.238), (0.470, 0.040, 1.262), S)
    leaf.boxmm((0.225, 0.020, 1.226), (0.250, 0.045, 1.274), S)
    leaf.cyl((0.400, 0.052, 1.250), 0.010, 0.018, S, seg=8, axis="Y")
    leaf.boxmm((0.428, 0.020, 1.170), (0.458, 0.036, 1.290), BR)
    for z in (0.26, 1.84):
        leaf.boxmm((-0.452, -0.020, z), (-0.418, 0.020, z + 0.115), S)
    leaf.build()
    return root


# ---------------------------------------------------------------------------
def indian_window():
    """1.20 x 1.15 m window: teak frame, fixed glass, steel grille + sill."""
    W, H = 1.20, 1.15
    root = new_root("Window")

    fr = Part("Window_Frame", root, bevel=0.004, bevel_segments=2)
    for sx in (-1.0, 1.0):
        fr.boxmm((sx * W * 0.5, -0.075, 0.0), (sx * (W * 0.5 - 0.055), 0.075, H), TE)
    fr.boxmm((-W * 0.5, -0.075, H - 0.055), (W * 0.5, 0.075, H), TE)
    fr.boxmm((-W * 0.5, -0.075, 0.0), (W * 0.5, 0.075, 0.060), TE)
    fr.boxmm((-W * 0.5 - 0.040, -0.115, 0.0), (W * 0.5 + 0.040, -0.075, 0.045), TE)
    fr.build()

    gl = Part("Window_Glass", root, bevel=0.0)
    gl.boxmm((-W * 0.5 + 0.05, -0.006, 0.055), (W * 0.5 - 0.05, 0.006, H - 0.05), GL)
    gl.build()

    gr = Part("Window_Grille", root, bevel=0.002, bevel_segments=1)
    for i in range(4):
        x = -0.45 + i * 0.30
        gr.boxmm((x - 0.010, -0.052, 0.06), (x + 0.010, -0.032, H - 0.055), S)
    for j in range(3):
        z = 0.20 + j * 0.37
        gr.boxmm((-W * 0.5 + 0.055, -0.052, z - 0.010), (W * 0.5 - 0.055, -0.032, z + 0.010), S)
    gr.build()
    return root


# ---------------------------------------------------------------------------
PROPS = {
    "Steel_Almirah": (steel_almirah, 4000),
    "Interior_Door": (interior_door, 2000),
    "Window": (indian_window, 2000),
}

