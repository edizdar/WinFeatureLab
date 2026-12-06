<p align="center">
  <img src="Assets/logo.png" alt="WinFeatureLab Logo" width="110" />
</p>

<h1 align="center">WinFeatureLab</h1>

<p align="center">
  <strong>Windows 11 Gizli Özellik Yönetim Stüdyosu / Windows 11 Hidden Feature Studio</strong><br/>
  <em>Powered by ViVeTool v0.3.4 • Bilingual (TR / EN) • v1.0.0 • MIT License</em>
</p>

<p align="center">
  Geliştirici / Developer: <strong>Erol Dizdar</strong> — <a href="https://www.eroldizdar.tr">https://www.eroldizdar.tr</a>
</p>

---

## Ekran Görüntüleri / Screenshots

| Popüler Özellikler (Koyu Tema - TR) | Tüm Özellikler (Koyu Tema - TR) |
|---|---|
| ![Catalog Dark TR](docs/screenshots/catalog-dark-tr.png) | ![All Features Dark TR](docs/screenshots/all-features-dark-tr.png) |

| Popular Features (Light Theme - EN) |
|---|
| ![Catalog Light EN](docs/screenshots/catalog-light-en.png) |

---

## Türkçe

### WinFeatureLab Nedir?
**WinFeatureLab**, [ViVeTool v0.3.4](https://github.com/thebookisclosed/ViVe/releases/tag/v0.3.4) komut satırı aracını herkes için anlaşılır, hızlı ve güvenli bir masaüstü arayüzüne dönüştüren çift dilli (**TR / EN**) Windows 11 uygulamasıdır.

### Öne Çıkan Özellikler
- **Popüler Özellikler Kataloğu (22+ Hazır Özellik):** Yeni Başlat Menüsü, görev çubuğunda pil yüzdesi ve renkli pil simgesi, Sürükle-Paylaş tepsisi (Drag Tray), Dosya Gezgini hızlandırmaları, sağ tık menüsü optimizasyonu, Görev Yöneticisi koyu tema ve gizlilik kontrolleri — her biri *"Ne işe yarar?"* ve *"Nerede görünür?"* açıklamasıyla birlikte.
- **17.000+ Özellik Sözlüğü ve Otomatik Çeviri:** `Albacore.ViVe.dll` ile sistemdeki tüm özellik yapılandırmalarını milisaniyeler içinde okur, `FeatureDictionary.pfs` sözlüğüyle eşleştirir, kategorilere ayırır ve dahili hata düzeltmelerini (`Bugfix` / `Servicing`) tek tıkla gizler.
- **Tam ViVeTool v0.3.4 Komut Desteği:** `/enable`, `/disable`, `/reset`, `/query`, `/export`, `/import`, `/lkgstatus`, `/fixlkg`, `/fixpriority`, `/fullreset`, `/addsub`, `/delsub`, `/notifyusage`, `/appupdate`, `/dictupdate`.
- **Yedekleme ve Geri Yükleme:** Değişiklik yapmadan önce tüm ayarlarınızı `.bin` dosyasına yedekleyebilir, tek tıkla geri yükleyebilirsiniz.
- **Çift Dil (TR / EN) ve Koyu / Açık Tema:** Arayüz dili ve tema anında değiştirilebilir.
- **Otomatik Güncelleme Kontrolü:** Açılışta arka planda ve *Ayarlar ve Hakkında* sekmesinden tek tıkla yeni GitHub sürümlerini kontrol eder.

### Kurulum ve Kullanım Adımları
1. [ViVeTool v0.3.4](https://github.com/thebookisclosed/ViVe/releases/tag/v0.3.4) sürümünü indirip bir klasöre çıkarın.
2. **WinFeatureLab** uygulamasını [Releases](https://github.com/edizdar/WinFeatureLab/releases/latest) sayfasından indirin ve `WinFeatureLab.exe` dosyasını çalıştırın (yönetici izni otomatik istenir).
3. **Ayarlar ve Hakkında** sekmesinden ViVeTool klasörünüzü seçin ve **Kaydet ve Yükle** butonuna basın.
4. *(Önerilen)* **Yedekleme ve Bakım** sekmesinden mevcut yapılandırmanızın `.bin` yedeğini alın.
5. **Popüler Özellikler** sekmesinden istediğiniz özelliği **Etkinleştir** / **Devre Dışı** / **Sıfırla** butonlarıyla yönetin ve değişikliklerin uygulanması için bilgisayarınızı yeniden başlatın.

### Kaynaktan Derleme
- Gereksinim: **.NET 10 SDK** (Windows) ve `Albacore.ViVe.dll`
```powershell
dotnet build WinFeatureLab.csproj -c Release
```

---

## English

### What is WinFeatureLab?
**WinFeatureLab** is a modern, bilingual (**TR / EN**) Windows 11 desktop GUI built on top of [ViVeTool v0.3.4](https://github.com/thebookisclosed/ViVe/releases/tag/v0.3.4), making hidden Windows feature exploration and configuration clear, fast, and safe.

### Key Features
- **Curated Popular Features Catalog (22+ Features):** New Start Menu layout, taskbar battery percentage & modern colored icon, Drag Tray, File Explorer & context menu speedups, Task Manager Dark Mode, and privacy controls — each with plain descriptions and *"Where to find"* hints.
- **17,000+ Feature Dictionary & Auto-Categorization:** Reads live Runtime & Boot feature stores in milliseconds via `Albacore.ViVe.dll`, maps IDs against `FeatureDictionary.pfs`, auto-categorizes every entry, and hides noisy internal `Bugfix` / `Servicing` flags by default.
- **Full ViVeTool v0.3.4 Support:** Covers `/enable`, `/disable`, `/reset`, `/query`, `/export`, `/import`, `/lkgstatus`, `/fixlkg`, `/fixpriority`, `/fullreset`, `/addsub`, `/delsub`, `/notifyusage`, `/appupdate`, and `/dictupdate`.
- **Backup & Restore:** Export your current feature configuration to a `.bin` file before experimenting and restore anytime.
- **Bilingual UI (TR / EN) & Dark / Light Themes:** Switch language and theme seamlessly at runtime.
- **Built-in Update Checker:** Non-blocking startup check + manual *"Check for Updates"* button powered by the GitHub Releases API.

### Quick Start Guide
1. Download and extract [ViVeTool v0.3.4](https://github.com/thebookisclosed/ViVe/releases/tag/v0.3.4).
2. Download the latest **WinFeatureLab** release from [GitHub Releases](https://github.com/edizdar/WinFeatureLab/releases/latest) and run `WinFeatureLab.exe` (requests Administrator elevation automatically).
3. Open **Settings & About**, select your ViVeTool folder, and click **Save & Reload**.
4. *(Recommended)* Create a `.bin` backup in the **Backup & Maintenance** tab.
5. Use **Popular Features** or **All Features (Advanced)** to toggle features, then restart Windows to apply changes.

### Build from Source
- Requirements: **.NET 10 SDK** (Windows) and `Albacore.ViVe.dll`
```powershell
dotnet build WinFeatureLab.csproj -c Release
```

---

## Lisans / License

Bu proje **MIT Lisansı** altında lisanslanmıştır. Detaylar için [LICENSE](LICENSE) dosyasına bakın.  
This project is licensed under the **MIT License** — see the [LICENSE](LICENSE) file for details.

**Copyright © 2026 Erol Dizdar** — [https://www.eroldizdar.tr](https://www.eroldizdar.tr)
