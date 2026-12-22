using System.Text.Json;
using Microsoft.Maui.Storage;
using Tonight.Models;

namespace Tonight.Services;

// Feedback for an individual movie or television production
public class TitleFeedback
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public MediaType Type { get; set; }

    public int? ReleaseYear { get; set; }

    public string? PosterPath { get; set; }
    public List<string> Genres { get; set; } = new();

    public List<string> Themes { get; set; } = new();

    public bool Liked { get; set; }

    public bool Disliked { get; set; }

    public bool Favorite { get; set; }

    public bool Watchlisted { get; set; }

    public bool IgnoreForPersonalization { get; set; }

    public List<DateTime> WatchedDates { get; set; } = new();
}

public class TitleFeedbackService
{
    private const string StorageKey = "title_feedback";

    // Identify the specific production, not just its name
    public static string GetTitleKey(WatchTitle title)
    {
        return $"{title.Type}:{title.Id}";
    }

    // Load saved feedback
    private Dictionary<string, TitleFeedback> LoadFeedback()
    {
        string json = Preferences.Default.Get(
            StorageKey, "{}");

        return JsonSerializer.Deserialize<
            Dictionary<string, TitleFeedback>>(json)
            ?? new Dictionary<string, TitleFeedback>();
    }

    // Save feedback to the device
    private void SaveFeedback(
        Dictionary<string, TitleFeedback> feedback)
    {
        string json = JsonSerializer.Serialize(feedback);

        Preferences.Default.Set(StorageKey, json);
    }

    // Create a feedback record for a specific title
    private TitleFeedback CreateFeedback(WatchTitle title)
    {
        return new TitleFeedback
        {
            Id = title.Id,
            Title = title.Title,
            Type = title.Type,
            ReleaseYear = title.ReleaseDate?.Year,
            PosterPath = title.PosterPath,

            Genres = title.Genres
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),

            Themes = title.Themes
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList()
        };
    }

    // Retrieve feedback for one title
    public TitleFeedback GetFeedback(WatchTitle title)
    {
        var feedback = LoadFeedback();

        string key = GetTitleKey(title);

        return feedback.TryGetValue(key, out var existing)
            ? existing
            : CreateFeedback(title);
    }

    // Update and save an individual record
    private TitleFeedback UpdateFeedback(
        WatchTitle title,
        Action<TitleFeedback> update)
    {
        var feedback = LoadFeedback();

        string key = GetTitleKey(title);

        if (!feedback.TryGetValue(key, out var entry))
        {
            entry = CreateFeedback(title);

            feedback[key] = entry;
        }

        entry.Genres = entry.Genres
            .Concat(title.Genres)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        entry.Themes = entry.Themes
            .Concat(title.Themes)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        update(entry);

        SaveFeedback(feedback);

        return entry;
    }

    // Like or unlike a title
    public TitleFeedback ToggleLike(WatchTitle title)
    {
        return UpdateFeedback(title, entry =>
        {
            entry.Liked = !entry.Liked;

            if (entry.Liked)
            {
                entry.IgnoreForPersonalization = false;
            }

            if (entry.Liked)
            {
                entry.Disliked = false;
            }
        });
    }

    // Dislike or restore a title
    public TitleFeedback ToggleDislike(WatchTitle title)
    {
        return UpdateFeedback(title, entry =>
        {
            entry.Disliked = !entry.Disliked;

            if (entry.Disliked)
            {
                entry.Liked = false;
                entry.Favorite = false;
                entry.Watchlisted = false;
            }
        });
    }

    // Add or remove a favorite
    public TitleFeedback ToggleFavorite(WatchTitle title)
    {
        return UpdateFeedback(title, entry =>
        {
            entry.Favorite = !entry.Favorite;

            if (entry.Favorite)
            {
                entry.IgnoreForPersonalization = false;
            }

            if (entry.Favorite)
            {
                entry.Disliked = false;
            }
        });
    }

    // Mark a production as watched
    public TitleFeedback MarkWatched(WatchTitle title)
    {
        return UpdateFeedback(title, entry =>
        {
            entry.Watchlisted = false;
            DateTime today = DateTime.Today;

            bool alreadyWatched = entry.WatchedDates.Any(
                date => date.Year == today.Year &&
                        date.Month == today.Month);

            if (!alreadyWatched)
            {
                entry.WatchedDates.Add(today);
            }
        });
    }

    // Retrieve productions the user genuinely likes
    public List<TitleFeedback> GetLikedTitles()
    {
        return LoadFeedback().Values
            .Where(entry =>
                !entry.Disliked &&
                !entry.IgnoreForPersonalization &&
                (entry.Liked || entry.Favorite))
            .ToList();
    }

    // Reset learned preferences without deleting saved feedback
    public void ResetLearning()
    {
        var feedback = LoadFeedback();

        foreach (TitleFeedback title in feedback.Values)
        {
            title.IgnoreForPersonalization = true;
        }

        SaveFeedback(feedback);
    }

    // Save or remove a title from the Watchlist
    public TitleFeedback ToggleWatchlist(WatchTitle title)
    {
        return UpdateFeedback(title, entry =>
        {
            entry.Watchlisted = !entry.Watchlisted;
        });
    }

    // Retrieve titles saved for later
    public List<TitleFeedback> GetWatchlist()
    {
        return LoadFeedback().Values
            .Where(entry => entry.Watchlisted)
            .OrderBy(entry => entry.Title)
            .ToList();
    }

    // Retrieve favorites
    public List<TitleFeedback> GetFavorites()
    {
        return LoadFeedback().Values
            .Where(entry => entry.Favorite)
            .OrderBy(entry => entry.Title)
            .ToList();
    }

    // Retrieve disliked productions
    public List<TitleFeedback> GetDislikedTitles()
    {
        return LoadFeedback().Values
            .Where(entry => entry.Disliked)
            .OrderBy(entry => entry.Title)
            .ToList();
    }

    // Retrieve watch history
    public List<TitleFeedback> GetWatchHistory()
    {
        return LoadFeedback().Values
            .Where(entry => entry.WatchedDates.Count > 0)
            .OrderByDescending(
                entry => entry.WatchedDates.Max())
            .ToList();
    }

    // Identify titles that should not be recommended
    public HashSet<string> GetExcludedTitleKeys()
    {
        DateTime today = DateTime.Today;

        return LoadFeedback()
            .Where(item =>
                item.Value.Disliked ||
                item.Value.WatchedDates.Any(
                    date => date.Year == today.Year &&
                            date.Month == today.Month))
            .Select(item => item.Key)
            .ToHashSet();
    }
}


