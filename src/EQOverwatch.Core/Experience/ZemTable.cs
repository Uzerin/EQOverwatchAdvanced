using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace EQOverwatch.Core.Experience;

/// <summary>A zone's modifier worked out from checklist kills.</summary>
/// <param name="Value">How its experience compares with the middle zone (1.00); null while it can't be compared yet.</param>
/// <param name="Kills">The kills it rests on.</param>
public sealed record ZemResult(string Zone, ZoneHeat Heat, double? Value, int Kills);

/// <summary>
/// The new zone experience modifiers: only from kills made for the ZEM Checklist, by characters of whoever has the admin key. Two zones are
/// only compared on kills of the same mob level made by the same character at the same level, so nothing else that changes experience
/// (a server's rate, experience going to ability points) can look like a zone.
/// </summary>
public static class ZemTable
{
    /// <summary>Character and mob level pairs a zone must share with others.</summary>
    public const int MatchupsNeeded = 3;

    /// <summary>From this level on experience can go to ability points, a split every persona keeps for itself.</summary>
    public const int AbilityPointsFrom = 51;

    public const string Format = "EQOverwatchZem";

    /// <summary>The most rows one install sends.</summary>
    public const int MaxRows = 6000;

    /// <summary>
    /// Your kills as the table takes them: each character on its own, and from level 51 each of its personas. On a day it switched personas
    /// (empty from <paramref name="persona"/>) its kills are only compared with that day's.
    /// </summary>
    public static List<ExpCell> Cells(IReadOnlyList<DayKillRow> rows, bool hasPerk, Func<string, string, int, string> persona, Func<string, string, int, ZoneHeat> heat,
        Func<string, string, int, bool> skip) =>
        ExpByLevel.WithoutOddDays(rows).Where(r => ZemChecklist.IsLevel(r.Kill.Level)).GroupBy(r => (r.Server, Player: r.Kill.Level < AbilityPointsFrom ? r.Character
                : persona(r.Character, r.Server, r.Kill.Day) is { Length: > 0 } on ? $"{r.Character}|{on}" : $"{r.Character}|{r.Kill.Day}"))
            .SelectMany(g => ExpByLevel.Cells(g, g.Key.Player, hasPerk, heat, skip)).Where(c => c.Heat != ZoneHeat.Unknown).ToList();

    /// <summary>The upload: gzip JSON { format, rows }; characters are numbers, not names.</summary>
    public static byte[] Pack(IReadOnlyList<ExpCell> cells)
    {
        var numbers = new Dictionary<(string, string), int>();
        int Number(ExpCell c) => numbers.TryGetValue((c.Server, c.Player), out int n) ? n : numbers[(c.Server, c.Player)] = numbers.Count + 1;
        string json = JsonSerializer.Serialize(new
        {
            format = Format,
            rows = cells.Take(MaxRows).Select(c => new object[] { c.Server.ToLowerInvariant(), Number(c), c.Zone, (int)c.Heat, c.Level, c.MobLevel, c.Kills, Math.Round(c.Average, 5), c.Rated ? 1 : 0 }),
        });
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(Encoding.UTF8.GetBytes(json));
        }

        return output.ToArray();
    }

    /// <summary>The service's answer, { installs: [rows, ...] }.</summary>
    public static List<ExpCell> Parse(string json)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        int install = 0;
        var cells = new List<ExpCell>();
        foreach (JsonElement rows in doc.RootElement.GetProperty("installs").EnumerateArray())
        {
            install++;
            cells.AddRange(rows.EnumerateArray().Select(r => new ExpCell(r[0].GetString() ?? string.Empty, $"{install}/{r[1].GetInt32()}", r[4].GetInt32(), r[5].GetInt32(),
                r[2].GetString() ?? string.Empty, (ZoneHeat)r[3].GetInt32(), r[6].GetInt32(), r[7].GetDouble(), r[8].GetInt32() == 1)));
        }

        return cells;
    }

    /// <summary>The cells the table may use: a zone counts at a character level once it has all its kills there.</summary>
    public static List<ExpCell> Usable(IEnumerable<ExpCell> cells)
    {
        List<ExpCell> all = cells.Where(c => ZemChecklist.IsLevel(c.Level) && c.Heat != ZoneHeat.Unknown && c.Average > 0 && c.Kills > 0).ToList();
        ZemKills kills = ZemChecklist.Count(all);
        return all.Where(c => kills.At(c.Zone, c.Heat, c.Level).Kills >= ZemChecklist.Kills).ToList();
    }

    public static List<ZemResult> Work(IReadOnlyList<ExpCell> cells)
    {
        var zones = new Dictionary<(string, ZoneHeat), int>();
        var names = new List<(string Zone, ZoneHeat Heat)>();
        var like = new Dictionary<(string, string, int, int), int>();
        var obs = new (int A, int B, double Y, double N)[cells.Count];
        for (int i = 0; i < cells.Count; i++)
        {
            ExpCell c = cells[i];
            (string, ZoneHeat) id = (ZemZones.Key(c.Zone), c.Heat);
            if (!zones.TryGetValue(id, out int b))
            {
                zones[id] = b = names.Count;
                names.Add((c.Zone, c.Heat));
            }

            (string, string, int, int) same = (c.Server, c.Player, c.Level, c.MobLevel);
            if (!like.TryGetValue(same, out int a))
            {
                like[same] = a = like.Count;
            }

            obs[i] = (a, b, Math.Log(c.Average), Math.Min(c.Kills, 20));
        }

        // Matchups: kills two zones or more have alike. They also tell which zones can be compared at all.
        int[] parent = Enumerable.Range(0, names.Count).ToArray();
        int Root(int z) => parent[z] == z ? z : parent[z] = Root(parent[z]);
        var matchups = new int[names.Count];
        foreach (var group in obs.GroupBy(o => o.A).Select(g => g.Select(o => o.B).Distinct().ToList()).Where(g => g.Count > 1))
        {
            foreach (int z in group)
            {
                matchups[z]++;
                parent[Root(z)] = Root(group[0]);
            }
        }

        double[] zone = Solve(obs, like.Count, names.Count);
        List<int> enough = Enumerable.Range(0, names.Count).Where(z => matchups[z] >= MatchupsNeeded).ToList();
        int main = enough.GroupBy(Root).OrderByDescending(g => g.Any(z => names[z].Heat == ZoneHeat.Normal)).ThenByDescending(g => g.Count())
            .ThenByDescending(g => g.Sum(z => matchups[z])).Select(g => g.Key).DefaultIfEmpty(-1).First();
        List<double> middle = enough.Where(z => Root(z) == main && names[z].Heat == ZoneHeat.Normal).Select(z => zone[z]).Order().ToList();
        double one = middle.Count == 0 ? 0 : (middle[(middle.Count - 1) / 2] + middle[middle.Count / 2]) / 2;
        return names.Select((n, z) => new ZemResult(n.Zone, n.Heat, middle.Count > 0 && matchups[z] >= MatchupsNeeded && Root(z) == main ? Math.Exp(zone[z] - one) : null,
            cells.Where(c => c.Heat == n.Heat && ZemZones.Key(c.Zone) == ZemZones.Key(n.Zone)).Sum(c => c.Kills))).ToList();
    }

    /// <summary>Fits every amount as (what that kill gives that character) x (the zone); amounts that don't fit lose their weight.</summary>
    private static double[] Solve((int A, int B, double Y, double N)[] obs, int kinds, int zones)
    {
        const double Fine = 0.03; // amounts within 3% of the fit count in full
        var a = new double[kinds];
        var b = new double[zones];
        double[] w = obs.Select(o => o.N).ToArray();
        for (int round = 0; round < 30; round++)
        {
            for (int i = 0; round > 0 && i < obs.Length; i++)
            {
                w[i] = obs[i].N * Fine / Math.Max(Fine, Math.Abs(obs[i].Y - a[obs[i].A] - b[obs[i].B]));
            }

            double moved = 1;
            for (int sweep = 0; sweep < 500 && moved > 1e-7; sweep++)
            {
                moved = Math.Max(Step(a, o => o.A, o => b[o.B]), Step(b, o => o.B, o => a[o.A]));
            }
        }

        return b;

        double Step(double[] x, Func<(int A, int B, double Y, double N), int> at, Func<(int A, int B, double Y, double N), double> other)
        {
            var sum = new double[x.Length];
            var weight = new double[x.Length];
            for (int i = 0; i < obs.Length; i++)
            {
                sum[at(obs[i])] += w[i] * (obs[i].Y - other(obs[i]));
                weight[at(obs[i])] += w[i];
            }

            double most = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double to = weight[i] > 0 ? sum[i] / weight[i] : 0;
                most = Math.Max(most, Math.Abs(to - x[i]));
                x[i] = to;
            }

            return most;
        }
    }
}
