using System;
using System.Collections.ObjectModel;
using System.Linq;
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
    [ObservableProperty] private bool _isLoadingMore;
    [ObservableProperty] private string? _error;

    public ObservableCollection<TrackDto> Results { get; } = new();
    
    // paging state
    private int _page = 1;
    private const int _pageSize = 10;
    private bool _hasMore = true;

    // optional: prevent stale parallel loads
    private CancellationTokenSource? _loadCts;

    public TrackSearchOverlayViewModel(ITracksApi tracks)
        => _tracks = tracks;

    public void Open()
    {
        Error = null;
        IsOpen = true;
        
        // reset UI
        Results.Clear();
        Query = "";
        
        ResetPaging();
        IsBusy = false;
        IsLoadingMore = false;

        _loadCts?.Cancel();
    }
    
    public void CloseOverlay() => Close();

    [RelayCommand]
    private void Close()
    {
        _loadCts?.Cancel();

        IsOpen = false;
        Error = null;
        Results.Clear();
        Query = "";

        ResetPaging();
        IsBusy = false;
        IsLoadingMore = false;
    }

    [RelayCommand]
    public async Task SearchAsync(CancellationToken ct = default)
    {
        if (IsBusy) return;

        var q = Query?.Trim();
        if (string.IsNullOrWhiteSpace(q)) return;

        Error = null;
        IsBusy = true;
        IsLoadingMore = false;

        // cancel any in-flight paging call
        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _loadCts.Token);

        try
        {
            Results.Clear();
            ResetPaging();

            var resp = await _tracks.ListAsync(BuildRequest(page: 1), linked.Token);
            if (!resp.Success || resp.Data is null)
            {
                Error = resp.Message;
                _hasMore = false;
                return;
            }

            foreach (var t in resp.Data)
                Results.Add(t);

            _page = 1;
            _hasMore = resp.Data.Count >= _pageSize;
        }
        catch (OperationCanceledException)
        {
            // ignore
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task LoadMoreAsync(CancellationToken ct = default)
    {
        // must have a valid query and be open
        if (!IsOpen) return;

        var q = Query?.Trim();
        if (string.IsNullOrWhiteSpace(q)) return;

        if (IsBusy || IsLoadingMore) return;
        if (!_hasMore) return;

        Error = null;
        IsLoadingMore = true;

        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _loadCts.Token);

        try
        {
            var nextPage = _page + 1;

            var resp = await _tracks.ListAsync(BuildRequest(page: nextPage), linked.Token);
            if (!resp.Success || resp.Data is null)
            {
                Error = resp.Message;
                return;
            }

            if (resp.Data.Count == 0)
            {
                _hasMore = false;
                return;
            }

            // avoid duplicates across pages (defensive)
            foreach (var t in resp.Data)
            {
                if (Results.Any(x => x.Id == t.Id))
                    continue;

                Results.Add(t);
            }

            _page = nextPage;
            _hasMore = resp.Data.Count >= _pageSize;
        }
        catch (OperationCanceledException)
        {
            // ignore
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
        finally
        {
            IsLoadingMore = false;
        }
    }

    private void ResetPaging()
    {
        _page = 1;
        _hasMore = true;
    }

    private TrackListRequestDto BuildRequest(int page) => new()
    {
        Query = string.IsNullOrWhiteSpace(Query) ? null : Query.Trim(),
        Page = page,
        PageSize = _pageSize,
        SortBy = "title",
        SortDir = "asc"
    };

    public override void Dispose()
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        base.Dispose();
    }
}
