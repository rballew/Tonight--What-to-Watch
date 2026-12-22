using Tonight.Models;

namespace Tonight.Services;

public class RecommendationService
{
    private readonly HistoryService historyService = new();
    private readonly TasteProfileService tasteProfileService = new();

    private readonly StreamingProviderService streamingService = new();

    private readonly StreamingPreferencesService preferencesService = new();
    private readonly ContentPreferencesService contentPreferencesService = new();

    private readonly ContentRatingsService contentRatingsService = new();

    private readonly ContentFilterService contentFilterService = new();

    private int LastContentRejectedCount;
    private int LastDiscoveryCount;
    private int LastFilterMatchCount;
    private int LastEligibleCount;
    private int LastCheckedCount;
    private int LastUnavailableCount;
    private bool LastSearchLimitReached;

    public string GetLastSearchSummary()
    {
        string reason;

        if (LastDiscoveryCount == 0)
        {
            reason = "No titles returned by the catalog search.";
        }
        else if (LastFilterMatchCount == 0)
        {
            reason = "No titles matched your selected filters.";
        }
        else if (LastEligibleCount == 0)
        {
            reason = "All matching titles were excluded by history or dislikes.";
        }
        else if (LastSearchLimitReached)
        {
            reason = "Search limit reached. Try searching again.";
        }
        else
        {
            reason = "No recommendation met your streaming and content preferences.";
        }

        return reason +
            $"\n\nTitles discovered: {LastDiscoveryCount}" +
            $"\nMatched filters: {LastFilterMatchCount}" +
            $"\nExcluded by history or dislikes: " +
            $"{LastFilterMatchCount - LastEligibleCount}" +
            $"\nCandidates checked: {LastCheckedCount}" +
            $"\nUnavailable on selected services: {LastUnavailableCount}" +
            $"\nExcluded by content preferences: {LastContentRejectedCount}";
    }


    public async Task<WatchTitle?> GetRecommendationAsync(
        List<WatchTitle> titles,
        string contentType,
        string genre,
        string theme = "Any theme")
    {
        DateTime today = DateTime.Today;

        LastDiscoveryCount = titles
            .DistinctBy(title => (title.Type, title.Id))
            .Count();

        LastFilterMatchCount = 0;
        LastEligibleCount = 0;
        LastCheckedCount = 0;
        LastUnavailableCount = 0;
        LastSearchLimitReached = false;

        StreamingPreferences preferences =
            preferencesService.GetPreferences();
        TasteProfile tasteProfile =
            tasteProfileService.BuildProfile();
        ContentPreferences contentPreferences =
            contentPreferencesService.GetPreferences();

        LastContentRejectedCount = 0;

        IEnumerable<WatchTitle> candidates = titles;

        // Filter by content type
        if (contentType == "Movies")
        {
            candidates = candidates.Where(
                title => title.Type == MediaType.Movie);
        }
        else if (contentType == "TV shows")
        {
            candidates = candidates.Where(
                title => title.Type == MediaType.TvShow);
        }

        // Filter by genre
        if (genre != "Any genre")
        {
            candidates = candidates.Where(
                title => title.Genres.Contains(
                    genre, StringComparer.OrdinalIgnoreCase));
        }

        // Filter by theme
        if (theme != "Any theme")
        {
            candidates = candidates.Where(
                title => title.Themes.Contains(
                    theme, StringComparer.OrdinalIgnoreCase));
        }

        // Exclude unreleased productions
        candidates = candidates.Where(
            title => title.ReleaseDate == null ||
                     title.ReleaseDate.Value.Date <= today);

        // Exclude previous recommendations,
        // watched titles and disliked productions
        var matchingCandidates = candidates
            .DistinctBy(title => (title.Type, title.Id))
            .ToList();

        LastFilterMatchCount = matchingCandidates.Count;

        candidates = matchingCandidates;

        candidates = historyService
            .ExcludePreviouslyRecommended(candidates);

        // Remove duplicate productions and apply release weights
        var weightedCandidates = candidates
            .DistinctBy(title => (title.Type, title.Id))
            .Select(title => new
            {
                Title = title,
                Weight = GetReleaseWeight(title, today) +
                    tasteProfileService.GetPersonalizationBonus(
                        title, tasteProfile)
            })
            .ToList();

        LastEligibleCount = weightedCandidates.Count;

        int checkedTitles = 0;

        const int maximumChecks = 60;

        while (weightedCandidates.Count > 0 &&
               checkedTitles < maximumChecks)
        {
            int totalWeight = weightedCandidates.Sum(
                candidate => candidate.Weight);

            int selection = Random.Shared.Next(totalWeight);

            int index = 0;

            while (selection >= weightedCandidates[index].Weight)
            {
                selection -= weightedCandidates[index].Weight;

                index++;
            }

            WatchTitle candidate =
                weightedCandidates[index].Title;

            // Prevent checking the same production twice
            weightedCandidates.RemoveAt(index);

            checkedTitles++;

            LastCheckedCount = checkedTitles;

            // Verify streaming availability before recommending
            bool available =
                await streamingService.IsAvailableToUserAsync(
                    candidate, preferences);

            if (!available)
            {
                LastUnavailableCount++;
                continue;
            }

            // Record only the selected recommendation
            if (contentFilterService.RequiresCheck(
                    contentPreferences, candidate.Type))
            {
                TitleContentInfo contentInfo =
                    await contentRatingsService.GetContentInfoAsync(
                        candidate, preferences.Country);

                bool contentAllowed =
                    contentFilterService.IsAllowed(
                        candidate,
                        contentInfo,
                        contentPreferences);

                if (!contentAllowed)
                {
                    LastContentRejectedCount++;
                    continue;
                }
            }

            if (historyService.RecordRecommendation(candidate))
            {
                return candidate;
            }
        }

        LastSearchLimitReached =
            weightedCandidates.Count > 0 &&
            checkedTitles >= maximumChecks;

        return null;
    }

    private int GetReleaseWeight(
        WatchTitle title,
        DateTime today)
    {
        if (title.ReleaseDate == null)
        {
            return 1;
        }

        double ageInDays =
            (today - title.ReleaseDate.Value.Date).TotalDays;

        if (ageInDays <= 30)
        {
            return 10;
        }

        if (ageInDays <= 90)
        {
            return 6;
        }

        if (ageInDays <= 365)
        {
            return 3;
        }

        return 1;
    }
}




