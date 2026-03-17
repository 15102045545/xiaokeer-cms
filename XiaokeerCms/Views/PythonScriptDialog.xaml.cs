using System.Diagnostics;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace XiaokeerCms.Views;

public partial class PythonScriptDialog : Window
{
    public PythonScriptDialog(string scriptPath, string pythonInterpreterPath)
    {
        InitializeComponent();
        DataContext = new PythonScriptViewModel(scriptPath, pythonInterpreterPath, this);
    }

    private partial class PythonScriptViewModel : ObservableObject
    {
        private readonly string _pythonInterpreterPath;
        private readonly PythonScriptDialog _dialog;

        public PythonScriptViewModel(string scriptPath, string pythonInterpreterPath, PythonScriptDialog dialog)
        {
            _pythonInterpreterPath = pythonInterpreterPath;
            _dialog = dialog;
            
            ScriptPath = scriptPath;
            LoadScriptContent();
            
            OpenScriptCommand = new RelayCommand(OpenScript);
            ExecuteScriptCommand = new RelayCommand(ExecuteScript);
            CloseCommand = new RelayCommand(Close);
        }

        [ObservableProperty]
        private string _scriptPath;

        [ObservableProperty]
        private string _scriptContent = "";

        [ObservableProperty]
        private string _executionResult = "";

        public IRelayCommand OpenScriptCommand { get; }
        public IRelayCommand ExecuteScriptCommand { get; }
        public IRelayCommand CloseCommand { get; }

        private void LoadScriptContent()
        {
            try
            {
                if (File.Exists(ScriptPath))
                {
                    ScriptContent = File.ReadAllText(ScriptPath);
                }
                else
                {
                    ScriptContent = "脚本文件不存在";
                }
            }
            catch (Exception ex)
            {
                ScriptContent = $"读取脚本失败: {ex.Message}";
            }
        }

        private void OpenScript()
        {
            try
            {
                if (File.Exists(ScriptPath))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = ScriptPath,
                        UseShellExecute = true
                    });
                }
                else
                {
                    MessageBox.Show("脚本文件不存在", "操作失败",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打开脚本时发生错误: {ex.Message}", "操作失败",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExecuteScript()
        {
            try
            {
                if (!File.Exists(_pythonInterpreterPath))
                {
                    MessageBox.Show("Python解释器路径不存在，请在设置中配置正确的路径", "操作失败",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!File.Exists(ScriptPath))
                {
                    MessageBox.Show("脚本文件不存在", "操作失败",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var processStartInfo = new ProcessStartInfo
                {
                    FileName = _pythonInterpreterPath,
                    Arguments = ScriptPath,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = Process.Start(processStartInfo);
                using var reader = process.StandardOutput;
                using var errorReader = process.StandardError;
                
                var output = reader.ReadToEnd();
                var error = errorReader.ReadToEnd();
                
                process.WaitForExit();

                if (!string.IsNullOrEmpty(error))
                {
                    ExecutionResult = $"错误: {error}";
                }
                else
                {
                    ExecutionResult = output;
                }
            }
            catch (Exception ex)
            {
                ExecutionResult = $"执行脚本时发生错误: {ex.Message}";
            }
        }

        private void Close()
        {
            _dialog.Close();
        }
    }
}