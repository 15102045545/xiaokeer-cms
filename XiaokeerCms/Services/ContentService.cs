using System.IO;
using Microsoft.EntityFrameworkCore;
using XiaokeerCms.Data;
using XiaokeerCms.Models;

namespace XiaokeerCms.Services;

/// <summary>
/// 内容服务实现，负责内容的导入、查询和删除操作
/// 所有文件导入操作都会将文件移动到统一存储目录并保存元数据到数据库
/// </summary>
public class ContentService : IContentService
{
    private readonly AppDbContext _dbContext;
    private readonly IFileStorageService _fileStorageService;
    private readonly MarkdownImageProcessor _markdownImageProcessor;

    /// <summary>
    /// 构造函数，通过依赖注入接收数据库上下文、文件存储服务和 Markdown 图片处理器
    /// </summary>
    /// <param name="dbContext">数据库上下文</param>
    /// <param name="fileStorageService">文件存储服务</param>
    /// <param name="markdownImageProcessor">Markdown 图片处理器</param>
    public ContentService(AppDbContext dbContext, IFileStorageService fileStorageService, MarkdownImageProcessor markdownImageProcessor)
    {
        _dbContext = dbContext;
        _fileStorageService = fileStorageService;
        _markdownImageProcessor = markdownImageProcessor;
    }

    /// <summary>
    /// 导入单个文件到 CMS 系统
    /// 文件会被移动到存储目录，元数据会保存到数据库
    /// </summary>
    /// <param name="filePath">要导入的文件路径</param>
    /// <returns>导入后的内容项实体</returns>
    public async Task<ContentItem> ImportFileAsync(string filePath)
    {
        // 检查源文件是否存在
        if (!File.Exists(filePath))
            throw new FileNotFoundException("Source file not found.", filePath);

        var fileInfo = new FileInfo(filePath);
        var extension = fileInfo.Extension.ToLowerInvariant();
        // 只存储纯文件名，不包含后缀
        var originalFileName = Path.GetFileNameWithoutExtension(fileInfo.Name);
        var fileSize = fileInfo.Length;

        // 根据扩展名检测文件分类
        var category = FileCategoryDetector.Detect(extension);
        // 生成新的 UUID 作为内容项 ID
        var contentId = Guid.NewGuid();

        // 将文件移动到存储目录
        var relativePath = _fileStorageService.MoveToStorage(filePath, contentId, category, extension);

        // 如果是 Markdown 文件，处理其中的图片引用
        if (extension == ".md")
        {
            var absoluteMdPath = _fileStorageService.GetAbsolutePath(relativePath);
            await _markdownImageProcessor.ProcessAsync(absoluteMdPath, contentId, category, filePath);
        }

        // 创建内容项实体并保存到数据库
        var item = new ContentItem
        {
            Id = contentId,
            OriginalFileName = originalFileName,
            FileExtension = extension,
            FileCategory = category,
            StorageRelativePath = relativePath,
            FileSize = fileSize,
            CreatedAt = DateTime.UtcNow,
            OriginalPath = filePath,
            DocsSection = "defaultDocsSection"
        };

        _dbContext.ContentItems.Add(item);
        await _dbContext.SaveChangesAsync();

        return item;
    }

    /// <summary>
    /// 导入整个文件夹到 CMS 系统
    /// 文件夹中的所有文件会被递归导入
    /// </summary>
    /// <param name="folderPath">要导入的文件夹路径</param>
    /// <returns>导入的内容项列表</returns>
    public async Task<List<ContentItem>> ImportFolderAsync(string folderPath)
    {
        if (!Directory.Exists(folderPath))
            throw new DirectoryNotFoundException($"Folder not found: {folderPath}");

        // 递归获取文件夹中的所有文件
        var files = Directory.GetFiles(folderPath, "*", SearchOption.AllDirectories);
        var imported = new List<ContentItem>();

        foreach (var file in files)
        {
            var item = await ImportFileAsync(file);
            imported.Add(item);
        }

        return imported;
    }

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
    public async Task<List<ContentItem>> GetContentItemsAsync(
        string? searchFileName = null,
        FileCategory? category = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? fileExtension = null,
        string? docsSection = null)
    {
        var query = _dbContext.ContentItems.AsQueryable();

        // 文件名模糊搜索
        if (!string.IsNullOrWhiteSpace(searchFileName))
        {
            query = query.Where(c => c.OriginalFileName.Contains(searchFileName));
        }

        // 按分类筛选
        if (category.HasValue)
        {
            query = query.Where(c => c.FileCategory == category.Value);
        }

        // 按起始日期筛选
        if (fromDate.HasValue)
        {
            query = query.Where(c => c.CreatedAt >= fromDate.Value);
        }

        // 按结束日期筛选
        if (toDate.HasValue)
        {
            query = query.Where(c => c.CreatedAt <= toDate.Value);
        }

        // 按文件扩展名筛选
        if (!string.IsNullOrWhiteSpace(fileExtension))
        {
            query = query.Where(c => c.FileExtension == fileExtension);
        }

        // 按文档栏筛选
        if (!string.IsNullOrWhiteSpace(docsSection))
        {
            query = query.Where(c => c.DocsSection == docsSection);
        }

        // 按导入时间降序排序
        return await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
    }

    /// <summary>
    /// 根据内容项 ID 获取内容详情
    /// </summary>
    /// <param name="id">内容项的唯一标识符</param>
    /// <returns>内容项实体，如果不存在则返回 null</returns>
    public async Task<ContentItem?> GetByIdAsync(Guid id)
    {
        return await _dbContext.ContentItems.FindAsync(id);
    }

    /// <summary>
    /// 删除指定的内容项
    /// 会同时删除数据库记录和存储的文件
    /// </summary>
    /// <param name="id">要删除的内容项 ID</param>
    /// <returns>删除成功返回 true，内容项不存在返回 false</returns>
    public async Task<bool> DeleteAsync(Guid id)
    {
        var item = await _dbContext.ContentItems.FindAsync(id);
        if (item is null) return false;

        // 先删除存储的文件
        _fileStorageService.DeleteFromStorage(item.StorageRelativePath);

        // 如果是 Markdown 文件，同时删除对应的 _img 图片文件夹
        if (item.FileExtension == ".md")
        {
            var imgFolderRelativePath = Helpers.PathHelper.GetMarkdownImageFolderRelativePath(item.Id, item.FileCategory);
            var imgFolderAbsolutePath = Helpers.PathHelper.ResolveAbsoluteStoragePath(imgFolderRelativePath);
            if (Directory.Exists(imgFolderAbsolutePath))
            {
                Directory.Delete(imgFolderAbsolutePath, recursive: true);
            }
        }

        // 再删除数据库记录
        _dbContext.ContentItems.Remove(item);
        await _dbContext.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// 重命名指定的内容项
    /// 只修改数据库中的原始文件名，不修改存储的文件
    /// </summary>
    /// <param name="id">要重命名的内容项 ID</param>
    /// <param name="newName">新的文件名（不包含扩展名）</param>
    /// <returns>重命名成功返回 true，内容项不存在返回 false</returns>
    public async Task<bool> RenameAsync(Guid id, string newName)
    {
        var item = await _dbContext.ContentItems.FindAsync(id);
        if (item is null) return false;

        // 更新原始文件名
        item.OriginalFileName = newName;
        await _dbContext.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// 获取所有去重的文档栏列表
    /// 在数据库层面完成去重操作
    /// </summary>
    /// <returns>去重后的文档栏名称列表，按名称排序</returns>
    public async Task<List<string>> GetDistinctDocsSectionListAsync()
    {
        // 在数据库层面完成去重和排序
        var docsSections = await _dbContext.ContentItems
            .Select(c => c.DocsSection)
            .Distinct()
            .OrderBy(ds => ds)
            .ToListAsync();
        return docsSections;
    }

    /// <summary>
    /// 更新指定内容项的文档栏
    /// </summary>
    /// <param name="id">要更新的内容项 ID</param>
    /// <param name="newDocsSection">新的文档栏名称</param>
    /// <returns>更新成功返回 true，内容项不存在返回 false</returns>
    public async Task<bool> UpdateDocsSectionAsync(Guid id, string newDocsSection)
    {
        var item = await _dbContext.ContentItems.FindAsync(id);
        if (item is null) return false;

        // 更新文档栏
        item.DocsSection = newDocsSection;
        await _dbContext.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// 还原指定的内容项到目标路径
    /// 会将存储的文件移动到目标路径，并删除数据库记录
    /// </summary>
    /// <param name="id">要还原的内容项 ID</param>
    /// <param name="targetPath">目标还原路径</param>
    /// <returns>还原成功返回 true，内容项不存在返回 false</returns>
    public async Task<bool> RestoreAsync(Guid id, string targetPath)
    {
        var item = await _dbContext.ContentItems.FindAsync(id);
        if (item is null) return false;

        // 确保目标路径存在
        Directory.CreateDirectory(targetPath);

        // 获取存储文件的绝对路径
        var sourceFilePath = _fileStorageService.GetAbsolutePath(item.StorageRelativePath);

        // 检查源文件是否存在
        if (!File.Exists(sourceFilePath))
        {
            throw new FileNotFoundException("托管文件不存在，无法还原。", sourceFilePath);
        }

        // 根据文件类型执行不同的还原逻辑
        if (item.FileExtension == ".md")
        {
            // MD文件还原：创建文件夹，移动MD文件和图片文件夹
            RestoreMarkdownFile(item, sourceFilePath, targetPath);
        }
        else
        {
            // 单文件还原：直接移动到目标路径
            RestoreSingleFile(item, sourceFilePath, targetPath);
        }

        // 删除数据库记录
        _dbContext.ContentItems.Remove(item);
        await _dbContext.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// 还原单个文件到目标路径
    /// </summary>
    /// <param name="item">内容项实体</param>
    /// <param name="sourceFilePath">源文件绝对路径</param>
    /// <param name="targetPath">目标还原路径</param>
    private void RestoreSingleFile(ContentItem item, string sourceFilePath, string targetPath)
    {
        // 构建目标文件路径（拼接后缀）
        var targetFilePath = Path.Combine(targetPath, item.OriginalFileName + item.FileExtension);

        // 处理同名冲突
        targetFilePath = GetAvailableFilePath(targetFilePath);

        // 移动文件
        File.Move(sourceFilePath, targetFilePath);
    }

    /// <summary>
    /// 还原Markdown文件及其图片资源到目标路径
    /// </summary>
    /// <param name="item">内容项实体</param>
    /// <param name="sourceFilePath">源文件绝对路径</param>
    /// <param name="targetPath">目标还原路径</param>
    private void RestoreMarkdownFile(ContentItem item, string sourceFilePath, string targetPath)
    {
        // OriginalFileName 已不含后缀，直接使用
        var fileNameWithoutExt = item.OriginalFileName;

        // 创建目标文件夹路径
        var targetFolderPath = Path.Combine(targetPath, fileNameWithoutExt);

        // 处理同名文件夹冲突
        targetFolderPath = GetAvailableDirectoryPath(targetFolderPath);

        // 创建目标文件夹
        Directory.CreateDirectory(targetFolderPath);

        // 移动MD文件到目标文件夹（拼接后缀）
        var targetMdFilePath = Path.Combine(targetFolderPath, item.OriginalFileName + item.FileExtension);
        File.Move(sourceFilePath, targetMdFilePath);

        // 检查并移动图片文件夹
        var imgFolderRelativePath = Helpers.PathHelper.GetMarkdownImageFolderRelativePath(item.Id, item.FileCategory);
        var imgFolderAbsolutePath = Helpers.PathHelper.ResolveAbsoluteStoragePath(imgFolderRelativePath);

        if (Directory.Exists(imgFolderAbsolutePath))
        {
            var targetImgFolderPath = Path.Combine(targetFolderPath, item.Id + "_img");

            // 移动图片文件夹
            Directory.Move(imgFolderAbsolutePath, targetImgFolderPath);
        }
    }

    /// <summary>
    /// 获取可用的目标文件路径（自动处理重名）
    /// 如果目标文件已存在，自动添加数字后缀
    /// </summary>
    /// <param name="targetPath">目标文件路径</param>
    /// <returns>可用的文件路径</returns>
    private static string GetAvailableFilePath(string targetPath)
    {
        if (!File.Exists(targetPath)) return targetPath;

        var directory = Path.GetDirectoryName(targetPath)!;
        var fileNameWithoutExt = Path.GetFileNameWithoutExtension(targetPath);
        var extension = Path.GetExtension(targetPath);

        int counter = 1;
        string newPath;
        do
        {
            newPath = Path.Combine(directory, $"{fileNameWithoutExt} ({counter}){extension}");
            counter++;
        } while (File.Exists(newPath));

        return newPath;
    }

    /// <summary>
    /// 获取可用的目标文件夹路径（自动处理重名）
    /// 如果目标文件夹已存在，自动添加数字后缀
    /// </summary>
    /// <param name="targetPath">目标文件夹路径</param>
    /// <returns>可用的文件夹路径</returns>
    private static string GetAvailableDirectoryPath(string targetPath)
    {
        if (!Directory.Exists(targetPath)) return targetPath;

        int counter = 1;
        string newPath;
        do
        {
            newPath = $"{targetPath} ({counter})";
            counter++;
        } while (Directory.Exists(newPath));

        return newPath;
    }
}
