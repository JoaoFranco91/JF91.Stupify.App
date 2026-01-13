using System;
using Avalonia;
using Avalonia.Input;
using Avalonia.Input.GestureRecognizers;

namespace JF91.Stupify.App.Controls.MyPullToRefresh;
public class StupifyPullGestureRecognizer : GestureRecognizer
{
    internal static int MinPullDetectionSize = 50;
    
    // ✅ NEW: How far finger must move before we treat it as a pull (tune for Android)
    public static double PullStartThreshold = 14; // px (try 12..18)
    
    private Point _initialPosition;
    private int _gestureId;
    private IPointer? _tracking;
    
    private bool _pullStarted;     // ✅ only true after threshold exceeded
    private bool _pullInProgress;

    /// <summary>
    /// Defines the <see cref="PullDirection"/> property.
    /// </summary>
    public static readonly StyledProperty<PullDirection> PullDirectionProperty =
        AvaloniaProperty.Register<StupifyPullGestureRecognizer, PullDirection>(nameof(PullDirection));

    public PullDirection PullDirection
    {
        get => GetValue(PullDirectionProperty);
        set => SetValue(PullDirectionProperty, value);
    }

    public StupifyPullGestureRecognizer(PullDirection pullDirection)
    {
        PullDirection = pullDirection;
    }

    public StupifyPullGestureRecognizer() { }

    protected override void PointerCaptureLost(IPointer pointer)
    {
        if (_tracking == pointer)
        {
            EndPull();
        }
    }

    protected override void PointerMoved(PointerEventArgs e)
    {
        if (_tracking != e.Pointer || Target is not Visual visual)
            return;

        var current = e.GetPosition(visual);
        var dx = current.X - _initialPosition.X;
        var dy = current.Y - _initialPosition.Y;

        // ✅ Determine movement in the intended pull direction
        double primary = PullDirection switch
        {
            PullDirection.TopToBottom => dy,
            PullDirection.BottomToTop => -dy,
            PullDirection.LeftToRight => dx,
            PullDirection.RightToLeft => -dx,
            _ => 0
        };

        // If moving opposite direction or barely moving, do NOTHING.
        if (primary <= 0)
            return;

        // ✅ Don’t start the gesture until finger moved enough (fixes “taps are hard”)
        if (!_pullStarted)
        {
            if (primary < PullStartThreshold)
                return;

            _pullStarted = true;
            _pullInProgress = true;

            // ✅ Only now we capture (so taps aren’t stolen by tiny jitter)
            Capture(e.Pointer);
        }

        // Now that we are pulling, compute delta in the pull axis only
        Vector delta = PullDirection switch
        {
            PullDirection.TopToBottom => new Vector(0, primary),
            PullDirection.BottomToTop => new Vector(0, primary),
            PullDirection.LeftToRight => new Vector(primary, 0),
            PullDirection.RightToLeft => new Vector(primary, 0),
            _ => default
        };

        var pullArgs = new PullGestureEventArgs(_gestureId, delta, PullDirection);
        Target?.RaiseEvent(pullArgs);

        // If your refresh pipeline sets Handled, propagate it.
        // IMPORTANT: only after pull started.
        e.Handled = pullArgs.Handled;
    }

    protected override void PointerPressed(PointerPressedEventArgs e)
    {
        if (Target is not Visual visual)
            return;

        if (e.Pointer.Type is not (PointerType.Touch or PointerType.Pen))
            return;

        var position = e.GetPosition(visual);
        var bounds = visual.Bounds;

        bool canPull = PullDirection switch
        {
            PullDirection.TopToBottom => CanPullFromTopOverride(position, bounds),
            PullDirection.BottomToTop => position.Y > Math.Min(bounds.Height - MinPullDetectionSize, bounds.Height - (bounds.Height * 0.1)),
            PullDirection.LeftToRight => position.X < Math.Max(MinPullDetectionSize, bounds.Width * 0.1),
            PullDirection.RightToLeft => position.X > Math.Min(bounds.Width - MinPullDetectionSize, bounds.Width - (bounds.Width * 0.1)),
            _ => false
        };

        if (!canPull)
            return;

        _gestureId = PullGestureEventArgs.GetNextFreeId();
        _tracking = e.Pointer;
        _initialPosition = position;

        _pullStarted = false;
        _pullInProgress = false;
    }

    protected override void PointerReleased(PointerReleasedEventArgs e)
    {
        if (_tracking == e.Pointer && _pullInProgress)
        {
            EndPull();
        }
    }

    protected virtual bool CanPullFromTopOverride(Point position, Rect bounds)
    {
        // Default behaviour (you override this in the adapter recognizer)
        return position.Y < Math.Max(MinPullDetectionSize, bounds.Height * 0.1);
    }

    private void EndPull()
    {
        _tracking = null;
        _initialPosition = default;

        var wasPulling = _pullInProgress;

        _pullStarted = false;
        _pullInProgress = false;

        if (wasPulling)
            Target?.RaiseEvent(new PullGestureEndedEventArgs(_gestureId, PullDirection));
    }
}