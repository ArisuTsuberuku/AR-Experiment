"""Dựng mô hình 3D thí nghiệm Tác dụng từ / La bàn tang (Oersted) bằng Blender, xuất GLB.

Dựng theo cấu tạo thật quan sát từ 5 góc quay trong 02_Video_Goc/Ostet/:
  - Nguồn điện DC KHST (`NguonDien`, vỏ trắng kem, quai inox, panel chữ sắc nét,
    núm xoay `NumChinhDong`, vị trí gắn LED động `ManHinhLED`).
  - Biến trở con chạy đế cam (`BienTro` + con chạy trượt dọc `ConChay`).
  - Khung dây tròn đứng + la bàn tang nằm ngang (`KhungDayLaBan`, đĩa chia độ
    0-90-0-90, khung mica trong quấn dây đồng bóng, lưu `extras` từ `ket_qua_ostet.json`).
  - Cụm kim la bàn (`KimLaBan` đặt tại tâm mặt la bàn): kim nam châm ngắn đầu đỏ
    nằm song song khung dây (trục X) gắn vuông góc 90° với kim chỉ dài bằng nhôm
    chỉ thẳng vạch 0-0 (trục Y), đúng 100% nguyên lí la bàn tang!
  - Các dây nối mạch điện (xám, đỏ, xanh lá).

Chạy (từ gốc repo):
  D:/Blender/blender.exe -b --factory-startup -P pipeline/4_dung_3d/ostet_blender.py -- \
      --params work/phan-tich/ostet/ket_qua_ostet.json \
      --out experiments/ostet/model/scene.glb \
      --thumb experiments/ostet/media/thumb.png \
      --preview work/ostet

Hệ trục Blender: +Z lên, mặt trước nhìn về -Y, -X là bên trái; đáy ở z = 0.
"""
import argparse
import json
import math
import os
import subprocess
import sys

try:
    from PIL import Image, ImageDraw, ImageFont
    HAS_PIL = True
except ImportError:
    HAS_PIL = False


def get_font(sz):
    for p in (
        "C:/Windows/Fonts/arialbd.ttf",
        "C:/Windows/Fonts/arial.ttf",
        os.path.join(os.path.dirname(__file__), "../../unity/ARLab/Assets/UI/Fonts/BeVietnamPro-Regular.ttf"),
    ):
        if os.path.isfile(p):
            try:
                return ImageFont.truetype(p, sz)
            except Exception:
                pass
    return ImageFont.load_default()


def gen_panel_png(path: str):
    w, h = 1024, 512
    img = Image.new("RGB", (w, h), (222, 224, 218))
    d = ImageDraw.Draw(img)
    # Viền khung
    d.rectangle((14, 14, w - 14, h - 14), outline=(140, 142, 138), width=4)
    # Logo KHST bên trái
    d.text((64, 148), "KHST", fill=(180, 40, 40), font=get_font(42))
    d.text((54, 198), "THIET BI THI NGHIEM", fill=(50, 55, 60), font=get_font(16))
    # Vòng chia quanh núm chỉnh điện áp
    kx, ky = 185, 345
    d.ellipse((kx - 82, ky - 82, kx + 82, ky + 82), outline=(60, 65, 70), width=3)
    for k, lbl in enumerate(["0", "3", "6", "12", "18", "24"]):
        deg = 225.0 - k * 54.0
        rad = math.radians(deg)
        tx, ty = kx + 104 * math.cos(rad), ky - 104 * math.sin(rad)
        d.text((tx - 12, ty - 12), lbl, fill=(25, 25, 25), font=get_font(22))
    # Khung đen màn hình LED 2 dòng
    d.rectangle((340, 140, 585, 290), fill=(16, 18, 24), outline=(45, 50, 60), width=6)
    d.text((545, 165), "V", fill=(220, 60, 60), font=get_font(28))
    d.text((545, 228), "A", fill=(60, 145, 255), font=get_font(28))
    d.text((370, 298), "DC V-A METER", fill=(35, 40, 45), font=get_font(20))
    # Tiêu đề phải
    d.text((615, 72), "AC-DC POWER SUPPLY", fill=(25, 28, 35), font=get_font(32))
    d.text((620, 118), "DC: 0-24V / 5A", fill=(60, 65, 70), font=get_font(20))
    d.text((415, 365), "ON", fill=(25, 120, 45), font=get_font(22))
    d.text((415, 435), "OFF", fill=(180, 35, 35), font=get_font(22))
    d.text((670, 415), "+    DC    -", fill=(25, 25, 25), font=get_font(26))
    img.save(path)


def gen_compass_png(path: str):
    sz = 1024
    cx, cy = sz // 2, sz // 2
    img = Image.new("RGB", (sz, sz), (226, 230, 226))
    d = ImageDraw.Draw(img)
    d.ellipse((16, 16, sz - 16, sz - 16), outline=(40, 45, 45), width=6)
    d.ellipse((175, 175, sz - 175, sz - 175), outline=(90, 95, 95), width=3)
    d.ellipse((285, 285, sz - 285, sz - 285), outline=(120, 125, 125), width=2)
    # 4 đường chữ thập nền: 0-0 (đứng), 90-90 (ngang), 45-45 (chéo)
    for deg in (0, 45, 90, 135):
        rad = math.radians(deg)
        dx, dy = 410 * math.sin(rad), 410 * math.cos(rad)
        d.line([(cx - dx, cy - dy), (cx + dx, cy + dy)], fill=(95, 100, 100), width=3 if deg % 90 == 0 else 2)

    f_deg = get_font(28)
    for deg_abs in range(0, 360, 2):
        rad = math.radians(deg_abs)
        ux, uy = math.sin(rad), -math.cos(rad)
        r_out = 430
        if deg_abs % 10 == 0:
            r_in, w_l = 378, 4
        elif deg_abs % 5 == 0:
            r_in, w_l = 396, 3
        else:
            r_in, w_l = 412, 2
        d.line([(cx + r_in * ux, cy + r_in * uy), (cx + r_out * ux, cy + r_out * uy)], fill=(25, 28, 30), width=w_l)
        if deg_abs % 10 == 0:
            # Số đối xứng 0..90..0..90
            val = deg_abs % 180
            if val > 90:
                val = 180 - val
            rt = 342
            tx, ty = cx + rt * ux, cy + rt * uy
            txt = str(val)
            bb = d.textbbox((0, 0), txt, font=f_deg)
            d.text((tx - (bb[2] - bb[0]) / 2, ty - (bb[3] - bb[1]) / 2 - 2), txt, fill=(20, 22, 24), font=f_deg)

    img.save(path)


if "--gen-tex" in sys.argv:
    td = sys.argv[sys.argv.index("--gen-tex") + 1]
    os.makedirs(td, exist_ok=True)
    gen_panel_png(os.path.join(td, "panel_khst.png"))
    gen_compass_png(os.path.join(td, "mat_la_ban.png"))
    sys.exit(0)

import bpy
import bmesh
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import chat_lieu as cl  # noqa: E402

argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
ap = argparse.ArgumentParser()
ap.add_argument("--scale", type=float, default=1.0)
ap.add_argument("--params", default="")
ap.add_argument("--out", default="experiments/ostet/model/scene.glb")
ap.add_argument("--thumb", default="experiments/ostet/media/thumb.png")
ap.add_argument("--preview", default="")
ap.add_argument("--tex", default="work/ostet/tex")
ap.add_argument("--tex-size", type=int, default=512)
args = ap.parse_args(argv)
S = args.scale

params = {
    "k_tan_per_A": 25.0,
    "I45_A": 0.04,
    "I_max_A": 0.18,
    "U_max_V": 5.1,
    "R_vong_m_est": 0.095,
    "N_vong_est": 200,
    "B0_uT_est": 52.9,
    "R_mach_ohm_est": 29.0,
}
if args.params and os.path.isfile(args.params):
    with open(args.params, "r", encoding="utf-8") as f:
        params.update(json.load(f))

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
os.makedirs(os.path.abspath(args.tex), exist_ok=True)
panel_png = os.path.join(os.path.abspath(args.tex), "panel_khst.png")
compass_png = os.path.join(os.path.abspath(args.tex), "mat_la_ban.png")
if HAS_PIL:
    gen_panel_png(panel_png)
    gen_compass_png(compass_png)
else:
    subprocess.check_call(["python", os.path.abspath(__file__), "--gen-tex", os.path.abspath(args.tex)])


def active():
    return bpy.context.active_object


def assign(o, mat):
    o.data.materials.clear()
    o.data.materials.append(mat)
    return o


def smooth(o, angle=35):
    for p in o.data.polygons:
        p.use_smooth = True
    try:
        o.data.set_sharp_from_angle(angle=math.radians(angle))
    except Exception:
        pass


def bevel(o, w, seg=2, angle=30):
    m = o.modifiers.new("bv", "BEVEL")
    m.limit_method = "ANGLE"
    m.angle_limit = math.radians(angle)
    m.width = w
    m.segments = seg
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.modifier_apply(modifier=m.name)


def box(size, loc, rot=(0, 0, 0), name="b"):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    o = active()
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    return o


def cyl(r, h, loc, rot=(0, 0, 0), verts=48, name="c"):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=h, location=loc, rotation=rot)
    o = active()
    o.name = name
    return o


def tube(name, pts, radius, mat, res=3):
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = radius
    cu.bevel_resolution = res
    cu.use_fill_caps = True
    sp = cu.splines.new("POLY")
    sp.points.add(len(pts) - 1)
    for p, v in zip(sp.points, pts):
        p.co = (v[0], v[1], v[2], 1.0)
    o = bpy.data.objects.new(name, cu)
    scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    for x in scene.objects:
        x.select_set(False)
    o.select_set(True)
    bpy.ops.object.convert(target="MESH")
    o = active()
    assign(o, mat)
    smooth(o, 80)
    return o


def catmull(ctrl, per_seg=10):
    pts = [Vector(c) for c in ctrl]
    out = []
    for i in range(len(pts) - 1):
        p0 = pts[max(0, i - 1)]
        p1, p2 = pts[i], pts[i + 1]
        p3 = pts[min(len(pts) - 1, i + 2)]
        for k in range(per_seg):
            t = k / per_seg
            t2, t3 = t * t, t * t * t
            out.append(0.5 * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3))
    out.append(pts[-1])
    return [tuple(v) for v in out]


def empty(name, loc):
    e = bpy.data.objects.new(name, None)
    e.empty_display_size = 0.015 * S
    e.location = loc
    scene.collection.objects.link(e)
    return e


def make_uv_plane(name, width, height, loc, rot, mat):
    bpy.ops.mesh.primitive_plane_add(size=1.0, location=loc, rotation=rot)
    o = active()
    o.name = name
    o.scale = (width, height, 1.0)
    bpy.ops.object.transform_apply(scale=True)
    assign(o, mat)
    return o


def make_uv_disc(name, radius, loc, rot, mat, verts=64):
    bm = bmesh.new()
    vs = [bm.verts.new((radius * math.cos(2 * math.pi * i / verts), radius * math.sin(2 * math.pi * i / verts), 0.0)) for i in range(verts)]
    f = bm.faces.new(vs)
    uv_lay = bm.loops.layers.uv.new("UVMap")
    for loop in f.loops:
        co = loop.vert.co
        loop[uv_lay].uv = (0.5 + co.x / (2 * radius), 0.5 + co.y / (2 * radius))
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    scene.collection.objects.link(o)
    o.location = loc
    o.rotation_euler = rot
    assign(o, mat)
    return o


# Vật liệu
M_INOX = cl.simple("InoxBac", cl.lin((0.78, 0.80, 0.82)), 0.92, 0.28)
M_DEN = cl.simple("NhuaDen", (0.025, 0.025, 0.028), 0.0, 0.45)
M_DO = cl.simple("NhuaDo", cl.lin((0.82, 0.12, 0.10)), 0.0, 0.40)
M_XANH_LA = cl.simple("DayXanhLa", cl.lin((0.08, 0.58, 0.22)), 0.0, 0.45)
M_DAY_XAM = cl.simple("DayXam", cl.lin((0.55, 0.54, 0.50)), 0.0, 0.55)
M_DAY_DO = cl.simple("DayDo", cl.lin((0.76, 0.10, 0.12)), 0.0, 0.45)
M_SU_XAM = cl.simple("CuonSuXam", cl.lin((0.28, 0.28, 0.27)), 0.15, 0.55)
M_TRANG = cl.simple("Trang", (0.92, 0.92, 0.92), 0.0, 0.40)
M_MICA = cl.simple("VongMicaTrong", cl.lin((0.88, 0.92, 0.94)), 0.05, 0.08, alpha=0.14, ior=1.48)
M_PANEL = cl.tex_image("PanelKHST", panel_png, roughness=0.45)
M_LA_BAN = cl.tex_image("MatLaBan", compass_png, roughness=0.40)

# ==================================================================== 1. NGUỒN ĐIỆN DC KHST (-X, hơi ra sau)
PX, PY = -0.145 * S, 0.045 * S
PW, PD, PH = 0.185 * S, 0.125 * S, 0.100 * S
nguon_box = box((PW, PD, PH), (PX, PY, 0.008 * S + PH / 2), name="VoNguon")
bevel(nguon_box, 0.003 * S)
cl.bake(nguon_box, "VoNguonTrang", cl.vo_nguon_trang, size=args.tex_size, outdir=args.tex)

panel_face = make_uv_plane("MatPanel", PW * 0.95, PH * 0.92, (PX, PY - PD / 2 - 0.001 * S, 0.008 * S + PH / 2), (math.pi / 2, 0, 0), M_PANEL)
# Quai xách inox trên nóc
tube("QuaiXach", [(PX - 0.045 * S, PY, 0.008 * S + PH), (PX - 0.045 * S, PY, 0.032 * S + PH),
                  (PX + 0.045 * S, PY, 0.032 * S + PH), (PX + 0.045 * S, PY, 0.008 * S + PH)],
     0.0045 * S, M_INOX)
# 4 chân cao su + nút công tắc + 2 cọc DC
nguon_sub = []
for sx in (-PW * 0.42, PW * 0.42):
    for sy in (-PD * 0.4, PD * 0.4):
        c = cyl(0.008 * S, 0.008 * S, (PX + sx, PY + sy, 0.004 * S), verts=16, name="ChanNguon")
        assign(c, M_DEN)
        nguon_sub.append(c)
on_btn = cyl(0.006 * S, 0.010 * S, (PX - 0.004 * S, PY - PD / 2 - 0.004 * S, 0.040 * S), rot=(math.pi / 2, 0, 0), verts=20, name="NutON")
assign(on_btn, M_XANH_LA)
off_btn = cyl(0.006 * S, 0.010 * S, (PX - 0.004 * S, PY - PD / 2 - 0.004 * S, 0.025 * S), rot=(math.pi / 2, 0, 0), verts=20, name="NutOFF")
assign(off_btn, M_DO)
coc_duong = cyl(0.0055 * S, 0.016 * S, (PX + 0.042 * S, PY - PD / 2 - 0.007 * S, 0.028 * S), rot=(math.pi / 2, 0, 0), verts=20, name="CocDC_Duong")
assign(coc_duong, M_DO)
coc_am = cyl(0.0055 * S, 0.016 * S, (PX + 0.068 * S, PY - PD / 2 - 0.007 * S, 0.028 * S), rot=(math.pi / 2, 0, 0), verts=20, name="CocDC_Am")
assign(coc_am, M_DEN)
nguon_sub.extend([on_btn, off_btn, coc_duong, coc_am])

# Núm chỉnh dòng (`NumChinhDong`) xoay được
KX, KY, KZ = PX - 0.052 * S, PY - PD / 2 - 0.009 * S, 0.036 * S
num_than = cyl(0.016 * S, 0.018 * S, (KX, KY, KZ), rot=(math.pi / 2, 0, 0), verts=32, name="NumThan")
assign(num_than, M_DEN)
num_vach = box((0.0025 * S, 0.003 * S, 0.012 * S), (KX, KY - 0.009 * S, KZ + 0.006 * S), name="NumVach")
assign(num_vach, M_TRANG)
num_mesh = cl.join([num_than, num_vach], "NumChinhDong_Mesh")

# ==================================================================== 2. BIẾN TRỞ CON CHẠY (TRƯỚC-GIỮA)
BX, BY = -0.015 * S, -0.095 * S
de_bt = box((0.165 * S, 0.056 * S, 0.016 * S), (BX, BY, 0.008 * S), name="DeBienTro")
bevel(de_bt, 0.0025 * S)
cl.bake(de_bt, "NhuaCamBT", cl.nhua_cam, size=256, outdir=args.tex)

cuon_su = cyl(0.013 * S, 0.115 * S, (BX, BY, 0.036 * S), rot=(0, math.pi / 2, 0), verts=32, name="CuonSu")
assign(cuon_su, M_SU_XAM)
tru_inox = cyl(0.0035 * S, 0.130 * S, (BX, BY, 0.058 * S), rot=(0, math.pi / 2, 0), verts=16, name="ThanhTruot")
assign(tru_inox, M_INOX)
bt_parts = [cuon_su, tru_inox]
for sx in (-0.062 * S, 0.062 * S):
    ga = box((0.008 * S, 0.032 * S, 0.048 * S), (BX + sx, BY, 0.040 * S), name="GiaBT")
    assign(ga, M_INOX)
    bt_parts.append(ga)
bt_coc_d = cyl(0.005 * S, 0.014 * S, (BX - 0.045 * S, BY - 0.018 * S, 0.020 * S), verts=16, name="CocBT_Trai")
assign(bt_coc_d, M_DEN)
bt_coc_r = cyl(0.005 * S, 0.014 * S, (BX + 0.045 * S, BY - 0.018 * S, 0.020 * S), verts=16, name="CocBT_Phai")
assign(bt_coc_r, M_DO)
bt_nut = cyl(0.0055 * S, 0.008 * S, (BX, BY - 0.018 * S, 0.018 * S), verts=16, name="NutBT")
assign(bt_nut, M_XANH_LA)
bt_parts.extend([bt_coc_d, bt_coc_r, bt_nut])

# Con chạy (`ConChay`) trượt dọc theo thanh inox trục X
con_chay_body = box((0.024 * S, 0.026 * S, 0.022 * S), (BX, BY, 0.060 * S), name="ConChay_Than")
bevel(con_chay_body, 0.002 * S)
assign(con_chay_body, M_DEN)
con_chay_la = box((0.012 * S, 0.010 * S, 0.016 * S), (BX, BY, 0.048 * S), name="ConChay_LaDong")
assign(con_chay_la, M_INOX)
con_chay_mesh = cl.join([con_chay_body, con_chay_la], "ConChay_Mesh")

# ==================================================================== 3. KHUNG DÂY TRÒN + LA BÀN TANG (+X)
LX, LY = 0.135 * S, 0.025 * S
LZ_DIAL = 0.132 * S
de_lb = cyl(0.072 * S, 0.024 * S, (LX, LY, 0.012 * S), verts=64, name="DeLaBan1")
bevel(de_lb, 0.003 * S)
de_lb2 = cyl(0.056 * S, 0.014 * S, (LX, LY, 0.030 * S), verts=64, name="DeLaBan2")
bevel(de_lb2, 0.002 * S)
de_lb_all = cl.join([de_lb, de_lb2], "DeLaBan_Mesh")
cl.bake(de_lb_all, "NhuaDenLaBan", cl.nhua_den_bong, size=args.tex_size, outdir=args.tex)

# Vòng khung dây đồng tròn đứng thẳng trong mặt phẳng X-Z (trục lỗ xuyên theo Y)
bpy.ops.mesh.primitive_torus_add(major_radius=0.088 * S, minor_radius=0.010 * S, major_segments=72, minor_segments=16,
                                 location=(LX, LY, LZ_DIAL), rotation=(math.pi / 2, 0, 0))
cuon_dong = active()
cuon_dong.name = "CuonDayDong"
cuon_dong.scale = (1.0, 1.4, 1.0)
bpy.ops.object.transform_apply(scale=True)
smooth(cuon_dong, 80)
cl.bake(cuon_dong, "DongCuonDay", cl.dong_cuon_day, size=args.tex_size, outdir=args.tex)

# Vành vỏ mica trong bọc ngoài cuộn dây
bpy.ops.mesh.primitive_torus_add(major_radius=0.095 * S, minor_radius=0.014 * S, major_segments=72, minor_segments=16,
                                 location=(LX, LY, LZ_DIAL), rotation=(math.pi / 2, 0, 0))
vong_mica = active()
vong_mica.name = "VongMica"
vong_mica.scale = (1.0, 1.45, 1.0)
bpy.ops.object.transform_apply(scale=True)
smooth(vong_mica, 80)
assign(vong_mica, M_MICA)

# Trụ đỡ trong suốt & Hộp đĩa la bàn nằm ngang
tru_lb = cyl(0.018 * S, 0.095 * S, (LX, LY, 0.082 * S), verts=32, name="TruDoLaBan")
assign(tru_lb, M_MICA)
hop_lb = cyl(0.066 * S, 0.014 * S, (LX, LY, LZ_DIAL - 0.007 * S), verts=64, name="HopLaBan")
assign(hop_lb, M_DEN)
mat_lb = make_uv_disc("MatChiaDo", 0.064 * S, (LX, LY, LZ_DIAL + 0.001 * S), (0, 0, 0), M_LA_BAN)
kinh_lb = cyl(0.065 * S, 0.002 * S, (LX, LY, LZ_DIAL + 0.009 * S), verts=64, name="KinhLaBan")
assign(kinh_lb, M_MICA)

# 3 cọc cắm trên đế la bàn
c_xl = cyl(0.005 * S, 0.016 * S, (LX - 0.025 * S, LY - 0.042 * S, 0.036 * S), verts=16, name="CocLB_Xanh")
assign(c_xl, M_XANH_LA)
c_do = cyl(0.005 * S, 0.016 * S, (LX + 0.020 * S, LY - 0.042 * S, 0.036 * S), verts=16, name="CocLB_Do")
assign(c_do, M_DO)
c_den = cyl(0.005 * S, 0.016 * S, (LX + 0.045 * S, LY - 0.028 * S, 0.036 * S), verts=16, name="CocLB_Den")
assign(c_den, M_DEN)

# Kim la bàn (`KimLaBan` pivot tại tâm mặt số (LX, LY, LZ_DIAL + 0.004)):
# - Kim nam châm ngắn nằm dọc theo khung dây (trục X): nửa -X sơn đỏ (cực Bắc), nửa +X bạc (cực Nam)
# - Kim chỉ nhôm dài mảnh vuông góc 90° (dọc trục Y, chỉ thẳng vạch 0-0 khi alpha = 0!)
KZ_KIM = LZ_DIAL + 0.004 * S
kim_bac = box((0.026 * S, 0.004 * S, 0.0025 * S), (LX - 0.013 * S, LY, KZ_KIM), name="KimNamCham_Bac")
assign(kim_bac, M_DO)
kim_nam = box((0.026 * S, 0.004 * S, 0.0025 * S), (LX + 0.013 * S, LY, KZ_KIM), name="KimNamCham_Nam")
assign(kim_nam, M_INOX)
kim_chi = box((0.0026 * S, 0.106 * S, 0.0018 * S), (LX, LY, KZ_KIM + 0.0018 * S), name="KimChiDai")
assign(kim_chi, M_DEN)
truc_kim = cyl(0.0035 * S, 0.005 * S, (LX, LY, KZ_KIM + 0.001 * S), verts=20, name="TrucKimLB")
assign(truc_kim, M_INOX)
kim_lb_mesh = cl.join([kim_bac, kim_nam, kim_chi, truc_kim], "KimLaBan_Mesh")

# ==================================================================== 4. DÂY NỐI MẠCH ĐIỆN
tube("DayNoi_Xam", catmull([(PX + 0.042 * S, PY - PD / 2 - 0.014 * S, 0.028 * S),
                            (-0.08 * S, -0.05 * S, 0.008 * S), (BX - 0.045 * S, BY - 0.018 * S, 0.025 * S)]),
     0.0026 * S, M_DAY_XAM)
tube("DayNoi_Do", catmull([(BX + 0.045 * S, BY - 0.018 * S, 0.025 * S),
                           (0.08 * S, -0.13 * S, 0.008 * S), (LX + 0.020 * S, LY - 0.042 * S, 0.042 * S)]),
     0.0026 * S, M_DAY_DO)
tube("DayNoi_XanhLa", catmull([(PX + 0.068 * S, PY - PD / 2 - 0.014 * S, 0.028 * S),
                               (0.01 * S, 0.03 * S, 0.008 * S), (LX - 0.025 * S, LY - 0.042 * S, 0.042 * S)]),
     0.0026 * S, M_XANH_LA)
tube("DayNguon_AC", catmull([(PX - PW / 2, PY + 0.02 * S, 0.022 * S),
                             (PX - PW / 2 - 0.045 * S, PY + 0.04 * S, 0.006 * S),
                             (PX - PW / 2 - 0.075 * S, PY + 0.09 * S, 0.004 * S)]),
     0.0032 * S, M_DEN)

# ==================================================================== 5. CÂY NÚT CHO UNITY
n_nguon = empty("NguonDien", (PX, PY, 0))
n_num = empty("NumChinhDong", (KX, KY, KZ))
n_led = empty("ManHinhLED", (PX - 0.009 * S, PY - PD / 2 - 0.0025 * S, 0.0655 * S))
n_bt = empty("BienTro", (BX, BY, 0))
n_chay = empty("ConChay", (BX, BY, 0.058 * S))
n_khung = empty("KhungDayLaBan", (LX, LY, 0))
n_kim_lb = empty("KimLaBan", (LX, LY, KZ_KIM))
n_day = empty("DayNoi", (0, 0, 0))

n_khung["loai"] = "ostet"
n_khung["k_tan_per_A"] = float(params.get("k_tan_per_A", 25.0))
n_khung["I45_A"] = float(params.get("I45_A", 0.04))
n_khung["I_max_A"] = float(params.get("I_max_A", 0.18))
n_khung["U_max_V"] = float(params.get("U_max_V", 5.1))
n_khung["R_vong_m"] = float(params.get("R_vong_m_est", 0.095))
n_khung["N_vong"] = int(params.get("N_vong_est", 200))
n_khung["B0_uT"] = float(params.get("B0_uT_est", 52.9))
n_khung["R_mach_ohm"] = float(params.get("R_mach_ohm_est", 29.0))

bpy.context.view_layer.update()


def attach(child, parent):
    child.parent = parent
    child.matrix_parent_inverse = parent.matrix_world.inverted()


for o in [nguon_box, panel_face] + nguon_sub:
    attach(o, n_nguon)
for o in bpy.data.objects:
    if o.name == "QuaiXach":
        attach(o, n_nguon)
attach(num_mesh, n_num)
attach(n_num, n_nguon)
attach(n_led, n_nguon)

attach(de_bt, n_bt)
for o in bt_parts:
    attach(o, n_bt)
attach(con_chay_mesh, n_chay)
attach(n_chay, n_bt)

attach(kim_lb_mesh, n_kim_lb)
attach(n_kim_lb, n_khung)
for o in [de_lb_all, cuon_dong, vong_mica, tru_lb, hop_lb, mat_lb, kinh_lb, c_xl, c_do, c_den]:
    attach(o, n_khung)

for o in list(scene.objects):
    if o.type == "MESH" and o.parent is None:
        attach(o, n_day)

# ==================================================================== 6. XUẤT GLB & RENDER SOÁT HÌNH
for o in scene.objects:
    o.select_set(o.type in ("MESH", "EMPTY"))
out = os.path.abspath(args.out)
os.makedirs(os.path.dirname(out), exist_ok=True)
bpy.ops.export_scene.gltf(
    filepath=out,
    export_format="GLB",
    use_selection=True,
    export_yup=True,
    export_apply=True,
    export_extras=True,
    export_image_format="JPEG",
    export_jpeg_quality=90,
)
tris = sum(len(p.vertices) - 2 for o in scene.objects if o.type == "MESH" for p in o.data.polygons)
print(f"XONG OSTET GLB: {out} ({os.path.getsize(out)/1024:.0f} kB, ~{tris} tam giác)")

if args.preview:
    views = {"truoc": (0.0, -1.0, 0.35), "xien": (0.65, -0.75, 0.42), "sau": (0.0, 1.0, 0.35), "tren": (0.0, -0.10, 1.0)}
    cl.preview(scene, os.path.abspath(args.preview), (0.0, 0.0, 0.105 * S), 0.21 * S, views=views, res=(640, 480), samples=48)
    if args.thumb:
        os.makedirs(os.path.dirname(os.path.abspath(args.thumb)), exist_ok=True)
        cam = scene.camera
        target = Vector((0.0, 0.0, 0.105 * S))
        cam.location = target + Vector((0.25, -0.88, 0.45)).normalized() * (0.72 * S)
        cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.resolution_x, scene.render.resolution_y = 512, 512
        scene.render.filepath = os.path.abspath(args.thumb)
        bpy.ops.render.render(write_still=True)
        print("THUMB:", scene.render.filepath)
