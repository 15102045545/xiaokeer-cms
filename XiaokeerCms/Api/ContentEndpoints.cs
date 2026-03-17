using System.IO;
using System.IO.Compression;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using XiaokeerCms.Helpers;
using XiaokeerCms.Models;
using XiaokeerCms.Services;

namespace XiaokeerCms.Api;

/// <summary>
/// 内容 API 端点定义，使用 ASP.NET Core Minimal APIs 提供内容访问接口
/// 所有接口都是只读的，不提供内容修改功能
/// </summary>
public static class ContentEndpoints
{
    /// <summary>
    /// 映射所有内容 API 路由
    /// </summary>
    /// <param name="app">Web 应用实例</param>
    public static void Map(WebApplication app)
    {
        // 创建 /api/contents 路由组
        var apiContents = "/api/contents";
        var group = app.MapGroup(apiContents);

        // GET /api/contents?search=xxx&category=Video&from=2024-01-01&to=2024-12-31&extension=.md
        // 获取内容列表，支持按文件名搜索、分类筛选、日期范围过滤、扩展名筛选
        group.MapGet("/", async (
            IContentService contentService,
            string? search,
            FileCategory? category,
            DateTime? from,
            DateTime? to,
            string? extension) =>
        {
            var items = await contentService.GetContentItemsAsync(search, category, from, to, extension);
            // 返回内容项列表，转换为匿名对象以避免暴露内部字段
            return Results.Ok(items.Select(i => new
            {
                i.Id,
                i.OriginalFileName,
                i.FileExtension,
                FileCategory = i.FileCategory.ToString(),
                i.FileSize,
                i.CreatedAt,
                i.DocsSection
            }));
        });

        // GET /api/contents/{id}
        // 根据 ID 获取单个内容项的详细信息
        group.MapGet("/{id:guid}", async (Guid id, IContentService contentService) =>
        {
            var item = await contentService.GetByIdAsync(id);
            return item is null
                ? Results.NotFound()
                : Results.Ok(new
                {
                    item.Id,
                    item.OriginalFileName,
                    item.FileExtension,
                    FileCategory = item.FileCategory.ToString(),
                    item.FileSize,
                    item.CreatedAt,
                    item.OriginalPath,
                    item.DocsSection
                });
        });

        // GET /api/contents/{id}/download
        // 下载指定内容项对应的文件
        // 对于 Markdown 文件，如果存在关联的 _img 图片文件夹，则打包为 ZIP 返回
        group.MapGet("/{id:guid}/download", async (Guid id, IContentService contentService, IFileStorageService fileService) =>
        {
            var item = await contentService.GetByIdAsync(id);
            if (item is null) return Results.NotFound();

            var absolutePath = fileService.GetAbsolutePath(item.StorageRelativePath);
            if (!File.Exists(absolutePath)) return Results.NotFound("File missing from storage.");

            // 如果是 Markdown 文件，检查是否存在关联的 _img 文件夹
            if (item.FileExtension == ".md")
            {
                var imgFolderRelativePath = PathHelper.GetMarkdownImageFolderRelativePath(item.Id, item.FileCategory);
                var imgFolderAbsolutePath = PathHelper.ResolveAbsoluteStoragePath(imgFolderRelativePath);

                if (Directory.Exists(imgFolderAbsolutePath) && Directory.GetFiles(imgFolderAbsolutePath).Length > 0)
                {
                    // 将 md 文件和 _img 文件夹打包为 ZIP 返回
                    return await CreateMarkdownZipResult(item, absolutePath, imgFolderAbsolutePath);
                }
            }

            // 非 Markdown 文件或无关联图片时，直接返回原文件
            var contentType = GetContentType(item.FileExtension);
            return Results.File(absolutePath, contentType, item.OriginalFileName + item.FileExtension);
        });

        // GET /api/contents/{id}/html
        // 将 Markdown 文件转换为 HTML 页面返回
        // 包含正文渲染、右侧目录导航、代码语法高亮
        group.MapGet("/{id:guid}/html", async (Guid id, IContentService contentService,
            IFileStorageService fileService, MarkdownHtmlConverter converter) =>
        {
            // 查询内容项
            var item = await contentService.GetByIdAsync(id);
            if (item is null) return Results.NotFound();

            // 校验是否为 Markdown 文件
            if (item.FileExtension != ".md")
                return Results.BadRequest("此文件不是 Markdown 文件，无法转换为 HTML。");

            // 检查存储文件是否存在
            var absolutePath = fileService.GetAbsolutePath(item.StorageRelativePath);
            if (!File.Exists(absolutePath)) return Results.NotFound("File missing from storage.");

            // 读取 Markdown 内容
            var mdContent = await File.ReadAllTextAsync(absolutePath);

            // 获取 _img 文件夹绝对路径，将图片转为 base64 data URI 内嵌到 Markdown 中
            var imgFolderRelativePath = PathHelper.GetMarkdownImageFolderRelativePath(item.Id, item.FileCategory);
            var imgFolderAbsolutePath = PathHelper.ResolveAbsoluteStoragePath(imgFolderRelativePath);

            // 如果 _img 文件夹存在，遍历图片并替换为 base64 内嵌形式
            if (Directory.Exists(imgFolderAbsolutePath))
            {
                foreach (var imgFile in Directory.GetFiles(imgFolderAbsolutePath))
                {
                    var imgFileName = Path.GetFileName(imgFile);
                    var imgBytes = await File.ReadAllBytesAsync(imgFile);
                    var base64 = Convert.ToBase64String(imgBytes);
                    var mimeType = GetContentType(Path.GetExtension(imgFile));
                    var dataUri = $"data:{mimeType};base64,{base64}";

                    // 将 Markdown 中的相对路径引用替换为 base64 data URI
                    mdContent = mdContent.Replace($"./{item.Id}_img/{imgFileName}", dataUri);
                }
            }

            // 转换为完整的 HTML 页面
            var html = converter.ConvertToHtml(mdContent, item.OriginalFileName);
            return Results.Content(html, "text/html");
        });

        // GET /api/contents/{id}/images/{filename}
        // 获取 Markdown 文件关联的单张图片，供 HTML 页面内引用
        group.MapGet("/{id:guid}/images/{filename}", async (Guid id, string filename,
            IContentService contentService, IFileStorageService fileService) =>
        {
            // 查询内容项并校验
            var item = await contentService.GetByIdAsync(id);
            if (item is null) return Results.NotFound();
            if (item.FileExtension != ".md") return Results.BadRequest("Not a markdown file.");

            // 拼接图片文件路径
            var imgRelativePath = $"{PathHelper.GetMarkdownImageFolderRelativePath(item.Id, item.FileCategory)}/{filename}";
            var imgAbsolutePath = PathHelper.ResolveAbsoluteStoragePath(imgRelativePath);

            if (!File.Exists(imgAbsolutePath)) return Results.NotFound("Image not found.");

            // 根据扩展名确定 MIME 类型并返回图片
            var ext = Path.GetExtension(filename);
            var contentType = GetContentType(ext);
            return Results.File(imgAbsolutePath, contentType);
        });
    }

    /// <summary>
    /// 将 Markdown 文件和关联的 _img 文件夹打包为 ZIP 流返回
    /// ZIP 内部使用原始文件名（而非 UUID）以便用户识别
    /// </summary>
    /// <param name="item">内容项实体</param>
    /// <param name="mdAbsolutePath">md 文件的绝对路径</param>
    /// <param name="imgFolderAbsolutePath">_img 文件夹的绝对路径</param>
    /// <returns>包含 ZIP 文件的 HTTP 结果</returns>
    private static async Task<IResult> CreateMarkdownZipResult(ContentItem item, string mdAbsolutePath, string imgFolderAbsolutePath)
    {
        // OriginalFileName 已不含后缀，直接使用
        var baseName = item.OriginalFileName;
        var imgFolderName = $"{baseName}_img";
        var zipFileName = $"{baseName}.zip";

        // 读取 md 文件内容，将内部的 contentId_img 路径替换为用户友好的文件夹名
        var mdContent = await File.ReadAllTextAsync(mdAbsolutePath);
        var userFriendlyContent = mdContent.Replace($"./{item.Id}_img/", $"./{imgFolderName}/");

        var memoryStream = new MemoryStream();
        using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            // 添加 md 文件（使用替换后的内容，拼接后缀）
            var mdEntry = archive.CreateEntry(item.OriginalFileName + item.FileExtension, CompressionLevel.Optimal);
            using (var entryStream = mdEntry.Open())
            using (var writer = new StreamWriter(entryStream))
            {
                await writer.WriteAsync(userFriendlyContent);
            }

            // 添加 _img 文件夹中的所有图片
            var imageFiles = Directory.GetFiles(imgFolderAbsolutePath);
            foreach (var imageFile in imageFiles)
            {
                var imageFileName = Path.GetFileName(imageFile);
                var entryPath = $"{imgFolderName}/{imageFileName}";
                archive.CreateEntryFromFile(imageFile, entryPath, CompressionLevel.Optimal);
            }
        }

        memoryStream.Position = 0;
        return Results.File(memoryStream, "application/zip", zipFileName);
    }

    /// <summary>
    /// 根据文件扩展名获取 MIME 内容类型
    /// 用于 HTTP 文件下载时设置正确的 Content-Type 头
    /// </summary>
    /// <param name="extension">文件扩展名（包含点号）</param>
    /// <returns>MIME 内容类型字符串</returns>
    private static string GetContentType(string extension) => extension.ToLower() switch
    {
        // 视频类型
        ".mp4" => "video/mp4",
        ".avi" => "video/x-msvideo",
        ".mkv" => "video/x-matroska",
        ".mov" => "video/quicktime",
        // 音频类型
        ".mp3" => "audio/mpeg",
        ".wav" => "audio/wav",
        ".flac" => "audio/flac",
        ".aac" => "audio/aac",
        ".ogg" => "audio/ogg",
        // 文档类型
        ".pdf" => "application/pdf",
        ".doc" => "application/msword",
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ".xls" => "application/vnd.ms-excel",
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ".ppt" => "application/vnd.ms-powerpoint",
        ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        // 图片类型
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".svg" => "image/svg+xml",
        // 文本类型
        ".txt" => "text/plain",
        ".html" or ".htm" => "text/html",
        ".json" => "application/json",
        ".xml" => "application/xml",
        // 压缩类型
        ".zip" => "application/zip",
        ".rar" => "application/x-rar-compressed",
        // 默认二进制流类型
        _ => "application/octet-stream"
    };
}
