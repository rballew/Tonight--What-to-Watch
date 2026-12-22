using Tonight.Models;
using Tonight.Services;

namespace Tonight;

public class SavedTitlesPage : ContentPage
{
    private readonly TitleFeedbackService feedbackService = new();

    private readonly VerticalStackLayout titleList = new()
    {
        Spacing = 10
    };

    private readonly Button favoritesButton;
    private readonly Button watchedButton;
    private readonly Button dislikedButton;
    private readonly Button watchlistButton;

    private string currentSection = "Favorites";

    private readonly Color gold = Color.FromArgb("#E4B45C");
    private readonly Color dark = Color.FromArgb("#101218");
    private readonly Color surface = Color.FromArgb("#20242E");

    public SavedTitlesPage()
    {
        BackgroundColor = dark;
        Title = "My Library";

        Shell.SetNavBarIsVisible(this, false);

        Button backButton = CreateButton("‹ Back");

        backButton.Clicked += async (_, _) =>
        {
            await Shell.Current.GoToAsync("..");
        };

        Label heading = new()
        {
            Text = "My Library",
            FontSize = 28,
            FontAttributes = FontAttributes.Bold,
            TextColor = gold
        };

        favoritesButton = CreateButton("Favorites");
        watchedButton = CreateButton("Watched");
        dislikedButton = CreateButton("Disliked");

        watchlistButton = CreateButton("Watchlist");

        watchlistButton.Clicked += (_, _) =>
            ShowSection("Watchlist");

        favoritesButton.Clicked += (_, _) =>
            ShowSection("Favorites");

        watchedButton.Clicked += (_, _) =>
            ShowSection("Watched");

        dislikedButton.Clicked += (_, _) =>
            ShowSection("Disliked");

        Grid tabs = new()
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 6
        };

        tabs.Add(favoritesButton, 0, 0);
        tabs.Add(watchlistButton, 1, 0);
        tabs.Add(watchedButton, 2, 0);
        tabs.Add(dislikedButton, 3, 0);

        ScrollView scrollView = new()
        {
            Content = titleList
        };

        Grid layout = new()
        {
            Padding = new Thickness(18, 35, 18, 16),
            RowSpacing = 15,
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            }
        };

        layout.Add(backButton, 0, 0);
        layout.Add(heading, 0, 1);
        layout.Add(tabs, 0, 2);
        layout.Add(scrollView, 0, 3);

        Content = layout;

        ShowSection("Favorites");
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        ShowSection(currentSection);
    }

    private Button CreateButton(string text)
    {
        return new Button
        {
            Text = text,
            FontSize = 13,
            BackgroundColor = surface,
            TextColor = gold,
            CornerRadius = 10,
            HeightRequest = 44,
            Padding = new Thickness(8, 0)
        };
    }

    private void ShowSection(string section)
    {
        currentSection = section;

        watchlistButton.BackgroundColor =
            section == "Watchlist" ? gold : surface;

        watchlistButton.TextColor =
            section == "Watchlist" ? dark : gold;

        favoritesButton.BackgroundColor =
            section == "Favorites" ? gold : surface;

        watchedButton.BackgroundColor =
            section == "Watched" ? gold : surface;

        dislikedButton.BackgroundColor =
            section == "Disliked" ? gold : surface;

        favoritesButton.TextColor =
            section == "Favorites" ? dark : gold;

        watchedButton.TextColor =
            section == "Watched" ? dark : gold;

        dislikedButton.TextColor =
            section == "Disliked" ? dark : gold;

        titleList.Children.Clear();

        List<TitleFeedback> titles = section switch
        {
            "Favorites" => feedbackService.GetFavorites(),
            "Watched" => feedbackService.GetWatchHistory(),
            "Watchlist" => feedbackService.GetWatchlist(),
            "Disliked" => feedbackService.GetDislikedTitles(),
            _ => new List<TitleFeedback>()
        };

        if (titles.Count == 0)
        {
            titleList.Children.Add(new Label
            {
                Text = $"No {section.ToLower()} titles yet.",
                TextColor = Color.FromArgb("#ADB5BD"),
                HorizontalTextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 30)
            });

            return;
        }

        foreach (TitleFeedback title in titles)
        {
            titleList.Children.Add(CreateTitleCard(title));
        }
    }

    private Border CreateTitleCard(TitleFeedback title)
    {
        Image poster = new()
        {
            WidthRequest = 65,
            HeightRequest = 98,
            Aspect = Aspect.AspectFit
        };

        if (!string.IsNullOrWhiteSpace(title.PosterPath))
        {
            poster.Source = ImageSource.FromUri(new Uri(
                "https://image.tmdb.org/t/p/w185/" +
                title.PosterPath.TrimStart('/')));
        }
        else
        {
            poster.IsVisible = false;
        }

        Label name = new()
        {
            Text = title.Title,
            FontSize = 17,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White
        };

        string mediaType = title.Type == MediaType.Movie
            ? "Movie"
            : "TV show";

        Label details = new()
        {
            Text = $"{mediaType} | {title.ReleaseYear}",
            FontSize = 13,
            TextColor = Color.FromArgb("#ADB5BD")
        };

        VerticalStackLayout information = new()
        {
            Spacing = 5,
            Children =
            {
                name,
                details
            }
        };

        if (currentSection == "Watched")
        {
            foreach (DateTime date in title.WatchedDates
                         .OrderByDescending(date => date))
            {
                information.Children.Add(new Label
                {
                    Text = $"Watched: {date:MMM d, yyyy}",
                    FontSize = 12,
                    TextColor = gold
                });
            }
        }
        else
        {
            Button action = CreateButton(
                currentSection == "Favorites"
                    ? "Remove Favorite"
                    : currentSection == "Watchlist"
                        ? "Remove from Watchlist"
                        : "Restore Title");

            action.Clicked += (_, _) =>
            {
                WatchTitle original = new()
                {
                    Id = title.Id,
                    Title = title.Title,
                    Type = title.Type,
                    PosterPath = title.PosterPath
                };

                if (currentSection == "Favorites")
                {
                    feedbackService.ToggleFavorite(original);
                }
                else if (currentSection == "Watchlist")
                {
                    feedbackService.ToggleWatchlist(original);
                }
                else
                {
                    feedbackService.ToggleDislike(original);
                }

                ShowSection(currentSection);
            };

            information.Children.Add(action);
        }

        Grid cardLayout = new()
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 12
        };

        cardLayout.Add(poster, 0, 0);
        cardLayout.Add(information, 1, 0);

        return new Border
        {
            BackgroundColor = surface,
            Stroke = Color.FromArgb("#303540"),
            StrokeShape =
                new Microsoft.Maui.Controls.Shapes.RoundRectangle
                {
                    CornerRadius = new CornerRadius(12)
                },
            Padding = new Thickness(12),
            Content = cardLayout
        };
    }
}
