"""Everyday identity props: fridge, dressing table, shoe rack, calendar,
newspaper bundle, candle, mosquito liquidator, water purifier, broom."""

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
PR = "M_PlasticRed"
PBL = "M_PlasticBlue"
GL = "M_Glass"
CW = "M_Ceramic_White"
GB = "M_Grass_Broom"
MG = "M_Marigold"
FF = "M_Fabric_Floral"


# ---------------------------------------------------------------------------
def fridge():
    """Single door 165 L fridge, 0.60 x 0.65 x 1.48 m, white."""
    root = new_root("Fridge")
    W, D, H = 0.60, 0.65, 1.480

    b = Part("Fridge_Body", root, bevel=0.020, bevel_segments=2)
    b.boxmm((-W * 0.5, -D * 0.5, 0.020), (W * 0.5, D * 0.5 - 0.060, H), PW)
    b.boxmm((-W * 0.5 + 0.030, D * 0.5 - 0.070, 0.060), (W * 0.5 - 0.030, D * 0.5 - 0.020, H - 0.140), GR)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            b.boxmm((sx * (W * 0.5 - 0.055) - 0.022, sy * (D * 0.5 - 0.070) - 0.022, 0.0),
                    (sx * (W * 0.5 - 0.055) + 0.022, sy * (D * 0.5 - 0.070) + 0.022, 0.024), RU)
    b.build()

    d = Part("Fridge_Door", root, bevel=0.020, bevel_segments=2,
             pivot=(-W * 0.5, -D * 0.5, 0.0))
    d.boxmm((-W * 0.5, -D * 0.5 - 0.055, 0.030), (W * 0.5, -D * 0.5, H - 0.020), PW)
    d.boxmm((-W * 0.5 + 0.020, -D * 0.5 - 0.062, H - 0.360), (W * 0.5 - 0.020, -D * 0.5 - 0.055, H - 0.340), GR)
    d.build()

    h = Part("Fridge_Handle", root, bevel=0.004, bevel_segments=1)
    h.boxmm((W * 0.5 - 0.090, -D * 0.5 - 0.085, 0.780), (W * 0.5 - 0.062, -D * 0.5 - 0.060, 1.180), PW)
    h.build()
    return root


# ---------------------------------------------------------------------------
def dressing_table():
    """1.00 x 0.40 m teak dressing table, mirror (M_Glass) separate, 1 drawer."""
    root = new_root("Dressing_Table")
    W, D, H = 1.00, 0.40, 0.760

    tb = Part("Dressing_Table", root, bevel=0.005, bevel_segments=2)
    tb.boxmm((-W * 0.5, -D * 0.5, H - 0.030), (W * 0.5, D * 0.5, H), TE)
    for sx in (-1.0, 1.0):
        tb.boxmm((sx * (W * 0.5 - 0.020) - 0.020, -D * 0.5, 0.0),
                 (sx * (W * 0.5 - 0.020) + 0.020, D * 0.5, H - 0.030), TE)
    tb.boxmm((-W * 0.5, -D * 0.5, H - 0.030), (W * 0.5, -D * 0.5 + 0.020, 0.120), TE)
    tb.boxmm((-W * 0.5 + 0.040, -D * 0.5 + 0.020, 0.340), (W * 0.5 - 0.040, D * 0.5, 0.360), PL)
    tb.boxmm((-W * 0.5 + 0.040, -D * 0.5 + 0.020, 0.120), (W * 0.5 - 0.040, D * 0.5, 0.700), PL)
    for sx in (-1.0, 1.0):                                          # mirror posts
        tb.boxmm((sx * 0.290 - 0.026, D * 0.5 - 0.090, H), (sx * 0.290 + 0.026, D * 0.5 - 0.030, H + 0.760), TE)
    tb.boxmm((-0.330, D * 0.5 - 0.090, H + 0.720), (0.330, D * 0.5 - 0.030, H + 0.770), TE)
    tb.build()

    dr = Part("Dressing_Drawer", root, bevel=0.003, bevel_segments=1,
              pivot=(0.0, -D * 0.5, 0.0))
    dr.boxmm((-W * 0.5 + 0.045, -D * 0.5 - 0.004, 0.560), (W * 0.5 - 0.045, -D * 0.5 + 0.010, 0.700), PL)
    dr.boxmm((-0.070, -D * 0.5 - 0.020, 0.615), (0.070, -D * 0.5 - 0.004, 0.640), BR)
    dr.build()

    mr = Part("Dressing_Mirror", root, bevel=0.002, bevel_segments=1)
    mr.boxmm((-0.290, D * 0.5 - 0.075, H + 0.010), (0.290, D * 0.5 - 0.065, H + 0.715), GL)
    mr.boxmm((-0.310, D * 0.5 - 0.085, H), (0.310, D * 0.5 - 0.060, H + 0.030), TE)
    mr.build()
    return root


# ---------------------------------------------------------------------------
def shoe_rack():
    """0.70 m three tier shoe rack with three pairs of chappals."""
    root = new_root("Shoe_Rack")
    W, D, H = 0.70, 0.28, 0.480

    r = Part("Rack_Frame", root, bevel=0.004, bevel_segments=1)
    for sx in (-1.0, 1.0):
        r.boxmm((sx * (W * 0.5 - 0.018) - 0.018, -D * 0.5, 0.0),
                (sx * (W * 0.5 - 0.018) + 0.018, D * 0.5, H), PL)
    r.boxmm((-W * 0.5, -D * 0.5, H - 0.020), (W * 0.5, D * 0.5, H), PL)
    for z in (0.030, 0.180, 0.330):
        r.boxmm((-W * 0.5 + 0.020, -D * 0.5 + 0.010, z), (W * 0.5 - 0.020, D * 0.5 - 0.010, z + 0.016), PL)
    r.build()

    ch = Part("Chappals", root, bevel=0.004, bevel_segments=1)
    for i, (z, col) in enumerate(((0.046, PBL), (0.196, PR), (0.346, PB))):
        y = -0.060 + i * 0.005
        for sx in (-1.0, 1.0):
            x = sx * 0.105
            ch.boxmm((x - 0.055, y - 0.130, z), (x + 0.055, y + 0.130, z + 0.018), RU)
            ch.boxr((x, y - 0.010, z + 0.036), (0.088, 0.028, 0.030), 0.0, col)
            ch.boxr((x - 0.020, y + 0.070, z + 0.030), (0.030, 0.100, 0.020), 0.0, col)
    ch.build()
    return root


# ---------------------------------------------------------------------------
def calendar():
    """Wall calendar, 0.30 x 0.42 m paper plane, back at y = 0."""
    root = new_root("Calendar")
    c = Part("Calendar_Paper", root, bevel=0.0)
    c.boxmm((-0.150, -0.004, 0.0), (0.150, 0.0, 0.395), PA)
    c.build()
    s = Part("Calendar_Binding", root, bevel=0.002, bevel_segments=1)
    s.boxmm((-0.155, -0.008, 0.375), (0.155, 0.0, 0.405), GR)
    s.boxmm((-0.026, -0.010, 0.405), (0.026, 0.0, 0.430), GR)      # hanger tab
    s.build()
    return root


# ---------------------------------------------------------------------------
def newspaper_bundle():
    """Stack of folded newspapers tied with string."""
    root = new_root("Newspaper_Bundle")
    n = Part("Newspaper_Stack", root, bevel=0.006, bevel_segments=1)
    n.boxmm((-0.170, -0.135, 0.0), (0.170, 0.135, 0.115), PA)
    n.boxmm((-0.165, -0.130, 0.052), (0.165, 0.130, 0.060), PA)
    n.build()
    s = Part("Newspaper_String", root, bevel=0.0)
    for x in (-0.055, 0.055):
        s.boxmm((x - 0.004, -0.140, 0.0), (x + 0.004, 0.140, 0.118), RU)
    s.boxmm((-0.174, -0.004, 0.0), (0.174, 0.004, 0.118), RU)
    s.boxmm((-0.012, 0.110, 0.100), (0.012, 0.140, 0.130), RU)
    s.build()
    return root


# ---------------------------------------------------------------------------
def candle_plate():
    """White candle on a small steel plate with a brass holder ring."""
    root = new_root("Candle_Plate")
    p = Part("Candle_Plate", root, bevel=0.0)
    p.revolve([(0.000, 0.0030), (0.060, 0.0020), (0.098, 0.0060), (0.104, 0.0110),
               (0.101, 0.0130), (0.092, 0.0075), (0.060, 0.0045), (0.000, 0.0055)],
              S, seg=20, closed=True)
    p.build()
    c = Part("Candle", root, bevel=0.002, bevel_segments=1)
    c.cyl((0.0, 0.0, 0.055), 0.023, 0.100, CW, seg=14)
    c.cyl((0.0, 0.0, 0.108), 0.008, 0.012, CW, seg=8)                # melted top
    c.build()
    w = Part("Candle_Wick", root, bevel=0.0)
    w.cyl((0.0, 0.0, 0.120), 0.0018, 0.014, RU, seg=5)
    w.build()
    return root


# ---------------------------------------------------------------------------
def mosquito_liquidator():
    """Plug-in mosquito liquidator: heater unit + refill bottle, back at y=0."""
    root = new_root("Mosquito_Liquidator")
    b = Part("Liquidator_Body", root, bevel=0.006, bevel_segments=2)
    b.boxmm((-0.050, -0.080, 0.078), (0.050, 0.0, 0.198), PW)
    b.boxmm((-0.032, -0.040, 0.050), (0.032, 0.0, 0.082), PW)        # plug body
    b.build()
    n = Part("Liquidator_Bottle", root, bevel=0.004, bevel_segments=1)
    n.cyl((0.0, -0.040, 0.033), 0.036, 0.066, PBL, seg=12)
    n.cyl((0.0, -0.040, 0.076), 0.014, 0.030, PW, seg=8)
    n.build()
    l = Part("Liquidator_LED", root, bevel=0.0)
    l.cyl((0.036, -0.082, 0.158), 0.006, 0.006, PR, seg=6, axis="Y")
    l.build()
    return root


# ---------------------------------------------------------------------------
def water_purifier():
    """Wall mounted RO purifier, 0.30 x 0.22 x 0.44 m, back at y = 0."""
    root = new_root("Water_Purifier")
    b = Part("Purifier_Body", root, bevel=0.012, bevel_segments=2)
    b.boxmm((-0.150, -0.190, 0.0), (0.150, 0.0, 0.400), PW)
    b.boxmm((-0.110, -0.200, 0.040), (0.110, -0.185, 0.140), PBL)    # front band
    b.build()
    t = Part("Purifier_Tank", root, bevel=0.010, bevel_segments=1)
    t.boxmm((-0.120, -0.170, 0.400), (0.120, -0.020, 0.440), GL)
    t.build()
    s = Part("Purifier_Spout", root, bevel=0.003, bevel_segments=1)
    s.boxmm((-0.020, -0.235, 0.230), (0.020, -0.190, 0.250), S)
    s.boxmm((-0.016, -0.240, 0.180), (0.016, -0.215, 0.240), S)
    s.boxmm((-0.040, -0.200, 0.260), (0.040, -0.190, 0.300), PW)      # lever
    for sx in (-1.0, 1.0):
        s.boxmm((sx * 0.100, -0.190, 0.330), (sx * 0.140, -0.185, 0.360), GR)
    s.build()
    return root


# ---------------------------------------------------------------------------
def broom_dustpan():
    """Grass jhadu (0.95 m) lying flat + plastic dustpan beside it."""
    root = new_root("Broom_Dustpan")

    b = Part("Broom", root, bevel=0.003, bevel_segments=1, pivot=(0.0, 0.0, 0.0))
    # handle along X, then the flared grass head fanned out on the floor
    b.cyl((-0.430, 0.0, 0.026), 0.013, 0.360, GB, seg=8, axis="X")
    b.boxmm((-0.620, -0.030, 0.012), (-0.570, 0.030, 0.036), GB)     # binding
    for i in range(14):
        t = math.radians(-21.0 + i * 3.23)
        cx = -0.612 - math.cos(t) * 0.160
        cy = math.sin(t) * 0.160
        b.boxr((cx, cy, 0.014), (0.320, 0.062, 0.028), t + math.pi, GB)
    for i in range(5):
        t = math.radians(-9.0 + i * 4.5)
        cx = -0.640 - math.cos(t) * 0.100
        cy = math.sin(t) * 0.100
        b.boxr((cx, cy, 0.040), (0.200, 0.050, 0.022), t + math.pi, GB)
    b.build()

    d = Part("Dustpan", root, bevel=0.004, bevel_segments=1)
    d.boxmm((0.290, -0.110, 0.0), (0.560, 0.110, 0.020), PB)
    d.boxmm((0.290, -0.110, 0.020), (0.330, 0.110, 0.130), PB)
    d.boxmm((0.320, -0.110, 0.020), (0.560, -0.090, 0.070), PB)
    d.boxmm((0.320, 0.090, 0.020), (0.560, 0.110, 0.070), PB)
    d.boxmm((0.300, -0.014, 0.120), (0.340, 0.014, 0.260), PB)
    d.build()
    return root


# ---------------------------------------------------------------------------
PROPS = {
    "Fridge": (fridge, 2000),
    "Dressing_Table": (dressing_table, 2000),
    "Shoe_Rack": (shoe_rack, 2000),
    "Calendar": (calendar, 600),
    "Newspaper_Bundle": (newspaper_bundle, 600),
    "Candle_Plate": (candle_plate, 600),
    "Mosquito_Liquidator": (mosquito_liquidator, 600),
    "Water_Purifier": (water_purifier, 600),
    "Broom_Dustpan": (broom_dustpan, 2000),
}


