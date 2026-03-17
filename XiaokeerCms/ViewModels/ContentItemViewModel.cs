using CommunityToolkit.Mvvm.ComponentModel;
using XiaokeerCms.Models;
using System.Windows.Media;

namespace XiaokeerCms.ViewModels;

/// <summary>
/// 内容项视图模型，用于在 UI 中展示内容项信息
/// 这是一个只读包装类，将 ContentItem 实体转换为适合绑定的视图模型
/// </summary>
public class ContentItemViewModel 
// public class ContentItemViewModel : ObservableObject
{
    private readonly ContentItem _model;

    /// <summary>
    /// 构造函数，基于内容项实体创建视图模型
    /// </summary>
    /// <param name="model">内容项实体</param>
    /// <param name="isFileIntact">托管文件是否存在（完整性状态）</param>
    /// <param name="mdxExportStatus">MDX 转储状态</param>
    public ContentItemViewModel(ContentItem model, bool isFileIntact, MdxExportStatus mdxExportStatus)
    {
        _model = model;
        IsFileIntact = isFileIntact;
        MdxExportStatus = mdxExportStatus;
    }

    /// <summary>
    /// 内容项唯一标识符
    /// </summary>
    public Guid Id => _model.Id;

    /// <summary>
    /// 原始文件名
    /// </summary>
    public string OriginalFileName=> _model.OriginalFileName;
    // {
    //     get => _model.OriginalFileName;
    //     set
    //     {
    //         if (_model.OriginalFileName != value)
    //         {
    //             _model.OriginalFileName = value;
    //             OnPropertyChanged(nameof(OriginalFileName));
    //         }
    //     }
    // }

    /// <summary>
    /// 文件扩展名
    /// </summary>
    public string FileExtension => _model.FileExtension;

    /// <summary>
    /// 文件分类
    /// </summary>
    public FileCategory FileCategory => _model.FileCategory;

    /// <summary>
    /// 文件大小（字节）
    /// </summary>
    public long FileSize => _model.FileSize;

    /// <summary>
    /// 导入时间（UTC）
    /// </summary>
    public DateTime CreatedAt => _model.CreatedAt;

    /// <summary>
    /// 文件导入前的原始路径
    /// </summary>
    public string OriginalPath => _model.OriginalPath;

    /// <summary>
    /// 存储相对路径
    /// </summary>
    public string StorageRelativePath => _model.StorageRelativePath;

    /// <summary>
    /// 文件大小显示格式（如 1.5 MB）
    /// </summary>
    public string FileSizeDisplay => FormatFileSize(_model.FileSize);

    /// <summary>
    /// 导入时间显示格式（本地时间，格式为 yyyy-MM-dd HH:mm）
    /// </summary>
    public string CreatedAtDisplay => _model.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");

    /// <summary>
    /// 文件分类显示名称
    /// </summary>
    public string CategoryDisplay => _model.FileCategory.ToString();

    /// <summary>
    /// 文档栏
    /// </summary>
    public string DocsSection => _model.DocsSection;

    /// <summary>
    /// 托管文件是否存在（完整性状态）
    /// 每次查询时实时检验，不入库
    /// </summary>
    public bool IsFileIntact { get; }

    /// <summary>
    /// 状态显示文本：完整 / 不完整
    /// </summary>
    public string StatusDisplay => IsFileIntact ? "完整" : "不完整";

    /// <summary>
    /// MDX 转储状态
    /// </summary>
    public MdxExportStatus MdxExportStatus { get; }

    /// <summary>
    /// MDX 转储状态显示文本
    /// </summary>
    public string MdxExportStatusDisplay => MdxExportStatus switch
    {
        MdxExportStatus.NotSupported => "不支持MDX",
        MdxExportStatus.MdxNotExists => "MDX不存在",
        MdxExportStatus.MdxOutOfSync => "MDX不同步",
        MdxExportStatus.MdxSynced => "MDX同步",
        _ => ""
    };

    /// <summary>
    /// MDX 转储状态显示颜色
    /// </summary>
    public Brush MdxExportStatusColor => MdxExportStatus switch
    {
        MdxExportStatus.NotSupported => new SolidColorBrush(Color.FromRgb(135, 206, 235)),  // 天蓝色
        MdxExportStatus.MdxNotExists => new SolidColorBrush(Color.FromRgb(255, 152, 0)),   // 橙色
        MdxExportStatus.MdxOutOfSync => new SolidColorBrush(Color.FromRgb(239, 83, 80)),    // 红色
        MdxExportStatus.MdxSynced => new SolidColorBrush(Color.FromRgb(52, 211, 153)),     // 绿色
        _ => Brushes.Transparent
    };

    /// <summary>
    /// 格式化文件大小为人类可读的格式
    /// </summary>
    /// <param name="bytes">文件大小（字节）</param>
    /// <returns>格式化后的文件大小字符串</returns>
    private static string FormatFileSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:F1} KB",
        < 1024L * 1024 * 1024 => $"{bytes / (1024.0 * 1024):F1} MB",
        _ => $"{bytes / (1024.0 * 1024 * 1024):F2} GB"
    };
}
