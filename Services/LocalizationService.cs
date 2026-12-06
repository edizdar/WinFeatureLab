namespace WinFeatureLab.Services;

public static class LocalizationService
{
    public static string CurrentLanguage { get; private set; } = "TR";
    public static bool IsTurkish => CurrentLanguage == "TR";

    public static void SetLanguage(string lang)
    {
        CurrentLanguage = string.Equals(lang, "EN", StringComparison.OrdinalIgnoreCase) ? "EN" : "TR";
    }

    public static string T(string tr, string en) => IsTurkish ? tr : en;

    public static string GetCategoryName(string key) => key switch
    {
        "StartMenu" => T("Başlat Menüsü", "Start Menu"),
        "Taskbar" => T("Görev Çubuğu", "Taskbar"),
        "TaskbarPower" => T("Görev Çubuğu & Pil", "Taskbar & Power"),
        "FileExplorer" => T("Dosya Gezgini", "File Explorer"),
        "Desktop" => T("Masaüstü & Görünüm", "Desktop & Appearance"),
        "LockScreen" => T("Kilit Ekranı", "Lock Screen"),
        "Widgets" => T("Araçlar (Widgets)", "Widgets"),
        "AI" => T("Yapay Zeka & Gizlilik", "AI & Privacy"),
        "Power" => T("Güç & Pil", "Power & Battery"),
        "Input" => T("Pano & Giriş", "Clipboard & Input"),
        "Search" => T("Arama", "Search"),
        "Notification" => T("Bildirim & Pencere", "Notifications & Snap"),
        "MediaGaming" => T("Ses, Kamera & Oyun", "Audio, Camera & Gaming"),
        "Security" => T("Güvenlik & Gizlilik", "Security & Privacy"),
        "Accessibility" => T("Erişilebilirlik", "Accessibility"),
        "Settings" => T("Ayarlar & Sistem", "Settings & System"),
        "Performance" => T("Performans & Sistem", "Performance & System"),
        "Maintenance" => T("Hata Düzeltmesi / Bakım", "Bugfix / Maintenance"),
        "Unknown" => T("Bilinmeyen", "Unknown"),
        _ => T("Diğer Windows Bileşeni", "Other Windows Component")
    };
}
