# SimHub WLED Bayrak & RPM

> Simülatördeki yarış bayrakları ve RPM barı, WLED şeridinde — Wi-Fi üzerinden, USB yok, lehim yok.

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

[SimHub](https://www.simhubdash.com) eklentisi; oyun verisini [WLED](https://kno.wled.ge)
cihazına DRGB gerçek zamanlı UDP protokolüyle (port 21324) gönderir. Şerit yerinden
oynamaz — eklenti sadece sen sürerken ödünç alır.

## Efektler

| Oyun durumu | Şerit |
|---|---|
| Sarı bayrak | Tüm şerit sarı flaş (~1,25 Hz) |
| Mavi bayrak | Tüm şerit mavi flaş |
| Damalı bayrak | Siyah/beyaz kayan desen |
| Normal sürüş | RPM barı, yeşil → turuncu → kırmızı, soldan sağa |
| Redline (≥ %95) | Tüm şerit kırmızı flaş (~8 Hz) |
| Oyun duraklatıldı | Şerit kapanır |
| Oyun kapalı | Veri gönderilmez; WLED 2 s içinde normal moduna döner |

## Gereksinimler

- Windows + kurulu [SimHub](https://www.simhubdash.com)
- Aynı ağda, **Realtime UDP** açık bir WLED cihazı (WLED'de varsayılan olarak açık)
- .NET Framework 4.x (Windows 10/11'de zaten var)

## Önce hattı test et

SimHub gerekmez, doğrudan şeride konuşur:

```powershell
.\tools\wled-test.ps1 -WledHost wled.local -Leds 60 -Pattern sweep
```

Bar şerit boyunca tarıyorsa ağ yolu ve LED sayısı doğrudur.
`-Pattern flag` veya `-Pattern checker` ile bayrak efektlerini önizleyebilirsin.

## Kurulum

```powershell
.\build.ps1
```

Script SimHub'ı bulur, eklentiyi .NET Framework derleyicisiyle derler
(Visual Studio gerekmez) ve DLL'i SimHub klasörüne kopyalar.
Sonra: SimHub'ı aç → *Settings → Plugins* içinde **WLED Flags & RPM** etkinleştir → SimHub'ı yeniden başlat.

Derlemek istemiyorsan `SimHubWledFlags.dll` dosyasını
[son sürümden](https://github.com/asermas/simhub-wled-flags/releases) indirip SimHub klasörüne at.

## Ayarlar

`%APPDATA%\SimHubWledFlags.cfg`, ilk çalıştırmada oluşur:

```ini
host=wled.local     # WLED cihazının adı veya IPv4 adresi
port=21324          # WLED realtime UDP portu
leds=60             # LED sayısı (DRGB tek pakette en fazla 490)
reverse=false       # true ise RPM barının yönü ters çevrilir
testmode=false      # true ise oyunsuz demo animasyonu oynatır
redline=95          # redline eşiği, maks. RPM yüzdesi
brightness=1.0      # 0.0 - 1.0
```

Değişiklikten sonra SimHub'ı yeniden başlat.

## Ambilight ile birlikte kullanım

Prismatik/Hyperion gibi araçlar da aynı WLED realtime girişine yazar:
**son yayın yapan kazanır**. Yarıştan önce ambilight'ı kapat; oyundan çıkınca kendiliğinden
geri gelir. İkisini aynı anda çalıştırmak titreşim yapar.

## Nasıl çalışır

Her kare tek bir UDP datagramıdır: `[2][2][R,G,B] × n`.
0. bayt DRGB protokolünü seçer, 1. bayt son paketten sonra WLED'in realtime modunda
kaç saniye kalacağını söyler — oyun kapanınca şeridin kendi kendine toparlanmasının sebebi budur.
Kare hızı ~40 Hz ile sınırlıdır.

## Lisans

MIT — bkz. [LICENSE](LICENSE). SimHub veya WLED projeleriyle bağlantılı değildir.

---
🇬🇧 English: [README.md](README.md)
