using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EQOverwatch.Core;
using EQOverwatch.Core.Firsts;

namespace EQOverwatch.App.Services;

/// <summary>One zone a marked mob was killed in on the ranking, with how many kills.</summary>
public sealed record AdminMarkZone([property: JsonPropertyName("z")] string Zone, [property: JsonPropertyName("k")] int Kills);

/// <summary>A block or a lock on the service: every zone (empty <see cref="Zone"/>) or one.</summary>
public sealed record AdminBlock(
    [property: JsonPropertyName("z")] string Zone,
    [property: JsonPropertyName("note")] string? Note,
    [property: JsonPropertyName("added")] long Added);

/// <summary>A mob on the shared raid boss list as the admin sees it.</summary>
public sealed record AdminMark(
    [property: JsonPropertyName("m")] string Mob,
    [property: JsonPropertyName("n")] int Installs,
    [property: JsonPropertyName("zones")] List<AdminMarkZone>? Zones,
    [property: JsonPropertyName("blocks")] List<AdminBlock>? Blocks,
    [property: JsonPropertyName("locks")] List<AdminBlock>? Locks = null);

/// <summary>
/// Reviewing the shared raid boss marks and blocking mobs that aren't raid bosses or locking ones that always are (EQ Overwatch Advanced). The admin key is typed in by
/// the user and kept encrypted for their Windows account.
/// </summary>
public sealed class RaidBossAdmin
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly HttpClient _http;
    private readonly Uri _base = new(Core.Drops.HttpSharedDropsService.DefaultAddress);

    public RaidBossAdmin(HttpClient http) => _http = http;

    private static string KeyPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        AppInfo.SettingsFolderName, "admin-key.bin");

    public static bool HasKey => File.Exists(KeyPath);

    public static void SaveKey(string key)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(KeyPath)!);
        File.WriteAllBytes(KeyPath, Dpapi.Protect(Encoding.UTF8.GetBytes(key.Trim())));
    }

    public static void ForgetKey()
    {
        if (File.Exists(KeyPath))
        {
            File.Delete(KeyPath);
        }
    }

    private static string? LoadKey()
    {
        try
        {
            return HasKey ? Encoding.UTF8.GetString(Dpapi.Unprotect(File.ReadAllBytes(KeyPath))) : null;
        }
        catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    public async Task<List<AdminMark>> MarksAsync(CancellationToken cancellation = default)
    {
        using var request = Authorized(HttpMethod.Get, "v1/admin/marks");
        using HttpResponseMessage response = await _http.SendAsync(request, cancellation);
        await ThrowIfFailed(response);
        Answer? answer = JsonSerializer.Deserialize<Answer>(await response.Content.ReadAsStringAsync(cancellation), Json);
        return answer?.Mobs ?? new List<AdminMark>();
    }

    /// <summary>Whether the service takes a key that isn't saved yet. Throws when the service can't be reached.</summary>
    public async Task<bool> IsKeyAsync(string key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(_base, "v1/admin/marks"));
        request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key.Trim());
        using HttpResponseMessage response = await _http.SendAsync(request);
        if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
        {
            return false;
        }

        await ThrowIfFailed(response);
        return true;
    }

    /// <summary>Replaces this install's ZEM Checklist kills; false when the service doesn't have that table yet.</summary>
    public async Task<bool> SendZemAsync(string id, byte[] file)
    {
        using var request = Authorized(HttpMethod.Put, $"v1/admin/zem/{Uri.EscapeDataString(id)}");
        request.Content = new ByteArrayContent(file);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/gzip");
        using HttpResponseMessage response = await _http.SendAsync(request);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return false;
        }

        await ThrowIfFailed(response);
        return true;
    }

    /// <summary>The ZEM Checklist kills of your other installs, or null when the service doesn't have that table yet.</summary>
    public async Task<string?> ReadZemAsync(string id)
    {
        using var request = Authorized(HttpMethod.Get, $"v1/admin/zem?skip={Uri.EscapeDataString(id)}");
        using HttpResponseMessage response = await _http.SendAsync(request);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        await ThrowIfFailed(response);
        return await response.Content.ReadAsStringAsync();
    }

    /// <summary>Blocks (or unblocks) the mob in <paramref name="zone"/>, or every zone when it is empty.</summary>
    public Task SetBlockedAsync(string mob, string zone, string note, bool blocked, CancellationToken cancellation = default) =>
        SetAsync("v1/admin/blocked", mob, zone, note, blocked, cancellation);

    /// <summary>Locks the mob as a raid boss (or unlocks it) in <paramref name="zone"/>, or every zone when it is empty. Takes off its block there.</summary>
    public Task SetLockedAsync(string mob, string zone, string note, bool locked, CancellationToken cancellation = default) =>
        SetAsync("v1/admin/locked", mob, zone, note, locked, cancellation);

    private async Task SetAsync(string path, string mob, string zone, string note, bool on, CancellationToken cancellation)
    {
        using var request = Authorized(on ? HttpMethod.Post : HttpMethod.Delete, path);
        request.Content = new StringContent(JsonSerializer.Serialize(new { m = mob, z = zone, note }), Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await _http.SendAsync(request, cancellation);
        await ThrowIfFailed(response);
    }

    /// <summary>The blocked and locked mobs as the app uses them, from the review list.</summary>
    public static RaidBossBlockList BlockList(IReadOnlyCollection<AdminMark> marks) =>
        new(marks.SelectMany(m => Entries(m, m.Blocks)), marks.SelectMany(m => Entries(m, m.Locks)));

    private static IEnumerable<RaidBossBlock> Entries(AdminMark mark, List<AdminBlock>? list) =>
        (list ?? new List<AdminBlock>()).Select(b => new RaidBossBlock(mark.Mob, b.Zone ?? string.Empty));

    private HttpRequestMessage Authorized(HttpMethod method, string path)
    {
        string key = LoadKey() ?? throw new InvalidOperationException("Paste the admin key first.");
        var request = new HttpRequestMessage(method, new Uri(_base, path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        return request;
    }

    private static async Task ThrowIfFailed(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            string text = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException((int)response.StatusCode == 403 ? "The admin key was refused." : $"The service answered {(int)response.StatusCode}: {text}");
        }
    }

    private sealed record Answer([property: JsonPropertyName("mobs")] List<AdminMark>? Mobs);

    /// <summary>Windows data protection for the current user (CryptProtectData).</summary>
    private static class Dpapi
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Blob
        {
            public int Size;
            public IntPtr Data;
        }

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptProtectData(ref Blob input, string? description, IntPtr entropy, IntPtr reserved, IntPtr prompt, int flags, out Blob output);

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptUnprotectData(ref Blob input, IntPtr description, IntPtr entropy, IntPtr reserved, IntPtr prompt, int flags, out Blob output);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr memory);

        public static byte[] Protect(byte[] data) => Run(data, protect: true);

        public static byte[] Unprotect(byte[] data) => Run(data, protect: false);

        private static byte[] Run(byte[] data, bool protect)
        {
            IntPtr buffer = Marshal.AllocHGlobal(data.Length);
            try
            {
                Marshal.Copy(data, 0, buffer, data.Length);
                var input = new Blob { Size = data.Length, Data = buffer };
                bool ok = protect
                    ? CryptProtectData(ref input, "EQ Overwatch admin key", IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out Blob output)
                    : CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out output);
                if (!ok)
                {
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                }

                var result = new byte[output.Size];
                Marshal.Copy(output.Data, result, 0, output.Size);
                LocalFree(output.Data);
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
    }
}
