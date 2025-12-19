using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using JF91.Stupify.App.ViewModels;

namespace JF91.Stupify.App.Views;

public partial class AppHostView : UserControl
{
    private INotifyPropertyChanged? _vmNotify;

    public AppHostView()
    {
        InitializeComponent();
        DataContextChanged += (_, __) => Wire();
        AttachedToVisualTree += (_, __) => Wire();
    }

    private void Wire()
    {
        // Unwire previous
        if (_vmNotify != null)
            _vmNotify.PropertyChanged -= OnHostVmPropertyChanged;

        _vmNotify = DataContext as INotifyPropertyChanged;
        if (_vmNotify != null)
            _vmNotify.PropertyChanged += OnHostVmPropertyChanged;

        RenderCurrent();
    }

    private void OnHostVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AppHostViewModel.CurrentViewModel))
            RenderCurrent();
    }

    private void RenderCurrent()
    {
        if (DataContext is not AppHostViewModel host)
        {
            Presenter.Content = null;
            return;
        }

        var vm = host.CurrentViewModel;

        Control? view = vm switch
        {
            BootViewModel   => new BootView(),
            LoginViewModel  => new LoginView(),
            CreateAccountViewModel  => new CreateAccountView(),
            ShellViewModel  => new ShellView(),
            PlayerViewModel => new PlayerView(),
            null            => null,
            _               => new TextBlock { Text = $"No view for: {vm.GetType().FullName}" }
        };

        if (view != null)
            view.DataContext = vm;

        Presenter.Content = view;
    }
}