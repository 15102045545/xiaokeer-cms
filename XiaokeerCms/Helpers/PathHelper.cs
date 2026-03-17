using System.IO;
using XiaokeerCms.Models;

namespace XiaokeerCms.Helpers;

/// <summary>
/// 路径辅助工具类，负责管理所有应用相关的路径
/// 所有数据存储在用户目录下的 .xiaokeer_cms 文件夹中
/// </summary>
public static class PathHelper
{
    /// <summary>
    /// 应用数据基础路径：%USERPROFILE%\.xiaokeer_cms
    /// </summary>
    private static readonly string BasePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".xiaokeer_cms");

    /// <summary>
    /// 获取应用数据基础路径
    /// </summary>
    /// <returns>基础路径</returns>
    public static string GetBasePath() => BasePath;

    /// <summary>
    /// 获取文件存储根目录路径
    /// </summary>
    /// <returns>存储目录路径</returns>
    public static string GetStoragePath() => Path.Combine(BasePath, "storage");

    /// <summary>
    /// 获取数据库文件路径
    /// </summary>
    /// <returns>数据库文件完整路径</returns>
    public static string GetDatabasePath() => Path.Combine(BasePath, "xiaokeer_cms.db");

    /// <summary>
    /// 根据文件分类获取对应的文件夹名称
    /// </summary>
    /// <param name="category">文件分类</param>
    /// <returns>文件夹名称（小写）</returns>
    public static string GetCategoryFolder(FileCategory category) =>
        category.ToString().ToLowerInvariant();

    /// <summary>
    /// 确保所有必需的目录都存在
    /// 如果目录不存在则创建
    /// </summary>
    public static void EnsureDirectoriesExist()
    {
        // 创建存储根目录
        Directory.CreateDirectory(GetStoragePath());
        // 为每个分类创建子目录
        foreach (var cat in Enum.GetValues<FileCategory>())
        {
            Directory.CreateDirectory(Path.Combine(GetStoragePath(), GetCategoryFolder(cat)));
        }
    }

    /// <summary>
    /// 获取 Markdown 文件对应的图片文件夹相对路径
    /// 例如: document/{contentId}_img
    /// </summary>
    /// <param name="contentId">内容项 ID</param>
    /// <param name="category">文件分类</param>
    /// <returns>图片文件夹的存储相对路径</returns>
    public static string GetMarkdownImageFolderRelativePath(Guid contentId, FileCategory category)
    {
        var categoryFolder = GetCategoryFolder(category);
        return $"{categoryFolder}/{contentId}_img";
    }

    /// <summary>
    /// 获取 Markdown 文件创建目录路径
    /// 用于"创建 md 文件"工具功能的输出目录
    /// </summary>
    /// <returns>Markdown 创建目录的绝对路径</returns>
    public static string GetMarkdownCreatePath() => Path.Combine(BasePath, "collocation_create_md");

    /// <summary>
    /// 获取根据图片文件夹创建MD的目录路径
    /// 用于"根据ImgDir创建MD"工具功能的输出目录
    /// </summary>
    /// <returns>创建MD目录的绝对路径</returns>
    public static string GetCreateMdByImgsDirPath() => Path.Combine(BasePath, "tool_CreateMdByImgsDir");

    /// <summary>
    /// 将存储相对路径解析为绝对路径
    /// 处理跨平台的路径分隔符问题
    /// </summary>
    /// <param name="relativePath">相对路径，使用正斜杠分隔</param>
    /// <returns>绝对路径，使用当前系统的路径分隔符</returns>
    public static string ResolveAbsoluteStoragePath(string relativePath) =>
        Path.Combine(GetStoragePath(), relativePath.Replace('/', Path.DirectorySeparatorChar));
}
