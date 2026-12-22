using Microsoft.Maui.ApplicationModel;
using Tonight.Models;
using Tonight.Services;

namespace Tonight;

public class TitleDetailsPage : ContentPage
{
    private readonly WatchTitle title;

    private readonly TitleDetailsService detailsService = new();

    private readonly StreamingProviderService streamingService = new();

    private readonly ContentRatingsService contentService = new();

    private readonly TitleFeedbackService feedbackService = new();

    private readonly Color gold = Color.FromArgb("#E4B45C");

    private readonly Color dark = Color.FromArgb("#101218");

    private readonly Color surface = Color.FromArgb("#20242E");

    private readonly Label nameLabel = new();

    private readonly Label detailsLabel = new();

    private readonly Label overviewLabel = new();

    private readonly Label availabilityLabel = new();

    private readonly Label advisoryLabel = new();

    private readonly Image poster = new();

    private readonly Button trailerButton;

    private readonly Button watchButton;

    private readonly Button watchedButton;

    private string? trailerUrl;

    private string? watchUrl;

    private bool hasLoaded;

    public TitleDetailsPage(WatchTitle selectedTitle)
    {
        title = selectedTitle;

        Title = selectedTitle.Title;

        BackgroundColor = dark;

        Shell.SetNavBarIsVisible(this, false);

        Button backButton = CreateButton("‹ Back");

        backButton.Clicked += async (_, _) =>
        {
            await Navigation.PopAsync();
        };

        nameLabel.Text = title.Title;

        nameLabel.FontSize = 28;

        nameLabel.FontAttributes = FontAttributes.Bold;

        nameLabel.TextColor = gold;

        detailsLabel.TextColor = gold;

        overviewLabel.TextColor = Colors.White;

        overviewLabel.Text = "Loading title information...";

        availabilityLabel.TextColor = Colors.White;

        advisoryLabel.TextColor = gold;

        poster.HeightRequest = 240;

        poster.Aspect = Aspect.AspectFit;

        SetPoster(title.PosterPath);

        trailerButton = CreateButton("Watch Trailer");

        trailerButton.IsEnabled = false;

        trailerButton.Clicked += async (_, _) =>
        {
            await OpenLinkAsync(trailerUrl);
        };

        watchButton = CreateButton("Where to Watch");

        watchButton.IsEnabled = false;

        watchButton.Clicked += async (_, _) =>
        {
            await OpenLinkAsync(watchUrl);
        };

        watchedButton = CreateButton("✓ Mark Watched");

        watchedButton.BackgroundColor = gold;

        watchedButton.TextColor = dark;

        watchedButton.Clicked += (_, _) =>
        {
            feedbackService.MarkWatched(title);

            watchedButton.Text = "✓ Watched This Month";

            watchedButton.IsEnabled = false;
        };

        TitleFeedback feedback =
            feedbackService.GetFeedback(title);

        DateTime today = DateTime.Today;

        if (feedback.WatchedDates.Any(
            date => date.Year == today.Year &&
                    date.Month == today.Month))
        {
            watchedButton.Text = "✓ Watched This Month";

            watchedButton.IsEnabled = false;
        }

        VerticalStackLayout content = new()
        {
            Spacing = 15,

            Children =
            {
                poster,

                nameLabel,

                detailsLabel,

                overviewLabel,

                trailerButton,

                CreateHeading("Content Advisory"),

                advisoryLabel,

                CreateHeading("Streaming Availability"),

                availabilityLabel,

                watchButton
            }
        };

        Grid layout = new()
        {
            Padding = new Thickness(18, 35, 18, 16),

            RowSpacing = 12,

            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            }
        };

        layout.Add(backButton, 0, 0);

        layout.Add(new ScrollView
        {
            Content = content
        }, 0, 1);

        layout.Add(watchedButton, 0, 2);

        Content = layout;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (hasLoaded)
        {
            return;
        }

        hasLoaded = true;

        string country =
            new StreamingPreferencesService()
                .GetPreferences().Country;

        await Task.WhenAll(
            LoadDetailsAsync(),
            LoadAvailabilityAsync(country),
            LoadAdvisoryAsync(country),
            LoadWatchLinkAsync(country));
    }

    private async Task LoadDetailsAsync()
    {
        try
        {
            TitleDetails details =
                await detailsService.GetDetailsAsync(title);

            if (!string.IsNullOrWhiteSpace(details.Name))
            {
                nameLabel.Text = details.Name;

                title.Title = details.Name;
            }

            overviewLabel.Text = details.Overview;

            SetPoster(details.PosterPath);

            if (DateTime.TryParse(
                details.ReleaseDate, out DateTime releaseDate))
            {
                title.ReleaseDate = releaseDate;
            }

            title.Genres.Clear();

            title.Genres.AddRange(details.Genres);

            List<string> information = new();

            if (title.ReleaseDate.HasValue)
            {
                information.Add(
                    title.ReleaseDate.Value.Year.ToString());
            }

            if (!string.IsNullOrWhiteSpace(
                string.Join(", ", details.Genres)))
            {
                information.Add(
                    string.Join(", ", details.Genres));
            }

            if (details.RuntimeMinutes is > 0)
            {
                information.Add(
                    $"{details.RuntimeMinutes} minutes");
            }

            if (details.Seasons is > 0)
            {
                information.Add(
                    $"{details.Seasons} season(s)");
            }

            if (details.AudienceScore.HasValue)
            {
                information.Add(
                    $"★ {details.AudienceScore:F1}/10");
            }

            detailsLabel.Text = string.Join(" | ", information);

            trailerUrl = details.TrailerUrl;

            trailerButton.IsEnabled =
                !string.IsNullOrWhiteSpace(trailerUrl);

            if (!trailerButton.IsEnabled)
            {
                trailerButton.Text = "Trailer unavailable";
            }
        }
        catch (Exception)
        {
            overviewLabel.Text =
                "Additional title information unavailable.";
        }
    }

    private async Task LoadAvailabilityAsync(string country)
    {
        try
        {
            availabilityLabel.Text =
                await streamingService.GetAvailabilityAsync(
                    title, country);
        }
        catch (Exception)
        {
            availabilityLabel.Text =
                "Streaming availability unavailable.";
        }
    }

    private async Task LoadWatchLinkAsync(string country)
    {
        try
        {
            watchUrl = await detailsService.GetWatchPageAsync(
                title, country);

            watchButton.IsEnabled =
                !string.IsNullOrWhiteSpace(watchUrl);
        }
        catch (Exception)
        {
            watchButton.IsEnabled = false;
        }
    }

    private async Task LoadAdvisoryAsync(string country)
    {
        try
        {
            TitleContentInfo info =
                await contentService.GetContentInfoAsync(
                    title, country);

            List<string> warnings = new();

            if (info.ReportedProfanity)
                warnings.Add("Profanity");

            if (info.ReportedSexualContent)
                warnings.Add("Sexual content");

            if (info.ReportedViolence)
                warnings.Add("Violence");

            string rating = info.Ratings.Count > 0
                ? string.Join(", ", info.Ratings)
                : "Unknown";

            string warningText = warnings.Count > 0
                ? string.Join(", ", warnings)
                : "No warnings reported";

            advisoryLabel.Text =
                $"Age rating: {rating}\n" +
                $"{warningText}\n" +
                "Content information may be incomplete.";
        }
        catch (Exception)
        {
            advisoryLabel.Text =
                "Content advisory unavailable.";
        }
    }

    private void SetPoster(string? path)
    {
        poster.IsVisible =
            !string.IsNullOrWhiteSpace(path);

        if (poster.IsVisible)
        {
            poster.Source = ImageSource.FromUri(
                new Uri(
                    "https://image.tmdb.org/t/p/w500/" +
                    path!.TrimStart('/')));
        }
    }

    private Label CreateHeading(string text)
    {
        return new Label
        {
            Text = text,
            TextColor = gold,
            FontAttributes = FontAttributes.Bold,
            FontSize = 19
        };
    }

    private Button CreateButton(string text)
    {
        return new Button
        {
            Text = text,
            BackgroundColor = surface,
            TextColor = gold,
            CornerRadius = 10,
            HeightRequest = 46
        };
    }

    private async Task OpenLinkAsync(string? url)
    {
        if (!Uri.TryCreate(
                url, UriKind.Absolute, out Uri? uri) ||
            uri.Scheme != Uri.UriSchemeHttps)
        {
            return;
        }

        try
        {
            await Browser.Default.OpenAsync(
                uri,
                BrowserLaunchMode.SystemPreferred);
        }
        catch (Exception)
        {
            await DisplayAlertAsync(
                "Unable to Open",
                "The link could not be opened.",
                "OK");
        }
    }
}