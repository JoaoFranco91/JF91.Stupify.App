using System;
using Avalonia;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Desktop.Playback;
using Microsoft.Extensions.DependencyInjection;

namespace JF91.Stupify.App.Desktop;

sealed class Program
{
    [STAThread]
    public static void Main(string[] args)
    { 
        AppDomain.CurrentDomain.FirstChanceException += (_, e) =>
        {
            System.Diagnostics.Debug.WriteLine(e.Exception.ToString());
        };
        
        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .AfterSetup(_ =>
            {
                AppServices.Build(services =>
                {
                    services.AddDesktopServices();
                });
            })
            .LogToTrace();
}