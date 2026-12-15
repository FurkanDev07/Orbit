<img src="docs/simge.png" align="right" width="68" height="68" alt="">

# Orbit 1.1.0

**Windows 10/11 x64 · Türkçe · 3B model ve animasyon görüntüleyici**

3B modelleri açın, kamera ve aydınlatmayı ayarlayın, animasyon kliplerini oynatın ve sahneyi PNG olarak kaydedin. Piko’nun dört animasyonu ve çevrimdışı 3B motoru uygulamayla birlikte gelir.

**[Windows paketini indir](releases/v1.1.0/Orbit-v1.1.0-Windows-x64.zip)** · [SHA-256](releases/v1.1.0/SHA256SUMS.txt) · [Kullanım ve kısayollar](BENI%20OKU.txt) · [Derleme](Kaynak/DERLEME.txt)

![Orbit arayüzü](docs/gorunum.webp)

## Başlatma

1. `releases/v1.1.0/Orbit-v1.1.0-Windows-x64.zip` dosyasını kalıcı bir klasöre **tümüyle ayıklayın**.
2. **.NET 10 dahildir.** Ayrıca .NET veya bir geliştirme ortamı kurmanız gerekmez.
3. Ayrıca güncel [Microsoft Edge WebView2 Evergreen Runtime](https://developer.microsoft.com/microsoft-edge/webview2/#download-section) gerekir. Genellikle Windows’ta hazırdır.
4. `Orbit.exe` dosyasını çalıştırın. Kod imzası yoktur.

## Varsayılan uygulama

1. Üstteki dişliye tıklayın veya dosya adının altındaki menüden **Ayarlar**’ı seçin. Kısayol: `Ctrl+,`.
2. **Varsayılan uygulama → Windows’ta ayarla** düğmesine basın. Orbit, yalnızca bu kullanıcının listesine eklenir.
3. Açılan Windows ekranında istediğiniz dosya türünü ve **Orbit** uygulamasını seçip onaylayın. Uygulama **8 model uzantısı (.glb, .gltf, .fbx, .obj, .stl, .ply, .dae, .vrm)** için aday olabilir.

Windows genel sayfayı açarsa **Ayarlar → Uygulamalar → Varsayılan uygulamalar** bölümünde uygulama adını veya bir uzantıyı arayın. Eski Windows 10 sürümlerinde dosya türüne göre seçin. Yenile düğmesi bu EXE ile açılan türleri denetler. EXE’yi taşıdıysanız yeni konumdan kaydı yenileyin. Önceki uygulamaya dönmek için Windows’tan onu seçin.

<details>
<summary>Ayarlar ekranını göster</summary>

![Orbit ayarları](docs/ayarlar.png)

</details>

### Sahne ve modeller

Uygulama ayarları ile **Sahne ayarları** ayrıdır. Sahneyi sıfırlamak dosya ilişkilerini değiştirmez. `Ctrl+O` ile model, `Ctrl+Shift+O` ile uyumlu animasyon açılır. `Ctrl+S` PNG kaydeder. Varsayılan grafit zemin ve Piko’nun gövde ve LED renkleri güncellendi. Kendi modellerinizin malzemeleri yeniden renklendirilmez.

ZIP bir genel arşiv türü olduğundan Windows’a model türü olarak kaydedilmez. Model içeren ZIP’leri **Model aç** ile seçin. Harici MTL, BIN veya dokular içeren dosyaları birlikte açın. [Bağımsız görüntüleyicide](Kaynak/Orbit/Assets/index.html) Windows işlemleri devre dışıdır.

## Geliştirme

[Çözüm](Kaynak/Orbit.sln) ve [derleme notları](Kaynak/DERLEME.txt) `Kaynak/` altındadır. Tek EXE için .NET SDK 10.0.405 yeterlidir. ZIP hazırlama betiği Python 3.10+ standart kitaplığını kullanır. Proje kökünde:

```powershell
python tools/release.py --verify  # Ekli yayın ZIP’ini ve dosyalarını doğrula
python tools/release.py           # .NET dahil; Yayin/tam
python tools/release.py --shared  # Ortak .NET; Yayin/ortak
```

`Kaynak/Orbit/Assets/index.html` görüntüleyiciyi, okuyucuları ve örneği içerir. `Desktop.js` Windows kısayollarını ve açılış dosyalarını bağlar. HTML’yi düzenleyince EXE’yi yeniden derleyin.

Bu klasör bir depo kökü olarak kullanıldığında [Windows iş akışı](.github/workflows/windows.yml) elle tetiklenebilir. İş akışı derlenmiş paketi iş çıktısı olarak verir; otomatik sürüm yayımlamaz.

## Lisanslar

Dağıtırken [Lisanslar](Lisanslar/) klasörünü ve bildirimlerini koruyun. Bileşenlerin kendi lisansları geçerlidir. Bu güncelleme ana projeye yeni bir lisans atamaz.
