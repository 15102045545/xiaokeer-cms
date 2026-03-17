using System.Windows;

namespace XiaokeerCms.Views;

/// <summary>
/// 创建 Markdown 文件对话框
/// 提供文件名和 Markdown 内容输入，确认后由调用方负责实际文件创建
/// </summary>
public partial class CreateMarkdownDialog : Window
{
    /// <summary>
    /// 用户输入的文件名（不含 .md 后缀）
    /// </summary>
    public string FileName => FileNameTextBox.Text.Trim();

    /// <summary>
    /// 用户输入的 Markdown 内容
    /// </summary>
    public string MarkdownContent => ContentTextBox.Text;

    public CreateMarkdownDialog()
    {
        InitializeComponent();
        // 打开对话框时自动聚焦到文件名输入框
        Loaded += (_, _) => FileNameTextBox.Focus();
    }

    /// <summary>
    /// 确认按钮点击事件：校验文件名非空后关闭对话框
    /// </summary>
    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(FileName))
        {
            MessageBox.Show("请输入文件名", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            FileNameTextBox.Focus();
            return;
        }

        DialogResult = true;
    }

    /// <summary>
    /// 取消按钮点击事件：关闭对话框
    /// </summary>
    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
