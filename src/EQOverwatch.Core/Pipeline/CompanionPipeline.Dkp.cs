namespace EQOverwatch.Core.Pipeline;

// The chat lines Guild DKP bidding reads.
public sealed partial class CompanionPipeline
{
    public Dkp.DkpChatSink DkpChat { get; } = new();

    partial void AddEditionSinks(List<ITriggerLineSink> sinks) => sinks.Add(DkpChat);
}
