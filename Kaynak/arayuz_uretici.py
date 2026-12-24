#!/usr/bin/env python3
"""Rota04 arayüz görsellerini PROSEDÜREL olarak üretir (Pillow).

DİKKAT — dürüst kayıt: bu görseller bir üretken görsel modeliyle (Midjourney,
DALL·E vb.) üretilmedi. Föydeki 10 prompt'un tarif ettiği parçalar (aynı palet,
aynı tuval boyutları, ibresiz kadran, kolsuz gaz yuvası, döşenebilir pusula...)
bu betikle koddan çizildi. Prompt metinleri Assets/Belgeler/PROMPTLAR.md içinde duruyor;
istenirse bir görsel modelle üretilip aynı dosya adıyla Assets/UI/ altına konabilir
(Unity menüsü: Rota04 > UI Görsellerinin Ayarlarını Uygula).

Çalıştırma:  python3 Assets/Belgeler/arayuz_uretici.py   (proje kökünden)
Çıktı: Assets/UI/*.png  +  Assets/Belgeler/atlas_olcumleri.json (ölçülen kutular)
"""
import json
import math
import os
import random

from PIL import Image, ImageChops, ImageDraw, ImageFilter

def _proje_koku():
    d = os.path.dirname(os.path.abspath(__file__))
    while not os.path.isdir(os.path.join(d, "ProjectSettings")):
        yeni = os.path.dirname(d)
        if yeni == d:
            raise SystemExit("Unity proje kökü bulunamadı")
        d = yeni
    return d


KOK = _proje_koku()
BELGELER = os.path.join(KOK, "Assets", "Belgeler")
CIKTI = os.path.join(KOK, "Assets", "UI")
os.makedirs(CIKTI, exist_ok=True)

# Föydeki palet
OLIVE = (0x6B, 0x72, 0x47, 255)
TAN = (0x9A, 0x7B, 0x4F, 255)
OFFW = (0xE8, 0xE2, 0xD0, 255)
RUST = (0x9E, 0x4B, 0x38, 255)
BRASS = (0xB0, 0x8D, 0x57, 255)
DARK = (0x2B, 0x2A, 0x26, 255)


def mix(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(4))


def acik(c, t=0.18):
    return mix(c, (255, 255, 255, 255), t)


def koyu(c, t=0.22):
    return mix(c, DARK, t)


SS = 2  # süper örnekleme: 2x çiz, küçült (kenarlar yumuşak olsun)


class Tuval:
    def __init__(self, w, h, zemin=(0, 0, 0, 0)):
        self.w, self.h = w, h
        self.im = Image.new("RGBA", (w * SS, h * SS), zemin)
        self.d = ImageDraw.Draw(self.im)

    def _p(self, pts):
        return [(x * SS, y * SS) for x, y in pts]

    def _b(self, b):
        return [b[0] * SS, b[1] * SS, b[2] * SS, b[3] * SS]

    def rect(self, b, fill=None, outline=None, genislik=0):
        self.d.rectangle(self._b(b), fill=fill, outline=outline, width=int(genislik * SS))

    def rrect(self, b, r, fill=None, outline=None, genislik=0):
        self.d.rounded_rectangle(self._b(b), radius=r * SS, fill=fill, outline=outline,
                                 width=int(genislik * SS))

    def ellipse(self, b, fill=None, outline=None, genislik=0):
        self.d.ellipse(self._b(b), fill=fill, outline=outline, width=int(genislik * SS))

    def daire(self, cx, cy, r, fill=None, outline=None, genislik=0):
        self.ellipse((cx - r, cy - r, cx + r, cy + r), fill, outline, genislik)

    def poly(self, pts, fill=None, outline=None, genislik=0):
        pts = self._p(pts)
        if fill is not None:
            self.d.polygon(pts, fill=fill)
        if outline is not None and genislik > 0:
            self.d.line(pts + [pts[0]], fill=outline, width=int(genislik * SS), joint="curve")

    def cizgi(self, pts, fill, genislik=1):
        self.d.line(self._p(pts), fill=fill, width=max(1, int(genislik * SS)), joint="curve")

    def maske_poly(self, pts):
        m = Image.new("L", self.im.size, 0)
        ImageDraw.Draw(m).polygon(self._p(pts), fill=255)
        return m

    def maske_daire(self, cx, cy, r):
        m = Image.new("L", self.im.size, 0)
        ImageDraw.Draw(m).ellipse([(cx - r) * SS, (cy - r) * SS, (cx + r) * SS, (cy + r) * SS], fill=255)
        return m

    def maske_rrect(self, b, r):
        m = Image.new("L", self.im.size, 0)
        ImageDraw.Draw(m).rounded_rectangle(self._b(b), radius=r * SS, fill=255)
        return m

    def katman_yapistir(self, katman, maske=None):
        """katman: aynı boyutta RGBA; maske ile kırpılarak üste biner."""
        if maske is not None:
            a = ImageChops.multiply(katman.split()[3], maske)
            katman = katman.copy()
            katman.putalpha(a)
        self.im.alpha_composite(katman)
        self.d = ImageDraw.Draw(self.im)

    def yeni_katman(self):
        return Image.new("RGBA", self.im.size, (0, 0, 0, 0))

    def kaydet(self, ad):
        son = self.im.resize((self.w, self.h), Image.LANCZOS)
        yol = os.path.join(CIKTI, ad)
        son.save(yol)
        print("yazildi:", yol, son.size)
        return son


def perçin(t, x, y, r=5):
    t.daire(x, y, r, fill=BRASS, outline=DARK, genislik=1.5)
    t.daire(x - r * 0.25, y - r * 0.25, r * 0.35, fill=acik(BRASS, 0.45))


def cizik_ve_boya_sokugu(t, maske, rng, adet, renk, uzunluk=(6, 22)):
    """Boya dökülmesi ve çizikler: ince çizgiler/lekeler, şeklin maskesiyle kırpılır."""
    k = t.yeni_katman()
    kd = ImageDraw.Draw(k)
    for _ in range(adet):
        x = rng.uniform(0, t.w)
        y = rng.uniform(0, t.h)
        L = rng.uniform(*uzunluk)
        a = rng.uniform(0, math.pi)
        kd.line([(x * SS, y * SS), ((x + math.cos(a) * L) * SS, (y + math.sin(a) * L) * SS)],
                fill=renk, width=max(1, int(rng.uniform(1, 2.5) * SS)))
    for _ in range(adet // 2):
        x = rng.uniform(0, t.w)
        y = rng.uniform(0, t.h)
        r = rng.uniform(1.5, 4)
        kd.ellipse([(x - r) * SS, (y - r) * SS, (x + r) * SS, (y + r) * SS], fill=renk)
    t.katman_yapistir(k, maske)


# ---------------------------------------------------------------------------
# 01 — HUD çerçevesi 1920x1080
# ---------------------------------------------------------------------------
def hud_cerceve():
    W, H = 1920, 1080
    t = Tuval(W, H)
    rng = random.Random(1101)

    sol = [(0, 640), (36, 636), (120, 650), (230, 690), (330, 760), (410, 850), (470, 940),
           (520, 985), (700, 985), (860, 985), (880, 700), (900, 650), (1020, 650), (1040, 700),
           (1060, 985), (1220, 985), (1400, 985), (1450, 940), (1510, 850), (1590, 760),
           (1690, 690), (1800, 650), (1884, 636), (1920, 640), (1920, 1080), (0, 1080)]
    # Tek parça gövde (altta şerit + iki köşe + ortada gaz plakası yuvası)
    govde = t.maske_poly(sol)
    zemin = t.yeni_katman()
    zd = ImageDraw.Draw(zemin)
    zd.rectangle([0, 0, W * SS, H * SS], fill=OLIVE)
    # panel çizgileri (dikey kaynak dikişleri) ve ikinci ton
    for x in (520, 700, 1220, 1400):
        zd.rectangle([x * SS - 2 * SS, 985 * SS, x * SS + 2 * SS, H * SS], fill=koyu(OLIVE, 0.35))
    zd.rectangle([0, 1020 * SS, W * SS, 1080 * SS], fill=koyu(OLIVE, 0.18))
    t.katman_yapistir(zemin, govde)
    cizik_ve_boya_sokugu(t, govde, rng, 420, mix(TAN, OLIVE, 0.35), (5, 20))
    cizik_ve_boya_sokugu(t, govde, rng, 160, koyu(OLIVE, 0.45), (8, 30))
    # dış kontur + pirinç kenar şeridi (üst kenar boyunca)
    t.poly(sol, outline=DARK, genislik=5)
    ust = [(0, 640), (36, 636), (120, 650), (230, 690), (330, 760), (410, 850), (470, 940),
           (520, 985), (860, 985), (880, 700), (900, 650), (1020, 650), (1040, 700), (1060, 985),
           (1400, 985), (1450, 940), (1510, 850), (1590, 760), (1690, 690), (1800, 650),
           (1884, 636), (1920, 640)]
    t.cizgi(ust, BRASS, 7)
    t.cizgi([(x, y + 7) for x, y in ust], koyu(BRASS, 0.5), 2)

    # --- Sol: boş YUVARLAK gösterge yuvası ---
    cx, cy = 215, 860
    t.daire(cx, cy, 158, fill=BRASS, outline=DARK, genislik=4)
    t.daire(cx, cy, 146, fill=koyu(BRASS, 0.45), outline=DARK, genislik=3)
    t.daire(cx, cy, 138, fill=DARK)
    for i in range(8):
        a = math.radians(22.5 + 45 * i)
        perçin(t, cx + 152 * math.cos(a), cy + 152 * math.sin(a), 5.5)

    # --- Sağ: boş DİKDÖRTGEN pano yuvası ---
    px0, py0, px1, py1 = 1560, 780, 1870, 1040
    t.rrect((px0 - 14, py0 - 14, px1 + 14, py1 + 14), 14, fill=BRASS, outline=DARK, genislik=4)
    t.rrect((px0 - 4, py0 - 4, px1 + 4, py1 + 4), 10, fill=koyu(BRASS, 0.45), outline=DARK, genislik=3)
    t.rrect((px0, py0, px1, py1), 8, fill=DARK)
    for x in (px0 - 7, px1 + 7):
        for y in (py0 - 7, py1 + 7):
            perçin(t, x, y, 5.5)

    # --- Orta: gaz plakasının oturacağı yuva çerçevesi ---
    t.rrect((866, 640, 1054, 1000), 12, fill=koyu(OLIVE, 0.28), outline=DARK, genislik=4)
    for x in (884, 1036):
        for y in (662, 984):
            perçin(t, x, y, 5)

    # --- Alt şerit perçin sırası ---
    for x in range(560, 1380, 56):
        if 850 < x < 1070:
            continue
        perçin(t, x, 1010, 5)
        perçin(t, x, 1056, 5)
    for x in (40, 110, 180, 250, 320, 390):
        perçin(t, x, 1060, 5)
    for x in (1530, 1600, 1670, 1740, 1810, 1880):
        perçin(t, x, 1060, 5)
    # Köşe pirinç tutucular
    for (x, y, dx) in ((24, 656, 1), (1896, 656, -1)):
        t.poly([(x - 22, y - 20), (x + 38 * dx, y - 20), (x + 38 * dx, y + 70), (x - 22, y + 70)],
               fill=BRASS, outline=DARK, genislik=3)
        perçin(t, x + 8 * dx, y, 5)
        perçin(t, x + 8 * dx, y + 48, 5)
    t.kaydet("hud-cerceve.png")
    return {"yuvarlak": [cx, cy, 138], "dikdortgen": [px0, py0, px1, py1],
            "gaz": [866, 640, 1054, 1000]}


# ---------------------------------------------------------------------------
# 02 — Kadranlar (ibresiz) 512x512, iki ayrı dosya
# ---------------------------------------------------------------------------
IBRE_BAS, IBRE_BIT = -140.0, 140.0


def _kadran_gorunumu(t, S):
    c = S / 2
    t.daire(c, c, 254, fill=BRASS, outline=DARK, genislik=5)
    t.daire(c, c, 236, fill=koyu(BRASS, 0.4), outline=DARK, genislik=3)
    t.daire(c, c, 224, fill=OFFW, outline=DARK, genislik=3)
    for i in range(6):
        a = math.radians(30 + 60 * i)
        perçin(t, c + 245 * math.cos(a), c + 245 * math.sin(a), 6)


def _isaret(t, S, aci_derece, r0, r1, kalinlik, renk):
    c = S / 2
    # aci 0 = yukarı, saat yönünde pozitif
    a = math.radians(aci_derece)
    ux, uy = math.sin(a), -math.cos(a)
    t.cizgi([(c + ux * r0, c + uy * r0), (c + ux * r1, c + uy * r1)], renk, kalinlik)


def _isik_cizgisi(t, S):
    k = t.yeni_katman()
    kd = ImageDraw.Draw(k)
    kd.polygon([(60 * SS, 140 * SS), (150 * SS, 60 * SS), (200 * SS, 60 * SS), (60 * SS, 190 * SS)],
               fill=(255, 255, 255, 56))
    t.katman_yapistir(k, t.maske_daire(S / 2, S / 2, 222))


def gosterge_hiz():
    S = 512
    t = Tuval(S, S)
    _kadran_gorunumu(t, S)
    c = S / 2
    # 0..42 m/s: her 2 m/s'de bir çentik, 10'ların katında uzun; 26 m/s kalkış eşiği kırmızı
    for v in range(0, 43, 2):
        aci = IBRE_BAS + (IBRE_BIT - IBRE_BAS) * v / 42.0
        uzun = v % 10 == 0
        _isaret(t, S, aci, 168 if uzun else 184, 208, 6 if uzun else 3.5, DARK)
    aci26 = IBRE_BAS + (IBRE_BIT - IBRE_BAS) * 26 / 42.0
    _isaret(t, S, aci26, 160, 210, 9, RUST)
    # yay (çentiklerin altında ince halka)
    for i in range(0, 281):
        aci = IBRE_BAS + i
        a = math.radians(aci)
        x, y = c + math.sin(a) * 160, c - math.cos(a) * 160
        t.daire(x, y, 1.6, fill=DARK)
    # etiket plakası (boş)
    t.rrect((196, 352, 316, 398), 6, fill=DARK, outline=BRASS, genislik=3)
    _isik_cizgisi(t, S)
    t.kaydet("gosterge-hiz.png")


def gosterge_yukseklik():
    S = 512
    t = Tuval(S, S)
    _kadran_gorunumu(t, S)
    c = S / 2
    # dış halka: 0..400 m, her 20 m çentik, 100'lerde uzun
    for m in range(0, 401, 20):
        aci = IBRE_BAS + (IBRE_BIT - IBRE_BAS) * m / 400.0
        uzun = m % 100 == 0
        _isaret(t, S, aci, 168 if uzun else 184, 208, 6 if uzun else 3.5, DARK)
    # iç halka: yarıçap ~112, daha küçük çentikler (iki eşmerkezli halka)
    t.daire(c, c, 138, outline=DARK, genislik=2)
    for m in range(0, 401, 50):
        aci = IBRE_BAS + (IBRE_BIT - IBRE_BAS) * m / 400.0
        _isaret(t, S, aci, 118, 136, 4, DARK)
    t.rrect((196, 352, 316, 398), 6, fill=DARK, outline=BRASS, genislik=3)
    _isik_cizgisi(t, S)
    t.kaydet("gosterge-yukseklik.png")


# ---------------------------------------------------------------------------
# 03 — İbre (tek başına) 512x512, göbek tam merkezde, yukarı bakıyor
# ---------------------------------------------------------------------------
def gosterge_ibre():
    S = 512
    t = Tuval(S, S)
    c = S / 2
    gov = [(c, 14), (c + 15, 238), (c + 11, 336), (c - 11, 336), (c - 15, 238)]
    t.poly(gov, fill=RUST, outline=DARK, genislik=4)
    t.cizgi([(c, 30), (c, 330)], mix(RUST, OFFW, 0.35), 3)
    t.daire(c, c, 30, fill=BRASS, outline=DARK, genislik=4)
    t.daire(c, c, 11, fill=DARK)
    t.daire(c - 8, c - 9, 5, fill=acik(BRASS, 0.5))
    t.kaydet("gosterge-ibre.png")


# ---------------------------------------------------------------------------
# 04 — Gaz kolu plakası (kolsuz) 256x1024
# ---------------------------------------------------------------------------
KALKIS_ORANI = 26.0 / 42.0


def gaz_kolu_yuva():
    W, H = 256, 1024
    t = Tuval(W, H)
    rng = random.Random(1104)
    plaka = (8, 8, 248, 1016)
    t.rrect(plaka, 22, fill=BRASS, outline=DARK, genislik=5)
    pm = t.maske_rrect(plaka, 22)
    cizik_ve_boya_sokugu(t, pm, rng, 160, koyu(BRASS, 0.3), (4, 16))
    t.rrect((16, 16, 240, 1008), 16, outline=koyu(BRASS, 0.45), genislik=3)
    # sol: BOŞ kanal
    kanal = (38, 70, 104, 954)
    t.rrect((kanal[0] - 6, kanal[1] - 6, kanal[2] + 6, kanal[3] + 6), 20, fill=koyu(BRASS, 0.5), outline=DARK, genislik=3)
    t.rrect(kanal, 16, fill=DARK)
    t.rrect((kanal[0] + 24, kanal[1] + 14, kanal[0] + 30, kanal[3] - 14), 3, fill=mix(DARK, BRASS, 0.18))
    # sağ: bölmeli şerit
    bar = (150, 70, 216, 954)
    t.rrect((bar[0] - 6, bar[1] - 6, bar[2] + 6, bar[3] + 6), 12, fill=koyu(BRASS, 0.5), outline=DARK, genislik=3)
    t.rect(bar, fill=DARK)
    yalt, yust = bar[3], bar[1]
    uzunluk = yalt - yust
    esik_y = yalt - uzunluk * KALKIS_ORANI
    n = 24
    seg = uzunluk / n
    for i in range(n):
        y1 = yalt - i * seg - 3
        y0 = yalt - (i + 1) * seg + 3
        merkez = (y0 + y1) / 2
        renk = OLIVE if merkez > esik_y else OFFW
        t.rect((bar[0] + 6, y0, bar[2] - 6, y1), fill=renk, outline=DARK, genislik=1.5)
    t.rect((bar[0] - 12, esik_y - 4, bar[2] + 12, esik_y + 4), fill=RUST, outline=DARK, genislik=2)
    for x in (30, 226):
        for y in (34, 990):
            perçin(t, x, y, 6)
    t.kaydet("gaz-kolu-yuva.png")
    return {"kanal": list(kanal), "bar": list(bar), "esik_y": esik_y, "tuval": [W, H]}


# ---------------------------------------------------------------------------
# 05 — Gaz kolu topuzu 512x512 (tek başına)
# ---------------------------------------------------------------------------
def gaz_kolu_topuz():
    S = 512
    t = Tuval(S, S)
    c = S / 2
    # kısa mil (altta)
    t.rect((c - 22, 300, c + 22, 440), fill=koyu(BRASS, 0.35), outline=DARK, genislik=4)
    t.rect((c - 22, 300, c - 8, 440), fill=mix(BRASS, OFFW, 0.1))
    t.rrect((c - 38, 290, c + 38, 322), 8, fill=BRASS, outline=DARK, genislik=4)   # yaka
    # topuz başı (yandan): tırtıklı pirinç
    t.rrect((c - 118, 70, c + 118, 300), 52, fill=BRASS, outline=DARK, genislik=5)
    for i in range(-5, 6):
        x = c + i * 21
        t.cizgi([(x, 92), (x, 280)], koyu(BRASS, 0.45), 3.5)
    t.rrect((c - 118, 70, c - 70, 300), 40, outline=None)
    k = t.yeni_katman()
    ImageDraw.Draw(k).rounded_rectangle([(c - 100) * SS, 86 * SS, (c - 70) * SS, 190 * SS], radius=14 * SS,
                                         fill=(255, 255, 255, 60))
    t.katman_yapistir(k)
    t.rrect((c - 118, 70, c + 118, 300), 52, outline=DARK, genislik=5)
    t.kaydet("gaz-kolu-topuz.png")
    return {"bas_merkez_y": 185.0 / S}


# ---------------------------------------------------------------------------
# 06 — Pusula şeridi 1536x128 (soldan sağa döşenebilir)
#   1 doku genişliği = 180°; art'taki 0° yönü u = 0.5 noktasında; 9°'de bir çentik,
#   her 5. çentik uzun (=45°), 45°'nin katlarında boş etiket plakaları.
# ---------------------------------------------------------------------------
BANT_UST_PX, BANT_ALT_PX = 56, 120


def pusula_serit():
    W, H = 1536, 128
    t = Tuval(W, H)
    # yardımcı: yatayda sarmalı çiz (x ± W kopyaları) → kenarlar tutar
    def sarmal(fn):
        for off in (-W, 0, W):
            fn(off)

    # bant
    t.rect((0, BANT_UST_PX, W, BANT_ALT_PX), fill=OFFW)
    t.rect((0, BANT_UST_PX, W, BANT_UST_PX + 5), fill=BRASS)
    t.rect((0, BANT_ALT_PX - 5, W, BANT_ALT_PX), fill=BRASS)
    t.cizgi([(0, BANT_UST_PX), (W, BANT_UST_PX)], DARK, 2)
    t.cizgi([(0, BANT_ALT_PX), (W, BANT_ALT_PX)], DARK, 2)
    # çentikler: 20 çentik / 180° (9°); u = 0.5 + k/20
    for k in range(20):
        x = (0.5 + k / 20.0) % 1.0 * W
        uzun = k % 5 == 0
        h = 24 if uzun else 13
        gen = 5 if uzun else 3

        def ciz(off, x=x, h=h, gen=gen):
            t.cizgi([(x + off, BANT_ALT_PX - 5), (x + off, BANT_ALT_PX - 5 - h)], DARK, gen)
        sarmal(ciz)
    # boş etiket plakaları (45°'lerin katları): u = 0.5 + k/4
    for k in range(4):
        x = (0.5 + k / 4.0) % 1.0 * W

        def plaka(off, x=x):
            t.rrect((x + off - 20, BANT_UST_PX + 8, x + off + 20, BANT_UST_PX + 40), 4,
                    fill=acik(OFFW, 0.3), outline=DARK, genislik=2)
        sarmal(plaka)
    # dizin üçgeni: bandın ÜSTÜNDE, ayrı, ortada (u = 0.5)
    cx = W / 2
    t.poly([(cx - 22, 8), (cx + 22, 8), (cx, 48)], fill=RUST, outline=DARK, genislik=3)
    t.kaydet("pusula-serit.png")
    return {"tuval": [W, H], "bant_ust": BANT_UST_PX, "bant_alt": BANT_ALT_PX, "uc_x": cx}


# ---------------------------------------------------------------------------
# 07 — Hedef işaretleri atlası 1024x1024
# ---------------------------------------------------------------------------
def _nisan(t, x0, y0, x1, y1, kol, kalin, dolgu, kontur):
    # dört köşe çentiği (L biçimli); kontur = koyu, dolgu = açık
    for (cx, cy, sx, sy) in ((x0, y0, 1, 1), (x1, y0, -1, 1), (x0, y1, 1, -1), (x1, y1, -1, -1)):
        pts = [(cx, cy), (cx + sx * kol, cy), (cx + sx * kol, cy + sy * kalin),
               (cx + sx * kalin, cy + sy * kalin), (cx + sx * kalin, cy + sy * kol), (cx, cy + sy * kol)]
        t.poly(pts, fill=dolgu, outline=kontur, genislik=3)


def hedef_isaretleri():
    W, H = 1024, 1024
    t = Tuval(W, H)
    rng = random.Random(1107)
    # A: kalın ana nişan (300x300)
    _nisan(t, 40, 40, 340, 340, 96, 30, OFFW, DARK)
    # B: ince, küçük, açık yan nişan (200x200)
    _nisan(t, 450, 70, 650, 270, 58, 12, mix(OFFW, BRASS, 0.35), mix(DARK, OLIVE, 0.4))
    # C: yön oku (yukarı-sağ) ~ 220x220
    ox, oy = 740, 60
    ok = [(ox + 40, oy + 180), (ox + 40, oy + 100), (ox + 6, oy + 100), (ox + 110, oy + 6),
          (ox + 214, oy + 100), (ox + 180, oy + 100), (ox + 180, oy + 180)]
    # yukarı bakan oku -45° döndür → yukarı-sağ
    cx, cy = ox + 110, oy + 110
    a = math.radians(45)
    dön = [((x - cx) * math.cos(a) - (y - cy) * math.sin(a) + cx,
            (x - cx) * math.sin(a) + (y - cy) * math.cos(a) + cy) for x, y in ok]
    t.poly(dön, fill=OFFW, outline=DARK, genislik=4)
    # D: plaka-fotoğraf makinesi simgesi ~ 240x190
    kx, ky = 60, 430
    t.rrect((kx, ky + 40, kx + 240, ky + 190), 16, fill=OFFW, outline=DARK, genislik=5)
    t.rrect((kx + 80, ky + 10, kx + 160, ky + 50), 8, fill=OFFW, outline=DARK, genislik=5)
    t.daire(kx + 120, ky + 118, 52, fill=DARK)
    t.daire(kx + 120, ky + 118, 38, fill=BRASS, outline=DARK, genislik=3)
    t.daire(kx + 120, ky + 118, 16, fill=DARK)
    t.rect((kx + 192, ky + 62, kx + 222, ky + 82), fill=RUST, outline=DARK, genislik=3)
    # E: bantlı kâğıt görev listesi çerçevesi ~ 520x560
    lx0, ly0, lx1, ly1 = 400, 400, 920, 960
    kagit = t.yeni_katman()
    kd = ImageDraw.Draw(kagit)
    kd.polygon([(lx0 * SS, (ly0 + 6) * SS), ((lx1 - 4) * SS, ly0 * SS), (lx1 * SS, (ly1 - 6) * SS),
                ((lx0 + 5) * SS, ly1 * SS)], fill=OFFW)
    t.katman_yapistir(kagit)
    t.poly([(lx0, ly0 + 6), (lx1 - 4, ly0), (lx1, ly1 - 6), (lx0 + 5, ly1)], outline=DARK, genislik=5)
    for i in range(3):
        y = ly0 + 230 + i * 120
        t.cizgi([(lx0 + 50, y), (lx1 - 50, y)], mix(DARK, OFFW, 0.35), 4)
    # bant parçaları (köşelerde)
    for (bx, by, ang) in ((lx0 - 4, ly0 + 24, -35), (lx1 - 20, ly0 + 8, 35)):
        t.poly([(bx, by), (bx + 60, by - 14), (bx + 74, by + 20), (bx + 14, by + 34)],
               fill=mix(BRASS, OFFW, 0.55), outline=None)
    # perçinli metal klips (üstte)
    t.rrect((lx0 + 190, ly0 - 26, lx0 + 330, ly0 + 64), 12, fill=BRASS, outline=DARK, genislik=5)
    t.rect((lx0 + 215, ly0 + 22, lx0 + 305, ly0 + 30), fill=koyu(BRASS, 0.5))
    perçin(t, lx0 + 215, ly0 - 2, 6)
    perçin(t, lx0 + 305, ly0 - 2, 6)
    t.kaydet("hedef-isaretleri.png")


# ---------------------------------------------------------------------------
# 08 — Düğme seti 768x1024
# ---------------------------------------------------------------------------
def dugme_seti():
    W, H = 768, 1024
    t = Tuval(W, H)
    rng = random.Random(1108)
    durumlar = ["bosta", "ustunde", "basili", "pasif"]
    kutular = {}

    def plaka(b, durum, kare=False):
        x0, y0, x1, y1 = b
        r = 18
        if durum == "bosta":
            dolgu, kontur = OFFW, DARK
        elif durum == "ustunde":
            dolgu, kontur = acik(OFFW, 0.35), DARK
        elif durum == "basili":
            dolgu, kontur = koyu(OFFW, 0.28), DARK
        else:
            gri = mix(OFFW, (150, 150, 145, 255), 0.5)
            dolgu, kontur = gri, mix(DARK, (150, 150, 145, 255), 0.5)
        t.rrect(b, r, fill=dolgu, outline=kontur, genislik=5)
        m = t.maske_rrect(b, r)
        # hafif fırça dokusu (yatay ince çizgiler)
        k = t.yeni_katman()
        kd = ImageDraw.Draw(k)
        for y in range(int(y0) + 6, int(y1) - 4, 6):
            kd.line([(x0 * SS, y * SS), (x1 * SS, y * SS)], fill=(0, 0, 0, 14), width=SS)
        t.katman_yapistir(k, m)
        if durum == "ustunde":
            t.rrect((x0 + 5, y0 + 5, x1 - 5, y1 - 5), r - 4, outline=BRASS, genislik=4)
        if durum == "basili":
            # iç gölge
            k = t.yeni_katman()
            kd = ImageDraw.Draw(k)
            kd.rounded_rectangle([x0 * SS, y0 * SS, x1 * SS, (y0 + 16) * SS], radius=r * SS, fill=(0, 0, 0, 70))
            t.katman_yapistir(k, m)
        # perçinler (kısa kenarlarda ikişer; pasifte parlama yok)
        if not kare:
            for xx in (x0 + 22, x1 - 22):
                for yy in (y0 + (y1 - y0) * 0.3, y0 + (y1 - y0) * 0.7):
                    if durum == "pasif":
                        t.daire(xx, yy, 5, fill=mix(BRASS, (150, 150, 145, 255), 0.6), outline=kontur, genislik=1.5)
                    else:
                        perçin(t, xx, yy, 5)
        else:
            for xx in (x0 + 16, x1 - 16):
                for yy in (y0 + 16, y1 - 16):
                    if durum == "pasif":
                        t.daire(xx, yy, 4, fill=mix(BRASS, (150, 150, 145, 255), 0.6), outline=kontur, genislik=1.5)
                    else:
                        perçin(t, xx, yy, 4)

    for i, d in enumerate(durumlar):
        b = (104, 40 + i * 150, 664, 160 + i * 150)
        plaka(b, d)
        kutular[d] = list(b)
    kare = {}
    for i, d in enumerate(durumlar):
        b = (64 + i * 170, 740, 184 + i * 170, 860)
        plaka(b, d, kare=True)
        kare[d] = list(b)
    t.kaydet("dugme-seti.png")
    return {"plaka": kutular, "kare": kare}


# ---------------------------------------------------------------------------
# 09 — Görev sonu puan tablosu 1024x1280
# ---------------------------------------------------------------------------
def puan_tablosu():
    W, H = 1024, 1280
    t = Tuval(W, H)
    rng = random.Random(1109)
    # pano
    t.rrect((20, 20, 1004, 1260), 26, fill=koyu(OLIVE, 0.25), outline=DARK, genislik=6)
    pm = t.maske_rrect((20, 20, 1004, 1260), 26)
    cizik_ve_boya_sokugu(t, pm, rng, 220, koyu(OLIVE, 0.55), (6, 26))
    # kâğıt
    kx0, ky0, kx1, ky1 = 90, 120, 960, 1210
    t.poly([(kx0, ky0 + 4), (kx1 - 6, ky0), (kx1, ky1 - 5), (kx0 + 4, ky1)], fill=OFFW, outline=DARK, genislik=5)
    # kahve lekesi (soluk halka)
    k = t.yeni_katman()
    kd = ImageDraw.Draw(k)
    kd.ellipse([620 * SS, 940 * SS, 800 * SS, 1120 * SS], outline=(155, 123, 79, 110), width=9 * SS)
    kd.ellipse([628 * SS, 948 * SS, 792 * SS, 1112 * SS], fill=(155, 123, 79, 28))
    t.katman_yapistir(k)
    # delikler
    for y in (260, 640, 1020):
        t.daire(128, y, 17, fill=koyu(OLIVE, 0.25), outline=DARK, genislik=3)
    # tablo ızgarası: 6 satır x 2 sütun
    tx0, ty0, tx1, ty1 = 190, 330, 910, 1130
    satir_h = (ty1 - ty0) / 6.0
    kol_x = tx0 + (tx1 - tx0) * 0.62
    t.rect((tx0, ty0, tx1, ty1), outline=DARK, genislik=4)
    for i in range(1, 6):
        y = ty0 + i * satir_h
        t.cizgi([(tx0, y), (tx1, y)], DARK, 8 if i == 5 else 3)   # toplamın üstünde kalın çizgi
    t.cizgi([(kol_x, ty0), (kol_x, ty1)], DARK, 3)
    # üst başlık şeridi (yazısız) + mühür halkası
    t.rect((190, 190, 700, 232), fill=mix(OFFW, DARK, 0.12))
    t.cizgi([(190, 252), (700, 252)], DARK, 3)
    t.daire(820, 240, 62, outline=RUST, genislik=7)
    t.daire(820, 240, 46, outline=RUST, genislik=3)
    # pano klipsi
    t.rrect((380, 40, 640, 150), 14, fill=BRASS, outline=DARK, genislik=5)
    t.rect((418, 108, 602, 120), fill=koyu(BRASS, 0.5))
    perçin(t, 410, 74, 7)
    perçin(t, 610, 74, 7)
    t.kaydet("puan-tablosu.png")
    return {"tuval": [W, H], "tablo": [tx0, ty0, tx1, ty1], "kolon_x": kol_x, "satir": 6}


# ---------------------------------------------------------------------------
# 10 — Ana menü arka planı 1920x1080 (opak)
# ---------------------------------------------------------------------------
def menu_arkaplan():
    W, H = 1920, 1080
    im = Image.new("RGBA", (W, H), OFFW)
    d = ImageDraw.Draw(im)
    ufuk = 560
    # gökyüzü: iki duraklı geçiş (şafak)
    for y in range(ufuk):
        tt = y / ufuk
        d.line([(0, y), (W, y)], fill=mix(mix(OFFW, TAN, 0.55), OFFW, tt))
    # deniz (bakır): iki duraklı geçiş
    for y in range(ufuk, H):
        tt = (y - ufuk) / (H - ufuk)
        d.line([(0, y), (W, y)], fill=mix(mix(BRASS, OFFW, 0.35), mix(TAN, OLIVE, 0.5), tt))
    rng = random.Random(1110)
    # uzak katmanlar (hava perspektifi: açık tonlar)
    def tepe(taban, yuk, renk, tohum):
        r = random.Random(tohum)
        pts = [(0, ufuk)]
        x = 0
        while x < W:
            pts.append((x, ufuk - yuk * (0.4 + 0.6 * abs(math.sin(x / 260.0 + r.random())))))
            x += 90
        pts += [(W, ufuk), (W, ufuk + taban), (0, ufuk + taban)]
        d.polygon(pts, fill=renk)
    tepe(14, 60, mix(OFFW, TAN, 0.25), 1)
    # kıyı burnu (sağ) + deniz feneri
    bur = [(1150, ufuk + 4), (1300, ufuk - 26), (1500, ufuk - 52), (1660, ufuk - 64), (1760, ufuk - 40),
           (1920, ufuk - 12), (1920, ufuk + 30), (1150, ufuk + 30)]
    d.polygon(bur, fill=mix(OLIVE, OFFW, 0.38))
    d.polygon([(1180, ufuk + 8), (1380, ufuk - 6), (1560, ufuk + 14), (1700, ufuk + 6), (1920, ufuk + 22),
               (1920, ufuk + 44), (1180, ufuk + 44)], fill=mix(OLIVE, TAN, 0.4))
    lx = 1655
    d.polygon([(lx - 11, ufuk - 64), (lx + 11, ufuk - 64), (lx + 7, ufuk - 218), (lx - 7, ufuk - 218)], fill=OFFW)
    d.polygon([(lx - 9, ufuk - 118), (lx + 9, ufuk - 118), (lx + 8, ufuk - 140), (lx - 8, ufuk - 140)], fill=RUST)
    d.rectangle([lx - 10, ufuk - 232, lx + 10, ufuk - 218], fill=DARK)
    d.polygon([(lx - 12, ufuk - 232), (lx + 12, ufuk - 232), (lx, ufuk - 250)], fill=RUST)
    d.line([(lx - 11, ufuk - 64), (lx + 11, ufuk - 64)], fill=DARK, width=3)
    # deniz üstü yatay hava çizgileri
    for i in range(14):
        y = ufuk + 40 + i * 28 + rng.randint(-6, 6)
        x = rng.randint(0, W - 300)
        d.line([(x, y), (x + rng.randint(120, 380), y)], fill=mix(OFFW, BRASS, 0.5), width=3)
    # kara: pist yönü denize doğru; orta plan çalılık (zeytin)
    kara = [(0, ufuk + 10), (700, ufuk + 6), (1010, ufuk + 40), (1200, ufuk + 110), (1320, H), (0, H)]
    d.polygon(kara, fill=mix(OLIVE, OFFW, 0.18))
    ön = [(0, ufuk + 190), (460, ufuk + 160), (900, ufuk + 230), (1180, H), (0, H)]
    d.polygon(ön, fill=OLIVE)
    # pist (dolu toprak): perspektifte denize doğru daralan bant
    pist = [(660, H), (840, H), (1062, ufuk + 96), (1022, ufuk + 94)]
    d.polygon(pist, fill=TAN)
    d.line([(752, H), (1042, ufuk + 95)], fill=mix(TAN, OFFW, 0.6), width=5)
    # uzun bantlar halinde çalılık
    for i in range(46):
        x = rng.randint(0, 880)
        y = rng.randint(ufuk + 220, H - 20)
        w = rng.randint(30, 90)
        d.ellipse([x, y, x + w, y + w // 3], fill=koyu(OLIVE, 0.22))
    # kontrol kulübesi (bodur) + rüzgâr çorabı
    d.rectangle([590, ufuk + 188, 700, ufuk + 238], fill=DARK)
    d.polygon([(580, ufuk + 188), (710, ufuk + 188), (690, ufuk + 164), (600, ufuk + 164)], fill=RUST)
    d.line([(540, ufuk + 232), (540, ufuk + 112)], fill=DARK, width=6)
    d.polygon([(540, ufuk + 112), (606, ufuk + 122), (606, ufuk + 140), (540, ufuk + 140)], fill=RUST)
    d.polygon([(560, ufuk + 112), (576, ufuk + 114), (576, ufuk + 140), (560, ufuk + 140)], fill=OFFW)
    # apron üstünde park etmiş çift kanatlı uçak (siluet)
    ax, ay = 880, ufuk + 322
    d.polygon([(ax - 120, ay - 40), (ax + 120, ay - 40), (ax + 120, ay - 30), (ax - 120, ay - 30)], fill=DARK)   # üst kanat
    d.polygon([(ax - 110, ay + 8), (ax + 110, ay + 8), (ax + 110, ay + 18), (ax - 110, ay + 18)], fill=DARK)     # alt kanat
    d.polygon([(ax - 130, ay - 6), (ax + 90, ay - 18), (ax + 150, ay - 6), (ax + 90, ay + 10), (ax - 130, ay + 6)], fill=DARK)  # gövde
    d.polygon([(ax - 150, ay - 40), (ax - 128, ay - 40), (ax - 120, ay + 4), (ax - 140, ay + 4)], fill=DARK)    # kuyruk
    for dx in (-60, 60):
        d.line([(ax + dx, ay - 30), (ax + dx - 14, ay + 8)], fill=DARK, width=5)
        d.line([(ax + dx, ay - 30), (ax + dx + 14, ay + 8)], fill=DARK, width=5)
    d.ellipse([ax + 62, ay + 14, ax + 94, ay + 46], fill=DARK)
    d.ellipse([ax - 28, ay + 14, ax + 4, ay + 46], fill=DARK)
    d.line([(ax + 150, ay - 40), (ax + 150, ay + 16)], fill=DARK, width=6)   # pervane
    # yoğun hava puslu perde (ufka doğru)
    pus = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    pd = ImageDraw.Draw(pus)
    for y in range(ufuk - 120, ufuk + 150):
        a = int(150 * (1 - abs(y - ufuk) / 150.0)) if abs(y - ufuk) < 150 else 0
        if a > 0:
            pd.line([(0, y), (W, y)], fill=(232, 226, 208, a))
    im.alpha_composite(pus)
    # sol üçte bir sakin kalsın: hafif açıcı perde
    sol = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sol)
    for x in range(0, 640):
        a = int(70 * (1 - x / 640.0))
        sd.line([(x, 0), (x, H)], fill=(232, 226, 208, a))
    im.alpha_composite(sol)
    im = im.convert("RGB").convert("RGBA")
    yol = os.path.join(CIKTI, "menu-arkaplan.png")
    im.save(yol)
    print("yazildi:", yol, im.size)


# ---------------------------------------------------------------------------
# Ölçüm: atlastan parça kutularını GÖZLE DEĞİL piksel alfasından bul
# ---------------------------------------------------------------------------
def olc_atlas():
    im = Image.open(os.path.join(CIKTI, "hedef-isaretleri.png")).convert("RGBA")
    W, H = im.size
    a = im.split()[3].point(lambda v: 255 if v > 8 else 0)
    # kaba bölgeler (elemanlar arasında boşluk var): her bölgenin alfasının sınırlayıcı kutusu
    bolgeler = {
        "AnaNisan": (0, 0, 400, 400),
        "YanNisan": (400, 0, 700, 330),
        "Ok": (700, 0, 1024, 330),
        "KameraSimgesi": (0, 400, 380, 700),
        "GorevListesi": (380, 360, 1024, 1024),
    }
    sonuc = {}
    for ad, (x0, y0, x1, y1) in bolgeler.items():
        bb = a.crop((x0, y0, x1, y1)).getbbox()
        gx0, gy0, gx1, gy1 = bb[0] + x0, bb[1] + y0, bb[2] + x0, bb[3] + y0
        sonuc[ad] = {"piksel": [gx0, gy0, gx1, gy1],
                     "xMin": round(gx0 / W, 4), "yMin": round(gy0 / H, 4),
                     "xMax": round(gx1 / W, 4), "yMax": round(gy1 / H, 4)}
    return sonuc


def olc_pusula():
    im = Image.open(os.path.join(CIKTI, "pusula-serit.png")).convert("RGBA")
    W, H = im.size
    kol0 = im.crop((0, 0, 1, H)).split()[3]
    bb = kol0.getbbox()   # bant satırları (üçgen x=0'da yok)
    return {"bantUst": round(bb[1] / H, 4), "bantAlt": round(bb[3] / H, 4),
            "ustPiksel": bb[1], "altPiksel": bb[3], "tuval": [W, H]}


if __name__ == "__main__":
    olc = {}
    olc["cerceve"] = hud_cerceve()
    gosterge_hiz()
    gosterge_yukseklik()
    gosterge_ibre()
    olc["gaz_yuva"] = gaz_kolu_yuva()
    olc["topuz"] = gaz_kolu_topuz()
    olc["pusula_tasarim"] = pusula_serit()
    hedef_isaretleri()
    olc["dugme"] = dugme_seti()
    olc["puan_tablosu"] = puan_tablosu()
    menu_arkaplan()
    olc["atlas_olculen"] = olc_atlas()
    olc["pusula_olculen"] = olc_pusula()
    with open(os.path.join(BELGELER, "atlas_olcumleri.json"), "w", encoding="utf8") as f:
        json.dump(olc, f, indent=2, ensure_ascii=False)
    print(json.dumps(olc["atlas_olculen"], indent=1))
    print(json.dumps(olc["pusula_olculen"]))
