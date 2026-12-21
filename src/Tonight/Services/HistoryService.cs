using System.Globalization;
using System.Text.Json;
using Microsoft.Maui.Storage;
using Tonight.Models;

namespace Tonight.Services;

public class HistoryService
{
    // Generate the current month's storage key
    private string GetMonthlyStorageKey()
    {
        string month = DateTime.Today.ToString(
            "yyyy-MM", CultureInfo.InvariantCulture);

        return $"recommendation_history_{month}";
    }

    // Generate a unique title identifier
    private string GetTitleKey(WatchTitle title)
    {
        return $"{title.Type}:{title.Id}";
    }

    // Load saved recommendation history
    private HashSet<string> LoadHistory(string storageKey)
    {
        string json = Preferences.Default.Get(
            storageKey, "[]");

        return JsonSerializer.Deserialize<HashSet<string>>(json)
            ?? new HashSet<string>();
    }

    // Check for previous recommendations
    public bool HasBeenRecommendedThisMonth(WatchTitle title)
    {
        string storageKey = GetMonthlyStorageKey();

        HashSet<string> history = LoadHistory(storageKey);

        return history.Contains(GetTitleKey(title));
    }

    // Exclude titles already recommended
    public IEnumerable<WatchTitle> ExcludePreviouslyRecommended(
        IEnumerable<WatchTitle> titles)
    {
        string storageKey = GetMonthlyStorageKey();

        HashSet<string> history = LoadHistory(storageKey);

        return titles.Where(
            title => !history.Contains(GetTitleKey(title)));
    }

    // Save a new recommendation
    public bool RecordRecommendation(WatchTitle title)
    {
        string storageKey = GetMonthlyStorageKey();

        HashSet<string> history = LoadHistory(storageKey);

        bool added = history.Add(GetTitleKey(title));

        if (added)
        {
            string json = JsonSerializer.Serialize(history);

            Preferences.Default.Set(storageKey, json);
        }

        return added;
    }
}