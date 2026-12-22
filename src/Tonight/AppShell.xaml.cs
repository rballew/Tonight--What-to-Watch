namespace Tonight;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();

        Routing.RegisterRoute(
            nameof(SavedTitlesPage),
            typeof(SavedTitlesPage));

        Routing.RegisterRoute(
            nameof(StreamingSettingsPage),
            typeof(StreamingSettingsPage));

        Routing.RegisterRoute(
            nameof(ContentSettingsPage),
            typeof(ContentSettingsPage));

        Routing.RegisterRoute(
            nameof(TasteProfilePage),
            typeof(TasteProfilePage));
	}
}




