using System.Text.Json;
using Microsoft.Maui.Storage;
using Tonight.Models;

namespace Tonight.Services;

public class TitleDetails
{
    public string Name { get; set; } = "";

    public string Overview { get; set; } = "";

    public string? PosterPath { get; set; }

    public string ReleaseDate { get; set; } = "";

    public double? AudienceScore { get; set; }

    public int? RuntimeMinutes { get; set; }

    public int? Seasons { get; set; }

    public List<string> Genres { get; set; } = new();

    public string? TrailerUrl { get; set; }
}

public class TitleDetailsService
{
    private static readonly HttpClient httpClient = new();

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

        string separator = endpoint.Contains('?') ? "&" : "?";

        string url = "https://api.themoviedb.org/3/" +
            endpoint + separator +
            "api_key=" + Uri.EscapeDataString(apiKey);

        string json = await httpClient.GetStringAsync(url);

        return JsonDocument.Parse(json);
    }

    public async Task<TitleDetails> GetDetailsAsync(
        WatchTitle title)
    {
        bool isMovie = title.Type == MediaType.Movie;

        string type = isMovie ? "movie" : "tv";

        using JsonDocument document = await RequestAsync(
            $"{type}/{title.Id}?append_to_response=videos");

        JsonElement root = document.RootElement;

        TitleDetails details = new()
        {
            Name = GetText(root, isMovie ? "title" : "name"),

            Overview = GetText(root, "overview"),

            PosterPath = GetText(root, "poster_path"),

            ReleaseDate = GetText(
                root,
                isMovie ? "release_date" : "first_air_date"),

            RuntimeMinutes = GetNumber(root, "runtime"),

            Seasons = GetNumber(root, "number_of_seasons"),

            TrailerUrl = FindTrailer(root)
        };

        if (root.TryGetProperty(
            "vote_average", out JsonElement rating) &&
            rating.ValueKind == JsonValueKind.Number)
        {
            details.AudienceScore = rating.GetDouble();
        }

        if (root.TryGetProperty(
            "genres", out JsonElement genres) &&
            genres.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement genre in genres.EnumerateArray())
            {
                details.Genres.Add(GetText(genre, "name"));
            }
        }

        return details;
    }

    // Prefer an official YouTube trailer
    private string? FindTrailer(JsonElement root)
    {
        if (!root.TryGetProperty(
                "videos", out JsonElement videos) ||
            !videos.TryGetProperty(
                "results", out JsonElement results))
        {
            return null;
        }

        var trailers = results.EnumerateArray()
            .Where(video =>
                GetText(video, "site") == "YouTube" &&
                GetText(video, "type") == "Trailer")
            .OrderByDescending(video =>
                video.TryGetProperty(
                    "official", out JsonElement official) &&
                official.ValueKind == JsonValueKind.True)
            .ToList();

        foreach (JsonElement trailer in trailers)
        {
            string key = GetText(trailer, "key");

            if (!string.IsNullOrWhiteSpace(key))
            {
                return "https://www.youtube.com/watch?v=" +
                    Uri.EscapeDataString(key);
            }
        }

        return null;
    }

    public async Task<string?> GetWatchPageAsync(
        WatchTitle title,
        string country = "US")
    {
        string type = title.Type == MediaType.Movie
            ? "movie"
            : "tv";

        using JsonDocument document = await RequestAsync(
            $"{type}/{title.Id}/watch/providers");

        if (!document.RootElement.TryGetProperty(
                "results", out JsonElement results) ||
            !results.TryGetProperty(
                country, out JsonElement providers))
        {
            return null;
        }

        string link = GetText(providers, "link");

        if (Uri.TryCreate(
                link, UriKind.Absolute, out Uri? uri) &&
            uri.Scheme == Uri.UriSchemeHttps &&
            (uri.Host == "www.themoviedb.org" ||
             uri.Host == "themoviedb.org"))
        {
            return link;
        }

        return null;
    }

    private string GetText(
        JsonElement item,
        string property)
    {
        return item.TryGetProperty(
                   property, out JsonElement value) &&
               value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? ""
            : "";
    }

    private int? GetNumber(
        JsonElement item,
        string property)
    {
        if (item.TryGetProperty(
                property, out JsonElement value) &&
            value.ValueKind == JsonValueKind.Number &&
            value.TryGetInt32(out int number))
        {
            return number;
        }

        return null;
    }
}