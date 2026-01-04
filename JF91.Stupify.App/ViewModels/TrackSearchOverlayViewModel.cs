using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Track;
using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class TrackSearchOverlayViewModel : ViewModelBase
{
    private readonly ITracksApi _tracks;

    [ObservableProperty] private bool _isOpen;
    [ObservableProperty] private string _query = "";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string? _error;

    public ObservableCollection<TrackDto> Results { get; } = new();

    public TrackSearchOverlayViewModel(ITracksApi tracks)
        => _tracks = tracks;

    public void Open()
    {
        Error = null;
        IsOpen = true;
        Results.Clear();
        Query = "";
    }
    
    public void CloseOverlay() => Close();

    [RelayCommand]
    private void Close()
    {
        IsOpen = false;
        Error = null;
        Results.Clear();
        Query = "";
    }

    [RelayCommand]
    public async Task SearchAsync(CancellationToken ct = default)
    {
        if (IsBusy) return;
        if (string.IsNullOrEmpty(Query)) return;

        Error = null;
        IsBusy = true;
        try
        {
            var resp = await _tracks.ListAsync(new TrackListRequestDto
            {
                Query = string.IsNullOrWhiteSpace(Query) ? null : Query.Trim(),
                Page = 1,
                PageSize = 50,
                SortBy = "title",
                SortDir = "asc"
            }, ct);

            Results.Clear();

            if (!resp.Success || resp.Data is null)
            {
                Error = resp.Message;
                return;
            }

            foreach (var t in resp.Data)
                Results.Add(t);
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsBusy = false; }
    }
}
