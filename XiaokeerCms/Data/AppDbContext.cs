using Microsoft.EntityFrameworkCore;
using XiaokeerCms.Models;

namespace XiaokeerCms.Data;

/// <summary>
/// EF Core 数据库上下文，用于访问和操作 CMS 数据库
/// 数据库文件存储在用户目录下的 .xiaokeer_cms/xiaokeer_cms.db
/// </summary>
public class AppDbContext : DbContext
{
    /// <summary>
    /// 内容项集合，用于查询和操作所有托管的内容记录
    /// </summary>
    public DbSet<ContentItem> ContentItems => Set<ContentItem>();

    /// <summary>
    /// 构造函数，通过依赖注入接收数据库配置选项
    /// </summary>
    /// <param name="options">数据库上下文选项配置</param>
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    /// <summary>
    /// 配置数据库模型和表结构
    /// </summary>
    /// <param name="modelBuilder">模型构建器</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ContentItem>(entity =>
        {
            // 配置 Id 为主键
            entity.HasKey(e => e.Id);

            // 配置字符串字段的最大长度和必填约束
            entity.Property(e => e.OriginalFileName).IsRequired().HasMaxLength(500);
            entity.Property(e => e.FileExtension).IsRequired().HasMaxLength(20);
            entity.Property(e => e.StorageRelativePath).IsRequired().HasMaxLength(600);
            entity.Property(e => e.OriginalPath).IsRequired().HasMaxLength(1000);
            entity.Property(e => e.DocsSection).IsRequired().HasMaxLength(200).HasDefaultValue("defaultDocsSection");

            // 将 FileCategory 枚举转换为 int 存储到数据库
            entity.Property(e => e.FileCategory).HasConversion<int>();

            // 创建索引以提高查询性能
            entity.HasIndex(e => e.FileCategory);
            entity.HasIndex(e => e.CreatedAt);
            entity.HasIndex(e => e.OriginalFileName);
        });
    }
}
