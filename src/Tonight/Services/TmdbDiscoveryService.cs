using System.Globalization;
using System.Text.Json;
using Tonight.Models;

namespace Tonight.Services;

public class TmdbDiscoveryService
{
    private static readonly HttpClient httpClient = new();

    private readonly TmdbService tmdbService = new();

    private const string BaseUrl =
        "https://api.themoviedb.org/3";

    // Retrieve the stored API key
    private async Task<string> GetApiKeyAsync()
    {
        string? key = await tmdbService.GetApiKeyAsync();

        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException(
                "TMDB API key has not been configured.");
        }

        return key;
    }

    // Retrieve JSON data from TMDB
    private async Task<JsonDocument> ReadAsync(
        string endpoint, string key, string query = "")
    {
        string url =
            $"{BaseUrl}/{endpoint}" +
            $"?api_key={Uri.EscapeDataString(key)}" +
            query;

        string json = await httpClient.GetStringAsync(url);

        return JsonDocument.Parse(json);
    }

    private string GetMediaType(MediaType mediaType)
    {
        return mediaType == MediaType.Movie ? "movie" : "tv";
    }

    private string GetDateField(MediaType mediaType)
    {
        return mediaType == MediaType.Movie
            ? "primary_release_date"
            : "first_air_date";
    }

    private string FormatDate(DateTime date)
    {
        return date.ToString(
            "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    // Retrieve general recommendations
    public async Task<List<WatchTitle>> GetTitlesAsync(
        MediaType mediaType)
    {
        string key = await GetApiKeyAsync();

        string dateField = GetDateField(mediaType);

        string today = FormatDate(DateTime.Today);

        string oneYearAgo =
            FormatDate(DateTime.Today.AddYears(-1));

        var genres = await GetGenresAsync(
            GetMediaType(mediaType), key);

        List<WatchTitle> titles = new();

        titles.AddRange(await DiscoverAsync(
            mediaType, key, genres,
            $"&{dateField}.gte={oneYearAgo}" +
            $"&{dateField}.lte={today}"));

        titles.AddRange(await DiscoverAsync(
            mediaType, key, genres,
            $"&{dateField}.lte={today}"));

        return titles
            .DistinctBy(title => (title.Type, title.Id))
            .ToList();
    }

    // Discover titles using specific filters
    private async Task<List<WatchTitle>> DiscoverAsync(
        MediaType mediaType,
        string key,
        Dictionary<int, string> genres,
        string filters, int maximumPages = 3)
    {
        List<WatchTitle> titles = new();

        string type = GetMediaType(mediaType);

        for (int page = 1; page <= maximumPages; page++)
        {
            using JsonDocument document = await ReadAsync(
                $"discover/{type}", key,
                "&language=en-US" +
                "&include_adult=false" +
                "&sort_by=popularity.desc" +
                $"&page={page}" + filters);

            AddResults(
                document.RootElement.GetProperty("results"),
                mediaType, genres, titles);

            int totalPages = document.RootElement
                .GetProperty("total_pages").GetInt32();

            if (page >= totalPages)
            {
                break;
            }
        }

        return titles;
    }

    // Expanded theme search
    public async Task<List<WatchTitle>> GetThemeTitlesAsync(
        MediaType mediaType, string theme)
    {
        string term = theme.Trim();
        string normalized = term.ToLowerInvariant();

        string mode = "auto";

        int separator = term.IndexOf(':');

        if (separator > 0)
        {
            string prefix = term[..separator]
                .Trim().ToLowerInvariant();

            if (prefix is "actor" or "director" or
                "company" or "keyword")
            {
                mode = prefix;

                term = term[(separator + 1)..].Trim();

                normalized = term.ToLowerInvariant();
            }
        }

        if (string.IsNullOrWhiteSpace(term))
        {
            return new List<WatchTitle>();
        }

        // Recognize alternative names
        if (mode == "auto" && normalized == "dc comics")
        {
            var dcTitles = await GetOriginalThemeTitlesAsync(
                mediaType, "DC");

            return ApplyTheme(dcTitles, theme);
        }

        if (mode == "auto" &&
            normalized is "happy madison" or
                          "happy madison productions")
        {
            mode = "company";
            term = "Happy Madison Productions";
        }

        string key = await GetApiKeyAsync();

        var genres = await GetGenresAsync(
            GetMediaType(mediaType), key);

        List<WatchTitle> titles = new();

        // Search a specific production company
        if (mode == "company")
        {
            titles = await SearchExactCompanyAsync(
                mediaType, term, key, genres);

            return ApplyTheme(titles, theme);
        }

        // Search specific acting or directing credits
        if (mode is "actor" or "director")
        {
            titles = await SearchPersonCreditsAsync(
                mediaType, term, mode, key, genres);

            return ApplyTheme(titles, theme);
        }

        // Search multiple related keywords
        if (mode == "keyword" || term.Contains('|'))
        {
            titles = await SearchExpandedKeywordsAsync(
                mediaType,
                term.Split('|',
                    StringSplitOptions.TrimEntries |
                    StringSplitOptions.RemoveEmptyEntries),
                key, genres);

            return ApplyTheme(titles, theme);
        }

        // Centralized theme keyword dictionary
        string[]? themeKeywords =
            normalized.Replace("’", "'") switch
        {
            "christmas" => new[]
            {
                "christmas", "christmas eve",
                "christmas party", "christmas miracle",
                "christmas season", "christmas holiday",
                "christmas spirit", "christmas carol",
                "santa claus", "christmas tradition"
            },

            "halloween" => new[]
            {
                "halloween", "halloween party",
                "halloween night", "trick or treat",
                "trick-or-treating"
            },

            "valentine's day" or "valentines day" => new[]
            {
                "valentine's day", "valentines day",
                "valentine"
            },

            "thanksgiving" => new[]
            {
                "thanksgiving", "thanksgiving dinner",
                "thanksgiving holiday"
            },

            "cult classics" => new[]
            {
                "cult film", "cult classic",
                "cult movie", "cult following",
                "cult favorite", "cult favourite",
                "cult television", "cult tv",
                "cult series"
            },

            "time travel" => new[]
            {
                "time travel", "time machine",
                "time loop", "time traveler",
                "temporal paradox", "time paradox"
            },

            "space exploration" => new[]
            {
                "space exploration", "space mission",
                "space expedition", "space travel",
                "interplanetary travel",
                "space program"
            },

            "based on true stories" => new[]
            {
                "based on true story",
                "based on a true story",
                "based on true events",
                "based on real events",
                "true story"
            },

            "christian faith" or "christian" or "faith-based" => new[]
            {
                "christianity", "christian faith",
                "christian film", "faith-based",
                "bible", "jesus christ",
                "christian family"
            },

            "biblical stories" => new[]
            {
                "bible", "biblical", "biblical story",
                "old testament", "new testament",
                "biblical adaptation"
            },

            "medieval" => new[]
            {
                "medieval", "middle ages",
                "medieval europe", "medieval england"
            },

            "renaissance" => new[]
            {
                "renaissance", "italian renaissance",
                "renaissance italy"
            },

            "tudor era" => new[]
            {
                "tudor", "tudor era", "tudor england",
                "tudor dynasty", "tudor period"
            },

            "georgian era" => new[]
            {
                "georgian era", "georgian england",
                "georgian britain", "georgian period"
            },

            "regency era" => new[]
            {
                "regency", "regency era",
                "regency england", "british regency",
                "regency period"
            },

            "victorian era" => new[]
            {
                "victorian era", "victorian england",
                "victorian london", "victorian britain",
                "victorian period"
            },

            "gilded age" or "guilded age" => new[]
            {
                "gilded age", "american gilded age",
                "gilded age america"
            },

            "edwardian era" => new[]
            {
                "edwardian era", "edwardian england",
                "edwardian britain", "edwardian period"
            },

            "belle époque" or "belle epoque" => new[]
            {
                "belle époque", "belle epoque"
            },

            "roaring twenties" => new[]
            {
                "roaring twenties", "1920s",
                "jazz age"
            },

            "great depression" => new[]
            {
                "great depression", "dust bowl"
            },

            "period drama" => new[]
            {
                "period drama", "period piece",
                "historical drama", "costume drama"
            },

            _ => null
        };

        if (mode == "auto" && themeKeywords != null)
        {
            titles = await SearchExpandedKeywordsAsync(
                mediaType, themeKeywords, key, genres);

            titles.AddRange(
                await GetCuratedHistoricalTitlesAsync(
                    mediaType, normalized, key, genres,
                    titles));

            // Supplemental Gilded Age setting search
            if (normalized is "gilded age" or "guilded age")
            {
                var periodTitles =
                    await SearchExpandedKeywordsAsync(
                        mediaType,
                        new[] { "1870s", "1880s", "1890s" },
                        key, genres);

                titles.AddRange(periodTitles.Where(title =>
                    title.Overview.Contains(
                        "New York",
                        StringComparison.OrdinalIgnoreCase) ||
                    title.Overview.Contains(
                        "Newport",
                        StringComparison.OrdinalIgnoreCase) ||
                    title.Overview.Contains(
                        "Chicago",
                        StringComparison.OrdinalIgnoreCase) ||
                    title.Overview.Contains(
                        "United States",
                        StringComparison.OrdinalIgnoreCase) ||
                    title.Overview.Contains(
                        "American",
                        StringComparison.OrdinalIgnoreCase)));
            }

            return ApplyTheme(titles, theme);
        }

        // Search the Family genre
        if (normalized == "family movie night")
        {
            titles = await DiscoverAsync(
                mediaType, key, genres,
                "&with_genres=10751");

            return ApplyTheme(titles, theme);
        }

        // Retain the original theme search
        titles = await GetOriginalThemeTitlesAsync(
            mediaType, theme);

        if (titles.Count > 0)
        {
            return titles;
        }

        // Try an exact production company
        titles = await SearchExactCompanyAsync(
            mediaType, term, key, genres);

        if (titles.Count > 0)
        {
            return ApplyTheme(titles, theme);
        }

        // Try directing credits when other searches fail
        titles = await SearchPersonCreditsAsync(
            mediaType, term, "director", key, genres);

        return ApplyTheme(titles, theme);
    }

    // Find productions from an exact company
    private async Task<List<WatchTitle>> SearchExactCompanyAsync(
        MediaType mediaType,
        string name,
        string key,
        Dictionary<int, string> genres)
    {
        using JsonDocument document = await ReadAsync(
            "search/company", key,
            $"&query={Uri.EscapeDataString(name)}");

        HashSet<int> ids = new();

        foreach (JsonElement company in document.RootElement
                     .GetProperty("results").EnumerateArray())
        {
            if (string.Equals(
                GetText(company, "name"),
                name,
                StringComparison.OrdinalIgnoreCase))
            {
                ids.Add(company.GetProperty("id").GetInt32());
            }
        }

        if (ids.Count == 0)
        {
            return new List<WatchTitle>();
        }

        return await DiscoverAsync(
            mediaType, key, genres,
            $"&with_companies={Uri.EscapeDataString(string.Join("|", ids))}");
    }

    // Find actor or director credits
    private async Task<List<WatchTitle>> SearchPersonCreditsAsync(
        MediaType mediaType,
        string name,
        string mode,
        string key,
        Dictionary<int, string> genres)
    {
        List<WatchTitle> titles = new();

        using JsonDocument people = await ReadAsync(
            "search/person", key,
            $"&query={Uri.EscapeDataString(name)}" +
            "&include_adult=false");

        foreach (JsonElement person in people.RootElement
                     .GetProperty("results").EnumerateArray())
        {
            if (!string.Equals(
                GetText(person, "name"),
                name,
                StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            int id = person.GetProperty("id").GetInt32();

            string type = GetMediaType(mediaType);

            using JsonDocument credits = await ReadAsync(
                $"person/{id}/{type}_credits",
                key, "&language=en-US");

            if (mode == "director")
            {
                string[] directorCredits = credits.RootElement
                    .GetProperty("crew").EnumerateArray()
                    .Where(item => GetText(item, "job") == "Director")
                    .Select(item => item.GetRawText())
                    .ToArray();

                using JsonDocument directors = JsonDocument.Parse(
                    "[" + string.Join(",", directorCredits) + "]");

                AddResults(
                    directors.RootElement,
                    mediaType, genres, titles);
            }
            else
            {
                AddResults(
                    credits.RootElement.GetProperty("cast"),
                    mediaType, genres, titles);
            }
        }

        return titles;
    }

    // Find exact keywords and combine their results
    private async Task<List<WatchTitle>> SearchExpandedKeywordsAsync(
        MediaType mediaType,
        IEnumerable<string> keywords,
        string key,
        Dictionary<int, string> genres)
    {
        HashSet<int> ids = new();

        foreach (string keyword in keywords.Distinct())
        {
            using JsonDocument document = await ReadAsync(
                "search/keyword", key,
                $"&query={Uri.EscapeDataString(keyword)}");

            foreach (JsonElement item in document.RootElement
                         .GetProperty("results").EnumerateArray())
            {
                if (string.Equals(
                    GetText(item, "name"),
                    keyword,
                    StringComparison.OrdinalIgnoreCase))
                {
                    ids.Add(item.GetProperty("id").GetInt32());
                }
            }
        }

        if (ids.Count == 0)
        {
            return new List<WatchTitle>();
        }

        return await DiscoverStreamingThemeAsync(
            mediaType, key, genres,
            $"&with_keywords={Uri.EscapeDataString(string.Join("|", ids))}");
    }

    // Discover theme titles on the user's streaming services
    private async Task<List<WatchTitle>> DiscoverStreamingThemeAsync(
        MediaType mediaType,
        string key,
        Dictionary<int, string> genres,
        string filters)
    {
        StreamingPreferences preferences =
            new StreamingPreferencesService().GetPreferences();

        List<string> streamingFilters = new();

        if (!preferences.HasConfigured)
        {
            streamingFilters.Add("");
        }
        else
        {
            string region =
                Uri.EscapeDataString(preferences.Country);

            // Selected subscription services
            if (preferences.SelectedProviderIds.Count > 0)
            {
                string providers = Uri.EscapeDataString(
                    string.Join("|",
                        preferences.SelectedProviderIds));

                streamingFilters.Add(
                    $"&watch_region={region}" +
                    $"&with_watch_providers={providers}" +
                    "&with_watch_monetization_types=flatrate");
            }

            List<string> accessTypes = new();

            if (preferences.IncludeFreeServices)
            {
                accessTypes.Add("free");
                accessTypes.Add("ads");
            }

            if (preferences.IncludeRentalsAndPurchases)
            {
                accessTypes.Add("rent");
                accessTypes.Add("buy");
            }

            if (accessTypes.Count > 0)
            {
                string access = Uri.EscapeDataString(
                    string.Join("|", accessTypes));

                streamingFilters.Add(
                    $"&watch_region={region}" +
                    $"&with_watch_monetization_types={access}");
            }
        }

        List<WatchTitle> titles = new();

        string dateField = GetDateField(mediaType);

        string today = FormatDate(DateTime.Today);

        string oneYearAgo =
            FormatDate(DateTime.Today.AddYears(-1));

        foreach (string streamingFilter in streamingFilters)
        {
            // Search recent releases
            titles.AddRange(await DiscoverAsync(
                mediaType, key, genres,
                filters + streamingFilter +
                $"&{dateField}.gte={oneYearAgo}" +
                $"&{dateField}.lte={today}"));

            // Search older and classic productions
            titles.AddRange(await DiscoverAsync(
                mediaType, key, genres,
                filters + streamingFilter +
                $"&{dateField}.lte={oneYearAgo}",
                maximumPages: 10));
        }

        return titles
            .DistinctBy(title => (title.Type, title.Id))
            .ToList();
    }

    // Find titles matching a specific theme
    private async Task<List<WatchTitle>> GetOriginalThemeTitlesAsync(
        MediaType mediaType, string theme)
    {
        string key = await GetApiKeyAsync();
        string type = GetMediaType(mediaType);

        var genres = await GetGenresAsync(type, key);

        List<WatchTitle> titles = new();

        string normalized = theme.Trim().ToLowerInvariant()
            .Replace("'", "")
            .Replace("’", "");

        string query = Uri.EscapeDataString(theme);

        // Match decades using actual release dates
        if (normalized.Length == 5 &&
            normalized.EndsWith("s") &&
            int.TryParse(normalized[..4], out int decade) &&
            decade >= 1900 &&
            decade <= 2090 &&
            decade % 10 == 0)
        {
            string dateField = GetDateField(mediaType);

            titles = await DiscoverAsync(
                mediaType, key, genres,
                $"&{dateField}.gte={decade}-01-01" +
                $"&{dateField}.lte={decade + 9}-12-31");

            titles = titles.Where(title =>
                title.ReleaseDate.HasValue &&
                title.ReleaseDate.Value.Year >= decade &&
                title.ReleaseDate.Value.Year <= decade + 9)
                .ToList();

            return ApplyTheme(titles, theme);
        }

        // Match DC and Marvel by production company
        if (normalized == "dc" || normalized == "marvel")
        {
            string[] companyNames = normalized == "dc"
                ? new[]
                {
                    "DC Comics",
                    "DC Entertainment",
                    "DC Films",
                    "DC Studios"
                }
                : new[]
                {
                    "Marvel Studios",
                    "Marvel Entertainment",
                    "Marvel Television",
                    "Marvel Animation",
                    "Marvel Productions",
                    "Marvel Enterprises",
                    "Marvel Comics"
                };

            HashSet<int> companyIds = new();

            foreach (string companyName in companyNames)
            {
                using JsonDocument companies = await ReadAsync(
                    "search/company", key,
                    $"&query={Uri.EscapeDataString(companyName)}");

                foreach (JsonElement company in companies.RootElement
                    .GetProperty("results").EnumerateArray())
                {
                    if (string.Equals(
                        GetText(company, "name"),
                        companyName,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        companyIds.Add(
                            company.GetProperty("id").GetInt32());
                    }
                }
            }

            if (companyIds.Count > 0)
            {
                string ids = Uri.EscapeDataString(
                    string.Join("|", companyIds));

                titles = await DiscoverAsync(
                    mediaType, key, genres,
                    $"&with_companies={ids}");
            }

            return ApplyTheme(titles, theme);
        }

        // Search matching movie franchise collections
        if (mediaType == MediaType.Movie &&
            normalized is "star wars" or "star trek" or "harry potter")
        {
            using JsonDocument collections = await ReadAsync(
                "search/collection", key,
                $"&query={query}&language=en-US");

            foreach (JsonElement collection in collections.RootElement
                .GetProperty("results").EnumerateArray())
            {
                string name = GetText(collection, "name");

                bool matches =
                    string.Equals(
                        name, theme + " Collection",
                        StringComparison.OrdinalIgnoreCase)
                    ||
                    (name.StartsWith(
                        theme + ":",
                        StringComparison.OrdinalIgnoreCase)
                    && name.EndsWith(
                        "Collection",
                        StringComparison.OrdinalIgnoreCase));

                if (!matches)
                {
                    continue;
                }

                int id = collection.GetProperty("id").GetInt32();

                using JsonDocument details = await ReadAsync(
                    $"collection/{id}", key, "&language=en-US");

                AddResults(
                    details.RootElement.GetProperty("parts"),
                    mediaType, genres, titles);
            }

            return ApplyTheme(titles, theme);
        }

        // Match an exact person's name
        using JsonDocument people = await ReadAsync(
            "search/person", key,
            $"&query={query}&include_adult=false");

        foreach (JsonElement person in people.RootElement
            .GetProperty("results").EnumerateArray())
        {
            if (!string.Equals(
                GetText(person, "name"),
                theme,
                StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            int personId = person.GetProperty("id").GetInt32();

            using JsonDocument credits = await ReadAsync(
                $"person/{personId}/{type}_credits",
                key, "&language=en-US");

            AddResults(
                credits.RootElement.GetProperty("cast"),
                mediaType, genres, titles);

            return ApplyTheme(titles, theme);
        }

        // Match specific keywords rather than loose title names
        string[] keywords = normalized switch
        {
            "christmas" => new[]
            {
                "christmas", "christmas eve", "christmas party"
            },

            "halloween" => new[]
            {
                "halloween", "halloween party"
            },

            "valentines day" => new[]
            {
                "valentine's day", "valentines day"
            },

            "based on true stories" => new[]
            {
                "based on true story", "based on a true story"
            },

            "cult classics" => new[]
            {
                "cult film", "cult classic"
            },

            _ => new[] { theme }
        };

        titles = await SearchExpandedKeywordsAsync(
            mediaType, keywords, key, genres);

        return ApplyTheme(titles, theme);
    }

    // Label verified search results with their theme
    private List<WatchTitle> ApplyTheme(
        List<WatchTitle> titles, string theme)
    {
        foreach (WatchTitle title in titles)
        {
            title.Themes.Add(theme);
        }

        return titles
            .DistinctBy(title => (title.Type, title.Id))
            .ToList();
    }

    // Load genre names
    private async Task<Dictionary<int, string>> GetGenresAsync(
        string type, string key)
    {
        using JsonDocument document = await ReadAsync(
            $"genre/{type}/list", key, "&language=en-US");

        Dictionary<int, string> genres = new();

        foreach (JsonElement genre in document.RootElement
            .GetProperty("genres").EnumerateArray())
        {
            genres[genre.GetProperty("id").GetInt32()] =
                GetText(genre, "name");
        }

        return genres;
    }

    // Convert results into our WatchTitle model
    private void AddResults(
        JsonElement results,
        MediaType mediaType,
        Dictionary<int, string> genres,
        List<WatchTitle> titles)
    {
        foreach (JsonElement item in results.EnumerateArray())
        {
            if (item.TryGetProperty("adult", out JsonElement adult)
                && adult.ValueKind == JsonValueKind.True)
            {
                continue;
            }

            bool isMovie = mediaType == MediaType.Movie;

            WatchTitle title = new()
            {
                Id = item.GetProperty("id").GetInt32(),
                Title = GetText(item, isMovie ? "title" : "name"),
                Overview = GetText(item, "overview"),
                Type = mediaType,
                PosterPath = GetText(item, "poster_path")
            };

            if (item.TryGetProperty(
                "vote_average", out JsonElement rating)
                && rating.ValueKind == JsonValueKind.Number)
            {
                title.Rating = rating.GetDouble();
            }

            string releaseDate = GetText(
                item, isMovie ? "release_date" : "first_air_date");

            if (DateTime.TryParseExact(
                releaseDate,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime parsed))
            {
                title.ReleaseDate = parsed;
            }

            if (item.TryGetProperty(
                "genre_ids", out JsonElement genreIds)
                && genreIds.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement genreId in
                    genreIds.EnumerateArray())
                {
                    if (genres.TryGetValue(
                        genreId.GetInt32(), out string? name))
                    {
                        switch (name)
                        {
                            case "Sci-Fi & Fantasy":
                                title.Genres.Add("Science Fiction");
                                title.Genres.Add("Fantasy");
                                break;

                            case "Action & Adventure":
                                title.Genres.Add("Action");
                                title.Genres.Add("Adventure");
                                break;

                            default:
                                title.Genres.Add(name);
                                break;
                        }
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(title.Title))
            {
                titles.Add(title);
            }
        }
    }

    private string GetText(JsonElement item, string property)
    {
        if (item.TryGetProperty(property, out JsonElement value)
            && value.ValueKind == JsonValueKind.String)
        {
            return value.GetString() ?? string.Empty;
        }

        return string.Empty;
    }

    // Supplemental historical theme catalog
    private async Task<List<WatchTitle>>
        GetCuratedHistoricalTitlesAsync(
            MediaType mediaType,
            string theme,
            string key,
            Dictionary<int, string> genres,
            List<WatchTitle> existingTitles)
    {
        (MediaType Type, string Name, int Year)[] entries =
            theme switch
        {
            "gilded age" or "guilded age" => new[]
            {
                (MediaType.Movie, "The Age of Innocence", 1993),
                (MediaType.Movie, "The Age of Innocence", 1934),
                (MediaType.Movie, "The Magnificent Ambersons", 1942),
                (MediaType.Movie, "An American Romance", 1944),
                (MediaType.Movie, "The Molly Maguires", 1970),
                (MediaType.Movie, "Newsies", 1992),
                (MediaType.TvShow, "The Gilded Age", 2022),
                (MediaType.TvShow, "The Alienist", 2018),
                (MediaType.TvShow, "The Buccaneers", 1995),
                (MediaType.TvShow, "The Buccaneers", 2023),
                (MediaType.TvShow, "The Men Who Built America", 2012)
            },

            "regency era" => new[]
            {
                (MediaType.Movie, "Emma.", 2020),
                (MediaType.Movie, "Emma", 1996),
                (MediaType.Movie, "Persuasion", 1995),
                (MediaType.Movie, "Persuasion", 2007),
                (MediaType.Movie, "Persuasion", 2022),
                (MediaType.Movie, "Peterloo", 2018),
                (MediaType.Movie, "Mansfield Park", 1999),
                (MediaType.Movie, "Mansfield Park", 2007),
                (MediaType.TvShow, "Emma", 2009),
                (MediaType.TvShow, "Pride and Prejudice", 1995),
                (MediaType.TvShow, "Pride and Prejudice", 1980),
                (MediaType.TvShow, "Sanditon", 2019),
                (MediaType.TvShow, "Bridgerton", 2020),
                (MediaType.TvShow, "Vanity Fair", 2018),
                (MediaType.TvShow, "Jonathan Strange & Mr Norrell", 2015)
            },

            "belle époque" or "belle epoque" or "bella epoque" => new[]
            {
                (MediaType.Movie, "Moulin Rouge!", 2001),
                (MediaType.Movie, "Moulin Rouge", 1952),
                (MediaType.Movie, "Gigi", 1958),
                (MediaType.Movie, "Eiffel", 2021),
                (MediaType.Movie, "Colette", 2018),
                (MediaType.Movie, "Chéri", 2009),
                (MediaType.Movie, "French Cancan", 1955),
                (MediaType.Movie, "Casque d'Or", 1952),
                (MediaType.Movie, "Le Plaisir", 1952),
                (MediaType.Movie, "Elena and Her Men", 1956),
                (MediaType.Movie, "Two English Girls", 1971),
                (MediaType.TvShow, "The Bonfire of Destiny", 2019),
                (MediaType.TvShow, "Paris Police 1900", 2021),
                (MediaType.TvShow, "Paris Police 1905", 2022),
                (MediaType.TvShow, "The Law According to Lidia Poët", 2023),
                (MediaType.TvShow, "Maison Close", 2010)
            },

            _ => Array.Empty<(MediaType, string, int)>()
        };

        List<WatchTitle> results = new();

        string type = GetMediaType(mediaType);

        string NormalizeName(string value)
        {
            return new string(
                value.Where(char.IsLetterOrDigit).ToArray())
                .ToLowerInvariant();
        }

        foreach (var entry in entries)
        {
            if (entry.Type != mediaType)
            {
                continue;
            }

            string name = NormalizeName(entry.Name);

            if (existingTitles.Any(title =>
                NormalizeName(title.Title) == name &&
                title.ReleaseDate?.Year == entry.Year))
            {
                continue;
            }

            string yearParameter =
                mediaType == MediaType.Movie
                ? "year"
                : "first_air_date_year";

            using JsonDocument document = await ReadAsync(
                $"search/{type}", key,
                $"&query={Uri.EscapeDataString(entry.Name)}" +
                $"&{yearParameter}={entry.Year}" +
                "&language=en-US&include_adult=false");

            List<WatchTitle> matches = new();

            AddResults(
                document.RootElement.GetProperty("results"),
                mediaType, genres, matches);

            results.AddRange(matches.Where(title =>
                NormalizeName(title.Title) == name &&
                title.ReleaseDate?.Year == entry.Year));
        }

        return results
            .DistinctBy(title => (title.Type, title.Id))
            .ToList();
    }
}




