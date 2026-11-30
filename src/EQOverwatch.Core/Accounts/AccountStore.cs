using System.Text.Json;

namespace EQOverwatch.Core.Accounts;

/// <summary>An EverQuest account: a name for it, the login name, and the password as <see cref="ISecretProtector"/> keeps it.</summary>
public sealed record EqAccount(string Name, string LoginName, string ProtectedPassword);

/// <summary>Keeps passwords so that only this Windows user on this PC can read them back.</summary>
public interface ISecretProtector
{
    string Protect(string secret);

    /// <summary>The secret, or null when it can't be read (another user or PC, or a damaged file).</summary>
    string? Unprotect(string protectedSecret);
}

/// <summary>
/// The accounts the Accounts tab logs into, kept in the data folder's private folder (never backed up, synced or shared). Passwords
/// are only ever stored protected.
/// </summary>
public sealed class AccountStore
{
    private readonly List<EqAccount> _accounts = new();
    private string? _path;

    public IReadOnlyList<EqAccount> All => _accounts;

    public void SetStoragePath(string path)
    {
        _path = path;
        _accounts.Clear();
        try
        {
            if (File.Exists(path) && JsonSerializer.Deserialize<List<EqAccount>>(File.ReadAllText(path)) is { } saved)
            {
                _accounts.AddRange(saved.Where(a => a.LoginName.Length > 0));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // starts empty
        }
    }

    /// <summary>Adds an account, or replaces the one with the same name.</summary>
    public void Save(EqAccount account)
    {
        int at = _accounts.FindIndex(a => a.Name.Equals(account.Name, StringComparison.OrdinalIgnoreCase));
        if (at >= 0)
        {
            _accounts[at] = account;
        }
        else
        {
            _accounts.Add(account);
        }

        Write();
    }

    public void Remove(string name)
    {
        _accounts.RemoveAll(a => a.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        Write();
    }

    private void Write()
    {
        if (_path is null)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            string temp = _path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(_accounts));
            File.Move(temp, _path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // kept in memory
        }
    }
}
