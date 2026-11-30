using System.Windows;
using System.Windows.Controls;
using EQOverwatch.App.Interop;

namespace EQOverwatch.App;

// The Accounts sub tab (EQ Overwatch Advanced): the Characters tab gets sub tabs, Characters (as before) and Accounts.
public partial class MainWindow
{
    private void AddAccountsTab()
    {
        _viewModel.AccountProtector = new DpapiProtector();
        _viewModel.LoginDriverFactory = () => new EqLoginDriver();
        _viewModel.LoadAccounts();

        if (FindCharactersTab(this) is not { Content: UIElement characters } tab)
        {
            return;
        }

        tab.Content = null;
        tab.Content = new TabControl
        {
            Margin = new Thickness(0, 6, 0, 0),
            Items =
            {
                new TabItem { Header = "Characters", Content = characters },
                new TabItem { Header = "Accounts", Content = new AccountsView() },
            },
        };
    }

    private static TabItem? FindCharactersTab(DependencyObject root)
    {
        foreach (object child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is TabItem { Header: "Characters" } item)
            {
                return item;
            }

            if (child is DependencyObject node && FindCharactersTab(node) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
