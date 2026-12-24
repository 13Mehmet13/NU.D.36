# HUD panelleri: buruşuk siyah boyalı sac, aşınmış kenar, köşe vidaları. python3 Kaynak/panel.py
import os, math, numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
K = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); C = K + "/Assets/Resources/HUD/"; rs = np.random.RandomState(7)
def gur(n, s):
    a = Image.fromarray((rs.rand(n, n) * 255).astype("u1")).filter(ImageFilter.GaussianBlur(s)); a = np.asarray(a).astype(float); return (a - a.mean()) / (a.std() + 1e-6)
def panel():
    n = 256; S = 4; m = Image.new("L", (n * S, n * S), 0); ImageDraw.Draw(m).rounded_rectangle((4 * S, 4 * S, (n - 4) * S - 1, (n - 4) * S - 1), 16 * S, fill=255); m = m.resize((n, n), Image.LANCZOS); a = np.asarray(m) / 255.
    ic = np.asarray(m.filter(ImageFilter.GaussianBlur(3))) / 255.; h = ic * 5 + gur(n, 1.1) * .16; gy, gx = np.gradient(h); isik = np.clip(1 - gx * .55 - gy * 1.0, .35, 2.6)
    t = .078 + gur(n, 9) * .007; kenar = np.clip(1 - np.abs(ic - .72) * 5, 0, 1) * (gur(n, 2.2) > .55); r = np.dstack([t * 1.0, t * 1.02, t * 1.05]) * isik[..., None]; r = r * (1 - kenar[..., None] * .75) + np.array([.46, .45, .42]) * kenar[..., None] * .75
    g = Image.fromarray(np.dstack([np.clip(r, 0, 1) * 255, a * 238]).astype("u1"), "RGBA"); d = Image.new("RGBA", (n * S, n * S)); q = ImageDraw.Draw(d)
    for x, y, e in ((20, 20, 25), (n - 20, 20, 110), (20, n - 20, 160), (n - 20, n - 20, 70)):
        for k in range(28): w = 6.4 * (1 - k / 34); v = int(70 + 120 * k / 28); q.ellipse(((x - w - k * .02) * S, (y - w - k * .03) * S, (x + w - k * .02) * S, (y + w - k * .03) * S), fill=(v, v, int(v * .95), 255))
        c, s = math.cos(math.radians(e)), math.sin(math.radians(e)); q.line(((x - c * 5) * S, (y - s * 5) * S, (x + c * 5) * S, (y + s * 5) * S), fill=(22, 21, 20, 255), width=int(1.7 * S)); q.ellipse(((x - 6.7) * S, (y - 6.7) * S, (x + 6.7) * S, (y + 6.7) * S), outline=(12, 12, 12, 255), width=S)
    g.alpha_composite(d.resize((n, n), Image.LANCZOS)); g.save(C + "panel.png")
def yuva():      # içe gömük göz
    n = 128; S = 4; m = Image.new("L", (n * S, n * S)); ImageDraw.Draw(m).rounded_rectangle((2 * S, 2 * S, (n - 2) * S, (n - 2) * S), 10 * S, fill=255); m = m.resize((n, n), Image.LANCZOS); ic = np.asarray(m.filter(ImageFilter.GaussianBlur(4))) / 255.; gy, gx = np.gradient(ic); v = np.clip(.030 + gy * -.0 + np.clip(-gy, 0, 1) * 1.6 + np.clip(-gx, 0, 1) * .8, 0, .32)
    Image.fromarray(np.dstack([v * 255, v * 255, v * 258, np.asarray(m) * .92]).clip(0, 255).astype("u1"), "RGBA").save(C + "yuva.png")
def tambur():    # sayaç tamburu: 0-9 dikey şerit; 10 hane x 96
    f = ImageFont.truetype(K + "/Assets/Resources/Yazi/EBGaramond.ttf", 92)
    try: f.set_variation_by_axes([700])
    except Exception: pass
    for ad, z, y in (("tambur", (226, 219, 200), (20, 18, 16)), ("tambur_az", (150, 30, 22), (250, 240, 225))):
        g = Image.new("RGB", (72, 1100), z); d = ImageDraw.Draw(g)
        for k in range(11): s = str((10 - k) % 10); b = d.textbbox((0, 0), s, font=f); d.text((36 - (b[0] + b[2]) / 2, k * 100 + 50 - (b[1] + b[3]) / 2), s, font=f, fill=y)
        a = np.asarray(g).astype(float); a *= 1 + .02 * np.asarray(Image.fromarray(rs.randn(1100, 72).astype("f4")).resize((72, 1100)))[..., None]; Image.fromarray(a.clip(0, 255).astype("u1")).save(C + ad + ".png")
    v = np.linspace(0, 1, 128); k = np.clip(1.05 - np.abs(v - .42) * 2.0, 0, 1) ** .8; a = (1 - k) * .92; Image.fromarray(np.dstack([np.zeros((128, 8, 3)), np.repeat(a[:, None], 8, 1) * 255]).astype("u1"), "RGBA").save(C + "tambur_golge.png")
def delik():
    n = 64; y, x = np.mgrid[0:n, 0:n] - 31.5; t = np.arctan2(y, x); r = np.hypot(x, y) / (17 + 4 * np.sin(t * 5 + 1) + 3 * np.sin(t * 9)); a = np.clip((1.25 - r) * 4, 0, 1); v = np.where(r < .8, 8, 175); Image.fromarray(np.dstack([v, v * .92, v * .85, a * 255]).astype("u1"), "RGBA").save(C + "delik.png")
def topuz():
    n = 96; y, x = np.mgrid[0:n, 0:n] - 47.5; r = np.hypot(x, y) / 44; z = np.sqrt(np.clip(1 - r * r, 0, 1)); i = np.clip((-x * .4 - y * .6) / 44 + z * .75, 0, 1); p = np.clip(i, 0, 1) ** 18; v = np.dstack([.50 * i + .10 + p * .7, .05 * i + .02 + p * .7, .04 * i + .02 + p * .65]); Image.fromarray(np.dstack([v.clip(0, 1) * 255, np.clip((1 - r) * 22, 0, 1) * 255]).astype("u1"), "RGBA").save(C + "topuz.png")
panel(); yuva(); tambur(); delik(); topuz()
