using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using XiaokeerCms.Api;
using XiaokeerCms.Data;
using XiaokeerCms.Helpers;
using XiaokeerCms.Services;
using XiaokeerCms.ViewModels;
using XiaokeerCms.Views;

namespace XiaokeerCms.Hosting;

/// <summary>
/// 应用主机构建器，负责配置和创建整个应用程序
/// 将 WPF 和 ASP.NET Core 托管在同一个进程中，共享 DI 容器
/// </summary>
public static class AppHostBuilder
{
    /// <summary>
    /// 创建并配置 WebApplication 实例
    /// 包含 Kestrel 服务器配置、EF Core、服务注册和 API 路由映射
    /// </summary>
    /// <returns>配置完成的 WebApplication 实例</returns>
    public static WebApplication CreateApp()
    {
        var builder = WebApplication.CreateBuilder();

        // 配置 Kestrel 服务器：仅监听 localhost
        // 端口 15080，仅本机可访问
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.ListenLocalhost(15080);
        });

        // 配置日志记录：只记录 Warning 级别及以上
        builder.Logging.SetMinimumLevel(LogLevel.Warning);

        // 配置 EF Core + SQLite
        var dbPath = PathHelper.GetDatabasePath();
        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite($"Data Source={dbPath}"));

        // 注册应用服务
        // IFileStorageService 注册为单例（无状态服务）
        builder.Services.AddSingleton<IFileStorageService, FileStorageService>();
        // IContentService 注册为作用域服务（使用 DbContext）
        builder.Services.AddScoped<IContentService, ContentService>();
        // MarkdownImageProcessor 注册为瞬态服务（处理 Markdown 文件中的图片引用）
        builder.Services.AddTransient<MarkdownImageProcessor>();
        // MarkdownHtmlConverter 注册为单例（无状态，将 Markdown 转换为 HTML 页面）
        builder.Services.AddSingleton<MarkdownHtmlConverter>();
        // 注册 HttpClientFactory（用于下载网络图片）
        builder.Services.AddHttpClient();

        // 注册 WPF 视图和视图模型
        // MainViewModel 注册为单例，保持状态
        builder.Services.AddSingleton<MainViewModel>();
        // MainWindow 注册为瞬态，每次解析创建新实例
        builder.Services.AddTransient<MainWindow>();

        var app = builder.Build();

        // 启动时确保数据库已创建
        // 使用 EnsureCreated() 而非迁移，适合简单场景
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.EnsureCreated();
        }

        // 映射 API 端点
        ContentEndpoints.Map(app);

        return app;
    }
}
