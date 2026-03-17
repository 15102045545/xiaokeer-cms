using System.IO;
using XiaokeerCms.Helpers;
using XiaokeerCms.Models;

namespace XiaokeerCms.Services;

/// <summary>
/// 文件存储服务实现，负责文件的移动、路径解析和删除操作
/// 所有文件都存储在 %USERPROFILE%\.xiaokeer_cms\storage 目录下
/// </summary>
public class FileStorageService : IFileStorageService
{
    /// <summary>
    /// 将源文件移动到 CMS 存储目录
    /// 文件会被重命名为 {contentId}{extension} 并移动到对应的分类子目录
    /// </summary>
    /// <param name="sourcePath">源文件的完整路径</param>
    /// <param name="contentId">内容项的唯一标识符，用作存储文件名</param>
    /// <param name="category">文件分类，决定存储在哪个子目录</param>
    /// <param name="extension">文件扩展名（如 .pdf）</param>
    /// <returns>存储相对路径（如 document/{uuid}.pdf）</returns>
    public string MoveToStorage(string sourcePath, Guid contentId, FileCategory category, string extension)
    {
        // 获取分类对应的文件夹名称（如 "video"、"document"）
        var categoryFolder = PathHelper.GetCategoryFolder(category);
        // 使用 UUID 作为文件名，避免命名冲突
        var fileName = $"{contentId}{extension}";
        // 构建相对路径，使用正斜杠以支持跨平台
        var relativePath = $"{categoryFolder}/{fileName}";
        // 解析为绝对路径
        var absolutePath = PathHelper.ResolveAbsoluteStoragePath(relativePath);

        // 移动文件（不允许覆盖）
        File.Move(sourcePath, absolutePath, overwrite: false);

        return relativePath;
    }

    /// <summary>
    /// 将存储相对路径解析为绝对路径
    /// </summary>
    /// <param name="relativeStoragePath">存储相对路径（如 document/{uuid}.pdf）</param>
    /// <returns>文件的绝对路径</returns>
    public string GetAbsolutePath(string relativeStoragePath)
    {
        return PathHelper.ResolveAbsoluteStoragePath(relativeStoragePath);
    }

    /// <summary>
    /// 从存储中删除文件
    /// 如果文件不存在则静默处理
    /// </summary>
    /// <param name="relativeStoragePath">要删除文件的存储相对路径</param>
    public void DeleteFromStorage(string relativeStoragePath)
    {
        var path = GetAbsolutePath(relativeStoragePath);
        if (File.Exists(path))
        {
            // 清除只读属性，避免 UnauthorizedAccessException
            var attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.ReadOnly) != 0)
            {
                File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
            }

            File.Delete(path);
        }
    }
}
