using EQOverwatch.Core.Accounts;
using Xunit;

namespace EQOverwatch.Core.Tests;

public sealed class AccountLoginTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "eqacct-" + Guid.NewGuid().ToString("N"));

    public AccountLoginTests() => Directory.CreateDirectory(_dir);

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private sealed class FakeDriver : ILoginDriver
    {
        public List<string> Steps { get; } = new();
        public bool Starts { get; set; } = true;
        public bool InFront { get; set; } = true;
        public bool Front { get; set; } = true;

        public Task<bool> StartGameAsync(string eqFolder, CancellationToken cancellation)
        {
            Steps.Add("start");
            return Task.FromResult(Starts);
        }

        public bool BringToFront()
        {
            Steps.Add("front");
            InFront = Front;
            return Front;
        }

        public bool IsInFront() => InFront;

        public bool IsRunning() => true;

        public bool Type(string text)
        {
            Steps.Add("type " + text);
            return true;
        }

        public void PressEnter() => Steps.Add("enter");
    }

    private static readonly EqAccount Box = new("Ream box", "zqlogin1", "protected");

    private static Task NoWait(TimeSpan t, CancellationToken c) => Task.CompletedTask;

    [Fact]
    public async Task Log_in_fills_the_login_name_types_the_password_and_enters_the_server()
    {
        File.WriteAllText(Path.Combine(_dir, "eqgame.exe"), string.Empty);
        File.WriteAllLines(Path.Combine(_dir, EqLoginFile.FileName), new[] { "[MISC]", "LastServerName=Frostreaver", "", "[PLAYER]", "Username=someoneelse", "", "[NEWS]", "LastViewed=1" });
        var driver = new FakeDriver();

        string status = await new AccountLogin(driver, NoWait).LogInAsync(Box, "pa55word", _dir, TimeSpan.Zero, TimeSpan.Zero);

        Assert.Equal("Ream box is logged in and entering the last played server.", status);
        Assert.Equal(new[] { "start", "type pa55word", "enter", "enter" }, driver.Steps);
        string[] ini = File.ReadAllLines(Path.Combine(_dir, EqLoginFile.FileName));
        Assert.Contains("Username=zqlogin1", ini);
        Assert.DoesNotContain("Username=someoneelse", ini);
        Assert.Contains("LastServerName=Frostreaver", ini);
        Assert.Contains("LastViewed=1", ini);
    }

    [Fact]
    public async Task Nothing_is_typed_when_the_game_window_is_not_in_front()
    {
        File.WriteAllText(Path.Combine(_dir, "eqgame.exe"), string.Empty);
        var driver = new FakeDriver { InFront = false, Front = false };

        string status = await new AccountLogin(driver, NoWait).LogInAsync(Box, "pa55word", _dir, TimeSpan.Zero, TimeSpan.Zero);

        Assert.Contains("nothing was typed", status);
        Assert.DoesNotContain(driver.Steps, s => s.StartsWith("type", StringComparison.Ordinal));
        Assert.Contains("[PLAYER]", File.ReadAllLines(Path.Combine(_dir, EqLoginFile.FileName)));
    }

    [Fact]
    public async Task Without_the_game_folder_nothing_starts()
    {
        var driver = new FakeDriver();
        string status = await new AccountLogin(driver, NoWait).LogInAsync(Box, "x", _dir, TimeSpan.Zero, TimeSpan.Zero);
        Assert.Contains("eqgame.exe wasn't found", status);
        Assert.Empty(driver.Steps);
    }

    [Fact]
    public void Accounts_are_kept_with_their_protected_password_only()
    {
        string path = Path.Combine(_dir, "private", "accounts.json");
        var store = new AccountStore();
        store.SetStoragePath(path);
        store.Save(Box);
        store.Save(Box with { LoginName = "zqlogin2" });

        var reopened = new AccountStore();
        reopened.SetStoragePath(path);
        Assert.Equal(new[] { Box with { LoginName = "zqlogin2" } }, reopened.All);
        reopened.Remove("Ream box");
        Assert.Empty(reopened.All);
    }
}
