using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace XiaokeerCms.Views;

/// <summary>
/// SyncMDX 确认对话框，用于确认 MDX 转储操作
/// </summary>
public partial class SyncMdxDialog : Window
{
    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="mdxStatus">当前 MDX 转储状态显示文本</param>
    /// <param name="mdxFilePath">目标 MDX 文件完整路径</param>
    /// <param name="onConfirm">确认转储回调</param>
    public SyncMdxDialog(string mdxStatus, string mdxFilePath, Action onConfirm)
    {
        InitializeComponent();
        
        // 设置状态显示
        StatusTextBlock.Text = mdxStatus;
        
        // 设置 MDX 文件路径
        MdxPathTextBlock.Text = mdxFilePath;
        
        _onConfirm = onConfirm;
        _mdxFilePath = mdxFilePath;
    }

    /// <summary>
    /// 目标 MDX 文件路径
    /// </summary>
    private readonly string _mdxFilePath;

    /// <summary>
    /// 确认转储回调
    /// </summary>
    private readonly Action _onConfirm;

    /// <summary>
    /// 是否已确认转储
    /// </summary>
    public bool IsConfirmed { get; private set; }

    /// <summary>
    /// 点击确认转储按钮
    /// </summary>
    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        IsConfirmed = true;
        _onConfirm();
        Close();
    }

    /// <summary>
    /// 点击打开 MDX 文件按钮
    /// </summary>
    private void OnOpenMdxClick(object sender, RoutedEventArgs e)
    {
        if (System.IO.File.Exists(_mdxFilePath))
        {
            try
            {
                Helpers.ProcessHelper.OpenFile(_mdxFilePath);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"打开文件时发生错误：{ex.Message}", "操作失败",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        else
        {
            System.Windows.MessageBox.Show("MDX文件不存在", "文件不存在",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    /// <summary>
    /// 点击关闭按钮
    /// </summary>
    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        IsConfirmed = false;
        Close();
    }
}
