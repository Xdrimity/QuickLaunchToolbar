using System.Windows;

namespace QuickLaunchToolbar;

public partial class CategoryNameWindow : Window
{
    public string CategoryName { get; private set; } = string.Empty;

    public CategoryNameWindow(string? currentName = null)
    {
        InitializeComponent();

        if (!string.IsNullOrWhiteSpace(currentName))
        {
            HeadingTextBlock.Text = "Kategorie umbenennen";
            CategoryNameTextBox.Text = currentName;
        }

        Loaded += (_, _) =>
        {
            CategoryNameTextBox.Focus();
            CategoryNameTextBox.SelectAll();
        };
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var name = CategoryNameTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show(this, "Bitte einen Kategorienamen eingeben.",
                "Eingabe prüfen", MessageBoxButton.OK, MessageBoxImage.Information);
            CategoryNameTextBox.Focus();
            return;
        }

        CategoryName = name;
        DialogResult = true;
    }
}
