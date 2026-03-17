using XiaokeerCms.Models;

namespace XiaokeerCms.ViewModels;

public class CategoryOption
{
    public FileCategory? Value { get; }
    public string DisplayName { get; }

    public CategoryOption(FileCategory? value, string displayName)
    {
        Value = value;
        DisplayName = displayName;
    }

    public override string ToString() => DisplayName;
}
