using System.Windows;

namespace Museum.Views;

internal partial class ConfirmRemovalWindow : Window
{
    public ConfirmRemovalWindow(string title, string question)
    {
        InitializeComponent();
        Title = title;
        Question.Text = question;
    }

    private void Confirm_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
