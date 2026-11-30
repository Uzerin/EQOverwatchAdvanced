namespace EQOverwatch.Core.Accounts;

/// <summary>What logging in needs from Windows: start the game, put its window in front, and press keys in it.</summary>
public interface ILoginDriver
{
    /// <summary>Starts <c>eqgame.exe patchme</c> in the EverQuest folder; true once its window is up.</summary>
    Task<bool> StartGameAsync(string eqFolder, CancellationToken cancellation);

    /// <summary>Puts the started game's window in front; true when it is.</summary>
    bool BringToFront();

    /// <summary>True while the started game's window is the one in front (keys go to it).</summary>
    bool IsInFront();

    /// <summary>True while the started game is still running.</summary>
    bool IsRunning();

    /// <summary>Types the text as key presses; false when a character can't be typed on this keyboard.</summary>
    bool Type(string text);

    void PressEnter();
}

/// <summary>
/// Logs an account in: fills in its login name for the game, starts the game (skipping the launcher), types the password at the login
/// screen, then enters the last played server and stops at character select. Keys are only pressed while the game's window is in
/// front, so a password is never typed into another program.
/// </summary>
public sealed class AccountLogin
{
    private readonly ILoginDriver _driver;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;

    public AccountLogin(ILoginDriver driver, Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        _driver = driver;
        _delay = delay ?? ((t, c) => Task.Delay(t, c));
    }

    /// <summary>Logs in and returns what happened, for the status line.</summary>
    public async Task<string> LogInAsync(EqAccount account, string password, string eqFolder, TimeSpan loginWait, TimeSpan serverWait,
        CancellationToken cancellation = default)
    {
        if (string.IsNullOrWhiteSpace(eqFolder) || !File.Exists(Path.Combine(eqFolder, "eqgame.exe")))
        {
            return "Set your EverQuest folder first (Settings tab): eqgame.exe wasn't found.";
        }

        if (!EqLoginFile.SetLoginName(eqFolder, account.LoginName))
        {
            return "Couldn't write the login name to eqlsPlayerData.ini in your EverQuest folder.";
        }

        if (!await _driver.StartGameAsync(eqFolder, cancellation))
        {
            return "EverQuest didn't start. If it needs patching, run the launcher once, then try again.";
        }

        await _delay(loginWait, cancellation);
        if (!_driver.IsRunning())
        {
            return "EverQuest closed before the login screen. If it needs patching, run the launcher once, then try again.";
        }

        if (!InFront())
        {
            return $"{account.Name}: the EverQuest window wasn't in front, so nothing was typed. Type the password yourself.";
        }

        if (!_driver.Type(password))
        {
            return $"{account.Name}: the password has a character this keyboard can't type. Type it yourself.";
        }

        _driver.PressEnter();
        await _delay(serverWait, cancellation);
        if (!_driver.IsRunning())
        {
            return $"{account.Name}: EverQuest closed after the password. Check the login name and password with Edit.";
        }

        if (!InFront())
        {
            return $"{account.Name} is logged in. The EverQuest window wasn't in front, so pick the server yourself.";
        }

        _driver.PressEnter();
        return $"{account.Name} is logged in and entering the last played server.";
    }

    private bool InFront() => _driver.IsInFront() || (_driver.BringToFront() && _driver.IsInFront());
}

/// <summary>The game's login settings file, eqlsPlayerData.ini: its [PLAYER] Username is the name the login screen shows.</summary>
public static class EqLoginFile
{
    public const string FileName = "eqlsPlayerData.ini";

    /// <summary>Sets the login name the login screen starts with, keeping the rest of the file.</summary>
    public static bool SetLoginName(string eqFolder, string loginName)
    {
        string path = Path.Combine(eqFolder, FileName);
        try
        {
            List<string> lines = File.Exists(path) ? File.ReadAllLines(path).ToList() : new List<string>();
            int section = lines.FindIndex(l => l.Trim().Equals("[PLAYER]", StringComparison.OrdinalIgnoreCase));
            if (section < 0)
            {
                if (lines.Count > 0 && lines[^1].Trim().Length > 0)
                {
                    lines.Add(string.Empty);
                }

                lines.Add("[PLAYER]");
                lines.Add("Username=" + loginName);
            }
            else
            {
                int end = lines.FindIndex(section + 1, l => l.TrimStart().StartsWith('['));
                if (end < 0)
                {
                    end = lines.Count;
                }

                int user = lines.FindIndex(section + 1, end - section - 1, l => l.TrimStart().StartsWith("Username=", StringComparison.OrdinalIgnoreCase));
                if (user >= 0)
                {
                    lines[user] = "Username=" + loginName;
                }
                else
                {
                    lines.Insert(section + 1, "Username=" + loginName);
                }
            }

            File.WriteAllLines(path, lines);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
