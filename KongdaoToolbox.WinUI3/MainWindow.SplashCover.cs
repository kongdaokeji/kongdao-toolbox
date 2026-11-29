using KongdaoToolbox.Services;
using Microsoft.Web.WebView2.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml;

namespace KongdaoToolbox;

/// <summary>
/// 启动封面（MainWindow partial）：以 WebView2 承载「登陆器同款」HTML 启动封面。
///
/// 时序：
/// 1. 主窗口构造后随 InitializeAfterSplashAsync 并行预热（环境创建与工具目录扫描并行）；
/// 2. WebView2 就绪 → 挂入 SplashCoverHost 盖住原生启动内容 → 加载封面动画；
/// 3. 主初始化完成 → 通知页面 Splash.finish()（含最短展示时长 + 0.7s blur 退场）；
///    页面经 WebMessage 回报结束后移除承载层；
/// 4. WebView2 初始化失败或未就绪 → 降级走原有原生启动页淡出，行为与旧版一致。
/// </summary>
public sealed partial class MainWindow
{
    private WebView2? _splashCoverView;
    private Task? _splashCoverInitTask;
    private volatile bool _splashCoverVisible;
    private TaskCompletionSource<bool>? _splashCoverFinishedTcs;

    private void StartSplashCoverBackground()
    {
        _splashCoverInitTask = InitializeSplashCoverAsync();
    }

    private async Task InitializeSplashCoverAsync()
    {
        try
        {
            var view = new WebView2();
            _splashCoverView = view;

            var environment = await WebView2EnvironmentService.GetAsync();
            await view.EnsureCoreWebView2Async(environment);

            var assetsFolder = Path.Combine(AppContext.BaseDirectory, "Assets");
            if (!Directory.Exists(assetsFolder)) return;

            view.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "appskin.kongdao", assetsFolder, CoreWebView2HostResourceAccessKind.Allow);
            view.CoreWebView2.WebMessageReceived += OnSplashCoverWebMessage;

            DispatcherQueue.TryEnqueue(() =>
            {
                if (_splashCoverView is null) return;
                SplashCoverHost.Children.Add(_splashCoverView);
                SplashCoverHost.Visibility = Visibility.Visible;
                _splashCoverVisible = true;
                _splashCoverView.Source = new Uri("https://appskin.kongdao/Splash/splash.html");
            });
        }
        catch (Exception ex)
        {
            // WebView2 运行时缺失 / 环境创建失败：降级原生启动页，不影响启动流程
            System.Diagnostics.Debug.WriteLine($"[SplashCover] 初始化失败（降级原生启动页）: {ex.Message}");
        }
    }

    private void OnSplashCoverWebMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        var message = e.TryGetWebMessageAsString();
        if (message == "splash-cover-finished")
        {
            _splashCoverFinishedTcs?.TrySetResult(true);
            DispatcherQueue.TryEnqueue(RemoveSplashCover);
        }
    }

    private void RemoveSplashCover()
    {
        if (_splashCoverView is not null && SplashCoverHost.Children.Contains(_splashCoverView))
        {
            SplashCoverHost.Children.Remove(_splashCoverView);
        }
        _splashCoverView = null;
        _splashCoverVisible = false;
        SplashCoverHost.Visibility = Visibility.Collapsed;
    }

    /// <summary>
    /// 等待封面动画走完（含最短展示时长 + blur 退场）并移除承载层。
    /// 返回 false 表示封面未生效（未就绪/失败），调用方应降级走原生启动页淡出。
    /// </summary>
    private async Task<bool> WaitForSplashCoverFinishedAsync(TimeSpan readyTimeout, TimeSpan finishedTimeout)
    {
        // 封面尚未上屏：给环境创建留一小段窗口，超时则降级
        if (!_splashCoverVisible && _splashCoverInitTask is not null)
        {
            await Task.WhenAny(_splashCoverInitTask, Task.Delay(readyTimeout));
        }
        if (!_splashCoverVisible) return false;

        _splashCoverFinishedTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            _splashCoverView?.CoreWebView2.ExecuteScriptAsync("Splash.finish(1800);");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SplashCover] finish 指令失败: {ex.Message}");
            RemoveSplashCover();
            return false;
        }

        var finished = await Task.WhenAny(_splashCoverFinishedTcs.Task, Task.Delay(finishedTimeout))
            == _splashCoverFinishedTcs.Task;
        RemoveSplashCover();
        return finished;
    }
}
