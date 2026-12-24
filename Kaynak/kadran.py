# Kokpit saatlerinin yüzleri: python3 Kaynak/kadran.py
# Ölçekler Assets/Scripts/Kokpit.cs içindeki tabloyla aynıdır (ibre açısı oradan hesaplanır).
import math, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter
KOK = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); C = os.path.join(KOK, "Assets/Resources/Kokpit"); os.makedirs(C, exist_ok=True)
YAZI = os.path.join(KOK, "Assets/Resources/Yazi/EBGaramond.ttf"); B = 1024; O = B // 2
STIL = {"krem": dict(z=(226, 216, 190), y=(28, 24, 20), k=(168, 34, 22)), "siyah": dict(z=(17, 17, 19), y=(222, 226, 200), k=(214, 70, 40)), "fosfor": dict(z=(12, 14, 14), y=(176, 214, 150), k=(224, 150, 40))}
def F(b):
    f = ImageFont.truetype(YAZI, b)
    try: f.set_variation_by_axes([600])
    except Exception: pass
    return f
def uc(a, r): a = math.radians(a); return O + math.sin(a) * r, O - math.cos(a) * r
def yuz(st):
    im = Image.new("RGB", (B, B), st["z"]); d = ImageDraw.Draw(im); return im, d
def yazi(d, x, y, t, b, c): d.text((x, y), t, font=F(b), fill=c, anchor="mm")
def bitir(im, ad):
    g = Image.new("L", (B, B), 0); ImageDraw.Draw(g).ellipse((40, 40, B - 40, B - 40), fill=255); g = g.filter(ImageFilter.GaussianBlur(46)); k = Image.new("RGB", (B, B), (0, 0, 0)); im = Image.composite(im, Image.blend(im, k, .55), g)
    m = Image.new("L", (B, B), 0); ImageDraw.Draw(m).ellipse((6, 6, B - 6, B - 6), fill=255); im.putalpha(m)
    im.resize((512, 512), Image.LANCZOS).save(os.path.join(C, ad + ".png"))
def olcek(stil, tip, a0, a1, v0, v1, ana, ara, ad, birim, bic=lambda v: "%g" % v, tehlike=None, rb=92, son=True):
    st = STIL[stil]; im, d = yuz(st); A = lambda v: a0 + (a1 - a0) * (v - v0) / (v1 - v0)
    if tehlike:
        for q in tehlike: d.arc((58, 58, B - 58, B - 58), A(q[0]) - 90, A(q[1]) - 90, fill=q[2] if len(q) > 2 else st["k"], width=26)
    n = round((v1 - v0) / ara)
    for i in range(n + (1 if son else 0)):
        v = v0 + i * ara; buyuk = abs(v / ana - round(v / ana)) < 1e-6; a = A(v); d.line([uc(a, 468), uc(a, 400 if buyuk else 436)], fill=st["y"], width=13 if buyuk else 6)
        if buyuk: x, y = uc(a, 322); yazi(d, x, y, bic(v), rb, st["y"])
    yazi(d, O, O - 128, ad, 54, st["y"]); yazi(d, O, O + 150, birim, 50, st["y"]); bitir(im, "%s_%s" % (tip, stil))
def takim(stil, hiz, devir):
    st = STIL[stil]; ye = (70, 128, 60)
    olcek(stil, "hiz", -150, 150, 0, hiz, hiz / (6 if hiz < 300 else 5), hiz / (24 if hiz < 300 else 50), "HIZ", "km/sa", rb=86)
    olcek(stil, "irtifa", 0, 360, 0, 10, 1, .2, "İRTİFA", "× 100 m", rb=108, son=False)
    olcek(stil, "devir", -140, 140, 0, devir, 4 if devir <= 24 else 6, 1, "DEVİR", "× 100", tehlike=[(devir * .9, devir)], rb=96)
    olcek(stil, "saat", 0, 360, 0, 12, 3, 1, "", "", bic=lambda v: "12" if v == 0 else "%g" % v, rb=130, son=False)
    olcek(stil, "yag_isi", -130, 130, 0, 120, 40, 10, "YAĞ", "°C", tehlike=[(50, 90, ye), (100, 120)], rb=112); olcek(stil, "su_isi", -130, 130, 40, 140, 40 if False else 20, 10, "SU", "°C", tehlike=[(120, 140)], rb=92)
    olcek(stil, "yag_basinc", -130, 130, 0, 10, 2, 1, "YAĞ", "kg/cm²", tehlike=[(0, 2), (4, 7, ye)], rb=112); olcek(stil, "yakit", -110, 110, 0, 4, 1, .5, "YAKIT", "", bic=lambda v: ["0", "¼", "½", "¾", "1"][int(v)], tehlike=[(0, .5)], rb=130)
    olcek(stil, "fren", -130, 130, 0, 200, 50, 10, "HAVA", "lb", rb=96); olcek(stil, "emme", -140, 140, -4, 12, 4, 1, "EMME", "lb/in²", bic=lambda v: "%+g" % v if v else "0", tehlike=[(9, 12)], rb=104)
    im, d = yuz(st)                                                               # tırmanış: 0 solda, yukarı saat yönünde
    for v in range(-20, 21, 2):
        a = -90 + v * 7; b = v % 5 == 0 and v % 10 == 0; d.line([uc(a, 468), uc(a, 400 if b else 438)], fill=st["y"], width=13 if b else 6)
        if b and abs(v) < 20 or v == 0: x, y = uc(a, 322); yazi(d, x, y, str(abs(v)), 104, st["y"])
    x, y = uc(90, 322); yazi(d, x, y, "20", 104, st["y"]); yazi(d, O, O - 128, "TIRMANIŞ", 50, st["y"]); yazi(d, O, O + 150, "m/sn", 50, st["y"]); bitir(im, "varyo_" + stil)
    im, d = yuz(st)                                                               # dönüş ve yatış
    for a in (-30, 0, 30): d.polygon([uc(a - 3.4, 468), uc(a + 3.4, 468), uc(a + 2.6, 396), uc(a - 2.6, 396)], fill=st["y"])
    yazi(d, *uc(-46, 380), "SOL", 58, st["y"]); yazi(d, *uc(46, 380), "SAĞ", 58, st["y"]); yazi(d, O, O + 330, "DÖNÜŞ", 50, st["y"])
    d.rounded_rectangle((O - 260, O + 150, O + 260, O + 256), 53, fill=(60, 74, 52), outline=st["y"], width=8); [d.line([(O + s * 62, O + 150), (O + s * 62, O + 256)], fill=st["y"], width=8) for s in (-1, 1)]; bitir(im, "donus_" + stil)
    im, d = yuz(st)                                                               # dönen pusula kartı
    for i in range(72):
        a = i * 5; b = i % 6 == 0; d.line([uc(a, 484), uc(a, 420 if b else 452)], fill=st["y"], width=12 if b else 5)
        if b:
            t = {0: "K", 90: "D", 180: "G", 270: "B"}.get(a, str(a // 10)); L = Image.new("L", (220, 220), 0); ImageDraw.Draw(L).text((110, 110), t, font=F(150 if not t.isdigit() else 92), fill=255, anchor="mm"); L = L.rotate(-a, resample=Image.BICUBIC); x, y = uc(a, 336); im.paste(st["k"] if t == "K" else st["y"], (int(x - 110), int(y - 110)), L)
    bitir(im, "pusula_" + stil)
def ufuk():
    # iki kat yüksek gök/yer şeridi; oyun dokuyu yunuslama ve yatışla kaydırır
    im = Image.new("RGB", (1024, 1024)); d = ImageDraw.Draw(im); d.rectangle((0, 0, 1024, 512), fill=(92, 132, 164)); d.rectangle((0, 512, 1024, 1024), fill=(66, 44, 28)); d.rectangle((0, 507, 1024, 517), fill=(235, 232, 220))
    for v in (-20, -10, 10, 20): w = 90 if abs(v) == 20 else 60; yy = 512 - v * 7; d.line([(512 - w, yy), (512 + w, yy)], fill=(235, 232, 220), width=6)
    im.resize((512, 512), Image.LANCZOS).save(os.path.join(C, "ufuk.png"))
takim("krem", 240, 24); takim("siyah", 500, 36); takim("fosfor", 500, 36); ufuk(); print(len(os.listdir(C)))
