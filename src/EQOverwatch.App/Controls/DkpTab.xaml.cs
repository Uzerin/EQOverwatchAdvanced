using System.IO;
using System.Windows;
using System.Windows.Controls;
using EQOverwatch.App.ViewModels;
using Microsoft.Win32;

namespace EQOverwatch.App.Controls;

/// <summary>The DKP tab (see <see cref="DkpViewModel"/>).</summary>
public partial class DkpTab : UserControl
{
    public DkpTab() => InitializeComponent();

    private void OpenFile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "DKP balances", Filter = "CSV and text files|*.csv;*.txt;*.tsv|All files|*.*" };
        if (DataContext is not DkpViewModel dkp || dialog.ShowDialog(Window.GetWindow(this)) != true)
        {
            return;
        }

        try
        {
            if (new FileInfo(dialog.FileName).Length < 2_000_000)
            {
                dkp.ImportText = File.ReadAllText(dialog.FileName);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            dkp.ImportText = string.Empty;
        }
    }
}
