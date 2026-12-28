# Modellere gerçekçi yüzey pişirir: her model için tek 4K/2K doku takımı (renk, metalik+pürüz, normal).
# modeller.py içinden çağrılır. Panel çizgisi, perçin, kumaş dokusu, nervür bandı, boya döküntüsü,
# yağ/egzoz izi ve köşe kiri Cycles düğümleriyle nesne uzayında hesaplanır ve görüntüye yazılır.
import bpy, os, math, time
import numpy as np

# ad: (rgb, metalik, pürüz, desen)   desen: boya | sac | kumas | ciplak | ahsap | lastik | deri | kamuflaj | siva | pas
YUZEY = {
    "govde_kirmizi": ((0.150, 0.022, 0.018), 0.0, 0.34, "boya"),
    "kanat_krem": ((0.50, 0.50, 0.485), 0.35, 0.46, "kumas"),
    "motor_metal": ((0.10, 0.10, 0.105), 0.8, 0.50, "ciplak"),
    "celik": ((0.46, 0.46, 0.47), 1.0, 0.32, "ciplak"),
    "kaporta": ((0.60, 0.60, 0.61), 1.0, 0.27, "sac"),
    "pirinc": ((0.55, 0.36, 0.13), 1.0, 0.33, "ciplak"),
    "lastik": ((0.018, 0.017, 0.016), 0.0, 0.86, "lastik"),
    "ahsap": ((0.20, 0.085, 0.030), 0.0, 0.28, "ahsap"),
    "deri": ((0.13, 0.052, 0.022), 0.0, 0.55, "deri"),
    "kask_deri": ((0.052, 0.026, 0.015), 0.0, 0.50, "deri_ince"), "mont_deri": ((0.066, 0.038, 0.022), 0.0, 0.56, "deri_ince"),
    "yun": ((0.40, 0.33, 0.235), 0.0, 0.95, "yun"), "ipek": ((0.66, 0.63, 0.56), 0.0, 0.52, "ipek"), "bez": ((0.155, 0.125, 0.070), 0.0, 0.85, "bez"),
    "koyu": ((0.018, 0.018, 0.020), 0.1, 0.62, "boya"),
    "kadran": ((0.80, 0.77, 0.66), 0.0, 0.5, "ciplak"),
    "kamuflaj": ((0.082, 0.098, 0.050), 0.0, 0.62, "kamuflaj"),
    "kamuflaj2": ((0.135, 0.088, 0.048), 0.0, 0.66, "boya"),
    "gri": ((0.185, 0.205, 0.215), 0.0, 0.52, "boya"),
    "dusman": ((0.205, 0.225, 0.225), 0.0, 0.50, "kamuflaj"),
    "gri_koyu": ((0.070, 0.078, 0.082), 0.15, 0.55, "boya"),
    "alt_mavi": ((0.34, 0.43, 0.46), 0.0, 0.55, "boya"),
    "pas": ((0.17, 0.070, 0.032), 0.45, 0.72, "pas"),
    "siva": ((0.58, 0.53, 0.43), 0.0, 0.90, "siva"),
    "kiremit": ((0.27, 0.085, 0.045), 0.0, 0.82, "kiremit"),
    "tas": ((0.30, 0.27, 0.23), 0.0, 0.88, "siva"),
    "oluk": ((0.25, 0.27, 0.28), 0.6, 0.55, "oluk"),
    "sari": ((0.50, 0.33, 0.03), 0.0, 0.5, "boya"),
    "isik": ((1.0, 0.92, 0.65), 0.0, 0.3, "ciplak"),
    "ic_yesil": ((0.125, 0.165, 0.095), 0.0, 0.50, "boya"),
    "panel_siyah": ((0.050, 0.050, 0.053), 0.0, 0.50, "boya"),
    "kirmizi": ((0.42, 0.020, 0.014), 0.0, 0.32, "boya"),
}

class D:
    """Düğüm kurma kısaltmaları"""
    def __init__(s, m): s.t = m.node_tree; s.n = s.t.nodes; s.l = s.t.links
    def ek(s, tip, **k):
        d = s.n.new(tip)
        for a, v in k.items(): setattr(d, a, v)
        return d
    def bag(s, a, b): s.l.new(a, b)
    def mat(s, op, a, b=None, c=None, sik=False):
        d = s.ek("ShaderNodeMath", operation=op, use_clamp=sik)
        for i, x in enumerate((a, b, c)):
            if x is None: continue
            if isinstance(x, (int, float)): d.inputs[i].default_value = x
            else: s.bag(x, d.inputs[i])
        return d.outputs[0]
    def gur(s, vek, olcek, detay=4, puruz=.55):
        d = s.ek("ShaderNodeTexNoise"); d.inputs["Scale"].default_value = olcek; d.inputs["Detail"].default_value = detay; d.inputs["Roughness"].default_value = puruz
        s.bag(vek, d.inputs["Vector"]); return d.outputs[0]
    def ger(s, vek, x, y, z):
        d = s.ek("ShaderNodeVectorMath", operation="MULTIPLY"); s.bag(vek, d.inputs[0]); d.inputs[1].default_value = (x, y, z); return d.outputs[0]
    def esik(s, v, a, b):
        d = s.ek("ShaderNodeMapRange", interpolation_type="SMOOTHSTEP"); d.inputs[1].default_value = a; d.inputs[2].default_value = b; s.bag(v, d.inputs[0]); return d.outputs[0]
    def kar(s, f, a, b, tip="MIX"):
        d = s.ek("ShaderNodeMix", data_type="RGBA", blend_type=tip)
        for i, x in ((0, f), (6, a), (7, b)):
            if isinstance(x, tuple): d.inputs[i].default_value = (*x, 1)
            elif isinstance(x, (int, float)): d.inputs[i].default_value = x
            else: s.bag(x, d.inputs[i])
        return d.outputs[2]
    def cizgi(s, k, aralik, kalin, kay=0.0):
        """k ekseninde 'aralik' metrede bir, 'kalin' genişliğinde yumuşak çizgi (1 = çizgi)"""
        u = s.mat("PINGPONG", s.mat("ADD", k, kay), aralik / 2)
        return s.mat("SUBTRACT", 1.0, s.esik(u, kalin * .35, kalin))

def yuzey_kur(m, ad, ucak):
    rgb, met, pur, desen = YUZEY[ad]
    m.use_nodes = True; d = D(m)
    for x in list(d.n): d.n.remove(x)
    geo = d.ek("ShaderNodeNewGeometry"); P = geo.outputs["Position"]; ay = d.ek("ShaderNodeSeparateXYZ"); d.bag(P, ay.inputs[0]); X, Y, Z = ay.outputs
    ny = d.ek("ShaderNodeSeparateXYZ"); d.bag(geo.outputs["Normal"], ny.inputs[0]); NX, NY, NZ = ny.outputs
    ao = d.ek("ShaderNodeAmbientOcclusion", samples=6); ao.inputs["Distance"].default_value = .35; AO = ao.outputs["AO"]
    ao2 = d.ek("ShaderNodeAmbientOcclusion", samples=4, inside=True); ao2.inputs["Distance"].default_value = .02; KENAR = d.esik(ao2.outputs["AO"], .75, .35)
    buyuk = d.gur(P, 1.7, 5); orta = d.gur(P, 9, 5); ince = d.gur(P, 60, 3)
    renk = d.kar(d.esik(buyuk, .3, .7), tuple(c * .86 for c in rgb), tuple(min(1, c * 1.10) for c in rgb)); puruz = d.mat("ADD", pur, d.mat("MULTIPLY", d.mat("SUBTRACT", orta, .5), .22)); metal = met; yuk = d.mat("MULTIPLY", ince, .10)
    akis = d.gur(d.ger(P, 9, .7, 9), 1, 5)                # akış yönünde uzamış kir
    if desen in ("boya", "sac", "kamuflaj"):
        if desen == "kamuflaj":
            ikinci = (0.150, 0.098, 0.052) if ad == "kamuflaj" else (0.115, 0.135, 0.140)
            k = d.esik(d.gur(d.ger(P, .42, .30, .42), 1, 1.5), .487, .503); renk = d.kar(k, renk, d.kar(d.esik(buyuk, .3, .7), tuple(c * .88 for c in ikinci), tuple(c * 1.1 for c in ikinci)))
        if ucak:
            cev = d.mat("MULTIPLY", d.mat("ARCTAN2", X, d.mat("SUBTRACT", Z, 1.45)), .55); kanat = d.esik(d.mat("ABSOLUTE", NZ), .80, .92); kanat = d.mat("MULTIPLY", kanat, d.esik(d.mat("ABSOLUTE", X), .55, .62))
            a = d.cizgi(Y, .62, .0045); b = d.cizgi(cev, .46, .0045); govde = d.mat("MAXIMUM", a, b); e = d.cizgi(X, .74, .0045); f = d.cizgi(Y, .52, .0045, .11); kp = d.mat("MAXIMUM", e, f); panel = d.mat("ADD", d.mat("MULTIPLY", govde, d.mat("SUBTRACT", 1, kanat)), d.mat("MULTIPLY", kp, kanat))
            def percin(u, ua, v):   # u çizgisinin iki yanında, v boyunca 32 mm aralıkla
                sira = d.mat("PINGPONG", d.mat("ADD", u, 0), ua / 2); s1 = d.mat("SUBTRACT", sira, .017); s2 = d.mat("SUBTRACT", d.mat("PINGPONG", v, .016), .008); r = d.mat("SQRT", d.mat("ADD", d.mat("MULTIPLY", s1, s1), d.mat("MULTIPLY", s2, s2))); return d.mat("SUBTRACT", 1, d.esik(r, .0035, .0065))
            pg = d.mat("MAXIMUM", percin(Y, .62, cev), percin(cev, .46, Y)); pk = d.mat("MAXIMUM", percin(X, .74, Y), percin(d.mat("ADD", Y, .11), .52, X)); prc = d.mat("ADD", d.mat("MULTIPLY", pg, d.mat("SUBTRACT", 1, kanat)), d.mat("MULTIPLY", pk, kanat))
            yuk = d.mat("ADD", yuk, d.mat("SUBTRACT", d.mat("MULTIPLY", prc, .55), d.mat("MULTIPLY", panel, 1.0))); renk = d.kar(d.mat("MULTIPLY", panel, .72), renk, (.012, .011, .010)); renk = d.kar(d.mat("MULTIPLY", prc, .22), renk, (.35, .34, .33))
            dalga = d.gur(d.ger(P, 3.2, 3.2, 3.2), 1, 1); yuk = d.mat("ADD", yuk, d.mat("MULTIPLY", dalga, 1.6))       # sacın hafif ondülesi
        if desen == "boya" or desen == "kamuflaj":
            dok = d.mat("MULTIPLY", KENAR, d.esik(d.gur(P, 26, 6, .7), .50, .60)); cizik = d.mat("MULTIPLY", d.esik(d.gur(d.ger(P, 40, 5, 40), 1, 4), .66, .70), .5); dok = d.mat("MAXIMUM", dok, cizik if ucak else dok); renk = d.kar(d.mat("MULTIPLY", dok, .75), renk, (.42, .41, .40)); metal = d.mat("MULTIPLY", dok, .7); yuk = d.mat("SUBTRACT", yuk, d.mat("MULTIPLY", dok, .25))
        else:
            firca = d.gur(d.ger(P, 4, 160, 160), 1, 3); puruz = d.mat("ADD", puruz, d.mat("MULTIPLY", d.mat("SUBTRACT", firca, .5), .25))
        renk = d.kar(d.mat("MULTIPLY", d.esik(akis, .48, .74), .42), renk, (.045, .037, .028)); puruz = d.mat("ADD", puruz, d.mat("MULTIPLY", d.esik(akis, .48, .74), .20))
    elif desen == "kumas":
        ust = d.esik(d.mat("ABSOLUTE", NZ), .5, .8); yatik = d.mat("MULTIPLY", ust, d.esik(d.mat("ABSOLUTE", X), .10, .14)); bant = d.mat("MULTIPLY", d.cizgi(X, .34, .020), yatik); kbr = d.mat("MULTIPLY", d.cizgi(X, .34, .075), yatik); dikis = d.mat("MULTIPLY", bant, d.cizgi(Y, .055, .006))
        do1 = d.mat("SINE", d.mat("MULTIPLY", X, 1900)); do2 = d.mat("SINE", d.mat("MULTIPLY", Y, 1900)); yuk = d.mat("ADD", d.mat("MULTIPLY", d.mat("MULTIPLY", do1, do2), .0), d.mat("ADD", d.mat("MULTIPLY", kbr, 1.5), d.mat("ADD", d.mat("MULTIPLY", bant, .30), d.mat("MULTIPLY", dikis, .45))))
        hucum = d.mat("MULTIPLY", d.esik(d.mat("MULTIPLY", NY, -1), .25, .65), .35); renk = d.kar(d.mat("MULTIPLY", bant, .18), renk, (.30, .30, .29)); renk = d.kar(d.mat("MULTIPLY", dikis, .4), renk, (.14, .14, .13)); renk = d.kar(hucum, renk, (.16, .14, .11))
        leke = d.mat("MULTIPLY", d.esik(d.gur(d.ger(P, 3, .8, 3), 1, 6), .50, .78), .38); renk = d.kar(leke, renk, (.17, .145, .105)); puruz = d.mat("ADD", puruz, d.mat("MULTIPLY", leke, .5))
        yama = d.mat("MULTIPLY", d.esik(buyuk, .56, .60), .10); renk = d.kar(yama, renk, (.62, .60, .55))
    elif desen == "ahsap":
        dl = d.ek("ShaderNodeTexWave", bands_direction="X"); dl.inputs["Scale"].default_value = 7; dl.inputs["Distortion"].default_value = 5; dl.inputs["Detail"].default_value = 4; d.bag(d.ger(P, 6, 1.5, .55), dl.inputs[0]); renk = d.kar(dl.outputs[1], tuple(c * .55 for c in rgb), tuple(c * 1.5 for c in rgb)); yuk = d.mat("MULTIPLY", dl.outputs[1], .12); renk = d.kar(d.mat("MULTIPLY", KENAR, .5), renk, (.36, .23, .12))
    elif desen == "deri":
        v = d.ek("ShaderNodeTexVoronoi"); v.inputs["Scale"].default_value = 170; d.bag(P, v.inputs["Vector"]); yuk = d.mat("MULTIPLY", v.outputs[0], .5); renk = d.kar(d.mat("MULTIPLY", KENAR, .55), renk, (.26, .13, .07))
    elif desen == "deri_ince":                             # yıpranmış ince deri: küçük gözenek, kırışık, kenarda açılmış renk
        v = d.ek("ShaderNodeTexVoronoi"); v.inputs["Scale"].default_value = 620; d.bag(P, v.inputs["Vector"]); kiris = d.esik(d.mat("ABSOLUTE", d.mat("SUBTRACT", d.gur(d.ger(P, 34, 34, 60), 1, 5), .5)), .030, .0)
        yuk = d.mat("SUBTRACT", d.mat("ADD", d.mat("MULTIPLY", v.outputs[0], .16), d.mat("MULTIPLY", d.gur(P, 30, 4), .55)), d.mat("MULTIPLY", kiris, .09)); asin = d.mat("MULTIPLY", d.esik(d.gur(P, 22, 6, .7), .48, .72), .55)
        renk = d.kar(asin, renk, tuple(min(1, c * 2.3) for c in rgb)); renk = d.kar(d.mat("MULTIPLY", KENAR, .6), renk, tuple(min(1, c * 3.4) for c in rgb)); renk = d.kar(d.mat("MULTIPLY", kiris, .12), renk, tuple(c * .4 for c in rgb)); puruz = d.mat("ADD", puruz, d.mat("MULTIPLY", asin, .22))
    elif desen == "yun":
        t1 = d.gur(P, 330, 4, .7); renk = d.kar(d.esik(t1, .36, .66), tuple(c * .42 for c in rgb), tuple(min(1, c * 1.45) for c in rgb)); yuk = d.mat("MULTIPLY", t1, 1.3)
    elif desen in ("ipek", "bez"):
        sk = 5200 if desen == "ipek" else 2600; dk = d.mat("MULTIPLY", d.mat("SINE", d.mat("MULTIPLY", d.mat("ADD", X, Y), sk)), d.mat("SINE", d.mat("MULTIPLY", Z, sk))); yuk = d.mat("ADD", d.mat("MULTIPLY", dk, .05 if desen == "ipek" else .16), d.mat("MULTIPLY", orta, .25)); renk = d.kar(d.mat("MULTIPLY", d.esik(orta, .5, .75), .22), renk, tuple(c * .62 for c in rgb))
    elif desen == "lastik":
        renk = d.kar(d.mat("MULTIPLY", d.esik(orta, .45, .7), .6), renk, (.095, .080, .062)); yuk = d.mat("MULTIPLY", d.cizgi(d.mat("ARCTAN2", Z, Y), .16, .02), .5)
    elif desen == "ciplak":
        renk = d.kar(d.mat("MULTIPLY", d.esik(orta, .5, .75), .55), renk, (.05, .038, .026)); puruz = d.mat("ADD", puruz, d.mat("MULTIPLY", orta, .12)); renk = d.kar(d.mat("MULTIPLY", KENAR, .4), renk, (.62, .61, .60))
    elif desen == "pas":
        renk = d.kar(d.esik(orta, .35, .65), (.075, .042, .030), (.25, .105, .042)); metal = d.mat("MULTIPLY", d.esik(orta, .6, .4), .5); yuk = d.mat("MULTIPLY", orta, .6)
    elif desen == "siva":
        renk = d.kar(d.mat("MULTIPLY", d.esik(d.gur(d.ger(P, 2.4, 2.4, .35), 1, 5), .45, .75), .55), renk, tuple(c * .42 for c in rgb)); yuk = d.mat("ADD", d.mat("MULTIPLY", ince, .8), d.mat("MULTIPLY", orta, .8))
    elif desen == "kiremit":
        s1 = d.mat("PINGPONG", X, .12); s2 = d.mat("FRACT", d.mat("MULTIPLY", Y, 2.9)); yuk = d.mat("ADD", d.mat("MULTIPLY", s1, 26), d.mat("MULTIPLY", s2, 2.2)); renk = d.kar(d.esik(d.gur(P, 5, 2), .4, .65), tuple(c * .62 for c in rgb), tuple(c * 1.35 for c in rgb)); renk = d.kar(d.mat("MULTIPLY", d.esik(s2, .86, .98), .6), renk, (.03, .018, .014))
    elif desen == "oluk":
        s1 = d.mat("SINE", d.mat("MULTIPLY", d.mat("ADD", X, d.mat("MULTIPLY", Z, .9)), 42)); yuk = d.mat("MULTIPLY", s1, 2.2); renk = d.kar(d.mat("MULTIPLY", d.esik(d.gur(d.ger(P, 3, 3, .5), 1, 6), .5, .68), .8), renk, (.20, .085, .040))
    if ucak and ad not in ("lastik", "isik", "kadran", "koyu"):
        # Motorun arkasında yağ, egzoz borusunun ardında is
        yag = d.mat("MULTIPLY", d.esik(Y, .2, -2.7), d.mat("MULTIPLY", d.esik(Z, 1.35, .75), d.esik(d.gur(d.ger(P, 14, .9, 14), 1, 4), .44, .62))); yag = d.mat("MULTIPLY", yag, d.esik(d.mat("ABSOLUTE", X), .62, .45)); renk = d.kar(d.mat("MULTIPLY", yag, .80), renk, (.020, .014, .009)); puruz = d.kar(yag, puruz, .24) if False else d.mat("SUBTRACT", puruz, d.mat("MULTIPLY", yag, .12))
    kir = d.mat("MULTIPLY", d.esik(AO, .85, .35), .72); renk = d.kar(kir, renk, (.022, .018, .014)); puruz = d.mat("ADD", puruz, d.mat("MULTIPLY", kir, .25), None, True)
    b = d.ek("ShaderNodeBsdfPrincipled"); d.bag(renk, b.inputs["Base Color"]); d.bag(puruz, b.inputs["Roughness"])
    if not isinstance(metal, float): d.bag(metal, b.inputs["Metallic"])
    else: b.inputs["Metallic"].default_value = metal
    bmp = d.ek("ShaderNodeBump"); bmp.inputs["Strength"].default_value = .9; bmp.inputs["Distance"].default_value = .0028; d.bag(yuk, bmp.inputs["Height"]); d.bag(bmp.outputs[0], b.inputs["Normal"])
    e = d.ek("ShaderNodeEmission"); ck = d.ek("ShaderNodeOutputMaterial"); d.bag(b.outputs[0], ck.inputs[0])
    return d, dict(renk=renk, puruz=puruz, metal=metal, e=e, b=b, ck=ck)

def pisir(ad, cikti, boy=2048, ucak=False, saydam=("cam", "isik")):
    """Sahnedeki bütün ağları tek UV atlasına açar, dokuları pişirir ve malzemeyi pb_<ad> yapar."""
    boy = int(boy * float(os.environ.get("OLCEK", 1))); sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = int(os.environ.get("ORNEK", 4)); sc.cycles.use_denoising = False
    try:
        pr = bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type = "METAL"; pr.get_devices()
        for c in pr.devices: c.use = True
        sc.cycles.device = os.environ.get("AYGIT", "CPU")
    except Exception as x: print("CPU ile pisiyor", x)
    nesneler = [o for o in sc.objects if o.type == "MESH"]; bpy.ops.object.select_all(action="DESELECT")
    for o in nesneler:
        me = o.data
        while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
        me.uv_layers.new(name="UVMap"); o.select_set(True)
        for i, s in enumerate(me.materials): me.materials[i] = bpy.data.materials.get(s.name.split(".")[0], s)
    bpy.context.view_layer.objects.active = nesneler[0]; bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.0007, area_weight=.2, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(margin=.0012, rotate=True); bpy.ops.object.mode_set(mode="OBJECT")
    kur = {}
    for m in {s.material for o in nesneler for s in o.material_slots}:
        if m.name in YUZEY: kur[m.name] = yuzey_kur(m, m.name, ucak)
        else:
            m.use_nodes = True; d = D(m); kur[m.name] = (d, None)
    def hedef(im):
        for d, _ in kur.values():
            h = d.ek("ShaderNodeTexImage"); h.image = im; d.n.active = h; h.select = True
    def yay(ne):
        for d, k in kur.values():
            if k is None: continue
            if ne is None: d.bag(k["b"].outputs[0], k["ck"].inputs[0]); continue
            v = k[ne]
            if isinstance(v, float): 
                for l in list(k["e"].inputs[0].links): d.l.remove(l)
                k["e"].inputs[0].default_value = (v, v, v, 1)
            else: d.bag(v, k["e"].inputs[0])
            d.bag(k["e"].outputs[0], k["ck"].inputs[0])
    os.makedirs(cikti, exist_ok=True); g = {}; t0 = time.time(); print("PISIYOR", ad, flush=True)
    for ne in ("renk", "metal", "puruz", "normal"):
        im = bpy.data.images.new(ad + ne, boy, boy, alpha=False, float_buffer=(ne != "renk")); im.colorspace_settings.name = "sRGB" if ne == "renk" else "Non-Color"; hedef(im)
        if ne == "normal": yay(None); bpy.ops.object.bake(type="NORMAL", margin=6, normal_space="TANGENT")
        else: yay(ne); bpy.ops.object.bake(type="EMIT", margin=6)
        g[ne] = im; print("PISTI", ad, ne, round(time.time() - t0, 1), "sn", flush=True)
    a = lambda im: np.array(im.pixels[:], dtype=np.float32).reshape(boy, boy, 4)
    def yaz(dizi, dosya, uzay):
        im = bpy.data.images.new("yaz", boy, boy, alpha=True); im.colorspace_settings.name = uzay; im.alpha_mode = "CHANNEL_PACKED"; im.pixels.foreach_set(np.clip(dizi, 0, 1).ravel()); im.filepath_raw = os.path.join(cikti, dosya); im.file_format = "PNG"; im.save()
    r = a(g["renk"]); r[..., 3] = 1; yaz(r, ad + "_renk.png", "sRGB"); met = a(g["metal"])[..., 0]; pz = a(g["puruz"])[..., 0]; yaz(np.stack([met, met, met, 1 - pz], -1), ad + "_maske.png", "Non-Color"); n = a(g["normal"]); n[..., 3] = 1; yaz(n, ad + "_normal.png", "Non-Color")
    # tek malzeme: pb_<ad> (cam ve ışık ayrı kalır)
    pb = bpy.data.materials.new("pb_" + ad); pb.use_nodes = True; d = D(pb); b = d.n["Principled BSDF"]
    for dosya, uzay, gir in ((ad + "_renk.png", "sRGB", "Base Color"),):
        t = d.ek("ShaderNodeTexImage"); t.image = bpy.data.images.load(os.path.join(cikti, dosya)); d.bag(t.outputs[0], b.inputs[gir])
    t = d.ek("ShaderNodeTexImage"); t.image = bpy.data.images.load(os.path.join(cikti, ad + "_maske.png")); t.image.colorspace_settings.name = "Non-Color"; t.image.alpha_mode = "CHANNEL_PACKED"; d.bag(t.outputs[0], b.inputs["Metallic"]); d.bag(d.mat("SUBTRACT", 1, t.outputs[1]), b.inputs["Roughness"])
    t = d.ek("ShaderNodeTexImage"); t.image = bpy.data.images.load(os.path.join(cikti, ad + "_normal.png")); t.image.colorspace_settings.name = "Non-Color"; nm = d.ek("ShaderNodeNormalMap"); d.bag(t.outputs[0], nm.inputs["Color"]); d.bag(nm.outputs[0], b.inputs["Normal"])
    for o in nesneler:
        me = o.data; eski = [s.material.name for s in o.material_slots]; yeni = [m if m in saydam else "pb_" + ad for m in eski]; tek = list(dict.fromkeys(yeni)); idx = [tek.index(yeni[p.material_index]) for p in me.polygons]
        me.materials.clear()
        for m in tek: me.materials.append(bpy.data.materials[m])
        me.polygons.foreach_set("material_index", idx)
