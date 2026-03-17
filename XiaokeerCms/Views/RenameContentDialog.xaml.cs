using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace XiaokeerCms.Views;

public partial class RenameContentDialog : Window
{
    public RenameContentDialog(string originalName)
    {
        InitializeComponent();
        DataContext = new RenameViewModel(originalName, this);
        // 显示对话框后自动聚焦到文本框并全选文本
        Loaded += (sender, e) =>
        {
            NameTextBox.Focus();
            NameTextBox.SelectAll();
        };
    }

    public string NewName => ((RenameViewModel)DataContext).NewName;

    public bool IsConfirmed { get; private set; }

    private partial class RenameViewModel : ObservableObject
    {
        private readonly RenameContentDialog _dialog;

        public RenameViewModel(string originalName, RenameContentDialog dialog)
        {
            NewName = originalName;
            _dialog = dialog;
            OKCommand = new RelayCommand(OK);
            CancelCommand = new RelayCommand(Cancel);
        }

        [ObservableProperty]
        private string _newName;

        public ICommand OKCommand { get; }
        public ICommand CancelCommand { get; }

        private void OK()
        {
            _dialog.IsConfirmed = true;
            _dialog.Close();
        }

        private void Cancel()
        {
            _dialog.IsConfirmed = false;
            _dialog.Close();
        }
    }
}