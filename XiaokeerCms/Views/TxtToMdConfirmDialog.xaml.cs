using System.Windows;

namespace XiaokeerCms.Views;

/// <summary>
/// TXT转MD确认对话框，用于显示待转换文件信息并获取用户确认
/// </summary>
public partial class TxtToMdConfirmDialog : Window
{
    /// <summary>
    /// 构造函数，初始化对话框
    /// </summary>
    /// <param name="folderPath">选择的文件夹路径</param>
    /// <param name="txtCount">待转换的TXT文件数量</param>
    public TxtToMdConfirmDialog(string folderPath, int txtCount)
    {
        InitializeComponent();
        FolderPathTextBlock.Text = folderPath;
        CountTextBlock.Text = txtCount.ToString();

        CancelButton.Click += (s, e) =>
        {
            IsConfirmed = false;
            Close();
        };

        ConfirmButton.Click += (s, e) =>
        {
            IsConfirmed = true;
            Close();
        };
    }

    /// <summary>
    /// 用户是否确认执行转换
    /// </summary>
    public bool IsConfirmed { get; private set; }
}
