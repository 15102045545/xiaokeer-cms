using System.Windows;
using System.Windows.Threading;

namespace XiaokeerCms.Views;

/// <summary>
/// 托管进度对话框
/// 显示文件导入的实时进度信息，包括当前文件、成功/失败数、耗时等
/// 导入完成前禁止关闭窗口
/// </summary>
public partial class ImportProgressDialog : Window
{
    /// <summary>
    /// 计时器，用于每秒更新耗时显示
    /// </summary>
    private readonly DispatcherTimer _timer;

    /// <summary>
    /// 导入开始时间
    /// </summary>
    private DateTime _startTime;

    /// <summary>
    /// 导入是否已完成
    /// </summary>
    private bool _isCompleted;

    public ImportProgressDialog()
    {
        InitializeComponent();

        // 初始化计时器 已耗时
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) }; 
        // _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += OnTimerTick;
    }

    /// <summary>
    /// 初始化进度信息并启动计时器
    /// </summary>
    /// <param name="totalCount">预期托管的文件总数</param>
    public void Start(int totalCount)
    {
        TotalCountText.Text = totalCount.ToString();
        _startTime = DateTime.Now;
        _timer.Start();
    }

    /// <summary>
    /// 更新当前正在处理的文件和进度信息
    /// </summary>
    /// <param name="fileName">当前正在托管的文件名</param>
    /// <param name="successCount">已成功托管的文件数</param>
    /// <param name="failCount">托管失败的文件数</param>
    /// <param name="totalCount">预期托管的文件总数</param>
    public Task<bool> UpdateProgress(string fileName, int successCount, int failCount, int totalCount)
    {
        CurrentFileText.Text = $"正在托管: {fileName}";
        SuccessCountText.Text = successCount.ToString();
        FailCountText.Text = failCount.ToString();

        // 更新进度条
        var processed = successCount + failCount;
        ImportProgressBar.Maximum = totalCount;
        ImportProgressBar.Value = processed;
        return       Task.FromResult(true);
    }

    /// <summary>
    /// 标记导入完成，停止计时器，启用关闭按钮
    /// </summary>
    /// <param name="successCount">最终成功数</param>
    /// <param name="failCount">最终失败数</param>
    public Task<bool> Complete(int successCount, int failCount)
    {
        _timer.Stop();
        _isCompleted = true;

        // 更新最终状态显示
        CurrentFileText.Text = failCount > 0
            ? $"托管完成: 成功 {successCount} 个, 失败 {failCount} 个"
            : $"托管完成: 全部 {successCount} 个文件托管成功";

        WarningText.Text = "托管已完成，可以关闭此窗口";
        CloseButton.IsEnabled = true;

        // 确保进度条满
        ImportProgressBar.Value = ImportProgressBar.Maximum;
        
        return  Task.FromResult(true);
    }

    /// <summary>
    /// 计时器回调，每秒更新耗时显示
    /// </summary>
    private void OnTimerTick(object? sender, EventArgs e)
    {
        var elapsed = DateTime.Now - _startTime;
        // ElapsedTimeText.Text = $"已耗时: {elapsed.Minutes:D2}:{elapsed.Seconds:D2}";
            ElapsedTimeText.Text = $"已耗时: {elapsed.Minutes:D2}:{elapsed.Seconds:D2}.{elapsed.Milliseconds:D3}";

    }

    /// <summary>
    /// 确认按钮点击事件
    /// </summary>
    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    /// <summary>
    /// 拦截窗口关闭事件，导入未完成时阻止关闭
    /// </summary>
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!_isCompleted)
        {
            e.Cancel = true;
            MessageBox.Show("托管正在进行中，请等待完成后再关闭。", "提示",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        base.OnClosing(e);
    }
}
