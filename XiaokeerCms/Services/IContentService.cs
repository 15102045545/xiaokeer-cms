using XiaokeerCms.Models;

namespace XiaokeerCms.Services;

/// <summary>
/// 内容服务接口，负责内容的导入、查询和删除操作
/// 所有文件导入操作都会将文件移动到统一存储目录并保存元数据到数据库
/// </summary>
public interface IContentService
{
    /// <summary>
    /// 导入单个文件到 CMS 系统
    /// 文件会被移动到存储目录，元数据会保存到数据库
    /// </summary>
    /// <param name="filePath">要导入的文件路径</param>
    /// <returns>导入后的内容项实体</returns>
    Task<ContentItem> ImportFileAsync(string filePath);

    /// <summary>
    /// 导入整个文件夹到 CMS 系统
    /// 文件夹中的所有文件会被递归导入
    /// </summary>
    /// <param name="folderPath">要导入的文件夹路径</param>
    /// <returns>导入的内容项列表</returns>
    Task<List<ContentItem>> ImportFolderAsync(string folderPath);

    /// <summary>
    /// 获取内容项列表，支持多种筛选条件
    /// </summary>
    /// <param name="searchFileName">文件名搜索关键词（模糊匹配）</param>
    /// <param name="category">文件分类筛选</param>
    /// <param name="fromDate">起始日期（包含）</param>
    /// <param name="toDate">结束日期（包含）</param>
    /// <param name="fileExtension">文件扩展名筛选（如 .md、.pdf）</param>
    /// <param name="docsSection">文档栏筛选</param>
    /// <returns>符合条件的内容项列表，按导入时间降序排列</returns>
    Task<List<ContentItem>> GetContentItemsAsync(
        string? searchFileName = null,
        FileCategory? category = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? fileExtension = null,
        string? docsSection = null);

    /// <summary>
    /// 根据内容项 ID 获取内容详情
    /// </summary>
    /// <param name="id">内容项的唯一标识符</param>
    /// <returns>内容项实体，如果不存在则返回 null</returns>
    Task<ContentItem?> GetByIdAsync(Guid id);

    /// <summary>
    /// 删除指定的内容项
    /// 会同时删除数据库记录和存储的文件
    /// </summary>
    /// <param name="id">要删除的内容项 ID</param>
    /// <returns>删除成功返回 true，内容项不存在返回 false</returns>
    Task<bool> DeleteAsync(Guid id);

    /// <summary>
    /// 重命名指定的内容项
    /// 只修改数据库中的原始文件名，不修改存储的文件
    /// </summary>
    /// <param name="id">要重命名的内容项 ID</param>
    /// <param name="newName">新的文件名（包含扩展名）</param>
    /// <returns>重命名成功返回 true，内容项不存在返回 false</returns>
    Task<bool> RenameAsync(Guid id, string newName);

    /// <summary>
    /// 获取所有去重的文档栏列表
    /// 在数据库层面完成去重操作
    /// </summary>
    /// <returns>去重后的文档栏名称列表</returns>
    Task<List<string>> GetDistinctDocsSectionListAsync();

    /// <summary>
    /// 更新指定内容项的文档栏
    /// </summary>
    /// <param name="id">要更新的内容项 ID</param>
    /// <param name="newDocsSection">新的文档栏名称（只允许英文、数字）</param>
    /// <returns>更新成功返回 true，内容项不存在返回 false</returns>
    Task<bool> UpdateDocsSectionAsync(Guid id, string newDocsSection);

    /// <summary>
    /// 还原指定的内容项到目标路径
    /// 会将存储的文件移动到目标路径，并删除数据库记录
    /// </summary>
    /// <param name="id">要还原的内容项 ID</param>
    /// <param name="targetPath">目标还原路径</param>
    /// <returns>还原成功返回 true，内容项不存在返回 false</returns>
    Task<bool> RestoreAsync(Guid id, string targetPath);
}
