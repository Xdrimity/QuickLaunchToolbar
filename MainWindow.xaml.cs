using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using QuickLaunchToolbar.Models;
using QuickLaunchToolbar.Services;

namespace QuickLaunchToolbar;

public partial class MainWindow : Window
{
    private const double ExpandedHeight = 135;
    private const double CollapsedHeight = 22;

    private readonly ConfigurationService _configurationService = new();
    private readonly LaunchService _launchService = new();
    private readonly ToolbarConfiguration _configuration;
    private bool _isExpanded = true;
    private bool _isAnimating;

    public MainWindow()
    {
        InitializeComponent();
        _configuration = _configurationService.Load();
        BuildInterface();
    }

    private LaunchCategory SelectedCategory =>
        _configuration.Categories.FirstOrDefault(
            category => category.Id == _configuration.SelectedCategoryId)
        ?? _configuration.Categories[0];

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        PositionAtTop();
    }

    private void PositionAtTop()
    {
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Left + Math.Max(0, (workArea.Width - Width) / 2);
        Top = workArea.Top;
    }

    private void BuildInterface()
    {
        BuildCategoryTabs();
        BuildButtons();
    }

    private void BuildCategoryTabs()
    {
        CategoryTabs.Children.Clear();

        foreach (var category in _configuration.Categories)
        {
            var isSelected = category.Id == SelectedCategory.Id;
            var button = new Button
            {
                Tag = category,
                Content = category.Name,
                ToolTip = isSelected
                    ? $"{category.Name}\nRechtsklick zum Umbenennen oder Löschen"
                    : category.Name,
                Style = (Style)FindResource("CategoryButtonStyle"),
                Background = isSelected
                    ? new SolidColorBrush(Color.FromArgb(230, 49, 65, 82))
                    : new SolidColorBrush(Color.FromArgb(138, 34, 45, 58)),
                Foreground = isSelected
                    ? (Brush)FindResource("TextBrush")
                    : (Brush)FindResource("MutedTextBrush"),
                BorderBrush = isSelected
                    ? (Brush)FindResource("AccentBrush")
                    : Brushes.Transparent,
                ContextMenu = CreateCategoryContextMenu(category)
            };
            button.Click += CategoryButton_Click;
            CategoryTabs.Children.Add(button);
        }
    }

    private ContextMenu CreateCategoryContextMenu(LaunchCategory category)
    {
        var menu = new ContextMenu();

        var rename = new MenuItem
        {
            Header = "Kategorie umbenennen …",
            Tag = category
        };
        rename.Click += RenameCategoryMenuItem_Click;
        menu.Items.Add(rename);

        var delete = new MenuItem
        {
            Header = "Kategorie löschen …",
            Tag = category,
            IsEnabled = _configuration.Categories.Count > 1
        };
        delete.Click += DeleteCategoryMenuItem_Click;
        menu.Items.Add(delete);

        return menu;
    }

    private void CategoryButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: LaunchCategory category } ||
            category.Id == _configuration.SelectedCategoryId)
        {
            return;
        }

        _configuration.SelectedCategoryId = category.Id;
        SaveAndRefresh();
    }

    private void AddCategoryButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CategoryNameWindow
        {
            Owner = this
        };

        if (dialog.ShowDialog() != true ||
            !ValidateUniqueCategoryName(dialog.CategoryName))
        {
            return;
        }

        var category = ConfigurationService.CreateCategory(dialog.CategoryName);
        _configuration.Categories.Add(category);
        _configuration.SelectedCategoryId = category.Id;
        SaveAndRefresh();
    }

    private void RenameCategoryMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: LaunchCategory category })
        {
            return;
        }

        var dialog = new CategoryNameWindow(category.Name)
        {
            Owner = this
        };

        if (dialog.ShowDialog() != true ||
            string.Equals(dialog.CategoryName, category.Name,
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (!ValidateUniqueCategoryName(dialog.CategoryName, category.Id))
        {
            return;
        }

        category.Name = dialog.CategoryName;
        SaveAndRefresh();
    }

    private void DeleteCategoryMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: LaunchCategory category })
        {
            return;
        }

        if (_configuration.Categories.Count <= 1)
        {
            MessageBox.Show(
                "Die letzte verbleibende Kategorie kann nicht gelöscht werden.",
                "Kategorie löschen",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        var configuredCount = category.Items.Count(item => item.IsConfigured);
        var detail = configuredCount > 0
            ? $"\n\nDabei werden auch {configuredCount} gespeicherte Belegung(en) gelöscht."
            : string.Empty;

        var answer = MessageBox.Show(
            $"Soll die Kategorie „{category.Name}“ wirklich gelöscht werden?{detail}",
            "Kategorie löschen",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (answer != MessageBoxResult.Yes)
        {
            return;
        }

        _configuration.Categories.Remove(category);
        if (_configuration.SelectedCategoryId == category.Id)
        {
            _configuration.SelectedCategoryId = _configuration.Categories[0].Id;
        }

        SaveAndRefresh();
    }

    private bool ValidateUniqueCategoryName(string name, string? excludedId = null)
    {
        var alreadyExists = _configuration.Categories.Any(category =>
            category.Id != excludedId &&
            string.Equals(category.Name, name, StringComparison.OrdinalIgnoreCase));

        if (!alreadyExists)
        {
            return true;
        }

        MessageBox.Show(
            $"Eine Kategorie mit dem Namen „{name}“ existiert bereits.",
            "Kategorie bereits vorhanden",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
        return false;
    }

    private void BuildButtons()
    {
        ButtonGrid.Children.Clear();

        foreach (var item in SelectedCategory.Items.OrderBy(item => item.Slot))
        {
            ButtonGrid.Children.Add(CreateLaunchButton(item));
        }
    }

    private Button CreateLaunchButton(LaunchItem item)
    {
        var button = new Button
        {
            Tag = item,
            Style = (Style)FindResource("ToolbarButtonStyle"),
            ToolTip = item.IsConfigured
                ? $"{GetTypeName(item.Type)}: {item.Target}\nRechtsklick zum Bearbeiten"
                : "Noch nicht belegt – klicken zum Einrichten",
            Content = CreateButtonContent(item),
            ContextMenu = CreateLaunchItemContextMenu(item)
        };

        button.Click += LaunchButton_Click;
        return button;
    }

    private static FrameworkElement CreateButtonContent(LaunchItem item)
    {
        var panel = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center
        };

        panel.Children.Add(new TextBlock
        {
            Text = GetTypeGlyph(item),
            FontFamily = new FontFamily("Segoe UI Symbol"),
            FontSize = 17,
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = item.IsConfigured
                ? new SolidColorBrush(Color.FromRgb(85, 183, 255))
                : new SolidColorBrush(Color.FromRgb(158, 173, 188))
        });

        panel.Children.Add(new TextBlock
        {
            Text = item.IsConfigured ? item.Name : $"+ Taste {item.Slot}",
            FontSize = 10,
            FontWeight = FontWeights.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            MaxWidth = 78,
            Margin = new Thickness(0, 4, 0, 0)
        });

        return panel;
    }

    private static string GetTypeGlyph(LaunchItem item) => item.Type switch
    {
        LaunchItemType.File => "▣",
        LaunchItemType.Folder => "▰",
        LaunchItemType.Url => "◎",
        LaunchItemType.Script => "⚙",
        _ => "+"
    };

    private static string GetTypeName(LaunchItemType type) => type switch
    {
        LaunchItemType.File => "Datei/Programm",
        LaunchItemType.Folder => "Ordner",
        LaunchItemType.Url => "Webseite",
        LaunchItemType.Script => "Skript",
        _ => "Leer"
    };

    private ContextMenu CreateLaunchItemContextMenu(LaunchItem item)
    {
        var menu = new ContextMenu();

        var edit = new MenuItem
        {
            Header = item.IsConfigured ? "Bearbeiten …" : "Einrichten …",
            Tag = item
        };
        edit.Click += EditMenuItem_Click;
        menu.Items.Add(edit);

        var clear = new MenuItem
        {
            Header = "Belegung löschen",
            Tag = item,
            IsEnabled = item.IsConfigured
        };
        clear.Click += ClearMenuItem_Click;
        menu.Items.Add(clear);

        return menu;
    }

    private void LaunchButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: LaunchItem item })
        {
            return;
        }

        if (!item.IsConfigured)
        {
            EditItem(item);
            return;
        }

        try
        {
            _launchService.Launch(item);
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Der Eintrag konnte nicht gestartet werden.\n\n{exception.Message}",
                "QuickLaunch Toolbar",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void EditMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: LaunchItem item })
        {
            EditItem(item);
        }
    }

    private void EditItem(LaunchItem item)
    {
        var editor = new EditItemWindow(item.Clone())
        {
            Owner = this
        };

        if (editor.ShowDialog() != true)
        {
            return;
        }

        var edited = editor.Result;
        item.Name = edited.Name;
        item.Type = edited.Type;
        item.Target = edited.Target;
        SaveAndRefresh();
    }

    private void ClearMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: LaunchItem item })
        {
            return;
        }

        var result = MessageBox.Show(
            $"Soll die Belegung „{item.Name}“ wirklich gelöscht werden?",
            "Belegung löschen",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        item.Name = $"Taste {item.Slot}";
        item.Type = LaunchItemType.Empty;
        item.Target = string.Empty;
        SaveAndRefresh();
    }

    private void SaveAndRefresh()
    {
        try
        {
            _configurationService.Save(_configuration);
            BuildInterface();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Die Einstellungen konnten nicht gespeichert werden.\n\n{exception.Message}",
                "QuickLaunch Toolbar",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void ToggleButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isAnimating)
        {
            return;
        }

        _isExpanded = !_isExpanded;
        _isAnimating = true;
        ToolbarPanel.Visibility = _isExpanded ? Visibility.Visible : Visibility.Collapsed;
        ToggleButton.Content = _isExpanded ? "⌃" : "⌄";

        var animation = new DoubleAnimation
        {
            To = _isExpanded ? ExpandedHeight : CollapsedHeight,
            Duration = TimeSpan.FromMilliseconds(180),
            EasingFunction = new CubicEase
            {
                EasingMode = EasingMode.EaseInOut
            }
        };
        animation.Completed += (_, _) =>
        {
            Height = _isExpanded ? ExpandedHeight : CollapsedHeight;
            _isAnimating = false;
        };
        BeginAnimation(HeightProperty, animation);
    }

    private void HelpButton_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(
            "Kategorien\nMit + eine Kategorie erstellen. Per Rechtsklick umbenennen oder löschen.\n\n" +
            "Schaltflächen\nLinksklick startet einen Eintrag oder richtet eine leere Taste ein. " +
            "Per Rechtsklick lässt sich die Belegung bearbeiten oder löschen.\n\n" +
            "Pfeil unten\nKlappt die Toolbar ein oder aus.",
            "Bedienung",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
