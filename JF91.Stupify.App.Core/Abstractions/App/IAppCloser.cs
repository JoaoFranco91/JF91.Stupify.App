namespace JF91.Stupify.App.Core.Abstractions.App;

public interface IAppCloser
{
    void ExitApp(bool stopPlayback = true, bool flushReporter = true, bool stopWidget = true, bool killApp = true);

    void StopPlayback();
    void FlushReporter();
    void StopWidget();
    void KillApp();
}