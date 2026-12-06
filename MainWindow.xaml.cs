using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using Albacore.ViVe.NativeEnums;
using Microsoft.Win32;
using WinFeatureLab.Models;
using WinFeatureLab.Services;

namespace WinFeatureLab;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly ViVeService _vive;

    private List<FeatureItem> _currentSourceList = new();
    private List<CuratedFeature> _allCuratedFeatures = new();
    private string _latestReleaseUrl = UpdateService.ReleasesPageUrl;
    private int _dictCount;
    private ulong _lastChangestamp;
    private bool _isDarkTheme;
    private bool _isInitialized;
    private bool _isBusy;

    public MainWindow()
    {
        InitializeComponent();

        _settings = AppSettings.Load();
        _isDarkTheme = _settings.IsDarkTheme;
        LocalizationService.SetLanguage(_settings.Language);
        App.ApplyTheme(_isDarkTheme);

        _vive = new ViVeService();
        var ver = UpdateService.GetCurrentVersion();
        TxtAppVersion.Text = $"v{ver}";
        TxtAboutTitle.Text = $"WinFeatureLab v{ver}";
        RunFooterVersion.Text = $"WinFeatureLab v{ver}";
        Title = $"WinFeatureLab v{ver}";

        ApplyLocalization();
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        if (GridFeatures.SelectedItem is FeatureItem selItem)
        {
            TxtSelectedDetail.Text =
                $"[{selItem.Category}]  ID: {selItem.FeatureId}  •  {selItem.StateText}  •  {selItem.PriorityText}\n" +
                $"{selItem.LocalizedSummary}   |   {selItem.DisplayName}";
        }
        else
        {
            TxtSelectedDetail.Text = LocalizationService.T(
                "Tablodan bir satıra tıkladığınızda o özelliğin açıklaması ve detayları burada görünür.",
                "Click any row in the table to view its full explanation and details here.");
        }

        UpdateAdminBadge();
        await LoadAllDataAsync();
        UpdateEngineStatus();
        _isInitialized = true;

        _ = CheckUpdatesSilentlyAsync();

        var args = Environment.GetCommandLineArgs();
        int capIdx = Array.IndexOf(args, "--capture-docs");
        if (capIdx >= 0 && capIdx + 1 < args.Length)
        {
            await CaptureDocScreenshotsAsync(args[capIdx + 1]);
            Close();
        }
    }

    private async Task CaptureDocScreenshotsAsync(string outDir)
    {
        Directory.CreateDirectory(outDir);
        await Task.Delay(350);

        SaveVisualPng(Path.Combine(outDir, "catalog-dark-tr.png"));

        TabAllFeatures.IsSelected = true;
        await Task.Delay(300);
        SaveVisualPng(Path.Combine(outDir, "all-features-dark-tr.png"));

        TabCatalog.IsSelected = true;
        _isDarkTheme = false;
        LocalizationService.SetLanguage("EN");
        App.ApplyTheme(false);
        ApplyLocalization();
        await Task.Delay(350);
        SaveVisualPng(Path.Combine(outDir, "catalog-light-en.png"));

        _isDarkTheme = _settings.IsDarkTheme;
        LocalizationService.SetLanguage(_settings.Language);
        App.ApplyTheme(_isDarkTheme);
    }

    private void SaveVisualPng(string path)
    {
        UpdateLayout();
        var dpi = System.Windows.Media.VisualTreeHelper.GetDpi(this);
        var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(
            (int)(ActualWidth * dpi.DpiScaleX),
            (int)(ActualHeight * dpi.DpiScaleY),
            dpi.PixelsPerInchX,
            dpi.PixelsPerInchY,
            System.Windows.Media.PixelFormats.Pbgra32);
        rtb.Render(this);

        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
        using var fs = File.Create(path);
        encoder.Save(fs);
    }

    private void ApplyLocalization()
    {
        bool tr = LocalizationService.IsTurkish;

        BtnLangTr.Style = (Style)Application.Current.Resources[tr ? "PrimaryButton" : "ModernButton"];
        BtnLangEn.Style = (Style)Application.Current.Resources[tr ? "ModernButton" : "PrimaryButton"];

        BtnTheme.Content = _isDarkTheme
            ? LocalizationService.T("Açık Tema", "Light Theme")
            : LocalizationService.T("Koyu Tema", "Dark Theme");
        BtnRefreshAll.Content = LocalizationService.T("Yenile", "Refresh");
        TxtChangestamp.Text = LocalizationService.T($"Sayaç: {_lastChangestamp}", $"Changestamp: {_lastChangestamp}");
        var lkgNow = _vive.GetLkgStatus();
        TxtLkgStatus.Text = $"LKG: {lkgNow.Label}";
        BadgeLkg.ToolTip = lkgNow.Description;
        TxtHeaderSubtitle.Text = _dictCount > 0
            ? LocalizationService.T(
                $"Windows 11 Gizli Özellik Yönetim Stüdyosu  •  Sözlük: {_dictCount:N0} özellik",
                $"Windows 11 Hidden Feature Studio  •  Dictionary: {_dictCount:N0} features")
            : LocalizationService.T(
                "Windows 11 Gizli Özellik Yönetim Stüdyosu",
                "Windows 11 Hidden Feature Studio");

        TxtRebootBanner.Text = LocalizationService.T(
            "Özellik yapılandırması güncellendi. Değişikliklerin tam olarak uygulanması için bilgisayarınızı yeniden başlatmanız önerilir.",
            "Feature configuration updated. Restarting your PC is recommended for all changes to take full effect.");
        BtnCloseRebootBanner.Content = LocalizationService.T("Kapat", "Dismiss");
        BtnDownloadUpdate.Content = LocalizationService.T("Güncellemeyi İndir", "Download Update");
        BtnCloseUpdateBanner.Content = LocalizationService.T("Kapat", "Dismiss");

        TabCatalog.Header = LocalizationService.T("Popüler Özellikler", "Popular Features");
        TabAllFeatures.Header = LocalizationService.T("Tüm Özellikler (Gelişmiş)", "All Features (Advanced)");
        TabBackup.Header = LocalizationService.T("Yedekleme ve Bakım", "Backup & Maintenance");
        TabSubscriptions.Header = LocalizationService.T("Abonelikler", "Subscriptions");
        TabSettingsAbout.Header = LocalizationService.T("Hakkında", "About");

        TxtCatalogTitle.Text = LocalizationService.T(
            "Windows 11 Gizli Özellik Kataloğu — Ne İşe Yarar, Nerede Görünür?",
            "Windows 11 Hidden Feature Catalog — What It Does & Where to Find It");
        TxtCatalogDesc.Text = LocalizationService.T(
            "En bilinen Windows 11 gizli özellikleri açıklamaları ve nerede göründükleri bilgisiyle listelenmiştir. Değişiklikten önce yedek almanız ve sonrasında bilgisayarınızı yeniden başlatmanız önerilir.",
            "Curated hidden Windows 11 features with plain explanations and where each change appears. Creating a backup first and rebooting afterward is recommended.");
        CmbCatAll.Content = LocalizationService.T("Tüm Kategoriler", "All Categories");
        CmbCatStart.Content = LocalizationService.GetCategoryName("StartMenu");
        CmbCatTaskbar.Content = LocalizationService.GetCategoryName("TaskbarPower");
        CmbCatExplorer.Content = LocalizationService.GetCategoryName("FileExplorer");
        CmbCatDesktop.Content = LocalizationService.GetCategoryName("Desktop");
        CmbCatAi.Content = LocalizationService.GetCategoryName("AI");
        CmbCatPerf.Content = LocalizationService.GetCategoryName("Performance");
        TxtCuratedSearch.Tag = LocalizationService.T(
            "Katalogda ara (ör. pil, başlat, sağ tık, koyu tema, recall)...",
            "Search catalog (e.g. battery, start menu, context menu, dark mode, recall)...");

        TxtQuickTitle.Text = LocalizationService.T("Hızlı Özellik İşlemi (ID veya Özellik Adı)", "Quick Feature Action (ID or Name)");
        TxtFeatureInput.Tag = LocalizationService.T("Özellik ID veya adı girin (ör. 47205210, 48822452)...", "Enter Feature ID or name (e.g. 47205210, 48822452)...");
        BtnQuickEnable.Content = LocalizationService.T("Etkinleştir", "Enable");
        BtnQuickDisable.Content = LocalizationService.T("Devre Dışı Bırak", "Disable");
        BtnQuickReset.Content = LocalizationService.T("Sıfırla", "Reset");
        BtnQuickQuery.Content = LocalizationService.T("Sorgula", "Query");
        ExpAdvanced.Header = LocalizationService.T(
            "Gelişmiş Seçenekler (Depo, Öncelik, Varyant, Deneysel)",
            "Advanced Options (Store, Priority, Variant, Experiment)");
        LblAdvStore.Text = LocalizationService.T("Hedef Depo", "Target Store");
        LblAdvPriority.Text = LocalizationService.T("Öncelik", "Priority");
        LblAdvVariant.Text = LocalizationService.T("Varyant (0-63)", "Variant (0-63)");
        LblAdvPayloadKind.Text = LocalizationService.T("Varyant Yük Türü", "Payload Kind");
        LblAdvPayload.Text = LocalizationService.T("Varyant Yükü", "Payload");
        ChkExperiment.Content = LocalizationService.T("Deneysel (Experiment)", "Experiment");

        CmbViewConfigured.Content = LocalizationService.T("Sistemde Yapılandırılmışlar", "Configured in System");
        CmbViewDict.Content = LocalizationService.T("Tüm Özellik Sözlüğü (17.000+)", "Full Dictionary (17,000+)");
        CmbViewUser.Content = LocalizationService.T("Yalnızca Kullanıcı Değişiklikleri", "User Overrides Only");

        CmbAllCatAll.Content = LocalizationService.T("Kategori: Tümü", "Category: All");
        for (int i = 1; i < CmbCategoryFilter.Items.Count; i++)
        {
            if (CmbCategoryFilter.Items[i] is ComboBoxItem ci && ci.Tag is string key)
                ci.Content = LocalizationService.GetCategoryName(key);
        }

        CmbStoreRuntime.Content = LocalizationService.T("Depo: Çalışma Zamanı", "Store: Runtime");
        CmbStoreBoot.Content = LocalizationService.T("Depo: Önyükleme (Boot)", "Store: Boot");
        CmbStateAll.Content = LocalizationService.T("Durum: Tümü", "State: All");
        CmbStateEnabled.Content = LocalizationService.T("Etkin", "Enabled");
        CmbStateDisabled.Content = LocalizationService.T("Devre Dışı", "Disabled");
        CmbStateDefault.Content = LocalizationService.T("Varsayılan", "Default");
        CmbStateUnconf.Content = LocalizationService.T("Yapılandırılmamış", "Unconfigured");

        TxtSearch.Tag = LocalizationService.T("ID, açıklama veya teknik ad ile ara...", "Search by ID, summary, or name...");
        ChkHideMaintenance.Content = LocalizationService.T(
            "Dahili hata düzeltmelerini ve bakım yamalarını (Bugfix / Servicing) gizle",
            "Hide internal bugfix & servicing flags (Bugfix / Servicing)");
        BtnSelEnable.Content = LocalizationService.T("Seçileni Etkinleştir", "Enable Selected");
        BtnSelDisable.Content = LocalizationService.T("Devre Dışı", "Disable");
        BtnSelReset.Content = LocalizationService.T("Sıfırla", "Reset");

        CtxEnable.Header = LocalizationService.T("Seçileni Etkinleştir", "Enable Selected");
        CtxDisable.Header = LocalizationService.T("Seçileni Devre Dışı Bırak", "Disable Selected");
        CtxReset.Header = LocalizationService.T("Seçileni Sıfırla", "Reset Selected");
        CtxCopyId.Header = LocalizationService.T("Özellik ID Kopyala", "Copy Feature ID");
        CtxCopyName.Header = LocalizationService.T("Özellik Adını Kopyala", "Copy Feature Name");
        CtxSendInput.Header = LocalizationService.T("Hızlı İşlem Kutusuna Aktar", "Send to Quick Input");

        ColId.Header = "ID";
        ColCategory.Header = LocalizationService.T("Kategori", "Category");
        ColSummary.Header = LocalizationService.T("Açıklama", "Summary");
        ColTechName.Header = LocalizationService.T("Teknik Ad (Windows)", "Technical Name");
        ColState.Header = LocalizationService.T("Durum", "State");
        ColPriority.Header = LocalizationService.T("Öncelik", "Priority");

        TxtExportTitle.Text = LocalizationService.T("Yapılandırmaları Yedekle (Dışa Aktar)", "Export Feature Backup");
        TxtExportDesc.Text = LocalizationService.T(
            "Sistemdeki tüm özel özellik yapılandırmalarını okunabilir bir .json dosyasına yedekler.",
            "Exports all custom feature configurations to a readable .json backup file.");
        LblExportStore.Text = LocalizationService.T("Depo:", "Store:");
        BtnExport.Content = LocalizationService.T("Yedek Dosyası Oluştur (.json)", "Create Backup File (.json)");

        TxtImportTitle.Text = LocalizationService.T("Yedekten Geri Yükle (İçe Aktar)", "Import Feature Backup");
        TxtImportDesc.Text = LocalizationService.T(
            "Daha önce dışa aktarılmış .json dosyasındaki özellik yapılandırmalarını sisteme geri yükler.",
            "Restores feature configurations from a previously exported .json backup file.");
        LblImportStore.Text = LocalizationService.T("Depo:", "Store:");
        ChkImportReplace.Content = LocalizationService.T("Önce mevcutları sıfırla", "Reset existing first");
        BtnImport.Content = LocalizationService.T("Yedek Dosyası Seç ve Geri Yükle", "Select Backup & Restore");

        TxtMaintTitle.Text = LocalizationService.T("Sistem Bakımı ve Onarım", "System Maintenance & Repair");
        BtnLkgStatus.Content = LocalizationService.T("LKG Durumunu Sorgula", "Query LKG Status");
        BtnFixLkg.Content = LocalizationService.T("LKG Bozulmasını Onar", "Repair LKG Store");
        BtnFixPriority.Content = LocalizationService.T("Öncelikleri Düzelt", "Fix Service Priority");

        TxtFullResetTitle.Text = LocalizationService.T("Tehlikeli Bölge — Tam Sıfırlama", "Danger Zone — Full Reset");
        TxtFullResetDesc.Text = LocalizationService.T(
            "Tüm özel özellik yapılandırmalarını kaldırarak temiz kurulum durumuna döndürür.",
            "Removes all custom feature overrides and reverts to a clean install state.");
        LblResetStore.Text = LocalizationService.T("Depo:", "Store:");
        LblResetPriority.Text = LocalizationService.T("Öncelik:", "Priority:");
        BtnFullReset.Content = LocalizationService.T("Tüm Özel Özellikleri Sıfırla", "Reset All Custom Features");

        TxtSubTitle.Text = LocalizationService.T("Kullanım Aboneliği Ekle / Sil / Bildir", "Add / Remove / Notify Usage Subscriptions");
        LblSubFeature.Text = LocalizationService.T("Özellik ID / Ad", "Feature ID / Name");
        LblSubKind.Text = LocalizationService.T("Raporlama Türü (0-65535)", "Reporting Kind (0-65535)");
        LblSubOpt.Text = LocalizationService.T("Seçenekler (0-65535)", "Options (0-65535)");
        LblSubTarget.Text = LocalizationService.T("Hedef WNF State ID (Hex)", "Target WNF State ID (Hex)");
        BtnAddSub.Content = LocalizationService.T("Ekle", "Add");
        BtnDelSub.Content = LocalizationService.T("Sil", "Delete");
        BtnNotifyUsage.Content = LocalizationService.T("Bildir", "Notify");
        ColSubId.Header = LocalizationService.T("Özellik ID", "Feature ID");
        ColSubName.Header = LocalizationService.T("Özellik Adı", "Feature Name");
        ColSubKind.Header = LocalizationService.T("Raporlama Türü", "Reporting Kind");
        ColSubOpt.Header = LocalizationService.T("Seçenekler", "Options");
        ColSubTarget.Header = LocalizationService.T("Hedef WNF ID", "Target WNF ID");

        TxtEngineTitle.Text = LocalizationService.T("Yerleşik Özellik Motoru (Bağımsız Çalışma)", "Built-in Feature Engine (Standalone)");
        TxtEngineDesc.Text = LocalizationService.T(
            "WinFeatureLab tamamen bağımsız çalışır. Doğrudan dahili Windows özellik yönetim motoru (Albacore.ViVe) ve gömülü özellik sözlüğü üzerinden çalışır.",
            "WinFeatureLab runs completely standalone using the built-in Windows feature engine (Albacore.ViVe) and bundled feature dictionary.");
        TxtAboutDesc.Text = LocalizationService.T(
            "Windows 11 gizli özelliklerini harici araç gerektirmeden kolay, anlaşılır ve güvenli şekilde yönetmek için geliştirilmiş çift dilli (TR/EN) masaüstü uygulaması.",
            "Standalone bilingual (TR/EN) Windows 11 desktop application for safely exploring, toggling, and managing hidden Windows features with zero external dependencies.");
        RunDevLabel.Text = LocalizationService.T("Geliştirici: ", "Developer: ");
        RunLicenseLabel.Text = LocalizationService.T("Lisans: ", "License: ");
        BtnCheckUpdates.Content = LocalizationService.T("Güncellemeleri Kontrol Et", "Check for Updates");

        TxtLogHeader.Text = LocalizationService.T("Canlı İşlem Günlüğü", "Live Operation Log");
        BtnCopyLog.Content = LocalizationService.T("Günlüğü Kopyala", "Copy Log");
        BtnClearLog.Content = LocalizationService.T("Temizle", "Clear");

        if (GridFeatures.SelectedItem is FeatureItem selItem)
        {
            TxtSelectedDetail.Text =
                $"[{selItem.Category}]  ID: {selItem.FeatureId}  •  {selItem.StateText}  •  {selItem.PriorityText}\n" +
                $"{selItem.LocalizedSummary}   |   {selItem.DisplayName}";
        }
        else
        {
            TxtSelectedDetail.Text = LocalizationService.T(
                "Tablodan bir satıra tıkladığınızda o özelliğin açıklaması ve detayları burada görünür.",
                "Click any row in the table to view its full explanation and details here.");
        }

        UpdateAdminBadge();
        UpdateEngineStatus();

        if (_isInitialized)
        {
            ApplyCuratedFilters();
            ApplyFilters();
            GridFeatures.Items.Refresh();
            GridSubscriptions.Items.Refresh();
        }
    }

    private void UpdateAdminBadge()
    {
        bool isAdmin = ViVeService.IsRunningAsAdministrator();
        TxtAdminStatus.Text = isAdmin
            ? LocalizationService.T("Yönetici: Aktif", "Admin: Active")
            : LocalizationService.T("Yönetici: Yok", "Admin: None");
        BadgeAdmin.SetResourceReference(Border.BackgroundProperty, isAdmin ? "SuccessBgBrush" : "DangerBgBrush");
    }

    private void UpdateEngineStatus()
    {
        bool hasDict = File.Exists(_vive.DictionaryPath);
        TxtEngineStatus.Text = LocalizationService.T(
            $"Albacore.ViVe Motoru: Dahili & Aktif   •   Sözlük: {(hasDict ? $"{_dictCount:N0} özellik yüklü" : "Eksik")}",
            $"Albacore.ViVe Engine: Built-in & Active   •   Dictionary: {(hasDict ? $"{_dictCount:N0} features loaded" : "Missing")}");
    }

    private async Task CheckUpdatesSilentlyAsync()
    {
        var result = await UpdateService.CheckForUpdatesAsync();
        if (result.Success && result.IsUpdateAvailable)
        {
            _latestReleaseUrl = result.ReleaseUrl;
            TxtUpdateBanner.Text = LocalizationService.T(
                $"Yeni sürüm mevcut: v{result.LatestVersion} (Mevcut: v{result.CurrentVersion}). Yenilikleri görmek ve güncellemek için tıklayın.",
                $"New version available: v{result.LatestVersion} (Current: v{result.CurrentVersion}). Click to view release notes and update.");
            UpdateBanner.Visibility = Visibility.Visible;
        }
    }

    private async Task LoadAllDataAsync()
    {
        if (_isBusy) return;
        _isBusy = true;
        Mouse.OverrideCursor = Cursors.Wait;

        try
        {
            var storeType = GetSelectedQueryStore();
            var viewMode = GetSelectedTag(CmbViewMode, "configured");

            var (dictCount, features, subs, changestamp, lkg, curated) = await Task.Run(() =>
            {
                int dCount = _vive.LoadFeatureDictionary();
                List<FeatureItem> list = viewMode == "dictionary"
                    ? _vive.GetAllDictionaryFeaturesWithState(storeType)
                    : _vive.QueryConfiguredFeatures(storeType);

                var runtimeConfigs = _vive.QueryConfiguredFeatures(RTL_FEATURE_CONFIGURATION_TYPE.Runtime);
                var statusById = runtimeConfigs
                    .GroupBy(x => x.FeatureId)
                    .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Priority ?? 0).First());

                var popular = CuratedFeature.GetPopularWindows11Features();
                foreach (var item in popular)
                {
                    var states = item.FeatureIds
                        .Select(id => statusById.TryGetValue(id, out var cfg) ? cfg : null)
                        .Where(cfg => cfg != null)
                        .ToList();

                    if (states.Count == 0)
                        item.CurrentStatusKey = "Default";
                    else if (states.All(s => s!.EnabledState == RTL_FEATURE_ENABLED_STATE.Enabled))
                        item.CurrentStatusKey = "Enabled";
                    else if (states.All(s => s!.EnabledState == RTL_FEATURE_ENABLED_STATE.Disabled))
                        item.CurrentStatusKey = "Disabled";
                    else
                        item.CurrentStatusKey = "Partial";
                }

                var subscriptions = _vive.QuerySubscriptions();
                var cs = _vive.GetChangestamp();
                var lkgInfo = _vive.GetLkgStatus();
                return (dCount, list, subscriptions, cs, lkgInfo, popular);
            });

            _dictCount = dictCount;
            _lastChangestamp = changestamp;
            _currentSourceList = features;
            _allCuratedFeatures = curated;
            GridSubscriptions.ItemsSource = subs;

            TxtChangestamp.Text = LocalizationService.T($"Sayaç: {changestamp}", $"Changestamp: {changestamp}");
            TxtLkgStatus.Text = $"LKG: {lkg.Label}";
            BadgeLkg.ToolTip = lkg.Description;
            TxtHeaderSubtitle.Text = LocalizationService.T(
                $"Windows 11 Gizli Özellik Yönetim Stüdyosu  •  Sözlük: {dictCount:N0} özellik",
                $"Windows 11 Hidden Feature Studio  •  Dictionary: {dictCount:N0} features");

            ApplyCuratedFilters();
            ApplyFilters();

            if (!_isInitialized)
            {
                AppendLog(LocalizationService.T(
                    $"WinFeatureLab v{UpdateService.GetCurrentVersion()} hazır (Yerleşik Albacore.ViVe motoru). Sözlükten {dictCount:N0} özellik yüklendi.",
                    $"WinFeatureLab v{UpdateService.GetCurrentVersion()} ready (Built-in Albacore.ViVe engine). Loaded {dictCount:N0} features."));
            }
        }
        catch (Exception ex)
        {
            AppendLog($"[ERROR] {ex.Message}");
        }
        finally
        {
            Mouse.OverrideCursor = null;
            _isBusy = false;
        }
    }

    private void ApplyCuratedFilters()
    {
        var cat = GetSelectedTag(CmbCuratedCategory, "all");
        var search = (TxtCuratedSearch.Text ?? string.Empty).Trim();

        IEnumerable<CuratedFeature> q = _allCuratedFeatures;
        if (cat != "all")
            q = q.Where(x => string.Equals(x.CategoryKey, cat, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrEmpty(search))
        {
            q = q.Where(x =>
                x.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                x.Description.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                x.Category.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                x.WhereToFind.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                x.IdsText.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        var list = q.ToList();
        ListCuratedFeatures.ItemsSource = null;
        ListCuratedFeatures.ItemsSource = list;
        TxtCuratedCount.Text = LocalizationService.T($"{list.Count} özellik", $"{list.Count} features");
    }

    private void ApplyFilters()
    {
        var viewMode = GetSelectedTag(CmbViewMode, "configured");
        var categoryFilter = GetSelectedTag(CmbCategoryFilter, "all");
        var stateFilter = GetSelectedTag(CmbStateFilter, "all");
        var hideMaintenance = ChkHideMaintenance.IsChecked == true;
        var search = (TxtSearch.Text ?? string.Empty).Trim();

        IEnumerable<FeatureItem> query = _currentSourceList;

        if (viewMode == "user")
            query = query.Where(f => f.Priority == RTL_FEATURE_CONFIGURATION_PRIORITY.User);

        if (hideMaintenance && categoryFilter != "Maintenance")
            query = query.Where(f => !f.IsInternalMaintenance);

        if (categoryFilter != "all")
            query = query.Where(f => string.Equals(f.CategoryKey, categoryFilter, StringComparison.OrdinalIgnoreCase));

        if (stateFilter != "all")
            query = query.Where(f => string.Equals(f.StateKey, stateFilter, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(f =>
                f.FeatureId.ToString().Contains(search, StringComparison.OrdinalIgnoreCase) ||
                f.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                f.LocalizedSummary.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                f.Category.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        var filtered = query
            .OrderByDescending(f => !string.IsNullOrWhiteSpace(f.Name))
            .ThenBy(f => f.Category)
            .ThenBy(f => f.FeatureId)
            .ToList();
        GridFeatures.ItemsSource = filtered;
        TxtFeatureCount.Text = LocalizationService.T($"{filtered.Count:N0} kayıt", $"{filtered.Count:N0} items");
    }

    private RTL_FEATURE_CONFIGURATION_TYPE GetSelectedQueryStore()
    {
        var tag = GetSelectedTag(CmbQueryStore, "runtime");
        return tag == "boot" ? RTL_FEATURE_CONFIGURATION_TYPE.Boot : RTL_FEATURE_CONFIGURATION_TYPE.Runtime;
    }

    private static string GetSelectedTag(ComboBox combo, string fallback)
    {
        if (combo.SelectedItem is ComboBoxItem item && item.Tag is string tag)
            return tag;
        return fallback;
    }

    private static RTL_FEATURE_CONFIGURATION_PRIORITY ParsePriority(string tag) => tag.ToLowerInvariant() switch
    {
        "safeguard" => RTL_FEATURE_CONFIGURATION_PRIORITY.Safeguard,
        "service" => RTL_FEATURE_CONFIGURATION_PRIORITY.Service,
        "dynamic" => RTL_FEATURE_CONFIGURATION_PRIORITY.Dynamic,
        "userpolicy" => RTL_FEATURE_CONFIGURATION_PRIORITY.UserPolicy,
        "test" => RTL_FEATURE_CONFIGURATION_PRIORITY.Test,
        _ => RTL_FEATURE_CONFIGURATION_PRIORITY.User
    };

    private static RTL_FEATURE_VARIANT_PAYLOAD_KIND ParsePayloadKind(string tag) => tag.ToLowerInvariant() switch
    {
        "resident" => RTL_FEATURE_VARIANT_PAYLOAD_KIND.Resident,
        "external" => RTL_FEATURE_VARIANT_PAYLOAD_KIND.External,
        _ => RTL_FEATURE_VARIANT_PAYLOAD_KIND.None
    };

    private async Task ExecuteNativeOperationAsync(Func<CommandResult> operation, bool refreshAfter = true, bool showRebootHint = false)
    {
        if (_isBusy) return;
        _isBusy = true;
        Mouse.OverrideCursor = Cursors.Wait;

        try
        {
            var result = await Task.Run(operation);

            if (!string.IsNullOrWhiteSpace(result.CommandLine))
                AppendLog($"> {result.CommandLine}");
            if (!string.IsNullOrWhiteSpace(result.StandardOutput))
                AppendLog(result.StandardOutput);
            if (!string.IsNullOrWhiteSpace(result.StandardError))
                AppendLog($"[ERROR] {result.StandardError}");

            AppendLog(result.Success
                ? LocalizationService.T("✓ İşlem başarıyla tamamlandı.", "✓ Operation completed successfully.")
                : LocalizationService.T($"✗ İşlem hata ile sonlandı (Kod: {result.ExitCode}).", $"✗ Operation failed (Code: {result.ExitCode})."));
            AppendLog(new string('─', 60));

            if (result.Success && showRebootHint)
                RebootBanner.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            AppendLog($"[ERROR] {ex.Message}");
        }
        finally
        {
            Mouse.OverrideCursor = null;
            _isBusy = false;
        }

        if (refreshAfter)
            await LoadAllDataAsync();
    }

    private void AppendLog(string message)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss");
        TxtLog.AppendText($"[{timestamp}] {message}{Environment.NewLine}");
        TxtLog.ScrollToEnd();
    }

    private List<FeatureItem> GetSelectedFeatures() => GridFeatures.SelectedItems.Cast<FeatureItem>().ToList();

    private (string Store, RTL_FEATURE_CONFIGURATION_PRIORITY Priority, uint Variant, RTL_FEATURE_VARIANT_PAYLOAD_KIND PayloadKind, uint Payload, bool IsExp) ReadAdvancedOptions()
    {
        var store = GetSelectedTag(CmbActionStore, "both");
        var priority = ParsePriority(GetSelectedTag(CmbActionPriority, "user"));
        uint.TryParse(TxtVariant.Text.Trim(), out uint variant);
        if (variant > 63) variant = 0;
        var payloadKind = ParsePayloadKind(GetSelectedTag(CmbVariantPayloadKind, "none"));
        uint.TryParse(TxtVariantPayload.Text.Trim(), out uint payload);
        bool isExp = ChkExperiment.IsChecked == true;
        return (store, priority, variant, payloadKind, payload, isExp);
    }

    // === HEADER & LANGUAGE & UPDATE EVENTS ===

    private void BtnLangTr_Click(object sender, RoutedEventArgs e)
    {
        _settings.Language = "TR";
        _settings.Save();
        LocalizationService.SetLanguage("TR");
        ApplyLocalization();
    }

    private void BtnLangEn_Click(object sender, RoutedEventArgs e)
    {
        _settings.Language = "EN";
        _settings.Save();
        LocalizationService.SetLanguage("EN");
        ApplyLocalization();
    }

    private void BtnTheme_Click(object sender, RoutedEventArgs e)
    {
        _isDarkTheme = !_isDarkTheme;
        _settings.IsDarkTheme = _isDarkTheme;
        App.ApplyTheme(_isDarkTheme);
        BtnTheme.Content = _isDarkTheme
            ? LocalizationService.T("Açık Tema", "Light Theme")
            : LocalizationService.T("Koyu Tema", "Dark Theme");
        _settings.Save();
    }

    private async void BtnRefreshAll_Click(object sender, RoutedEventArgs e) => await LoadAllDataAsync();
    private void BtnCloseRebootBanner_Click(object sender, RoutedEventArgs e) => RebootBanner.Visibility = Visibility.Collapsed;
    private void BtnCloseUpdateBanner_Click(object sender, RoutedEventArgs e) => UpdateBanner.Visibility = Visibility.Collapsed;
    private void BtnDownloadUpdate_Click(object sender, RoutedEventArgs e) => OpenUrl(_latestReleaseUrl);

    private async void BtnCheckUpdates_Click(object sender, RoutedEventArgs e)
    {
        BtnCheckUpdates.IsEnabled = false;
        TxtUpdateStatus.Text = LocalizationService.T("Kontrol ediliyor...", "Checking...");

        try
        {
            var result = await UpdateService.CheckForUpdatesAsync();
            if (!result.Success)
            {
                TxtUpdateStatus.Text = LocalizationService.T("Güncelleme sunucusuna ulaşılamadı.", "Could not reach update server.");
                return;
            }

            if (result.IsUpdateAvailable)
            {
                _latestReleaseUrl = result.ReleaseUrl;
                TxtUpdateStatus.Text = LocalizationService.T($"Yeni sürüm: v{result.LatestVersion}", $"New version: v{result.LatestVersion}");

                var msg = LocalizationService.T(
                    $"Yeni sürüm mevcut: v{result.LatestVersion} (Mevcut: v{result.CurrentVersion})\n\n{result.ReleaseNotes}\n\nİndirme sayfasını açmak ister misiniz?",
                    $"New version available: v{result.LatestVersion} (Current: v{result.CurrentVersion})\n\n{result.ReleaseNotes}\n\nOpen the release download page?");

                if (MessageBox.Show(msg, "WinFeatureLab", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
                    OpenUrl(result.ReleaseUrl);
            }
            else
            {
                TxtUpdateStatus.Text = LocalizationService.T($"Güncelsiniz (v{result.CurrentVersion})", $"Up to date (v{result.CurrentVersion})");
            }
        }
        finally
        {
            BtnCheckUpdates.IsEnabled = true;
        }
    }

    private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        OpenUrl(e.Uri.AbsoluteUri);
        e.Handled = true;
    }

    private static void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true }); }
        catch { }
    }

    // === CURATED CATALOG EVENTS ===

    private void CuratedFilter_Changed(object sender, SelectionChangedEventArgs e) { if (_isInitialized) ApplyCuratedFilters(); }
    private void TxtCuratedSearch_TextChanged(object sender, TextChangedEventArgs e) { if (_isInitialized) ApplyCuratedFilters(); }

    private async void BtnCuratedEnable_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: CuratedFeature item })
            await ExecuteNativeOperationAsync(() => _vive.SetFeatureStates(item.FeatureIds, RTL_FEATURE_ENABLED_STATE.Enabled), true, true);
    }

    private async void BtnCuratedDisable_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: CuratedFeature item })
            await ExecuteNativeOperationAsync(() => _vive.SetFeatureStates(item.FeatureIds, RTL_FEATURE_ENABLED_STATE.Disabled), true, true);
    }

    private async void BtnCuratedReset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: CuratedFeature item })
            await ExecuteNativeOperationAsync(() => _vive.ResetFeatures(item.FeatureIds), true, true);
    }

    // === QUICK ACTIONS ===

    private List<uint>? ParseQuickInputIds()
    {
        var (ids, unknown) = _vive.ResolveFeatureTargets(TxtFeatureInput.Text);
        if (unknown.Count > 0)
        {
            AppendLog(LocalizationService.T(
                $"[UYARI] Sözlükte bulunamayan adlar: {string.Join(", ", unknown)}",
                $"[WARN] Unknown feature names: {string.Join(", ", unknown)}"));
        }

        if (ids.Count == 0)
        {
            MessageBox.Show(
                LocalizationService.T("Lütfen geçerli bir Özellik ID'si veya sözlükte kayıtlı bir ad girin.", "Please enter a valid Feature ID or known feature name."),
                "WinFeatureLab", MessageBoxButton.OK, MessageBoxImage.Warning);
            return null;
        }

        return ids;
    }

    private async void BtnQuickEnable_Click(object sender, RoutedEventArgs e)
    {
        var ids = ParseQuickInputIds();
        if (ids == null) return;
        var opt = ReadAdvancedOptions();
        await ExecuteNativeOperationAsync(() => _vive.SetFeatureStates(ids, RTL_FEATURE_ENABLED_STATE.Enabled, opt.Store, opt.Priority, opt.Variant, opt.PayloadKind, opt.Payload, opt.IsExp), true, true);
    }

    private async void BtnQuickDisable_Click(object sender, RoutedEventArgs e)
    {
        var ids = ParseQuickInputIds();
        if (ids == null) return;
        var opt = ReadAdvancedOptions();
        await ExecuteNativeOperationAsync(() => _vive.SetFeatureStates(ids, RTL_FEATURE_ENABLED_STATE.Disabled, opt.Store, opt.Priority, opt.Variant, opt.PayloadKind, opt.Payload, opt.IsExp), true, true);
    }

    private async void BtnQuickReset_Click(object sender, RoutedEventArgs e)
    {
        var ids = ParseQuickInputIds();
        if (ids == null) return;
        var store = GetSelectedTag(CmbActionStore, "both");
        await ExecuteNativeOperationAsync(() => _vive.ResetFeatures(ids, store), true, true);
    }

    private async void BtnQuickQuery_Click(object sender, RoutedEventArgs e)
    {
        var ids = ParseQuickInputIds();
        if (ids == null) return;
        var store = GetSelectedQueryStore();
        await ExecuteNativeOperationAsync(() => _vive.QueryFeaturesText(ids, store), false);
    }

    // === GRID & FILTERS ===

    private async void FilterControls_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized) return;
        if (sender == CmbViewMode) await LoadAllDataAsync();
        else ApplyFilters();
    }

    private async void QueryStore_Changed(object sender, SelectionChangedEventArgs e) { if (_isInitialized) await LoadAllDataAsync(); }
    private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e) { if (_isInitialized) ApplyFilters(); }
    private void ChkHideMaintenance_Changed(object sender, RoutedEventArgs e) { if (_isInitialized) ApplyFilters(); }

    private void GridFeatures_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridFeatures.SelectedItem is FeatureItem item)
        {
            TxtSelectedDetail.Text =
                $"[{item.Category}]  ID: {item.FeatureId}  •  {item.StateText}  •  {item.PriorityText}\n" +
                $"{item.LocalizedSummary}   |   {item.DisplayName}";
        }
    }

    private void GridFeatures_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (GridFeatures.SelectedItem is FeatureItem item)
            TxtFeatureInput.Text = item.FeatureId.ToString();
    }

    private async void BtnSelectedEnable_Click(object sender, RoutedEventArgs e)
    {
        var ids = GetSelectedFeatures().Select(f => f.FeatureId).Distinct().ToList();
        if (ids.Count == 0) return;
        var opt = ReadAdvancedOptions();
        await ExecuteNativeOperationAsync(() => _vive.SetFeatureStates(ids, RTL_FEATURE_ENABLED_STATE.Enabled, opt.Store, opt.Priority, opt.Variant, opt.PayloadKind, opt.Payload, opt.IsExp), true, true);
    }

    private async void BtnSelectedDisable_Click(object sender, RoutedEventArgs e)
    {
        var ids = GetSelectedFeatures().Select(f => f.FeatureId).Distinct().ToList();
        if (ids.Count == 0) return;
        var opt = ReadAdvancedOptions();
        await ExecuteNativeOperationAsync(() => _vive.SetFeatureStates(ids, RTL_FEATURE_ENABLED_STATE.Disabled, opt.Store, opt.Priority, opt.Variant, opt.PayloadKind, opt.Payload, opt.IsExp), true, true);
    }

    private async void BtnSelectedReset_Click(object sender, RoutedEventArgs e)
    {
        var ids = GetSelectedFeatures().Select(f => f.FeatureId).Distinct().ToList();
        if (ids.Count == 0) return;
        var store = GetSelectedTag(CmbActionStore, "both");
        await ExecuteNativeOperationAsync(() => _vive.ResetFeatures(ids, store), true, true);
    }

    private void MenuCopyId_Click(object sender, RoutedEventArgs e)
    {
        var selected = GetSelectedFeatures();
        if (selected.Count > 0) Clipboard.SetText(string.Join(", ", selected.Select(f => f.FeatureId)));
    }

    private void MenuCopyName_Click(object sender, RoutedEventArgs e)
    {
        var selected = GetSelectedFeatures();
        if (selected.Count > 0) Clipboard.SetText(string.Join(", ", selected.Select(f => f.DisplayName)));
    }

    private void MenuSendToInput_Click(object sender, RoutedEventArgs e)
    {
        var selected = GetSelectedFeatures();
        if (selected.Count > 0) TxtFeatureInput.Text = string.Join(", ", selected.Select(f => f.FeatureId));
    }

    // === BACKUP & MAINTENANCE ===

    private async void BtnExport_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Title = LocalizationService.T("Yapılandırmayı Yedekle", "Export Configuration Backup"),
            Filter = "WinFeatureLab Backup (*.json)|*.json|All Files (*.*)|*.*",
            FileName = $"winfeaturelab-backup-{DateTime.Now:yyyyMMdd-HHmm}.json"
        };

        if (dlg.ShowDialog() == true)
        {
            var store = GetSelectedTag(CmbExportStore, "both");
            await ExecuteNativeOperationAsync(() => _vive.ExportBackup(dlg.FileName, store), false);
        }
    }

    private async void BtnImport_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = LocalizationService.T("Yedek Dosyası Seç", "Select Backup File"),
            Filter = "WinFeatureLab Backup (*.json)|*.json|All Files (*.*)|*.*"
        };

        if (dlg.ShowDialog() == true)
        {
            var store = GetSelectedTag(CmbImportStore, "both");
            bool replace = ChkImportReplace.IsChecked == true;
            await ExecuteNativeOperationAsync(() => _vive.ImportBackup(dlg.FileName, store, replace), true, true);
        }
    }

    private async void BtnLkgStatus_Click(object sender, RoutedEventArgs e)
    {
        await ExecuteNativeOperationAsync(() =>
        {
            var lkg = _vive.GetLkgStatus();
            return new CommandResult
            {
                CommandLine = "GetLkgStatus()",
                ExitCode = 0,
                StandardOutput = $"LKG: {lkg.Label}\n{lkg.Description}"
            };
        }, false);
    }

    private async void BtnFixLkg_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(
            LocalizationService.T("LKG geri alma verisi onarılsın mı?", "Repair corrupted LKG rollback data?"),
            "WinFeatureLab", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            await ExecuteNativeOperationAsync(() => _vive.FixLkgStore(), true);
        }
    }

    private async void BtnFixPriority_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(
            LocalizationService.T("Servis önceliğindeki geçersiz kılmalar Kullanıcı önceliğine taşınsın mı?", "Move Service priority overrides to User priority?"),
            "WinFeatureLab", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            await ExecuteNativeOperationAsync(() => _vive.FixServicePriorityOverrides(), true, true);
        }
    }

    private async void BtnFullReset_Click(object sender, RoutedEventArgs e)
    {
        var msg = LocalizationService.T(
            "DİKKAT: Bu işlem seçili kapsamdaki TÜM özel özellik yapılandırmalarını sıfırlayacaktır. Devam etmek istiyor musunuz?",
            "WARNING: This will erase ALL custom feature configurations in the selected scope. Continue?");
        if (MessageBox.Show(msg, "WinFeatureLab", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        var store = GetSelectedTag(CmbFullResetStore, "both");
        var prioTag = GetSelectedTag(CmbFullResetPriority, "");
        RTL_FEATURE_CONFIGURATION_PRIORITY? prio = string.IsNullOrEmpty(prioTag) ? null : ParsePriority(prioTag);

        await ExecuteNativeOperationAsync(() => _vive.FullReset(store, prio), true, true);
    }

    // === SUBSCRIPTIONS ===

    private async void BtnAddSub_Click(object sender, RoutedEventArgs e)
    {
        var (ids, _) = _vive.ResolveFeatureTargets(TxtSubFeature.Text);
        if (ids.Count == 0 || !ushort.TryParse(TxtSubKind.Text.Trim(), out ushort kind) || string.IsNullOrWhiteSpace(TxtSubTarget.Text))
        {
            MessageBox.Show(LocalizationService.T("Gerekli alanları geçerli değerlerle doldurun.", "Please fill in the required fields with valid values."),
                "WinFeatureLab", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        ushort.TryParse(TxtSubOptions.Text.Trim(), out ushort options);
        var target = TxtSubTarget.Text.Trim();
        await ExecuteNativeOperationAsync(() => _vive.AddSubscription(ids, kind, options, target), true);
    }

    private async void BtnDelSub_Click(object sender, RoutedEventArgs e)
    {
        var (ids, _) = _vive.ResolveFeatureTargets(TxtSubFeature.Text);
        if (ids.Count == 0 || !ushort.TryParse(TxtSubKind.Text.Trim(), out ushort kind) || string.IsNullOrWhiteSpace(TxtSubTarget.Text))
        {
            MessageBox.Show(LocalizationService.T("Gerekli alanları geçerli değerlerle doldurun.", "Please fill in the required fields with valid values."),
                "WinFeatureLab", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var target = TxtSubTarget.Text.Trim();
        await ExecuteNativeOperationAsync(() => _vive.RemoveSubscription(ids, kind, target), true);
    }

    private async void BtnNotifyUsage_Click(object sender, RoutedEventArgs e)
    {
        var (ids, _) = _vive.ResolveFeatureTargets(TxtSubFeature.Text);
        if (ids.Count == 0 || !ushort.TryParse(TxtSubKind.Text.Trim(), out ushort kind) || !ushort.TryParse(TxtSubOptions.Text.Trim(), out ushort options))
        {
            MessageBox.Show(LocalizationService.T("Gerekli alanları geçerli değerlerle doldurun.", "Please fill in the required fields with valid values."),
                "WinFeatureLab", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        await ExecuteNativeOperationAsync(() => _vive.NotifyUsage(ids, kind, options), false);
    }

    // === LOG ===

    private void BtnCopyLog_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(TxtLog.Text)) Clipboard.SetText(TxtLog.Text);
    }

    private void BtnClearLog_Click(object sender, RoutedEventArgs e) => TxtLog.Clear();
}
