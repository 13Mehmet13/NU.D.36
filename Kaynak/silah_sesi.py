# Gerçek silah kayıtlarından (CC0, Freesound) oyun seslerini keser. Kullanım: python3 silah_sesi.py <wav klasörü> <çıktı>
# 183656 .50 makineli, 182794 roket, 187767 top (qubodup) · 262436 gerçek patlamalar (The_Sound_Side)
import sys, wave, numpy as np
G, C = sys.argv[1:3]; SR = 44100
def oku(ad): w = wave.open(f'{G}/{ad}.wav'); return np.frombuffer(w.readframes(-1), np.int16).reshape(-1, w.getnchannels()).mean(1) / 32768
def yaz(ad, x, tepe=.92):
    x = x / (np.abs(x).max() + 1e-9) * tepe
    with wave.open(f'{C}/{ad}.wav', 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype(np.int16).tobytes())
def bant(x, a=30, b=20000, bas=0.0):
    F = np.fft.rfft(x); f = np.maximum(np.fft.rfftfreq(len(x), 1 / SR), 1); F *= (1 / (1 + (a / f) ** 4) ** .5) * (1 / (1 + (f / b) ** 4) ** .5) * (1 + bas / (1 + (f / 110) ** 2)); return np.fft.irfft(F, len(x))
def kes(x, t0, sn, gir=.004, cik=.5):
    y = x[int(t0 * SR):int((t0 + sn) * SR)].copy(); a, b = int(gir * SR), int(cik * SR); y[:a] *= np.linspace(0, 1, a); y[-b:] *= np.linspace(1, 0, b) ** 1.6; return y
def baslangic(x, t0, sure=2.0):
    y = np.abs(x[int(t0 * SR):int((t0 + sure) * SR)]); return t0 + np.argmax(y > y.max() * .35) / SR - .006
mg, rk, pt, tp = (oku(k) for k in ('183656', '182794', '262436', '187767'))
# Makineli: kesintisiz atış döngüsü; dört namlu, küçük kaymalarla üst üste
E = np.array([np.sqrt((mg[i:i + SR // 10] ** 2).mean()) for i in range(0, len(mg) - SR // 10, SR // 10)]); n = 13; i0 = max(range(len(E) - n), key=lambda i: E[i:i + n].min() - .3 * E[i:i + n].std()); L, g = int(1.1 * SR), int(.12 * SR)
y = mg[i0 * SR // 10:i0 * SR // 10 + L + g].copy(); a = np.linspace(0, 1, g); s = y[:L].copy(); s[:g] = y[:g] * np.sqrt(a) + y[L:L + g] * np.sqrt(1 - a); s = sum(np.roll(s, int(k * SR)) * v for k, v in ((0, 1), (.0137, .8), (.0291, .85), (.0473, .7))); yaz('makineli_dongu', np.tanh(bant(s, 45, 15000, 1.2) / s.std() * .32))
son = i0; 
while son < len(E) - 1 and E[son] > .3 * E[i0]: son += 1
yaz('makineli_son', bant(kes(mg, son / 10 - .12, 1.1, .01, .9), 45, 12000, 1)); b = next(i for i in range(5, len(E) - 5) if E[i] < .06 and E[i + 2] > .4); t = baslangic(mg, b / 10, .6); yaz('makineli', bant(kes(mg, t, .30, .002, .22), 45, 14000, .8))
yaz('roket', bant(kes(rk, baslangic(rk, 7.0) - .02, 3.0, .003, 2.0), 35, 16000, 1.5)); print('mg', i0 / 10, son / 10, 'roket', baslangic(rk, 7.0))
t1, t2 = baslangic(pt, 3.3, 1.6), baslangic(pt, .8, 1.2); yaz('patlama', np.tanh(bant(kes(pt, t1, 4.6, .002, 2.6), 24, 12000, 3) * 3.0)); yaz('patlama_uzak', bant(kes(pt, t2, 2.2, .003, 1.4), 24, 2600, 3)); t = baslangic(tp, 0, 1); yaz('top', bant(kes(tp, max(0, t), 2.6, .002, 1.8), 28, 11000, 2)); t = baslangic(tp, 6, 1.4); yaz('flak', bant(kes(tp, t, 1.8, .002, 1.4), 40, 7000, 1)); print('patlama', t1, t2)
