# montaj.py <çıktı klasörü> <kare klasörü>:<başlangıç sn>:<bitiş sn> ...   Bölüm kayıtlarından parçalar seçer; geçişlerde ses 0,15 sn'de kısılır.
# Çıktı klasörü video.swift'e verilir.
import sys, os, wave, glob
import numpy as np
c = sys.argv[1]; os.makedirs(c, exist_ok=True); n = 0; ses = []; bicim = None
for x in glob.glob(c + "/*.jpg"): os.remove(x)
for p in sys.argv[2:]:
    k, a, b = p.rsplit(":", 2); a, b = float(a), float(b); kare = sorted(glob.glob(k + "/*.jpg"))[int(a * 30):int(b * 30)]
    for f in kare: os.symlink(os.path.abspath(f), f"{c}/{n:05d}.jpg"); n += 1
    w = wave.open(k + "/ses.wav"); hz, kn = w.getframerate(), w.getnchannels(); bicim = bicim or (hz, kn); assert bicim == (hz, kn)
    v = np.frombuffer(w.readframes(w.getnframes()), "<i2").reshape(-1, kn).astype(float); u = int(len(kare) / 30 * hz); v = v[int(a * hz):int(a * hz) + u]
    if len(v) < u: v = np.vstack([v, np.zeros((u - len(v), kn))])
    g = int(.15 * hz); r = np.linspace(0, 1, g)[:, None]; v[:g] *= r; v[-g:] *= r[::-1]; ses.append(v)
    print(k, len(kare), "kare")
w = wave.open(c + "/ses.wav", "wb"); w.setnchannels(bicim[1]); w.setsampwidth(2); w.setframerate(bicim[0]); w.writeframes(np.vstack(ses).astype("<i2").tobytes()); w.close(); print("toplam", n / 30, "sn")
