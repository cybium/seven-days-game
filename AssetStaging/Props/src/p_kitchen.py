"""Kitchen props: pressure cooker, gas stove, LPG cylinder, utensils.

Everything is modelled in metres with the prop FRONT toward -Y.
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
PR = "M_PlasticRed"
PBL = "M_PlasticBlue"
CW = "M_Ceramic_White"
GL = "M_Glass"


# ---------------------------------------------------------------------------
def pressure_cooker():
    """3 litre aluminium pressure cooker, 0.20 m dia, lid + whistle separate."""
    root = new_root("PressureCooker")

    body = Part("Cooker_Body", root, bevel=0.0)
    body.revolve([
        (0.000, 0.002), (0.030, 0.003), (0.060, 0.008), (0.078, 0.020),
        (0.086, 0.045), (0.086, 0.120), (0.092, 0.132), (0.099, 0.138),
        (0.092, 0.146),
    ], AL, seg=16)
    body.build()

    hnd = Part("Cooker_Handles", root, bevel=0.004, bevel_segments=1)
    for sx in (-1.0, 1.0):
        hnd.box((sx * 0.104, 0.0, 0.132), (0.030, 0.030, 0.010), S)
    hnd.build()

    lid = Part("Cooker_Lid", root, pivot=(0.0, 0.092, 0.146), bevel=0.0)
    lid.revolve([
        (0.090, 0.146), (0.092, 0.156), (0.078, 0.174), (0.040, 0.185), (0.000, 0.194),
    ], AL, seg=16)
    lid.cyl((0.0, 0.050, 0.184), 0.010, 0.012, AL, seg=8)   # safety valve
    lid_ob = lid.build()

    vent = Part("Cooker_Vent", lid_ob, pivot=(0.0, 0.0, 0.193))
    vent.cyl((0.0, 0.0, 0.198), 0.0085, 0.013, AL, seg=8)
    vent.build()

    wh = Part("Cooker_Whistle", lid_ob, pivot=(0.0, 0.0, 0.203))
    wh.cyl((0.0, 0.0, 0.209), 0.0165, 0.013, S, seg=12)
    wh.build()
    return root


# ---------------------------------------------------------------------------
def _burner(part, cx, cy, z):
    part.cyl((cx, cy, z + 0.006), 0.070, 0.014, GR, seg=16)        # base casting
    part.cyl((cx, cy, z + 0.018), 0.042, 0.012, RU, seg=14)        # burner head
    part.cyl((cx, cy, z + 0.026), 0.026, 0.008, BR, seg=12)        # brass cap
    for k in range(4):
        a = math.radians(45.0 + 90.0 * k)
        part.boxr((cx + math.cos(a) * 0.052, cy + math.sin(a) * 0.052, z + 0.026),
                  (0.104, 0.024, 0.014), a, S)                     # pan support arm
        part.boxr((cx + math.cos(a) * 0.098, cy + math.sin(a) * 0.098, z + 0.040),
                  (0.030, 0.026, 0.034), a, S)                     # upturned tip


def gas_stove():
    """Two burner painted-steel gas stove, 0.60 x 0.33 m, knobs separate."""
    root = new_root("GasStove")

    st = Part("Stove_Body", root, bevel=0.008, bevel_segments=1)
    st.box((0.0, 0.0, 0.075), (0.600, 0.300, 0.090), GR)           # tub
    st.box((0.0, 0.0, 0.121), (0.585, 0.285, 0.008), GR)           # top plate
    st.box((0.0, 0.0, 0.032), (0.575, 0.280, 0.014), GR)           # lower lip
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            st.box((sx * 0.270, sy * 0.120, 0.014), (0.030, 0.030, 0.028), GN)
    _burner(st, -0.150, 0.0, 0.125)
    _burner(st, 0.150, 0.0, 0.125)
    st.box((0.0, -0.140, 0.086), (0.330, 0.020, 0.055), GR)        # front fascia
    for sy in (-1.0, 1.0):
        st.box((0.0, sy * 0.140, 0.131), (0.585, 0.010, 0.020), GR)  # top rim lips
    st.build()

    for sx, nm in ((-1.0, "L"), (1.0, "R")):
        kn = Part("Stove_Knob_" + nm, root, pivot=(sx * 0.205, -0.152, 0.086))
        kn.cyl((sx * 0.205, -0.158, 0.086), 0.017, 0.018, RU, seg=10, axis="Y")
        kn.box((sx * 0.205, -0.166, 0.086), (0.008, 0.006, 0.022), RU)
        kn.build()
    return root


# ---------------------------------------------------------------------------
def lpg_cylinder():
    """14.2 kg domestic LPG cylinder, 0.31 m dia x 0.60 m tall."""
    root = new_root("LPG_Cylinder")
    c = Part("Cylinder_Body", root, bevel=0.0)
    c.revolve([
        (0.000, 0.010), (0.075, 0.006), (0.132, 0.014), (0.149, 0.038),
        (0.153, 0.070), (0.153, 0.450), (0.148, 0.482), (0.125, 0.515),
        (0.085, 0.540), (0.055, 0.550),
    ], PR, seg=20)

    # steel foot ring + valve guard collar
    c.revolve([(0.112, 0.000), (0.122, 0.000), (0.122, 0.030), (0.112, 0.030)],
              S, seg=20, closed=True)
    c.revolve([(0.058, 0.545), (0.090, 0.545), (0.090, 0.560), (0.058, 0.560)],
              S, seg=18, closed=True)
    for k in range(4):
        a = math.radians(45.0 + 90.0 * k)
        c.cyl((math.cos(a) * 0.074, math.sin(a) * 0.074, 0.598), 0.0085, 0.078,
              S, seg=6)
    c.revolve([(0.045, 0.630), (0.074, 0.630), (0.074, 0.638), (0.045, 0.638)],
              S, seg=18, closed=True)
    # brass valve + hand wheel
    c.cyl((0.0, 0.0, 0.560), 0.022, 0.050, BR, seg=12)
    c.cyl((0.0, 0.0, 0.588), 0.034, 0.010, BR, seg=14)
    c.build()
    return root


# ---------------------------------------------------------------------------
def _legs(part, w, d, h, t=0.022, mat=TE):
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            part.box((sx * (w * 0.5 - t * 0.7), sy * (d * 0.5 - t * 0.7), h * 0.5),
                     (t, t, h), mat)


def tawa():
    """Cast-iron roti tawa, 0.23 m across, with steel handle."""
    root = new_root("Tawa")
    t = Part("Tawa_Body", root, bevel=0.0)
    t.revolve([
        (0.000, 0.0040), (0.040, 0.0042), (0.090, 0.0075), (0.113, 0.0110),
        (0.115, 0.0060), (0.100, 0.0018), (0.040, 0.0005), (0.000, 0.0004),
    ], GR, seg=24, closed=True)
    t.box((0.160, 0.0, 0.0100), (0.095, 0.020, 0.006), S)
    t.box((0.206, 0.0, 0.0100), (0.030, 0.026, 0.008), S)
    t.build()
    return root


def chimta():
    """Tongs, 0.24 m long: two V arms, brass pivot rivet, splayed tips."""
    root = new_root("Chimta")
    p = Part("Chimta_Body", root, bevel=0.0018, bevel_segments=1)
    for sy in (-1.0, 1.0):
        # handle half, tips converging
        p.boxr((-0.055, sy * 0.012, 0.007), (0.120, 0.010, 0.008),
               math.radians(3.0) * sy, S)
        p.boxr((0.065, sy * 0.0055, 0.007), (0.130, 0.009, 0.007),
               math.radians(-4.0) * sy, S)
        p.boxr((0.126, sy * 0.0015, 0.007), (0.030, 0.013, 0.006),
               math.radians(-8.0) * sy, S)
    p.cyl((0.000, 0.0, 0.007), 0.008, 0.020, BR, seg=8, axis="Y")
    p.build()
    return root


def steel_tumbler():
    """0.30 L stainless tumbler (glass), 0.076 m dia."""
    root = new_root("Steel_Tumbler")
    t = Part("Tumbler_Body", root, bevel=0.0)
    t.revolve([
        (0.000, 0.001), (0.029, 0.0005), (0.036, 0.004), (0.039, 0.080),
        (0.0405, 0.084), (0.0365, 0.084), (0.0350, 0.012), (0.000, 0.008),
    ], S, seg=18, closed=True)
    t.build()
    return root


def steel_thali():
    """0.27 m stainless thali plate with raised rim."""
    root = new_root("Steel_Thali")
    t = Part("Thali_Body", root, bevel=0.0)
    t.revolve([
        (0.000, 0.0040), (0.070, 0.0040), (0.115, 0.0055), (0.130, 0.0110),
        (0.136, 0.0145), (0.133, 0.0175), (0.120, 0.0125), (0.070, 0.0060),
        (0.000, 0.0060),
    ], S, seg=24, closed=True)
    t.build()
    return root


def pickle_jar():
    """500 g glass pickle jar with steel lid."""
    root = new_root("Pickle_Jar")
    j = Part("Jar_Glass", root, bevel=0.0)
    j.revolve([
        (0.000, 0.002), (0.042, 0.0005), (0.047, 0.006), (0.047, 0.125),
        (0.044, 0.130), (0.044, 0.134), (0.000, 0.134),
    ], GL, seg=18, cap_top=True)
    j.build()
    lid = Part("Jar_Lid", root, bevel=0.0)
    lid.revolve([
        (0.044, 0.132), (0.049, 0.134), (0.049, 0.152), (0.044, 0.156),
        (0.044, 0.146), (0.044, 0.132),
    ], S, seg=18, closed=True)
    lid.build()
    return root


def bucket_and_mug():
    """0.25 m blue plastic bucket + 0.12 m plastic mug, mug on the floor beside it."""
    root = new_root("Bucket_Mug")
    b = Part("Bucket_Body", root, bevel=0.0)
    b.revolve([
        (0.000, 0.002), (0.098, 0.0005), (0.104, 0.008), (0.112, 0.030),
        (0.140, 0.235), (0.146, 0.250), (0.143, 0.256), (0.136, 0.246),
        (0.106, 0.026), (0.000, 0.020),
    ], PBL, seg=20, closed=True)
    # steel bail handle: half circle in the XZ plane pivoting on the rim ears
    b.arc((0.0, 0.0, 0.250), 0.150, 0.005, S, a0=0.0, a1=math.pi,
          seg=7, rseg=4, axis="Y")
    for sx in (-1.0, 1.0):
        b.box((sx * 0.150, 0.0, 0.250), (0.014, 0.020, 0.018), S)
    b.build()

    mx = 0.255
    m = Part("Mug_Body", root, bevel=0.0)
    m.revolve([
        (0.000, 0.002), (0.046, 0.001), (0.052, 0.012), (0.058, 0.098),
        (0.061, 0.104), (0.057, 0.104), (0.051, 0.016), (0.000, 0.012),
    ], PBL, seg=16, closed=True, center=(mx, 0.0, 0.0))
    m.arc((mx + 0.063, 0.0, 0.058), 0.030, 0.006, PBL, a0=-1.75, a1=1.75,
          seg=6, rseg=4, axis="Y")
    m.build()
    return root


# ---------------------------------------------------------------------------
PROPS = {
    "PressureCooker": (pressure_cooker, 600),
    "GasStove": (gas_stove, 2000),
    "LPG_Cylinder": (lpg_cylinder, 2000),
    "Tawa": (tawa, 600),
    "Chimta": (chimta, 600),
    "Steel_Tumbler": (steel_tumbler, 600),
    "Steel_Thali": (steel_thali, 600),
    "Pickle_Jar": (pickle_jar, 600),
    "Bucket_Mug": (bucket_and_mug, 2000),
}







