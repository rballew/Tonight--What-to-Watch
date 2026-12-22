using System.Text.Json;
using Microsoft.Maui.Storage;
using Tonight.Models;

namespace Tonight.Services;

// Information about a streaming service
public record StreamingProvider(
    int Id,
    string Name,
    string? LogoPath);

public class StreamingProviderService
{
    private static readonly HttpClient httpClient = new();

    private const string BaseUrl =
        "https://api.themoviedb.org/3/";

    // Connect to TMDB using the saved API key
    private async Task<JsonDocument> RequestAsync(
        string endpoint)
    {
        string? apiKey = await SecureStorage.Default
            .GetAsync("tmdb_api_key");

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                "TMDB API key is missing.");
        }

        string separator = endpoint.Contains('?')
            ? "&"
            : "?";

        string url = BaseUrl + endpoint + separator
            + "api_key=" + Uri.EscapeDataString(apiKey);

        string json = await httpClient.GetStringAsync(url);

        return JsonDocument.Parse(json);
    }

    // Retrieve available streaming services
    public async Task<List<StreamingProvider>>
        GetProvidersAsync(string country = "US")
    {
        Dictionary<int, StreamingProvider> providers = new();

        foreach (string mediaType in new[] { "movie", "tv" })
        {
            using JsonDocument document =
                await RequestAsync(
                    $"watch/providers/{mediaType}" +
                    $"?watch_region={Uri.EscapeDataString(country)}");

            if (!document.RootElement.TryGetProperty(
                    "results", out JsonElement results))
            {
                continue;
            }

            foreach (JsonElement item in results.EnumerateArray())
            {
                StreamingProvider provider = ReadProvider(item);

                providers.TryAdd(provider.Id, provider);
            }
        }

        return providers.Values
            .OrderBy(provider => provider.Name)
            .ToList();
    }

    // Find and organize streaming availability
    public async Task<string> GetAvailabilityAsync(
        WatchTitle title,
        string? country = null)
    {
        StreamingPreferences preferences =
            new StreamingPreferencesService().GetPreferences();

        country ??= preferences.Country;

        string mediaType = title.Type == MediaType.Movie
            ? "movie"
            : "tv";

        using JsonDocument document =
            await RequestAsync(
                $"{mediaType}/{title.Id}/watch/providers");

        if (!document.RootElement.TryGetProperty(
                "results", out JsonElement results) ||
            !results.TryGetProperty(
                country, out JsonElement providers))
        {
            return "No streaming availability listed.";
        }

        List<string> availability = new();

        if (preferences.HasConfigured)
        {
            AddSubscriptionGroup(
                providers,
                preferences.SelectedProviderIds,
                true,
                "Your subscriptions",
                availability);
        }
        else
        {
            AddProviders(
                providers, "flatrate",
                "Subscription", availability);
        }

        AddProviders(
            providers, "free",
            "Free streaming", availability);

        AddProviders(
            providers, "ads",
            "Free with ads", availability);

        if (preferences.HasConfigured)
        {
            AddSubscriptionGroup(
                providers,
                preferences.SelectedProviderIds,
                false,
                "Other subscriptions",
                availability);
        }

        AddProviders(
            providers, "rent",
            "Rental - extra charge", availability);

        AddProviders(
            providers, "buy",
            "Purchase - extra charge", availability);

        if (availability.Count == 0)
        {
            return "No streaming availability listed.";
        }

        return string.Join("\n\n", availability)
            + "\n\nAvailability provided by JustWatch.";
    }

    private static void AddSubscriptionGroup(
        JsonElement providers,
        HashSet<int> selectedIds,
        bool selected,
        string label,
        List<string> availability)
    {
        if (!providers.TryGetProperty(
                "flatrate", out JsonElement items) ||
            items.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        List<string> names = new();

        foreach (JsonElement item in items.EnumerateArray())
        {
            StreamingProvider provider = ReadProvider(item);

            if (selectedIds.Contains(provider.Id) == selected)
            {
                names.Add(provider.Name);
            }
        }

        if (names.Count > 0)
        {
            availability.Add(
                $"{label}:\n" +
                string.Join(", ", names.Distinct()));
        }
    }

    // Check whether a title matches the user's streaming preferences
    public async Task<bool> IsAvailableToUserAsync(
        WatchTitle title,
        StreamingPreferences preferences)
    {
        if (!preferences.HasConfigured)
        {
            return true;
        }

        string mediaType = title.Type == MediaType.Movie
            ? "movie"
            : "tv";

        using JsonDocument document =
            await RequestAsync(
                $"{mediaType}/{title.Id}/watch/providers");

        if (!document.RootElement.TryGetProperty(
                "results", out JsonElement results) ||
            !results.TryGetProperty(
                preferences.Country, out JsonElement providers))
        {
            return false;
        }

        // Check selected subscription services
        if (HasMatchingProvider(
            providers,
            "flatrate",
            preferences.SelectedProviderIds))
        {
            return true;
        }

        // Check free and ad-supported services
        if (preferences.IncludeFreeServices)
        {
            if (HasMatchingProvider(providers, "free") ||
                HasMatchingProvider(providers, "ads"))
            {
                return true;
            }
        }

        // Check optional rentals and purchases
        if (preferences.IncludeRentalsAndPurchases)
        {
            if (HasMatchingProvider(providers, "rent") ||
                HasMatchingProvider(providers, "buy"))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasMatchingProvider(
        JsonElement providers,
        string property,
        HashSet<int>? selectedIds = null)
    {
        if (!providers.TryGetProperty(
                property, out JsonElement items) ||
            items.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        foreach (JsonElement item in items.EnumerateArray())
        {
            if (!item.TryGetProperty(
                    "provider_id", out JsonElement id))
            {
                continue;
            }

            if (selectedIds == null ||
                selectedIds.Contains(id.GetInt32()))
            {
                return true;
            }
        }

        return false;
    }

    // Convert TMDB information into a provider object
    private static StreamingProvider ReadProvider(
        JsonElement item)
    {
        int id = item.GetProperty("provider_id").GetInt32();

        string name =
            item.GetProperty("provider_name").GetString()
            ?? "Unknown provider";

        string? logoPath = null;

        if (item.TryGetProperty(
                "logo_path", out JsonElement logo))
        {
            logoPath = logo.GetString();
        }

        return new StreamingProvider(id, name, logoPath);
    }

    // Organize providers by availability type
    private static void AddProviders(
        JsonElement providers,
        string property,
        string label,
        List<string> availability)
    {
        if (!providers.TryGetProperty(
                property, out JsonElement items) ||
            items.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        List<string> names = new();

        foreach (JsonElement item in items.EnumerateArray())
        {
            StreamingProvider provider = ReadProvider(item);

            names.Add(provider.Name);
        }

        if (names.Count > 0)
        {
            availability.Add(
                $"{label}: " +
                string.Join(", ", names.Distinct()));
        }
    }
}

