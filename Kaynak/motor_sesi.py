# Gerçek motor kayıtlarından (CC0, Freesound) dikişsiz döngüler çıkarır.
# Kullanım: python3 motor_sesi.py <wav klasörü> <çıktı klasörü>
# Kayıtlar: 276597 Merlin (squashy555), 437835 C-47 yıldız motor kabin içi, 437727 Stearman geçişi, 437796 avcı geçişi (craigsmith)
import sys, wave, numpy as np
G, C = sys.argv[1:3]; SR = 44100
def oku(ad):
    w = wave.open(f'{G}/{ad}.wav'); return np.frombuffer(w.readframes(-1), np.int16).reshape(-1, w.getnchannels()).mean(1) / 32768
def yaz(ad, x, tepe=.85):
    x = x / (np.abs(x).max() + 1e-9) * tepe
    with wave.open(f'{C}/{ad}.wav', 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype(np.int16).tobytes())
def suz(x, a):
    F = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR); F *= 1 / (1 + (a / np.maximum(f, 1)) ** 4) ** .5; return np.fft.irfft(F, len(x))
def izge(y):
    F = np.abs(np.fft.rfft(y * np.hanning(len(y)))); f = np.fft.rfftfreq(len(y), 1 / SR); k = np.geomspace(40, 8000, 49)
    return np.log(np.array([F[(f >= a) & (f < b)].mean() + 1e-6 for a, b in zip(k, k[1:])]))
def dongu(ad, x, t0, t1, sn=5.0, gec=.9, tepe=.85):
    """Aralığın en kararlı parçasını bulur, iki ucunu dalga biçimi üst üste gelecek kayıkla eritir"""
    n, g = int(sn * SR), int(gec * SR); en = None; d = int(.5 * SR)
    for i in range(int(t0 * SR), min(int(t1 * SR), len(x)) - n - g - 2000, int(.25 * SR)):
        p = [izge(x[j:j + d]) for j in range(i, i + n + g - d, d)]; r = np.std(p, axis=0).mean() + 1.5 * np.abs(p[0] - p[-1]).mean()
        if en is None or r < en[0]: en = (r, i)
    i = en[1]; y = suz(x[i - 1000:i + n + g + 3000], 38)[1000:]
    bas = y[:g]; kay = max(range(0, 1800, 2), key=lambda k: float(np.dot(bas, y[n + k:n + k + g]))); L = n + kay
    a = np.linspace(0, 1, g); c = float(np.dot(bas, y[L:L + g]) / (np.linalg.norm(bas) * np.linalg.norm(y[L:L + g]) + 1e-9))
    s = y[:L].copy(); s[:g] = (bas * a + y[L:L + g] * (1 - a)) / np.sqrt(a * a + (1 - a) ** 2 + 2 * a * (1 - a) * max(c, 0))
    # yavaş gürlük dalgalanmasını düzleştir: döngü "vurmasın"
    z = np.sqrt(np.convolve(np.r_[s, s, s] ** 2, np.ones(SR) / SR, 'same'))[L:2 * L]; s = s / (z + 1e-6)
    yaz(ad, np.tanh(s / s.std() * .30) , tepe); print(ad, 'başlangıç %.1f sn' % (i / SR), 'süre %.2f' % (L / SR), 'uyum %.2f' % c, 'sapma %.3f' % en[0])
m, c, st, av = (oku(k) for k in ('276597', '437835', '437727', '437796'))
dongu('motor_v12', m, 84, 260); dongu('motor_v12_alcak', m, 14, 72); dongu('motor_yildiz', c, 62, 92); dongu('motor_yildiz_alcak', c, 38, 54); dongu('motor_dusman', st, 26, 41, 3.5, .6)
y = c[int(24.5 * SR):int(36.5 * SR)].copy(); y[-2 * SR:] *= np.linspace(1, 0, 2 * SR); yaz('motor_calis', suz(y, 35))
y = av[int(.3 * SR):int(16 * SR)].copy(); k = np.convolve(y * y, np.ones(4000), 'same').argmax(); y = y[max(0, k - int(1.6 * SR)):k + int(2.6 * SR)]; y[:SR // 2] *= np.linspace(0, 1, SR // 2); y[-SR:] *= np.linspace(1, 0, SR); yaz('avci_gecis', suz(y, 45))
