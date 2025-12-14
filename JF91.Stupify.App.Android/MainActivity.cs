using Android.App;
using Android.Content.PM;
using Avalonia;
using Avalonia.Android;
using JF91.Stupify.App.Composition;

namespace JF91.Stupify.App.Android;

[Activity
(
    Label = "JF91.Stupify.App.Android",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode
)]
public class MainActivity : AvaloniaMainActivity<App>
{
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        // Build DI container + register platform services
        AppServices.Build(services =>
        {
            services.AddAndroidPlatform();
        });

        return base.CustomizeAppBuilder(builder)
            .WithInterFont();
    }
}