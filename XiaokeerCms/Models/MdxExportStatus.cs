namespace XiaokeerCms.Models;

/// <summary>
/// MDX 转储状态枚举，用于表示 Markdown 文件转储为 MDX 文件的状态
/// </summary>
public enum MdxExportStatus
{
    /// <summary>
    /// 不支持 MDX 转储（非 Markdown 文件）
    /// </summary>
    NotSupported = 0,

    /// <summary>
    /// MDX 文件不存在
    /// </summary>
    MdxNotExists = 1,

    /// <summary>
    /// MDX 文件存在但与源文件不同步
    /// </summary>
    MdxOutOfSync = 2,

    /// <summary>
    /// MDX 文件存在且与源文件同步
    /// </summary>
    MdxSynced = 3
}
