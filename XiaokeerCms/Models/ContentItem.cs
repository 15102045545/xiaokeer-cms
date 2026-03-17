namespace XiaokeerCms.Models;

/// <summary>
/// 内容项实体类，表示已托管到 CMS 系统中的一个文件记录
/// </summary>
public class ContentItem
{
    /// <summary>
    /// 内容项的唯一标识符（UUID）
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// 原始文件名（导入前的文件名）
    /// </summary>
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>
    /// 文件扩展名（如 .pdf、.mp4）
    /// </summary>
    public string FileExtension { get; set; } = string.Empty;

    /// <summary>
    /// 文件分类（视频、音频、图片、文档、其他）
    /// </summary>
    public FileCategory FileCategory { get; set; }

    /// <summary>
    /// 存储相对路径（相对于存储根目录的路径，如 document/{uuid}.pdf）
    /// 使用正斜杠作为分隔符以支持跨平台
    /// </summary>
    public string StorageRelativePath { get; set; } = string.Empty;

    /// <summary>
    /// 文件大小（字节）
    /// </summary>
    public long FileSize { get; set; }

    /// <summary>
    /// 导入时间（UTC 时间）
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 文件导入前的原始完整路径
    /// </summary>
    public string OriginalPath { get; set; } = string.Empty;

    /// <summary>
    /// 文档栏（只支持英文、数字）
    /// </summary>
    public string DocsSection { get; set; } = "defaultDocsSection";
}
