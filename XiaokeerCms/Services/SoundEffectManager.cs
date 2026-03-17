using System.IO;
using System.Windows.Media;

namespace XiaokeerCms.Services;

/// <summary>
/// 音效管理器（单例），负责播放各种交互音效
/// 使用 MediaPlayer 异步播放输出目录中的 mp3 文件
/// </summary>
public class SoundEffectManager
{
    private static readonly Lazy<SoundEffectManager> _instance = new(() => new SoundEffectManager());

    public static SoundEffectManager Instance => _instance.Value;

    private readonly Dictionary<string, string> _soundFilePaths = new();
    private bool _isEnabled = true;

    private SoundEffectManager()
    {
        var basePath = AppDomain.CurrentDomain.BaseDirectory;
        // _soundFilePaths["click"] = Path.Combine(basePath, "Resources", "Sounds", "click.mp3");
        _soundFilePaths["click"] = Path.Combine(basePath, "Resources", "Sounds", "success.mp3");
        _soundFilePaths["success"] = Path.Combine(basePath, "Resources", "Sounds", "success.mp3");
        _soundFilePaths["error"] = Path.Combine(basePath, "Resources", "Sounds", "error.mp3");
        _soundFilePaths["warning"] = Path.Combine(basePath, "Resources", "Sounds", "warning.mp3");
        _soundFilePaths["info"] = Path.Combine(basePath, "Resources", "Sounds", "info.mp3");
        _soundFilePaths["dialog_open"] = Path.Combine(basePath, "Resources", "Sounds", "dialog_open.mp3");
    }

    /// <summary>
    /// 是否启用音效
    /// </summary>
    public bool IsEnabled
    {
        get => _isEnabled;
        set => _isEnabled = value;
    }

    /// <summary>
    /// 播放点击音效
    /// </summary>
    public void PlayClick()
    {
        PlaySound("click");
    }

    /// <summary>
    /// 播放成功音效
    /// </summary>
    public void PlaySuccess()
    {
        PlaySound("success");
    }

    /// <summary>
    /// 播放错误音效
    /// </summary>
    public void PlayError()
    {
        PlaySound("error");
    }

    /// <summary>
    /// 播放警告音效
    /// </summary>
    public void PlayWarning()
    {
        PlaySound("warning");
    }

    /// <summary>
    /// 播放提示音效
    /// </summary>
    public void PlayInfo()
    {
        PlaySound("info");
    }

    /// <summary>
    /// 播放对话框打开音效
    /// </summary>
    public void PlayDialogOpen()
    {
        PlaySound("dialog_open");
    }

    /// <summary>
    /// 异步播放指定类型的音效
    /// </summary>
    private async void PlaySound(string soundType)
    {
        if (!_isEnabled || !_soundFilePaths.TryGetValue(soundType, out var filePath))
        {
            return;
        }

        System.Diagnostics.Debug.WriteLine($"Attempting to play sound: {soundType} from {filePath}");

        if (!File.Exists(filePath))
        {
            System.Diagnostics.Debug.WriteLine($"Sound file not found: {filePath}");
            return;
        }

        try
        {
            await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
            {
                var player = new MediaPlayer();
                player.MediaEnded += (s, e) =>
                {
                    player.Close();
                };
                player.MediaFailed += (s, e) =>
                {
                    System.Diagnostics.Debug.WriteLine($"Media failed: {e.ErrorException?.Message}");
                };

                var uri = new Uri(filePath);
                player.Open(uri);
                player.Play();
                System.Diagnostics.Debug.WriteLine($"Playing sound: {soundType}");
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to play sound: {ex.Message}");
        }
    }
}
