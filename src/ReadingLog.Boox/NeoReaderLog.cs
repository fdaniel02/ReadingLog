using Android.Content;

namespace ReadingLog.Boox;

internal sealed record LogSummary(long LastId, int NewEntries, DateTimeOffset? LastEvent);

internal static class NeoReaderLog
{
    private static readonly Android.Net.Uri Uri = new Android.Net.Uri.Builder()
        .Scheme(ContentResolver.SchemeContent)!
        .Authority("com.onyx.kreader.statistics.provider")!
        .AppendPath("OnyxStatisticsModel")!
        .Build()!;

    public static LogSummary ReadAfter(Context context, long afterId)
    {
        using var cursor = context.ContentResolver!.Query(
            Uri, ["id", "eventTime"], "id > ?", [afterId.ToString()], "id")
            ?? throw new InvalidOperationException("NeoReader returned no cursor");

        var lastId = afterId;
        var newEntries = 0;
        var lastEventMs = 0L;
        while (cursor.MoveToNext())
        {
            lastId = Math.Max(lastId, cursor.GetLong(0));
            lastEventMs = Math.Max(lastEventMs, cursor.GetLong(1));
            newEntries++;
        }

        return new LogSummary(
            lastId, newEntries, newEntries == 0 ? null : DateTimeOffset.FromUnixTimeMilliseconds(lastEventMs));
    }
}
