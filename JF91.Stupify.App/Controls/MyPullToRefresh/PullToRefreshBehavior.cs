using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace JF91.Stupify.App.Controls.MyPullToRefresh;

public sealed class PullToRefreshBehavior
{
    private readonly Control _root;
    private readonly Border _indicator;
    private readonly TextBlock _text;
    private readonly TranslateTransform _translate;
    private readonly Func<Task> _refresh;

    private ScrollViewer? _sv;

    private bool _tracking;
    private bool _refreshing;
    private Point _start;
    private double _currentPull;

    // Tune these
    private const double MaxPull = 140;
    private const double TriggerPull = 90;
    private const double RubberBand = 0.55;

    public PullToRefreshBehavior(
        Control root,
        Border indicator,
        TextBlock text,
        TranslateTransform translate,
        Func<Task> refresh)
    {
        _root = root;
        _indicator = indicator;
        _text = text;
        _translate = translate;
        _refresh = refresh;
    }

    public void Attach()
    {
        // We want pointer events even if inner controls handle them,
        // so use TUNNEL on the root.
        _root.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel);
        _root.AddHandler(InputElement.PointerMovedEvent, OnPointerMoved, RoutingStrategies.Tunnel);
        _root.AddHandler(InputElement.PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Tunnel);

        _root.AttachedToVisualTree += (_, _) =>
        {
            _sv = _root.FindDescendantOfType<ScrollViewer>();
        };
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_refreshing) return;

        _sv ??= _root.FindDescendantOfType<ScrollViewer>();
        if (_sv is null) return;

        // Only start pull-to-refresh if we are effectively at top
        if (_sv.Offset.Y > 0.5) return;

        _tracking = true;
        _start = e.GetPosition(_root);
        _currentPull = 0;
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_tracking || _refreshing) return;
        if (_sv is null) return;

        // If user scrolled down a bit, stop tracking
        if (_sv.Offset.Y > 0.5)
        {
            ResetVisuals();
            _tracking = false;
            return;
        }

        var p = e.GetPosition(_root);
        var dy = p.Y - _start.Y;

        // Only downward drag should pull
        if (dy <= 0)
        {
            SetPull(0);
            return;
        }

        // Rubber band feel
        var pull = Math.Min(MaxPull, dy * RubberBand);
        SetPull(pull);

        // If we're pulling, prevent the gesture from being consumed as normal scroll
        // (this is what makes it work "from anywhere")
        e.Handled = pull > 2;
    }

    private async void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_tracking || _refreshing) return;
        _tracking = false;

        if (_currentPull >= TriggerPull)
        {
            _refreshing = true;
            _text.Text = "Refreshing...";
            await AnimateToAsync(TriggerPull);

            try
            {
                await _refresh();
            }
            catch
            {
                // swallow; your VM already sets Error
            }

            await AnimateToAsync(0);
            _text.Text = "Pull to refresh";
            _refreshing = false;
        }
        else
        {
            await AnimateToAsync(0);
        }
    }

    private void SetPull(double pull)
    {
        _currentPull = pull;
        _translate.Y = pull;
        _indicator.Height = pull;

        _text.Text = pull >= TriggerPull ? "Release to refresh" : "Pull to refresh";
    }

    private void ResetVisuals()
    {
        _translate.Y = 0;
        _indicator.Height = 0;
        _text.Text = "Pull to refresh";
    }

    private async Task AnimateToAsync(double target)
    {
        // Simple animation loop (fast + reliable)
        var start = _translate.Y;
        var durationMs = 160;
        var steps = 12;

        for (int i = 1; i <= steps; i++)
        {
            var t = (double)i / steps;
            var v = start + (target - start) * EaseOut(t);
            SetPull(v);
            await Task.Delay(durationMs / steps);
        }

        SetPull(target);
    }

    private static double EaseOut(double t) => 1 - Math.Pow(1 - t, 3);
}

// Helper to find ScrollViewer
internal static class VisualTreeHelpers
{
    public static T? FindDescendantOfType<T>(this Control control) where T : class
    {
        if (control is T hit) return hit;

        if (control is Visual visual)
        {
            foreach (var child in visual.GetVisualChildren())
            {
                if (child is Control c)
                {
                    var r = c.FindDescendantOfType<T>();
                    if (r is not null) return r;
                }
            }
        }

        return null;
    }
}