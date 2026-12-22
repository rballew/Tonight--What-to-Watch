using Tonight.Models;

namespace Tonight.Services;

public class TasteProfile
{
    public int Strength { get; set; } = 2;

    public Dictionary<string, int> GenreScores { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, int> ThemeScores { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);
}

public class TasteProfileService
{
    private readonly TitleFeedbackService feedbackService = new();
    private const string StrengthKey =
        "personalization_strength";

    public int GetStrength()
    {
        return Math.Clamp(
            Microsoft.Maui.Storage.Preferences.Default
                .Get(StrengthKey, 2),
            0, 3);
    }

    public void SetStrength(int strength)
    {
        Microsoft.Maui.Storage.Preferences.Default.Set(
            StrengthKey,
            Math.Clamp(strength, 0, 3));
    }


    // Build a profile from the user's likes and favorites
    public TasteProfile BuildProfile()
    {
        TasteProfile profile = new()
        {
            Strength = GetStrength()
        };

        List<TitleFeedback> likedTitles =
            feedbackService.GetLikedTitles();

        foreach (TitleFeedback title in likedTitles)
        {
            int weight = title.Favorite ? 3 : 1;

            AddScores(
                profile.GenreScores,
                title.Genres,
                weight);

            AddScores(
                profile.ThemeScores,
                title.Themes,
                weight);
        }

        return profile;
    }

    // Accumulate scores without counting duplicate metadata
    private void AddScores(
        Dictionary<string, int> scores,
        IEnumerable<string> categories,
        int weight)
    {
        foreach (string category in categories
                     .Where(category =>
                         !string.IsNullOrWhiteSpace(category))
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            scores.TryGetValue(category, out int current);

            scores[category] = current + weight;
        }
    }

    // Calculate a bounded personalization bonus
    public int GetPersonalizationBonus(
        WatchTitle title,
        TasteProfile profile)
    {
        int genreBonus = GetMatchingBonus(
            title.Genres,
            profile.GenreScores,
            4);

        int themeBonus = GetMatchingBonus(
            title.Themes,
            profile.ThemeScores,
            2);

        double multiplier = profile.Strength switch
        {
            0 => 0.0,
            1 => 0.5,
            2 => 1.0,
            3 => 1.5,
            _ => 1.0
        };

        return (int)Math.Round(
            (genreBonus + themeBonus) * multiplier,
            MidpointRounding.AwayFromZero);
    }

    private int GetMatchingBonus(
        IEnumerable<string> categories,
        Dictionary<string, int> scores,
        int maximumBonus)
    {
        if (scores.Count == 0)
        {
            return 0;
        }

        int strongestPreference = scores.Values.Max();

        if (strongestPreference <= 0)
        {
            return 0;
        }

        int strongestMatch = 0;

        foreach (string category in categories)
        {
            if (scores.TryGetValue(category, out int score))
            {
                strongestMatch = Math.Max(
                    strongestMatch, score);
            }
        }

        double normalizedScore =
            (double)strongestMatch / strongestPreference;

        return (int)Math.Round(
            normalizedScore * maximumBonus,
            MidpointRounding.AwayFromZero);
    }
}
