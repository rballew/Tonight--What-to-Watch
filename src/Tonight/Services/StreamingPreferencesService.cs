using System.Text.Json;
using Microsoft.Maui.Storage;

namespace Tonight.Services;

public class StreamingPreferences
{
    public string Country { get; set; } = "US";

    public HashSet<int> SelectedProviderIds { get; set; } = new();

    public List<string> CustomServiceNames { get; set; } = new();

    public bool IncludeFreeServices { get; set; } = true;

    public bool IncludeRentalsAndPurchases { get; set; } = false;

    public bool HasConfigured { get; set; } = false;
}

public class StreamingPreferencesService
{
    private const string StorageKey =
        "streaming_preferences";

    // Load the user's streaming preferences
    public StreamingPreferences GetPreferences()
    {
        string json = Preferences.Default.Get(
            StorageKey, "{}");

        return JsonSerializer.Deserialize<StreamingPreferences>(
            json) ?? new StreamingPreferences();
    }

    // Save the user's streaming preferences
    public void SavePreferences(
        StreamingPreferences preferences)
    {
        preferences.HasConfigured = true;

        string json = JsonSerializer.Serialize(preferences);

        Preferences.Default.Set(StorageKey, json);
    }

    // Check whether the user has a particular service
    public bool HasProvider(int providerId)
    {
        return GetPreferences()
            .SelectedProviderIds.Contains(providerId);
    }

    // Reset streaming preferences
    public void ResetPreferences()
    {
        Preferences.Default.Remove(StorageKey);
    }
}