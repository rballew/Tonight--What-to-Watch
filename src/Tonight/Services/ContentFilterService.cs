using Tonight.Models;

namespace Tonight.Services;

public class ContentFilterService
{
    private static readonly string[] MovieRatings =
    {
        "G", "PG", "PG-13", "R", "NC-17"
    };

    private static readonly string[] TvRatings =
    {
        "TV-Y", "TV-G", "TV-Y7",
        "TV-PG", "TV-14", "TV-MA"
    };

    // Determine whether content information is needed
    public bool RequiresCheck(
        ContentPreferences preferences,
        MediaType mediaType)
    {
        string maximumRating = mediaType == MediaType.Movie
            ? preferences.MaximumMovieRating
            : preferences.MaximumTvRating;

        return preferences.AvoidProfanity ||
               preferences.AvoidSexualContent ||
               preferences.AvoidViolence ||
               !string.Equals(
                   maximumRating, "Any",
                   StringComparison.OrdinalIgnoreCase) ||
               !string.Equals(
                   preferences.OriginalLanguage, "Any",
                   StringComparison.OrdinalIgnoreCase);
    }

    // Compare a production with the user's preferences
    public bool IsAllowed(
        WatchTitle title,
        TitleContentInfo info,
        ContentPreferences preferences)
    {
        // Check original language
        if (!string.Equals(
                preferences.OriginalLanguage,
                "Any",
                StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(info.OriginalLanguage))
            {
                if (!preferences.IncludeUnverifiedContent)
                {
                    return false;
                }
            }
            else if (!string.Equals(
                info.OriginalLanguage,
                preferences.OriginalLanguage,
                StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        // Check reported profanity
        if (preferences.AvoidProfanity &&
            info.ReportedProfanity)
        {
            return false;
        }

        // Check reported sexual content
        if (preferences.AvoidSexualContent &&
            info.ReportedSexualContent)
        {
            return false;
        }

        // Check reported violence
        if (preferences.AvoidViolence &&
            info.ReportedViolence)
        {
            return false;
        }

        // Absence of a warning does not prove absence of content
        if (!preferences.IncludeUnverifiedContent &&
            (preferences.AvoidProfanity ||
             preferences.AvoidSexualContent ||
             preferences.AvoidViolence))
        {
            return false;
        }

        // Check movie or television age ratings
        string maximumRating = title.Type == MediaType.Movie
            ? preferences.MaximumMovieRating
            : preferences.MaximumTvRating;

        string[] ratingOrder = title.Type == MediaType.Movie
            ? MovieRatings
            : TvRatings;

        return IsRatingAllowed(
            info.Ratings,
            maximumRating,
            ratingOrder,
            preferences.IncludeUnverifiedContent);
    }

    // Compare age classifications
    private bool IsRatingAllowed(
        HashSet<string> ratings,
        string maximumRating,
        string[] ratingOrder,
        bool includeUnverified)
    {
        if (string.Equals(
            maximumRating,
            "Any",
            StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        int maximumIndex = Array.FindIndex(
            ratingOrder,
            rating => string.Equals(
                rating,
                maximumRating,
                StringComparison.OrdinalIgnoreCase));

        if (maximumIndex < 0)
        {
            return false;
        }

        List<int> knownRatings = ratings
            .Select(rating => Array.FindIndex(
                ratingOrder,
                value => string.Equals(
                    value,
                    rating,
                    StringComparison.OrdinalIgnoreCase)))
            .Where(index => index >= 0)
            .ToList();

        if (knownRatings.Count == 0)
        {
            return includeUnverified;
        }

        // Use the highest known classification
        return knownRatings.Max() <= maximumIndex;
    }
}