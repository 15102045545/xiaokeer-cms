using System.Diagnostics;

namespace XiaokeerCms.Helpers;

/// <summary>
/// 进程辅助工具类，提供调用系统程序打开文件或文件夹的功能
/// </summary>
public static class ProcessHelper
{
    /// <summary>
    /// 使用系统默认程序打开指定文件
    /// </summary>
    /// <param name="absolutePath">文件的绝对路径</param>
    public static void OpenFile(string absolutePath)
    {
        Process.Start(new ProcessStartInfo(absolutePath) { UseShellExecute = true });
    }

    /// <summary>
    /// 在 Windows 资源管理器中打开指定文件所在的位置并选中该文件
    /// </summary>
    /// <param name="absolutePath">文件的绝对路径</param>
    public static void OpenContainingFolder(string absolutePath)
    {
        Process.Start("explorer.exe", $"/select,\"{absolutePath}\"");
    }
}
