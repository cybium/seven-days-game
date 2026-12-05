"""Power / electrical props: inverter, battery trolley, switchboard,
tube light, ceiling fan.

Wall and ceiling props are modelled with their mounting plane on y=0 (walls)
or the lowest point on z=0 (ceiling fittings); see README for mount offsets.
"""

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
EM = "M_Emissive_Tube"


# ---------------------------------------------------------------------------
def inverter_box():
    """Wall-mount home UPS, 0.30 x 0.13 x 0.28 m. Back plane at y=0."""
    root = new_root("Inverter_Box")
    b = Part("Inverter_Body", root, bevel=0.004, bevel_segments=1)
    b.boxmm((-0.150, -0.130, 0.0), (0.150, 0.0, 0.280), GR)          # case
    b.boxmm((-0.142, -0.140, 0.020), (0.142, -0.128, 0.262), GR)     # bezel
    b.boxmm((-0.100, -0.146, 0.170), (0.048, -0.138, 0.222), RU)     # display
    b.build()

    det = Part("Inverter_Detail", root, bevel=0.0)
    det.boxmm((0.070, -0.148, 0.190), (0.112, -0.138, 0.205), GN)    # power rocker
    for i in range(3):                                              # LEDs
        det.cyl((-0.128 + i * 0.026, -0.148, 0.150), 0.005, 0.010, GN if i == 0 else BR,
                seg=6, axis="Y")
    for i in range(4):                                              # vents
        det.boxmm((-0.120, -0.146, 0.060 + i * 0.018), (0.120, -0.136, 0.068 + i * 0.018), RU)
    for sx in (-1.0, 1.0):                                          # wall tabs
        det.boxmm((sx * 0.120, 0.0, 0.240), (sx * 0.150, 0.006, 0.272), GR)
    det.build()
    return root


# ---------------------------------------------------------------------------
def battery_trolley():
    """150 Ah tubular battery (0.50 x 0.28 x 0.20 m) on a steel trolley."""
    root = new_root("Battery_Trolley")

    tr = Part("Trolley_Frame", root, bevel=0.003, bevel_segments=1)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            tr.boxmm((sx * 0.240 - 0.010, sy * 0.145 - 0.010, 0.045),
                     (sx * 0.240 + 0.010, sy * 0.145 + 0.010, 0.062), S)
            tr.cyl((sx * 0.240, sy * 0.145, 0.030), 0.026, 0.018, RU, seg=12, axis="X")
        tr.boxmm((sx * 0.240 - 0.010, -0.155, 0.062), (sx * 0.240 + 0.010, 0.155, 0.072), S)
    tr.boxmm((-0.250, -0.155, 0.062), (0.250, -0.145, 0.072), S)
    tr.boxmm((-0.250, 0.145, 0.062), (0.250, 0.155, 0.072), S)
    tr.build()

    bat = Part("Battery_Case", root, bevel=0.006, bevel_segments=1)
    bat.boxmm((-0.100, -0.140, 0.072), (0.100, 0.140, 0.470), GR)     # case
    bat.boxmm((-0.104, -0.144, 0.470), (0.104, 0.144, 0.500), RU)     # lid
    for i in range(3):                                              # vent caps
        bat.cyl((-0.060 + i * 0.060, 0.0, 0.506), 0.018, 0.014, RU, seg=10)
    bat.cyl((-0.060, -0.070, 0.516), 0.014, 0.030, BR, seg=10)       # terminals
    bat.cyl((0.060, -0.070, 0.516), 0.014, 0.030, BR, seg=10)
    bat.build()

    h = Part("Trolley_Handle", root, bevel=0.003, bevel_segments=1, pivot=(0.0, 0.140, 0.0))
    for sx in (-1.0, 1.0):
        h.boxmm((sx * 0.230 - 0.010, 0.140, 0.062), (sx * 0.230 + 0.010, 0.160, 0.640), S)
    h.boxmm((-0.240, 0.140, 0.620), (0.240, 0.162, 0.645), S)
    h.build()
    return root


# ---------------------------------------------------------------------------
def switchboard():
    """0.25 x 0.13 m modular switchboard: 5 rockers + 0-5 fan regulator."""
    root = new_root("Switchboard")
    pl = Part("Switchboard_Plate", root, bevel=0.003, bevel_segments=2)
    pl.boxmm((-0.125, -0.012, 0.0), (0.125, 0.0, 0.130), PW)
    pl.build()

    d = Part("Switchboard_Detail", root, bevel=0.0)
    for i in range(5):                                              # rockers
        x = -0.115 + i * 0.034
        d.boxmm((x, -0.020, 0.070), (x + 0.024, -0.012, 0.106), PW)
        d.boxmm((x + 0.002, -0.023, 0.074), (x + 0.022, -0.020, 0.102), PW)
    # fan regulator dial, right hand side
    d.cyl((-0.075, -0.010, 0.048), 0.038, 0.010, PW, seg=16, axis="Y")
    d.cyl((-0.075, -0.020, 0.048), 0.016, 0.016, PW, seg=10, axis="Y")
    d.boxmm((-0.078, -0.028, 0.042), (-0.072, -0.020, 0.062), PW)   # knob pointer
    for i in range(6):                                              # 0-5 ticks
        a = math.radians(-150.0 + i * 60.0)
        d.boxmm((-0.075 + math.cos(a) * 0.044 - 0.003,
                 -0.014, 0.048 + math.sin(a) * 0.040 - 0.003),
                (-0.075 + math.cos(a) * 0.044 + 0.003,
                 -0.012, 0.048 + math.sin(a) * 0.040 + 0.003), GR)
    d.build()
    return root


# ---------------------------------------------------------------------------
def tube_light():
    """1.22 m batten tube light, emissive tube is a separate object."""
    root = new_root("Tube_Light")
    b = Part("Tube_Housing", root, bevel=0.004, bevel_segments=1)
    b.boxmm((-0.610, -0.037, 0.056), (0.610, 0.037, 0.098), PW)
    b.boxmm((-0.610, -0.030, 0.040), (0.610, 0.030, 0.058), PW)
    for sx in (-1.0, 1.0):
        b.boxmm((sx * 0.610 - 0.014, -0.034, 0.038), (sx * 0.610 + 0.014, 0.034, 0.100), PW)
    b.cyl((0.520, 0.0, 0.070), 0.014, 0.038, PW, seg=8, axis="X")   # starter
    b.build()

    t = Part("Tube_Bulb", root, bevel=0.0, pivot=(0.0, 0.0, 0.0))
    t.cyl((0.0, 0.0, 0.024), 0.0175, 1.150, EM, seg=12, axis="X")
    t.build()

    h = Part("Tube_Holders", root, bevel=0.002, bevel_segments=1)
    for sx in (-0.575, 0.575):
        h.boxmm((sx - 0.012, -0.024, 0.004), (sx + 0.012, 0.024, 0.048), PW)
    h.build()
    return root


# ---------------------------------------------------------------------------
def ceiling_fan():
    """1.2 m sweep, 3 blades; rotor (hub + blades) is a separate object."""
    root = new_root("Ceiling_Fan")
    DZ = -0.038                     # lowest point (bottom cover) to z = 0

    st = Part("Fan_Static", root, bevel=0.0, dz=DZ)
    st.revolve([(0.000, 0.240), (0.055, 0.232), (0.070, 0.218), (0.030, 0.212),
                (0.030, 0.400), (0.075, 0.410), (0.086, 0.428), (0.086, 0.442),
                (0.000, 0.446)], GR, seg=16)                       # downrod + canopy
    st.build()

    mot = Part("Fan_Motor", root, bevel=0.0, dz=DZ)
    mot.revolve([(0.000, 0.200), (0.070, 0.198), (0.100, 0.186), (0.104, 0.150),
                 (0.100, 0.116), (0.072, 0.104), (0.000, 0.102)], GR, seg=16)
    mot.build()

    rot = Part("Fan_Rotor", root, bevel=0.0, pivot=(0.0, 0.0, 0.096), dz=DZ)
    rot.revolve([(0.000, 0.088), (0.052, 0.090), (0.062, 0.100), (0.052, 0.110),
                 (0.000, 0.112)], GR, seg=14)                      # hub
    for k in range(3):
        a = math.radians(90.0 + 120.0 * k)
        rot.boxrt((math.cos(a) * 0.235, math.sin(a) * 0.235, 0.070),
                  (0.300, 0.125, 0.008), a, math.radians(11.0), TE)
        rot.boxr((math.cos(a) * 0.100, math.sin(a) * 0.100, 0.082),
                 (0.055, 0.070, 0.014), a, TE)                     # blade iron
    rot.build()

    cap = Part("Fan_Bottom_Cover", root, bevel=0.0, dz=DZ)
    cap.revolve([(0.000, 0.062), (0.050, 0.060), (0.068, 0.050), (0.060, 0.040),
                 (0.000, 0.038)], GR, seg=16)
    cap.build()
    return root


# ---------------------------------------------------------------------------
PROPS = {
    "Inverter_Box": (inverter_box, 600),
    "Battery_Trolley": (battery_trolley, 2000),
    "Switchboard": (switchboard, 600),
    "Tube_Light": (tube_light, 600),
    "Ceiling_Fan": (ceiling_fan, 2000),
}

