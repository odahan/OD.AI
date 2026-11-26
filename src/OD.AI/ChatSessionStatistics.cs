namespace OD.AI;

/// <summary>Provides in-memory statistics for a single acquired chat client.</summary>
public sealed class ChatSessionStatistics
{
    private readonly object _gate = new();
    private ChatSessionSnapshot _snapshot = new(default, default, default, default, default, default,
        default, default, default, default);

    internal ChatSessionStatistics()
    {
    }

    /// <summary>Returns a coherent snapshot of calls that have reached a terminal outcome.</summary>
    public ChatSessionSnapshot GetSnapshot() => Volatile.Read(ref _snapshot);

    internal void Record(OdAiStage outcome, TimeSpan elapsed, TimeSpan? firstText,
        long? inputTokens, long? outputTokens, long? totalTokens)
    {
        lock (_gate)
        {
            ChatSessionSnapshot current = _snapshot;
            Volatile.Write(ref _snapshot, current with
            {
                CompletedCalls = current.CompletedCalls + (outcome == OdAiStage.Completed ? 1 : 0),
                FailedCalls = current.FailedCalls + (outcome == OdAiStage.Failed ? 1 : 0),
                CancelledCalls = current.CancelledCalls + (outcome == OdAiStage.Cancelled ? 1 : 0),
                InterruptedCalls = current.InterruptedCalls + (outcome == OdAiStage.Interrupted ? 1 : 0),
                CumulativeCallDuration = current.CumulativeCallDuration + elapsed,
                StreamsWithVisibleText = current.StreamsWithVisibleText + (firstText.HasValue ? 1 : 0),
                CumulativeTimeToFirstVisibleText = current.CumulativeTimeToFirstVisibleText + firstText.GetValueOrDefault(),
                InputTokens = AddUsage(current.InputTokens, inputTokens),
                OutputTokens = AddUsage(current.OutputTokens, outputTokens),
                TotalTokens = AddUsage(current.TotalTokens, totalTokens)
            });
        }
    }

    private static ChatTokenStatistics AddUsage(ChatTokenStatistics current, long? count) =>
        count is long tokens ? new(current.ObservedTokens.GetValueOrDefault() + tokens, current.CallsWithUsage + 1) : current;
}

/// <summary>Contains immutable cumulative statistics for one chat session.</summary>
/// <param name="CompletedCalls">The number of calls that reached provider completion.</param>
/// <param name="FailedCalls">The number of failed calls, including timeouts.</param>
/// <param name="CancelledCalls">The number of calls cancelled by the caller or by client shutdown.</param>
/// <param name="InterruptedCalls">The number of streams abandoned by their consumers before provider completion.</param>
/// <param name="CumulativeCallDuration">The sum of elapsed call times, including overlapping calls.</param>
/// <param name="StreamsWithVisibleText">The number of ended streams that yielded visible text.</param>
/// <param name="CumulativeTimeToFirstVisibleText">The sum of delays to the first visible text in those streams.</param>
/// <param name="InputTokens">Input tokens and coverage.</param>
/// <param name="OutputTokens">Output tokens and coverage.</param>
/// <param name="TotalTokens">Total tokens and coverage as reported or derived by the adapter.</param>
public sealed record ChatSessionSnapshot(long CompletedCalls, long FailedCalls, long CancelledCalls, long InterruptedCalls,
    TimeSpan CumulativeCallDuration, long StreamsWithVisibleText, TimeSpan CumulativeTimeToFirstVisibleText,
    ChatTokenStatistics InputTokens, ChatTokenStatistics OutputTokens, ChatTokenStatistics TotalTokens)
{
    /// <summary>Gets the number of calls with a terminal outcome.</summary>
    public long EndedCalls => CompletedCalls + FailedCalls + CancelledCalls + InterruptedCalls;
}

/// <summary>Aggregates one token metric across the calls that supplied it.</summary>
/// <param name="ObservedTokens">The sum of observed counts, or null if no call supplied this metric.</param>
/// <param name="CallsWithUsage">The number of ended calls that supplied the metric.</param>
public readonly record struct ChatTokenStatistics(decimal? ObservedTokens, long CallsWithUsage);
