using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using KongdaoToolbox.Services;
using Windows.Graphics;
using Windows.UI;

namespace KongdaoToolbox;

public sealed partial class WhatsNewWindow : Page
{
    private readonly Window _window;

    private record ReleaseEntry(string TagName, string? Name, string? Body, string? Date);

    private static readonly HttpClient _http = new()
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    private List<ReleaseEntry> _releases = [];

    static WhatsNewWindow()
    {
        _http.DefaultRequestHeaders.Add("User-Agent", "KongdaoToolbox-WhatsNew");
    }

    public WhatsNewWindow(Window window)
    {
        _window = window;
        InitializeComponent();
        // 代码构建的画刷不会随主题自动刷新，切换主题后按当前版本列表重渲染（保留选中项）
        ActualThemeChanged += (_, _) =>
        {
            if (_releases.Count == 0) return;

            var selected = VersionListView.SelectedIndex;
            PopulateVersionList();
            if (selected >= 0 && selected < _releases.Count)
                VersionListView.SelectedIndex = selected;
        };
        _ = LoadReleasesAsync();
    }

    public static void Show()
    {
        var window = new Window();
        var page = new WhatsNewWindow(window);
        page.RequestedTheme = ThemeService.CurrentElementTheme;

        window.Content = page;
        BackdropService.ApplyBackdrop(window);
        window.AppWindow.Title = "新增内容";

        try
        {
            var displayArea = DisplayArea.GetFromWindowId(window.AppWindow.Id, DisplayAreaFallback.Primary);
            if (displayArea is not null)
            {
                var workArea = displayArea.WorkArea;
                var w = (int)(workArea.Width * 0.82);
                var h = (int)(workArea.Height * 0.85);
                window.AppWindow.Resize(new SizeInt32(w, h));
                window.AppWindow.Move(new PointInt32(
                    workArea.X + (int)((workArea.Width - w) / 2),
                    workArea.Y + (int)((workArea.Height - h) / 2)));
            }
        }
        catch
        {
            window.AppWindow.Resize(new SizeInt32(1100, 750));
            try
            {
                var mainPos = App.MainWindow?.AppWindow.Position;
                if (mainPos is not null)
                    window.AppWindow.Move(new PointInt32(mainPos.Value.X + 50, mainPos.Value.Y + 50));
            }
            catch { }
        }

        SafeTitleBar.ApplyExtendedTall(window);

        ApplyTitleBarTheme(window);
        window.Activate();
    }

    private static void ApplyTitleBarTheme(Window window)
    {
        var isDark = ThemeService.IsDarkEffective;
        TitleBarPalette.Apply(SafeTitleBar.Get(window), isDark);
    }

    private const string OfficialWhatsNewUrl = "https://kongdaokeji.top/toolbox/whatsnew.json";

    /// <summary>解析 [{tag_name,name,body,date}] 数组；格式不符返回 false，由调用方走下一级数据源。</summary>
    private bool ParseReleases(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Array) return false;

            var list = new List<ReleaseEntry>();
            foreach (var item in root.EnumerateArray())
            {
                var tag = item.TryGetProperty("tag_name", out var tagEl) ? tagEl.GetString() ?? "" : "";
                if (string.IsNullOrEmpty(tag)) continue;
                var name = item.TryGetProperty("name", out var nameEl) ? nameEl.GetString() : null;
                var body = item.TryGetProperty("body", out var bodyEl) ? bodyEl.GetString() : null;
                var date = item.TryGetProperty("date", out var dateEl) ? dateEl.GetString()
                           : (item.TryGetProperty("published_at", out var pubEl) ? pubEl.GetString() : null);
                list.Add(new ReleaseEntry(tag, name, body, date));
            }

            if (list.Count == 0) return false;
            _releases.Clear();
            foreach (var e in list) _releases.Add(e);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private async Task LoadReleasesAsync()
    {
        LoadingRing.IsActive = true;
        LoadingRing.Visibility = Visibility.Visible;
        ErrorText.Visibility = Visibility.Collapsed;

        // 数据源优先级：官网托管日志（国内直连）→ 随包本地日志（离线兜底）→ GitHub Releases。
        // 之前只走 GitHub API：无代理或限流时「新增内容」直接空白（客户实测报障）。
        try
        {
            var loaded = false;

            // 1) 官网托管
            try
            {
                var json = await _http.GetStringAsync(OfficialWhatsNewUrl);
                loaded = ParseReleases(json);
            }
            catch { /* 官网不可达时走下一级 */ }

            // 2) 随包本地日志（保证离线也有内容）
            if (!loaded)
            {
                try
                {
                    var local = Path.Combine(AppContext.BaseDirectory, "Metadata", "whatsnew.json");
                    if (File.Exists(local))
                        loaded = ParseReleases(await File.ReadAllTextAsync(local));
                }
                catch { /* 本地缺失时走下一级 */ }
            }

            // 3) GitHub Releases（信息最全，但依赖网络环境）
            if (!loaded)
            {
                var url = $"https://api.github.com/repos/kongdaokeji/KongdaoToolbox/releases?per_page=20";
                var json = await _http.GetStringAsync(url);
                loaded = ParseReleases(json);
            }

            if (loaded && _releases.Count > 0)
            {
                PopulateVersionList();
                VersionListView.SelectedIndex = 0;
            }
            else
            {
                ErrorText.Visibility = Visibility.Visible;
            }
        }
        catch
        {
            ErrorText.Visibility = Visibility.Visible;
        }
        finally
        {
            LoadingRing.IsActive = false;
            LoadingRing.Visibility = Visibility.Collapsed;
        }
    }

    private void PopulateVersionList()
    {
        VersionListView.Items.Clear();

        foreach (var release in _releases)
        {
            var sp = new StackPanel { Spacing = 4 };

            var titleText = new TextBlock
            {
                Text = release.Name ?? release.TagName,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                FontSize = 14,
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            var dateText = new TextBlock
            {
                FontSize = 12,
                Foreground = new SolidColorBrush(ThemeColors.DimText),
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            if (release.Date is not null && DateTime.TryParse(release.Date, out var dt))
                dateText.Text = dt.ToString("yyyy-MM-dd");

            sp.Children.Add(titleText);
            sp.Children.Add(dateText);

            var item = new ListViewItem
            {
                Tag = release.TagName,
                Content = sp
            };

            VersionListView.Items.Add(item);
        }
    }

    private void VersionListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (VersionListView.SelectedIndex < 0 || VersionListView.SelectedIndex >= _releases.Count)
            return;

        var release = _releases[VersionListView.SelectedIndex];
        VersionTitleText.Text = release.Name ?? release.TagName;

        if (release.Date is not null && DateTime.TryParse(release.Date, out var dt))
            VersionDateText.Text = dt.ToString("yyyy年M月d日");
        else
            VersionDateText.Text = "";

        MarkdownTextService.RenderToRichTextBlock(ChangelogText, release.Body ?? "暂无更新日志。");
    }
}
