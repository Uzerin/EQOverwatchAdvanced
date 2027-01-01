using System.Windows;

namespace EQOverwatch.App;

// The admin key box of the ZEM Checklist (EQ Overwatch Advanced): a password box can't be bound.
public partial class MainWindow
{
    private async void ZemContribute_Click(object sender, RoutedEventArgs e)
    {
        string key = ZemKeyBox.Password;
        ZemKeyBox.Clear();
        await _viewModel.ContributeZemAsync(key);
    }
}
