using System.Text;
using Markdig;
using Markdig.Extensions.AutoIdentifiers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace XiaokeerCms.Services;

/// <summary>
/// Markdown 转 HTML 转换服务
/// 将 Markdown 内容转换为包含目录导航、代码高亮的完整 HTML 页面
/// </summary>
public class MarkdownHtmlConverter
{
    // Markdig 管道配置：启用高级扩展和自动标题 ID 生成
    private readonly MarkdownPipeline _pipeline;

    public MarkdownHtmlConverter()
    {
        _pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .UseAutoIdentifiers(AutoIdentifierOptions.GitHub)
            .Build();
    }

    /// <summary>
    /// 将 Markdown 内容转换为完整的 HTML 页面
    /// 包含正文渲染、右侧目录导航、代码语法高亮
    /// </summary>
    /// <param name="markdownContent">Markdown 文本内容</param>
    /// <param name="title">页面标题（通常为原始文件名）</param>
    /// <returns>完整的 HTML 页面字符串</returns>
    public string ConvertToHtml(string markdownContent, string title)
    {
        // 解析 Markdown 为 AST（用于提取标题生成目录）
        var document = Markdown.Parse(markdownContent, _pipeline);

        // 将 Markdown 转换为 HTML 正文
        var bodyHtml = Markdown.ToHtml(markdownContent, _pipeline);

        // 从 AST 中提取标题生成目录导航 HTML
        var tocHtml = GenerateTableOfContents(document);

        // 拼装完整的 HTML 页面
        return BuildFullHtmlPage(title, bodyHtml, tocHtml);
    }

    /// <summary>
    /// 从 Markdown AST 中提取所有标题节点，生成目录导航 HTML
    /// 支持 h1-h6 层级，生成嵌套的链接列表
    /// </summary>
    /// <param name="document">Markdig 解析后的文档 AST</param>
    /// <returns>目录导航 HTML 片段</returns>
    private static string GenerateTableOfContents(MarkdownDocument document)
    {
        // 收集所有标题
        var headings = new List<(int Level, string Id, string Text)>();

        foreach (var block in document.Descendants<HeadingBlock>())
        {
            // 获取标题的自动生成 ID
            var id = block.GetAttributes().Id;

            // 提取标题文本内容
            var text = new StringBuilder();
            if (block.Inline != null)
            {
                foreach (var inline in block.Inline.Descendants<LiteralInline>())
                {
                    text.Append(inline.Content);
                }
            }

            if (!string.IsNullOrWhiteSpace(id) && text.Length > 0)
            {
                headings.Add((block.Level, id!, text.ToString()));
            }
        }

        if (headings.Count == 0)
            return "<p class=\"toc-empty\">无目录</p>";

        // 生成扁平的目录列表（通过缩进区分层级）
        var sb = new StringBuilder();
        sb.AppendLine("<ul class=\"toc-list\">");
        foreach (var (level, id, text) in headings)
        {
            sb.AppendLine($"  <li class=\"toc-h{level}\"><a href=\"#{id}\">{System.Net.WebUtility.HtmlEncode(text)}</a></li>");
        }
        sb.AppendLine("</ul>");

        return sb.ToString();
    }

    /// <summary>
    /// 拼装完整的 HTML 页面
    /// 包含 CSS 样式、highlight.js CDN、正文区域和右侧目录导航
    /// </summary>
    /// <param name="title">页面标题</param>
    /// <param name="bodyHtml">Markdown 转换后的 HTML 正文</param>
    /// <param name="tocHtml">目录导航 HTML 片段</param>
    /// <returns>完整的 HTML 页面字符串</returns>
    private static string BuildFullHtmlPage(string title, string bodyHtml, string tocHtml)
    {
        return $@"<!DOCTYPE html>
<html lang=""zh-CN"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>{System.Net.WebUtility.HtmlEncode(title)}</title>
    <!-- highlight.js CDN: 代码语法高亮 -->
    <link rel=""stylesheet"" href=""https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.9.0/styles/github.min.css"">
    <script src=""https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.9.0/highlight.min.js""></script>
    <style>
        /* 全局重置和基础样式 */
        * {{
            margin: 0;
            padding: 0;
            box-sizing: border-box;
        }}
        body {{
            font-family: -apple-system, BlinkMacSystemFont, ""Segoe UI"", Helvetica, Arial, sans-serif;
            line-height: 1.6;
            color: #333;
            background: #fff;
            display: flex;
            min-height: 100vh;
        }}

        /* 正文区域样式 */
        .content {{
            flex: 1;
            max-width: 900px;
            padding: 40px 50px;
            min-width: 0;
        }}
        .content h1, .content h2, .content h3,
        .content h4, .content h5, .content h6 {{
            margin-top: 1.5em;
            margin-bottom: 0.5em;
            font-weight: 600;
            line-height: 1.25;
            border-bottom: none;
        }}
        .content h1 {{ font-size: 2em; padding-bottom: 0.3em; border-bottom: 1px solid #eee; }}
        .content h2 {{ font-size: 1.5em; padding-bottom: 0.3em; border-bottom: 1px solid #eee; }}
        .content h3 {{ font-size: 1.25em; }}
        .content p {{ margin: 1em 0; }}
        .content img {{
            max-width: 100%;
            height: auto;
            border-radius: 4px;
            margin: 8px 0;
        }}
        .content a {{ color: #0366d6; text-decoration: none; }}
        .content a:hover {{ text-decoration: underline; }}
        .content blockquote {{
            padding: 0 1em;
            color: #6a737d;
            border-left: 0.25em solid #dfe2e5;
            margin: 1em 0;
        }}
        .content table {{
            border-collapse: collapse;
            width: 100%;
            margin: 1em 0;
        }}
        .content th, .content td {{
            padding: 8px 12px;
            border: 1px solid #dfe2e5;
            text-align: left;
        }}
        .content th {{ background: #f6f8fa; font-weight: 600; }}
        .content pre {{
            background: #f6f8fa;
            padding: 16px;
            border-radius: 6px;
            overflow-x: auto;
            margin: 1em 0;
        }}
        .content code {{
            background: #f0f0f0;
            padding: 2px 6px;
            border-radius: 3px;
            font-size: 0.9em;
        }}
        .content pre code {{
            background: none;
            padding: 0;
            border-radius: 0;
            font-size: 0.9em;
        }}
        .content ul, .content ol {{
            padding-left: 2em;
            margin: 0.5em 0;
        }}
        .content li {{ margin: 0.25em 0; }}
        .content hr {{
            border: none;
            border-top: 1px solid #eee;
            margin: 2em 0;
        }}

        /* 右侧目录导航样式 */
        .toc-sidebar {{
            width: 260px;
            min-width: 200px;
            padding: 30px 20px;
            border-left: 1px solid #eee;
            position: sticky;
            top: 0;
            height: 100vh;
            overflow-y: auto;
            background: #fafafa;
            font-size: 0.85em;
        }}
        .toc-sidebar h3 {{
            font-size: 0.95em;
            font-weight: 600;
            color: #555;
            margin-bottom: 12px;
            text-transform: uppercase;
            letter-spacing: 0.5px;
        }}
        .toc-list {{
            list-style: none;
            padding: 0;
        }}
        .toc-list li {{
            margin: 4px 0;
        }}
        .toc-list li a {{
            color: #586069;
            text-decoration: none;
            display: block;
            padding: 2px 0;
            transition: color 0.2s;
        }}
        .toc-list li a:hover {{
            color: #0366d6;
        }}
        /* 通过左侧缩进区分目录层级 */
        .toc-h1 {{ padding-left: 0; font-weight: 600; }}
        .toc-h2 {{ padding-left: 12px; }}
        .toc-h3 {{ padding-left: 24px; }}
        .toc-h4 {{ padding-left: 36px; }}
        .toc-h5 {{ padding-left: 48px; }}
        .toc-h6 {{ padding-left: 60px; }}
        .toc-empty {{
            color: #999;
            font-style: italic;
        }}

        /* 响应式：窄屏时隐藏目录 */
        @media (max-width: 900px) {{
            .toc-sidebar {{
                display: none;
            }}
            .content {{
                padding: 20px;
            }}
        }}
    </style>
</head>
<body>
    <div class=""content"">
        {bodyHtml}
    </div>
    <nav class=""toc-sidebar"">
        <h3>目录</h3>
        {tocHtml}
    </nav>
    <script>hljs.highlightAll();</script>
</body>
</html>";
    }
}
