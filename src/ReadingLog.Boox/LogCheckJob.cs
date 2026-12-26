using Android.App;
using Android.App.Job;
using Android.Content;

namespace ReadingLog.Boox;

[Service(Name = "uk.robospace.readinglog.LogCheckJob", Permission = "android.permission.BIND_JOB_SERVICE", Exported = true)]
internal sealed class LogCheckJob : JobService
{
    private const int JobId = 1;

    // Scheduling again restarts the hour, so opening the app often would keep pushing the next run away.
    public static void EnsureScheduled(Context context)
    {
        var scheduler = (JobScheduler)context.GetSystemService(JobSchedulerService)!;
        if (scheduler.GetPendingJob(JobId) is not null)
        {
            return;
        }

        var component = new ComponentName(context, Java.Lang.Class.FromType(typeof(LogCheckJob)));
        var job = new JobInfo.Builder(JobId, component)
            .SetPeriodic((long)TimeSpan.FromHours(1).TotalMilliseconds)!
            .SetRequiredNetworkType(NetworkType.Unmetered)!
            .SetPersisted(true)!
            .Build()!;
        var result = scheduler.Schedule(job);
        LogCheck.Record(context, $"job scheduled: {(result == JobScheduler.ResultSuccess ? "ok" : "REFUSED")}");
    }

    public override bool OnStartJob(JobParameters? @params)
    {
        Task.Run(() =>
        {
            LogCheck.Run(this, "background");
            JobFinished(@params, false);
        });
        return true;
    }

    public override bool OnStopJob(JobParameters? @params)
    {
        LogCheck.Record(this, "background: stopped by Android");
        return true;
    }
}
