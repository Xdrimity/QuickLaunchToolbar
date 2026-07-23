using System.IO;
using System.Text.Json;
using QuickLaunchToolbar.Models;

namespace QuickLaunchToolbar.Services;

public sealed class ConfigurationService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _configurationPath;

    public ConfigurationService()
    {
        var appData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData);
        var folder = Path.Combine(appData, "QuickLaunchToolbar");
        _configurationPath = Path.Combine(folder, "buttons.json");
    }

    public ToolbarConfiguration Load()
    {
        try
        {
            if (!File.Exists(_configurationPath))
            {
                return CreateDefaultConfiguration();
            }

            var json = File.ReadAllText(_configurationPath);
            using var document = JsonDocument.Parse(json);

            // Migration der ersten Programmversion: Dort war die Wurzel direkt
            // eine Liste aus zehn Tasten.
            if (document.RootElement.ValueKind == JsonValueKind.Array)
            {
                var oldItems = JsonSerializer.Deserialize<List<LaunchItem>>(json, JsonOptions)
                               ?? [];
                var migratedCategory = CreateCategory("Allgemein", oldItems);
                return new ToolbarConfiguration
                {
                    SelectedCategoryId = migratedCategory.Id,
                    Categories = [migratedCategory]
                };
            }

            var configuration =
                JsonSerializer.Deserialize<ToolbarConfiguration>(json, JsonOptions)
                ?? CreateDefaultConfiguration();
            return Normalize(configuration);
        }
        catch
        {
            return CreateDefaultConfiguration();
        }
    }

    public void Save(ToolbarConfiguration configuration)
    {
        var directory = Path.GetDirectoryName(_configurationPath)!;
        Directory.CreateDirectory(directory);

        var normalized = Normalize(configuration);
        var json = JsonSerializer.Serialize(normalized, JsonOptions);
        var temporaryPath = _configurationPath + ".tmp";
        File.WriteAllText(temporaryPath, json);
        File.Move(temporaryPath, _configurationPath, true);
    }

    public static LaunchCategory CreateCategory(string name) =>
        CreateCategory(name, []);

    private static LaunchCategory CreateCategory(
        string name,
        IEnumerable<LaunchItem> existingItems)
    {
        var source = existingItems.ToList();
        return new LaunchCategory
        {
            Name = name,
            Items = Enumerable.Range(1, 10)
                .Select(slot => source.FirstOrDefault(item => item.Slot == slot)
                                ?? NewEmptyItem(slot))
                .ToList()
        };
    }

    private static ToolbarConfiguration CreateDefaultConfiguration()
    {
        var category = CreateCategory("Allgemein");
        return new ToolbarConfiguration
        {
            SelectedCategoryId = category.Id,
            Categories = [category]
        };
    }

    private static ToolbarConfiguration Normalize(ToolbarConfiguration configuration)
    {
        configuration.Categories ??= [];

        if (configuration.Categories.Count == 0)
        {
            return CreateDefaultConfiguration();
        }

        foreach (var category in configuration.Categories)
        {
            if (string.IsNullOrWhiteSpace(category.Id))
            {
                category.Id = Guid.NewGuid().ToString("N");
            }

            category.Name = string.IsNullOrWhiteSpace(category.Name)
                ? "Unbenannt"
                : category.Name.Trim();

            category.Items ??= [];
            var currentItems = category.Items;
            category.Items = Enumerable.Range(1, 10)
                .Select(slot => currentItems.FirstOrDefault(item => item.Slot == slot)
                                ?? NewEmptyItem(slot))
                .ToList();
        }

        if (configuration.Categories.All(
                category => category.Id != configuration.SelectedCategoryId))
        {
            configuration.SelectedCategoryId = configuration.Categories[0].Id;
        }

        return configuration;
    }

    private static LaunchItem NewEmptyItem(int slot) => new()
    {
        Slot = slot,
        Name = $"Taste {slot}",
        Type = LaunchItemType.Empty
    };
}
