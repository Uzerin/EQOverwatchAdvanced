namespace EQOverwatch.Core.Drops;

public sealed partial class DropStore
{
    /// <summary>Every item name in the drops, own and shared.</summary>
    public IReadOnlyList<string> ItemNames()
    {
        lock (_gate)
        {
            return _names.Items.ToList();
        }
    }
}
