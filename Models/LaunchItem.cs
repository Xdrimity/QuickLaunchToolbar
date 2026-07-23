namespace QuickLaunchToolbar.Models;

public enum LaunchItemType
{
    Empty,
    File,
    Url,
    Script,
    Folder
}

public sealed class LaunchItem
{
    public int Slot { get; set; }
    public string Name { get; set; } = string.Empty;
    public LaunchItemType Type { get; set; }
    public string Target { get; set; } = string.Empty;

    public bool IsConfigured =>
        Type != LaunchItemType.Empty && !string.IsNullOrWhiteSpace(Target);

    public LaunchItem Clone() => new()
    {
        Slot = Slot,
        Name = Name,
        Type = Type,
        Target = Target
    };
}
