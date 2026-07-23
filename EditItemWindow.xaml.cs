using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using QuickLaunchToolbar.Models;

namespace QuickLaunchToolbar;

public partial class EditItemWindow : Window
{
    private readonly int _slot;

    public LaunchItem Result { get; private set; }

    public EditItemWindow(LaunchItem item)
    {
        InitializeComponent();

        _slot = item.Slot;
        Result = item.Clone();
        NameTextBox.Text = item.IsConfigured ? item.Name : string.Empty;
        TargetTextBox.Text = item.Target;
        TypeComboBox.SelectedIndex = item.Type switch
        {
            LaunchItemType.Folder => 1,
            LaunchItemType.Url => 2,
            LaunchItemType.Script => 3,
            _ => 0
        };
    }

    private LaunchItemType SelectedType
    {
        get
        {
            if (TypeComboBox.SelectedItem is not ComboBoxItem selected)
            {
                return LaunchItemType.File;
            }

            return Enum.TryParse<LaunchItemType>(selected.Tag?.ToString(), out var type)
                ? type
                : LaunchItemType.File;
        }
    }

    private void TypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (BrowseButton is null || TargetTextBox is null)
        {
            return;
        }

        var isUrl = SelectedType == LaunchItemType.Url;
        BrowseButton.Visibility = isUrl ? Visibility.Collapsed : Visibility.Visible;
        TargetTextBox.ToolTip = isUrl
            ? "Zum Beispiel: https://www.example.com"
            : SelectedType == LaunchItemType.Folder
                ? "Pfad zum Ordner"
                : "Pfad zur Datei, zum Programm oder Skript";
    }

    private void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedType == LaunchItemType.Folder)
        {
            BrowseForFolder();
            return;
        }

        var isScript = SelectedType == LaunchItemType.Script;
        var dialog = new OpenFileDialog
        {
            Title = isScript ? "Skript auswählen" : "Datei oder Programm auswählen",
            Filter = isScript
                ? "Unterstützte Skripte|*.vbs;*.ps1;*.bat;*.cmd|Alle Dateien|*.*"
                : "Programme und Dateien|*.exe;*.lnk;*.msc;*.xlsx;*.xls;*.docx;*.pdf|Alle Dateien|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        TargetTextBox.Text = dialog.FileName;
        if (string.IsNullOrWhiteSpace(NameTextBox.Text))
        {
            NameTextBox.Text = Path.GetFileNameWithoutExtension(dialog.FileName);
        }
    }

    private void BrowseForFolder()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Ordner auswählen",
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        TargetTextBox.Text = dialog.FolderName;
        if (string.IsNullOrWhiteSpace(NameTextBox.Text))
        {
            var folderName = Path.GetFileName(
                dialog.FolderName.TrimEnd(Path.DirectorySeparatorChar));
            NameTextBox.Text = string.IsNullOrWhiteSpace(folderName)
                ? dialog.FolderName
                : folderName;
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var name = NameTextBox.Text.Trim();
        var target = TargetTextBox.Text.Trim();
        var type = SelectedType;

        if (string.IsNullOrWhiteSpace(name))
        {
            ShowValidationMessage("Bitte eine kurze Beschriftung eingeben.");
            NameTextBox.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(target))
        {
            ShowValidationMessage("Bitte ein Ziel auswählen oder eingeben.");
            TargetTextBox.Focus();
            return;
        }

        if (type == LaunchItemType.Url &&
            (!Uri.TryCreate(target, UriKind.Absolute, out var uri) ||
             (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)))
        {
            ShowValidationMessage("Bitte eine vollständige URL mit http:// oder https:// eingeben.");
            TargetTextBox.Focus();
            return;
        }

        if (type is LaunchItemType.File or LaunchItemType.Script && !File.Exists(target))
        {
            ShowValidationMessage("Die ausgewählte Datei wurde nicht gefunden.");
            TargetTextBox.Focus();
            return;
        }

        if (type == LaunchItemType.Folder && !Directory.Exists(target))
        {
            ShowValidationMessage("Der ausgewählte Ordner wurde nicht gefunden.");
            TargetTextBox.Focus();
            return;
        }

        Result = new LaunchItem
        {
            Slot = _slot,
            Name = name,
            Type = type,
            Target = target
        };

        DialogResult = true;
    }

    private void ShowValidationMessage(string message)
    {
        MessageBox.Show(this, message, "Eingabe prüfen",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
