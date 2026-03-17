namespace XiaokeerCms.Models;

/// <summary>
/// 文件分类枚举，用于将托管文件按类型分类存储和管理
/// </summary>
public enum FileCategory
{
    /// <summary>
    /// 视频文件（如 .mp4、.avi、.mkv）
    /// </summary>
    Video = 0,

    /// <summary>
    /// 音频文件（如 .mp3、.wav、.flac）
    /// </summary>
    Audio = 1,

    /// <summary>
    /// 图片文件（如 .jpg、.png、.gif）
    /// </summary>
    Image = 2,

    /// <summary>
    /// 文档文件（如 .pdf、.docx、.txt）
    /// </summary>
    Document = 3,

    /// <summary>
    /// 其他类型文件
    /// </summary>
    Other = 4
}
