using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using XiaokeerCms.Services;
using XiaokeerCms.ViewModels;

namespace XiaokeerCms.Views;

/// <summary>
/// 主窗口代码后台类
/// 处理拖拽文件导入、列头排序等用户交互
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>
    /// 上次点击的列头
    /// </summary>
    private GridViewColumnHeader? _lastHeaderClicked;

    /// <summary>
    /// 上次排序方向
    /// </summary>
    private ListSortDirection _lastDirection = ListSortDirection.Ascending;

    public MainWindow()
    {
        InitializeComponent();
        AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnButtonClick));
        AddHandler(MenuItem.ClickEvent, new RoutedEventHandler(OnMenuItemClick));
    }

    /// <summary>
    /// 窗口加载事件处理
    /// 自动加载内容列表
    /// </summary>
    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            await vm.LoadContentCommand.ExecuteAsync(null);
        }
    }

    /// <summary>
    /// 拖拽进入事件处理
    /// 检测是否为文件拖拽，显示拖拽覆盖层
    /// </summary>
    private void OnDragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Move;
            DragDropOverlay.Visibility = Visibility.Visible;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }

        e.Handled = true;
    }

    /// <summary>
    /// 拖拽离开事件处理
    /// 隐藏拖拽覆盖层
    /// </summary>
    private void OnDragLeaveContent(object sender, DragEventArgs e)
    {
        DragDropOverlay.Visibility = Visibility.Collapsed;
    }

    /// <summary>
    /// 拖拽释放事件处理
    /// 获取拖入的文件路径并调用导入命令
    /// </summary>
    private async void OnDrop(object sender, DragEventArgs e)
    {
        DragDropOverlay.Visibility = Visibility.Collapsed;

        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths && DataContext is MainViewModel vm)
        {
            await vm.ImportFilesCommand.ExecuteAsync(paths);
        }
    }

    /// <summary>
    /// 列表双击事件处理
    /// 当 Settings 中"允许双击打开文件"选项开启时，双击行直接打开文件
    /// </summary>
    private void OnListViewDoubleClick(object sender, MouseButtonEventArgs e)
    {
        SoundEffectManager.Instance.PlayClick();

        if (DataContext is MainViewModel vm && vm.IsDoubleClickOpenEnabled && vm.SelectedItem != null)
        {
            vm.OpenFileCommand.Execute(vm.SelectedItems);
        }
    }

    /// <summary>
    /// 列表选择变更事件处理
    /// 播放点击音效，并同步选中项到ViewModel
    /// </summary>
    private void OnListViewSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count > 0)
        {
            SoundEffectManager.Instance.PlayClick();
        }

        // 同步选中项到ViewModel（用于批量操作）
        if (DataContext is MainViewModel vm)
        {
            vm.SelectedItems = ContentListView.SelectedItems.Cast<ContentItemViewModel>().ToList();
        }
    }

    /// <summary>
    /// Tab 切换事件处理
    /// 播放点击音效
    /// </summary>
    private void OnTabSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count > 0)
        {
            SoundEffectManager.Instance.PlayClick();
        }
    }

    /// <summary>
    /// 菜单项点击事件处理
    /// 播放点击音效
    /// </summary>
    private void OnMenuItemClick(object sender, RoutedEventArgs e)
    {
        SoundEffectManager.Instance.PlayClick();
    }

    /// <summary>
    /// 按钮点击事件处理
    /// 播放点击音效
    /// </summary>
    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        SoundEffectManager.Instance.PlayClick();
    }

    /// <summary>
    /// 列头点击事件处理
    /// 实现点击列头排序功能，点击同一列头切换升序/降序
    /// </summary>
    private void OnColumnHeaderClick(object sender, RoutedEventArgs e)
    {
        // 忽略填充列头
        if (e.OriginalSource is not GridViewColumnHeader headerClicked) return;
        if (headerClicked.Role == GridViewColumnHeaderRole.Padding) return;

        // 确定排序方向
        ListSortDirection direction;
        if (headerClicked != _lastHeaderClicked)
        {
            direction = ListSortDirection.Ascending;
        }
        else
        {
            direction = _lastDirection == ListSortDirection.Ascending
                ? ListSortDirection.Descending
                : ListSortDirection.Ascending;
        }

        // 获取排序属性名
        var columnBinding = headerClicked.Column.DisplayMemberBinding as Binding;
        var sortBy = columnBinding?.Path.Path ?? headerClicked.Column.Header as string;

        if (sortBy is null) return;

        // 应用排序
        var dataView = CollectionViewSource.GetDefaultView(ContentListView.ItemsSource);
        dataView.SortDescriptions.Clear();
        dataView.SortDescriptions.Add(new SortDescription(sortBy, direction));
        dataView.Refresh();

        // 记录当前排序列和方向
        _lastHeaderClicked = headerClicked;
        _lastDirection = direction;
    }
}
