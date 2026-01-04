using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace JF91.Stupify.App.ViewModels;

public abstract class ViewModelBase : ObservableObject, IDisposable
{
    public virtual void Dispose()
    {
        // default: nothing
    }
}