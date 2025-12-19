using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using Microsoft.Extensions.DependencyInjection;

namespace JF91.Stupify.App.Services;

public sealed partial class NavigationService : ObservableObject, INavigationService
{
    private readonly IServiceProvider _sp;
    private readonly Stack<object> _stack = new();

    [ObservableProperty]
    private object? _currentViewModel; // <- nullable, no null!
    
    public bool CanGoBack => _stack.Count > 0;

    public NavigationService(IServiceProvider sp) => _sp = sp;

    public void NavigateTo<TViewModel>() where TViewModel : notnull
    {
        var vm = _sp.GetRequiredService<TViewModel>();
        NavigateTo(vm);
    }

    public void NavigateTo(object viewModel)
    {
        if (CurrentViewModel is not null)
            _stack.Push(CurrentViewModel);

        CurrentViewModel = viewModel;
    }

    public void GoBack()
    {
        if (_stack.Count == 0) return;
        CurrentViewModel = _stack.Pop();
    }
}