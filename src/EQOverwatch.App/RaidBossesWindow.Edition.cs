using System.Windows;
using System.Windows.Controls;
using EQOverwatch.App.ViewModels;

namespace EQOverwatch.App;

// EQ Overwatch Advanced: a button that opens the review of everyone's raid boss marks.
public partial class RaidBossesWindow
{
    private RaidBossReviewWindow? _review;

    partial void OnEditionCreated(MainViewModel viewModel)
    {
        var button = new Button
        {
            Content = "Review Marks...",
            Padding = new Thickness(12, 3, 12, 3),
            ToolTip = "Every mob players marked as a raid boss: block the ones that aren't.",
        };
        if (TryFindResource("SecondaryButton") is Style style)
        {
            button.Style = style;
        }

        button.Click += (_, _) =>
        {
            if (_review is null)
            {
                _review = new RaidBossReviewWindow(viewModel) { Owner = this };
                _review.Closed += (_, _) => _review = null;
                _review.Show();
            }
            else
            {
                _review.Activate();
            }
        };
        EditionButtons.Children.Add(button);
    }
}
