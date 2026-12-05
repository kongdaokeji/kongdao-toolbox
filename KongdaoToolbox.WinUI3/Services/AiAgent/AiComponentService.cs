using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;

namespace KongdaoToolbox.Services.AiAgent;

public static class AiComponentService
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    public static string Root => Path.Combine(ConfigManager.GetDataDir(), "AiAssistant");
    public static string Executable => Path.Combine(Root, "Component", "opencode.exe");
    public static bool IsInstalled => File.Exists(Executable);

    private const long MaxPackageBytes = 400L * 1024 * 1024;

    /// <summary>
    /// 固定组件版本。2.4.x 起 <c>api/model</c> 返回空数组（模型目录移到客户端侧解析），
    /// 本客户端的模型选择器拿不到任何模型，AI 助手会变成「没有可用的免费模型」。
    /// 2.2.7 实测模型列表与对话链路均正常，因此在客户端适配新版接口前锁死该版本。
    /// </summary>
    internal const string PinnedVersion = "2.2.7";

    /// <summary>
    /// 自建镜像（首选）。包内容与官方 2.2.7 完全一致（124,794,067 字节，包内单个 opencode.exe）。
    /// 资产固定挂在 v2.0.0 Release 上，与客户端版本号无关；该 Release 的 opencode.zip 不可删除。
    /// 镜像不可用（网络/404/包损坏）时回退官方固定版本地址。
    /// </summary>
    internal const string MirrorUrl = "https://gitcode.com/kongdaokeji/KongdaoToolbox/releases/download/v2.0.0/opencode.zip";

    /// <summary>官方固定版本地址（兜底来源，按架构取包）。不使用 latest，避免被升级到不兼容版本。</summary>
    internal static string OfficialUrl(Architecture architecture) => architecture switch
    {
        Architecture.Arm64 => $"https://opencode.ai/files/bin/{PinnedVersion}/opencode-windows-arm64.zip",
        Architecture.X64 => $"https://opencode.ai/files/bin/{PinnedVersion}/opencode-windows-x64.zip",
        _ => throw new PlatformNotSupportedException(AgentText.L("Architecture", "AI 组件需要 x64 或 ARM64 系统。"))
    };

    /// <summary>按顺序尝试的来源：自建镜像 → 官方固定版本。</summary>
    internal static IReadOnlyList<string> DownloadSources(Architecture architecture) => [MirrorUrl, OfficialUrl(architecture)];

    /// <summary>读取已安装组件的版本号（形如 2.2.7）；读取失败返回 null。</summary>
    public static string? InstalledVersion()
    {
        if (!IsInstalled) return null;
        try
        {
            var info = StartInfo(Executable, Root);
            info.ArgumentList.Add("--version");
            using var process = System.Diagnostics.Process.Start(info);
            if (process is null) return null;
            var text = process.StandardOutput.ReadToEnd();
            if (!process.WaitForExit(15000)) { try { process.Kill(true); } catch { } return null; }
            var match = System.Text.RegularExpressions.Regex.Match(text, @"(\d+\.\d+\.\d+)");
            return match.Success ? match.Groups[1].Value : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            LogService.Warn(LogService.App, $"AI component version probe failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>已安装组件是否为目标版本；版本不符（例如自动落到 2.4.5）需要重装。</summary>
    public static bool IsCurrentVersion => IsInstalled && InstalledVersion() == PinnedVersion;

    public static async Task InstallAsync(IProgress<string> progress, CancellationToken ct, bool force = false)
    {
        await Gate.WaitAsync(ct);
        try
        {
            if (IsInstalled && !force && IsCurrentVersion) return;
            Exception? firstFailure = null;
            var sources = DownloadSources(RuntimeInformation.OSArchitecture);
            for (var index = 0; index < sources.Count; index++)
            {
                var temporary = Path.Combine(Root, "install-" + Guid.NewGuid().ToString("N"));
                var label = index == 0
                    ? AgentText.L("Installing", "正在安装AI组件")
                    : AgentText.L("InstallingFallback", "镜像不可用，正在从官方源下载AI组件");
                try
                {
                    Directory.CreateDirectory(temporary);
                    progress.Report(label);
                    await InstallFromAsync(sources[index], temporary, label, progress, ct);
                    var installed = InstalledVersion();
                    if (installed is not null && installed != PinnedVersion)
                        LogService.Warn(LogService.App, $"AI component version mismatch: expected {PinnedVersion}, got {installed} from {sources[index]}");
                    return;
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    firstFailure ??= ex;
                    LogService.Warn(LogService.App, $"AI component download failed: {sources[index]} · {ex.Message}");
                }
                finally
                {
                    try { if (Directory.Exists(temporary)) Directory.Delete(temporary, true); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
            }
            throw firstFailure ?? new InvalidDataException("AI component unavailable.");
        }
        finally { Gate.Release(); }
    }

    private static async Task InstallFromAsync(string url, string temporary, string label, IProgress<string> progress, CancellationToken ct)
    {
        using var http = ProxyService.CreateClient(TimeSpan.FromMinutes(10));
        using var response = await http.GetAsync(url, System.Net.Http.HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        var total = response.Content.Headers.ContentLength;
        if (total > MaxPackageBytes) throw new InvalidDataException("AI component too large.");
        var archive = Path.Combine(temporary, "component.zip");
        await using (var source = await response.Content.ReadAsStreamAsync(ct))
        await using (var destination = File.Create(archive))
        {
            long downloaded = 0;
            var buffer = new byte[81920];
            int read;
            int lastPercent = -1;
            while ((read = await source.ReadAsync(buffer, ct)) > 0)
            {
                downloaded += read;
                if (downloaded > MaxPackageBytes) throw new InvalidDataException("AI component too large.");
                await destination.WriteAsync(buffer.AsMemory(0, read), ct);
                var percent = total > 0 ? (int)(downloaded * 100 / total.Value) : -1;
                if (percent != lastPercent) { lastPercent = percent; progress.Report(label + $" · {percent}%"); }
            }
        }
        await Task.Run(() =>
        {
            using var zip = ZipFile.OpenRead(archive);
            var entry = zip.Entries.Single(e => e.Name.Equals("opencode.exe", StringComparison.OrdinalIgnoreCase));
            if (entry.Length is < 1024 or > 700L * 1024 * 1024) throw new InvalidDataException("Invalid AI component.");
            entry.ExtractToFile(Path.Combine(temporary, "opencode.exe"));
        }, ct);
        ct.ThrowIfCancellationRequested();
        var componentDirectory = Path.GetDirectoryName(Executable)!;
        Directory.CreateDirectory(componentDirectory);
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Assets", "AiAgent", "COMPONENT-LICENSE.txt"),
            Path.Combine(componentDirectory, "LICENSE.txt"), true);
        File.Move(Path.Combine(temporary, "opencode.exe"), Executable);
    }

    internal static ProcessStartInfo StartInfo(string executable, string directory)
    {
        var info = new ProcessStartInfo(executable)
        {
            WorkingDirectory = directory, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (var item in new[] { ("XDG_CONFIG_HOME", "config"), ("XDG_DATA_HOME", "data"), ("XDG_STATE_HOME", "state"), ("XDG_CACHE_HOME", "cache") })
            info.Environment[item.Item1] = Path.Combine(Root, item.Item2);
        info.Environment["OPENCODE_DISABLE_AUTOUPDATE"] = "true";
        foreach (var provider in AgentProviderStore.Read()) info.Environment[provider.EnvironmentKey] = string.IsNullOrEmpty(provider.ApiKey) ? "local" : provider.ApiKey;
        foreach (var inherited in new[] { "OPENCODE_CONFIG", "OPENCODE_CONFIG_CONTENT", "OPENCODE_CONFIG_DIR", "OPENCODE_DB" })
            info.Environment.Remove(inherited);
        if (ProxyService.HasProxy && Uri.TryCreate(ProxyService.ProxyAddress, UriKind.Absolute, out var address))
        {
            var proxy = new UriBuilder(address);
            if (!string.IsNullOrWhiteSpace(ProxyService.ProxyUsername))
            {
                proxy.UserName = ProxyService.ProxyUsername;
                proxy.Password = ProxyService.ProxyPassword ?? "";
            }
            info.Environment["HTTPS_PROXY"] = info.Environment["HTTP_PROXY"] = proxy.Uri.AbsoluteUri;
            info.Environment["NO_PROXY"] = "localhost,127.0.0.1,::1";
        }
        return info;
    }
}
