using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Widget;

namespace ReadingLog.Boox;

[Activity(Label = "ReadingLog", MainLauncher = true, Exported = true, LaunchMode = LaunchMode.SingleTop)]
internal sealed class MainActivity : Activity
{
    private const string ReadPermission = "com.onyx.READ_APP_DATA";
    private const int HistoryLines = 200;
    private TextView _history = null!;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        _history = new TextView(this) { TextSize = 16 };
        _history.SetPadding(32, 32, 32, 32);
        _history.SetTextColor(Android.Graphics.Color.Black);
        var scroll = new ScrollView(this);
        scroll.AddView(_history);
        SetContentView(scroll);

        if (IsDefined(ReadPermission) && CheckSelfPermission(ReadPermission) != Permission.Granted)
        {
            RequestPermissions([ReadPermission], 1);
        }
    }

    protected override void OnResume()
    {
        base.OnResume();
        LogCheckJob.EnsureScheduled(this);
        CheckNow();
    }

    public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        LogCheck.Record(this, $"permission: {grantResults.FirstOrDefault(Permission.Denied)}");
    }

    // Firmware 4.2 on the Note Air 3 doesn't have the permission; the Go 7 does.
    private bool IsDefined(string permission)
    {
        try
        {
            PackageManager!.GetPermissionInfo(permission, 0);
            return true;
        }
        catch (PackageManager.NameNotFoundException)
        {
            return false;
        }
    }

    private async void CheckNow()
    {
        var lines = await Task.Run(() =>
        {
            LogCheck.Run(this, "opened");
            return LogCheck.History(this).Take(HistoryLines).ToList();
        });
        _history.Text = string.Join("\n\n", lines);
    }
}
