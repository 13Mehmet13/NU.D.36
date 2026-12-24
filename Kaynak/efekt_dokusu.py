# Alev ve duman dokuları (2x2 kare): çalkantılı gürültü aşındırmasıyla. python3 Kaynak/efekt_dokusu.py
import os, numpy as np
from PIL import Image
C = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets/Resources/Efekt"); N = 512; rs = np.random.RandomState(36)
def gur(o, n=N):
    a = rs.rand(o + 1, o + 1); t = np.linspace(0, o, n, endpoint=False); i = t.astype(int); f = t - i; f = f * f * f * (f * (f * 6 - 15) + 10); A = a[i][:, i]; B = a[i][:, i + 1]; D = a[i + 1][:, i]; E = a[i + 1][:, i + 1]; fx, fy = f[None, :], f[:, None]
    return (A * (1 - fx) + B * fx) * (1 - fy) + (D * (1 - fx) + E * fx) * fy
def fbm(o, k=6, d=.55, sirt=False):
    s = 0; g = 1; t = 0
    for i in range(k): v = gur(min(o * 2 ** i, 256)); s = s + g * (1 - np.abs(v * 2 - 1) if sirt else v); t += g; g *= d
    return s / t
def bl(m, s): f = np.fft.fftfreq(N); return np.fft.ifft2(np.fft.fft2(m) * np.exp(-2 * (np.pi * s) ** 2 * (f[:, None] ** 2 + f[None, :] ** 2))).real
def egri(m, x, y): i = np.clip(y, 0, N - 1).astype(int); j = np.clip(x, 0, N - 1).astype(int); return m[i, j]
Y, X = np.mgrid[0:N, 0:N].astype(float); y0, x0 = (Y - N / 2) / (N / 2), (X - N / 2) / (N / 2); sm = lambda a, b, v: (lambda t: t * t * (3 - 2 * t))(np.clip((v - a) / (b - a), 0, 1))
def kare(tur):
    wx, wy = (fbm(3) - .5) * 190, (fbm(3) - .5) * 190; n = egri(fbm(4, 7, .58, True), X + wx, Y + wy); n = (n - n.min()) / (n.max() - n.min()); k = egri(fbm(3), X + wx * .4, Y + wy * .4); r = np.sqrt((x0 * 1.02) ** 2 + (y0 * 1.02) ** 2) + (k - .5) * .85
    if tur == "ates":
        h = np.clip((1.02 - r) * 1.0 + (n - .5) * .95, 0, 1) * sm(1.0, .72, np.sqrt(x0 ** 2 + y0 ** 2)); a = sm(.10, .55, h); s = sm(.18, .95, h); return np.dstack([np.clip(.55 + s * .6, 0, 1), np.clip(.07 + s ** 1.5 * .80, 0, 1), np.clip(.01 + s ** 3.2 * .50, 0, 1), a])
    b = egri(1 - np.abs(fbm(5, 5, .5) * 2 - 1), X + wx * .6, Y + wy * .6); b = (b - b.min()) / (b.max() - b.min()); n = 1 - bl(b, 2.0) if tur == "duman" else bl(b, 9.0)
    d = np.clip((1.0 - r) * (1.25 if tur == "duman" else 1.0) + (n - .5) * .60, 0, 1) * sm(1.0, .70, np.sqrt(x0 ** 2 + y0 ** 2)); gy, gx = np.gradient(bl(d * 60 + n * 34, 5.0 if tur == "duman" else 11.0)); isik = np.clip(.78 - gy * .20 - gx * .09, .46, 1.0); a = bl(sm(.03, .62 if tur == "duman" else .95, d) * .95, 1.5); return np.dstack([np.clip(isik, 0, 1)] * 3 + [a])
for tur, ad in (("ates", "ates"), ("duman", "duman"), ("bulut", "bulut")):
    P = np.zeros((N * 2, N * 2, 4)); [P.__setitem__((slice(i // 2 * N, i // 2 * N + N), slice(i % 2 * N, i % 2 * N + N)), kare(tur)) for i in range(4)]; Image.fromarray((np.clip(P, 0, 1) * 255).astype("u1"), "RGBA").save(os.path.join(C, ad + ".png"))
