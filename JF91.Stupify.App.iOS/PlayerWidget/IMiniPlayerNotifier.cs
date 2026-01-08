namespace JF91.Stupify.App.iOS.PlayerWidget;

public interface IMiniPlayerNotifier
{
    void ShowOrUpdate();  // ensure notification is visible with current track
    void Hide();          // remove notification/service
}