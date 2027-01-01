using System.Net.Http;
using EQOverwatch.Core.Experience;

namespace EQOverwatch.App.Services;

/// <summary>Sends and reads the kills of the new ZEM table. Both need the admin key.</summary>
public interface IZemService
{
    /// <summary>A key is saved on this PC (Review Marks uses the same one).</summary>
    bool HasKey { get; }

    /// <summary>Asks the service whether it takes the key, and saves it when it does.</summary>
    Task<bool> TakeKeyAsync(string key);

    /// <summary>False when the service doesn't have the table yet.</summary>
    Task<bool> UploadAsync(string id, IReadOnlyList<ExpCell> cells);

    /// <summary>The kills of your other installs.</summary>
    Task<IReadOnlyList<ExpCell>> DownloadAsync(string id);
}

/// <summary>The real service.</summary>
public sealed class HttpZemService : IZemService
{
    private readonly RaidBossAdmin _admin;

    public HttpZemService(HttpClient http) => _admin = new RaidBossAdmin(http);

    public bool HasKey => RaidBossAdmin.HasKey;

    public async Task<bool> TakeKeyAsync(string key)
    {
        if (!await _admin.IsKeyAsync(key))
        {
            return false;
        }

        RaidBossAdmin.SaveKey(key);
        return true;
    }

    public Task<bool> UploadAsync(string id, IReadOnlyList<ExpCell> cells) => _admin.SendZemAsync(id, ZemTable.Pack(cells));

    public async Task<IReadOnlyList<ExpCell>> DownloadAsync(string id) => await _admin.ReadZemAsync(id) is { } json ? ZemTable.Parse(json) : Array.Empty<ExpCell>();
}
