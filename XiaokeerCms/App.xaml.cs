using System.Windows;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using XiaokeerCms.Helpers;
using XiaokeerCms.Hosting;
using XiaokeerCms.ViewModels;
using XiaokeerCms.Views;

namespace XiaokeerCms;

/// <summary>
/// WPF 应用程序入口类，负责应用生命周期管理
/// 在 WPF 启动时同时启动内嵌的 Kestrel HTTP 服务器
/// </summary>
public partial class App : Application
{
    private WebApplication? _host;

    /// <summary>
    /// 应用启动事件处理
    /// 1. 创建必需的存储目录
    /// 2. 构建并启动 WebApplication（包含 Kestrel 服务器）
    /// 3. 从 DI 容器解析主窗口和视图模型
    /// 4. 显示主窗口
    /// </summary>
    /// <param name="e">启动事件参数</param>
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 确保存储目录存在
        PathHelper.EnsureDirectoriesExist();

        // 构建应用主机
        _host = AppHostBuilder.CreateApp();

        // 启动 HTTP 服务器（Kestrel）
        await _host.StartAsync();

        // 从 DI 容器解析主窗口并绑定 ViewModel
        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.DataContext = _host.Services.GetRequiredService<MainViewModel>();
        mainWindow.Show();
    }

    /// <summary>
    /// 应用退出事件处理
    /// 优雅地停止 WebApplication，释放所有资源
    /// </summary>
    /// <param name="e">退出事件参数</param>
    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            // 设置 5 秒超时，确保服务器能优雅关闭
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await _host.StopAsync(cts.Token);
            await _host.DisposeAsync();
        }

        base.OnExit(e);
    }
}
