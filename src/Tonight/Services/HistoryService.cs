using System.Globalization;
using System.Text.Json;
using Microsoft.Maui.Storage;
using Tonight.Models;

namespace Tonight.Services;

public class HistoryService
{
    private readonly TitleFeedbackService feedbackService = new();

    // Identify the current calendar month
    private string GetMonthlyStorageKey()
    {
        string month = DateTime.Today.ToString(
            "yyyy-MM", CultureInfo.InvariantCulture);

        return $"recommendation_history_{month}";
    }

    // Identify an individual production
    private string GetTitleKey(WatchTitle title)
    {
        return TitleFeedbackService.GetTitleKey(title);
    }

    // Load monthly recommendation history
    private HashSet<string> LoadHistory(string storageKey)
    {
        string json = Preferences.Default.Get(
            storageKey, "[]");

        return JsonSerializer.Deserialize<HashSet<string>>(json)
            ?? new HashSet<string>();
    }

    // Save monthly recommendation history
    private void SaveHistory(
        string storageKey,
        HashSet<string> history)
    {
        string json = JsonSerializer.Serialize(history);

        Preferences.Default.Set(storageKey, json);
    }

    // Check whether a title was recommended this month
    public bool HasBeenRecommendedThisMonth(WatchTitle title)
    {
        string storageKey = GetMonthlyStorageKey();

        HashSet<string> history = LoadHistory(storageKey);

        return history.Contains(GetTitleKey(title));
    }

    // Exclude recommended, watched and disliked productions
    public IEnumerable<WatchTitle> ExcludePreviouslyRecommended(
        IEnumerable<WatchTitle> titles)
    {
        string storageKey = GetMonthlyStorageKey();

        HashSet<string> excluded = LoadHistory(storageKey);

        excluded.UnionWith(
            feedbackService.GetExcludedTitleKeys());

        return titles.Where(
            title => !excluded.Contains(GetTitleKey(title)));
    }

    // Record a new recommendation
    public bool RecordRecommendation(WatchTitle title)
    {
        string storageKey = GetMonthlyStorageKey();

        string key = GetTitleKey(title);

        HashSet<string> excluded =
            feedbackService.GetExcludedTitleKeys();

        if (excluded.Contains(key))
        {
            return false;
        }

        HashSet<string> history = LoadHistory(storageKey);

        bool added = history.Add(key);

        if (added)
        {
            SaveHistory(storageKey, history);
        }

        return added;
    }

    // Return an unwatched title to the recommendation pool
    public bool ReturnToRecommendationPool(WatchTitle title)
    {
        string storageKey = GetMonthlyStorageKey();

        string key = GetTitleKey(title);

        HashSet<string> excluded =
            feedbackService.GetExcludedTitleKeys();

        // Do not restore watched or disliked productions
        if (excluded.Contains(key))
        {
            return false;
        }

        HashSet<string> history = LoadHistory(storageKey);

        bool removed = history.Remove(key);

        if (removed)
        {
            SaveHistory(storageKey, history);
        }

        return removed;
    }
}