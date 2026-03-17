using XiaokeerCms.Models;

namespace XiaokeerCms.Services;

/// <summary>
/// 文件存储服务接口，负责文件的移动、路径解析和删除操作
/// 所有文件都被移动到统一的存储目录（%USERPROFILE%\.xiaokeer_cms\storage）
/// </summary>
public interface IFileStorageService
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
    string MoveToStorage(string sourcePath, Guid contentId, FileCategory category, string extension);

    /// <summary>
    /// 将存储相对路径解析为绝对路径
    /// </summary>
    /// <param name="relativeStoragePath">存储相对路径（如 document/{uuid}.pdf）</param>
    /// <returns>文件的绝对路径</returns>
    string GetAbsolutePath(string relativeStoragePath);

    /// <summary>
    /// 从存储中删除文件
    /// </summary>
    /// <param name="relativeStoragePath">要删除文件的存储相对路径</param>
    void DeleteFromStorage(string relativeStoragePath);
}
