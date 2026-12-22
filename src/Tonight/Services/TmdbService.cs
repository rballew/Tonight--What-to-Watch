using System.Globalization;
using System.Text.Json;
using Microsoft.Maui.Storage;
using Tonight.Models;

namespace Tonight.Services;

public class TmdbService
{
    private static readonly HttpClient httpClient = new();

    private const string BaseUrl =
        "https://api.themoviedb.org/3";

    private const string ApiKeyStorage = "tmdb_api_key";

    // Securely save the API key on the device
    public async Task SaveApiKeyAsync(string apiKey)
    {
        await SecureStorage.Default.SetAsync(
            ApiKeyStorage, apiKey.Trim());
    }

    // Retrieve the saved API key
    public async Task<string?> GetApiKeyAsync()
    {
        return await SecureStorage.Default.GetAsync(
            ApiKeyStorage);
    }

    // Retrieve information about a specific movie
    public async Task<WatchTitle> GetMovieAsync(int movieId)
    {
        string? apiKey = await GetApiKeyAsync();

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                "TMDB API key has not been configured.");
        }

        string url =
            $"{BaseUrl}/movie/{movieId}" +
            $"?api_key={Uri.EscapeDataString(apiKey)}";

        using HttpResponseMessage response =
            await httpClient.GetAsync(url);

        response.EnsureSuccessStatusCode();

        string json =
            await response.Content.ReadAsStringAsync();

        using JsonDocument document = JsonDocument.Parse(json);

        JsonElement movie = document.RootElement;

        WatchTitle title = new WatchTitle
        {
            Id = movie.GetProperty("id").GetInt32(),

            Title = movie.GetProperty("title").GetString()
                ?? string.Empty,

            Overview = movie.GetProperty("overview").GetString()
                ?? string.Empty,

            Type = MediaType.Movie,

            Rating = movie.GetProperty("vote_average").GetDouble(),

            PosterPath = movie.GetProperty("poster_path").GetString()
        };

        // Convert the release date into a DateTime
        string? releaseDate =
            movie.GetProperty("release_date").GetString();

        if (DateTime.TryParseExact(
            releaseDate,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateTime parsedDate))
        {
            title.ReleaseDate = parsedDate;
        }

        // Retrieve runtime when available
        if (movie.TryGetProperty("runtime", out JsonElement runtime)
            && runtime.ValueKind == JsonValueKind.Number)
        {
            title.Runtime = runtime.GetInt32();
        }

        // Retrieve the movie's genres
        foreach (JsonElement genre in
            movie.GetProperty("genres").EnumerateArray())
        {
            string? genreName =
                genre.GetProperty("name").GetString();

            if (!string.IsNullOrWhiteSpace(genreName))
            {
                title.Genres.Add(genreName);
            }
        }

        return title;
    }
}