using Tonight.Models;

namespace Tonight.Services;

public class RecommendationService
{
    private readonly HistoryService historyService = new();

    public WatchTitle? GetRecommendation(
        List<WatchTitle> titles,
        string contentType,
        string genre,
        string theme = "Any theme")
    {
        DateTime today = DateTime.Today;

        // Start with all available titles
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

        // Exclude known future releases
        candidates = candidates.Where(
            title => title.ReleaseDate == null ||
                     title.ReleaseDate.Value.Date <= today);

        // Exclude previous recommendations from this month
        candidates = historyService
            .ExcludePreviouslyRecommended(candidates);

        // Remove duplicate titles and calculate release weights
        var weightedCandidates = candidates
            .DistinctBy(title => (title.Type, title.Id))
            .Select(title => new
            {
                Title = title,
                Weight = GetReleaseWeight(title, today)
            })
            .ToList();

        // Stop if no eligible titles remain
        if (weightedCandidates.Count == 0)
        {
            return null;
        }

        // Calculate the combined weight
        int totalWeight = weightedCandidates.Sum(
            candidate => candidate.Weight);

        // Generate a random selection
        int randomValue = Random.Shared.Next(totalWeight);

        // Select a title based on its weight
        foreach (var candidate in weightedCandidates)
        {
            if (randomValue < candidate.Weight)
            {
                // Record the selected title in monthly history
                return historyService.RecordRecommendation(
                    candidate.Title)
                    ? candidate.Title
                    : null;
            }

            randomValue -= candidate.Weight;
        }

        return null;
    }

    // Calculate priority based on release age
    private int GetReleaseWeight(
        WatchTitle title, DateTime today)
    {
        if (title.ReleaseDate == null)
        {
            return 1;
        }

        int ageInDays =
            (today - title.ReleaseDate.Value.Date).Days;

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