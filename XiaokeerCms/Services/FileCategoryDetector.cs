using XiaokeerCms.Models;

namespace XiaokeerCms.Services;

/// <summary>
/// 文件分类检测器，根据文件扩展名识别文件类型
/// </summary>
public static class FileCategoryDetector
{
    /// <summary>
    /// 视频文件扩展名集合（不区分大小写）
    /// </summary>
    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm", ".m4v", ".mpg", ".mpeg", ".ts" };

    /// <summary>
    /// 音频文件扩展名集合（不区分大小写）
    /// </summary>
    private static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".mp3", ".wav", ".flac", ".aac", ".ogg", ".wma", ".m4a", ".opus", ".ape" };

    /// <summary>
    /// 图片文件扩展名集合（不区分大小写）
    /// </summary>
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".svg", ".webp", ".tiff", ".tif", ".ico", ".raw" };

    /// <summary>
    /// 文档文件扩展名集合（不区分大小写）
    /// </summary>
    private static readonly HashSet<string> DocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".md",
          ".csv", ".rtf", ".odt", ".ods", ".odp", ".html", ".htm", ".json", ".xml", ".epub" };

    /// <summary>
    /// 根据文件扩展名检测文件分类
    /// </summary>
    /// <param name="extension">文件扩展名（如 .pdf、.mp4），需要包含点号</param>
    /// <returns>对应的文件分类，如果无法识别则返回 Other</returns>
    public static FileCategory Detect(string extension)
    {
        if (VideoExtensions.Contains(extension)) return FileCategory.Video;
        if (AudioExtensions.Contains(extension)) return FileCategory.Audio;
        if (ImageExtensions.Contains(extension)) return FileCategory.Image;
        if (DocumentExtensions.Contains(extension)) return FileCategory.Document;
        return FileCategory.Other;
    }

    /// <summary>
    /// 获取所有已定义的文件扩展名列表，热门扩展名排在前面
    /// 用于扩展名筛选下拉列表
    /// </summary>
    /// <returns>按热门程度排序的扩展名列表</returns>
    public static IReadOnlyList<string> GetAllExtensions()
    {
        // 热门扩展名优先排列，方便用户快速选择
        var popular = new[] { ".md", ".txt", ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
                              ".jpg", ".jpeg", ".png", ".mp4", ".mp3" };
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>();

        // 先添加热门扩展名
        foreach (var ext in popular)
        {
            if (seen.Add(ext)) result.Add(ext);
        }

        // 再添加其余扩展名（按分类顺序：视频、音频、图片、文档）
        foreach (var ext in VideoExtensions.Concat(AudioExtensions).Concat(ImageExtensions).Concat(DocumentExtensions))
        {
            if (seen.Add(ext)) result.Add(ext);
        }

        return result;
    }
}
