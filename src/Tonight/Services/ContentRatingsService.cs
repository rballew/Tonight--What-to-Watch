using System.Text.Json;
using Microsoft.Maui.Storage;
using Tonight.Models;

namespace Tonight.Services;

public class TitleContentInfo
{
    public string OriginalLanguage { get; set; } = "";

    public HashSet<string> Ratings { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);

    public HashSet<string> Descriptors { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);

    public bool ReportedProfanity { get; set; }

    public bool ReportedSexualContent { get; set; }

    public bool ReportedViolence { get; set; }
}

public class ContentRatingsService
{
    private static readonly HttpClient httpClient = new();

    public async Task<TitleContentInfo> GetContentInfoAsync(
        WatchTitle title,
        string country = "US")
    {
        string? apiKey = await SecureStorage.Default
            .GetAsync("tmdb_api_key");

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                "TMDB API key is missing.");
        }

        bool isMovie = title.Type == MediaType.Movie;

        string mediaType = isMovie ? "movie" : "tv";

        string ratingResource = isMovie
            ? "release_dates"
            : "content_ratings";

        string url =
            $"https://api.themoviedb.org/3/{mediaType}/{title.Id}" +
            $"?api_key={Uri.EscapeDataString(apiKey)}" +
            $"&append_to_response={ratingResource}";

        string json = await httpClient.GetStringAsync(url);

        using JsonDocument document = JsonDocument.Parse(json);

        JsonElement root = document.RootElement;

        TitleContentInfo info = new()
        {
            OriginalLanguage = GetText(
                root, "original_language")
        };

        if (!root.TryGetProperty(
                ratingResource, out JsonElement ratings) ||
            !ratings.TryGetProperty(
                "results", out JsonElement results))
        {
            return info;
        }

        foreach (JsonElement item in results.EnumerateArray())
        {
            if (!string.Equals(
                GetText(item, "iso_3166_1"),
                country,
                StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (isMovie)
            {
                if (item.TryGetProperty(
                    "release_dates", out JsonElement releases))
                {
                    foreach (JsonElement release
                             in releases.EnumerateArray())
                    {
                        string certification =
                            GetText(release, "certification");

                        if (!string.IsNullOrWhiteSpace(certification))
                        {
                            info.Ratings.Add(certification);
                        }

                        ReadDescriptors(release, info);
                    }
                }
            }
            else
            {
                string rating = GetText(item, "rating");

                if (!string.IsNullOrWhiteSpace(rating))
                {
                    ReadTvRating(rating, info);
                }

                ReadDescriptors(item, info);
            }
        }

        return info;
    }

    private void ReadDescriptors(
        JsonElement item,
        TitleContentInfo info)
    {
        if (!item.TryGetProperty(
                "descriptors", out JsonElement descriptors) ||
            descriptors.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        foreach (JsonElement descriptor
                 in descriptors.EnumerateArray())
        {
            if (descriptor.ValueKind == JsonValueKind.String)
            {
                AddDescriptor(
                    descriptor.GetString() ?? "", info);
            }
        }
    }

    private void ReadTvRating(
        string rating,
        TitleContentInfo info)
    {
        string normalized = rating.Trim().ToUpperInvariant();

        string[] standardRatings =
        {
            "TV-Y7", "TV-Y", "TV-G",
            "TV-PG", "TV-14", "TV-MA"
        };

        foreach (string standard in standardRatings)
        {
            if (normalized == standard ||
                normalized.StartsWith(standard + "-") ||
                normalized.StartsWith(standard + " "))
            {
                info.Ratings.Add(standard);

                string suffix = normalized[standard.Length..];

                foreach (string descriptor in suffix.Split(
                    new[] { '-', ' ', ',' },
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    AddDescriptor(descriptor, info);
                }

                return;
            }
        }

        info.Ratings.Add(normalized);
    }

    private void AddDescriptor(
        string descriptor,
        TitleContentInfo info)
    {
        if (string.IsNullOrWhiteSpace(descriptor))
        {
            return;
        }

        descriptor = descriptor.Trim();

        info.Descriptors.Add(descriptor);

        string value = descriptor.ToLowerInvariant();

        if (value.StartsWith("no ") || value == "none")
        {
            return;
        }

        // Language warnings
        if (value == "l" ||
            value.Contains("language") ||
            value.Contains("profanity") ||
            value.Contains("swearing"))
        {
            info.ReportedProfanity = true;
        }

        // Sexual content warnings
        if (value is "s" or "d" ||
            value.Contains("sexual") ||
            value.Contains("sex") ||
            value.Contains("nudity") ||
            value.Contains("suggestive dialogue"))
        {
            info.ReportedSexualContent = true;
        }

        // Violence warnings
        if (value is "v" or "fv" ||
            value.Contains("violence") ||
            value.Contains("violent"))
        {
            info.ReportedViolence = true;
        }
    }

    private string GetText(
        JsonElement item,
        string property)
    {
        if (item.TryGetProperty(
                property, out JsonElement value) &&
            value.ValueKind == JsonValueKind.String)
        {
            return value.GetString() ?? "";
        }

        return "";
    }
}