"""Dựng mô hình 3D thí nghiệm Định luật Boyle bằng Blender, xuất GLB chuẩn AR Lab.

Dựng theo cấu tạo thật quan sát từ 5 góc quay trong 02_Video_Goc/Boyle/:
  - Cụm bơm nén khí quay tay bên trái (-X): đế gang, thân đứng, bánh đà 4 nan
    cùng tay nắm gỗ (Empty `BanhDa` xoay được quanh tâm trục), cụm van đỉnh (`TayBien`),
    ống cao su kem + ống silicon xanh nối vào đỉnh ống trái.
  - Cụm hai ống thông nhau + thước 0-30 cm + áp kế Bourdon bên phải (+X):
    đế gang xanh-xám, hai ống thuỷ tinh đứng, thước chia độ ở giữa,
    áp kế mặt 0-4 (x10^5 Pa) vỏ gỉ nâu, ống silicon xanh nối từ đỉnh ống phải tới áp kế.
  - Các nút chuyển động cho Unity điều khiển:
    `BanhDa`, `TayBien`, `MucNuocTrai`, `MucNuocPhai`, `CotKhi`, `KimApKe`.
  - Lưu `extras` thông số vật lí thật từ `ket_qua_boyle.json` lên nút `CumBoyle`.

Chạy (từ gốc repo):
  D:/Blender/blender.exe -b --factory-startup -P pipeline/4_dung_3d/boyle_blender.py -- \
      --params work/phan-tich/boyle/ket_qua_boyle.json \
      --out experiments/boyle/model/scene.glb \
      --thumb experiments/boyle/media/thumb.png \
      --preview work/boyle

Hệ trục Blender: +Z lên, mặt trước nhìn về -Y, -X là bên trái người đứng trước; đáy ở z = 0.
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


def gen_ruler_png(path: str):
    w, h = 256, 1024
    img = Image.new("RGB", (w, h), (225, 222, 212))
    d = ImageDraw.Draw(img)
    f_big = get_font(44)
    # Vạch 0..30 cm từ trên xuống dưới (lề trên 40, lề dưới 40)
    y0, y1 = 44, h - 44
    for mm in range(0, 301, 5):
        y = y0 + (y1 - y0) * (mm / 300.0)
        if mm % 50 == 0:
            length = 110
            thick = 6
        elif mm % 10 == 0:
            length = 72
            thick = 4
        else:
            length = 42
            thick = 2
        d.line([(w - length, y), (w - 8, y)], fill=(25, 25, 25), width=thick)
        if mm % 100 == 0:
            d.text((18, y - 24), str(mm // 10), fill=(20, 20, 20), font=f_big)
    img.save(path)


def gen_gauge_png(path: str):
    sz = 512
    cx, cy = sz // 2, sz // 2
    img = Image.new("RGB", (sz, sz), (232, 228, 210))
    d = ImageDraw.Draw(img)
    d.ellipse((14, 14, sz - 14, sz - 14), outline=(60, 55, 50), width=5)
    f_num = get_font(42)
    f_sub = get_font(24)

    # Thang 0..4 (x10^5 Pa) trải 270°: 0 ở 225° (7h30), quay CW tới 4 ở -45° (4h30)
    # Chú ý trên ảnh PIL (y xuống): góc toán học theta -> (cos(theta), -sin(theta))
    for step in range(0, 41):
        val = step / 10.0
        deg = 225.0 - val * 67.5
        rad = math.radians(deg)
        ux, uy = math.cos(rad), -math.sin(rad)
        r_out = 212
        r_in = 172 if step % 10 == 0 else (184 if step % 5 == 0 else 196)
        w_line = 6 if step % 10 == 0 else (4 if step % 5 == 0 else 2)
        d.line([(cx + r_in * ux, cy + r_in * uy), (cx + r_out * ux, cy + r_out * uy)], fill=(25, 25, 25), width=w_line)
        if step % 10 == 0:
            rt = 136
            tx, ty = cx + rt * ux, cy + rt * uy
            txt = str(int(val))
            bb = d.textbbox((0, 0), txt, font=f_num)
            d.text((tx - (bb[2] - bb[0]) / 2, ty - (bb[3] - bb[1]) / 2 - 4), txt, fill=(20, 20, 20), font=f_num)

    d.text((cx - 48, cy - 60), "x10^5 Pa", fill=(40, 40, 40), font=f_sub)
    d.text((cx - 64, cy + 72), "AP KE BOYLE", fill=(70, 55, 45), font=get_font(20))
    img.save(path)


if "--gen-tex" in sys.argv:
    td = sys.argv[sys.argv.index("--gen-tex") + 1]
    os.makedirs(td, exist_ok=True)
    gen_ruler_png(os.path.join(td, "thuoc_boyle.png"))
    gen_gauge_png(os.path.join(td, "mat_ap_ke.png"))
    sys.exit(0)

import bpy
import bmesh
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import chat_lieu as cl  # noqa: E402

argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
ap = argparse.ArgumentParser()
ap.add_argument("--scale", type=float, default=1.0, help="tỉ lệ kích thước (mặc định 1.0 = mét)")
ap.add_argument("--params", default="", help="đường dẫn ket_qua_boyle.json")
ap.add_argument("--out", default="experiments/boyle/model/scene.glb")
ap.add_argument("--thumb", default="experiments/boyle/media/thumb.png")
ap.add_argument("--preview", default="")
ap.add_argument("--tex", default="work/boyle/tex")
ap.add_argument("--tex-size", type=int, default=512)
# Bố trí trên bàn đo từ khung "Trên" của video 5 góc (05/12/2026): cả 2 cụm đặt chéo, không song song mép bàn.
ap.add_argument("--xoay-bom", type=float, default=28.0, help="góc xoay cụm bơm quanh trục đứng (độ, dương = ngược chiều kim đồng hồ nhìn từ trên)")
ap.add_argument("--xoay-gia", type=float, default=-32.0, help="góc xoay giá 2 ống + áp kế quanh trục đứng (độ)")
args = ap.parse_args(argv)
S = args.scale

params = {
    "p_atm_kPa": 101.325,
    "h_khi_0_cm": 21.45,
    "h_chet_cm": 0.5,
    "pV_const_kPa_cm": 2425.7,
    "p_abs_max_kPa": 160.93,
}
if args.params and os.path.isfile(args.params):
    with open(args.params, "r", encoding="utf-8") as f:
        params.update(json.load(f))

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
os.makedirs(os.path.abspath(args.tex), exist_ok=True)
ruler_png = os.path.join(os.path.abspath(args.tex), "thuoc_boyle.png")
gauge_png = os.path.join(os.path.abspath(args.tex), "mat_ap_ke.png")
if HAS_PIL:
    gen_ruler_png(ruler_png)
    gen_gauge_png(gauge_png)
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


def make_uv_disc(name, radius, loc, rot, mat, verts=48):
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
M_ONG = cl.simple("OngThuyTinh", cl.lin((0.86, 0.92, 0.94)), 0.05, 0.06, alpha=0.22, ior=1.48)
M_KINH_DH = cl.simple("MatKinhDongHo", cl.lin((0.90, 0.93, 0.95)), 0.05, 0.05, alpha=0.14, ior=1.48)
M_NUOC = cl.simple("NuocTrong", cl.lin((0.28, 0.62, 0.85)), 0.0, 0.08, alpha=0.52, ior=1.33)
M_MENISCUS = cl.simple("MatThoangNuoc", cl.lin((0.08, 0.24, 0.36)), 0.1, 0.18, alpha=0.88)
M_KHI = cl.simple("CotKhiTrong", cl.lin((0.40, 0.82, 0.95)), 0.0, 0.2, alpha=0.18)
M_INOX = cl.simple("InoxBac", cl.lin((0.78, 0.80, 0.82)), 0.95, 0.25)
M_CAOSU = cl.simple("CaoSuDen", (0.02, 0.02, 0.02), 0.0, 0.7)
M_KEM = cl.simple("OngCaoSuKem", cl.lin((0.90, 0.87, 0.72)), 0.0, 0.55)
M_XANH = cl.simple("OngSiliconXanh", cl.lin((0.06, 0.38, 0.82)), 0.0, 0.35)
M_KIM = cl.simple("KimDen", (0.02, 0.02, 0.02), 0.2, 0.35)
M_NHAN = cl.simple("NhanBac", cl.lin((0.72, 0.74, 0.74)), 0.7, 0.35)
M_THUOC = cl.tex_image("ThuocBoyle", ruler_png, roughness=0.55)
M_MAT_DH = cl.tex_image("MatApKe", gauge_png, roughness=0.55)

# ==================================================================== 1. CỤM BƠM TAY QUAY (-X)
BX, BY = -0.145 * S, 0.0
bom_parts = []
de_bom = box((0.175 * S, 0.140 * S, 0.018 * S), (BX, BY, 0.014 * S), name="DeBom")
bevel(de_bom, 0.003 * S)
bom_parts.append(de_bom)
for sx in (-0.072 * S, 0.072 * S):
    for sy in (-0.056 * S, 0.056 * S):
        bom_parts.append(cyl(0.012 * S, 0.010 * S, (BX + sx, BY + sy, 0.005 * S), verts=16, name="ChanBom"))

than_bom = box((0.072 * S, 0.068 * S, 0.175 * S), (BX, BY, 0.023 * S + 0.0875 * S), name="ThanBom")
bevel(than_bom, 0.003 * S)
bom_parts.append(than_bom)
nap_bom = box((0.084 * S, 0.080 * S, 0.012 * S), (BX, BY, 0.200 * S), name="NapBom")
bevel(nap_bom, 0.002 * S)
bom_parts.append(nap_bom)
truc_do = cyl(0.014 * S, 0.056 * S, (BX, BY - 0.036 * S, 0.148 * S), rot=(math.pi / 2, 0, 0), verts=24, name="TrucDo")
bom_parts.append(truc_do)

cum_bom_mesh = cl.join(bom_parts, "CumBom_Mesh")
cl.bake(cum_bom_mesh, "GangSonBom", cl.son_xanh_xam, size=args.tex_size, outdir=args.tex)

nhan_bom = box((0.080 * S, 0.003 * S, 0.028 * S), (BX, BY - 0.050 * S, 0.024 * S), rot=(-0.3, 0, 0), name="NhanBom")
assign(nhan_bom, M_NHAN)
cut_bom = cyl(0.006 * S, 0.024 * S, (BX, BY + 0.028 * S, 0.212 * S), rot=(math.pi / 2, 0, 0), verts=16, name="CutBom")
assign(cut_bom, M_INOX)

# Bánh đà 4 nan + tay nắm gỗ (Empty pivot ở tâm trục quay)
W_Z = 0.148 * S
W_Y = -0.058 * S
W_R = 0.104 * S
bpy.ops.mesh.primitive_torus_add(major_radius=W_R - 0.008 * S, minor_radius=0.009 * S, major_segments=64, minor_segments=16,
                                 location=(BX, W_Y, W_Z), rotation=(math.pi / 2, 0, 0))
vanh = active()
vanh.name = "VanhBanhDa"
vanh.scale = (1.0, 1.0, 1.35)
bpy.ops.object.transform_apply(scale=True)
smooth(vanh)
wheel_parts = [vanh, cyl(0.020 * S, 0.022 * S, (BX, W_Y, W_Z), rot=(math.pi / 2, 0, 0), verts=24, name="MoayO")]
for k in range(4):
    ang = k * math.pi / 2.0 + math.pi / 4.0
    cx_n = BX + math.cos(ang) * (W_R * 0.48)
    cz_n = W_Z + math.sin(ang) * (W_R * 0.48)
    nan = box((W_R * 0.88, 0.010 * S, 0.013 * S), (cx_n, W_Y, cz_n), rot=(0, -ang, 0), name=f"Nan_{k}")
    bevel(nan, 0.002 * S)
    wheel_parts.append(nan)
banh_da_mesh = cl.join(wheel_parts, "BanhDa_KimLoai")
cl.bake(banh_da_mesh, "GangBanhDa", cl.son_xanh_xam, size=args.tex_size, outdir=args.tex)

# Tay nắm gỗ tại góc nan 0 (cách tâm 0.082 m)
hx = BX + (W_R - 0.022 * S) * math.cos(math.pi / 4.0)
hz = W_Z + (W_R - 0.022 * S) * math.sin(math.pi / 4.0)
tay_cam = cyl(0.0085 * S, 0.056 * S, (hx, W_Y - 0.032 * S, hz), rot=(math.pi / 2, 0, 0), verts=24, name="TayCamGo")
smooth(tay_cam)
cl.bake(tay_cam, "GoTayQuay", cl.go_tay_quay, size=256, outdir=args.tex)

# Van đỉnh bơm (TayBien)
tay_bien_mesh = cyl(0.006 * S, 0.032 * S, (BX, BY, 0.214 * S), verts=16, name="TayBien_Truc")
assign(tay_bien_mesh, M_INOX)

# ==================================================================== 2. CỤM BOYLE (+X)
CX = 0.135 * S
XL, XR = 0.055 * S, 0.135 * S
GX, GZ = 0.225 * S, 0.105 * S
boyle_base = []
de_boyle = box((0.265 * S, 0.105 * S, 0.018 * S), (CX, 0, 0.014 * S), name="DeBoyle")
bevel(de_boyle, 0.003 * S)
boyle_base.append(de_boyle)
for sx in (-0.115 * S, 0.115 * S):
    for sy in (-0.042 * S, 0.042 * S):
        boyle_base.append(cyl(0.010 * S, 0.010 * S, (CX + sx, sy, 0.005 * S), verts=16, name="ChanBoyle"))
co_dh = cyl(0.008 * S, 0.052 * S, (GX, 0, 0.045 * S), verts=16, name="CoDongHo")
boyle_base.append(co_dh)
cum_boyle_mesh = cl.join(boyle_base, "CumBoyle_De")
cl.bake(cum_boyle_mesh, "GangSonBoyle", cl.son_xanh_xam, size=args.tex_size, outdir=args.tex)

# 2 vòng đệm cao su chân ống & nút trên
for tx in (XL, XR):
    d1 = cyl(0.023 * S, 0.008 * S, (tx, 0, 0.024 * S), verts=32, name="DemOng")
    assign(d1, M_CAOSU)

# 2 ống thuỷ tinh đứng (đáy z=0.024, đỉnh z=0.276 -> chiều cao lòng ống = 0.246 m)
TUBE_Z0 = 0.024 * S
TUBE_H = 0.250 * S
TUBE_R = 0.020 * S
for name, tx in (("OngTrai", XL), ("OngPhai", XR)):
    ong = cyl(TUBE_R, TUBE_H, (tx, 0, TUBE_Z0 + TUBE_H / 2), verts=48, name=name)
    smooth(ong, 80)
    assign(ong, M_ONG)
    cap = cyl(TUBE_R * 0.95, 0.012 * S, (tx, 0, TUBE_Z0 + TUBE_H + 0.004 * S), verts=32, name=f"Nap_{name}")
    smooth(cap, 80)
    assign(cap, M_ONG)

# Đai kẹp kim loại & Thước 0-30 cm ở giữa (x=0.095 m)
dai = box((0.125 * S, 0.045 * S, 0.010 * S), (0.095 * S, 0, 0.236 * S), name="DaiKepOng")
assign(dai, M_INOX)
thuoc_nen = box((0.026 * S, 0.006 * S, 0.252 * S), (0.095 * S, -0.004 * S, 0.148 * S), name="ThanThuoc")
assign(thuoc_nen, M_NHAN)
# Mặt trước thước dán PNG vạch chia 0..30 cm (quay về -Y -> rot = (pi/2, 0, 0))
thuoc_mat = make_uv_plane("MatThuoc", 0.025 * S, 0.250 * S, (0.095 * S, -0.0074 * S, 0.148 * S), (math.pi / 2, 0, 0), M_THUOC)

# Đồng hồ áp kế Bourdon
vo_dh = cyl(0.046 * S, 0.040 * S, (GX, 0, GZ), rot=(math.pi / 2, 0, 0), verts=64, name="VoApKe")
bevel(vo_dh, 0.002 * S)
smooth(vo_dh)
vit_dh = cyl(0.004 * S, 0.008 * S, (GX, 0, GZ + 0.048 * S), verts=12, name="VitApKe")
vo_dh_g = cl.join([vo_dh, vit_dh], "VoApKe_Gi")
cl.bake(vo_dh_g, "GangGiApKe", cl.gang_gi_nau, size=args.tex_size, outdir=args.tex)

mat_dh = make_uv_disc("MatSoApKe", 0.040 * S, (GX, -0.0205 * S, GZ), (math.pi / 2, 0, 0), M_MAT_DH)
kinh_dh = cyl(0.042 * S, 0.003 * S, (GX, -0.0235 * S, GZ), rot=(math.pi / 2, 0, 0), verts=48, name="KinhApKe")
assign(kinh_dh, M_KINH_DH)

# Kim áp kế (đưa đỉnh về gốc cục bộ (0,0,0) quanh tâm mặt số (GX, -0.022 * S, GZ))
kim_p1 = box((0.036 * S, 0.0018 * S, 0.0032 * S), (GX + 0.013 * S, -0.022 * S, GZ), name="KimThan")
kim_p2 = cyl(0.004 * S, 0.0022 * S, (GX, -0.022 * S, GZ), rot=(math.pi / 2, 0, 0), verts=20, name="KimTruc")
kim_mesh = cl.join([kim_p1, kim_p2], "KimApKe_Mesh")
for v in kim_mesh.data.vertices:
    v.co.x -= GX
    v.co.y -= -0.022 * S
    v.co.z -= GZ
kim_mesh.location = (0, 0, 0)
assign(kim_mesh, M_KIM)

# Ống nối: (1) Bơm -> đỉnh ống trái; (2) Đỉnh ống phải -> đáy áp kế; (3) thông đáy 2 ống
# Điểm của ống tính sẵn theo bố trí chéo (2 cụm sẽ xoay ở mục 4), nên ống không bị đứt khi xoay cụm.
XOAY_BOM = math.radians(args.xoay_bom)
XOAY_GIA = math.radians(args.xoay_gia)


def xoay_quanh(p, tam, goc):
    dx, dy = p[0] - tam[0], p[1] - tam[1]
    c, s_ = math.cos(goc), math.sin(goc)
    return (tam[0] + dx * c - dy * s_, tam[1] + dx * s_ + dy * c, p[2])


def P_bom(p):
    return xoay_quanh(p, (BX, BY), XOAY_BOM)


def P_gia(p):
    return xoay_quanh(p, (CX, 0.0), XOAY_GIA)


def P_giua(p):
    a, b = P_bom(p), P_gia(p)
    return ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, p[2])


ong_noi = [
    tube("OngBom_Kem", catmull([P_bom((BX, 0.032 * S, 0.212 * S)), P_bom((BX + 0.02 * S, 0.075 * S, 0.255 * S)),
                                P_giua((-0.02 * S, 0.07 * S, 0.215 * S)), P_gia((0.015 * S, 0.03 * S, 0.195 * S))]),
         0.0055 * S, M_KEM),
    tube("OngBom_Xanh", catmull([P_gia(p) for p in [(0.015 * S, 0.03 * S, 0.195 * S), (0.035 * S, 0.015 * S, 0.245 * S),
                                                    (XL - 0.020 * S, 0.0, 0.268 * S)]]),
         0.0040 * S, M_XANH),
    tube("OngApKe_Xanh", catmull([P_gia(p) for p in [(XR + 0.020 * S, 0.0, 0.268 * S), (XR + 0.045 * S, 0.015 * S, 0.220 * S),
                                                     (XR + 0.035 * S, 0.022 * S, 0.115 * S), (GX - 0.015 * S, 0.015 * S, 0.045 * S),
                                                     (GX, 0.0, 0.038 * S)]]),
         0.0038 * S, M_XANH),
    tube("OngThongDay", [P_gia((XL, 0.0, 0.026 * S)), P_gia((XR, 0.0, 0.026 * S))], 0.0045 * S, M_XANH),
]

# ==================================================================== 3. MỰC NƯỚC & CỘT KHÍ (cao chuẩn 1.0 m để Unity scale.y trực tiếp!)
# Khi scale = 1.0 trong Blender thì cột cao 1.0 m từ z=0..1; đặt mặc định z_scale = 0.090 m (tương ứng trạng thái ban đầu)
def make_fluid_column(name, x, z_pivot, direction_z, height_init, r, mat_body, mat_cap=None):
    parts = []
    body = cyl(r, 1.0, (x, 0, z_pivot + direction_z * 0.5), verts=36, name=f"{name}_Body")
    smooth(body, 60)
    assign(body, mat_body)
    parts.append(body)
    if mat_cap is not None:
        cap = cyl(r * 1.01, 0.012, (x, 0, z_pivot + direction_z * 0.994), verts=36, name=f"{name}_Meniscus")
        assign(cap, mat_cap)
        parts.append(cap)
    joined = cl.join(parts, f"{name}_Mesh")
    # Đưa origin của mesh về đúng (0, 0, 0) cục bộ dưới Empty `name` tại (x, 0, z_pivot)
    for v in joined.data.vertices:
        v.co.x -= x
        v.co.z -= z_pivot
    joined.location = (0, 0, 0)
    piv = empty(name, (x, 0, z_pivot))
    joined.parent = piv
    piv.scale = (1.0, 1.0, height_init)
    return piv


h_l0 = 0.088 * S
h_r0 = 0.078 * S
h_khi0 = (TUBE_H - 0.004 * S) - h_r0
piv_nuoc_trai = make_fluid_column("MucNuocTrai", XL, TUBE_Z0, +1.0, h_l0, TUBE_R * 0.85, M_NUOC, M_MENISCUS)
piv_nuoc_phai = make_fluid_column("MucNuocPhai", XR, TUBE_Z0, +1.0, h_r0, TUBE_R * 0.85, M_NUOC, M_MENISCUS)
piv_cot_khi = make_fluid_column("CotKhi", XR, TUBE_Z0 + TUBE_H - 0.004 * S, -1.0, h_khi0, TUBE_R * 0.78, M_KHI)

# ==================================================================== 4. CẤU TRÚC CÂY NÚT CHO UNITY
n_bom = empty("CumBom", (BX, BY, 0))
n_banh = empty("BanhDa", (BX, W_Y, W_Z))
n_tay = empty("TayBien", (BX, BY, 0.198 * S))
n_boyle = empty("CumBoyle", (CX, 0, 0))
n_kim = empty("KimApKe", (GX, -0.022 * S, GZ))

n_boyle["loai"] = "boyle"
n_boyle["h_ong_m"] = round(TUBE_H, 4)
n_boyle["h_trai_0_m"] = round(h_l0, 4)
n_boyle["h_phai_0_m"] = round(h_r0, 4)
n_boyle["h_khi_0_cm"] = float(params.get("h_khi_0_cm", 21.45))
n_boyle["h_chet_cm"] = float(params.get("h_chet_cm", 0.5))
n_boyle["p_atm_kPa"] = float(params.get("p_atm_kPa", 101.325))
n_boyle["pV_const_kPa_cm"] = float(params.get("pV_const_kPa_cm", 2425.7))
n_boyle["p_abs_max_kPa"] = float(params.get("p_abs_max_kPa", 160.93))
n_boyle["goc_kim_0_deg"] = 225.0
n_boyle["goc_kim_0_unity_deg"] = 135.0
n_boyle["deg_per_100kpa"] = 67.5

bpy.context.view_layer.update()


def attach(child, parent):
    child.parent = parent
    child.matrix_parent_inverse = parent.matrix_world.inverted()


for o in (cum_bom_mesh, nhan_bom, cut_bom):
    attach(o, n_bom)
for o in (banh_da_mesh, tay_cam):
    attach(o, n_banh)
attach(tay_bien_mesh, n_tay)
attach(n_banh, n_bom)
attach(n_tay, n_bom)
kim_mesh.parent = n_kim
attach(n_kim, n_boyle)
bpy.context.view_layer.update()
# Đặt hướng ban đầu kim chỉ vạch 1.0 x 10^5 Pa (225 - 67.5 = 157.5° -> áp suất khí quyển thực)
n_kim.rotation_euler = (0.0, -math.radians(157.5), 0.0)
for o in (piv_nuoc_trai, piv_nuoc_phai, piv_cot_khi):
    attach(o, n_boyle)
for o in list(scene.objects):
    if o.type == "MESH" and o.parent is None and o not in ong_noi:
        attach(o, n_boyle)

# Xoay 2 cụm theo bố trí thật (con cháu đi theo; trục cục bộ của BanhDa, Kim, MucNuoc… giữ nguyên cho Unity)
n_bom.rotation_euler = (0.0, 0.0, XOAY_BOM)
n_boyle.rotation_euler = (0.0, 0.0, XOAY_GIA)
bpy.context.view_layer.update()
for o in ong_noi:   # ống đã tính ở toạ độ sau khi xoay
    attach(o, n_boyle)
bpy.context.view_layer.update()

# ==================================================================== 5. XUẤT GLB & RENDER SOÁT HÌNH
for o in scene.objects:
    o.select_set(o.type in ("MESH", "EMPTY"))
out = os.path.abspath(args.out)
os.makedirs(os.path.dirname(out), exist_ok=True)
bpy.ops.export_scene.gltf(
    filepath=out,
    export_format="GLB",
    use_selection=True,
    export_yup=True,
    export_apply=False,  # giữ nguyên scale mặc định trên các pivot MucNuoc* & CotKhi
    export_extras=True,
    export_image_format="JPEG",
    export_jpeg_quality=90,
)
tris = sum(len(p.vertices) - 2 for o in scene.objects if o.type == "MESH" for p in o.data.polygons)
print(f"XONG BOYLE GLB: {out} ({os.path.getsize(out)/1024:.0f} kB, ~{tris} tam giác)")

if args.preview:
    views = {"truoc": (0.0, -1.0, 0.25), "xien": (0.65, -0.75, 0.35), "sau": (0.0, 1.0, 0.25), "tren": (0.0, -0.15, 1.0)}
    cl.preview(scene, os.path.abspath(args.preview), (0.02 * S, 0, 0.13 * S), 0.21 * S, views=views, res=(640, 480), samples=48)
    # Render thumb.png 512x512 góc xiên đẹp
    if args.thumb:
        os.makedirs(os.path.dirname(os.path.abspath(args.thumb)), exist_ok=True)
        cam = scene.camera
        target = Vector((0.02 * S, 0, 0.13 * S))
        cam.location = target + Vector((0.28, -0.88, 0.36)).normalized() * (0.74 * S)
        cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.resolution_x, scene.render.resolution_y = 512, 512
        scene.render.filepath = os.path.abspath(args.thumb)
        bpy.ops.render.render(write_still=True)
        print("THUMB:", scene.render.filepath)
