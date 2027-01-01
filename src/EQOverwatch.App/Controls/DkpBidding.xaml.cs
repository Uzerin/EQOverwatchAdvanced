using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using EQOverwatch.App.ViewModels;
using EQOverwatch.Core.Dkp;

namespace EQOverwatch.App.Controls;

/// <summary>The raid leader's list and the items up for bids: on the Bidding tab and in the bid window.</summary>
public partial class DkpBidding : UserControl
{
    public DkpBidding() => InitializeComponent();

    /// <summary>A menu with every place the name can be cut in two.</summary>
    private void Split_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: DkpListRow row } button || DataContext is not DkpViewModel dkp)
        {
            return;
        }

        var menu = new ContextMenu { PlacementTarget = button, Placement = PlacementMode.Bottom };
        foreach ((string first, string second) in LinkedItems.Splits(row.Name))
        {
            var choice = new MenuItem { Header = new TextBlock { Text = $"{first}   |   {second}" } };
            choice.Click += (_, _) => dkp.Split(row, first, second);
            menu.Items.Add(choice);
        }

        if (menu.Items.Count > 0)
        {
            menu.IsOpen = true;
        }
    }
}
