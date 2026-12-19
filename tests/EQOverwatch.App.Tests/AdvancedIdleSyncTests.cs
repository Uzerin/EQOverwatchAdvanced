using System.IO;
using System.Reflection;
using Xunit;

namespace EQOverwatch.App.Tests;

public partial class MainViewModelTests
{
    [Fact]
    public void An_hour_open_without_playing_downloads_but_does_not_upload()
    {
        string dir = Path.Combine(Path.GetTempPath(), "eqo-idle-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string log = Path.Combine(dir, "eqlog_Kaelith_frostreaver.txt");
            File.WriteAllText(log, "[Wed May 27 12:00:00 2026] Welcome to EverQuest!\n");
            using var h = new Harness((s, _) => s.ShareMyDrops = true);
            h.Vm.Logs.AddFile(log);
            h.Vm.Refresh(); // starts the sync

            // An hour later, nobody played: the hourly sync is due.
            void Set(string name, object value) =>
                typeof(EQOverwatch.App.ViewModels.MainViewModel).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(h.Vm, value);
            Set("_lastSharedSyncUtc", DateTime.UtcNow.AddHours(-2));
            Set("_nextSharedPlayCheck", DateTime.MinValue);
            Set("_sharedUploadsUntil", DateTime.MinValue);
            h.Vm.Refresh();

            Assert.Equal(EQOverwatch.Core.Edition.SyncWithoutPlay, h.Vm.SharedDownloadsOpen);
            Assert.False(h.Vm.SharedUploadsOpen);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }
}
