# Oyunun bütün sesleri ve parçacık dokuları burada koddan üretilir (üçüncü taraf ses yok).
#   <numpy'li python> Kaynak/sesler.py
import numpy as np, os, wave
KOK = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
C = os.path.join(KOK, "Assets", "Resources", "Ses"); D = os.path.join(KOK, "Assets", "Resources", "Efekt")
os.makedirs(C, exist_ok=True); os.makedirs(D, exist_ok=True)
SR = 44100
rng = np.random.default_rng(36)

def yaz(ad, x, tepe=0.9):
    x = np.asarray(x, float); x = x / (np.abs(x).max() + 1e-9) * tepe
    with wave.open(os.path.join(C, ad + ".wav"), "wb") as w:
        w.setnchannels(1 if x.ndim == 1 else 2); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())
    print(ad, round(len(x) / SR, 2), "sn")

def suz(x, dus=None, yuk=None, egim=2):
    """Dairesel (FFT) süzgeç: döngülerde ek yeri duyulmaz."""
    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR)
    if dus: X *= 1 / np.sqrt(1 + (f / dus) ** (2 * egim))
    if yuk: X *= 1 / np.sqrt(1 + (yuk / np.maximum(f, 1e-3)) ** (2 * egim))
    return np.fft.irfft(X, len(x))

def gurultu(sn): return rng.standard_normal(int(sn * SR))
def zaman(sn): return np.arange(int(sn * SR)) / SR

def motor(ad, atesleme, silindir, dus, sn=3.0, hiriltilı=1.0):
    n = int(sn * SR); x = np.zeros(n); adet = int(round(atesleme * sn / silindir)) * silindir
    guc = 1 + 0.35 * rng.standard_normal(silindir)
    L = int(0.05 * SR); t = np.arange(L) / SR
    for i in range(adet):
        bas = i / adet * n + rng.normal(0, SR * 0.0006)
        darbe = np.exp(-t * 95) * np.sin(2 * np.pi * (62 + 6 * (i % silindir)) * t) + 0.55 * hiriltilı * np.exp(-t * 170) * rng.standard_normal(L)
        idx = (int(bas) + np.arange(L)) % n
        np.add.at(x, idx, darbe * guc[i % silindir] * (1 + .12 * rng.standard_normal()))
    x = suz(x, dus, 38, 1) + 0.10 * suz(gurultu(sn), 900, 200, 1)
    tt = zaman(sn); pal = round(atesleme / silindir * 2 * 2 * sn) / sn
    x *= 1 + 0.18 * np.sin(2 * np.pi * pal * tt)
    yaz(ad, np.tanh(x / x.std() * 0.55))
# yerini gerçek kayıtlar aldı (motor_sesi.py): motor("motor_yildiz", 108, 9, 2100)
# yerini gerçek kayıtlar aldı (motor_sesi.py): motor("motor_v12", 156, 12, 2700, hiriltilı=.8)
# yerini gerçek kayıtlar aldı (motor_sesi.py): motor("motor_dusman", 172, 12, 2300, hiriltilı=1.2)

yaz("ruzgar", suz(gurultu(4), 700, 90, 1) * (1 + .25 * np.sin(2 * np.pi * .5 * zaman(4))), .7)
t = zaman(.16)
# yerini gerçek kayıt aldı (silah_sesi.py): yaz("makineli", np.exp(-t * 60) * suz(gurultu(.16), 5200, 250, 1) + 1.1 * np.exp(-t * 45) * np.sin(2 * np.pi * (150 * np.exp(-t * 25) + 55) * t))
t = zaman(.5)
# yerini gerçek kayıt aldı (silah_sesi.py): yaz("top", np.exp(-t * 16) * suz(gurultu(.5), 1700, 60, 1) + 1.4 * np.exp(-t * 13) * np.sin(2 * np.pi * 58 * t))
def patlama(ad, sn, dus, sonum):
    t = zaman(sn); g = gurultu(sn)
    x = np.exp(-t * sonum) * suz(g, dus, 25, 1) * 1.0 + 1.8 * np.exp(-t * sonum * 1.3) * suz(gurultu(sn), 130, 22, 2) * 3
    x += .6 * np.exp(-t * 30) * suz(gurultu(sn), 6000, 500, 1)
    for _ in range(14):  # uzayan gümbürtü: yankılar
        k = int(rng.uniform(.12, .9) * SR * min(1, sn / 3)); x[k:] += x[:-k] * rng.uniform(.05, .22)
    x *= np.minimum(1, (sn - t) / .4)
    yaz(ad, np.tanh(x / x.std() * .5))
# yerini gerçek kayıt aldı (silah_sesi.py): patlama("patlama", 3.6, 1100, 2.4); patlama("flak", 1.4, 1500, 6)
t = zaman(.22)
yaz("isabet", np.exp(-t * 30) * suz(gurultu(.22), 4500, 700, 1) + .8 * np.exp(-t * 22) * (np.sin(2 * np.pi * 830 * t) + .6 * np.sin(2 * np.pi * 1370 * t)))
t = zaman(1.6); yaz("su", np.exp(-t * 3) * np.minimum(1, t * 30) * suz(gurultu(1.6), 2600, 350, 1), .8)
t = zaman(.28)
deklansor = np.zeros_like(t)
for b in (0, .09): deklansor += np.where(t > b, np.exp(-(t - b) * 130) * suz(gurultu(.28), 6500, 1400, 1), 0)
yaz("deklansor", deklansor, .7)
t = zaman(.9); yaz("uyari", (np.sin(2 * np.pi * 740 * t) + .35 * np.sin(2 * np.pi * 1480 * t)) * ((t % .3) < .16) * np.minimum(1, (t % .3) * 90), .6)
t = zaman(.09); yaz("tik", np.exp(-t * 70) * np.sin(2 * np.pi * 620 * t) + .4 * np.exp(-t * 200) * gurultu(.09), .5)
t = zaman(1.2); yaz("bomba_birak", np.sin(2 * np.pi * np.cumsum(1500 - 700 * t / 1.2) / SR) * .3 * np.minimum(1, t * 3) + np.exp(-t * 60) * gurultu(1.2) * .8, .5)
# tren: 4 vuruşlu buhar döngüsü
t = zaman(2.0); x = np.zeros_like(t); buhar = suz(gurultu(2.0), 2400, 180, 1)
for i in range(8):
    u = (t - i * .25) % 2.0; x += np.where(u < .25, np.minimum(1, u * 40) * np.exp(-u * 13), 0) * buhar * (1.25 if i % 4 == 0 else .85)
yaz("tren", x + .15 * suz(gurultu(2.0), 260, 40, 1) * 2, .8)
t = zaman(2.6); z = np.minimum(1, t * 6) * np.minimum(1, (2.6 - t) * 3)
yaz("duduk", z * sum(np.sin(2 * np.pi * f * t + .3 * np.sin(2 * np.pi * 5 * t)) for f in (311, 392, 466, 587)) + z * .25 * suz(gurultu(2.6), 5000, 900, 1), .7)
yaz("dalga", suz(gurultu(8), 900, 120, 1) * (.35 + .65 * np.sin(np.pi * zaman(8) / 4) ** 2), .5)

# ---- müzik: iki döngü (kapak, uçuş) ve iki kısa vurgu motifi
def nota(m): return 440 * 2 ** ((m - 69) / 12)
def yayli(f, sn, atak=.5, birak=.9):
    n = int((sn + birak) * SR); t = np.arange(n) / SR; x = np.zeros(n)
    for d in (-.9, -.3, .4, 1.0):  # hafif akortsuz çoğul keman
        faz = 2 * np.pi * f * (1 + d * .0022) * t + .09 * np.sin(2 * np.pi * (5 + d * .3) * t + d) + rng.uniform(0, 6)
        for h in range(1, 9): x += np.sin(h * faz) / h ** 1.55 * (1 if f * h < 9000 else 0)
    return x * np.minimum(1, t / atak) * np.clip((sn + birak - t) / birak, 0, 1) ** 1.5
def ekle(tuval, x, b, g, kay=0.0):
    i = (int(b * SR) + np.arange(len(x))) % len(tuval)
    np.add.at(tuval[:, 0], i, x * g * (1 - kay)); np.add.at(tuval[:, 1], i, x * g * (1 + kay))
def yanki(x):
    n = len(x); u = int(2.2 * SR); y = x.copy()
    for k in range(2):
        ir = np.zeros(n); ir[:u] = rng.standard_normal(u) * np.exp(-np.arange(u) / SR * 2.6)
        ir = suz(ir, 3500, 150, 1); ir /= np.sqrt((ir ** 2).sum())
        y[:, k] = x[:, k] + .38 * np.fft.irfft(np.fft.rfft(x[:, k]) * np.fft.rfft(ir), n)
    return y
def davul(guc=1.0):
    t = zaman(.9); return guc * np.exp(-t * 7) * np.sin(2 * np.pi * (48 + 45 * np.exp(-t * 22)) * t)
def trampet():
    t = zaman(.14); return np.exp(-t * 34) * suz(gurultu(.14), 7000, 900, 1) * .5
AKOR = [(50, 57, 62, 65), (46, 53, 58, 62), (53, 60, 65, 69), (48, 55, 60, 64), (50, 57, 62, 65), (43, 50, 58, 62), (45, 52, 57, 61), (45, 52, 57, 64)]
EZGI = [(0, 74, 1.5), (1.5, 72, .5), (2, 69, 2), (4, 70, 1.5), (5.5, 69, .5), (6, 65, 2), (8, 69, 1.5), (9.5, 72, .5), (10, 77, 2), (12, 76, 3), (16, 74, 1.5), (17.5, 77, .5), (18, 81, 2), (20, 79, 1.5), (21.5, 77, .5), (22, 74, 2), (24, 73, 2), (26, 76, 2), (28, 81, 3)]
def parca(ad, bpm, hareketli):
    v = 60 / bpm; T = np.zeros((int(32 * v * SR), 2))
    for i, a in enumerate(AKOR):
        for k, m in enumerate(a): ekle(T, yayli(nota(m), 4 * v, .25 if hareketli else .8), i * 4 * v, .16, (k - 1.5) * .25)
        ekle(T, yayli(nota(a[0] - 12), 4 * v, .2), i * 4 * v, .22)
        if hareketli:
            for s in range(8): ekle(T, yayli(nota(a[s % 4 if s % 4 < 3 else 1] + 12), .28 * v, .02, .12), (i * 4 + s * .5) * v, .10, .3 * (-1) ** s)
            for s, g in [(0, 1.0), (1.5, .5), (2, .8), (3.5, .5)]: ekle(T, davul(g), (i * 4 + s) * v, 2.2)
            for s in (1, 1.75, 2, 3, 3.25, 3.5, 3.75): ekle(T, trampet(), (i * 4 + s) * v, .8, .2)
    for b, m, u in EZGI: ekle(T, yayli(nota(m - (0 if hareketli else 0)), u * v, .12, .5), b * v, .20, -.1)
    yaz(ad, yanki(T), .75)
parca("muzik_kapak", 72, False); parca("muzik_ucus", 108, True)
def motif(ad, notalar):
    T = np.zeros((int(3.2 * SR), 2))
    for b, m, u in notalar:
        for k in (0, -12, 7): ekle(T, yayli(nota(m + k), u, .03, .5), b, .3)
    yaz(ad, T, .7)
motif("vurgu_gorev", [(0, 62, .18), (.2, 65, .18), (.4, 69, .18), (.6, 74, 1.4)]); motif("vurgu_kayip", [(0, 62, .4), (.45, 58, .4), (.9, 53, 1.5)])
motif("vurgu_gemi", [(0, 69, .14), (.16, 74, .6)])

# ---- parçacık dokuları (PNG, elle yazılmış kodlayıcı: ek kütüphane gerekmez)
import zlib, struct
def png(ad, a):
    h, w, _ = a.shape; ham = b"".join(b"\0" + a[i].astype(np.uint8).tobytes() for i in range(h))
    k = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    open(os.path.join(D, ad + ".png"), "wb").write(b"\x89PNG\r\n\x1a\n" + k(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)) + k(b"IDAT", zlib.compress(ham)) + k(b"IEND", b""))
N = 256; y, x = np.mgrid[0:N, 0:N] / (N - 1) * 2 - 1; r = np.hypot(x, y)
g = np.zeros((N, N))
fx = np.fft.fftfreq(N)[:, None]; fy = np.fft.fftfreq(N)[None, :]; ff = np.hypot(fx, fy); ff[0, 0] = 1
bulut = np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((N, N))) / ff ** 1.7)); bulut = (bulut - bulut.min()) / np.ptp(bulut)
al = np.clip((1 - r - (bulut - .5) * .9) * 1.8, 0, 1) ** 1.3 * np.clip((1 - r) * 5, 0, 1)
isikli = np.clip(150 + 105 * (bulut * .7 + (-y + 1) * .25), 0, 255)
png("duman", np.dstack([isikli, isikli, isikli, al * 255]))
parlak = np.clip(1 - r, 0, 1) ** 2.2
png("parlak", np.dstack([np.full((N, N), 255)] * 3 + [parlak * 255]))
disk = np.where((r > .1) & (r < .98), .16 + .10 * np.cos(2 * np.arctan2(y, x)) ** 8, 0) * np.clip((.98 - r) * 30, 0, 1) + np.where((r > .88) & (r < .96), .12, 0)
png("pervane_disk", np.dstack([np.where(r > .88, 190, 70), np.where(r > .88, 150, 52), np.where(r > .88, 60, 38), disk * 255]))
