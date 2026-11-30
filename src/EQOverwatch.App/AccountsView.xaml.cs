using System.Windows;
using System.Windows.Controls;
using EQOverwatch.App.ViewModels;

namespace EQOverwatch.App;

/// <summary>The Accounts sub tab of the Characters tab (EQ Overwatch Advanced).</summary>
public partial class AccountsView : UserControl
{
    public AccountsView() => InitializeComponent();

    private void SaveAccount_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.SaveAccount(PasswordInput.Password);
            PasswordInput.Clear();
        }
    }
}
