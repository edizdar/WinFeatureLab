using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Text;
using Albacore.ViVe;
using Albacore.ViVe.NativeEnums;
using WinFeatureLab.Models;

namespace WinFeatureLab.Services;

public class ViVeService
{
    public string ViVeToolDirectory { get; set; }

    public string ViVeToolExePath => Path.Combine(ViVeToolDirectory, "ViVeTool.exe");
    public string DictionaryPath => Path.Combine(ViVeToolDirectory, "FeatureDictionary.pfs");

    public Dictionary<uint, string> DictionaryById { get; private set; } = new();
    public int DictionaryCount => DictionaryById.Count;

    public ViVeService(string viveToolDirectory)
    {
        ViVeToolDirectory = viveToolDirectory;
    }

    public bool IsViVeToolAvailable() => File.Exists(ViVeToolExePath);

    public static bool IsRunningAsAdministrator()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    public int LoadFeatureDictionary()
    {
        var map = new Dictionary<uint, string>(20000);

        if (File.Exists(DictionaryPath))
        {
            foreach (var line in File.ReadLines(DictionaryPath))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var idx = line.LastIndexOf(',');
                if (idx <= 0 || idx >= line.Length - 1) continue;

                var name = line[..idx].Trim();
                var idPart = line[(idx + 1)..].Trim();
                if (uint.TryParse(idPart, out var id) && !map.ContainsKey(id))
                {
                    map[id] = name;
                }
            }
        }

        DictionaryById = map;
        return map.Count;
    }

    public List<FeatureItem> QueryConfiguredFeatures(RTL_FEATURE_CONFIGURATION_TYPE storeType)
    {
        var list = new List<FeatureItem>();
        var configs = FeatureManager.QueryAllFeatureConfigurations(storeType);
        if (configs == null) return list;

        foreach (var cfg in configs)
        {
            DictionaryById.TryGetValue(cfg.FeatureId, out var name);
            var (catKey, sumTr, sumEn, isMaint) = FeatureTranslator.Analyze(name ?? string.Empty);
            list.Add(new FeatureItem
            {
                FeatureId = cfg.FeatureId,
                Name = name ?? string.Empty,
                CategoryKey = catKey,
                SummaryTr = sumTr,
                SummaryEn = sumEn,
                IsInternalMaintenance = isMaint,
                IsConfigured = true,
                EnabledState = cfg.EnabledState,
                Priority = cfg.Priority,
                Variant = cfg.Variant,
                VariantPayloadKind = cfg.VariantPayloadKind,
                VariantPayload = cfg.VariantPayload,
                IsExperiment = cfg.IsWexpConfiguration,
                HasSubscriptions = cfg.HasSubscriptions
            });
        }

        return list;
    }

    public List<FeatureItem> GetAllDictionaryFeaturesWithState(RTL_FEATURE_CONFIGURATION_TYPE storeType)
    {
        var configured = QueryConfiguredFeatures(storeType);
        var byId = new Dictionary<uint, FeatureItem>(configured.Count);

        foreach (var item in configured)
        {
            if (!byId.TryGetValue(item.FeatureId, out var existing) ||
                (item.Priority ?? 0) > (existing.Priority ?? 0))
            {
                byId[item.FeatureId] = item;
            }
        }

        var result = new List<FeatureItem>(DictionaryById.Count + 100);
        foreach (var kvp in DictionaryById)
        {
            if (byId.TryGetValue(kvp.Key, out var cfg))
            {
                result.Add(cfg);
            }
            else
            {
                var (catKey, sumTr, sumEn, isMaint) = FeatureTranslator.Analyze(kvp.Value);
                result.Add(new FeatureItem
                {
                    FeatureId = kvp.Key,
                    Name = kvp.Value,
                    CategoryKey = catKey,
                    SummaryTr = sumTr,
                    SummaryEn = sumEn,
                    IsInternalMaintenance = isMaint,
                    IsConfigured = false
                });
            }
        }

        return result;
    }

    public ulong GetChangestamp()
    {
        try
        {
            return FeatureManager.QueryFeatureConfigurationChangeStamp();
        }
        catch
        {
            return 0;
        }
    }

    public (BSD_FEATURE_CONFIGURATION_STATE State, string Label, string Description) GetLkgStatus()
    {
        try
        {
            int status = FeatureManager.GetBootFeatureConfigurationState(out BSD_FEATURE_CONFIGURATION_STATE state);
            if (status != 0)
            {
                return (BSD_FEATURE_CONFIGURATION_STATE.Uninitialized,
                    LocalizationService.T("Okunamadı", "Unavailable"),
                    LocalizationService.T($"Durum kodu: 0x{status:X8}", $"Status code: 0x{status:X8}"));
            }

            return state switch
            {
                BSD_FEATURE_CONFIGURATION_STATE.Committed => (state,
                    LocalizationService.T("Onaylandı (Committed)", "Committed"),
                    LocalizationService.T(
                        "Önyüklemeden bu yana değişiklik yapılmadı; LKG yedeği mevcut yapılandırmayla eşleşiyor.",
                        "No feature changes since boot; LKG snapshot matches current configuration.")),
                BSD_FEATURE_CONFIGURATION_STATE.BootPending => (state,
                    LocalizationService.T("Yeniden Başlatma Bekliyor", "Boot Pending"),
                    LocalizationService.T(
                        "Özellik yapılandırmaları değişti. Değişikliklerin onaylanması için yeniden başlatma gerekiyor.",
                        "Feature configurations changed; a reboot is required to confirm.")),
                BSD_FEATURE_CONFIGURATION_STATE.LKGPending => (state,
                    LocalizationService.T("LKG Bekliyor", "LKG Pending"),
                    LocalizationService.T(
                        "Sistem değişiklik sonrası başarıyla açıldı; mevcut durum kısa süre içinde yeni LKG olacak.",
                        "System booted successfully after changes; current state will become LKG shortly.")),
                BSD_FEATURE_CONFIGURATION_STATE.RollbackPending => (state,
                    LocalizationService.T("Geri Alma Bekliyor", "Rollback Pending"),
                    LocalizationService.T(
                        "Son değişikliklerde sorun tespit edildi; sistem kısa süre içinde LKG durumuna dönecek.",
                        "Recent changes caused issues; system will revert to LKG snapshot shortly.")),
                _ => (state,
                    LocalizationService.T("Başlatılmamış", "Uninitialized"),
                    LocalizationService.T("LKG durumu henüz başlatılmamış.", "LKG state is not initialized."))
            };
        }
        catch (Exception ex)
        {
            return (BSD_FEATURE_CONFIGURATION_STATE.Uninitialized,
                LocalizationService.T("Hata", "Error"), ex.Message);
        }
    }

    public List<SubscriptionItem> QuerySubscriptions()
    {
        var result = new List<SubscriptionItem>();
        try
        {
            var subs = FeatureManager.QueryFeatureUsageSubscriptions();
            if (subs == null) return result;

            foreach (var s in subs)
            {
                DictionaryById.TryGetValue(s.FeatureId, out var name);
                result.Add(new SubscriptionItem
                {
                    FeatureId = s.FeatureId,
                    FeatureName = name ?? string.Empty,
                    ReportingKind = s.ReportingKind,
                    ReportingOptions = s.ReportingOptions,
                    ReportingTarget = s.ReportingTarget
                });
            }
        }
        catch
        {
            // Return empty on error
        }

        return result;
    }

    public static string BuildIdOrNameArguments(string rawInput)
    {
        var tokens = rawInput
            .Split(new[] { ',', ';', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim())
            .Where(t => !string.IsNullOrEmpty(t))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var ids = new List<string>();
        var names = new List<string>();

        foreach (var token in tokens)
        {
            if (uint.TryParse(token, out _))
                ids.Add(token);
            else
                names.Add(token);
        }

        var parts = new List<string>();
        if (ids.Count > 0) parts.Add($"/id:{string.Join(",", ids)}");
        if (names.Count > 0) parts.Add($"/name:{string.Join(",", names)}");

        return string.Join(" ", parts);
    }

    public async Task<CommandResult> RunViVeToolAsync(string arguments, CancellationToken cancellationToken = default)
    {
        var result = new CommandResult
        {
            CommandLine = $"ViVeTool.exe {arguments}"
        };

        if (!IsViVeToolAvailable())
        {
            result.ExitCode = -1;
            result.StandardError = LocalizationService.T(
                $"ViVeTool.exe bulunamadı: {ViVeToolExePath}",
                $"ViVeTool.exe not found: {ViVeToolExePath}");
            return result;
        }

        var psi = new ProcessStartInfo
        {
            FileName = ViVeToolExePath,
            Arguments = arguments,
            WorkingDirectory = ViVeToolDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using var process = new Process { StartInfo = psi };
        var stdout = new StringBuilder();
        var stderr = new StringBuilder();

        process.OutputDataReceived += (_, e) => { if (e.Data != null) stdout.AppendLine(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data != null) stderr.AppendLine(e.Data); };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try
        {
            await process.WaitForExitAsync(cancellationToken);
            result.ExitCode = process.ExitCode;
        }
        catch (OperationCanceledException)
        {
            try { if (!process.HasExited) process.Kill(true); } catch { }
            result.ExitCode = -2;
            stderr.AppendLine(LocalizationService.T("İşlem iptal edildi.", "Operation cancelled."));
        }

        result.StandardOutput = stdout.ToString().Trim();
        result.StandardError = stderr.ToString().Trim();
        return result;
    }
}
