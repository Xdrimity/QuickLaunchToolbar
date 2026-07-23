namespace QuickLaunchToolbar.Models;

public sealed class LaunchCategory
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Allgemein";
    public List<LaunchItem> Items { get; set; } = [];

    public LaunchCategory Clone() => new()
    {
        Id = Id,
        Name = Name,
        Items = Items.Select(item => item.Clone()).ToList()
    };
}
