namespace JF91.Stupify.App.Android.PlayerWidget;

public interface IMiniPlayerNotifier
{
    void ShowOrUpdate();  // ensure notification is visible with current track
    void Hide();          // remove notification/service
}