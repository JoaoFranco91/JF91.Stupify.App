using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using JF91.Stupify.App.Core.Abstractions.Auth;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Streaming;
using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.Services;

public sealed class PlaybackEngine : ObservableObject, IPlaybackEngine, IDisposable
{
    private readonly IAudioOutput _audio;
    private readonly IStreamUrlBuilder _urls;
    private readonly ITokenStore _tokens;
    
    private TrackDto? _current;
    private bool _isPlaying;
    private int _positionSeconds;
    private int _suppressPlaybackEnded;
    
    private Exception? _lastError;
    public Exception? LastError => _lastError;
    
    private CancellationTokenSource? _tickCts;
    private Task? _tickTask;

    public event EventHandler? TrackChanged;
    public event EventHandler? PlaybackStateChanged;
    public event EventHandler<int>? PositionChanged;
    public event EventHandler<Exception>? PlaybackFailed;
    public event EventHandler? PlaybackEnded;

    public TrackDto? Current => _current;
    public bool IsPlaying => _isPlaying;
    public int PositionSeconds => _positionSeconds;
    public int DurationSeconds => _current?.DurationSeconds ?? 0;
    public int? CurrentTrackId => Current?.Id;
    
    public PlaybackEngine(IAudioOutput audio, IStreamUrlBuilder urls, ITokenStore tokens)
    {
        _audio = audio;
        _urls = urls;
        _tokens = tokens;

        _audio.PlaybackEnded += (_, __) =>
        {
            // If ended was triggered by our own stop/load, ignore it
            if (Volatile.Read(ref _suppressPlaybackEnded) > 0)
                return;

            ClearError();

            _isPlaying = false;
            OnPropertyChanged(nameof(IsPlaying));
            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);

            StopTicker();

            PlaybackEnded?.Invoke(this, EventArgs.Empty);
        };
    }

    public async Task SetCurrentAsync(TrackDto track, int positionSeconds)
    {
        _current = track;
        _positionSeconds = Math.Max(0, positionSeconds);
        _isPlaying = false;

        OnPropertyChanged(nameof(Current));
        OnPropertyChanged(nameof(CurrentTrackId));
        OnPropertyChanged(nameof(PositionSeconds));
        OnPropertyChanged(nameof(IsPlaying));
        OnPropertyChanged(nameof(DurationSeconds));
        TrackChanged?.Invoke(this, EventArgs.Empty);
        PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
        PositionChanged?.Invoke(this, _positionSeconds);

        try
        {
            ClearError();
            await LoadCurrentAsync(startPos: _positionSeconds, autoPlay: false);
        }
        catch (Exception ex)
        {
            // preload failed — keep state, but expose error instantly
            SetError(ex);
            // don’t crash UI by throwing if you prefer:
            // return;
            throw;
        }
    }

    public async Task PlayAsync(TrackDto track, CancellationToken ct = default)
    {
        // V1
        // Always treat PlayAsync as "start track from beginning"
        // _current = track;
        // _positionSeconds = 0;
        
        // V2
        // If new track: reset to 0
        if (_current?.Id != track.Id)
        {
            _current = track;
            _positionSeconds = 0;
        }

        OnPropertyChanged(nameof(Current));
        OnPropertyChanged(nameof(CurrentTrackId));
        OnPropertyChanged(nameof(PositionSeconds));
        TrackChanged?.Invoke(this, EventArgs.Empty);

        try
        {
            ClearError();

            using (SuppressEndedScope())
            {
                // V1
                // Always treat PlayAsync as "start track from beginning"
                //await LoadCurrentAsync(startPos: 0, autoPlay: true, ct);
                
                // V2 - Resume
                await LoadCurrentAsync(startPos: _positionSeconds, autoPlay: true, ct);
            }

            _isPlaying = true;
            OnPropertyChanged(nameof(IsPlaying));
            OnPropertyChanged(nameof(DurationSeconds));
            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);

            StartTicker();
        }
        catch (Exception ex)
        {
            _isPlaying = false;
            StopTicker();
            OnPropertyChanged(nameof(IsPlaying));
            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);

            SetError(ex);
            throw;
        }
    }
    
    public async Task PauseAsync(CancellationToken ct = default)
    {
        if (_current is null) return;

        try
        {
            ClearError();

            if (!_isPlaying) return;
            
            // ✅ snapshot position BEFORE pausing/stopping ticker
            _positionSeconds = _audio.PositionSeconds;
            OnPropertyChanged(nameof(PositionSeconds));
            PositionChanged?.Invoke(this, _positionSeconds);

            await _audio.PauseAsync(ct);
            _isPlaying = false;
            StopTicker();

            OnPropertyChanged(nameof(IsPlaying));
            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _isPlaying = false;
            StopTicker();
            OnPropertyChanged(nameof(IsPlaying));
            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);

            SetError(ex);
            throw;
        }
    }


    public async Task TogglePauseAsync(CancellationToken ct = default)
    {
        if (_current is null) return;

        try
        {
            ClearError();

            if (_isPlaying)
            {
                // ✅ snapshot BEFORE pausing
                _positionSeconds = _audio.PositionSeconds;
                OnPropertyChanged(nameof(PositionSeconds));
                PositionChanged?.Invoke(this, _positionSeconds);
                
                await _audio.PauseAsync(ct);
                _isPlaying = false;
                StopTicker();
            }
            else
            {
                await _audio.PlayAsync(ct);
                _isPlaying = true;
                StartTicker();
            }

            OnPropertyChanged(nameof(IsPlaying));
            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            // keep UI stable
            _isPlaying = false;
            StopTicker();
            OnPropertyChanged(nameof(IsPlaying));
            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);

            SetError(ex);
            throw;
        }
    }
    
    public async Task SeekAsync(int positionSeconds, CancellationToken ct = default)
    {
        if (_current is null) return;

        try
        {
            ClearError();

            positionSeconds = Math.Max(0, positionSeconds);
            
            // ✅ optimistic update (prevents momentary 0 in widget)
            _positionSeconds = positionSeconds;
            OnPropertyChanged(nameof(PositionSeconds));
            PositionChanged?.Invoke(this, _positionSeconds);
            
            await _audio.SeekAsync(positionSeconds, ct);

            // ✅ Read-back guard: AVPlayer may report 0 transiently.
            var reported = _audio.PositionSeconds;

            // accept if it’s close-ish, otherwise keep our optimistic value
            // (2s tolerance handles rounding/timescale)
            if (reported > 0 || positionSeconds <= 2 || Math.Abs(reported - positionSeconds) <= 2)
                _positionSeconds = reported;
            
            OnPropertyChanged(nameof(PositionSeconds));
            PositionChanged?.Invoke(this, _positionSeconds);
        }
        catch (Exception ex)
        {
            SetError(ex);
            throw;
        }
    }
    
    public async Task StopAsync(CancellationToken ct = default)
    {
        try
        {
            ClearError();

            using (SuppressEndedScope())
            {
                try
                {
                    await _audio.StopAsync(ct);
                }
                catch (Exception ex)
                {

                }
            }

            _isPlaying = false;
            StopTicker();

            OnPropertyChanged(nameof(IsPlaying));
            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _isPlaying = false;
            StopTicker();
            OnPropertyChanged(nameof(IsPlaying));
            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);

            SetError(ex);
            throw;
        }
    }
    
    private async Task LoadCurrentAsync(int startPos, bool autoPlay, CancellationToken ct = default)
    {
        if (_current is null) return;

        var token = await _tokens.GetAsync(ct);
        var url = _urls.Track(_current.Id);

        await _audio.LoadAsync(url, bearerToken: token, startPositionSeconds: startPos, ct: ct);

        if (autoPlay)
            await _audio.PlayAsync(ct);
    }
    
    private void SetCurrentInternal(TrackDto track, int positionSeconds, bool isPlaying)
    {
        _current = track;
        _positionSeconds = Clamp(positionSeconds, 0, track.DurationSeconds);
        _isPlaying = isPlaying;

        OnPropertyChanged(nameof(Current));
        OnPropertyChanged(nameof(PositionSeconds));
        OnPropertyChanged(nameof(IsPlaying));
        OnPropertyChanged(nameof(DurationSeconds));

        TrackChanged?.Invoke(this, EventArgs.Empty);
        PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
        PositionChanged?.Invoke(this, _positionSeconds);
    }

    private void StartTicker()
    {
        if (_tickCts != null) return;

        _tickCts = new CancellationTokenSource();
        _tickTask = Task.Run(() => TickLoopAsync(_tickCts.Token));
    }

    private void StopTicker()
    {
        try { _tickCts?.Cancel(); } catch { /* ignore */ }
        _tickCts = null;
    }

    private async Task TickLoopAsync(CancellationToken ct)
    {
        // tick each second while playing
        while (!ct.IsCancellationRequested)
        {
            try { await Task.Delay(1000, ct); }
            catch { break; }

            if (ct.IsCancellationRequested) break;

            var pos = _audio.PositionSeconds;
            if (pos != _positionSeconds)
            {
                _positionSeconds = pos;
                OnPropertyChanged(nameof(PositionSeconds));
                PositionChanged?.Invoke(this, _positionSeconds);
            }
        }
    }

    private static int Clamp(int v, int min, int max)
        => v < min ? min : (v > max ? max : v);

    public void Dispose()
    {
        StopTicker();
        _audio.Dispose();
    }

    // Optional helper for later when real audio updates position:
    public void SetPositionSeconds(int seconds)
    {
        seconds = Math.Max(0, seconds);
        if (_positionSeconds == seconds) return;
        _positionSeconds = seconds;
        OnPropertyChanged(nameof(PositionSeconds));
    }
    
    private void SetError(Exception ex)
    {
        _lastError = ex;
        OnPropertyChanged(nameof(LastError));
        PlaybackFailed?.Invoke(this, ex);
    }

    private void ClearError()
    {
        if (_lastError is null) return;
        _lastError = null;
        OnPropertyChanged(nameof(LastError));
    }
    
    private IDisposable SuppressEndedScope()
    {
        Interlocked.Increment(ref _suppressPlaybackEnded);
        return new ActionOnDispose(() => Interlocked.Decrement(ref _suppressPlaybackEnded));
    }

    private sealed class ActionOnDispose : IDisposable
    {
        private readonly Action _action;
        public ActionOnDispose(Action action) => _action = action;
        public void Dispose() => _action();
    }
}