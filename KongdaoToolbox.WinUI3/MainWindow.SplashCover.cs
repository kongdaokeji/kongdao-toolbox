using KongdaoToolbox.Services;
using Microsoft.Web.WebView2.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace KongdaoToolbox;

/// <summary>
/// 启动封面（MainWindow partial）：以 WebView2 承载「登陆器同款」HTML 启动封面。
///
/// 时序：
/// 1. 随 InitializeAfterSplashAsync 并行预热（环境创建与工具目录扫描并行）；
/// 2. WebView2 就绪 → 挂入 SplashCoverHost（SplashOverlay 最后一个子元素=最顶层）
///    → 加载封面动画；
/// 3. 主初始化完成 → 通知页面 Splash.finish()（含最短展示时长 + 0.7s blur 退场）；
///    页面经 WebMessage 回报结束后移除承载层；
/// 4. WebView2 初始化失败或未就绪 → 降级走原有原生启动页淡出，行为与旧版一致。
///
/// 各阶段写 SplashCover.log（数据目录根），便于诊断封面层未生效的问题。
/// </summary>
public sealed partial class MainWindow
{
    private WebView2? _splashCoverView;
    private Task? _splashCoverInitTask;
    private volatile bool _splashCoverVisible;
    private TaskCompletionSource<bool>? _splashCoverFinishedTcs;

    private static void CoverLog(string message)
    {
        try
        {
            var dir = ConfigManager.GetDataDir();
            Directory.CreateDirectory(dir);
            File.AppendAllText(
                Path.Combine(dir, "SplashCover.log"),
                $"[{DateTime.Now:HH:mm:ss.fff}] {message}\r\n");
        }
        catch
        {
            // 日志失败不影响主流程
        }
    }

    private void StartSplashCoverBackground()
    {
        CoverLog("预热开始");
        _splashCoverInitTask = InitializeSplashCoverAsync();
    }

    private async Task InitializeSplashCoverAsync()
    {
        try
        {
            var view = new WebView2();
            _splashCoverView = view;

            CoverLog("创建共享 WebView2 环境…");
            var environment = await WebView2EnvironmentService.GetAsync();
            CoverLog("环境就绪，绑定控件…");
            await view.EnsureCoreWebView2Async(environment);
            CoverLog("CoreWebView2 就绪");

            var assetsFolder = Path.Combine(AppContext.BaseDirectory, "Assets");
            if (!Directory.Exists(assetsFolder))
            {
                CoverLog($"Assets 目录缺失，降级: {assetsFolder}");
                return;
            }

            view.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "appskin.kongdao", assetsFolder, CoreWebView2HostResourceAccessKind.Allow);
            view.CoreWebView2.WebMessageReceived += OnSplashCoverWebMessage;
            view.CoreWebView2.NavigationCompleted += (_, _) => CoverLog("封面页面导航完成");
            CoverLog("虚拟域映射完成，挂载到可视化树（等待封面就绪后切换）…");

            DispatcherQueue.TryEnqueue(() =>
            {
                // 挂载但保持 Collapsed：收到页面 splash-cover-ready 消息后才亮出，
                // 避免 WebView2 加载期间透出/叠加原生启动动画
                if (_splashCoverView is null) return;
                SplashCoverHost.Children.Add(_splashCoverView);
                _splashCoverView.Source = new Uri("https://appskin.kongdao/Splash/splash.html");
            });
        }
        catch (Exception ex)
        {
            // WebView2 运行时缺失 / 环境创建失败：降级原生启动页，不影响启动流程
            CoverLog($"初始化失败（降级原生启动页）: {ex.GetType().Name} {ex.Message}");
        }
    }

    private void OnSplashCoverWebMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        var message = e.TryGetWebMessageAsString();
        CoverLog($"收到页面消息: {message}");
        if (message == "splash-cover-ready")
        {
            // 互斥切换：封面已就绪才亮出承载层，撤掉静帧与原生启动内容，
            // 静帧→动态的底色/标题完全同源，观感为「封面开始动」
            DispatcherQueue.TryEnqueue(() =>
            {
                SplashStill.Visibility = Visibility.Collapsed;
                SplashCore.Visibility = Visibility.Collapsed;
                SplashCoverHost.Visibility = Visibility.Visible;
                _splashCoverVisible = true;
                CoverLog("静帧已撤，封面层亮出");
            });
        }
        else if (message == "splash-cover-finished")
        {
            _splashCoverFinishedTcs?.TrySetResult(true);
            DispatcherQueue.TryEnqueue(RemoveSplashCover);
        }
    }

    private void RemoveSplashCover()
    {
        CoverLog("移除封面承载层");
        var view = _splashCoverView;
        if (view is not null && SplashCoverHost.Children.Contains(view))
        {
            SplashCoverHost.Children.Remove(view);
        }
        _splashCoverView = null;
        // 关掉 WebView2：只摘出可视化树不释放的话，控件会留着一个渲染进程直到 GC，
        // 而启动封面每个会话只用到一次，没必要养着。
        try { view?.Close(); }
        catch (Exception ex) { CoverLog($"关闭封面 WebView2 失败（已忽略）: {ex.Message}"); }
        _splashCoverVisible = false;
        SplashCoverHost.Visibility = Visibility.Collapsed;
    }

    /// <summary>
    /// 等待封面动画走完（含最短展示时长 + blur 退场）并移除承载层。
    /// 返回 false 表示封面未生效（未就绪/失败），调用方应降级走原生启动页淡出。
    /// </summary>
    private async Task<bool> WaitForSplashCoverFinishedAsync(TimeSpan readyTimeout, TimeSpan finishedTimeout)
    {
        // 封面尚未上屏：轮询等待上屏（环境创建+挂载可能慢于主初始化）
        var sw = TimeSpan.Zero;
        var step = TimeSpan.FromMilliseconds(150);
        while (!_splashCoverVisible && sw < readyTimeout)
        {
            await Task.Delay(step);
            sw += step;
        }
        CoverLog(_splashCoverVisible
            ? $"封面上屏（等待 {sw.TotalMilliseconds:F0}ms）"
            : $"等待超时（{readyTimeout.TotalSeconds}s），降级原生启动页");

        if (!_splashCoverVisible) return false;

        _splashCoverFinishedTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            _splashCoverView?.CoreWebView2.ExecuteScriptAsync("Splash.finish(1800);");
            CoverLog("finish 指令已下发");
        }
        catch (Exception ex)
        {
            CoverLog($"finish 指令失败: {ex.Message}");
            RemoveSplashCover();
            return false;
        }

        var finished = await Task.WhenAny(_splashCoverFinishedTcs.Task, Task.Delay(finishedTimeout))
            == _splashCoverFinishedTcs.Task;
        CoverLog(finished ? "封面动画完成回报" : "等待回报超时，强制移除");
        RemoveSplashCover();
        return finished;
    }
}
