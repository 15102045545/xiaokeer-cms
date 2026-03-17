using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using XiaokeerCms.Helpers;
using XiaokeerCms.Models;

namespace XiaokeerCms.Services;

/// <summary>
/// Markdown 图片处理器，负责解析 Markdown 文件中的图片引用，
/// 提取图片（base64/网络链接/本地路径）并存储到 _img 文件夹，
/// 然后将 Markdown 中的图片引用替换为相对路径
/// </summary>
public class MarkdownImageProcessor
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<MarkdownImageProcessor> _logger;

    // 匹配 Markdown 图片语法: ![alt](url)
    private static readonly Regex MarkdownImageRegex = new(
        @"!\[([^\]]*)\]\(([^)]+)\)",
        RegexOptions.Compiled);

    // 匹配 HTML img 标签: <img src="url" ... />
    private static readonly Regex HtmlImageRegex = new(
        @"<img\s+[^>]*?src\s*=\s*[""']([^""']+)[""'][^>]*/?\s*>",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public MarkdownImageProcessor(IHttpClientFactory httpClientFactory, ILogger<MarkdownImageProcessor> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    /// <summary>
    /// 处理 Markdown 文件中的图片引用
    /// 提取所有图片并存储到 _img 文件夹，重写 Markdown 中的图片路径
    /// </summary>
    /// <param name="mdFilePath">已移动到存储目录的 md 文件绝对路径</param>
    /// <param name="contentId">内容项 ID</param>
    /// <param name="category">文件分类</param>
    /// <param name="originalMdPath">md 文件导入前的原始路径（用于解析相对路径图片）</param>
    public async Task ProcessAsync(string mdFilePath, Guid contentId, FileCategory category, string originalMdPath)
    {
        // 读取 Markdown 文件内容
        var content = await File.ReadAllTextAsync(mdFilePath);

        // 收集所有图片引用（包含匹配文本和图片 URL）
        var imageReferences = ExtractImageReferences(content);

        if (imageReferences.Count == 0)
            return;

        // 创建 _img 文件夹
        var imgFolderRelativePath = PathHelper.GetMarkdownImageFolderRelativePath(contentId, category);
        var imgFolderAbsolutePath = PathHelper.ResolveAbsoluteStoragePath(imgFolderRelativePath);
        Directory.CreateDirectory(imgFolderAbsolutePath);

        // 逐个处理图片引用
        var imageIndex = 0;
        var updatedContent = content;

        foreach (var reference in imageReferences)
        {
            imageIndex++;
            try
            {
                // 根据图片来源类型提取图片数据
                var (imageBytes, extension) = await ExtractImageAsync(reference.Url, originalMdPath);
                if (imageBytes == null)
                {
                    _logger.LogWarning("无法提取图片，保留原始引用: {Url}", TruncateForLog(reference.Url));
                    continue;
                }

                // 保存图片到 _img 文件夹
                var imageFileName = $"img_{imageIndex}{extension}";
                var imageAbsolutePath = Path.Combine(imgFolderAbsolutePath, imageFileName);
                await File.WriteAllBytesAsync(imageAbsolutePath, imageBytes);

                // 替换 Markdown 中的图片引用为相对路径
                var newImagePath = $"./{contentId}_img/{imageFileName}";
                updatedContent = ReplaceImageReference(updatedContent, reference, newImagePath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "处理图片失败，保留原始引用: {Url}", TruncateForLog(reference.Url));
            }
        }

        // 将更新后的 Markdown 内容写回文件
        await File.WriteAllTextAsync(mdFilePath, updatedContent);
    }

    /// <summary>
    /// 从 Markdown 内容中提取所有图片引用
    /// 支持 Markdown 语法 ![alt](url) 和 HTML <img src="url" /> 两种格式
    /// </summary>
    private List<ImageReference> ExtractImageReferences(string content)
    {
        var references = new List<ImageReference>();

        // 匹配 Markdown 图片语法
        foreach (Match match in MarkdownImageRegex.Matches(content))
        {
            references.Add(new ImageReference
            {
                FullMatch = match.Value,
                Url = match.Groups[2].Value.Trim(),
                Alt = match.Groups[1].Value,
                Type = ImageReferenceType.Markdown
            });
        }

        // 匹配 HTML img 标签
        foreach (Match match in HtmlImageRegex.Matches(content))
        {
            references.Add(new ImageReference
            {
                FullMatch = match.Value,
                Url = match.Groups[1].Value.Trim(),
                Alt = "",
                Type = ImageReferenceType.Html
            });
        }

        return references;
    }

    /// <summary>
    /// 根据图片 URL 类型提取图片数据
    /// 支持 base64、HTTP/HTTPS 链接、本地相对路径三种来源
    /// </summary>
    /// <param name="url">图片 URL 或路径</param>
    /// <param name="originalMdPath">md 文件的原始路径，用于解析相对路径</param>
    /// <returns>图片字节数组和扩展名的元组，失败时返回 (null, null)</returns>
    private async Task<(byte[]? Bytes, string? Extension)> ExtractImageAsync(string url, string originalMdPath)
    {
        // 判断是否为 base64 编码的图片
        if (url.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
        {
            return ExtractBase64Image(url);
        }

        // 判断是否为网络链接
        if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return await DownloadNetworkImageAsync(url);
        }

        // 其他情况视为本地相对路径
        return CopyLocalImage(url, originalMdPath);
    }

    /// <summary>
    /// 从 base64 数据 URI 中提取图片
    /// 格式: data:image/png;base64,iVBORw0KGgo...
    /// </summary>
    private (byte[]? Bytes, string? Extension) ExtractBase64Image(string dataUri)
    {
        try
        {
            // 解析 MIME 类型以确定扩展名
            var mimeMatch = Regex.Match(dataUri, @"data:image/(\w+);base64,");
            if (!mimeMatch.Success)
                return (null, null);

            var mimeType = mimeMatch.Groups[1].Value.ToLowerInvariant();
            var extension = MimeTypeToExtension(mimeType);

            // 提取 base64 数据部分并解码
            var base64Data = dataUri[(dataUri.IndexOf(",", StringComparison.Ordinal) + 1)..];
            var bytes = Convert.FromBase64String(base64Data);

            return (bytes, extension);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "解析 base64 图片失败");
            return (null, null);
        }
    }

    /// <summary>
    /// 通过 HTTP 下载网络图片
    /// </summary>
    private async Task<(byte[]? Bytes, string? Extension)> DownloadNetworkImageAsync(string url)
    {
        try
        {
            using var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(30);

            using var response = await client.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var bytes = await response.Content.ReadAsByteArrayAsync();

            // 优先从 Content-Type 获取扩展名
            var contentType = response.Content.Headers.ContentType?.MediaType;
            var extension = ContentTypeToExtension(contentType);

            // 如果 Content-Type 无法确定扩展名，尝试从 URL 获取
            if (extension == ".bin")
            {
                var urlExtension = GetExtensionFromUrl(url);
                if (!string.IsNullOrEmpty(urlExtension))
                    extension = urlExtension;
            }

            return (bytes, extension);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "下载网络图片失败: {Url}", url);
            return (null, null);
        }
    }

    /// <summary>
    /// 复制本地相对路径引用的图片
    /// 基于 md 文件的原始路径解析相对路径，复制图片（不删除原文件）
    /// </summary>
    private (byte[]? Bytes, string? Extension) CopyLocalImage(string relativePath, string originalMdPath)
    {
        try
        {
            // 基于 md 文件原始目录解析相对路径
            var mdDirectory = Path.GetDirectoryName(originalMdPath)!;
            var absoluteImagePath = Path.GetFullPath(Path.Combine(mdDirectory, relativePath));

            if (!File.Exists(absoluteImagePath))
            {
                _logger.LogWarning("本地图片文件不存在: {Path}", absoluteImagePath);
                return (null, null);
            }

            var bytes = File.ReadAllBytes(absoluteImagePath);
            var extension = Path.GetExtension(absoluteImagePath).ToLowerInvariant();

            if (string.IsNullOrEmpty(extension))
                extension = ".png";

            return (bytes, extension);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "读取本地图片失败: {Path}", relativePath);
            return (null, null);
        }
    }

    /// <summary>
    /// 替换 Markdown 内容中的图片引用为新路径
    /// </summary>
    private string ReplaceImageReference(string content, ImageReference reference, string newPath)
    {
        if (reference.Type == ImageReferenceType.Markdown)
        {
            // 替换 ![alt](oldUrl) 为 ![alt](newPath)
            var replacement = $"![{reference.Alt}]({newPath})";
            return content.Replace(reference.FullMatch, replacement);
        }
        else
        {
            // 替换 <img src="oldUrl" .../> 中的 src 属性值
            var replacement = reference.FullMatch.Replace(reference.Url, newPath);
            return content.Replace(reference.FullMatch, replacement);
        }
    }

    /// <summary>
    /// 将 MIME 子类型转换为文件扩展名
    /// </summary>
    private static string MimeTypeToExtension(string mimeType) => mimeType switch
    {
        "jpeg" or "jpg" => ".jpg",
        "png" => ".png",
        "gif" => ".gif",
        "webp" => ".webp",
        "svg+xml" or "svg" => ".svg",
        "bmp" => ".bmp",
        "tiff" or "tif" => ".tiff",
        "ico" or "x-icon" => ".ico",
        _ => ".png"
    };

    /// <summary>
    /// 将 HTTP Content-Type 转换为文件扩展名
    /// </summary>
    private static string ContentTypeToExtension(string? contentType) => contentType?.ToLowerInvariant() switch
    {
        "image/jpeg" => ".jpg",
        "image/png" => ".png",
        "image/gif" => ".gif",
        "image/webp" => ".webp",
        "image/svg+xml" => ".svg",
        "image/bmp" => ".bmp",
        "image/tiff" => ".tiff",
        "image/x-icon" => ".ico",
        _ => ".bin"
    };

    /// <summary>
    /// 从 URL 中提取文件扩展名
    /// </summary>
    private static string? GetExtensionFromUrl(string url)
    {
        try
        {
            var uri = new Uri(url);
            var path = uri.AbsolutePath;
            var ext = Path.GetExtension(path)?.ToLowerInvariant();
            if (!string.IsNullOrEmpty(ext) && ext.Length <= 5)
                return ext;
            return null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 截断过长的 URL 用于日志输出
    /// </summary>
    private static string TruncateForLog(string url)
    {
        return url.Length > 100 ? url[..100] + "..." : url;
    }

    /// <summary>
    /// 图片引用信息
    /// </summary>
    private class ImageReference
    {
        /// <summary>
        /// 正则匹配到的完整文本
        /// </summary>
        public string FullMatch { get; set; } = string.Empty;

        /// <summary>
        /// 图片的 URL 或路径
        /// </summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// 图片的 alt 文本
        /// </summary>
        public string Alt { get; set; } = string.Empty;

        /// <summary>
        /// 图片引用的语法类型
        /// </summary>
        public ImageReferenceType Type { get; set; }
    }

    /// <summary>
    /// 图片引用的语法类型枚举
    /// </summary>
    private enum ImageReferenceType
    {
        /// <summary>
        /// Markdown 语法: ![alt](url)
        /// </summary>
        Markdown,

        /// <summary>
        /// HTML 语法: <img src="url" />
        /// </summary>
        Html
    }
}
