using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System.Linq;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Services;
using JF91.Stupify.App.ViewModels;
using JF91.Stupify.App.Views;

namespace JF91.Stupify.App;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        DisableAvaloniaDataAnnotationValidation();

        var nav = AppServices.GetRequired<INavigationService>();
        var hostVm = AppServices.GetRequired<AppHostViewModel>();

        var hostView = new AppHostView { DataContext = hostVm };

        if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
        {
            singleView.MainView = hostView;
        }
        else if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow { Content = hostView };
            
            desktop.Exit += async (_, __) =>
            {
                try
                {
                    await AppServices.GetRequired<AppLifecycleSync>().OnBackgroundAsync();
                }
                catch { }
            };
        }

        // Navigate AFTER host is attached, then start boot AFTER render
        Dispatcher.UIThread.Post(() =>
        {
            nav.NavigateTo<BootViewModel>();
            if (nav.CurrentViewModel is BootViewModel boot)
                boot.Start();
        }, DispatcherPriority.Background);
    }

    private void DisableAvaloniaDataAnnotationValidation()
    {
        var toRemove = BindingPlugins.DataValidators
            .OfType<DataAnnotationsValidationPlugin>()
            .ToArray();

        foreach (var plugin in toRemove)
            BindingPlugins.DataValidators.Remove(plugin);
    }
}