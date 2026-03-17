using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace XiaokeerCms.Views;

/// <summary>
/// 修改文档栏对话框，用于修改内容项的 DocsSection 字段
/// </summary>
public partial class ReDocsSectionDialog : Window
{
    /// <summary>
    /// 构造函数，初始化对话框
    /// </summary>
    /// <param name="currentDocsSection">当前的文档栏名称</param>
    public ReDocsSectionDialog(string currentDocsSection)
    {
        InitializeComponent();
        DataContext = new ReDocsSectionViewModel(currentDocsSection, this);
        // 显示对话框后自动聚焦到文本框并全选文本
        Loaded += (sender, e) =>
        {
            DocsSectionTextBox.Focus();
            DocsSectionTextBox.SelectAll();
        };
    }

    /// <summary>
    /// 获取用户输入的新文档栏名称
    /// </summary>
    public string NewDocsSection => ((ReDocsSectionViewModel)DataContext).NewDocsSection;

    /// <summary>
    /// 对话框是否已确认
    /// </summary>
    public bool IsConfirmed { get; private set; }

    /// <summary>
    /// 对话框的视图模型
    /// </summary>
    private partial class ReDocsSectionViewModel : ObservableObject
    {
        private readonly ReDocsSectionDialog _dialog;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="currentDocsSection">当前的文档栏名称</param>
        /// <param name="dialog">对话框实例</param>
        public ReDocsSectionViewModel(string currentDocsSection, ReDocsSectionDialog dialog)
        {
            NewDocsSection = currentDocsSection;
            _dialog = dialog;
            OKCommand = new RelayCommand(OK);
            CancelCommand = new RelayCommand(Cancel);
        }

        /// <summary>
        /// 新的文档栏名称
        /// </summary>
        [ObservableProperty]
        private string _newDocsSection;

        /// <summary>
        /// 确认命令
        /// </summary>
        public ICommand OKCommand { get; }

        /// <summary>
        /// 取消命令
        /// </summary>
        public ICommand CancelCommand { get; }

        /// <summary>
        /// 确认操作
        /// </summary>
        private void OK()
        {
            _dialog.IsConfirmed = true;
            _dialog.Close();
        }

        /// <summary>
        /// 取消操作
        /// </summary>
        private void Cancel()
        {
            _dialog.IsConfirmed = false;
            _dialog.Close();
        }
    }
}
