<div align="center">
  <img src="branding/StarlitDesk.png" alt="Starlit Desk logosu" width="92" height="92">
  <h1>Starlit Desk</h1>
  <p><strong>Windows masaüstüne kar, çiçek, yağmur, sonbahar yaprakları, yıldızlı gökyüzü veya küçük bir fabrika ekle.</strong></p>
  <p><a href="README.md">English</a> · <a href="README.tr.md">Türkçe</a> · <a href="#hızlı-başlangıç">Hızlı başlangıç</a> · <a href="#kaynaktan-derleme">Derleme</a></p>
  <p><code>Windows 10 / 11</code> <code>.NET Framework 4.8+</code> <code>6 tema</code> <a href="LICENSE">GPL-3.0</a></p>
</div>

## Windows arayüzü

<p align="center"><img src="docs/images/windows.png" alt="Kış önizlemesi, kare hızı ve efekt başlatma alanıyla Türkçe Starlit Desk paneli" width="800"></p>

**Temalar** sekmesinden sahneyi önizleyebilir, kare hızını ayarlayabilir ve bir efekt başlatabilirsin. **Ekranlar ve kurallar** sekmesinde monitör ayarları, mevsim takvimi, pil tasarrufu ve uygulamaya özel kurallar bulunur. Türkçe veya İngilizce seçtikten sonra uygulamayı yeniden başlat.

## Hızlı başlangıç

1. Windows 10 veya 11’de .NET Framework 4.8 veya üzeriyle uygulamayı derle. Eski SnowDesk açıksa kapat, ardından `build` klasöründeki **StarlitDesk.exe** dosyasını çalıştır.
2. **Temalar** sekmesinde masaüstü temasını seç ve kare hızını ayarla. Seçimlerin yerel olarak kaydedilir.
3. Paneli yeniden açmak için Windows saatinin yanındaki Starlit Desk simgesine tıkla. Simge **^** menüsünde de olabilir. Sağ tıkla hızlı ayarlara, **Duraklat** ve **Çıkış** seçeneklerine ulaş.
4. Oturum açtığında tepside başlaması için **Windows ile başlat** seçeneğini aç. Uygulamayı başka klasöre taşımadan önce bu seçeneği kapat.

## Özellikler

| Alan | Davranış |
| --- | --- |
| **Kış** | Kar, pencere kenarlarında ve her ekranın altında birikir. Pencereyi sürükleyince üzerindeki kar dökülebilir. |
| **İlkbahar** | Sakura yaprakları süzülüp birikir. Küçük tarhlarda çiçekler büyür; etrafında kelebekler, arılar ve kırlangıçlar dolaşır. Dalında kovanla birlikte bir sakura ağacı yere düşer. Yere düşen kovanı bir araba ezer, kızgın sürü arabayı kovalar, arıcı da yeni kovan asar. |
| **Yaz** | Yağmur pencere üstlerinde birikip kenarlardan akar. Görev çubuğu kenarında birikintiler oluşur, su tahliye aracı bunları çeker. Simidiyle suda yüzen biri vardır, sağanağın ardından gökkuşağı çıkar. |
| **Sonbahar** | Yapraklar dönerek düşüp yığılır. Sonbahar ağacı yaprak ve palamut döker, sincap palamutları kapıp kaçar. Tırmıkçı yaprakları yığın yapar, çocuk yığına atlar, çöpçü yaprakları kovasına doldurur. Ara sıra çıkan fırtına ağacı soyup devirir. |
| **Uzay** | Hilal gezegenli Samanyolu bandı. Uydu, meteor ve kutup ışığı geçer. Ara sıra süpernova ve kalıntısı, halkalı gaz devi, asteroit çarpışması, kuyruklu yıldız ve uzay yürüyüşündeki bir astronot görünür. Gökyüzü varsayılan olarak pencerelerin arkasında kalır. |
| **Fabrika** | Türbinler işlemci yüküne, bant disk trafiğine, vagonlar ağ kullanımına göre hareket eder. Anlık değeri görmek için makineye tıkla. Önizlemede örnek veriler kullanılır. |
| **Etkileşim** | İmleci hızlıca sürükleyerek karı, yaprakları veya kozmik tozu dağıt. Pencereyi sallayınca üzerinde birikenler dökülür. Kış ağacını tutup bırakarak düşür veya fırlat. |
| **Süslemeler** | Buz sarkıtı, ağaç, Noel Baba, kızak, kar küreme aracı ve teleferik seçeneklerini açıp kapat. İstediğinde bir efekt başlat, rüzgâr estir veya ağaçları temizle. |
| **Ekranlar** | Efekti her monitör için panelden veya tepsi menüsünden aç ya da kapat. |
| **Performans** | 20, 30 veya 60 FPS seç. Panel öndeyken hedefi ve masaüstünde saniyede çizilen kare sayısını gösterir. Pil tasarrufu açıkken bataryada sınır 20 FPS olur. Tamamen örtülen Fabrika ve Uzay sahnelerinde çizim durur. Tüm ekranlar pasifken kare zamanlayıcısı durur ve ortak çizim yüzeyi serbest bırakılır. |
| **Sistem tepsisi** | Paneli kapatsan da efekt sürer. Uygulamayı kapatmak için **Çıkış**’ı seç. |
| **Gizlilik** | Uygulama çevrimdışı çalışır ve efektleri Windows API’lerinden okuduğu pencere sınırlarına göre yerleştirir. |

Mevcut ayarlar `%LOCALAPPDATA%\SnowDeskWindows\settings.ini` yolunda korunur.

## Kaynaktan derleme

```powershell
git clone https://github.com/wiski-i/Starlit-Desk.git
cd Starlit-Desk
.\build.ps1
.\build\StarlitDesk.exe
```

Derleme, Windows’taki .NET Framework’ün 64 bit C# derleyicisini kullanır. Panel, pencere başlığı ve sistem tepsisi için logo çalıştırılabilir dosyaya gömülür.

Ekran dışı çizim ve kare zamanlaması testlerini çalıştırmak için `.\build.ps1 -Check` komutunu kullan.

## Yeni masaüstü teması ekleme

`DesktopScene` arayüzünü uygulayan bir sınıf yaz ve [src/DesktopTheme.cs](src/DesktopTheme.cs) içindeki kataloğa kaydet. Her tema sabit bir kimlik, görünen ad, açıklama ve her ekran için ayrı efekt örneği üreten bir işlev kullanır. Temayı `DesktopTheme.All` listesine eklediğinde seçicide görünür. Kayıtlı teması bulunamayan veya eski ayar dosyası kullanan kurulumlar **Kış** temasıyla açılır.

Canlı önizleme eklemek için tema kaydına isteğe bağlı bir `ThemePreview` fabrikası ver. Kış kartı, iki örnek pencerenin üzerinde kar simülasyonunu çalıştırır ve geçerli yoğunluk, rüzgâr ve birikme ayarlarını yansıtır. Önizleme, kontrol paneli öndeyken ve efekt çalışırken hareket eder.

| Yol | İçerik |
| --- | --- |
| [src/DeskWindow.cs](src/DeskWindow.cs) | Kontrol paneli ve ayarlar |
| [src/DeskStyle.cs](src/DeskStyle.cs) | Bordo palet ve arayüz kontrolleri |
| [src/SnowField.cs](src/SnowField.cs) | Kış teması ve kar simülasyonu |
| [src/SeasonScene.cs](src/SeasonScene.cs) | İlkbahar ve sonbahar: düşen ve biriken parçalar |
| [src/SummerScene.cs](src/SummerScene.cs) | Yaz teması, yağmur ve birikintiler |
| [src/SpaceScene.cs](src/SpaceScene.cs), [src/SpaceEvents.cs](src/SpaceEvents.cs) | Uzay gökyüzü ve olayları |
| [src/FactoryScene.cs](src/FactoryScene.cs) | Fabrika sahnesi ve makinelerle etkileşim |
| [branding/](branding/) | PNG logo ve çok boyutlu Windows simgesi |

## Kaynak

Windows kar efekti bu depoya SnowDesk for Windows adıyla girdi. DADA Creative’in *Snowdesk 1.3* uygulaması ve kılavuzu ilk davranış referansıydı.
