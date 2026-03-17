using System.Collections;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XiaokeerCms.Helpers;
using XiaokeerCms.Models;
using XiaokeerCms.Services;
using XiaokeerCms.Views;
using System.Threading; // 需要引入此命名空间用于 Random

namespace XiaokeerCms.ViewModels;

/// <summary>
/// 主界面视图模型，负责主窗口的所有业务逻辑
/// 使用 CommunityToolkit.Mvvm 的源生成器实现 MVVM 模式
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly IContentService _contentService;
    private readonly IFileStorageService _fileStorageService;
    private string? _lastSelectedImagePath;

    /// <summary>
    /// 内容项集合，用于绑定到 ListView
    /// </summary>
    public ObservableCollection<ContentItemViewModel> ContentItems { get; } = new();

    /// <summary>
    /// 分类选项列表，用于分类筛选下拉框
    /// </summary>
    public IReadOnlyList<CategoryOption> Categories { get; } = new CategoryOption[]
    {
        new(null, "All"),
        new(FileCategory.Video, "Video"),
        new(FileCategory.Audio, "Audio"),
        new(FileCategory.Image, "Image"),
        new(FileCategory.Document, "Document"),
        new(FileCategory.Other, "Other")
    };

    /// <summary>
    /// 扩展名选项列表，用于扩展名筛选下拉框
    /// 第一项为 "ALL" 表示不筛选，后续按热门程度排序
    /// </summary>
    public IReadOnlyList<string> ExtensionOptions { get; }

    /// <summary>
    /// 搜索文本，用于文件名搜索
    /// </summary>
    [ObservableProperty]
    private string? _searchText;

    /// <summary>
    /// 选中的分类选项
    /// </summary>
    [ObservableProperty]
    private CategoryOption? _selectedCategory;

    /// <summary>
    /// 选中的扩展名筛选项
    /// </summary>
    [ObservableProperty]
    private string _selectedExtension = "ALL";

    /// <summary>
    /// 文档栏选项列表，用于文档栏筛选下拉框
    /// 第一项为 "ALL" 表示不筛选，后续从数据库动态获取并去重
    /// </summary>
    [ObservableProperty]
    private IReadOnlyList<string> _docsSectionOptions = new List<string> { "ALL" };

    /// <summary>
    /// 选中的文档栏筛选项
    /// </summary>
    [ObservableProperty]
    private string _selectedDocsSection = "ALL";

    /// <summary>
    /// 状态选项列表，用于状态筛选下拉框
    /// </summary>
    public IReadOnlyList<string> StatusOptions { get; } = new List<string> { "ALL", "完整", "不完整" };

    /// <summary>
    /// 选中的状态筛选项
    /// </summary>
    [ObservableProperty]
    private string _selectedStatus = "ALL";

    /// <summary>
    /// MDX 转储状态选项列表，用于 MDX 状态筛选下拉框
    /// </summary>
    public IReadOnlyList<string> MdxExportStatusOptions { get; } = new List<string>
    {
        "ALL",
        "不支持MDX",
        "MDX不存在",
        "MDX不同步",
        "MDX同步"
    };

    /// <summary>
    /// 选中的 MDX 转储状态筛选项
    /// </summary>
    [ObservableProperty]
    private string _selectedMdxExportStatus = "ALL";

    /// <summary>
    /// 起始日期筛选文本
    /// </summary>
    [ObservableProperty]
    private string? _filterFromText;

    /// <summary>
    /// 结束日期筛选文本
    /// </summary>
    [ObservableProperty]
    private string? _filterToText;

    /// <summary>
    /// 是否正在加载中
    /// </summary>
    [ObservableProperty]
    private bool _isLoading;

    /// <summary>
    /// 状态消息，用于显示操作结果或错误信息
    /// </summary>
    [ObservableProperty]
    private string _statusMessage = "Ready";

    /// <summary>
    /// 当前选中的内容项
    /// </summary>
    [ObservableProperty]
    private ContentItemViewModel? _selectedItem;

    /// <summary>
    /// 当前选中的内容项集合（用于批量操作）
    /// </summary>
    private List<ContentItemViewModel> _selectedItems = new();
    public List<ContentItemViewModel> SelectedItems
    {
        get => _selectedItems;
        set => SetProperty(ref _selectedItems, value);
    }

    /// <summary>
    /// 是否允许双击打开文件（Settings tab 中的选项）
    /// </summary>
    [ObservableProperty]
    private bool _isDoubleClickOpenEnabled = false;
    
    /// <summary>
    /// 删除文件时,无需二次确认,默认flase（Settings tab 中的选项）
    /// </summary>
    [ObservableProperty]
    private bool _isDeleteWithoutConfirmation = false;

    /// <summary>
    /// 仅托管md文件（Settings tab 中的选项）
    /// 当勾选时，拖拽文件夹仅处理.md文件，忽略其他类型
    /// 默认值为false，保持原有逻辑处理所有支持的文件类型
    /// </summary>
    [ObservableProperty]
    private bool _isImportFolderOnlyMd = false;

    /// <summary>
    /// 窗口始终置顶（Settings tab 中的选项）
    /// 当勾选时，窗口将始终显示在最前面，不被其他窗口遮挡
    /// 默认值为false，需要用户手动启用
    /// </summary>
    [ObservableProperty]
    private bool _isWindowTopmost = false;

    /// <summary>
    /// 是否启用音效（Settings tab 中的选项）
    /// </summary>
    [ObservableProperty]
    private bool _isSoundEnabled = true;

    /// <summary>
    /// MD转储MDX文档路径配置
    /// </summary>
    [ObservableProperty]
    private string _mdxDocumentPath = "C:\\project\\xiaokeer-discover\\content\\docs";

    /// <summary>
    /// MD图片转储MDX文档图片路径配置
    /// </summary>
    [ObservableProperty]
    private string _mdxImagePath = "C:\\project\\xiaokeer-discover\\public";

    /// <summary>
    /// Python解释器路径配置
    /// </summary>
    [ObservableProperty]
    private string _pythonInterpreterPath = "C:\\Users\\Administrator\\AppData\\Local\\Programs\\Python\\Python313\\python.exe";

    /// <summary>
    /// 还原路径配置
    /// 默认值为用户桌面路径
    /// </summary>
    [ObservableProperty]
    private string _restorePath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

    // public MainViewModel()
    // {
    //    
    // }
    /// <summary>
    /// 构造函数，通过依赖注入接收服务
    /// </summary>
    /// <param name="contentService">内容服务</param>
    /// <param name="fileStorageService">文件存储服务</param>
    public MainViewModel(IContentService contentService, IFileStorageService fileStorageService)
    {
        _contentService = contentService;
        _fileStorageService = fileStorageService;
        _selectedCategory = Categories[0]; // 默认选中"All"

        // 初始化扩展名选项列表：ALL + 所有已定义的扩展名（热门排前面）
        var extensions = new List<string> { "ALL" };
        extensions.AddRange(FileCategoryDetector.GetAllExtensions());
        ExtensionOptions = extensions;

        // 初始化文档栏选项列表
        _ = LoadDocsSectionOptionsAsync();
    }

    partial void OnIsSoundEnabledChanged(bool value)
    {
        SoundEffectManager.Instance.IsEnabled = value;
    }

    /// <summary>
    /// 加载文档栏选项列表，从数据库获取去重后的文档栏列表
    /// </summary>
    private async Task LoadDocsSectionOptionsAsync()
    {
        try
        {
            // 从数据库获取去重后的文档栏列表
            var distinctDocsSections = await _contentService.GetDistinctDocsSectionListAsync();

            // 构建选项列表：ALL + 去重后的文档栏
            var options = new List<string> { "ALL" };
            options.AddRange(distinctDocsSections);

            // 更新选项列表
            DocsSectionOptions = options;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error loading DocsSection options: {ex.Message}";
        }
    }

    /// <summary>
    /// 加载内容列表，应用当前筛选条件
    /// 包含日期格式校验和文件完整性检验
    /// </summary>
    [RelayCommand]
    private async Task LoadContentAsync()
    {
        IsLoading = true;
        try
        {
            // 校验起始日期格式
            DateTime? fromDate = null;
            if (!string.IsNullOrWhiteSpace(FilterFromText))
            {
                if (!DateTime.TryParse(FilterFromText, out var f))
                {
                    MessageBox.Show("起始日期格式不正确，请使用 yyyy-MM-dd HH:mm 格式", "日期格式错误",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                fromDate = f.ToUniversalTime();
            }

            // 校验结束日期格式
            DateTime? toDate = null;
            if (!string.IsNullOrWhiteSpace(FilterToText))
            {
                if (!DateTime.TryParse(FilterToText, out var t))
                {
                    MessageBox.Show("结束日期格式不正确，请使用 yyyy-MM-dd HH:mm 格式", "日期格式错误",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                toDate = t.ToUniversalTime();
            }

            // 校验起始日期不能大于结束日期
            if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
            {
                MessageBox.Show("起始日期不能大于结束日期", "日期范围错误",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 解析扩展名筛选条件（ALL 时传 null 表示不筛选）
            string? extensionFilter = SelectedExtension == "ALL" ? null : SelectedExtension;

            // 解析文档栏筛选条件（ALL 时传 null 表示不筛选）
            string? docsSectionFilter = SelectedDocsSection == "ALL" ? null : SelectedDocsSection;

            // 解析状态筛选条件
            bool? fileExistsFilter = SelectedStatus switch
            {
                "完整" => true,
                "不完整" => false,
                _ => null
            };

            // 解析 MDX 转储状态筛选条件
            MdxExportStatus? mdxStatusFilter = SelectedMdxExportStatus switch
            {
                "不支持MDX" => MdxExportStatus.NotSupported,
                "MDX不存在" => MdxExportStatus.MdxNotExists,
                "MDX不同步" => MdxExportStatus.MdxOutOfSync,
                "MDX同步" => MdxExportStatus.MdxSynced,
                _ => null
            };

            // 查询内容项
            var items = await _contentService.GetContentItemsAsync(
                SearchText, SelectedCategory?.Value, fromDate, toDate, extensionFilter, docsSectionFilter);

            // 清空并重新填充集合，同时检验每个内容对象的文件完整性
            ContentItems.Clear();
            foreach (var item in items)
            {
                var absolutePath = _fileStorageService.GetAbsolutePath(item.StorageRelativePath);
                var isFileIntact = File.Exists(absolutePath);

                // 根据状态筛选条件过滤
                if (fileExistsFilter.HasValue && isFileIntact != fileExistsFilter.Value)
                    continue;

                // 获取 MDX 转储状态
                var mdxStatus = GetMdxExportStatus(item, absolutePath, MdxDocumentPath);

                // 根据 MDX 状态筛选条件过滤
                if (mdxStatusFilter.HasValue && mdxStatus != mdxStatusFilter.Value)
                    continue;

                ContentItems.Add(new ContentItemViewModel(item, isFileIntact, mdxStatus));
            }

            StatusMessage = $"Loaded {items.Count} item(s).";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error loading content: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// 应用筛选条件并重新加载内容
    /// </summary>
    [RelayCommand]
    private async Task ApplyFilterAsync()
    {
        await LoadContentAsync();
    }

    /// <summary>
    /// 清除所有筛选条件并重新加载内容
    /// </summary>
    [RelayCommand]
    private async Task ClearFilterAsync()
    {
        SearchText = null;
        SelectedCategory = Categories[0];
        SelectedExtension = "ALL";
        SelectedDocsSection = "ALL";
        SelectedStatus = "ALL";
        SelectedMdxExportStatus = "ALL";
        FilterFromText = null;
        FilterToText = null;
        await LoadContentAsync();
    }

    /// <summary>
    /// 导入文件或文件夹到 CMS 系统
    /// 接受路径数组，支持同时导入多个文件和文件夹
    /// 文件夹拖拽时会先统计文件数量并弹窗确认，确认后显示进度窗口
    /// </summary>
    /// <param name="paths">要导入的文件或文件夹路径数组</param>
    [RelayCommand]
    private async Task ImportFilesAsync(string[] paths)
    {
        // 实例化随机数生成器，建议放在循环外部
        Random random = new Random();

        // 第一步：收集所有待导入的文件路径，展开文件夹
        var allFiles = new List<string>();
        bool hasFolders = false;
        bool hasMdFiles = false;

        foreach (var path in paths)
        {
            if (Directory.Exists(path))
            {
                hasFolders = true;
                // 递归获取文件夹中的所有文件
                var files = Directory.GetFiles(path, "*", SearchOption.AllDirectories);
                
                // 如果启用了"仅托管md文件"选项，只添加.md文件
                if (IsImportFolderOnlyMd)
                {
                    var mdFiles = files.Where(f => f.EndsWith(".md", StringComparison.OrdinalIgnoreCase)).ToList();
                    if (mdFiles.Any()) hasMdFiles = true;
                    allFiles.AddRange(mdFiles);
                }
                else
                {
                    allFiles.AddRange(files);
                    if (files.Any(f => f.EndsWith(".md", StringComparison.OrdinalIgnoreCase))) hasMdFiles = true;
                }
            }
            else if (File.Exists(path))
            {
                allFiles.Add(path);
                if (path.EndsWith(".md", StringComparison.OrdinalIgnoreCase)) hasMdFiles = true;
            }
        }

        if (allFiles.Count == 0)
        {
            MessageBox.Show(
                "未找到任何文件，无法继续托管。",
                "错误",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        // 如果启用了"仅托管md文件"选项且没有找到任何.md文件，显示错误并中断
        if (IsImportFolderOnlyMd && !hasMdFiles)
        {
            MessageBox.Show(
                "未找到任何.md文件，无法继续托管。",
                "错误",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        // 第二步：如果包含文件夹，弹窗二次确认
        if (hasFolders)
        {
            var confirmResult = MessageBox.Show(
                $"您拖拽的内容中包含文件夹，共发现 {allFiles.Count} 个可托管的文件。\n\n是否确认托管？",
                "确认托管",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmResult != MessageBoxResult.Yes) return;
        }

        // 第三步：显示进度窗口并开始导入
        var progressDialog = new ImportProgressDialog
        {
            Owner = Application.Current.MainWindow
        };
        // progressDialog.Start(allFiles.Count);
        progressDialog.Show();
        
        // 关键修改：让 UI 线程先把手头的“渲染工作”做完，然后再执行 Start
        Application.Current.Dispatcher.Invoke(() => 
        {
            // 只有当窗口真正显示在屏幕上后，这里才会执行
            progressDialog.Start(allFiles.Count);
        }, System.Windows.Threading.DispatcherPriority.ContextIdle);

        IsLoading = true;
        int imported = 0;
        int failed = 0;

        try
        {
            for (int i = 0; i < allFiles.Count; i++)
            {
           
                var filePath = allFiles[i];
                var fileName = Path.GetFileName(filePath);

                try
                {
                    await _contentService.ImportFileAsync(filePath);
                    imported++;
                }
                catch
                {
                    failed++;
                }
                
                // === 新增逻辑：每处理完一个文件，随机延迟 1-5 秒 ===
                // Next(maxValue) 生成 0 到 maxValue-1 的数，所以用 Next(1, 6) 来生成 1-5
                int delaySeconds = random.Next(1, 6); 
                // await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
                // =================================================
                
                // 更新进度窗口
                await progressDialog.UpdateProgress(fileName, imported, failed, allFiles.Count);

            }

            // 标记进度窗口完成
            await progressDialog.Complete(imported, failed);

            StatusMessage = failed > 0
                ? $"Imported {imported} file(s), {failed} failed."
                : $"Imported {imported} file(s).";

            // 重新加载内容列表
            await LoadContentAsync();
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// 使用系统默认程序打开文件
    /// 文件不存在时弹窗提示，其他异常也弹窗提示
    /// 支持批量操作
    /// </summary>
    /// <param name="items">要打开的内容项集合</param>
    [RelayCommand]
    private void OpenFile(IList? items)
    {
        if (items is null || items.Count == 0) return;
        
        var selectedItems = items.Cast<ContentItemViewModel>().ToList();
        
        // 单选时直接打开
        if (selectedItems.Count == 1)
        {
            OpenSingleFile(selectedItems[0]);
            return;
        }
        
        // 批量打开
        int successCount = 0;
        foreach (var item in selectedItems)
        {
            try
            {
                var absolutePath = _fileStorageService.GetAbsolutePath(item.StorageRelativePath);
                if (!File.Exists(absolutePath))
                {
                    MessageBox.Show(
                        $"批量操作在第 {successCount + 1} 个项目时失败：文件 \"{item.OriginalFileName}\" 不存在。\n\n已成功打开 {successCount} 个文件。",
                        "操作失败",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }
                ProcessHelper.OpenFile(absolutePath);
                successCount++;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"批量操作在第 {successCount + 1} 个项目时失败：{ex.Message}\n\n已成功打开 {successCount} 个文件。",
                    "操作失败",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        
        StatusMessage = $"已打开 {successCount} 个文件";
    }

    /// <summary>
    /// 打开单个文件
    /// </summary>
    private void OpenSingleFile(ContentItemViewModel item)
    {
        try
        {
            var absolutePath = _fileStorageService.GetAbsolutePath(item.StorageRelativePath);
            if (!File.Exists(absolutePath))
            {
                MessageBox.Show("文件不存在，可能已被外部删除。请先恢复文件后再操作。", "无法打开文件",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            ProcessHelper.OpenFile(absolutePath);
        }
        catch (Exception ex)
        {
            ShowMessageBoxWithSound($"打开文件时发生错误：{ex.Message}", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 使用系统默认程序打开转储的 MDX 文件
    /// 非MD文件或MDX文件不存在时弹窗提示，打开失败时弹窗提示
    /// 支持批量操作
    /// </summary>
    /// <param name="items">要打开的内容项集合</param>
    [RelayCommand]
    private void OpenMdxFile(IList? items)
    {
        if (items is null || items.Count == 0) return;
        
        var selectedItems = items.Cast<ContentItemViewModel>().ToList();
        
        // 过滤出 MD 文件
        var mdItems = selectedItems.Where(i => i.FileExtension == ".md").ToList();
        
        if (mdItems.Count == 0)
        {
            MessageBox.Show("选中的项目中没有 Markdown 文件。", "不支持的操作",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        
        // 单选时直接打开
        if (mdItems.Count == 1)
        {
            OpenSingleMdxFile(mdItems[0]);
            return;
        }
        
        // 批量打开
        int successCount = 0;
        foreach (var item in mdItems)
        {
            try
            {
                var docsSection = item.DocsSection ?? "defaultDocsSection";
                var mdxFileName = item.Id.ToString() + ".mdx";
                var mdxFilePath = Path.Combine(MdxDocumentPath, docsSection, mdxFileName);
                
                if (!File.Exists(mdxFilePath))
                {
                    MessageBox.Show(
                        $"批量操作在第 {successCount + 1} 个项目时失败：MDX 文件 \"{item.OriginalFileName}\" 不存在。\n\n已成功打开 {successCount} 个文件。",
                        "操作失败",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }
                ProcessHelper.OpenFile(mdxFilePath);
                successCount++;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"批量操作在第 {successCount + 1} 个项目时失败：{ex.Message}\n\n已成功打开 {successCount} 个文件。",
                    "操作失败",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        
        StatusMessage = $"已打开 {successCount} 个 MDX 文件";
    }

    /// <summary>
    /// 打开单个 MDX 文件
    /// </summary>
    private void OpenSingleMdxFile(ContentItemViewModel item)
    {
        var docsSection = item.DocsSection ?? "defaultDocsSection";
        var mdxFileName = item.Id.ToString() + ".mdx";
        var mdxFilePath = Path.Combine(MdxDocumentPath, docsSection, mdxFileName);

        try
        {
            if (!File.Exists(mdxFilePath))
            {
                MessageBox.Show("MDX 文件不存在，请先执行同步操作。", "无法打开MDX文件",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            ProcessHelper.OpenFile(mdxFilePath);
        }
        catch (Exception ex)
        {
            ShowMessageBoxWithSound($"打开MDX文件时发生错误：{ex.Message}", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 在 Windows 资源管理器中打开文件所在位置并选中文件
    /// 文件不存在时弹窗提示，其他异常也弹窗提示
    /// 支持批量操作（打开所有选中文件的位置）
    /// </summary>
    /// <param name="items">要定位的内容项集合</param>
    [RelayCommand]
    private void OpenFileLocation(IList? items)
    {
        if (items is null || items.Count == 0) return;
        
        var selectedItems = items.Cast<ContentItemViewModel>().ToList();
        
        // 单选时直接打开
        if (selectedItems.Count == 1)
        {
            OpenSingleFileLocation(selectedItems[0]);
            return;
        }
        
        // 批量打开所有选中文件的位置
        int successCount = 0;
        foreach (var item in selectedItems)
        {
            try
            {
                var absolutePath = _fileStorageService.GetAbsolutePath(item.StorageRelativePath);
                if (!File.Exists(absolutePath))
                {
                    MessageBox.Show(
                        $"批量操作在第 {successCount + 1} 个项目时失败：文件 \"{item.OriginalFileName}\" 不存在。\n\n已成功打开 {successCount} 个位置。",
                        "操作失败",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }
                ProcessHelper.OpenContainingFolder(absolutePath);
                successCount++;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"批量操作在第 {successCount + 1} 个项目时失败：{ex.Message}\n\n已成功打开 {successCount} 个位置。",
                    "操作失败",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        
        StatusMessage = $"已打开 {successCount} 个文件位置";
    }

    /// <summary>
    /// 打开单个文件位置
    /// </summary>
    private void OpenSingleFileLocation(ContentItemViewModel item)
    {
        try
        {
            var absolutePath = _fileStorageService.GetAbsolutePath(item.StorageRelativePath);
            if (!File.Exists(absolutePath))
            {
                MessageBox.Show("文件不存在，可能已被外部删除。请先恢复文件后再操作。", "无法定位文件",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            ProcessHelper.OpenContainingFolder(absolutePath);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"定位文件时发生错误：{ex.Message}", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 删除选中的内容项
    /// 会弹出确认对话框，确认后删除数据库记录和存储文件
    /// 如果文件不存在则拒绝删除，要求用户先恢复文件
    /// 如果文件被占用则提示用户关闭占用程序
    /// 支持批量操作
    /// </summary>
    /// <param name="items">要删除的内容项集合</param>
    [RelayCommand]
    private async Task DeleteItemAsync(IList? items)
    {
        if (items is null || items.Count == 0) return;
        
        var selectedItems = items.Cast<ContentItemViewModel>().ToList();
        
        // 单选时走原有逻辑
        if (selectedItems.Count == 1)
        {
            await DeleteSingleItemAsync(selectedItems[0]);
            return;
        }
        
        // 批量删除前检查所有文件是否存在
        var missingFiles = selectedItems.Where(i => !File.Exists(_fileStorageService.GetAbsolutePath(i.StorageRelativePath))).ToList();
        if (missingFiles.Count > 0)
        {
            MessageBox.Show(
                $"无法删除：{missingFiles.Count} 个文件不存在，可能已被外部删除。\n请先将这些文件恢复到原存储位置后再执行删除操作。",
                "无法删除",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }
        
        // 批量确认
        if (_isDeleteWithoutConfirmation == false)
        {
            var result = MessageBox.Show(
                $"确定要删除选中的 {selectedItems.Count} 个内容对象吗？\n此操作将永久删除这些文件，无法恢复。",
                "批量删除确认",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;
        }

        // 执行批量删除
        int successCount = 0;
        foreach (var item in selectedItems)
        {
            try
            {
                var deleted = await _contentService.DeleteAsync(item.Id);
                if (deleted)
                {
                    ContentItems.Remove(item);
                    successCount++;
                }
                else
                {
                    MessageBox.Show(
                        $"批量操作在第 {successCount + 1} 个项目时失败：删除 \"{item.OriginalFileName}\" 失败。\n\n已成功删除 {successCount} 个项目。",
                        "操作失败",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }
            }
            catch (IOException)
            {
                MessageBox.Show(
                    $"批量操作在第 {successCount + 1} 个项目时失败：文件 \"{item.OriginalFileName}\" 正在被其他程序占用。\n\n已成功删除 {successCount} 个项目。\n请关闭占用该文件的程序后重试。",
                    "无法删除",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"批量操作在第 {successCount + 1} 个项目时失败：{ex.Message}\n\n已成功删除 {successCount} 个项目。",
                    "操作失败",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        
        StatusMessage = $"已删除 {successCount} 个内容对象";
    }

    /// <summary>
    /// 删除单个内容项
    /// </summary>
    private async Task DeleteSingleItemAsync(ContentItemViewModel item)
    {
        // 删除前检查文件是否存在，不存在则拒绝删除
        var absolutePath = _fileStorageService.GetAbsolutePath(item.StorageRelativePath);
        if (!File.Exists(absolutePath))
        {
            MessageBox.Show(
                "无法删除：托管文件不存在，可能已被外部删除。\n请先将文件恢复到原存储位置，待状态恢复为\"完整\"后再执行删除操作。",
                "无法删除",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }
        
        if (_isDeleteWithoutConfirmation == false)
        {
            var result = MessageBox.Show(
                $"Are you sure you want to delete \"{item.OriginalFileName}\"?\nThis will permanently delete the file.",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;
        }

        try
        {
            var deleted = await _contentService.DeleteAsync(item.Id);
            if (deleted)
            {
                ContentItems.Remove(item);
                StatusMessage = $"Deleted \"{item.OriginalFileName}\".";
            }
            else
            {
                StatusMessage = "Failed to delete item.";
            }
        }
        catch (IOException)
        {
            MessageBox.Show(
                "文件正在被其他程序占用，无法删除。请关闭占用该文件的程序后重试。",
                "无法删除",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"删除文件时发生错误：{ex.Message}", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 还原选中的内容项
    /// 将托管文件从storage目录移动到指定的还原路径，并删除数据库记录
    /// 如果文件不存在则拒绝还原
    /// 如果文件被占用则提示用户关闭占用程序
    /// 支持批量操作
    /// </summary>
    /// <param name="items">要还原的内容项集合</param>
    [RelayCommand]
    private async Task RestoreItemAsync(IList? items)
    {
        if (items is null || items.Count == 0) return;
        
        var selectedItems = items.Cast<ContentItemViewModel>().ToList();
        
        // 单选时走原有逻辑
        if (selectedItems.Count == 1)
        {
            await RestoreSingleItemAsync(selectedItems[0]);
            return;
        }
        
        // 确定还原目标路径
        var targetPath = RestorePath;
        if (!Directory.Exists(targetPath))
        {
            targetPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        }
        
        // 批量确认
        var result = MessageBox.Show(
            $"确定要将选中的 {selectedItems.Count} 个内容对象还原到以下路径吗？\n\n{targetPath}\n\n还原后，CMS系统将不再保留这些内容对象。",
            "批量还原确认",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes) return;
        
        // 执行批量还原
        int successCount = 0;
        foreach (var item in selectedItems)
        {
            try
            {
                var absolutePath = _fileStorageService.GetAbsolutePath(item.StorageRelativePath);
                if (!File.Exists(absolutePath))
                {
                    MessageBox.Show(
                        $"批量操作在第 {successCount + 1} 个项目时失败：文件 \"{item.OriginalFileName}\" 不存在。\n\n已成功还原 {successCount} 个项目。",
                        "操作失败",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }
                
                var restored = await _contentService.RestoreAsync(item.Id, targetPath);
                if (restored)
                {
                    ContentItems.Remove(item);
                    successCount++;
                }
                else
                {
                    MessageBox.Show(
                        $"批量操作在第 {successCount + 1} 个项目时失败：还原 \"{item.OriginalFileName}\" 失败。\n\n已成功还原 {successCount} 个项目。",
                        "操作失败",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }
            }
            catch (IOException)
            {
                MessageBox.Show(
                    $"批量操作在第 {successCount + 1} 个项目时失败：文件 \"{item.OriginalFileName}\" 正在被其他程序占用。\n\n已成功还原 {successCount} 个项目。\n请关闭占用该文件的程序后重试。",
                    "无法还原",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"批量操作在第 {successCount + 1} 个项目时失败：{ex.Message}\n\n已成功还原 {successCount} 个项目。",
                    "操作失败",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        
        StatusMessage = $"已还原 {successCount} 个内容对象到 {targetPath}";
    }

    /// <summary>
    /// 还原单个内容项
    /// </summary>
    private async Task RestoreSingleItemAsync(ContentItemViewModel item)
    {
        // 还原前检查文件是否存在
        var absolutePath = _fileStorageService.GetAbsolutePath(item.StorageRelativePath);
        if (!File.Exists(absolutePath))
        {
            MessageBox.Show(
                "无法还原：托管文件不存在，可能已被外部删除。",
                "无法还原",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        // 确定还原目标路径
        var targetPath = RestorePath;
        if (!Directory.Exists(targetPath))
        {
            targetPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        }

        // 弹出确认对话框
        var result = MessageBox.Show(
            $"确定要将 \"{item.OriginalFileName}\" 还原到以下路径吗？\n\n{targetPath}\n\n还原后，CMS系统将不再保留此内容对象。",
            "确认还原",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes) return;

        try
        {
            var restored = await _contentService.RestoreAsync(item.Id, targetPath);
            if (restored)
            {
                ContentItems.Remove(item);
                StatusMessage = $"Restored \"{item.OriginalFileName}\" to {targetPath}";
            }
            else
            {
                StatusMessage = "Failed to restore item.";
            }
        }
        catch (IOException)
        {
            MessageBox.Show(
                "文件正在被其他程序占用，无法还原。请关闭占用该文件的程序后重试。",
                "无法还原",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"还原文件时发生错误：{ex.Message}", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 重命名选中的内容项
    /// 弹出重命名对话框，用户输入新名称后更新数据库
    /// 支持批量操作（所有选中项使用相同的新名称）
    /// </summary>
    /// <param name="items">要重命名的内容项集合</param>
    [RelayCommand]
    private async Task RenameItemAsync(IList? items)
    {
        if (items is null || items.Count == 0) return;
        
        var selectedItems = items.Cast<ContentItemViewModel>().ToList();
        
        // 单选时走原有逻辑
        if (selectedItems.Count == 1)
        {
            await RenameSingleItemAsync(selectedItems[0]);
            return;
        }
        
        // 批量重命名：弹出对话框显示数量
        var dialog = new RenameContentDialog(selectedItems[0].OriginalFileName)
        {
            Owner = Application.Current.MainWindow,
            Title = $"批量重命名 ({selectedItems.Count} 个项目)"
        };

        ShowDialogWithSound(dialog);
        if (!dialog.IsConfirmed) return;

        var newName = dialog.NewName.Trim();
        if (string.IsNullOrEmpty(newName))
        {
            MessageBox.Show("文件名不能为空", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // 校验文件名是否包含非法字符
        var invalidChars = Path.GetInvalidFileNameChars();
        if (newName.IndexOfAny(invalidChars) >= 0)
        {
            MessageBox.Show("文件名包含非法字符，请重新输入。", "文件名无效",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        
        // 执行批量重命名
        int successCount = 0;
        foreach (var item in selectedItems)
        {
            try
            {
                var renamed = await _contentService.RenameAsync(item.Id, newName);
                if (renamed)
                {
                    successCount++;
                }
                else
                {
                    MessageBox.Show(
                        $"批量操作在第 {successCount + 1} 个项目时失败：重命名 \"{item.OriginalFileName}\" 失败。\n\n已成功重命名 {successCount} 个项目。",
                        "操作失败",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"批量操作在第 {successCount + 1} 个项目时失败：{ex.Message}\n\n已成功重命名 {successCount} 个项目。",
                    "操作失败",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        
        // 重新加载内容列表
        await LoadContentAsync();
        StatusMessage = $"已将 {successCount} 个内容对象重命名为 \"{newName}\"";
    }

    /// <summary>
    /// 重命名单个内容项
    /// </summary>
    private async Task RenameSingleItemAsync(ContentItemViewModel item)
    {
        // 弹出重命名对话框
        var dialog = new RenameContentDialog(item.OriginalFileName)
        {
            Owner = Application.Current.MainWindow
        };

        ShowDialogWithSound(dialog);
        if (!dialog.IsConfirmed) return;

        var newName = dialog.NewName.Trim();
        if (string.IsNullOrEmpty(newName))
        {
            MessageBox.Show("文件名不能为空", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // 校验文件名是否包含非法字符
        var invalidChars = Path.GetInvalidFileNameChars();
        if (newName.IndexOfAny(invalidChars) >= 0)
        {
            MessageBox.Show("文件名包含非法字符，请重新输入。", "文件名无效",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var renamed = await _contentService.RenameAsync(item.Id, newName);
            if (renamed)
            {
                // 重新加载内容列表
                await LoadContentAsync();
                StatusMessage = $"Renamed to \"{newName}\"";
            }
            else
            {
                StatusMessage = "Failed to rename item.";
            }
        }
        catch (Exception ex)
        {
            ShowMessageBoxWithSound($"重命名文件时发生错误：{ex.Message}", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 修改选中内容项的文档栏
    /// 弹出修改文档栏对话框，用户输入新的文档栏名称后更新数据库
    /// 支持批量操作
    /// </summary>
    /// <param name="items">要修改文档栏的内容项集合</param>
    [RelayCommand]
    private async Task ReDocsSectionItemAsync(IList? items)
    {
        if (items is null || items.Count == 0) return;
        
        var selectedItems = items.Cast<ContentItemViewModel>().ToList();
        
        // 单选时走原有逻辑
        if (selectedItems.Count == 1)
        {
            await ReDocsSectionSingleItemAsync(selectedItems[0]);
            return;
        }
        
        // 批量修改文档栏：弹出对话框显示数量
        var dialog = new ReDocsSectionDialog(selectedItems[0].DocsSection)
        {
            Owner = Application.Current.MainWindow,
            Title = $"批量修改文档栏 ({selectedItems.Count} 个项目)"
        };

        ShowDialogWithSound(dialog);
        if (!dialog.IsConfirmed) return;

        var newDocsSection = dialog.NewDocsSection.Trim();
        if (string.IsNullOrEmpty(newDocsSection))
        {
            MessageBox.Show("文档栏不能为空", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // 校验文档栏是否只包含英文、数字
        var isValid = IsDocsSectionValid(newDocsSection);
        if (!isValid)
        {
            return;
        }
        
        // 执行批量修改
        int successCount = 0;
        foreach (var item in selectedItems)
        {
            try
            {
                var updated = await _contentService.UpdateDocsSectionAsync(item.Id, newDocsSection);
                if (updated)
                {
                    successCount++;
                }
                else
                {
                    MessageBox.Show(
                        $"批量操作在第 {successCount + 1} 个项目时失败：修改 \"{item.OriginalFileName}\" 的文档栏失败。\n\n已成功修改 {successCount} 个项目。",
                        "操作失败",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"批量操作在第 {successCount + 1} 个项目时失败：{ex.Message}\n\n已成功修改 {successCount} 个项目。",
                    "操作失败",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        
        // 重新加载内容列表和文档栏选项
        await LoadContentAsync();
        await LoadDocsSectionOptionsAsync();
        StatusMessage = $"已将 {successCount} 个内容对象的文档栏修改为 \"{newDocsSection}\"";
    }

    /// <summary>
    /// 修改单个内容项的文档栏
    /// </summary>
    private async Task ReDocsSectionSingleItemAsync(ContentItemViewModel item)
    {
        // 弹出修改文档栏对话框
        var dialog = new ReDocsSectionDialog(item.DocsSection)
        {
            Owner = Application.Current.MainWindow
        };

        ShowDialogWithSound(dialog);
        if (!dialog.IsConfirmed) return;

        var newDocsSection = dialog.NewDocsSection.Trim();
        if (string.IsNullOrEmpty(newDocsSection))
        {
            MessageBox.Show("文档栏不能为空", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // 校验文档栏是否只包含英文、数字
        var isValid = IsDocsSectionValid(newDocsSection);
        if (!isValid)
        {
            return;
        }

        try
        {
            var updated = await _contentService.UpdateDocsSectionAsync(item.Id, newDocsSection);
            if (updated)
            {
                // 重新加载内容列表
                await LoadContentAsync();
                // 重新加载文档栏选项列表
                await LoadDocsSectionOptionsAsync();

                StatusMessage = $"Updated DocsSection to \"{newDocsSection}\"";
            }
            else
            {
                StatusMessage = "Failed to update DocsSection.";
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"修改文档栏时发生错误：{ex.Message}", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 校验文档栏是否只包含英文、数字
    /// </summary>
    /// <param name="docsSection">文档栏名称</param>
    /// <returns>如果只包含英文、数字返回 true，否则返回 false</returns>
    private static bool IsDocsSectionValid(string docsSection)
    {
        // 只允许英文、数字
        return System.Text.RegularExpressions.Regex.IsMatch(docsSection, @"^[a-zA-Z0-9]+$");
    }

    /// <summary>
    /// 创建 Markdown 文件到本地目录
    /// 弹出对话框让用户输入文件名和内容，确认后写入文件
    /// 创建成功后提示用户，并可选择打开文件所在目录
    /// </summary>
    [RelayCommand]
    private void CreateMarkdownFile()
    {
        // 弹出创建对话框
        var dialog = new CreateMarkdownDialog
        {
            Owner = Application.Current.MainWindow
        };
        ShowDialogWithSound(dialog);
        if (dialog.DialogResult != true) return;

        try
        {
            var fileName = dialog.FileName;
            var content = dialog.MarkdownContent;

            // 自动补充 .md 后缀
            if (!fileName.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            {
                fileName += ".md";
            }

            // 校验文件名是否包含非法字符
            var invalidChars = Path.GetInvalidFileNameChars();
            if (fileName.IndexOfAny(invalidChars) >= 0)
            {
                MessageBox.Show("文件名包含非法字符，请重新输入。", "文件名无效",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 确保输出目录存在
            var outputDir = PathHelper.GetMarkdownCreatePath();
            Directory.CreateDirectory(outputDir);

            // 写入文件（直接写入用户输入的内容，不做任何解析）
            var filePath = Path.Combine(outputDir, fileName);
            File.WriteAllText(filePath, content);

            // 弹窗提示成功，询问是否打开所在目录
            var result = MessageBox.Show(
                $"Markdown 文件创建成功！\n\n文件路径：{filePath}\n\n是否打开文件所在目录？",
                "创建成功",
                MessageBoxButton.YesNo,
                MessageBoxImage.Information);

            if (result == MessageBoxResult.Yes)
            {
                ProcessHelper.OpenContainingFolder(filePath);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"创建文件时发生错误：{ex.Message}", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 浏览MDX文档路径
    /// </summary>
    [RelayCommand]
    private void BrowseMdxDocumentPath()
    {
        var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "选择MDX文档保存路径",
            SelectedPath = MdxDocumentPath
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            MdxDocumentPath = dialog.SelectedPath;
        }
    }

    /// <summary>
    /// 打开MDX文档路径
    /// </summary>
    [RelayCommand]
    private void OpenMdxDocumentPath()
    {
        try
        {
            if (Directory.Exists(MdxDocumentPath))
            {
                ProcessHelper.OpenContainingFolder(MdxDocumentPath);
            }
            else
            {
                MessageBox.Show("路径不存在，请先创建目录。", "操作失败",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"打开路径时发生错误：{ex.Message}", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 浏览MDX图片路径
    /// </summary>
    [RelayCommand]
    private void BrowseMdxImagePath()
    {
        var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "选择MDX图片保存路径",
            SelectedPath = MdxImagePath
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            MdxImagePath = dialog.SelectedPath;
        }
    }

    /// <summary>
    /// 打开MDX图片路径
    /// </summary>
    [RelayCommand]
    private void OpenMdxImagePath()
    {
        try
        {
            if (Directory.Exists(MdxImagePath))
            {
                ProcessHelper.OpenContainingFolder(MdxImagePath);
            }
            else
            {
                MessageBox.Show("路径不存在，请先创建目录。", "操作失败",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"打开路径时发生错误：{ex.Message}", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 浏览Python解释器路径
    /// </summary>
    [RelayCommand]
    private void BrowsePythonInterpreterPath()
    {
        var dialog = new System.Windows.Forms.OpenFileDialog
        {
            Title = "选择Python解释器",
            Filter = "Python Executable (*.exe)|*.exe",
            InitialDirectory = Path.GetDirectoryName(PythonInterpreterPath) ?? Environment.CurrentDirectory
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            PythonInterpreterPath = dialog.FileName;
        }
    }

    /// <summary>
    /// 打开Python解释器路径
    /// </summary>
    [RelayCommand]
    private void OpenPythonInterpreterPath()
    {
        try
        {
            var directory = Path.GetDirectoryName(PythonInterpreterPath);
            if (directory != null && Directory.Exists(directory))
            {
                ProcessHelper.OpenContainingFolder(directory);
            }
            else
            {
                MessageBox.Show("路径不存在。", "操作失败",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"打开路径时发生错误：{ex.Message}", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 浏览还原路径
    /// </summary>
    [RelayCommand]
    private void BrowseRestorePath()
    {
        var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "选择还原路径",
            SelectedPath = RestorePath
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            RestorePath = dialog.SelectedPath;
        }
    }

    /// <summary>
    /// 打开还原路径
    /// </summary>
    [RelayCommand]
    private void OpenRestorePath()
    {
        try
        {
            if (Directory.Exists(RestorePath))
            {
                ProcessHelper.OpenContainingFolder(RestorePath);
            }
            else
            {
                MessageBox.Show("路径不存在，请先创建目录。", "操作失败",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"打开路径时发生错误：{ex.Message}", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 执行Python脚本1
    /// </summary>
    [RelayCommand]
    private void ExecutePythonScript1()
    {
        var scriptPath = "C:\\project\\xiaokeer-discover\\public\\py_script\\build_and_commit_mdx.py";
        var dialog = new PythonScriptDialog(scriptPath, PythonInterpreterPath)
        {
            Owner = Application.Current.MainWindow
        };
        ShowDialogWithSound(dialog);
    }

    /// <summary>
    /// 执行Python脚本2
    /// </summary>
    [RelayCommand]
    private void ExecutePythonScript2()
    {
        var scriptPath = "C:\\Users\\Administrator\\Desktop\\python_test\\japanese_hello.py";
        var dialog = new PythonScriptDialog(scriptPath, PythonInterpreterPath)
        {
            Owner = Application.Current.MainWindow
        };
        ShowDialogWithSound(dialog);
    }

    /// <summary>
    /// 执行Python脚本3
    /// </summary>
    [RelayCommand]
    private void ExecutePythonScript3()
    {
        var scriptPath = "C:\\Users\\Administrator\\Desktop\\python_test\\english_hello.py";
        var dialog = new PythonScriptDialog(scriptPath, PythonInterpreterPath)
        {
            Owner = Application.Current.MainWindow
        };
        ShowDialogWithSound(dialog);
    }

    /// <summary>
    /// 根据图片文件夹创建MD文件
    /// 用户选择一个图片文件夹后，程序会创建一个包含md文件和图片文件夹的新目录
    /// md文件中会引用所有图片
    /// </summary>
    [RelayCommand]
    private void CreateMdByImgsDir()
    {
        // 弹出文件夹选择对话框
        var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "选择图片文件夹",
            ShowNewFolderButton = false
        };

        // 设置上次选择的路径的父目录（如果有）
        if (!string.IsNullOrEmpty(_lastSelectedImagePath))
        {
            try
            {
                var parentDirectory2 = Directory.GetParent(_lastSelectedImagePath)?.FullName;
                if (!string.IsNullOrEmpty(parentDirectory2) && Directory.Exists(parentDirectory2))
                {
                    dialog.SelectedPath = parentDirectory2;
                }
            }
            catch
            {
                // 获取父目录失败时，使用默认路径
            }
        }

        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;

        var sourceFolderPath = dialog.SelectedPath;

        // 记住本次选择的路径
        _lastSelectedImagePath = sourceFolderPath;
        var folderName = Path.GetFileName(sourceFolderPath.TrimEnd(Path.DirectorySeparatorChar));

        // 获取文件夹中的所有图片文件
        var imageExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
        var imageFiles = Directory.GetFiles(sourceFolderPath, "*", SearchOption.TopDirectoryOnly)
            .Where(f => imageExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .OrderBy(f => f)
            .ToArray();

        // 生成uuid并去掉连字符
        var uuid = Guid.NewGuid().ToString("N");

        // 创建输出目录
        var outputBasePath = PathHelper.GetCreateMdByImgsDirPath();
        Directory.CreateDirectory(outputBasePath);

        // 创建新文件夹：原文件夹名称_uuid
        var newFolderName = $"{folderName}_{uuid}";
        var newFolderPath = Path.Combine(outputBasePath, newFolderName);
        Directory.CreateDirectory(newFolderPath);

        // 创建图片文件夹：使用随机uuid
        var imageFolderName = Guid.NewGuid().ToString("N");
        var imageFolderPath = Path.Combine(newFolderPath, imageFolderName);
        Directory.CreateDirectory(imageFolderPath);

        // 创建md文件
        var mdFileName = $"{folderName}.md";
        var mdFilePath = Path.Combine(newFolderPath, mdFileName);

        // 生成md内容
        var mdContentBuilder = new StringBuilder();
        foreach (var imageFile in imageFiles)
        {
            var originalImageName = Path.GetFileName(imageFile);
            var sanitizedImageName = SanitizeFileName(originalImageName);
            mdContentBuilder.AppendLine(sanitizedImageName);
            mdContentBuilder.AppendLine($"![{sanitizedImageName}](./{imageFolderName}/{sanitizedImageName})");
        }

        // 写入md文件
        File.WriteAllText(mdFilePath, mdContentBuilder.ToString());

        // 复制图片到新文件夹
        foreach (var imageFile in imageFiles)
        {
            var originalImageName = Path.GetFileName(imageFile);
            var sanitizedImageName = SanitizeFileName(originalImageName);
            var destPath = Path.Combine(imageFolderPath, sanitizedImageName);
            File.Copy(imageFile, destPath, true);
        }

        // 重命名原文件夹，添加 "_toMDok" 后缀
        var parentDirectory = Directory.GetParent(sourceFolderPath)?.FullName;
        if (parentDirectory != null)
        {
            var newSourceFolderName = $"{folderName}_toMDok";
            var newSourceFolderPath = Path.Combine(parentDirectory, newSourceFolderName);

            try
            {
                Directory.Move(sourceFolderPath, newSourceFolderPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"重命名原文件夹失败：{ex.Message}", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // 弹窗提示成功，询问是否打开所在目录
        var result = MessageBox.Show(
            $"MD文件创建成功！\n\n文件夹：{newFolderPath}\n包含 {imageFiles.Length} 张图片\n原文件夹已重命名为 {folderName}_toMDok\n\n是否打开新文件夹？",
            "创建成功",
            MessageBoxButton.YesNo,
            MessageBoxImage.Information);

        if (result == MessageBoxResult.Yes)
        {
            ProcessHelper.OpenContainingFolder(newFolderPath);
        }
    }

    /// <summary>
    /// 清理文件名，只保留中文和英文字符
    /// </summary>
    /// <param name="fileName">原始文件名</param>
    /// <returns>清理后的文件名</returns>
    private static string SanitizeFileName(string fileName)
    {
        var nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);

        // 只保留中文和英文字符
        var sanitized = System.Text.RegularExpressions.Regex.Replace(nameWithoutExt, @"[^\u4e00-\u9fa5a-zA-Z]", "");

        return $"{sanitized}{extension}";
    }

    /// <summary>
    /// 同步 MDX 文件
    /// 弹出确认对话框，用户确认后将 MD 文件转储为 MDX 文件
    /// 支持批量操作
    /// </summary>
    /// <param name="items">要同步 MDX 的内容项集合</param>
    [RelayCommand]
    private async Task SyncMdxAsync(IList? items)
    {
        if (items is null || items.Count == 0) return;
        
        var selectedItems = items.Cast<ContentItemViewModel>().ToList();
        
        // 过滤出 MD 文件
        var mdItems = selectedItems.Where(i => i.FileExtension == ".md").ToList();
        
        if (mdItems.Count == 0)
        {
            MessageBox.Show("选中的项目中没有 Markdown 文件。", "不支持的操作",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        
        // 单选时走原有逻辑
        if (mdItems.Count == 1)
        {
            await SyncSingleMdxAsync(mdItems[0]);
            return;
        }
        
        // 批量同步：弹出确认对话框
        var result = MessageBox.Show(
            $"确定要将选中的 {mdItems.Count} 个 MD 文件转储为 MDX 格式吗？",
            "批量同步MDX确认",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes) return;
        
        // 执行批量同步
        int successCount = 0;
        foreach (var item in mdItems)
        {
            try
            {
                var docsSection = item.DocsSection ?? "defaultDocsSection";
                var fileNameWithoutExt = Path.GetFileNameWithoutExtension(item.Id.ToString());
                var mdxFileName = fileNameWithoutExt + ".mdx";
                var mdxFilePath = Path.Combine(MdxDocumentPath, docsSection, mdxFileName);

                // 确保目标目录存在
                Directory.CreateDirectory(Path.GetDirectoryName(mdxFilePath));

                await PerformMdxExportAsync(item, mdxFilePath);
                successCount++;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"批量操作在第 {successCount + 1} 个项目时失败：{ex.Message}\n\n已成功转储 {successCount} 个项目。",
                    "操作失败",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        
        await LoadContentAsync();
        StatusMessage = $"已成功转储 {successCount} 个 MD 文件为 MDX 格式";
    }

    /// <summary>
    /// 同步单个 MDX 文件
    /// </summary>
    private async Task SyncSingleMdxAsync(ContentItemViewModel item)
    {
        // 拼接 MDX 文件路径
        var docsSection = item.DocsSection ?? "defaultDocsSection";
        var fileNameWithoutExt = Path.GetFileNameWithoutExtension(item.Id.ToString());
        var mdxFileName = fileNameWithoutExt + ".mdx";
        var mdxFilePath = Path.Combine(MdxDocumentPath, docsSection, mdxFileName);

        // 确保目标目录存在
        Directory.CreateDirectory(Path.GetDirectoryName(mdxFilePath));

        // 弹出确认对话框
        var dialog = new SyncMdxDialog(item.MdxExportStatusDisplay, mdxFilePath, async () =>
        {
            await PerformMdxExportAsync(item, mdxFilePath);
        })
        {
            Owner = Application.Current.MainWindow
        };

        ShowDialogWithSound(dialog);

        // 如果用户确认了转储，刷新列表
        if (dialog.IsConfirmed)
        {
            await LoadContentAsync();
        }
    }

    /// <summary>
    /// 执行 MDX 转储操作
    /// 自动在 MD 内容前添加 Frontmatter（title = OriginalFileName, section = DocsSection）
    /// 同时处理图片文件夹复制和图片引用路径转换
    /// </summary>
    /// <param name="item">内容项</param>
    /// <param name="mdxFilePath">目标 MDX 文件路径</param>
    private async Task PerformMdxExportAsync(ContentItemViewModel item, string mdxFilePath)
    {
        try
        {
            // 读取源 MD 文件内容
            var mdFilePath = _fileStorageService.GetAbsolutePath(item.StorageRelativePath);
            var mdContent = await File.ReadAllTextAsync(mdFilePath);

            // 获取 MD 图片文件夹路径（与 MD 文件同级目录，命名为 {uuid}_img）
            var mdImageFolderPath = GetMdImageFolderPath(mdFilePath);

            // 如果图片文件夹存在，复制到 MDX 图片目标路径
            if (Directory.Exists(mdImageFolderPath))
            {
                var imageFolderName = Path.GetFileName(mdImageFolderPath);
                var targetImageFolderPath = Path.Combine(MdxImagePath, imageFolderName);

                // 直接覆盖：先删除已存在的目标文件夹
                if (Directory.Exists(targetImageFolderPath))
                {
                    Directory.Delete(targetImageFolderPath, true);
                }

                // 复制图片文件夹到目标位置
                CopyDirectory(mdImageFolderPath, targetImageFolderPath);
            }

            // 转换图片引用路径：将 "./" 开头替换为 "/"（MD 使用相对路径，MDX 使用绝对路径）
            var convertedMdContent = ConvertImagePathsForMdx(mdContent);

            // 生成 Frontmatter（title 使用原始文件名，section 使用文档栏）
            // OriginalFileName 已不含后缀，直接使用
            var title = item.OriginalFileName;
            var section = item.DocsSection ?? "";
            var frontmatter = GenerateFrontmatter(title, section);

            // 组合 Frontmatter 和转换后的 MD 内容
            var mdxContent = frontmatter + convertedMdContent;

            // 校验组合后的 MDX 内容是否合法（使用 Node.js MDX 编译器验证）
            var (isValid, errorMessage) = await ValidateMdxContentAsync(mdxContent);

            if (!isValid)
            {
                MessageBox.Show(errorMessage, "校验失败",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 写入 MDX 文件
            await File.WriteAllTextAsync(mdxFilePath, mdxContent, System.Text.Encoding.UTF8);

            ShowMessageBoxWithSound("转储成功", "操作成功",
                MessageBoxButton.OK, MessageBoxImage.Information);

            // 重新加载内容列表
            await LoadContentAsync();
        }
        catch (Exception ex)
        {
            ShowMessageBoxWithSound($"转储失败, 错误信息为: {ex.Message}", "操作失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 获取 MD 文件对应的图片文件夹路径
    /// 图片文件夹与 MD 文件同级目录，命名规则为 {uuid}_img
    /// </summary>
    /// <param name="mdFilePath">MD 文件的绝对路径</param>
    /// <returns>图片文件夹的绝对路径</returns>
    private static string GetMdImageFolderPath(string mdFilePath)
    {
        // 获取 MD 文件所在目录
        var directory = Path.GetDirectoryName(mdFilePath)!;
        // 获取文件名（不含扩展名），即 UUID
        var fileNameWithoutExt = Path.GetFileNameWithoutExtension(mdFilePath);
        // 拼接图片文件夹路径：{directory}/{uuid}_img
        return Path.Combine(directory, $"{fileNameWithoutExt}_img");
    }

    /// <summary>
    /// 转换 MD 内容中的图片引用路径，使其适用于 MDX
    /// MD 中使用相对路径 "./{uuid}_img/xxx.png"，MDX 中需要使用 "/{uuid}_img/xxx.png"
    /// </summary>
    /// <param name="mdContent">原始 MD 内容</param>
    /// <returns>转换后的内容</returns>
    private static string ConvertImagePathsForMdx(string mdContent)
    {
        // 匹配 Markdown 图片语法中以 "./" 开头的路径：![alt](./xxx)
        // 将 "./" 替换为 "/"
        var markdownImagePattern = @"(!\[[^\]]*\]\()(\.\/)([^)]+\))";
        var convertedContent = System.Text.RegularExpressions.Regex.Replace(
            mdContent,
            markdownImagePattern,
            "$1/$3");

        // 匹配 HTML img 标签中以 "./" 开头的 src 属性：<img src="./xxx" />
        var htmlImagePattern = @"(<img\s+[^>]*?src\s*=\s*[""'])(\./)([^""']+[""'][^>]*/?\s*>)";
        convertedContent = System.Text.RegularExpressions.Regex.Replace(
            convertedContent,
            htmlImagePattern,
            "$1/$3",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        return convertedContent;
    }

    /// <summary>
    /// 递归复制目录及其所有内容
    /// </summary>
    /// <param name="sourceDir">源目录路径</param>
    /// <param name="targetDir">目标目录路径</param>
    private static void CopyDirectory(string sourceDir, string targetDir)
    {
        // 创建目标目录
        Directory.CreateDirectory(targetDir);

        // 复制所有文件
        foreach (var file in Directory.GetFiles(sourceDir))
        {
            var fileName = Path.GetFileName(file);
            var targetFilePath = Path.Combine(targetDir, fileName);
            File.Copy(file, targetFilePath, true);
        }

        // 递归复制子目录
        foreach (var subDir in Directory.GetDirectories(sourceDir))
        {
            var subDirName = Path.GetFileName(subDir);
            var targetSubDir = Path.Combine(targetDir, subDirName);
            CopyDirectory(subDir, targetSubDir);
        }
    }

    /// <summary>
    /// 生成 MDX Frontmatter
    /// 基于 xiaokeer-discover 项目 Velite 配置中 docs 集合的 schema 定义
    /// </summary>
    /// <param name="title">标题（必需字段）</param>
    /// <param name="section">文档栏（可选字段）</param>
    /// <returns>格式化的 Frontmatter 字符串（包含换行符）</returns>
    private static string GenerateFrontmatter(string title, string section)
    {
        var sb = new StringBuilder();
        sb.AppendLine("---");
        sb.AppendLine($"title: \"{EscapeYamlString(title)}\"");

        // 只有当 section 非空时才添加
        if (!string.IsNullOrWhiteSpace(section))
        {
            sb.AppendLine($"section: \"{EscapeYamlString(section)}\"");
        }

        sb.AppendLine("---");
        sb.AppendLine(); // 在 Frontmatter 后添加空行
        return sb.ToString();
    }

    /// <summary>
    /// 转义 YAML 字符串中的特殊字符
    /// </summary>
    /// <param name="value">原始字符串</param>
    /// <returns>转义后的字符串</returns>
    private static string EscapeYamlString(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        // 转义双引号和反斜杠
        return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }

    /// <summary>
    /// 比较原始 MD 文件和 MDX 文件的内容是否一致
    /// 使用哈希比较法，从 MDX 中去除 Frontmatter 后比较 Markdown 内容
    /// </summary>
    /// <param name="originalMdFilePath">原始 MD 文件路径</param>
    /// <param name="mdxFilePath">MDX 文件路径</param>
    /// <returns>true 表示内容一致（同步），false 表示内容不一致（不同步）</returns>
    private static bool MdAndMdxCompare(string originalMdFilePath, string mdxFilePath)
    {
        try
        {
            // 读取并规范化 MD 内容
            var mdContent = File.ReadAllText(originalMdFilePath, Encoding.UTF8);
            var normalizedMd = NormalizeContent(mdContent);

            // 读取并规范化 MDX 内容（去除 Frontmatter）
            var mdxContent = File.ReadAllText(mdxFilePath, Encoding.UTF8);
            var normalizedMdx = ExtractMarkdownFromMdx(mdxContent);

            // 比较哈希值
            return ComputeHash(normalizedMd) == ComputeHash(normalizedMdx);
        }
        catch
        {
            // 文件读取失败时认为不同步
            return false;
        }
    }

    /// <summary>
    /// 从 MDX 内容中提取去除 Frontmatter 后的 Markdown 内容
    /// Frontmatter 格式：开头为 ---，中间为 YAML 数据，结尾为 ---
    /// </summary>
    /// <param name="mdxContent">MDX 文件完整内容</param>
    /// <returns>去除 Frontmatter 后的 Markdown 内容</returns>
    private static string ExtractMarkdownFromMdx(string mdxContent)
    {
        // 统一换行符为 \n
        var normalized = mdxContent.Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = normalized.Split('\n');

        // 检测是否存在 Frontmatter（第一行为 ---）
        if (lines.Length == 0 || lines[0].Trim() != "---")
        {
            return NormalizeContent(mdxContent);
        }

        // 查找 Frontmatter 的结束位置（第二个 ---）
        int skipLines = 1;
        bool foundEnd = false;
        for (int i = 1; i < lines.Length; i++)
        {
            if (lines[i].Trim() == "---")
            {
                skipLines = i + 1;
                foundEnd = true;
                break;
            }
        }

        // 如果没有找到 Frontmatter 结束标记，说明不是标准 Frontmatter 格式
        if (!foundEnd)
        {
            return NormalizeContent(mdxContent);
        }

        // 提取 Frontmatter 后的内容并规范化
        var markdown = string.Join("\n", lines.Skip(skipLines));
        return NormalizeContent(markdown);
    }

    /// <summary>
    /// 规范化文本内容：统一换行符、去除首尾空行、去除 BOM
    /// </summary>
    /// <param name="content">原始文本内容</param>
    /// <returns>规范化后的内容</returns>
    private static string NormalizeContent(string content)
    {
        if (string.IsNullOrEmpty(content))
            return string.Empty;

        // 统一换行符为 \n
        var normalized = content.Replace("\r\n", "\n").Replace('\r', '\n');

        // 去除首尾空行
        normalized = normalized.Trim('\n');

        // 3. 忽略英文句点（中文句号同理可把 。加进去）
        normalized = normalized.Replace(".", "");

        return normalized;
    }

    /// <summary>
    /// 计算文本内容的 SHA256 哈希值
    /// </summary>
    /// <param name="content">文本内容</param>
    /// <returns>十六进制哈希字符串</returns>
    private static string ComputeHash(string content)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(content);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hash);
    }

    /// <summary>
    /// 使用 Node.js MDX 编译器验证 MDX 内容是否合法
    /// 调用 scripts/validate-mdx.mjs 脚本，该脚本使用与 xiaokeer-discover 项目相同的 @mdx-js/mdx 编译器
    /// </summary>
    /// <param name="mdxContent">MDX 文件内容（包含 Frontmatter）</param>
    /// <returns>校验结果，第一个参数表示是否合法，第二个参数表示错误信息</returns>
    private static async Task<(bool isValid, string errorMessage)> ValidateMdxContentAsync(string mdxContent)
    {
        // 检查内容是否为空
        if (string.IsNullOrWhiteSpace(mdxContent))
        {
            return (false, "MDX 内容不能为空");
        }

        try
        {
            // 获取脚本路径（相对于应用程序目录）
            var appDirectory = AppDomain.CurrentDomain.BaseDirectory;
            var scriptsDirectory = Path.Combine(appDirectory, "scripts");
            scriptsDirectory = Path.Combine("C:\\project\\xiaokeer-cms", "scripts");
            
            var scriptPath = Path.Combine(scriptsDirectory, "validate-mdx.mjs");

            // 检查脚本是否存在
            if (!File.Exists(scriptPath))
            {
                return (false, $"MDX 验证脚本不存在: {scriptPath}，请确保已运行 npm install");
            }

            // 检查 node_modules 是否存在
            var nodeModulesPath = Path.Combine(scriptsDirectory, "node_modules");
            if (!Directory.Exists(nodeModulesPath))
            {
                return (false, $"Node.js 依赖未安装，请在 scripts 目录下运行 npm install");
            }

            // 创建进程启动信息
            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "node",
                Arguments = $"\"{scriptPath}\" --stdin",
                WorkingDirectory = scriptsDirectory,
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardInputEncoding = Encoding.UTF8,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            using var process = new System.Diagnostics.Process { StartInfo = startInfo };
            process.Start();

            // 将 MDX 内容写入标准输入
            await process.StandardInput.WriteAsync(mdxContent);
            process.StandardInput.Close();

            // 读取输出
            var stdout = await process.StandardOutput.ReadToEndAsync();
            var stderr = await process.StandardError.ReadToEndAsync();

            // 等待进程完成（设置超时 30 秒）
            var completed = process.WaitForExit(30000);
            if (!completed)
            {
                process.Kill();
                return (false, "MDX 验证超时（30秒）");
            }

            // 检查退出码
            if (process.ExitCode == 0)
            {
                return (true, "");
            }

            // 解析错误信息
            var errorOutput = !string.IsNullOrWhiteSpace(stderr) ? stderr : stdout;
            try
            {
                // 尝试解析 JSON 错误
                var errorJson = System.Text.Json.JsonDocument.Parse(errorOutput);
                if (errorJson.RootElement.TryGetProperty("error", out var errorProp))
                {
                    return (false, errorProp.GetString() ?? "未知验证错误");
                }
            }
            catch
            {
                // JSON 解析失败，直接返回原始错误
            }

            return (false, !string.IsNullOrWhiteSpace(errorOutput) ? errorOutput.Trim() : "MDX 验证失败");
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return (false, "未找到 Node.js，请确保已安装 Node.js 并添加到 PATH 环境变量");
        }
        catch (Exception ex)
        {
            return (false, $"MDX 验证过程出错: {ex.Message}");
        }
    }

    /// <summary>
    /// 获取内容项的 MDX 转储状态
    /// 根据 MDX 文档路径配置、DocsSection、OriginalFileName 和文件扩展名判断状态
    /// </summary>
    /// <param name="item">内容项实体</param>
    /// <param name="mdFilePath">原始 MD 文件路径</param>
    /// <param name="mdxDocumentPath">MDX 文档路径配置</param>
    /// <returns>MDX 转储状态</returns>
    private static MdxExportStatus GetMdxExportStatus(ContentItem item, string mdFilePath, string mdxDocumentPath)
    {
        // 1. 不支持 MDX：文件后缀不是 .md
        if (item.FileExtension != ".md")
        {
            return MdxExportStatus.NotSupported;
        }

        // 2. MDX 不存在：拼接路径并判断文件是否存在
        var docsSection = item.DocsSection ?? "defaultDocsSection";

        var fileNameWithoutExt = Path.GetFileNameWithoutExtension(item.Id.ToString());
        var mdxFileName = fileNameWithoutExt + ".mdx";
        
        // 拼接路径：mdx路径 + DocsSection + 文件名
        var mdxFilePath = Path.Combine(mdxDocumentPath, docsSection, mdxFileName);

        if (!File.Exists(mdxFilePath))
        {
            return MdxExportStatus.MdxNotExists;
        }

        // 3. MDX 存在但不同步：调用 MdAndMdxCompare 判断
        var isSynced = MdAndMdxCompare(mdFilePath, mdxFilePath);

        if (!isSynced)
        {
            return MdxExportStatus.MdxOutOfSync;
        }

        // 4. MDX 存在且同步
        return MdxExportStatus.MdxSynced;
    }

    /// <summary>
    /// 根据文件扩展名分类文件夹中的文件
    /// 用户选择一个文件夹后，程序会根据文件扩展名创建子文件夹并移动文件
    /// </summary>
    [RelayCommand]
    private void ClassifyDirByExt()
    {
        // 弹出文件夹选择对话框
        var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "选择要分类的文件夹",
            ShowNewFolderButton = false
        };

        // 设置上次选择的路径的父目录（如果有）
        if (!string.IsNullOrEmpty(_lastSelectedImagePath))
        {
            try
            {
                var parentDirectory = Directory.GetParent(_lastSelectedImagePath)?.FullName;
                if (!string.IsNullOrEmpty(parentDirectory) && Directory.Exists(parentDirectory))
                {
                    dialog.SelectedPath = parentDirectory;
                }
            }
            catch
            {
                // 获取父目录失败时，使用默认路径
            }
        }

        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;

        var sourceFolderPath = dialog.SelectedPath;

        // 记住本次选择的路径
        _lastSelectedImagePath = sourceFolderPath;

        // 获取文件夹中的一级文件（不包括子文件夹）
        var files = Directory.GetFiles(sourceFolderPath, "*", SearchOption.TopDirectoryOnly);

        // 按扩展名分组
        var filesByExtension = new Dictionary<string, List<string>>();
        var totalFiles = 0;
        var skippedFiles = 0;

        foreach (var file in files)
        {
            totalFiles++;

            // 获取文件扩展名（小写，包含点号）
            var extension = Path.GetExtension(file).ToLowerInvariant();

            // 忽略没有扩展名的文件
            if (string.IsNullOrEmpty(extension))
            {
                skippedFiles++;
                continue;
            }

            // 添加到对应扩展名的分组
            if (!filesByExtension.ContainsKey(extension))
            {
                filesByExtension[extension] = new List<string>();
            }
            filesByExtension[extension].Add(file);
        }

        // 如果没有有效文件，提示用户
        if (filesByExtension.Count == 0)
        {
            MessageBox.Show("该文件夹中没有可分类的文件（没有扩展名的文件已被忽略）", "提示",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        // 处理每个扩展名的文件
        var successCount = 0;
        var failedCount = 0;
        var errorMessages = new List<string>();

        foreach (var kvp in filesByExtension)
        {
            var extension = kvp.Key;
            var extensionFiles = kvp.Value;

            // 创建子文件夹（去掉扩展名开头的点号）
            var folderName = extension.TrimStart('.');
            var targetFolderPath = Path.Combine(sourceFolderPath, folderName);
            Directory.CreateDirectory(targetFolderPath);

            // 移动文件到子文件夹
            foreach (var file in extensionFiles)
            {
                var fileName = Path.GetFileName(file);
                var targetFilePath = Path.Combine(targetFolderPath, fileName);

                try
                {
                    // 如果目标位置已存在同名文件，则重命名（格式：文件名_1）
                    var counter = 1;
                    while (File.Exists(targetFilePath))
                    {
                        var fileNameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
                        var fileExtension = Path.GetExtension(fileName);
                        var newFileName = $"{fileNameWithoutExt}_{counter}{fileExtension}";
                        targetFilePath = Path.Combine(targetFolderPath, newFileName);
                        counter++;
                    }

                    // 移动文件
                    File.Move(file, targetFilePath);
                    successCount++;
                }
                catch (Exception ex)
                {
                    failedCount++;
                    errorMessages.Add($"移动文件 {fileName} 失败: {ex.Message}");
                }
            }
        }

        // 构建详细统计信息
        var statsBuilder = new StringBuilder();
        statsBuilder.AppendLine("文件分类完成！");
        statsBuilder.AppendLine();
        statsBuilder.AppendLine($"总计扫描文件：{totalFiles}");
        statsBuilder.AppendLine($"忽略（无扩展名）：{skippedFiles}");
        statsBuilder.AppendLine($"成功移动：{successCount}");
        statsBuilder.AppendLine($"失败：{failedCount}");
        statsBuilder.AppendLine();
        statsBuilder.AppendLine("按扩展名分类统计：");

        foreach (var kvp in filesByExtension.OrderBy(x => x.Key))
        {
            var extension = kvp.Key;
            var count = kvp.Value.Count;
            var movedCount = Math.Min(count, kvp.Value.Count(f => !errorMessages.Any(e => e.Contains(Path.GetFileName(f)))));
            statsBuilder.AppendLine($"  {extension}: {count} 个文件");
        }

        // 如果有错误，添加错误信息
        if (errorMessages.Count > 0)
        {
            statsBuilder.AppendLine();
            statsBuilder.AppendLine("错误信息：");
            foreach (var error in errorMessages.Take(10)) // 最多显示 10 条错误
            {
                statsBuilder.AppendLine($"  - {error}");
            }
            if (errorMessages.Count > 10)
            {
                statsBuilder.AppendLine($"  ... 还有 {errorMessages.Count - 10} 个错误未显示");
            }
        }

        // 弹窗显示详细统计
        MessageBox.Show(statsBuilder.ToString(), "文件分类统计",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    /// <summary>
    /// TXT转MD命令
    /// 将选定文件夹中的所有TXT文件重命名为MD文件
    /// </summary>
    [RelayCommand]
    private void ConvertTxtToMd()
    {
        // 弹出文件夹选择对话框，默认从桌面开始
        var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "选择包含TXT文件的文件夹",
            ShowNewFolderButton = false
        };

        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;

        var selectedFolder = dialog.SelectedPath;

        // 递归遍历所有txt文件
        List<string> txtFiles;
        try
        {
            txtFiles = Directory.GetFiles(selectedFolder, "*.txt", SearchOption.AllDirectories).ToList();
        }
        catch (Exception ex)
        {
            ShowMessageBoxWithSound($"无法读取文件夹：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        if (txtFiles.Count == 0)
        {
            ShowMessageBoxWithSound("所选文件夹中没有TXT文件", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        // 显示确认对话框
        var confirmDialog = new TxtToMdConfirmDialog(selectedFolder, txtFiles.Count);
        ShowDialogWithSound(confirmDialog);

        if (!confirmDialog.IsConfirmed) return;

        // 执行转换
        var successCount = 0;

        foreach (var txtFile in txtFiles)
        {
            try
            {
                var mdFilePath = Path.ChangeExtension(txtFile, ".md");

                // 检查目标文件是否已存在
                if (File.Exists(mdFilePath))
                {
                    File.Delete(mdFilePath);
                }

                File.Move(txtFile, mdFilePath);
                successCount++;
            }
            catch (Exception ex)
            {
                // 遇到失败，立即停止
                ShowMessageBoxWithSound(
                    $"转换失败：{Path.GetFileName(txtFile)}\n\n原因：{ex.Message}\n\n已成功转换 {successCount} 个文件",
                    "转换失败",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }

        // 显示成功提示
        ShowMessageBoxWithSound(
            $"转换完成！\n\n成功转换 {successCount} 个TXT文件为MD文件",
            "转换完成",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    /// <summary>
    /// 显示对话框并播放对话框打开音效
    /// </summary>
    private void ShowDialogWithSound(Window dialog)
    {
        SoundEffectManager.Instance.PlayDialogOpen();
        dialog.ShowDialog();
    }

    /// <summary>
    /// 显示对话框并播放对话框打开音效（异步版本）
    /// </summary>
    private void ShowDialogWithSoundAsync(Window dialog)
    {
        SoundEffectManager.Instance.PlayDialogOpen();
        dialog.ShowDialog();
    }

    /// <summary>
    /// 显示消息框并播放相应音效
    /// </summary>
    private void ShowMessageBoxWithSound(string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon)
    {
        switch (icon)
        {
            case MessageBoxImage.Error:
                SoundEffectManager.Instance.PlayError();
                break;
            case MessageBoxImage.Warning:
                SoundEffectManager.Instance.PlayWarning();
                break;
            case MessageBoxImage.Information:
                SoundEffectManager.Instance.PlaySuccess();
                break;
            default:
                SoundEffectManager.Instance.PlayInfo();
                break;
        }
        MessageBox.Show(messageBoxText, caption, button, icon);
    }
}
