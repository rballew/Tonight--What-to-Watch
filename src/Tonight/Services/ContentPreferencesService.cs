using System.Text.Json;
using Microsoft.Maui.Storage;

namespace Tonight.Services;

public class ContentPreferences
{
    public bool AvoidProfanity { get; set; } = false;

    public bool AvoidSexualContent { get; set; } = false;

    public bool AvoidViolence { get; set; } = false;

    public string MaximumMovieRating { get; set; } = "Any";

    public string MaximumTvRating { get; set; } = "Any";

    public string OriginalLanguage { get; set; } = "Any";

    public bool IncludeUnverifiedContent { get; set; } = true;
}

public class ContentPreferencesService
{
    private const string StorageKey =
        "content_preferences";

    // Load the user's content preferences
    public ContentPreferences GetPreferences()
    {
        string json = Preferences.Default.Get(
            StorageKey, "{}");

        return JsonSerializer.Deserialize<ContentPreferences>(
            json) ?? new ContentPreferences();
    }

    // Save the user's content preferences
    public void SavePreferences(
        ContentPreferences preferences)
    {
        string json = JsonSerializer.Serialize(preferences);

        Preferences.Default.Set(StorageKey, json);
    }

    // Reset content preferences
    public void ResetPreferences()
    {
        Preferences.Default.Remove(StorageKey);
    }
}