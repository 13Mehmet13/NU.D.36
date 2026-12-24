# NU.D.36 oyununun 3B modelleri. Çalıştırma:
#   blender -b -P Kaynak/modeller.py
# Eksenler (Blender): burun -Y, yukarı +Z, sağ kanat -X. FBX çıktısında Unity'de burun +Z olur.
# Oyunda insan, gerçek bayrak, arma ya da siyasi sembol yoktur: hiçbir modele işaret konmaz.
import bpy, bmesh, math, os, random, sys
from mathutils import Vector

KOK = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CIKTI = os.environ.get("CIK") or os.path.join(KOK, "Assets", "Resources", "Modeller")
os.makedirs(CIKTI, exist_ok=True)
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pisir as P_
DOKU = os.environ.get("CIK") or os.path.join(KOK, "Assets", "Resources", "Doku", "Model")
TAU = math.tau

RENK = {
    "sari": ((0.55, 0.36, 0.03), 0.0, 0.5), "kaporta": ((0.6, 0.6, 0.61), 1.0, 0.27), "dusman": ((0.2, 0.22, 0.22), 0.0, 0.5), "oluk": ((0.25, 0.27, 0.28), 0.6, 0.55),  # ad: (rgb, metalik, pürüzlülük)
    "govde_kirmizi": ((0.42, 0.035, 0.025), 0.0, 0.42),
    "kanat_krem": ((0.78, 0.69, 0.47), 0.0, 0.55),
    "motor_metal": ((0.23, 0.23, 0.24), 0.9, 0.42),
    "celik": ((0.45, 0.46, 0.48), 1.0, 0.30),
    "pirinc": ((0.55, 0.38, 0.14), 1.0, 0.35),
    "lastik": ((0.012, 0.012, 0.012), 0.0, 0.85),
    "ahsap": ((0.23, 0.10, 0.035), 0.0, 0.35),
    "deri": ((0.10, 0.045, 0.02), 0.0, 0.6),
    "cam": ((0.55, 0.70, 0.75), 0.0, 0.05),
    "koyu": ((0.02, 0.02, 0.022), 0.2, 0.7),
    "kadran": ((0.86, 0.83, 0.72), 0.0, 0.5),
    "kamuflaj": ((0.12, 0.15, 0.07), 0.0, 0.6),
    "kamuflaj2": ((0.16, 0.10, 0.045), 0.0, 0.6),
    "gri": ((0.20, 0.23, 0.25), 0.1, 0.55),
    "gri_koyu": ((0.08, 0.10, 0.11), 0.2, 0.6),
    "alt_mavi": ((0.35, 0.48, 0.55), 0.0, 0.55),
    "pas": ((0.22, 0.08, 0.035), 0.5, 0.75),
    "tas": ((0.30, 0.26, 0.22), 0.0, 0.9),
    "siva": ((0.66, 0.60, 0.48), 0.0, 0.9),
    "kiremit": ((0.30, 0.07, 0.035), 0.0, 0.8),
    "yaprak": ((0.030, 0.075, 0.022), 0.0, 0.85),
    "yaprak2": ((0.052, 0.105, 0.028), 0.0, 0.85),
    "isik": ((1.0, 0.92, 0.65), 0.0, 0.3),
    "ic_yesil": ((0.16, 0.21, 0.13), 0.0, 0.55), "panel_siyah": ((0.02, 0.02, 0.022), 0.0, 0.5), "kirmizi": ((0.5, 0.03, 0.02), 0.0, 0.35),
}

def mat(ad):
    m = bpy.data.materials.get(ad)
    if m:
        return m
    m = bpy.data.materials.new(ad)
    m.use_nodes = True
    rgb, met, pur = RENK[ad]
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*rgb, 1)
    b.inputs["Metallic"].default_value = met
    b.inputs["Roughness"].default_value = pur
    m.diffuse_color = (*rgb, 1)
    return m

def nesne(ad, v, f, m, yumusak=True):
    me = bpy.data.meshes.new(ad)
    me.from_pydata([tuple(p) for p in v], [], f)
    me.update()
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(ad, me)
    bpy.context.collection.objects.link(o)
    me.materials.append(mat(m))
    for p in me.polygons:
        p.use_smooth = yumusak
    if yumusak:
        me.set_sharp_from_angle(angle=math.radians(38))
    return o

def loft(ad, halkalar, m, kapali=True, yumusak=True):
    """Aynı nokta sayılı halkaları birbirine bağlar; uçları kapatır."""
    n = len(halkalar[0]); v = [p for h in halkalar for p in h]; f = []
    for i in range(len(halkalar) - 1):
        a, b = i * n, (i + 1) * n
        for j in range(n):
            k = (j + 1) % n
            f.append((a + j, a + k, b + k, b + j))
    if kapali:
        f.append(tuple(range(n))[::-1])
        f.append(tuple((len(halkalar) - 1) * n + j for j in range(n)))
    return nesne(ad, v, f, m, yumusak)

def elips(y, rx, rz, z0, n=28, us=2.4, x0=0.0):
    h = []
    for j in range(n):
        a = TAU * j / n
        c, s = math.cos(a), math.sin(a)
        h.append(Vector((x0 + rx * math.copysign(abs(c) ** (2 / us), c), y, z0 + rz * math.copysign(abs(s) ** (2 / us), s))))
    return h

def govde(ad, kesitler, m, n=28, us=2.4):
    # Kesitler arası Catmull-Rom: gövde hattı kırık değil, sürekli eğri olur
    ks = []; K = [kesitler[0]] + list(kesitler) + [kesitler[-1]]
    for i in range(1, len(K) - 2):
        a, b, c, d = K[i - 1:i + 3]; adim = max(2, int(abs(c[0] - b[0]) / .16))
        for j in range(adim):
            t = j / adim
            ks.append(tuple(b[k] + (c[k] - b[k]) * t if k == 0 else max(.004, .5 * (2 * b[k] + (c[k] - a[k]) * t + (2 * a[k] - 5 * b[k] + 4 * c[k] - d[k]) * t * t + (3 * b[k] - a[k] - 3 * c[k] + d[k]) * t ** 3)) for k in range(4)))
    ks.append(kesitler[-1])
    return loft(ad, [elips(y, rx, rz, z, n, us) for y, rx, rz, z in ks], m)

def tup(ad, a, b, r, m, n=10, r2=None, yumusak=True):
    a, b = Vector(a), Vector(b); d = (b - a).normalized()
    u = d.orthogonal().normalized(); w = d.cross(u)
    r2 = r if r2 is None else r2
    halka = lambda p, rr: [p + (u * math.cos(TAU * j / n) + w * math.sin(TAU * j / n)) * rr for j in range(n)]
    return loft(ad, [halka(a, r), halka(b, r2)], m, True, yumusak)

def kutu(ad, merkez, boyut, m, pah=0.0, don=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, vec=boyut, verts=bm.verts)
    if pah > 0:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=pah, segments=2, affect='EDGES', profile=0.5)
    me = bpy.data.meshes.new(ad); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(ad, me); bpy.context.collection.objects.link(o)
    me.materials.append(mat(m))
    o.location = merkez
    if don:
        o.rotation_euler = don
    return o

def halka_torus(ad, merkez, R, r, m, eksen='X', n=28, k=10):
    halkalar = []
    for i in range(n + 1):
        a = TAU * i / n
        h = []
        for j in range(k):
            b = TAU * j / k
            rr = R + r * math.cos(b); yan = r * math.sin(b)
            if eksen == 'X': p = Vector((yan, rr * math.cos(a), rr * math.sin(a)))
            elif eksen == 'Y': p = Vector((rr * math.cos(a), yan, rr * math.sin(a)))
            else: p = Vector((rr * math.cos(a), rr * math.sin(a), yan))
            h.append(p + Vector(merkez))
        halkalar.append(h)
    return loft(ad, halkalar, m, False)

def profil(n=12, t=0.11, x0=0.0, x1=1.0):
    """Kanat kesiti: veter oranı x (0 hücum kenarı) ve kalınlık. x0..x1 dilimi alınır."""
    def yz(x):
        yt = 5 * t * (0.2969 * math.sqrt(x) - 0.126 * x - 0.3516 * x ** 2 + 0.2843 * x ** 3 - 0.1036 * x ** 4)
        kam = 0.05 * x * (1 - x)
        return kam + yt, kam - yt * 0.55
    xs = [x0 + (x1 - x0) * (1 - math.cos(math.pi * i / n)) / 2 for i in range(n + 1)]
    return [(x, yz(x)[0]) for x in xs] + [(x, yz(x)[1]) for x in xs[::-1]]

def kanat(ad, m, istasyonlar, x0=0.0, x1=1.0, nervur=0.0, t=0.11):
    """istasyonlar: (x, hücum_kenarı_y, veter, z). nervur>0 ise kumaş kaplamada nervür sırtları."""
    halkalar = []
    ist = []
    for a, b in zip(istasyonlar, istasyonlar[1:]):
        adim = max(1, int(abs(b[0] - a[0]) / (nervur / 2))) if nervur else 1
        for i in range(adim):
            u = i / adim
            ist.append(tuple(a[k] + (b[k] - a[k]) * u for k in range(4)))
    ist.append(istasyonlar[-1])
    for i, (x, y, veter, z) in enumerate(ist):
        sirt = 1.0 if not nervur or i % 2 == 0 else 0.86
        halkalar.append([Vector((x, y + px * veter, z + pz * veter * sirt)) for px, pz in profil(12, t, x0, x1)])
    return loft(ad, halkalar, m, True, True)

def yuzey_dikey(ad, m, kontur, kalinlik, x=0.0):
    """y-z düzlemindeki konturu x yönünde kalınlaştırır (dümen, dikey kuyruk)."""
    a = [Vector((x - kalinlik / 2, y, z)) for y, z in kontur]
    b = [Vector((x + kalinlik / 2, y, z)) for y, z in kontur]
    return loft(ad, [a, b], m, True, False)

def yuzey_yatay(ad, m, kontur, kalinlik, z=0.0):
    a = [Vector((x, y, z - kalinlik / 2)) for x, y in kontur]
    b = [Vector((x, y, z + kalinlik / 2)) for x, y in kontur]
    return loft(ad, [a, b], m, True, False)

def mil_ayarla(o, mil):
    """Nesnenin merkez noktasını (pivot) verilen dünya noktasına taşır."""
    bpy.context.view_layer.update()
    o.data.transform(o.matrix_world)
    o.matrix_world.identity()
    o.data.transform(__import__("mathutils").Matrix.Translation(-Vector(mil)))
    o.location = mil

def birlestir(parcalar, ad, mil=(0, 0, 0)):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.update()
    for p in parcalar:
        p.data.transform(p.matrix_world); p.matrix_world.identity()
        p.select_set(True)
    bpy.context.view_layer.objects.active = parcalar[0]
    if len(parcalar) > 1:
        bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = ad; o.data.name = ad
    mil_ayarla(o, mil)
    return o

def uv_ac():
    for o in bpy.context.scene.objects:
        if o.type != 'MESH':
            continue
        me = o.data
        if not me.uv_layers:
            me.uv_layers.new(name="UVMap")
        uv = me.uv_layers[0].data
        for p in me.polygons:  # kutu izdüşümü: 1 UV birimi = 1 metre
            n = p.normal
            eks = max(range(3), key=lambda i: abs(n[i]))
            for li in p.loop_indices:
                c = me.vertices[me.loops[li].vertex_index].co + o.location
                uv[li].uv = [(c.y, c.z), (c.x, c.z), (c.x, c.y)][eks]

def temizle():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def aktar(ad, boy=0, ucak=False):
    bpy.context.view_layer.update()
    if boy: P_.pisir(ad, DOKU, boy, ucak)
    else: uv_ac()
    bpy.ops.export_scene.fbx(filepath=os.path.join(CIKTI, ad + ".fbx"), use_selection=False,
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False)
    ucgen = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.context.scene.objects if o.type == 'MESH')
    print("MODEL", ad, "ucgen", ucgen)

def tekerlek(ad, x, y, z, R, parcalar):
    parcalar += [halka_torus(ad, (x, y, z), R * 0.74, R * 0.26, "lastik", 'X', 32, 12),
                 tup(ad + "g", (x - R * .17, y, z), (x + R * .17, y, z), R * .55, "kanat_krem", 24),
                 tup(ad + "p", (x - R * .26, y, z), (x + R * .26, y, z), R * .12, "celik", 12)]

# --------------------------------------------------------------------------- Nu.D.36
def plaka(ad, m, kontur, kalinlik, eksen, yer=0.0):
    """Yuvarlatılmış kenarlı ince yüzey (kuyruk, dümen). kontur: eksen X ise (y,z), Z ise (x,y)."""
    cx = sum(p[0] for p in kontur) / len(kontur); cy = sum(p[1] for p in kontur) / len(kontur); h = []
    for u, k in [(-.5, .90), (-.42, .955), (-.22, .99), (0, 1.0), (.22, .99), (.42, .955), (.5, .90)]:
        nokta = [(cx + (a - cx) * k, cy + (b - cy) * k) for a, b in kontur]
        h.append([Vector((yer + u * kalinlik, a, b)) if eksen == 'X' else Vector((a, b, yer + u * kalinlik)) for a, b in nokta])
    return loft(ad, h, m)

def yumusat(kontur, tur=2):
    for _ in range(tur):
        kontur = [q for i in range(len(kontur)) for a, b in [(kontur[i], kontur[(i + 1) % len(kontur)])] for q in [(a[0] * .75 + b[0] * .25, a[1] * .75 + b[1] * .25), (a[0] * .25 + b[0] * .75, a[1] * .25 + b[1] * .75)]]
    return kontur

def dikme(ad, a, b, veter, m, incelik=.34):
    """Akış yönüne (Y) uzamış damla kesitli dikme"""
    a, b = Vector(a), Vector(b); d = (b - a).normalized(); e = Vector((0, 1, 0)); e = (e - d * e.dot(d)).normalized(); w = d.cross(e); L = (b - a).length; hs = []
    for t, k in [(0, .55), (.06, .9), (.2, 1), (.8, 1), (.94, .9), (1, .55)]:
        p = a + d * L * t; hs.append([p + e * (veter * k * (.5 * math.cos(TAU * j / 16) + .12 * math.cos(2 * TAU * j / 16))) + w * (veter * incelik * k * .5 * math.sin(TAU * j / 16)) for j in range(16)])
    return loft(ad, hs, m)

def oy(hedef, kesici):
    """Boole çıkarma: açık kokpit"""
    bpy.context.view_layer.update(); mo = hedef.modifiers.new("oy", "BOOLEAN"); mo.operation = "DIFFERENCE"; mo.solver = "EXACT"; mo.object = kesici
    try: mo.material_mode = "TRANSFER"
    except Exception: pass
    bpy.context.view_layer.objects.active = hedef; bpy.ops.object.modifier_apply(modifier="oy"); bpy.data.objects.remove(kesici)
    for p in hedef.data.polygons: p.use_smooth = True
    hedef.data.set_sharp_from_angle(angle=math.radians(38))

def agiz(ad, yk, rx, ry, z, r, m, n=96, us=8.0):
    """Kokpit ağzını çepeçevre dolaşan kesintisiz deri fitil"""
    k = []
    for i in range(n):
        a = TAU * i / n; c, s_ = math.cos(a), math.sin(a); x = rx * math.copysign(abs(c) ** (2 / us), c); k.append(Vector((x, yk + ry * math.copysign(abs(s_) ** (2 / us), s_), z(x))))
    hs = []
    for i in range(n + 1):
        p = k[i % n]; t = (k[(i + 1) % n] - k[i - 1 if i % n else n - 1]).normalized(); y = Vector((0, 0, 1)); y = (y - t * y.dot(t)).normalized(); w = t.cross(y)
        hs.append([p + (w * math.cos(TAU * j / 12) + y * math.sin(TAU * j / 12)) * r for j in range(12)])
    return [loft(ad, hs, m, False)]

def gosterge(S, x, y, z, r, aci, m="kadran"):
    S += [tup("kyuz", (x, y, z), (x, y + .006, z), r, "koyu", 24), halka_torus("kcer", (x, y + .008, z), r, .006, "celik", 'Y', 24, 6)]
    for i in range(10):
        a = -2.3 + i * .51; d = Vector((math.sin(a), 0, math.cos(a))); S.append(tup("cizik", Vector((x, y + .008, z)) + d * r * .72, Vector((x, y + .008, z)) + d * r * .92, .0022, "kadran", 4))
    d = Vector((math.sin(aci), 0, math.cos(aci))); S.append(tup("ibre", Vector((x, y + .010, z)) - d * r * .2, Vector((x, y + .010, z)) + d * r * .68, .0028, "kadran", 5))

def nud36():
    temizle(); random.seed(36); S = []
    # Gövde tek sürekli kabuk; iki açık kokpit gerçekten oyulur
    g = govde("g", [(-2.92, .455, .465, 1.20), (-2.45, .465, .52, 1.215), (-1.7, .45, .585, 1.25), (-.8, .435, .61, 1.265), (.3, .405, .595, 1.285), (1.2, .33, .51, 1.33), (2.2, .215, .365, 1.39), (3.2, .105, .22, 1.44), (3.86, .035, .13, 1.47)], "govde_kirmizi", 64, 2.55)
    for yk in (-.77, .57):
        k = loft("kes", [[Vector((x, y, z)) for x, y in [(.265 * math.copysign(abs(math.cos(TAU * i / 40)) ** .25, math.cos(TAU * i / 40)), yk + .36 * math.copysign(abs(math.sin(TAU * i / 40)) ** .25, math.sin(TAU * i / 40))) for i in range(40)]] for z in (.98, 2.6)], "gri_koyu")
        oy(g, k)
    S.append(g)
    # Motor arkası parlak sac kaporta, ara halka ve soğutma ızgaraları
    S.append(govde("kap", [(-2.96, .472, .482, 1.20), (-2.90, .488, .498, 1.20), (-2.45, .478, .533, 1.215), (-2.12, .472, .560, 1.232)], "kaporta", 64, 2.55))
    for i in range(3): S.append(halka_torus("mandal", (0, -2.86 + i * .33, 1.205 + i * .012), .497 + i * .012, .006, "celik", 'Y', 48, 6))
    for s in (-1, 1):
        for i in range(7): S.append(kutu("izgara", (s * .478, -2.72 + i * .075, 1.33), (.022, .012, .20), "koyu", .004, (0, 0, s * .5)))
    ust = lambda y: 1.265 + .61 - max(0, y + .8) * .012 - max(0, -y - .8) * .045
    for no, yk in enumerate((-.77, .57)):
        zt = ust(yk); S += agiz("kenar", yk, .272, .368, lambda x: zt - .30 * x * x * 1.9 + .004, .026, "deri")
        S += [kutu("taban", (0, yk, 1.0), (.50, .70, .03), "ahsap"), kutu("minder", (0, yk + .12, 1.27), (.38, .36, .09), "deri", .035), kutu("arkalik", (0, yk + .32, 1.52), (.38, .06, .46), "deri", .03, (.16, 0, 0)), kutu("koltuk", (0, yk + .13, 1.21), (.42, .40, .05), "gri", .015)]
        for s in (-1, 1): S += [kutu("kemer", (s * .10, yk + .265, 1.56), (.045, .012, .40), "siva", .003, (.16, 0, 0)), kutu("kemer2", (s * .11, yk + .10, 1.325), (.045, .30, .010), "siva", .003), kutu("toka", (s * .11, yk + .0, 1.332), (.06, .045, .014), "celik", .004), tup("pedal", (s * .10, yk - .30, 1.10), (s * .10, yk - .34, 1.24), .014, "celik", 8), tup("boru", (s * .245, yk - .36, 1.45), (s * .245, yk + .36, 1.38), .013, "gri", 8)]
        S += [tup("lovye", (0, yk - .06, 1.02), (0, yk - .03, 1.52), .013, "celik"), tup("kabza", (0, yk - .03, 1.50), (0, yk - .025, 1.63), .021, "koyu", 12), tup("koruk", (0, yk - .06, 1.02), (0, yk - .055, 1.10), .05, "deri", 14, .02), kutu("gazyuva", (-.235, yk - .12, 1.55), (.03, .16, .10), "gri", .008), tup("gaz", (-.225, yk - .13, 1.56), (-.205, yk - .16, 1.67), .007, "celik", 6), tup("gaztop", (-.205, yk - .16, 1.665), (-.205, yk - .165, 1.70), .017, "govde_kirmizi", 10)]
        S.append(kutu("panel", (0, yk - .335, 1.66), (.47, .022, .25), "ahsap", .008))
        for ix, (px, pz, r) in enumerate([(-.155, 1.715, .046), (-.05, 1.72, .046), (.055, 1.72, .046), (.158, 1.71, .042), (-.11, 1.615, .036), (0, 1.61, .036), (.11, 1.615, .036)]): gosterge(S, px, yk - .322, pz, r, -2.0 + ix * .63)
        # Üç parçalı cam siper
        z0 = zt - .015; y0 = yk - .40; kose = [(-.235, y0 + .13), (-.115, y0), (.115, y0), (.235, y0 + .13)]
        for (xa, ya), (xb, yb) in zip(kose, kose[1:]):
            za, zb = z0 - .33 * xa * xa, z0 - .33 * xb * xb; ha = .15 if abs(xa) > .2 else .25; hb = .15 if abs(xb) > .2 else .25; p = [Vector((xa, ya, za)), Vector((xb, yb, zb)), Vector((xb * .92, yb + .085, zb + hb)), Vector((xa * .92, ya + .085, za + ha))]; S.append(nesne("cam", p, [(0, 1, 2, 3)], "cam", False))
            S += [tup("cer", p[i], p[(i + 1) % 4], .0075, "celik", 8) for i in range(4)]
    S += [kutu("basucu", (0, 1.02, ust(1.0) - .055), (.20, .26, .10), "deri", .045), tup("dep", (0, -2.02, 1.80), (0, -2.02, 1.86), .05, "pirinc", 18), tup("dep2", (0, -2.02, 1.86), (0, -2.02, 1.875), .035, "celik", 6)]
    # Motor: 9 silindirli yıldız
    C = Vector((0, -3.10, 1.2)); S += [tup("karter", (0, -3.26, 1.2), (0, -2.93, 1.2), .23, "gri", 36), tup("on", (0, -3.38, 1.2), (0, -3.26, 1.2), .10, "gri", 36, .22), halka_torus("flans", (0, -3.26, 1.2), .225, .014, "celik", 'Y', 40, 8), halka_torus("kolektor", (0, -2.99, 1.2), .475, .036, "pas", 'Y', 64, 14)]
    for i in range(18):
        a = TAU * i / 18; S.append(tup("civata", (.205 * math.cos(a), -3.285, 1.2 + .205 * math.sin(a)), (.205 * math.cos(a), -3.26, 1.2 + .205 * math.sin(a)), .010, "celik", 6))
    for i in range(9):
        a = TAU * i / 9 + math.pi / 2; d = Vector((math.cos(a), 0, math.sin(a))); yn = d.cross(Vector((0, 1, 0))); S.append(tup("sil", C + d * .19, C + d * .565, .072, "motor_metal", 20))
        for k in range(16): r = .245 + k * .0195; S.append(tup("kn", C + d * r, C + d * (r + .0065), .101 if k < 11 else .112, "motor_metal", 24, yumusak=False))
        S += [tup("kafa", C + d * .555, C + d * .605, .100, "motor_metal", 24, .062)]
        for s in (-1, 1):
            S += [kutu("kulbutor", C + d * .605 + yn * s * .055, (.052, .13, .052), "celik", .012, (0, -a, 0)), tup("cubuk", C + d * .20 + yn * s * .040 + Vector((0, -.135, 0)), C + d * .60 + yn * s * .056 + Vector((0, -.055, 0)), .0095, "celik", 8), tup("buji", C + d * .54 + yn * s * .10, C + d * .56 + yn * s * .135, .012, "kadran", 8), tup("kablo", C + d * .56 + yn * s * .135, C + d * .26 + yn * s * .09 + Vector((0, .05, 0)), .0045, "koyu", 5)]
        S += [tup("emme", C + d * .22 + yn * .10 + Vector((0, .10, 0)), C + d * .55 + yn * .075 + Vector((0, .05, 0)), .022, "gri_koyu", 10), tup("egz", C + d * .54 + Vector((0, .06, 0)), C + d * .475 + Vector((0, .11, 0)), .026, "pas", 10)]
    S += [tup("eb", (.30, -2.96, .86), (.43, -2.6, .72), .050, "pas", 16), tup("eb", (.43, -2.6, .72), (.45, -1.55, .69), .050, "pas", 16), tup("eb2", (.45, -1.55, .69), (.47, -1.36, .665), .050, "koyu", 16, .054)]
    for y in (-2.45, -1.75): S.append(tup("kelepce", (.435, y - .02, .717), (.436, y + .02, .715), .056, "celik", 16))
    # Kanatlar
    def yari(isaret, yb, veter, z0, yarim, dih, ic):
        z = lambda x: z0 + abs(x) * dih; u = [(ic, 0, 1), (yarim - .85, 0, 1), (yarim - .55, .012, .975), (yarim - .34, .045, .915), (yarim - .19, .10, .815), (yarim - .09, .175, .68), (yarim - .03, .27, .50), (yarim, .38, .28)]
        return [(isaret * x, yb + dy * veter, veter * k, z(x)) for x, dy, k in u], z
    UY, AY, UZ, AZ = -1.95, -1.62, 2.30, .86; kc = {}
    S.append(kanat("orta", "kaporta", [(-.46, UY, 1.18, UZ), (.46, UY, 1.18, UZ)], t=.135))              # orta kesit: yakıt deposu
    S += [tup("depo", (.0, UY + .45, UZ + .10), (0, UY + .45, UZ + .16), .04, "pirinc", 16), tup("depogos", (.2, UY + .2, UZ - .02), (.2, UY + .2, UZ - .15), .014, "cam", 10)]
    for s in (-1, 1):
        ist, z = yari(s, UY, 1.50, UZ, 4.87, .035, .455); S.append(kanat("ust", "kanat_krem", ist, nervur=.34)); ist, z = yari(s, AY, 1.35, AZ, 4.25, .045, .36)
        S.append(kanat("alt", "kanat_krem", [(s * .36, AY, 1.35, z(.36)), (s * 2.08, AY, 1.35, z(2.08))], nervur=.34)); S.append(kanat("alton", "kanat_krem", [(s * 2.08, AY, 1.35, z(2.08))] + ist[1:], 0, .735, nervur=.34)); S.append(kanat("altar", "kanat_krem", [(s * 3.72, AY + .02, 1.28, z(3.72)), (s * 3.95, AY + .10, 1.12, z(3.95)), (s * 4.12, AY + .20, .90, z(4.12))], .74, 1.0))
        o = kanat("kc", "kanat_krem", [(s * 2.10, AY, 1.35, z(2.1)), (s * 3.70, AY + .012, 1.31, z(3.7))], .748, 1.0, nervur=.34); ad = "Kanatcik_Sag" if s < 0 else "Kanatcik_Sol"; kc[ad] = birlestir([o], ad, (s * 2.9, AY + .748 * 1.335, z(2.9) + .012))
        x = 3.0; uo, ua = Vector((s * x, UY + .30, UZ + x * .035 - .015)), Vector((s * x, UY + 1.02, UZ + x * .035 - .015)); ao, aa = Vector((s * x, AY + .25, AZ + x * .045 + .065)), Vector((s * x, AY + .92, AZ + x * .045 + .055))
        S += [dikme("dk", uo, ao, .105, "govde_kirmizi"), dikme("dk", ua, aa, .105, "govde_kirmizi"), dikme("dk", ua + Vector((0, -.04, -.06)), ao + Vector((0, .05, .06)), .072, "govde_kirmizi")]
        for p in (uo, ua, ao, aa): S.append(kutu("pabuc", p, (.05, .13, .035), "celik", .008))
        ka, ku = Vector((s * .44, AY + .42, AZ + .10)), Vector((s * .46, UY + .52, UZ - .015))
        for a, b in [(ka, uo), (ka + Vector((0, .45, 0)), ua), (ku, ao), (ku + Vector((0, .42, 0)), aa), (uo, aa)]:
            for ky in (-.018, .018): S.append(tup("tel", a + Vector((0, ky, 0)), b + Vector((0, ky, 0)), .0042, "celik", 6))
            S += [tup("gergi", a.lerp(b, .03), a.lerp(b, .075), .011, "pirinc", 8), tup("gergi", a.lerp(b, .925), a.lerp(b, .97), .011, "pirinc", 8)]
        S += [dikme("kb", (s * .36, -1.60, 1.68), (s * .43, -1.68, UZ), .075, "govde_kirmizi"), dikme("kb", (s * .36, -1.18, 1.70), (s * .43, -.98, UZ), .075, "govde_kirmizi"), dikme("kb", (s * .36, -1.60, 1.68), (s * .43, -.98, UZ), .050, "govde_kirmizi")]
        # İniş takımı: amortisörlü bacak, bez kaplı teker
        tx = s * .90; S += [dikme("bc", (s * .36, -2.10, .84), (tx, -1.84, .38), .085, "govde_kirmizi"), dikme("bc", (s * .36, -1.10, .80), (tx, -1.82, .38), .070, "govde_kirmizi"), tup("amor", (s * .37, -1.86, .86), (s * .66, -1.84, .60), .036, "gri", 14), tup("amor2", (s * .66, -1.84, .60), (tx, -1.83, .39), .022, "celik", 12), dikme("ding", (s * .02, -1.82, .56), (tx, -1.83, .36), .060, "celik")]
        X = s * 1.0; S += [halka_torus("lst", (X, -1.83, .36), .275, .085, "lastik", 'X', 48, 16), halka_torus("jant", (X, -1.83, .36), .205, .022, "celik", 'X', 40, 8), tup("kapak", (X, -1.83, .36), (X + s * .062, -1.83, .36), .205, "govde_kirmizi", 40, .055), tup("kapak", (X, -1.83, .36), (X - s * .055, -1.83, .36), .205, "govde_kirmizi", 40, .055), tup("somun", (X + s * .05, -1.83, .36), (X + s * .085, -1.83, .36), .028, "celik", 8)]
        S += [tup("lamba", (s * 4.82, -1.42, 2.47), (s * 4.885, -1.42, 2.47), .035, "isik", 14, .012), kutu("basamak", (s * .50, -.25, .96 + .02), (.30, .62, .012), "koyu", .004)]
        # Kuyruk
        S.append(plaka("stab", "kanat_krem", yumusat([(s * .05, 2.70), (s * .62, 2.80), (s * 1.22, 3.00), (s * 1.46, 3.24), (s * 1.44, 3.405), (s * .8, 3.405), (s * .05, 3.405)], 1), .075, 'Z', 1.47)); S += [dikme("kst", (s * .85, 3.12, 1.44), (s * .07, 3.12, 1.24), .045, "govde_kirmizi")]
        for ky in (2.98, 3.30): S.append(tup("tel", (s * 1.02, ky, 1.50), (s * .01, 3.34, 2.14), .0035, "celik", 5))
    irt = [plaka("irt", "kanat_krem", yumusat([(s * .10, 3.425), (s * .8, 3.425), (s * 1.44, 3.425), (s * 1.47, 3.60), (s * 1.32, 3.84), (s * .85, 3.95), (s * .32, 3.93), (s * .13, 3.72)], 1), .062, 'Z', 1.47) for s in (-1, 1)] + [tup("mil", (-.4, 3.425, 1.47), (.4, 3.425, 1.47), .018, "celik", 10)]
    irtifa = birlestir(irt, "Irtifa_Dumeni", (0, 3.425, 1.47)); S.append(plaka("fin", "govde_kirmizi", yumusat([(2.55, 1.60), (2.95, 1.86), (3.22, 2.20), (3.42, 2.38), (3.53, 2.38), (3.53, 1.9), (3.53, 1.5), (3.0, 1.52)], 1), .085, 'X'))
    dm = [plaka("dm", "govde_kirmizi", yumusat([(3.55, 1.05), (3.55, 1.7), (3.55, 2.37), (3.70, 2.46), (3.92, 2.38), (4.09, 2.12), (4.13, 1.72), (4.04, 1.32), (3.84, 1.07)], 1), .068, 'X')]
    for s in (-1, 1):
        c = bpy.data.curves.new("yz", "FONT"); c.body = "Nu.D.36"; c.size = .135; c.align_x = "CENTER"; c.align_y = "CENTER"; c.extrude = .0012; o = bpy.data.objects.new("yz", c); bpy.context.collection.objects.link(o); o.rotation_euler = (math.pi / 2, 0, s * math.pi / 2); o.location = (s * .0345, 3.835, 1.78); bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o); mw = o.matrix_world.copy(); bpy.data.objects.remove(o); q = bpy.data.objects.new("yz", me); q.matrix_world = mw; bpy.context.collection.objects.link(q); me.materials.clear(); me.materials.append(mat("kadran")); dm.append(q)
    dumen = birlestir(dm, "Dumen", (0, 3.55, 1.5))
    S += [dikme("kizak", (0, 3.10, 1.26), (0, 3.56, .64), .05, "celik"), tup("yay", (0, 3.42, 1.32), (0, 3.52, .72), .025, "gri", 10), halka_torus("kt", (0, 3.60, .57), .07, .04, "lastik", 'X', 28, 12), tup("ktg", (-.03, 3.6, .57), (.03, 3.6, .57), .045, "celik", 16), tup("pitot", (2.98, -1.35, 1.52), (2.98, -1.78, 1.52), .009, "celik", 8), tup("venturi", (.47, -.98, 1.52), (.47, -.80, 1.52), .038, "pirinc", 16, .024)]
    govde_o = birlestir(S, "Nu_D36"); P = []
    for s in (-1, 1):
        hs = []; ist = [(.07, .105, 66, .075), (.16, .135, 58, .062), (.30, .178, 48, .046), (.48, .205, 38, .034), (.68, .205, 31, .025), (.88, .180, 25.5, .018), (1.02, .140, 22, .013), (1.10, .085, 20.5, .009), (1.135, .030, 20, .005)]
        for r, gn, br, kl in ist:
            b = math.radians(br); e = Vector((math.cos(b), math.sin(b), 0)); nr = Vector((-math.sin(b), math.cos(b), 0)); hs.append([Vector((p.x * s, -3.44 + p.y, 1.2 + r * s)) for p in [e * (gn / 2 * math.cos(TAU * j / 20)) + nr * (kl / 2 * math.sin(TAU * j / 20) * (1 + .35 * math.cos(TAU * j / 20))) for j in range(20)]])
        P += [loft("pala", hs[:7], "ahsap"), loft("uc", hs[6:], "pirinc")]
    P += [tup("gobek", (0, -3.50, 1.2), (0, -3.37, 1.2), .105, "ahsap", 28), tup("gflans", (0, -3.525, 1.2), (0, -3.50, 1.2), .085, "celik", 28), tup("kubbe", (0, -3.60, 1.2), (0, -3.52, 1.2), .012, "celik", 28, .05)]
    for i in range(8): a = TAU * i / 8; P.append(tup("cv", (.065 * math.cos(a), -3.54, 1.2 + .065 * math.sin(a)), (.065 * math.cos(a), -3.52, 1.2 + .065 * math.sin(a)), .009, "pirinc", 6))
    pervane = birlestir(P, "Pervane", (0, -3.44, 1.2))
    for o in [pervane, irtifa, dumen, *kc.values()]: o.parent = govde_o
    aktar("Nu_D36", 4096, True)

# ----------------------------------------------------------------- tek kanatlı avcılar
def tek_kanatli(ad, ust, alt, aciklik, veter, burun, kuyruk_ust, takim):
    temizle(); S = []; kambur = 1.0 if takim else .86
    g = govde("g", [(-3.72, .30, .31, 1.6), (-3.45, .385, .42, 1.60), (-2.9, .43, .53, 1.60), (-2.0, .47, .64, 1.62), (-1.0, .49, .74, 1.67), (-.2, .485, .78 * kambur, 1.70), (.7, .43, .72 * kambur, 1.76), (1.8, .32, .54 * kambur, 1.83), (3.0, .19, .36, 1.90), (4.0, .09, .22, 1.95), (4.55, .02, .10, 1.98)], ust, 72, 2.35)
    T0 = 1.70 + .78 * kambur; oy(g, loft("kes", [[Vector((.285 * math.copysign(abs(math.cos(TAU * i / 36)) ** .25, math.cos(TAU * i / 36)), -.28 + .56 * math.copysign(abs(math.sin(TAU * i / 36)) ** .25, math.sin(TAU * i / 36)), z)) for i in range(36)] for z in (1.35, 3.2)], "gri_koyu")); S.append(g)
    # Kokpit içi: koltuk, zırh, panel, nişangâh, lövye
    S += [kutu("minder", (0, .02, 1.66), (.40, .38, .08), "deri", .03), kutu("arkalik", (0, .22, 1.98), (.42, .05, .60), "gri_koyu", .03, (.12, 0, 0)), kutu("bas", (0, .24, 2.42), (.20, .07, .16), "deri", .03), kutu("panel", (0, -.77, 2.16), (.52, .03, .38), "koyu", .01), tup("lovye", (0, -.42, 1.45), (0, -.38, 1.92), .016, "celik"), halka_torus("halka", (0, -.38, 2.0), .07, .013, "koyu", 'Y', 24, 8), kutu("gaz", (-.25, -.35, 2.02), (.03, .20, .09), "gri", .01), tup("gkol", (-.235, -.36, 2.04), (-.21, -.42, 2.16), .008, "celik", 6), kutu("nisan", (0, -.70, 2.40), (.09, .12, .07), "koyu", .015), nesne("cam", [Vector((-.045, -.69, 2.44)), Vector((.045, -.69, 2.44)), Vector((.045, -.62, 2.53)), Vector((-.045, -.62, 2.53))], [(0, 1, 2, 3)], "cam", False)]
    for i, (px, pz) in enumerate([(-.17, 2.24), (0, 2.25), (.17, 2.24), (-.17, 2.10), (0, 2.10), (.17, 2.10)]): gosterge(S, px, -.752, pz, .060, -2 + i * .7)
    # Kanopi: ince çerçeveli gerçek cam
    kes = lambda y, w, h, zb: [Vector((w * math.cos(math.pi * i / 14), y, zb + h * math.sin(math.pi * i / 14) ** .85)) for i in range(15)]; zb = T0 - .10
    K = [kes(-1.02, .20, .06, zb - .01), kes(-.80, .285, .37, zb - .03), kes(-.45, .315, .45, zb - .02), kes(-.05, .315, .46, zb - .02), kes(.32, .30, .40, zb - .02)] + ([] if takim else [kes(.75, .20, .20, zb - .03)])
    for a, b in zip(K, K[1:]): S.append(nesne("cam", a + b, [(j, j + 1, 16 + j, 15 + j) for j in range(14)], "cam", True))
    for h in K[1:]: S += [tup("cr", p, q, .011, "gri_koyu", 10) for p, q in zip(h, h[1:])]
    for a, b in zip(K, K[1:]): S += [tup("cr", a[j], b[j], .010, "gri_koyu", 10) for j in (0, 4, 10, 14)]
    if takim: S.append(govde("sirt", [(.30, .29, .36, T0 - .06), (.8, .27, .28, T0 - .09), (1.6, .19, .16, T0 - .16), (2.7, .07, .06, T0 - .25)], ust, 40, 2.1))
    for s in (-1, 1):                                                              # egzoz ağızları ve is
        S.append(kutu("egzplaka", (s * .435, -2.42, 1.84), (.03, 1.10, .15), "pas", .012, (0, 0, s * .045)))
        for i in range(6): S += [tup("egz", (s * .43, -2.86 + i * .175, 1.85), (s * .515, -2.78 + i * .175, 1.835), .044, "pas", 14, .038), tup("egzi", (s * .513, -2.782 + i * .175, 1.835), (s * .517, -2.778 + i * .175, 1.835), .031, "koyu", 12)]
    h = aciklik / 2; kn = lambda x: 1.16 + max(0, x - 1.2) * .055
    for s in (-1, 1):
        ist = [(.30, -1.78, 1.10), (1.2, -1.72, 1.02), (h * .45, -1.66, .90), (h * .70, -1.56, .74), (h * .85, -1.44, .60), (h * .94, -1.30, .455), (h * .985, -1.14, .30), (h, -.98, .16)]; S.append(kanat("k", ust, [(s * x, y, veter * v, kn(x)) for x, y, v in ist], t=.145))
        S.append(kanat("kanatcik", ust, [(s * h * .56, -1.655 + .004, veter * .842, kn(h * .56)), (s * h * .86, -1.44, veter * .592, kn(h * .86))], .985, 1.012, t=.15)); S.append(govde("kokk", [(-1.9, .05, .05, 1.20), (-1.4, .17, .13, 1.20), (-.2, .18, .15, 1.24), (.9, .05, .05, 1.42)], ust, 20, 2.0)); S[-1].location.x = s * .46
        for x in (1.7, 1.95, 2.2, 2.45) if takim else (1.7, 2.0): S += [tup("nml", (s * x, -1.92, kn(x) + .035), (s * x, -1.55, kn(x) + .035), .024, "koyu", 14), tup("nmlk", (s * x, -1.76, kn(x) + .035), (s * x, -1.60, kn(x) + .035), .045, "gri_koyu", 14)]
        S.append(plaka("stab", ust, yumusat([(s * .05, 3.18), (s * .9, 3.36), (s * 1.62, 3.66), (s * 1.90, 3.93), (s * 1.80, 4.22), (s * 1.0, 4.36), (s * .05, 4.34)], 2), .12, 'Z', 1.98))
        S += [tup("lamba", (s * (h - .10), -1.02, kn(h)), (s * (h - .02), -1.02, kn(h)), .035, "isik", 12, .014), kutu("far", (s * (h * .62), -1.60 + .02, kn(h * .62) + .02), (.30, .05, .11), "koyu", .02)]
        if not takim: S += [kutu("rad", (s * 1.45, -.62, 1.06), (.72, .85, .20), alt, .08), kutu("radag", (s * 1.45, -1.06, 1.05), (.60, .02, .12), "koyu")]
    if takim: S += [govde("rad", [(-.95, .28, .15, .90), (-.6, .31, .19, .89), (.1, .29, .18, .92), (.75, .14, .07, 1.04)], alt, 32, 3.2), kutu("radag", (0, -.965, .90), (.46, .03, .22), "koyu", .03)]
    else: S += [govde("filtre", [(-2.7, .09, .09, 1.02), (-2.4, .12, .12, 1.0), (-1.9, .05, .05, 1.06)], alt, 20, 2)]
    S.append(plaka("fin", ust, yumusat([(2.95, 2.05), (3.6, 2.45), (3.95, 2.95 + kuyruk_ust), (4.22, 3.12 + kuyruk_ust), (4.50, 2.98 + kuyruk_ust), (4.66, 2.5), (4.62, 2.0), (4.40, 1.74), (3.8, 1.9)], 2), .13, 'X'))
    S += [tup("ant", (0, .95, T0 + .10), (0, 1.02, T0 + .66), .019, ust, 8, .008), tup("anttel", (0, 1.02, T0 + .65), (0, 4.10, 3.02 + kuyruk_ust), .003, "koyu", 4), tup("ktb", (0, 3.85, 1.80), (0, 4.02, 1.33), .032, "celik", 12), halka_torus("kt", (0, 4.05, 1.26), .085, .045, "lastik", 'X', 28, 12), tup("pitot", (h * .8, -1.35, 1.36), (h * .8, -1.62, 1.22), .012, "celik", 8), halka_torus("bur", (0, -3.70, 1.6), .315, .014, "celik", 'Y', 48, 8)]
    for o in S:                                                                     # alt yüzeyler ayrı renk
        if o.data.materials and o.data.materials[0].name == ust:
            if alt not in [m.name for m in o.data.materials]: o.data.materials.append(mat(alt))
            ia = [m.name for m in o.data.materials].index(alt)
            for p in o.data.polygons:
                if p.normal.z < -.42 and p.material_index == 0: p.material_index = ia
    gv = birlestir(S, ad); cocuk = []
    if takim:                                                                      # açılır kapanır iniş takımı
        for s in (-1, 1):
            X = s * 1.50; t = [tup("bacak", (X, -1.30, 1.16), (X, -1.36, .52), .055, "gri", 16), tup("piston", (X, -1.36, .60), (X, -1.38, .40), .036, "celik", 14), tup("catal", (X, -1.38, .42), (X - s * .10, -1.38, .40), .035, "celik", 10), kutu("kapak", (X + s * .075, -1.30, .80), (.025, .46, .68), alt, .012), halka_torus("lst", (X - s * .10, -1.38, .40), .30, .10, "lastik", 'X', 48, 16), tup("jant", (X - s * .17, -1.38, .40), (X - s * .03, -1.38, .40), .235, "gri", 32), tup("gb", (X - s * .19, -1.38, .40), (X - s * .02, -1.38, .40), .06, "celik", 16)]
            ad2 = "Takim_Sag" if s < 0 else "Takim_Sol"; cocuk.append(birlestir(t, ad2, (X, -1.30, 1.16)))
    P = []
    for k in range(3):
        a = TAU * k / 3; hs = []
        for r, gn, br, kl in [(.20, .13, 60, .10), (.36, .17, 52, .075), (.62, .235, 41, .045), (.92, .255, 33, .030), (1.22, .215, 27, .020), (1.44, .145, 23, .013), (1.54, .08, 21.5, .009), (1.59, .02, 21, .005)]:
            b = math.radians(br); q = []
            for j in range(18):
                t = TAU * j / 18; u, w = gn / 2 * math.cos(t), kl / 2 * math.sin(t); px = u * math.cos(b) - w * math.sin(b); py = u * math.sin(b) + w * math.cos(b); q.append(Vector((px * math.cos(a) + r * math.sin(a), -3.92 + py, 1.6 + r * math.cos(a) - px * math.sin(a))))
            hs.append(q)
        P += [loft("pala", hs[:6], "koyu"), loft("uc", hs[5:], "sari")]
    P.append(govde("spin", [(-4.34, .012, .012, 1.6), (-4.28, .09, .09, 1.6), (-4.10, .20, .20, 1.6), (-3.88, .275, .275, 1.6), (-3.74, .30, .30, 1.6)], burun, 48, 2.0)); pv = birlestir(P, "Pervane", (0, -3.92, 1.6)); cocuk.append(pv)
    for o in cocuk: o.parent = gv
    aktar(ad, 4096 if takim else 2048, True)

# ------------------------------------------------------------------- kara ve deniz
def civata(S, merkez, R, n, r, eksen, m="celik", boy=.03):
    """Çember üstüne cıvata dizer"""
    c = Vector(merkez)
    for i in range(n):
        a = TAU * i / n; k = Vector((0, math.cos(a), math.sin(a))) if eksen == 'X' else Vector((math.cos(a), 0, math.sin(a))) if eksen == 'Y' else Vector((math.cos(a), math.sin(a), 0))
        d = Vector((1, 0, 0)) if eksen == 'X' else Vector((0, 1, 0)) if eksen == 'Y' else Vector((0, 0, 1)); S.append(tup("civata", c + k * R - d * boy, c + k * R + d * boy, r, m, 6))

def boru(S, noktalar, r, m, n=8):
    for a, b in zip(noktalar, noktalar[1:]): S.append(tup("boru", a, b, r, m, n))

def tank_ayrinti(S):
    for s in (-1, 1):
        x = s * 1.25
        for y in (-1.75, -.85, .05, .95, 1.8):      # lastik bantlı çift teker, cıvatalı göbek
            S.append(halka_torus("lastik", (x + s * .26, y, .45), .335, .045, "lastik", 'X', 26, 8)); civata(S, (x + s * .33, y, .45), .20, 8, .022, 'X', "gri_koyu", .02)
        for y, z, R in ((-2.28, .72, .30), (2.32, .74, .30)):      # cer dişlisi ve istikamet tekeri
            S.append(tup("disli", (x + s * .22, y, z), (x + s * .32, y, z), R, "kamuflaj", 24)); civata(S, (x + s * .30, y, z), R * .98, 14, .035, 'X', "gri_koyu", .05); S.append(tup("gobek", (x + s * .3, y, z), (x + s * .38, y, z), .12, "gri_koyu", 14))
        for y in (-1.1, .1, 1.3): S.append(tup("makara", (x + s * .1, y, 1.0), (x + s * .32, y, 1.0), .10, "gri_koyu", 14))
        for i in range(5): S.append(kutu("etek", (s * 1.57, -1.95 + i * .96, 1.08), (.025, .92, .36), "kamuflaj" if i % 2 else "kamuflaj2", .008))
        for i in range(5): S.append(kutu("mentese", (s * 1.58, -1.95 + i * .96, 1.27), (.04, .10, .05), "celik", .006))
        S.append(kutu("camurluk_on", (x, -2.62, 1.12), (.62, .42, .03), "kamuflaj", .01, (-.5, 0, 0))); S.append(kutu("camurluk_arka", (x, 2.60, 1.13), (.62, .36, .03), "kamuflaj", .01, (.5, 0, 0)))
        S.append(tup("far", (s * .78, -2.42, 1.22), (s * .78, -2.58, 1.22), .11, "gri_koyu", 18)); S.append(tup("cam", (s * .78, -2.58, 1.22), (s * .78, -2.59, 1.22), .095, "isik", 18)); boru(S, [(s * .92, -2.30, 1.12), (s * .92, -2.66, 1.34), (s * .64, -2.66, 1.34), (s * .64, -2.30, 1.12)], .014, "gri_koyu", 6)
        for z in (.68, .86): S.append(tup("kanca", (s * .55, -2.44, z), (s * .55, -2.60, z), .045, "celik", 10))
        S.append(tup("kablo", (s * 1.02, -1.4, 1.46), (s * 1.02, 2.0, 1.46), .022, "gri_koyu", 7)); S.append(halka_torus("kopce", (s * 1.02, -1.5, 1.46), .07, .02, "gri_koyu", 'X', 14, 6))
    for i in range(5): S.append(kutu("yedek_bakla", (-.52 + i * .26, -2.10, 1.30), (.22, .13, .06), "pas", .012, (-.55, 0, 0)))
    S.append(kutu("surucu", (-.45, -1.55, 1.46), (.46, .50, .07), "kamuflaj2", .03)); S.append(kutu("gorus", (-.45, -1.84, 1.45), (.34, .05, .10), "koyu", .01)); S.append(tup("bilye", (.48, -2.03, 1.24), (.48, -2.18, 1.20), .13, "kamuflaj2", 18, .09)); S.append(tup("mg", (.48, -2.15, 1.21), (.48, -2.62, 1.15), .022, "gri_koyu", 10))
    S.append(tup("kurek_sap", (-.94, .1, 1.35), (-.94, 1.0, 1.35), .022, "ahsap", 8)); S.append(kutu("kurek", (-.94, 1.14, 1.35), (.03, .30, .20), "gri_koyu", .01)); S.append(tup("kriko", (.94, -.5, 1.35), (.94, .4, 1.35), .05, "gri_koyu", 10))
    for x in (-.72, -.46): S.append(kutu("bidon", (x, 2.52, 1.42), (.22, .15, .42), "kamuflaj2", .03))
    S.append(kutu("susturucu", (.15, 2.60, 1.02), (.95, .22, .26), "pas", .08)); S.append(tup("rulo", (-.62, 2.05, 1.53), (.62, 2.05, 1.53), .11, "siva", 14))
    for x in (-.4, 0, .4): S.append(kutu("kayis", (x, 2.05, 1.53), (.04, .24, .24), "deri", .01))

def kule_ayrinti(T):
    T.append(tup("mazgal", (-.38, .15, 2.12), (-.38, .15, 2.40), .30, "kamuflaj", 24)); T.append(tup("mazgal_kapak", (-.38, .15, 2.40), (-.38, .15, 2.44), .27, "kamuflaj2", 24)); T.append(halka_torus("ray", (-.38, .15, 2.37), .31, .018, "gri_koyu", 'Z', 26, 6))
    for i in range(7):
        a = TAU * i / 7; T.append(kutu("periskop", (-.38 + .30 * math.cos(a), .15 + .30 * math.sin(a), 2.29), (.05, .13, .07), "koyu", .01, (0, 0, a)))
    T += [kutu("sepet", (0, 1.05, 1.82), (1.25, .42, .40), "kamuflaj2", .05), kutu("sepet_kapak", (0, 1.05, 2.04), (1.28, .45, .04), "kamuflaj", .015), tup("havalandirma", (.02, -.45, 2.10), (.02, -.45, 2.20), .13, "gri_koyu", 18, .09), tup("esmg", (.26, -1.15, 1.80), (.26, -1.62, 1.80), .024, "gri_koyu", 10),
          tup("gomlek", (0, -1.10, 1.78), (0, -1.75, 1.78), .135, "kamuflaj2", 18, .115), tup("mg_govde", (-.38, -.22, 2.56), (-.38, .30, 2.56), .045, "gri_koyu", 10), tup("mg_namlu", (-.38, -.22, 2.56), (-.38, -.95, 2.56), .018, "gri_koyu", 10), tup("mg_ayak", (-.38, .0, 2.40), (-.38, .0, 2.55), .03, "gri_koyu", 8)]
    for y in (-3.38, -3.50): T.append(kutu("fren", (0, y, 1.78), (.30, .05, .14), "koyu", .012))
    for s in (-1, 1):
        for i in range(3): T.append(tup("sis", (s * .92, -.62 + i * .11, 1.98), (s * 1.02, -.76 + i * .11, 2.08), .04, "gri_koyu", 10))
        boru(T, [(s * .93, .15, 1.72), (s * 1.02, .15, 1.72), (s * 1.02, .60, 1.72), (s * .93, .60, 1.72)], .014, "gri_koyu", 6); T.append(kutu("zirh", (s * .97, -.10, 1.72), (.03, .42, .34), "kamuflaj2", .008))

def tank():
    temizle()
    S = []
    for s in (-1, 1):
        x = s * 1.25
        yol = [(-2.55, .75), (-2.2, 1.12), (2.25, 1.12), (2.65, .8), (2.15, .12), (-2.05, .12)]
        S.append(yuzey_dikey("palet", "gri_koyu", yol, .46, x))
        for i in range(len(yol)):
            a, b = Vector((0, *yol[i])), Vector((0, *yol[(i + 1) % len(yol)]))
            adim = int((b - a).length / .16)
            for k in range(adim):
                p = a.lerp(b, (k + .5) / adim)
                S.append(kutu("bakla", (x, p.y, p.z), (.56, .09, .07), "pas", .012, (math.atan2((b - a).z, (b - a).y), 0, 0)))
        for y in (-1.75, -.85, .05, .95, 1.8):
            S.append(tup("teker", (x + s * .24, y, .45), (x + s * .31, y, .45), .36, "kamuflaj", 20))
            S.append(tup("gobek", (x + s * .31, y, .45), (x + s * .35, y, .45), .11, "celik", 12))
        S.append(kutu("camurluk", (x, 0, 1.25), (.62, 4.9, .06), "kamuflaj", .02))
        S.append(kutu("sandik", (x, 1.2, 1.40), (.5, .8, .24), "kamuflaj2", .04))
    S.append(loft("tekne", [[Vector((s * 1.0, y, z)) for s, z in [(-1, .55), (1, .55), (1, zz), (-1, zz)]] for y, zz in [(-2.45, .95), (-1.7, 1.42), (2.2, 1.42), (2.5, 1.15)]], "kamuflaj", True, False))
    for i in range(5):
        S.append(kutu("izgara", (0, 1.35 + i * .17, 1.44), (1.4, .06, .03), "koyu"))
    S.append(tup("egzoz", (.75, 2.45, 1.05), (.75, 2.75, 1.05), .11, "pas", 12))
    tank_ayrinti(S); g = birlestir(S, "Tank")
    T = [loft("kule", [[Vector((x * k, y * k - .15, z)) for x, y in [(-.55, -1.0), (.55, -1.0), (.95, -.3), (.85, .9), (-.85, .9), (-.95, -.3)]] for z, k in [(1.45, 1.0), (2.05, .9), (2.15, .75)]], "kamuflaj", True, False),
         tup("namlu", (0, -1.05, 1.78), (0, -3.3, 1.78), .09, "gri_koyu", 14), tup("agiz", (0, -3.3, 1.78), (0, -3.55, 1.78), .13, "gri_koyu", 14),
         kutu("kalkan", (0, -1.08, 1.78), (.7, .2, .45), "kamuflaj2", .08), tup("kapak", (.35, .25, 2.12), (.35, .25, 2.26), .32, "kamuflaj2", 20),
         tup("anten", (-.6, .6, 2.1), (-.75, 1.0, 3.4), .012, "koyu", 5)]
    kule_ayrinti(T); k = birlestir(T, "Kule", (0, -.15, 1.45))
    k.parent = g
    aktar("Tank", 2048)

def ucaksavar():
    temizle()
    S = [tup("taban", (0, 0, 0), (0, 0, .25), 1.1, "gri_koyu", 24), tup("kaide", (0, 0, .25), (0, 0, 1.0), .42, "gri", 20, .28)]
    for i in range(4):
        a = TAU * i / 4 + .78
        S.append(tup("ayak", (0, 0, .2), (2.0 * math.cos(a), 2.0 * math.sin(a), .08), .09, "gri", 8))
        S.append(tup("pabuc", (2.0 * math.cos(a), 2.0 * math.sin(a), 0), (2.0 * math.cos(a), 2.0 * math.sin(a), .1), .22, "gri_koyu", 12))
    for i in range(26):  # kum torbası siperi
        for kat in range(2):
            a = TAU * (i + kat * .5) / 26
            S.append(kutu("torba", (3.1 * math.cos(a), 3.1 * math.sin(a), .17 + kat * .30), (.36, .78, .30), "siva", .13, (0, 0, a)))
    g = birlestir(S, "Ucaksavar")
    T = [kutu("yatak", (0, 0, 1.2), (.8, .7, .4), "gri", .08), kutu("kalkan", (-.5, -.35, 1.6), (.5, .06, .9), "gri", .02), kutu("kalkan", (.5, -.35, 1.6), (.5, .06, .9), "gri", .02)]
    for x in (-.16, .16):
        T += [tup("namlu", (x, .2, 1.45), (x, -1.9, 2.25), .055, "gri_koyu", 10), tup("huni", (x, -1.9, 2.25), (x, -2.12, 2.33), .085, "koyu", 10, .11),
              kutu("mekanizma", (x, .25, 1.45), (.14, .7, .2), "koyu", .03)]
    t = birlestir(T, "Taret", (0, 0, 1.2))
    t.parent = g
    aktar("Ucaksavar", 1024)

def isildak():
    temizle()
    g = birlestir([tup("kaide", (0, 0, 0), (0, 0, .7), 1.2, "gri_koyu", 24, .9), tup("mil", (0, 0, .7), (0, 0, 1.2), .25, "gri", 16),
                   tup("kol", (-1.15, 0, 1.2), (-1.15, 0, 2.1), .12, "gri", 10), tup("kol", (1.15, 0, 1.2), (1.15, 0, 2.1), .12, "gri", 10),
                   tup("kiris", (-1.15, 0, 1.2), (1.15, 0, 1.2), .12, "gri", 10)], "Isildak")
    k = birlestir([tup("fici", (0, .65, 2.1), (0, -.6, 2.1), .8, "gri", 32, .98), halka_torus("cember", (0, -.62, 2.1), .98, .07, "celik", 'Y', 32, 8),
                   tup("mercek", (0, -.58, 2.1), (0, -.64, 2.1), .92, "isik", 32)], "Kafa", (0, 0, 2.1))
    k.parent = g
    aktar("Isildak", 1024)

def dinleyici():
    temizle()
    S = [tup("kaide", (0, 0, 0), (0, 0, 1.0), .5, "gri_koyu", 16, .3), tup("kiris", (-1.35, 0, 1.6), (1.35, 0, 1.6), .08, "celik", 8),
         tup("dik", (0, 0, 1.0), (0, 0, 2.7), .09, "celik", 8)]
    for x, z in [(-1.35, 1.6), (1.35, 1.6), (0, 2.75), (0, 1.0)]:
        S.append(tup("huni", (x, .5, z), (x, -.9, z + .25), .08, "kamuflaj", 24, .62))
        S.append(halka_torus("agiz", (x, -.9, z + .25), .62, .04, "gri_koyu", 'Y', 28, 6))
    birlestir(S, "Dinleyici")
    aktar("Dinleyici", 1024)

def cikarma_gemisi():
    temizle()
    def kesit(y, w, z0, z1):
        return [Vector((x, y, z)) for x, z in [(-w * .7, z0), (w * .7, z0), (w, z0 + (z1 - z0) * .55), (w, z1), (w - .35, z1), (w - .45, .9), (-w + .45, .9), (-w + .35, z1), (-w, z1), (-w, z0 + (z1 - z0) * .55)]]
    S = [loft("tekne", [kesit(-9, 3.0, -.6, 2.3), kesit(-4, 3.6, -1.0, 2.2), kesit(5, 3.6, -1.0, 2.2), kesit(9, 2.6, -.5, 2.6)], "gri", True, False),
         kutu("kopru", (0, 7.0, 3.0), (3.2, 2.6, 2.2), "gri", .2), kutu("cam", (0, 5.68, 3.6), (2.6, .04, .45), "koyu"),
         tup("baca", (.9, 7.9, 3.9), (.9, 7.9, 5.4), .35, "gri_koyu", 14), tup("direk", (-.9, 7.2, 4.0), (-.9, 7.2, 6.8), .07, "celik", 8)]
    for s in (-1, 1):
        for i in range(14):
            S.append(tup("lumbar", (s * 3.56, -6.5 + i * .9, 1.55), (s * 3.66, -6.5 + i * .9, 1.55), .09, "gri_koyu", 8))
        for i in range(12):
            S.append(tup("puntel", (s * 3.45, -7 + i, 2.2), (s * 3.45, -7 + i, 2.95), .035, "celik", 6))
        S.append(tup("vardavela", (s * 3.45, -7, 2.95), (s * 3.45, 4, 2.95), .03, "celik", 6))
    for s in (-1, 1):
        for i in range(17): S.append(kutu("posta", (s * (3.56 if -4.5 < -8.2 + i * .82 < 5 else 3.30), -8.2 + i * .82, 1.72), (.10, .09, .95), "gri", .02))
        S.append(kutu("yumru", (s * 3.62, .4, 1.18), (.16, 9.2, .16), "gri_koyu", .05)); S.append(kutu("kupeste", (s * 3.42, .4, 2.24), (.34, 9.4, .07), "gri_koyu", .02))
        for y in (-5.4, -2.8, -.2, 2.4): S.append(halka_torus("usturmaca", (s * 3.78, y, .95), .34, .12, "lastik", 'X', 22, 10)); S.append(tup("zincir", (s * 3.72, y, 1.25), (s * 3.55, y, 2.2), .02, "pas", 6))
        for y in (-7.4, -3.6, 1.0, 4.6): S.append(tup("baba", (s * 3.15, y, .9), (s * 3.15, y, 1.22), .09, "gri_koyu", 12)); S.append(tup("baba2", (s * 3.15, y + .3, .9), (s * 3.15, y + .3, 1.22), .09, "gri_koyu", 12))
        # makineli yuvası: kum torbası yerine çelik siper, kundak, namlu, mermi sandığı
        c = (s * 2.35, 5.0); S.append(tup("yuva_taban", (*c, 2.55), (*c, 2.62), .82, "gri_koyu", 26))
        for i in range(26):
            a = TAU * i / 26; S.append(kutu("siper", (c[0] + .80 * math.cos(a), c[1] + .80 * math.sin(a), 3.0), (.04, .215, .80), "gri", 0, (0, 0, a)))
        S.append(halka_torus("agiz", (*c, 3.40), .80, .035, "gri_koyu", 'Z', 28, 6)); S.append(tup("ayak", (*c, 2.62), (*c, 3.55), .09, "gri_koyu", 12)); S.append(kutu("mekanizma", (c[0], c[1], 3.62), (.18, .62, .20), "gri_koyu", .03)); S.append(tup("namlu", (c[0], c[1] - .3, 3.66), (c[0], c[1] - 1.55, 3.92), .035, "koyu", 10)); S.append(tup("destek", (*c, .9), (*c, 2.55), .16, "gri", 12)); S.append(kutu("sandik", (c[0] + s * .17, c[1], 3.60), (.15, .26, .24), "kamuflaj", .02))
        S.append(tup("sal", (s * 1.85, 6.2, 3.35), (s * 1.85, 7.9, 3.35), .24, "siva", 16)); S.append(tup("manika", (s * 1.2, 8.6, 2.4), (s * 1.2, 8.6, 3.2), .13, "gri", 14)); S.append(tup("manika_agzi", (s * 1.2, 8.62, 3.18), (s * 1.2, 8.30, 3.34), .15, "gri", 14, .22))
        boru(S, [(s * 1.5, 5.8, 4.12), (s * 1.5, 5.8, 4.85), (s * 1.5, 8.2, 4.85), (s * 1.5, 8.2, 4.12)], .028, "celik", 6); S.append(tup("rampa_halat", (s * 2.55, -8.95, 2.75), (s * 2.9, -6.9, 2.35), .03, "celik", 7)); S.append(tup("vinc", (s * 2.95, -6.9, 1.2), (s * 2.55, -6.9, 1.2), .24, "gri_koyu", 18))
        S.append(kutu("yan_pencere", (s * 1.62, 6.6, 3.6), (.03, .7, .42), "koyu", .02)); S.append(kutu("kapi", (s * 1.62, 7.7, 2.9), (.05, .72, 1.6), "gri_koyu", .05)); S.append(tup("lamba", (s * 1.5, 5.75, 4.9), (s * 1.5, 5.75, 5.05), .07, "govde_kirmizi" if s < 0 else "yaprak2", 10))
    for i in range(20): S.append(kutu("guverte_dilim", (0, -8.0 + i * .66, .92), (5.6, .06, .035), "gri_koyu", .008))
    for i in range(5): S.append(kutu("on_cam", (-1.04 + i * .52, 5.66, 3.62), (.42, .05, .44), "koyu", .015))
    S += [kutu("siperlik", (0, 5.50, 3.96), (3.0, .42, .05), "gri_koyu", .015), kutu("cati", (0, 7.0, 4.13), (3.4, 2.8, .07), "gri_koyu", .02), tup("projektor", (.2, 6.1, 4.15), (.2, 6.1, 4.5), .05, "celik", 10), tup("projektor2", (.2, 6.25, 4.62), (.2, 5.9, 4.62), .20, "gri_koyu", 20), tup("projektor_cam", (.2, 5.9, 4.62), (.2, 5.88, 4.62), .18, "isik", 20), tup("seren", (-1.7, 7.2, 6.1), (-.1, 7.2, 6.1), .04, "celik", 8), tup("baca_bant", (.9, 7.9, 5.0), (.9, 7.9, 5.2), .365, "koyu", 20), halka_torus("baca_agzi", (.9, 7.9, 5.4), .34, .05, "koyu", 'Z', 20, 8), tup("capa", (0, 8.9, 1.6), (0, 9.15, .9), .07, "pas", 10), kutu("capa_kol", (0, 9.12, .92), (.8, .10, .12), "pas", .03), kutu("ambar", (0, 3.6, 1.05), (1.6, 1.2, .24), "gri_koyu", .05)]
    for y in (6.9, 7.4): boru(S, [(-.9, 7.2, 6.75), (-2.9, y - 3, 2.4)], .012, "koyu", 5)
    g = birlestir(S, "Gemi")
    r = birlestir([kutu("rampa", (0, -9.15, 1.45), (5.2, .28, 2.9), "gri_koyu", .05)] + [kutu("serit", (0, -9.32, .3 + i * .45), (5.0, .08, .09), "pas") for i in range(6)], "Rampa", (0, -9.1, 0.05))
    r.parent = g
    aktar("Gemi", 2048)

def tren():
    temizle()
    S = [kutu("sasi", (0, 0, 1.15), (2.7, 14.5, .35), "koyu", .05), tup("kazan", (0, -6.3, 2.55), (0, 2.6, 2.55), 1.18, "gri_koyu", 40),
         tup("duman_kutusu", (0, -6.95, 2.55), (0, -6.3, 2.55), 1.24, "koyu", 40), tup("kapi", (0, -7.05, 2.55), (0, -6.95, 2.55), .85, "gri_koyu", 32),
         tup("baca", (0, -5.8, 3.6), (0, -5.8, 4.55), .34, "koyu", 24, .46), tup("kubbe", (0, -2.6, 3.5), (0, -2.6, 4.15), .52, "gri_koyu", 24, .35),
         kutu("kabin", (0, 4.6, 3.1), (2.9, 3.6, 3.3), "kamuflaj", .08), kutu("cati", (0, 4.7, 4.85), (3.15, 4.1, .2), "koyu", .09),
         kutu("tampon", (0, -7.35, 1.1), (2.9, .3, .45), "govde_kirmizi", .06), kutu("komurluk", (0, 6.9, 2.2), (2.8, 1.3, 1.7), "koyu", .1)]
    for y in (-5.2, -3.9, -1.4, 1.2):
        S.append(halka_torus("bant", (0, y, 2.55), 1.19, .045, "pirinc", 'Y', 40, 6))
    for s in (-1, 1):
        for y in (3.9, 5.3):
            S.append(kutu("pencere", (s * 1.46, y, 3.7), (.04, .9, .9), "koyu", .1))
        S.append(tup("el", (s * 1.3, -6.2, 3.2), (s * 1.3, 2.8, 3.2), .04, "pirinc", 8))
        for y, R in [(-5.6, .55), (-4.2, .55), (-1.9, .95), (0.4, .95), (2.7, .95), (5.4, .6)]:
            S.append(halka_torus("teker", (s * .85, y, R), R - .09, .09, "koyu", 'X', 32, 8))
            S.append(tup("flans", (s * .78, y, R), (s * .84, y, R), R, "celik", 32))
            for i in range(10):
                a = TAU * i / 10
                S.append(tup("isin", (s * .9, y, R), (s * .9, y + (R - .15) * math.cos(a), R + (R - .15) * math.sin(a)), .045, "govde_kirmizi", 6))
            S.append(tup("gobek", (s * .8, y, R), (s * 1.0, y, R), .16, "celik", 12))
        S.append(tup("biyel", (s * 1.08, -3.2, .85), (s * 1.08, 2.7, .72), .08, "celik", 8))
        S.append(tup("silindir", (s * 1.15, -4.9, 1.05), (s * 1.15, -3.3, 1.05), .36, "gri_koyu", 20))
        S.append(tup("far", (s * 1.0, -7.25, 1.55), (s * 1.0, -7.5, 1.55), .2, "isik", 16))
    civata(S, (0, -7.0, 2.55), 1.12, 28, .035, 'Y', "gri_koyu", .06); civata(S, (0, -7.03, 2.55), .74, 12, .04, 'Y', "celik", .06); S.append(tup("kol", (0, -7.05, 2.55), (0, -7.22, 2.55), .06, "celik", 12)); S.append(kutu("kol2", (0, -7.2, 2.55), (.42, .04, .06), "celik", .01, (0, .6, 0)))
    for z in (2.1, 3.0): S.append(kutu("mentese", (-.45, -7.08, z), (.9, .04, .09), "celik", .01))
    S += [tup("lamba", (0, -6.6, 3.86), (0, -7.0, 3.86), .24, "gri_koyu", 22), tup("lamba_cam", (0, -7.0, 3.86), (0, -7.02, 3.86), .20, "isik", 22), halka_torus("lamba_halka", (0, -7.0, 3.86), .22, .025, "pirinc", 'Y', 22, 8), halka_torus("baca_dudak", (0, -5.8, 4.55), .46, .05, "koyu", 'Z', 28, 8), tup("kum", (0, -4.2, 3.55), (0, -4.2, 4.0), .40, "gri_koyu", 24, .30), tup("duduk", (.35, .9, 3.6), (.35, .9, 4.15), .05, "pirinc", 12), tup("duduk_bas", (.35, .9, 4.15), (.35, .9, 4.35), .08, "pirinc", 14), tup("valf", (-.25, .7, 3.6), (-.25, .7, 4.0), .09, "pirinc", 14), tup("valf2", (0, .7, 3.6), (0, .7, 4.0), .09, "pirinc", 14)]
    for s in (-1, 1):
        S.append(kutu("yuruyus", (s * 1.38, -1.8, 1.92), (.62, 9.4, .06), "koyu", .015)); S.append(kutu("etek", (s * 1.67, -1.8, 1.86), (.03, 9.4, .16), "govde_kirmizi", .008)); S.append(kutu("duman_saci", (s * 1.42, -6.0, 3.0), (.04, 1.9, 1.9), "gri_koyu", .015))
        for y in (-6.1, -4.3, -2.6, -.8, 1.0, 2.6): S.append(tup("dikme", (s * 1.16, y, 3.05), (s * 1.32, y, 3.2), .022, "pirinc", 8))
        S.append(tup("hava_tanki", (s * 1.42, -.9, 2.25), (s * 1.42, 1.5, 2.25), .24, "gri_koyu", 20)); S.append(tup("pompa", (s * 1.40, -2.7, 1.98), (s * 1.40, -2.7, 2.95), .19, "koyu", 18)); S.append(halka_torus("pompa_bant", (s * 1.40, -2.7, 2.5), .19, .03, "celik", 'Z', 18, 6))
        boru(S, [(s * .95, -5.9, 3.2), (s * 1.38, -5.4, 2.5), (s * 1.38, -4.6, 1.4)], .10, "koyu", 14); boru(S, [(s * 1.30, 2.6, 2.7), (s * 1.30, -.2, 2.75), (s * 1.36, -2.6, 2.95)], .035, "pirinc", 8); boru(S, [(s * 1.22, -4.2, 3.6), (s * 1.24, -4.0, 2.2), (s * 1.05, -3.6, 1.0)], .03, "pirinc", 8)
        S.append(tup("krank", (s * 1.02, -3.4, 1.05), (s * 1.10, -1.6, .80), .06, "celik", 10)); S.append(kutu("kizak", (s * 1.15, -3.0, 1.22), (.10, 1.5, .07), "celik", .01)); civata(S, (s * 1.15, -4.92, 1.05), .28, 10, .03, 'Y', "celik", .03)
        S.append(tup("tampon_govde", (s * .95, -7.45, 1.1), (s * .95, -7.85, 1.1), .10, "gri_koyu", 14)); S.append(tup("tampon_disk", (s * .95, -7.85, 1.1), (s * .95, -7.92, 1.1), .26, "celik", 24))
        for i in range(4): S.append(kutu("basamak", (s * 1.52, 3.1, .55 + i * .36), (.24, .42, .035), "koyu", .008))
        for y in (2.92, 3.28): S.append(tup("tutamak", (s * 1.55, y, .5), (s * 1.55, y, 3.0), .02, "pirinc", 8))
        S.append(kutu("pencere_cerceve", (s * 1.47, 4.6, 4.20), (.07, 2.6, .07), "ahsap", .01)); S.append(kutu("pencere_pervaz", (s * 1.50, 4.6, 3.20), (.12, 2.6, .06), "ahsap", .01))
        for i in range(9): S.append(tup("percin", (s * 1.44, 2.95 + i * .41, 1.7), (s * 1.475, 2.95 + i * .41, 1.7), .025, "gri_koyu", 6))
    for i in range(46):       # tenderdeki kömür
        a, b = (i * .618) % 1, (i * .377) % 1; S.append(kutu("komur", (-1.15 + 2.3 * a, 6.42 + .98 * b, 3.05 + .16 * math.sin(i * 2.4)), (.34, .30, .26), "koyu", .07, (i, i * 1.7, i * .6)))
    boru(S, [(.3, -7.5, 1.0), (.32, -7.75, .75), (.3, -7.8, .45)], .035, "lastik", 8); S.append(halka_torus("kanca", (0, -7.68, 1.05), .12, .035, "celik", 'X', 16, 8))
    birlestir(S, "Lokomotif")
    aktar("Lokomotif", 2048)
    temizle()
    S = [kutu("sasi", (0, 0, 1.15), (2.6, 9.4, .3), "koyu", .05), kutu("govde", (0, 0, 2.55), (2.9, 9.0, 2.5), "kamuflaj2", .06),
         govde("cati", [(-4.55, 1.55, .42, 3.82), (4.55, 1.55, .42, 3.82)], "gri_koyu", 24, 2.0)]
    for s in (-1, 1):
        for i in range(16):
            S.append(kutu("tahta", (s * 1.47, -4.3 + i * .575, 2.55), (.05, .06, 2.45), "ahsap"))
        S.append(kutu("kapi", (s * 1.50, 0, 2.45), (.08, 2.2, 2.2), "kamuflaj", .02))
        S.append(tup("kusak", (s * 1.55, -1.0, 1.45), (s * 1.55, 1.0, 3.45), .035, "koyu", 6))
        for y in (-3.4, -2.3, 2.3, 3.4):
            S.append(halka_torus("teker", (s * .85, y, .5), .42, .08, "koyu", 'X', 24, 8))
            S.append(tup("disk", (s * .8, y, .5), (s * .88, y, .5), .42, "pas", 24))
        S.append(tup("tampon", (s * .9, -4.7, 1.15), (s * .9, -5.0, 1.15), .2, "celik", 14))
    for s in (-1, 1):
        S.append(kutu("ray", (s * 1.54, .3, 3.60), (.05, 4.6, .08), "celik", .01)); S.append(tup("kapi_kolu", (s * 1.58, -.85, 2.2), (s * 1.58, -.85, 2.7), .025, "celik", 8)); S.append(kutu("havalandirma", (s * 1.48, 3.3, 3.35), (.05, .8, .34), "koyu", .01))
        for z in (1.5, 3.62): S.append(kutu("kusak_yatay", (s * 1.50, 0, z), (.05, 9.0, .10), "gri_koyu", .01))
        for y in (-4.42, 4.42): S.append(kutu("kose", (s * 1.46, y, 2.55), (.12, .12, 2.5), "gri_koyu", .02))
        for y in (-2.85, 2.85):
            S.append(kutu("boji", (s * 1.0, y, .55), (.10, 2.0, .22), "koyu", .03))
            for k in (-.55, .55): S.append(kutu("dingil", (s * 1.04, y + k, .5), (.16, .30, .30), "gri_koyu", .04)); S.append(tup("yay", (s * 1.02, y + k * .45, .62), (s * 1.02, y + k * .45, .98), .08, "celik", 10))
        S.append(tup("fren_boru", (s * .5, -4.6, .95), (s * .5, 4.6, .95), .035, "koyu", 8)); S.append(tup("tampon_arka", (s * .9, 4.7, 1.15), (s * .9, 5.0, 1.15), .2, "celik", 14))
        for i in range(8): S.append(kutu("merdiven", (s * 1.05, 4.56, 1.5 + i * .30), (.42, .04, .035), "celik", .006))
    for y in (-3, 0, 3): S.append(tup("cati_havalandirma", (0, y, 4.15), (0, y, 4.42), .14, "gri_koyu", 16, .20))
    birlestir(S, "Vagon")
    aktar("Vagon", 2048)

def kopru():
    temizle()
    # 3 kemerli taş köprü: 600 m boyunca (x ekseni), 60 m genişlik, güverte 25 m
    for i in range(3):
        cx = -200 + i * 200
        alt = []; ust = []
        for k in range(25):
            u = k / 24; x = cx - 100 + 200 * u
            alt.append((x, -12 + 30 * math.sin(math.pi * u) ** .65 if 0 < u < 1 else -12))
            ust.append((x, 27))
        def yuz(y):
            return [Vector((x, y, z)) for x, z in alt] + [Vector((x, y, z)) for x, z in ust[::-1]]
        S = [loft("kemer", [yuz(-30), yuz(30)], "tas", True, False),
             kutu("guverte", (cx, 0, 28), (200, 64, 2.4), "tas", .5)]
        for s in (-1, 1):
            S.append(kutu("korkuluk", (cx, s * 30, 31.4), (200, 2.0, 1.2), "tas", .3))
            for k in range(20):
                S.append(kutu("baba", (cx - 95 + k * 10, s * 30, 30), (1.6, 1.6, 2.0), "tas", .2))
        S.append(kutu("ayak", (cx - 100, 0, -2), (14, 74, 36), "tas", 2.0))
        if i == 2:
            S.append(kutu("ayak", (cx + 100, 0, -2), (14, 74, 36), "tas", 2.0))
        birlestir(S, f"Goz{i + 1}", (cx, 0, 10))
    aktar("Kopru")

def yapilar():
    temizle()  # hangar
    kes = lambda y, r: [Vector((r * math.cos(math.pi * i / 20), y, r * .62 * math.sin(math.pi * i / 20))) for i in range(21)]
    S = [loft("tonoz", [kes(-9, 10), kes(9, 10)], "oluk", False, True), loft("arka", [kes(8.9, 10), kes(9.0, 10)], "oluk", True, False)]
    for y in range(-9, 10, 3):
        h = kes(y, 10.08)
        S += [tup("kaburga", a, b, .12, "pas", 6) for a, b in zip(h, h[1:])]
    birlestir(S, "Hangar"); aktar("Hangar", 2048)
    temizle()  # ev
    S = [kutu("duvar", (0, 0, 2.2), (9, 7, 4.4), "siva", .08), yuzey_yatay("t", "kiremit", [(0, 0), (.1, 0), (.05, .1)], .1)]
    S.pop()
    cati = [[Vector((x, y, z)) for y, z in [(-3.9, 4.3), (0, 7.0), (3.9, 4.3)]] for x in (-4.8, 4.8)]
    S.append(loft("cati", cati, "kiremit", True, False))
    for x in (-3, 0, 3):
        for s in (-1, 1):
            S.append(kutu("pencere", (x, s * 3.52, 2.5), (1.2, .08, 1.4), "koyu", .05))
            S.append(kutu("denizlik", (x, s * 3.58, 1.75), (1.45, .18, .12), "ahsap"))
    S.append(kutu("baca", (2.5, 1.2, 6.6), (.8, .8, 1.8), "tas", .06))
    birlestir(S, "Ev"); aktar("Ev", 1024)
    temizle()  # deniz feneri
    S = []
    for i in range(6):
        S.append(tup("kule", (0, 0, i * 4.5), (0, 0, (i + 1) * 4.5), 4.0 - i * .35, "govde_kirmizi" if i % 2 else "siva", 32, 4.0 - (i + 1) * .35))
    S += [tup("balkon", (0, 0, 27), (0, 0, 27.6), 3.0, "koyu", 32), tup("kubbe", (0, 0, 31), (0, 0, 33), 2.0, "govde_kirmizi", 32, .15)]
    for i in range(12):
        a = TAU * i / 12
        S.append(tup("dikme", (1.8 * math.cos(a), 1.8 * math.sin(a), 27.6), (1.8 * math.cos(a), 1.8 * math.sin(a), 31), .09, "koyu", 6))
    S.append(tup("lamba", (0, 0, 28.2), (0, 0, 30.4), .9, "isik", 24))
    birlestir(S, "Fener"); aktar("Fener", 1024)
    # Ağaçlar: çizilmiş iğne yapraklı dal görüntüsü (Doku/dal_renk.png) kartlara basılır
    random.seed(7)
    for ad, yp, boy, kat, gen in [("Agac1", "yaprak", 13.0, 13, .25), ("Agac2", "yaprak2", 9.5, 10, .33)]:
        temizle(); g = tup("govde", (0, 0, -.4), (0, 0, boy * .97), boy * .020, "ahsap", 8, boy * .003); v, f, uv = [], [], []
        for k in range(kat):
            u = k / (kat - 1); z = boy * (.13 + .83 * u); R = boy * gen * (1 - u) ** .82 + .35; n = 7 if u < .7 else 5
            for j in range(n):
                a = TAU * j / n + k * 2.4 + random.uniform(-.25, .25); r = R * random.uniform(.8, 1.15); d = Vector((math.cos(a), math.sin(a), 0)); y = Vector((-d.y, d.x, 0)); w = r * .43; duz = random.uniform(-.38, -.18) + .55 * u; b = len(v); p0 = Vector((0, 0, z)); uc = p0 + d * r + Vector((0, 0, r * duz)); kv = Vector((0, 0, -w * .30))
                v += [p0 + kv - y * w, uc + kv - y * w, p0, uc, p0 + kv + y * w, uc + kv + y * w]; f += [(b, b + 1, b + 3, b + 2), (b + 2, b + 3, b + 5, b + 4)]; uv += [(0, 0), (1, 0), (1, .5), (0, .5), (0, .5), (1, .5), (1, 1), (0, 1)]
        me = bpy.data.meshes.new("dal"); me.from_pydata([tuple(p) for p in v], [], f); me.materials.append(mat(yp)); me.uv_layers.new(name="UVMap"); q = me.uv_layers[0].data
        for i, t in enumerate(uv): q[i].uv = t
        # Yaprak normalleri gövdeden dışarı bakar: taç yumuşak aydınlanır
        me.normals_split_custom_set([tuple((Vector(me.vertices[l.vertex_index].co) - Vector((0, 0, boy * .35))).normalized()) for l in me.loops]); o = bpy.data.objects.new("dal", me); bpy.context.collection.objects.link(o)
        gm = g.data
        if not gm.uv_layers: gm.uv_layers.new(name="UVMap")
        bpy.ops.object.select_all(action="DESELECT"); g.select_set(True); o.select_set(True); bpy.context.view_layer.objects.active = g; bpy.ops.object.join(); g.name = ad
        bpy.ops.export_scene.fbx(filepath=os.path.join(CIKTI, ad + ".fbx"), use_selection=False, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False); print("MODEL", ad)
    temizle()  # enkaz bloğu / kaya engeli
    S = [kutu("e", (random.uniform(-4, 4), random.uniform(-4, 4), random.uniform(.5, 2)), (random.uniform(1, 5), random.uniform(.5, 2), random.uniform(.5, 2)), "pas", .15,
              (random.uniform(-.6, .6), random.uniform(-.6, .6), random.uniform(0, 3))) for _ in range(14)]
    birlestir(S, "Enkaz"); aktar("Enkaz", 1024)

def bomba():
    temizle()
    S = [govde("g", [(-.75, .02, .02, 0), (-.62, .13, .13, 0), (-.3, .2, .2, 0), (.25, .2, .2, 0), (.65, .07, .07, 0)], "kamuflaj", 20, 2.0)]
    for i in range(4):
        a = TAU * i / 4
        S.append(kutu("kanatcik", (.15 * math.cos(a), .62, .15 * math.sin(a)), (.30, .30, .015), "kamuflaj2", 0, (0, -a, 0)))
    birlestir(S, "Bomba"); aktar("Bomba", 512)

def roket():
    """Kanat altı roketi: savaş başlığı, motor borusu, dört kanatçık, egzoz ağzı"""
    temizle(); S = [govde("bas", [(-.92, .012, .012, 0), (-.86, .040, .040, 0), (-.74, .066, .066, 0), (-.60, .076, .076, 0), (-.40, .076, .076, 0), (-.36, .060, .060, 0)], "gri", 28, 2.0), tup("boru", (0, -.38, 0), (0, .74, 0), .048, "gri_koyu", 28), tup("bant", (0, -.52, 0), (0, -.49, 0), .078, "sari", 28), tup("agiz", (0, .74, 0), (0, .80, 0), .040, "pas", 24, .048), tup("ic", (0, .79, 0), (0, .802, 0), .036, "koyu", 20)]
    for i in range(4):
        a = TAU * i / 4 + math.pi / 4; S.append(kutu("kanatcik", (.105 * math.cos(a), .60, .105 * math.sin(a)), (.125, .22, .006), "gri_koyu", .001, (0, -a, 0)))
    for y in (-.20, .45): S.append(tup("kelepce", (0, y - .012, 0), (0, y + .012, 0), .054, "celik", 24))
    birlestir(S, "Roket"); aktar("Roket", 512)

HEPSI = dict(nud36=nud36, hurricane=lambda: tek_kanatli("Hurricane", "kamuflaj", "alt_mavi", 12.2, 2.5, "koyu", 0.0, True), dusman=lambda: tek_kanatli("DusmanAvci", "dusman", "alt_mavi", 9.9, 2.1, "gri_koyu", -.12, False),
             tank=tank, ucaksavar=ucaksavar, isildak=isildak, dinleyici=dinleyici, gemi=cikarma_gemisi, tren=tren, kopru=kopru, yapilar=yapilar, bomba=bomba, roket=roket)
if __name__ == "__main__":
  for ad in (sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else HEPSI):   # blender -b -P modeller.py -- nud36 tank
    HEPSI[ad]()
