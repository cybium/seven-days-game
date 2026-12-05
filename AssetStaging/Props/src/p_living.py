"""Living / bedroom furniture: double bed, computer set, sofa, tables,
TV cabinet, wall clock, framed photo, moulded plastic chair."""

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
FM = "M_Fabric_Maroon"
FF = "M_Fabric_Floral"
MG = "M_Marigold"


# ---------------------------------------------------------------------------
def double_bed():
    """1.88 x 1.48 m teak double bed, 0.38 m clear under the platform."""
    root = new_root("Double_Bed")
    L, W = 1.88, 1.48

    fr = Part("Bed_Frame", root, bevel=0.006, bevel_segments=2)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            fr.boxmm((sx * (W * 0.5 - 0.045) - 0.045, sy * (L * 0.5 - 0.045) - 0.045, 0.0),
                     (sx * (W * 0.5 - 0.045) + 0.045, sy * (L * 0.5 - 0.045) + 0.045, 0.400), TE)
    for sx in (-1.0, 1.0):                                        # side rails
        fr.boxmm((sx * (W * 0.5 - 0.030) - 0.030, -L * 0.5 + 0.06, 0.250),
                 (sx * (W * 0.5 - 0.030) + 0.030, L * 0.5 - 0.02, 0.395), TE)
    fr.boxmm((-W * 0.5 + 0.01, -L * 0.5 + 0.03, 0.250), (W * 0.5 - 0.01, -L * 0.5 + 0.09, 0.395), TE)
    fr.boxmm((-W * 0.5 + 0.02, -L * 0.5 + 0.09, 0.380), (W * 0.5 - 0.02, L * 0.5 - 0.06, 0.400), PL)
    for i in range(4):                                            # slats under the ply
        y = -L * 0.5 + 0.30 + i * 0.42
        fr.boxmm((-W * 0.5 + 0.04, y - 0.030, 0.355), (W * 0.5 - 0.04, y + 0.030, 0.380), TE)
    fr.build()

    hb = Part("Bed_Headboard", root, bevel=0.006, bevel_segments=2)
    for sx in (-1.0, 1.0):
        hb.boxmm((sx * (W * 0.5 - 0.085) - 0.035, L * 0.5 - 0.10, 0.0),
                 (sx * (W * 0.5 - 0.085) + 0.035, L * 0.5 - 0.02, 0.950), TE)
    hb.boxmm((-W * 0.5 + 0.05, L * 0.5 - 0.09, 0.820), (W * 0.5 - 0.05, L * 0.5 - 0.02, 0.950), TE)
    for i in range(5):                                            # balusters
        x = -0.48 + i * 0.24
        hb.boxmm((x - 0.022, L * 0.5 - 0.075, 0.430), (x + 0.022, L * 0.5 - 0.030, 0.830), TE)
    hb.boxmm((-W * 0.5 + 0.05, L * 0.5 - 0.08, 0.400), (W * 0.5 - 0.05, L * 0.5 - 0.02, 0.440), TE)
    hb.build()

    mt = Part("Bed_Mattress", root, bevel=0.020, bevel_segments=2)
    mt.boxmm((-W * 0.5 + 0.030, -L * 0.5 + 0.060, 0.400), (W * 0.5 - 0.030, L * 0.5 - 0.130, 0.545), FF)
    mt.build()
    return root


# ---------------------------------------------------------------------------
def computer_set():
    """Small computer table with a beige CRT monitor, tower and keyboard."""
    root = new_root("Computer_Set")
    W, D, H = 0.90, 0.50, 0.740

    tb = Part("Table", root, bevel=0.005, bevel_segments=2)
    tb.boxmm((-W * 0.5, -D * 0.5, H - 0.025), (W * 0.5, D * 0.5, H), PL)
    tb.boxmm((-W * 0.5 + 0.04, -D * 0.5 + 0.04, 0.180), (W * 0.5 - 0.04, D * 0.5 - 0.04, 0.200), PL)
    tb.build()

    lg = Part("Table_Legs", root, bevel=0.003, bevel_segments=1)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            lg.boxmm((sx * (W * 0.5 - 0.055) - 0.016, sy * (D * 0.5 - 0.055) - 0.016, 0.0),
                     (sx * (W * 0.5 - 0.055) + 0.016, sy * (D * 0.5 - 0.055) + 0.016, H - 0.025), S)
    lg.build()

    mon = Part("Monitor", root, bevel=0.010, bevel_segments=2)
    mon.boxmm((-0.170, -0.190, H), (0.170, 0.060, H + 0.330), PB)     # front mass
    mon.boxmm((-0.135, 0.020, H + 0.040), (0.135, 0.180, H + 0.290), PB)  # rear taper
    mon.boxmm((-0.145, -0.196, H + 0.300), (0.145, -0.150, H + 0.340), PB)  # top lip
    mon.boxmm((-0.125, -0.060, H - 0.002), (0.125, 0.010, H + 0.030), PB)  # stand
    mon.build()

    scr = Part("Monitor_Screen", root, bevel=0.0)
    scr.boxmm((-0.132, -0.193, H + 0.045), (0.132, -0.186, H + 0.288), GL)
    scr.build()

    tw = Part("Tower", root, bevel=0.006, bevel_segments=2)
    tw.boxmm((0.190, -0.130, H), (0.405, 0.240, H + 0.400), PB)
    tw.boxmm((0.195, -0.140, H + 0.150), (0.400, -0.130, H + 0.185), PB)   # drive bay
    tw.boxmm((0.195, -0.140, H + 0.230), (0.400, -0.130, H + 0.255), PB)
    tw.cyl((0.370, -0.138, H + 0.330), 0.014, 0.010, GR, seg=10, axis="Y")
    tw.build()

    kb = Part("Keyboard", root, bevel=0.004, bevel_segments=1)
    kb.boxmm((-0.050, -0.390, H), (0.390, -0.230, H + 0.026), PB)
    kb.boxmm((-0.020, -0.375, H + 0.026), (0.360, -0.245, H + 0.034), PB)
    for i in range(4):
        kb.boxmm((-0.012 + i * 0.094, -0.370, H + 0.030), (0.072 + i * 0.094, -0.250, H + 0.038), PB)
    kb.cyl((0.145, -0.310, H - 0.004), 0.020, 0.008, RU, seg=10)    # cable coil
    kb.build()
    return root


# ---------------------------------------------------------------------------
def wooden_sofa():
    """1.75 m teak-framed three seat sofa with loose cushions."""
    root = new_root("Sofa")
    W, D = 1.75, 0.82

    fr = Part("Sofa_Frame", root, bevel=0.008, bevel_segments=2)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            fr.boxmm((sx * (W * 0.5 - 0.040) - 0.032, sy * (D * 0.5 - 0.040) - 0.032, 0.0),
                     (sx * (W * 0.5 - 0.040) + 0.032, sy * (D * 0.5 - 0.040) + 0.032, 0.360), TE)
    fr.boxmm((-W * 0.5 + 0.02, -D * 0.5 + 0.06, 0.330), (W * 0.5 - 0.02, D * 0.5 - 0.10, 0.360), PL)
    fr.boxmm((-W * 0.5 + 0.02, D * 0.5 - 0.10, 0.100), (W * 0.5 - 0.02, D * 0.5 - 0.02, 0.860), TE)
    for sx in (-1.0, 1.0):                                          # arms
        fr.boxmm((sx * (W * 0.5 - 0.070) - 0.060, -D * 0.5 + 0.04, 0.320),
                 (sx * (W * 0.5 - 0.070) + 0.060, D * 0.5 - 0.02, 0.660), TE)
    fr.build()

    cu = Part("Sofa_Cushions", root, bevel=0.024, bevel_segments=2)
    for i in range(3):                                              # seat
        x = -0.415 + i * 0.415
        cu.boxmm((x - 0.190, -D * 0.5 + 0.070, 0.360), (x + 0.190, D * 0.5 - 0.115, 0.480), FM)
    for i in range(3):                                              # back
        x = -0.415 + i * 0.415
        cu.boxmm((x - 0.190, D * 0.5 - 0.230, 0.470), (x + 0.190, D * 0.5 - 0.110, 0.830), FM)
    cu.build()
    return root


# ---------------------------------------------------------------------------
def centre_table():
    """0.90 x 0.50 x 0.42 m teak centre table with a lower shelf."""
    root = new_root("Centre_Table")
    t = Part("Table_Top", root, bevel=0.008, bevel_segments=2)
    t.boxmm((-0.450, -0.250, 0.395), (0.450, 0.250, 0.420), TE)
    t.boxmm((-0.410, -0.215, 0.150), (0.410, 0.215, 0.170), TE)
    t.build()
    l = Part("Table_Legs", root, bevel=0.006, bevel_segments=2)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            l.boxmm((sx * 0.390 - 0.026, sy * 0.195 - 0.026, 0.0),
                    (sx * 0.390 + 0.026, sy * 0.195 + 0.026, 0.400), TE)
    l.build()
    return root


# ---------------------------------------------------------------------------
def tv_cabinet():
    """Low plywood cabinet with a beige CRT television on top."""
    root = new_root("TV_Cabinet")
    W, D, H = 1.05, 0.42, 0.480

    c = Part("Cabinet", root, bevel=0.006, bevel_segments=2)
    c.boxmm((-W * 0.5, -D * 0.5, H - 0.030), (W * 0.5, D * 0.5, H), PL)
    c.boxmm((-W * 0.5, D * 0.5 - 0.020, 0.0), (W * 0.5, D * 0.5, H - 0.030), PL)
    for sx in (-1.0, 1.0):
        c.boxmm((sx * (W * 0.5 - 0.020) - 0.020, -D * 0.5, 0.0),
                (sx * (W * 0.5 - 0.020) + 0.020, D * 0.5, H - 0.030), PL)
    c.boxmm((-W * 0.5, -D * 0.5, 0.0), (W * 0.5, D * 0.5, 0.040), PL)
    c.boxmm((-W * 0.5 + 0.02, -D * 0.5 - 0.004, 0.040), (W * 0.5 - 0.02, -D * 0.5 + 0.020, H - 0.030), PL)
    c.build()

    d = Part("Cabinet_Detail", root, bevel=0.002, bevel_segments=1)
    for sx in (-1.0, 1.0):
        d.boxmm((sx * 0.060 - 0.037, -D * 0.5 - 0.014, 0.240),
                (sx * 0.060 + 0.037, -D * 0.5, 0.262), S)            # handles
    d.build()

    tv = Part("Television", root, bevel=0.010, bevel_segments=2)
    tv.boxmm((-0.275, -0.240, H), (0.275, 0.180, H + 0.420), PB)
    tv.boxmm((-0.220, 0.150, H + 0.130), (0.220, 0.250, H + 0.380), PB)
    tv.boxmm((-0.245, -0.250, H + 0.380), (0.245, -0.180, H + 0.420), PB)
    for sx in (-1.0, 1.0):
        tv.boxmm((sx * 0.140 - 0.030, -0.070, H - 0.030), (sx * 0.140 + 0.030, 0.070, H), RU)
    tv.build()

    scr = Part("TV_Screen", root, bevel=0.0)
    scr.boxmm((-0.216, -0.245, H + 0.036), (0.216, -0.238, H + 0.372), RU)
    scr.boxmm((-0.205, -0.248, H + 0.046), (0.205, -0.240, H + 0.362), GL)
    scr.build()
    return root


# ---------------------------------------------------------------------------
def wall_clock():
    """0.30 m plastic wall clock facing -Y, lowest point at z = 0."""
    root = new_root("Wall_Clock")
    b = Part("Clock_Body", root, bevel=0.004, bevel_segments=1)
    b.revolve([(0.000, -0.028), (0.135, -0.026), (0.150, -0.014), (0.146, 0.004),
               (0.000, 0.006)],
              PW, seg=18, center=(0.0, 0.0, 0.150), axis="Y")
    b.build()
    f = Part("Clock_Face", root, bevel=0.0)
    f.cyl((0.0, -0.022, 0.150), 0.130, 0.006, PA, seg=18, axis="Y")
    f.build()
    h = Part("Clock_Hands", root, bevel=0.0)
    h.boxmm((-0.006, -0.032, 0.150), (0.006, -0.026, 0.240), RU)     # hour
    h.boxmm((-0.005, -0.034, 0.136), (0.098, -0.028, 0.148), RU)     # minute
    h.cyl((0.0, -0.036, 0.150), 0.010, 0.008, RU, seg=8, axis="Y")
    h.build()
    t = Part("Clock_Ticks", root, bevel=0.0)
    for i in range(12):
        a = math.radians(i * 30.0)
        cx = math.cos(a) * 0.112
        cz = math.sin(a) * 0.112
        t.boxmm((cx - 0.005, -0.026, cz - 0.005 + 0.150),
                (cx + 0.005, -0.023, cz + 0.005 + 0.150), RU)
    t.build()
    return root


# ---------------------------------------------------------------------------
def framed_photo():
    """0.26 x 0.34 m framed photo with a marigold garland; photo face empty."""
    root = new_root("Framed_Photo")
    W, H = 0.26, 0.34

    fr = Part("Photo_Frame", root, bevel=0.004, bevel_segments=1)
    for sx in (-1.0, 1.0):                                          # side rails
        x0 = sx * W * 0.5
        x1 = sx * (W * 0.5 - 0.026)
        fr.boxmm((min(x0, x1), -0.024, 0.0), (max(x0, x1), 0.0, H), TE)
    fr.boxmm((-W * 0.5, -0.024, H - 0.026), (W * 0.5, 0.0, H), TE)   # top rail
    fr.boxmm((-W * 0.5, -0.024, 0.0), (W * 0.5, 0.0, 0.026), TE)     # bottom rail
    fr.build()

    ph = Part("Photo_Plane", root, bevel=0.0)
    ph.boxmm((-W * 0.5 + 0.026, -0.014, 0.026), (W * 0.5 - 0.026, -0.010, H - 0.026), PA)
    ph.build()

    g = Part("Marigold_Garland", root, bevel=0.0)
    cy = -0.034
    # swag draped over the top rail: 10 beads across, then 2 short tails
    for i in range(10):
        u = i / 9.0
        x = -0.140 + 0.280 * u
        z = H + 0.010 - 0.075 * math.sin(math.pi * u) ** 0.7
        g.cyl((x, cy, z), 0.017, 0.020, MG, seg=7, axis="X")
    for sgn in (-1.0, 1.0):
        for i in range(3):
            g.cyl((sgn * (0.142 + 0.004 * i), cy, H - 0.055 - i * 0.036),
                  0.015, 0.018, MG, seg=7, axis="X")
    g.build()
    return root


# ---------------------------------------------------------------------------
def plastic_chair():
    """The classic moulded monobloc plastic chair, 0.45 m seat height."""
    root = new_root("Plastic_Chair")
    ch = Part("Chair_Shell", root, bevel=0.010, bevel_segments=2)
    ch.boxmm((-0.220, -0.215, 0.418), (0.220, 0.215, 0.450), PW)        # seat
    ch.boxmm((-0.205, -0.200, 0.388), (0.205, 0.200, 0.420), PW)        # seat skirt
    # reclined back, plus a rounded top rail and side ribs
    ch.boxrt((0.0, 0.206, 0.628), (0.430, 0.024, 0.370), 0.0, math.radians(-7.0), PW)
    ch.boxrt((0.0, 0.229, 0.800), (0.430, 0.032, 0.036), 0.0, math.radians(-7.0), PW)
    for sx in (-1.0, 1.0):
        ch.boxrt((sx * 0.203, 0.206, 0.628), (0.022, 0.040, 0.330), 0.0,
                 math.radians(-7.0), PW)
    ch.build()

    lg = Part("Chair_Legs", root, bevel=0.006, bevel_segments=1)
    for sx in (-1.0, 1.0):
        lg.frustum((sx * 0.170, -0.165), (0.036, 0.036), (0.048, 0.048), 0.0, 0.400, PW)
        lg.frustum((sx * 0.170, 0.155), (0.036, 0.036), (0.048, 0.048), 0.0, 0.400, PW)
    for sx in (-1.0, 1.0):                                             # side rails
        lg.boxmm((sx * 0.170 - 0.014, -0.175, 0.140), (sx * 0.170 + 0.014, -0.040, 0.168), PW)
    lg.build()
    return root


PROPS = {
    "Double_Bed": (double_bed, 4000),
    "Computer_Set": (computer_set, 2000),
    "Sofa": (wooden_sofa, 2000),
    "Centre_Table": (centre_table, 2000),
    "TV_Cabinet": (tv_cabinet, 2000),
    "Wall_Clock": (wall_clock, 600),
    "Framed_Photo": (framed_photo, 600),
    "Plastic_Chair": (plastic_chair, 2000),
}



