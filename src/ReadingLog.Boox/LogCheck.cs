using Android.App.Usage;
using Android.Content;
using Android.OS;

namespace ReadingLog.Boox;

internal static class LogCheck
{
    private const string LastIdKey = "lastId";
    private static readonly Lock Gate = new();

    public static void Run(Context context, string trigger)
    {
        lock (Gate)
        {
            string result;
            try
            {
                using var preferences = context.GetSharedPreferences("state", FileCreationMode.Private)!;
                var summary = NeoReaderLog.ReadAfter(context, preferences.GetLong(LastIdKey, 0));
                preferences.Edit()!.PutLong(LastIdKey, summary.LastId)!.Commit();
                result = $"{summary.NewEntries} new, last id {summary.LastId}";
                if (summary.LastEvent is { } lastEvent)
                {
                    result += $", last event {lastEvent.ToLocalTime():MM-dd HH:mm}";
                }
            }
            catch (Exception exception)
            {
                result = $"FAILED {exception.GetType().Name}: {exception.Message}";
            }

            Record(context, $"{trigger}: {result} [{DeviceState(context)}]");
        }
    }

    public static void Record(Context context, string message) =>
        File.AppendAllText(HistoryPath(context), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}\n");

    public static IEnumerable<string> History(Context context) =>
        File.Exists(HistoryPath(context)) ? File.ReadLines(HistoryPath(context)).Reverse() : [];

    private static string HistoryPath(Context context) => Path.Combine(context.FilesDir!.AbsolutePath, "history.txt");

    private static string DeviceState(Context context)
    {
        var power = (PowerManager)context.GetSystemService(Context.PowerService)!;
        var usage = (UsageStatsManager)context.GetSystemService(Context.UsageStatsService)!;
        var screen = power.IsInteractive ? "on" : "off";
        var battery = power.IsIgnoringBatteryOptimizations(context.PackageName) ? "exempt" : "optimised";
        return $"screen {screen}, battery {battery}, bucket {(int)usage.AppStandbyBucket}";
    }
}
