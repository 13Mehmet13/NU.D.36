# Pilotun gözünden görülen ayrıntılı kokpitler. Her uçağın kendi kokpiti vardır.
#   blender -b -P Kaynak/kokpit.py -- nud36 mk1 mk2c
# Lövye, gaz kolu, pedallar ve trim çarkı ayrı nesnedir: oyunda kumandayla oynar.
# Göstergelerin yeri Resources/Kokpit/<ad>.json dosyasına yazılır; ibreleri oyun döndürür.
import os, sys, math, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from modeller import *
YER = os.path.join(KOK, "Assets", "Resources", "Kokpit"); os.makedirs(YER, exist_ok=True)

def yazi(m, metin, yer, boy=.012, don=(math.pi / 2, 0, math.pi), kalin=.0004):
    """Panelin üstüne kabartma yazı; pilot -Y yönüne bakar, yazı ona dönüktür"""
    c = bpy.data.curves.new("yz", "FONT"); c.body = metin; c.size = boy; c.align_x = c.align_y = "CENTER"; c.extrude = kalin; c.resolution_u = 3
    o = bpy.data.objects.new("yz", c); bpy.context.collection.objects.link(o); o.rotation_euler = don; o.location = yer; bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(o); mw = o.matrix_world.copy(); bpy.data.objects.remove(o); q = bpy.data.objects.new("yz", me); q.matrix_world = mw; bpy.context.collection.objects.link(q); me.materials.clear(); me.materials.append(mat(m)); return q

class Kokpit:
    def __init__(s, ad): temizle(); s.ad = ad; s.S = []; s.G = []; s.cocuk = []
    def ek(s, *p): s.S += p
    def vida(s, x, y, z, r=.0045, m="celik"):
        s.ek(tup("vida", (x, y - .001, z), (x, y + .0022, z), r, m, 12), kutu("yarik", (x, y + .0022, z), (r * 1.5, .0006, r * .28), "koyu", 0, (0, (x * 91 + z * 57) % 3, 0)))
    def kadran(s, tip, x, y, z, r, cer="koyu", egim=0.0):
        """Panele gömülü saat: çerçeve halkası, gömme yüz, dört vida. Yüz ve ibre oyunda çizilir."""
        d = Vector((0, math.cos(egim), math.sin(egim))); M = Vector((x, y, z)); hs = []
        ek = Vector((1, 0, 0)); ey = d.cross(ek) * -1
        for rr, h in [(1.20, -.002), (1.20, .006), (1.13, .0105), (1.05, .0095), (1.0, .003), (1.0, .0005)]:
            hs.append([M + d * h + (ek * math.cos(TAU * j / 48) + ey * math.sin(TAU * j / 48)) * r * rr for j in range(48)])
        s.ek(loft("cerceve", hs, cer, False), tup("dip", M - d * .001, M + d * .0008, r * 1.02, "koyu", 40))
        if egim == 0:
            for a in (45, 135, 225, 315): q = math.radians(a); s.vida(x + math.cos(q) * r * 1.27, y, z + math.sin(q) * r * 1.27, .0036)
        s.G.append(dict(tip=tip, x=round(-x, 4), y=round(z, 4), z=round(-(y + .0016), 4), r=round(r * 1.0, 4), egim=round(math.degrees(egim), 2)))
    def anahtar(s, x, y, z, yukari=True):
        s.ek(tup("asom", (x, y, z), (x, y + .005, z), .0075, "celik", 6), tup("akol", (x, y + .004, z), (x, y + .021, z + (.010 if yukari else -.010)), .0026, "celik", 10, .0040))
    def dugme(s, x, y, z, r, m="koyu"): s.ek(tup("dg", (x, y, z), (x, y + .012, z), r, m, 24, r * .86), tup("dgt", (x, y, z), (x, y + .003, z), r * 1.35, "celik", 24))
    def etiket(s, t, x, y, z, boy=.0085, m="kadran"): s.ek(yazi(m, t, (x, y + .0012, z), boy))
    def kablo(s, noktalar, r, m="koyu"):
        n = len(noktalar) - 1; P = [Vector(p) for p in noktalar]; yol = []
        for i in range(n):
            a, b, c, d = P[max(0, i - 1)], P[i], P[i + 1], P[min(n, i + 2)]
            for k in range(8): t = k / 8; yol.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
        yol.append(P[-1])
        for a, b in zip(yol, yol[1:]): s.ek(tup("kb", a, b + (b - a) * .08, r, m, 10))
    def hortum(s, noktalar, r, m="koyu"):
        s.kablo(noktalar, r * .86, m); P = [Vector(p) for p in noktalar]
        for a, b in zip(P, P[1:]):
            k = int((b - a).length / .011)
            for i in range(k): s.ek(tup("hl", a.lerp(b, (i + .1) / k), a.lerp(b, (i + .6) / k), r, m, 12))
    def parca(s, ad, liste, mil): s.cocuk.append(birlestir(liste, ad, mil))
    def bitir(s, goz, boy=4096):
        kok = birlestir(s.S, "Kokpit_" + s.ad)
        for o in s.cocuk: o.parent = kok
        aktar("Kokpit_" + s.ad, boy, False); json.dump(dict(goz=dict(x=0, y=goz[2], z=-goz[1]), kadranlar=s.G), open(os.path.join(YER, s.ad + ".json"), "w"), indent=1); print("KOKPIT", s.ad, len(s.G), "kadran")

def pedallar(k, y, z, ara, m):
    for sg, ad in ((-1, "Pedal_Sag"), (1, "Pedal_Sol")):
        x = sg * ara; k.parca(ad, [kutu("pd", (x, y, z), (.095, .014, .14), m, .006, (.35, 0, 0)), tup("pk", (x, y - .02, z - .16), (x, y - .005, z), .011, "celik", 12), kutu("kayis", (x, y + .030, z + .045), (.100, .050, .018), "deri", .006), *[kutu("tirtil", (x, y + .010 - q * .36, z + q), (.082, .006, .006), "koyu", .002) for q in (-.045, -.02, .005, .03)]], (x, y - .02, z - .16))

def nud36():
    k = Kokpit("Nu_D36"); Y = .262; R = 1.858                                       # panel yüzü, ağız yüksekliği
    # Ceviz panel: üstü kemerli, pirinç çıtalı
    kt = [(-.258, 1.50), (.258, 1.50), (.258, 1.74), (.235, 1.80), (.17, 1.838), (.08, 1.852), (0, 1.855), (-.08, 1.852), (-.17, 1.838), (-.235, 1.80), (-.258, 1.74)]
    k.ek(nesne("panel", [Vector((x, y, z)) for y in (Y - .012, Y) for x, z in kt], [tuple(range(11))[::-1], tuple(range(11, 22))] + [(i, (i + 1) % 11, 11 + (i + 1) % 11, 11 + i) for i in range(11)], "ahsap", False))
    for (xa, za), (xb, zb) in zip(kt[2:], kt[3:]): k.ek(tup("cita", (xa, Y + .002, za), (xb, Y + .002, zb), .0045, "pirinc", 10))
    for x, z in [(-.243, 1.53), (.243, 1.53), (-.243, 1.72), (.243, 1.72), (0, 1.842)]: k.vida(x, Y, z, .006, "pirinc")
    c = "pirinc"
    k.kadran("devir", .176, Y, 1.752, .043, c); k.kadran("hiz", .060, Y, 1.768, .050, c); k.kadran("irtifa", -.060, Y, 1.768, .050, c); k.kadran("saat", -.176, Y, 1.752, .043, c)
    k.kadran("yag_isi", .196, Y, 1.640, .031, c); k.kadran("varyo", .112, Y, 1.640, .037, c); k.kadran("donus", 0, Y, 1.645, .042, c); k.kadran("yag_basinc", -.112, Y, 1.640, .037, c); k.kadran("yakit", -.196, Y, 1.640, .031, c)
    for t, x, z in [("DEVİR", .176, 1.692), ("HIZ", .060, 1.702), ("İRTİFA", -.060, 1.702), ("SAAT", -.176, 1.692), ("YAĞ ISI", .196, 1.594), ("TIRMANIŞ", .112, 1.588), ("DÖNÜŞ", 0, 1.588), ("YAĞ BAS.", -.112, 1.588), ("YAKIT", -.196, 1.594)]: k.etiket(t, x, Y, z, .0092)
    k.ek(kutu("plaka", (0, Y + .001, 1.563), (.150, .002, .026), "pirinc", .0008)); k.ek(yazi("koyu", "NU.D.36", (0, Y + .0024, 1.563), .017))
    for x in (-.062, .062): k.vida(x, Y + .002, 1.563, .0032)
    k.dugme(.215, Y, 1.555, .013, "kirmizi"); k.etiket("MARŞ", .215, Y, 1.530, .008)
    for i, t in enumerate(("MANYETO 1", "MANYETO 2")): k.anahtar(.155 - i * .042, Y, 1.553, True)
    k.etiket("MANYETO", .134, Y, 1.528, .008)
    for i in range(3): k.anahtar(-.115 - i * .042, Y, 1.553, i != 1)
    k.etiket("IŞIK   PİTOT   TELSİZ", -.157, Y, 1.528, .0062)
    # Pusula: panelin altında, sıvı dolu kase
    k.kadran("pusula", 0, .355, 1.500, .052, c, .95); k.ek(tup("pks", (0, .345, 1.43), (0, .360, 1.494), .064, "koyu", 36, .062), kutu("pkb", (0, .31, 1.45), (.05, .11, .02), "gri", .006))
    # Çelik boru iskelet, bez kaplama dikişi, kumanda telleri
    for s in (-1, 1):
        a = [(s * .252, .20, 1.74), (s * .252, .93, 1.70)]; b = [(s * .252, .20, 1.18), (s * .252, .93, 1.20)]
        k.ek(tup("br", *a, .0125, "ic_yesil", 14), tup("br", *b, .0125, "ic_yesil", 14), tup("br", a[0], (s * .252, .60, 1.19), .0105, "ic_yesil", 12), tup("br", (s * .252, .60, 1.19), a[1], .0105, "ic_yesil", 12), tup("br", (s * .252, .58, 1.72), (s * .252, .60, 1.19), .0105, "ic_yesil", 12))
        for y in (.235, .58, .90): k.ek(halka_torus("bilezik", (s * .252, y, 1.722), .014, .003, "celik", 'Y', 18, 6))
        for q in (0, .018): k.ek(tup("tel", (s * .236, .20, 1.33 + q), (s * .236, .95, 1.36 + q), .0018, "celik", 6))
    # Sol duvar: gaz kutusu ve trim; sağ duvar: harita cebi, elle yakıt pompası
    k.ek(kutu("gk", (.235, .46, 1.640), (.030, .200, .075), "ic_yesil", .008), kutu("gk2", (.2185, .46, 1.672), (.006, .17, .008), "koyu", .002))
    k.ek(yazi("kadran", "GAZ", (.2185, .46, 1.628), .016, (math.pi / 2, 0, -math.pi / 2)))
    k.parca("Gaz", [tup("gl", (.212, .46, 1.625), (.196, .46, 1.740), .0058, "celik", 14), tup("gt", (.196, .442, 1.748), (.196, .478, 1.748), .0165, "kirmizi", 24), tup("gt2", (.196, .438, 1.748), (.196, .482, 1.748), .0125, "kirmizi", 24), tup("gm", (.206, .46, 1.625), (.222, .46, 1.625), .015, "celik", 20)], (.212, .46, 1.625))
    k.ek(tup("krl", (.212, .53, 1.625), (.200, .515, 1.705), .005, "celik", 12), tup("krt", (.200, .505, 1.71), (.200, .525, 1.71), .012, "pirinc", 20), tup("krm", (.206, .53, 1.625), (.222, .53, 1.625), .013, "celik", 18))
    k.parca("Trim", [halka_torus("tc", (.222, .70, 1.46), .070, .009, "ahsap", 'X', 40, 10), tup("tg", (.212, .70, 1.46), (.232, .70, 1.46), .016, "pirinc", 20), *[tup("tk", (.222, .70, 1.46), (.222, .70 + .064 * math.cos(q), 1.46 + .064 * math.sin(q)), .0045, "pirinc", 10) for q in (0, TAU / 4, TAU / 2, 3 * TAU / 4)]], (.222, .70, 1.46))
    k.ek(kutu("cep", (-.236, .55, 1.50), (.022, .26, .19), "deri", .010), kutu("cepk", (-.226, .55, 1.578), (.020, .27, .055), "deri", .010), tup("cepd", (-.218, .55, 1.560), (-.212, .55, 1.560), .008, "pirinc", 16), kutu("harita", (-.234, .55, 1.625), (.010, .20, .10), "siva", .002, (0, .08, 0)))
    k.ek(tup("pomp", (-.228, .32, 1.60), (-.228, .40, 1.60), .017, "pirinc", 22), tup("pompk", (-.228, .40, 1.60), (-.228, .452, 1.60), .0055, "celik", 12), tup("pompt", (-.228, .452, 1.60), (-.228, .470, 1.60), .015, "koyu", 20))
    k.kablo([(-.228, .32, 1.60), (-.235, .27, 1.58), (-.21, .245, 1.50), (-.15, .245, 1.45)], .0045, "pirinc"); k.kablo([(.16, .240, 1.45), (.21, .25, 1.44), (.245, .33, 1.40), (.245, .60, 1.38)], .007, "koyu")
    k.ek(kutu("taban", (0, .55, 1.055), (.50, .80, .016), "ahsap", .003))
    for x in (-.15, -.05, .05, .15): k.ek(kutu("derz", (x, .55, 1.0635), (.004, .80, .002), "koyu"))
    for s in (-1, 1): k.ek(kutu("ayak", (s * .10, .34, 1.068), (.085, .30, .006), "celik", .002))
    k.ek(kutu("kolt", (0, .90, 1.24), (.40, .34, .05), "deri", .02), kutu("sirt", (0, 1.04, 1.52), (.40, .06, .52), "deri", .03, (.14, 0, 0)))
    pedallar(k, .25, 1.27, .105, "ahsap")
    # Lövye: deri sargılı sap, pirinç bilezik, körük
    L = [tup("lv", (0, .60, 1.08), (0, .565, 1.50), .0125, "celik", 20), tup("lb", (0, .565, 1.495), (0, .564, 1.510), .018, "pirinc", 24), tup("ls", (0, .564, 1.508), (0, .556, 1.622), .0175, "deri", 24, .0195), tup("lt", (0, .556, 1.622), (0, .555, 1.636), .0205, "koyu", 24, .012)]
    L += [halka_torus("sar", (0, .5635 - i * .0007, 1.515 + i * .0095), .0178 + i * .00016, .0016, "deri", 'Z', 24, 6) for i in range(11)]
    k.parca("Lovye", L, (0, .60, 1.08)); k.ek(tup("krk", (0, .60, 1.06), (0, .598, 1.13), .075, "deri", 28, .022))
    k.bitir((0, .800, 2.015))

def hurricane(ad, iic):
    k = Kokpit(ad); Y = -.735; ic = "gri" if iic else "ic_yesil"; pn = "panel_siyah"; c = "koyu"
    kt = [(-.278, 1.97), (.278, 1.97), (.278, 2.30), (.262, 2.38), (.20, 2.425), (.10, 2.442), (0, 2.446), (-.10, 2.442), (-.20, 2.425), (-.262, 2.38), (-.278, 2.30)]
    k.ek(nesne("panel", [Vector((x, y, z)) for y in (Y - .010, Y) for x, z in kt], [tuple(range(11))[::-1], tuple(range(11, 22))] + [(i, (i + 1) % 11, 11 + (i + 1) % 11, 11 + i) for i in range(11)], pn, False))
    for (xa, za), (xb, zb) in zip(kt[2:], kt[3:]): k.ek(tup("fit", (xa, Y + .010, za + .006), (xb, Y + .010, zb + .006), .015, "deri", 14))      # deri siper
    # Kör uçuş takımı: lastik takozlu ayrı plaka
    k.ek(kutu("kup", (0, Y + .004, 2.262), (.330, .008, .232), "panel_siyah" if iic else "gri_koyu", .005)); Q = Y + .008
    for x in (-.155, .155):
        for z in (2.158, 2.366): k.vida(x, Q, z, .0065)
    for t, x, z in [("hiz", .105, 2.318), ("ufuk", 0, 2.318), ("varyo", -.105, 2.318), ("irtifa", .105, 2.208), ("yon", 0, 2.208), ("donus", -.105, 2.208)]: k.kadran(t, x, Q, z, .0425, c)
    k.kadran("saat", .222, Y, 2.342, .030, c); k.kadran("fren", .222, Y, 2.258, .030, c); k.kadran("devir", -.222, Y, 2.330, .038, c); k.kadran("emme", -.222, Y, 2.232, .036, c)
    k.kadran("yag_basinc", -.218, Y, 2.140, .027, c); k.kadran("yag_isi", -.140, Y, 2.092, .029, c); k.kadran("su_isi", -.062, Y, 2.092, .029, c); k.kadran("yakit", .062, Y, 2.092, .029, c)
    for t, x, z in [("SAAT", .222, 2.299), ("FREN HAVASI", .222, 2.215), ("DEVİR", -.222, 2.279), ("EMME", -.222, 2.184), ("YAĞ BAS.", -.218, 2.102), ("YAĞ ISI", -.140, 2.052), ("SU ISI", -.062, 2.052), ("YAKIT", .062, 2.052)]: k.etiket(t, x, Y, z, .0082)
    for i in range(3): k.anahtar(.250 - i * .030, Y, 2.172, i != 2)
    k.etiket("MANYETO   IŞIK", .220, Y, 2.148, .0062); k.dugme(.155, Y, 2.092, .012, "kirmizi"); k.etiket("MARŞ", .155, Y, 2.066, .0075); k.dugme(.215, Y, 2.092, .010, "koyu"); k.etiket("YAKIT POMPASI", .215, Y, 2.068, .0055)
    for i, m in enumerate(("isik", "kirmizi")): k.ek(tup("lm", (.030 - i * .060, Y, 2.415), (.030 - i * .060, Y + .008, 2.415), .008, m, 18, .005), tup("lmc", (.030 - i * .060, Y, 2.415), (.030 - i * .060, Y + .004, 2.415), .011, "celik", 18))
    k.etiket("TAKIM", 0, Y, 2.415, .008)
    if iic:
        k.ek(kutu("bmb", (.235, Y + .02, 2.03), (.085, .045, .075), "gri_koyu", .005), yazi("sari", "BOMBA", (.235, Y + .0435, 2.055), .012))
        for i in range(3): k.anahtar(.260 - i * .025, Y + .043, 2.022, i > 0)
    # Yansımalı nişangâh: gövde, mercek, yastık. Camdaki halkayı oyun çizer.
    b = 1.18 if iic else 1.0
    k.ek(tup("ng", (0, -.700, 2.452), (0, -.700, 2.452 + .058 * b), .030 * b, "koyu", 32, .034 * b), tup("nm", (0, -.700, 2.452 + .058 * b), (0, -.700, 2.452 + .062 * b), .029 * b, "celik", 32), kutu("nb", (0, -.722, 2.462), (.085, .055, .024), "koyu", .006), kutu("ny", (0, -.655, 2.478), (.075, .030, .042), "deri", .012), tup("nd", (.030, -.700, 2.478), (.046, -.700, 2.478), .012, "koyu", 20))
    zz = 2.452 + .066 * b; hy = .046 * b; k.ek(nesne("cam", [Vector((-hy, -.728, zz)), Vector((hy, -.728, zz)), Vector((hy, -.668, zz + .085 * b)), Vector((-hy, -.668, zz + .085 * b))], [(0, 1, 2, 3)], "cam", False))
    for s in (-1, 1): k.ek(tup("nc", (s * hy, -.728, zz), (s * hy, -.668, zz + .085 * b), .0028, "koyu", 8))
    # Boru iskelet
    for s in (-1, 1):
        x = s * .268; k.ek(tup("br", (x, -.76, 2.29), (x, .22, 2.27), .0135, ic, 14), tup("br", (x, -.76, 1.72), (x, .22, 1.72), .0135, ic, 14), tup("br", (x, -.74, 2.28), (x, -.28, 1.73), .0115, ic, 12), tup("br", (x, -.28, 1.73), (x, .18, 2.26), .0115, ic, 12), tup("br", (x, -.28, 2.28), (x, -.28, 1.73), .0115, ic, 12))
        for y in (-.70, -.28, .16): k.ek(kutu("bagla", (x, y, 2.28), (.034, .060, .034), ic, .006)); k.vida(x * .93, y, 2.28, .004)
        k.ek(tup("ray", (s * .279, -.80, 2.462), (s * .279, .25, 2.462), .0070, "gri_koyu", 12))
    # Sol: gaz kutusu, hatve, trim
    k.ek(kutu("gk", (.247, -.42, 2.175), (.036, .250, .100), "gri_koyu", .008), kutu("gk2", (.2275, -.42, 2.212), (.006, .215, .009), "koyu", .002), kutu("gk3", (.2275, -.42, 2.186), (.006, .215, .007), "koyu", .002), yazi("kadran", "GAZ", (.2285, -.345, 2.150), .014, (math.pi / 2, 0, -math.pi / 2)), yazi("kadran", "HATVE", (.2285, -.47, 2.150), .014, (math.pi / 2, 0, -math.pi / 2)))
    k.parca("Gaz", [tup("gl", (.224, -.42, 2.150), (.206, -.42, 2.295), .0062, "celik", 14), tup("gt", (.206, -.445, 2.300), (.206, -.395, 2.300), .0155, "koyu", 24), tup("gd", (.206, -.395, 2.300), (.206, -.390, 2.300), .007, "kirmizi", 16), tup("gm", (.216, -.42, 2.150), (.232, -.42, 2.150), .016, "celik", 20)], (.224, -.42, 2.150))
    k.ek(tup("hl", (.224, -.49, 2.150), (.212, -.515, 2.245), .005, "celik", 12), tup("ht", (.212, -.525, 2.250), (.212, -.505, 2.250), .013, "sari", 20))
    k.parca("Trim", [halka_torus("tc", (.240, -.16, 2.02), .078, .0095, "koyu", 'X', 40, 10), tup("tg", (.228, -.16, 2.02), (.252, -.16, 2.02), .018, "celik", 20), *[tup("tk", (.240, -.16, 2.02), (.240, -.16 + .072 * math.cos(q), 2.02 + .072 * math.sin(q)), .005, "celik", 10) for q in (.4, .4 + TAU / 3, .4 + 2 * TAU / 3)]], (.240, -.16, 2.02))
    # Sağ: iniş takımı kolu, elektrik kutusu, oksijen hortumu
    k.ek(kutu("tk", (-.248, -.40, 2.12), (.030, .150, .120), "gri_koyu", .006), kutu("tky", (-.2325, -.40, 2.12), (.004, .014, .095), "koyu"), kutu("tky2", (-.2325, -.40, 2.12), (.004, .080, .012), "koyu"), tup("tkk", (-.236, -.40, 2.155), (-.205, -.40, 2.168), .006, "celik", 12), tup("tkt", (-.205, -.40, 2.168), (-.182, -.40, 2.176), .014, "kirmizi", 22), yazi("kadran", "TAKIM", (-.2325, -.40, 2.067), .012, (math.pi / 2, 0, math.pi / 2)))
    k.ek(kutu("el", (-.250, -.60, 2.20), (.034, .120, .110), "koyu", .006), yazi("kadran", "IŞIK", (-.2325, -.60, 2.240), .010, (math.pi / 2, 0, math.pi / 2)))
    for i in range(4): k.ek(tup("sg", (-.233, -.640 + i * .027, 2.205), (-.221, -.640 + i * .027, 2.212), .0045, "celik", 10))
    k.hortum([(-.20, -.725, 1.99), (-.235, -.64, 1.95), (-.243, -.45, 1.93), (-.240, -.25, 1.97), (-.225, -.08, 2.08)], .0135, "gri_koyu"); k.kablo([(.245, -.55, 2.17), (.25, -.64, 2.14), (.24, -.715, 2.06), (.18, -.73, 1.99)], .006, "koyu"); k.kablo([(-.245, -.66, 2.16), (-.25, -.70, 2.08), (-.20, -.73, 2.00)], .006, "koyu"); k.kablo([(.262, -.30, 2.10), (.262, 0, 2.08), (.262, .20, 2.12)], .0045, "pirinc")
    # Bacak arasında pusula
    k.kadran("pusula", 0, -.560, 1.985, .058, c, .98); k.ek(tup("pks", (0, -.575, 1.90), (0, -.556, 1.978), .072, "gri_koyu", 36, .070), kutu("pkb", (0, -.64, 1.92), (.06, .15, .02), ic, .006))
    k.ek(kutu("taban", (0, -.28, 1.46), (.54, 1.05, .016), "gri_koyu", .003), kutu("kolt", (0, .02, 1.70), (.40, .36, .06), "deri", .025), kutu("sirt", (0, .235, 2.02), (.42, .07, .66), "deri", .03, (.10, 0, 0)))
    for s in (-1, 1): k.ek(kutu("oluk", (s * .11, -.47, 1.475), (.10, .42, .010), "celik", .003), kutu("kny", (s * .215, .04, 1.78), (.018, .34, .16), ic, .008))
    pedallar(k, -.70, 1.70, .115, "gri")
    # Lövye: halka kabza, ateş düğmesi
    L = [tup("lv", (0, -.36, 1.48), (0, -.40, 1.86), .017, "celik", 20), tup("lm", (0, -.40, 1.84), (0, -.405, 1.90), .024, "koyu", 24), tup("lv2", (0, -.405, 1.88), (0, -.415, 1.975), .014, "celik", 18), halka_torus("hk", (0, -.418, 2.050), .072, .0145, "deri", 'Y', 48, 14), kutu("hg", (0, -.416, 1.985), (.060, .030, .030), "koyu", .008), tup("at", (.030, -.404, 2.112), (.030, -.386, 2.116), .013, "pirinc" if not iic else "kirmizi", 24), kutu("ats", (.030, -.414, 2.112), (.036, .020, .036), "koyu", .006), kutu("fk", (-.050, -.398, 2.00), (.012, .012, .085), "celik", .004)]
    k.parca("Lovye", L, (0, -.36, 1.48)); k.ek(tup("krk", (0, -.36, 1.47), (0, -.362, 1.53), .07, "deri", 28, .028))
    k.bitir((0, -.150, 2.620))

if __name__ == "__main__":
    KP = dict(nud36=nud36, mk1=lambda: hurricane("Hurricane", False), mk2c=lambda: hurricane("HurricaneIIC", True))
    for ad in (sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else KP): KP[ad]()
