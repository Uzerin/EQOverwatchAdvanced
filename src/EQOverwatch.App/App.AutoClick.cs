using System.Net.Http;
using EQOverwatch.App.Services;
using EQOverwatch.App.ViewModels;

namespace EQOverwatch.App;

// The CH auto-press presses real keys in the app (EQ Overwatch Advanced); tests supply a fake.
public partial class CompanionApp
{
    partial void OnEditionViewModelCreated(MainViewModel viewModel)
    {
        viewModel.SetClickSender(new EQOverwatch.App.Interop.Win32InputClicker());
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"{Core.AppInfo.SettingsFolderName}/{Core.AppInfo.Version.TrimStart('v')}");
        viewModel.SetZemService(new HttpZemService(http));
        viewModel.SetDkpClient(new Core.Dkp.HttpDkpClient(http));
    }
}
