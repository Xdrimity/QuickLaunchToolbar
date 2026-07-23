namespace QuickLaunchToolbar.Models;

public sealed class ToolbarConfiguration
{
    public string SelectedCategoryId { get; set; } = string.Empty;
    public List<LaunchCategory> Categories { get; set; } = [];
}
