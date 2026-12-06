<p align="center">
  <img src="Assets/logo.png" alt="WinFeatureLab Logo" width="110" />
</p>

<h1 align="center">WinFeatureLab</h1>

<p align="center">
  <strong>Windows 11 Gizli Özellik Yönetim Stüdyosu / Windows 11 Hidden Feature Studio</strong><br/>
  <em>Standalone Native Engine (Albacore.ViVe) • Bilingual (TR / EN) • v1.1.0 • MIT License</em>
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
**WinFeatureLab**, harici bir komut satırı aracına (`ViVeTool.exe`) ihtiyaç duymadan, doğrudan yerleşik **Albacore.ViVe** motoru ve gömülü 17.000+ özellik sözlüğü ile çalışan, çift dilli (**TR / EN**) bağımsız bir Windows 11 masaüstü uygulamasıdır.

### Öne Çıkan Özellikler
- **Tamamen Bağımsız (Standalone):** Harici `ViVeTool.exe` indirmenize veya klasör ayarlamanıza gerek yoktur — indirip çalıştırmanız yeterlidir.
- **Popüler Özellikler Kataloğu (22+ Hazır Özellik):** Yeni Başlat Menüsü, görev çubuğunda pil yüzdesi ve renkli pil simgesi, Sürükle-Paylaş tepsisi (Drag Tray), Dosya Gezgini hızlandırmaları, sağ tık menüsü optimizasyonu, Görev Yöneticisi koyu tema ve gizlilik kontrolleri — her biri *"Ne işe yarar?"* ve *"Nerede görünür?"* açıklamasıyla birlikte.
- **17.000+ Gömülü Özellik Sözlüğü ve Otomatik Çeviri:** Sistemdeki tüm özellik yapılandırmalarını milisaniyeler içinde okur, kategorilere ayırır ve dahili hata düzeltmelerini (`Bugfix` / `Servicing`) tek tıkla gizler.
- **Doğrudan Yerleşik Windows Özellik API'si:** Etkinleştirme, devre dışı bırakma, sıfırlama, `.json` yedekleme/geri yükleme, LKG durumu/onarımı, öncelik düzeltme, tam sıfırlama ve kullanım abonelikleri.
- **Çift Dil (TR / EN) ve Koyu / Açık Tema:** Arayüz dili ve tema anında değiştirilebilir.
- **Otomatik Güncelleme Kontrolü:** Açılışta arka planda ve *Hakkında* sekmesinden tek tıkla yeni GitHub sürümlerini kontrol eder.

### Kurulum ve Kullanım Adımları
1. **WinFeatureLab** uygulamasını [Releases](https://github.com/edizdar/WinFeatureLab/releases/latest) sayfasından indirip bir klasöre çıkarın.
2. `WinFeatureLab.exe` dosyasını çalıştırın (yönetici izni otomatik istenir — başka hiçbir kurulum gerekmez).
3. *(Önerilen)* **Yedekleme ve Bakım** sekmesinden mevcut yapılandırmanızın `.json` yedeğini alın.
4. **Popüler Özellikler** sekmesinden istediğiniz özelliği **Etkinleştir** / **Devre Dışı** / **Sıfırla** butonlarıyla yönetin ve değişikliklerin uygulanması için bilgisayarınızı yeniden başlatın.

### Kaynaktan Derleme
- Gereksinim: **.NET 10 SDK** (Windows)
```powershell
dotnet build WinFeatureLab.csproj -c Release
```

---

## English

### What is WinFeatureLab?
**WinFeatureLab** is a **100% standalone**, bilingual (**TR / EN**) Windows 11 desktop application powered directly by the embedded **Albacore.ViVe** native library and bundled 17,000+ feature dictionary — **no external `ViVeTool.exe` required**.

### Key Features
- **Fully Standalone:** Zero external CLI dependencies or folder setup — just download and run `WinFeatureLab.exe`.
- **Curated Popular Features Catalog (22+ Features):** New Start Menu layout, taskbar battery percentage & modern colored icon, Drag Tray, File Explorer & context menu speedups, Task Manager Dark Mode, and privacy controls — each with plain descriptions and *"Where to find"* hints.
- **17,000+ Bundled Feature Dictionary & Auto-Categorization:** Reads live Runtime & Boot feature stores in milliseconds, auto-categorizes every entry, and hides noisy internal `Bugfix` / `Servicing` flags by default.
- **Direct Native Engine:** Enable, disable, reset, `.json` backup/restore, LKG status & repair, priority fix, full reset, and usage subscriptions — all executed natively.
- **Bilingual UI (TR / EN) & Dark / Light Themes:** Switch language and theme seamlessly at runtime.
- **Built-in Update Checker:** Non-blocking startup check + manual *"Check for Updates"* button powered by the GitHub Releases API.

### Quick Start Guide
1. Download and extract the latest **WinFeatureLab** archive from [GitHub Releases](https://github.com/edizdar/WinFeatureLab/releases/latest).
2. Run `WinFeatureLab.exe` (requests Administrator elevation automatically — no extra downloads needed).
3. *(Recommended)* Create a `.json` backup in the **Backup & Maintenance** tab.
4. Use **Popular Features** or **All Features (Advanced)** to toggle features, then restart Windows to apply changes.

### Build from Source
- Requirements: **.NET 10 SDK** (Windows)
```powershell
dotnet build WinFeatureLab.csproj -c Release
```

---

## Lisans / License

Bu proje **MIT Lisansı** altında lisanslanmıştır. Detaylar için [LICENSE](LICENSE) dosyasına bakın.  
This project is licensed under the **MIT License** — see the [LICENSE](LICENSE) file for details.

**Copyright © 2026 Erol Dizdar** — [https://www.eroldizdar.tr](https://www.eroldizdar.tr)
