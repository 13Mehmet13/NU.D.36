# Arayüz görselleri: lisans ve üretim kaydı

Hazır model, doku ve sesler `Assets/VARLIKLAR.md` dosyasındadır; burada yalnız 4. haftanın on arayüz görseli var.

**Bu sürümde kullanımı:** Görseller `Assets/UI/` klasöründe 4. hafta teslimi olarak duruyor. Oyunun ekranı `Assets/Resources/HUD/` altındaki yeni kadran, panel ve simgeleri çizer; kayıtları `VARLIKLAR.md` içindedir.

Föy: "Ürettiğin her görseli hangi araçla, hangi tarihte, hangi prompt ile üretildiğiyle yaz."

## Dürüst not (önce bunu oku)

Bu görseller **üretken bir görsel modelle (Midjourney, DALL·E, Firefly vb.) üretilmedi.**
Geliştirme ortamında görsel model erişimi olmadığı için föydeki on prompt'un tarif ettiği
parçalar — aynı palet, aynı tuval boyutları, ibresiz kadran, kolsuz gaz yuvası, döşenebilir pusula,
boşluklu atlas — **`Kaynak/arayuz_uretici.py` (Python + Pillow) ile koddan çizildi.**
Prompt'ların tam metni değiştirilmeden `Assets/Belgeler/PROMPTLAR.md` içinde duruyor; üretici betiğin
her görseli bu tarifleri karşılayacak şekilde yazıldı.

- **Tarih:** 2026-10-13
- **Araç:** `Kaynak/arayuz_uretici.py` (Python 3, Pillow 12.2.0). Aynı betik aynı PNG'leri yeniden üretir.
- **Telif:** Görseller bu projeye özgü olarak kodla çizildi; üçüncü taraf görsel, font, stok içerik ya da
  föydeki/hocanın referans görselleri **kullanılmadı** (referans görseller yalnızca yerleşimi anlamak için
  incelendi, projeye kopyalanmadı). Lisans: ders ödevi için serbest kullanım.
- **Dünya kuralı:** gerçek ülke, bayrak, arma, siyasi sembol ve gerçek savaş adı yok; yazı içeren görsel yok
  (sayılar ve harfler oyunda OnGUI ile basılıyor).

## Kayıtlar

| # | Dosya | Tuval | Prompt | Üretim yöntemi | Not |
|---|---|---|---|---|---|
| 01 | `Assets/UI/hud-cerceve.png` | 1920×1080 | Prompt 01 | `hud_cerceve()` | Alt şerit + iki köşe; sol boş yuvarlak yuva, sağ boş dikdörtgen yuva; ortada gaz plakası yuvası |
| 02a | `Assets/UI/gosterge-hiz.png` | 512×512 | Prompt 02 | `gosterge_hiz()` | İbresiz, göbeksiz; 26 m/s kalkış çentiği kırmızı |
| 02b | `Assets/UI/gosterge-yukseklik.png` | 512×512 | Prompt 02 | `gosterge_yukseklik()` | İbresiz; iki eşmerkezli çentik halkası. (Föyde iki kadran tek 1024×512 tuvalde istenir; ayrı dosya olarak çizildi, böylece kesme gerekmez.) |
| 03 | `Assets/UI/gosterge-ibre.png` | 512×512 | Prompt 03 | `gosterge_ibre()` | Yukarı bakan, göbek tam merkezde |
| 04 | `Assets/UI/gaz-kolu-yuva.png` | 256×1024 | Prompt 04 | `gaz_kolu_yuva()` | Kolsuz boş kanal + bölmeli şerit; kırmızı çizgi = 26/42 (kalkış hızı) |
| 05 | `Assets/UI/gaz-kolu-topuz.png` | 512×512 | Prompt 05 | `gaz_kolu_topuz()` | Tırtıklı pirinç topuz + kısa mil, yatayda ortalı |
| 06 | `Assets/UI/pusula-serit.png` | 1536×128 | Prompt 06 | `pusula_serit()` | Soldan sağa döşenebilir (çentikler/plakalar x±1536'da sarmalı çizildi); 9°'de bir çentik, 5. çentik = 45° uzun, 45°'lerde boş plaka; dizin üçgeni bandın üstünde ayrı |
| 07 | `Assets/UI/hedef-isaretleri.png` | 1024×1024 | Prompt 07 | `hedef_isaretleri()` | Ana nişan, yan nişan, yön oku, kamera simgesi, görev listesi; aralarında boşluk. Kutular alfadan ölçüldü (`olc_atlas()`) |
| 08 | `Assets/UI/dugme-seti.png` | 768×1024 | Prompt 08 | `dugme_seti()` | Dört durum (boşta/üstünde/basılı/pasif), dikdörtgen sütun + kare ikon düğmeleri |
| 09 | `Assets/UI/puan-tablosu.png` | 1024×1280 | Prompt 09 | `puan_tablosu()` | 6 satır × 2 sütun boş tablo, toplamın üstünde kalın çizgi, yazısız |
| 10 | `Assets/UI/menu-arkaplan.png` | 1920×1080 | Prompt 10 | `menu_arkaplan()` | Opak; Çakıl Burnu: pist, deniz, burun ve deniz feneri, park etmiş çift kanatlı siluet; sol üçte bir sakin |
