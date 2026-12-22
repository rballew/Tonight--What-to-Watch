using Tonight.Services;

namespace Tonight;

public class TasteProfilePage : ContentPage
{
    private readonly TasteProfileService profileService = new();

    private readonly TitleFeedbackService feedbackService = new();

    private readonly VerticalStackLayout profileContent = new()
    {
        Spacing = 14
    };

    private readonly Color gold = Color.FromArgb("#E4B45C");

    private readonly Color dark = Color.FromArgb("#101218");

    private readonly Color surface = Color.FromArgb("#20242E");

    public TasteProfilePage()
    {
        BackgroundColor = dark;

        Title = "My Taste Profile";

        Shell.SetNavBarIsVisible(this, false);

        Button backButton = new()
        {
            Text = "‹ Back",
            BackgroundColor = surface,
            TextColor = gold,
            CornerRadius = 10
        };

        backButton.Clicked += async (_, _) =>
        {
            await Shell.Current.GoToAsync("..");
        };

        Label heading = new()
        {
            Text = "My Taste Profile",
            FontSize = 28,
            FontAttributes = FontAttributes.Bold,
            TextColor = gold
        };

        Button resetButton = new()
        {
            Text = "Reset Learned Preferences",
            BackgroundColor = surface,
            TextColor = Color.FromArgb("#E57373"),
            CornerRadius = 12
        };

        resetButton.Clicked += async (_, _) =>
        {
            bool confirmed = await DisplayAlertAsync(
                "Reset Taste Profile",
                "Reset what Tonight has learned? " +
                "Your favorites, dislikes and history will be preserved.",
                "Reset",
                "Cancel");

            if (confirmed)
            {
                feedbackService.ResetLearning();

                RefreshProfile();
            }
        };

        Grid layout = new()
        {
            Padding = new Thickness(18, 35, 18, 16),

            RowSpacing = 12,

            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            }
        };

        layout.Add(backButton, 0, 0);

        layout.Add(heading, 0, 1);

        layout.Add(new ScrollView
        {
            Content = profileContent
        }, 0, 2);

        layout.Add(resetButton, 0, 3);

        Content = layout;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        RefreshProfile();
    }

    private void RefreshProfile()
    {
        profileContent.Children.Clear();

        TasteProfile profile =
            profileService.BuildProfile();
        profileContent.Children.Add(new Label
        {
            Text = "Personalization Strength",
            FontSize = 20,
            TextColor = gold,
            FontAttributes = FontAttributes.Bold
        });

        Picker strengthPicker = new()
        {
            ItemsSource = new[]
            {
                "Off - Surprise me",
                "Light - More exploration",
                "Balanced",
                "Strong - Favor my preferences"
            },

            SelectedIndex = profileService.GetStrength(),

            BackgroundColor = surface,

            TextColor = Colors.White
        };

        strengthPicker.SelectedIndexChanged += (_, _) =>
        {
            if (strengthPicker.SelectedIndex >= 0)
            {
                profileService.SetStrength(
                    strengthPicker.SelectedIndex);
            }
        };

        profileContent.Children.Add(strengthPicker);


        int learnedTitles =
            feedbackService.GetLikedTitles().Count;

        profileContent.Children.Add(new Label
        {
            Text = $"Learning from {learnedTitles} liked or favorited titles.",
            TextColor = Color.FromArgb("#ADB5BD"),
            FontSize = 14
        });

        AddScoreSection(
            "Preferred Genres",
            profile.GenreScores);

        AddScoreSection(
            "Preferred Themes",
            profile.ThemeScores);

        profileContent.Children.Add(new Label
        {
            Text =
                "Your preferences influence recommendations " +
                "without excluding unfamiliar genres.",

            TextColor = Color.FromArgb("#ADB5BD"),

            FontSize = 12
        });
    }

    private void AddScoreSection(
        string heading,
        Dictionary<string, int> scores)
    {
        profileContent.Children.Add(new Label
        {
            Text = heading,
            FontSize = 21,
            TextColor = gold,
            FontAttributes = FontAttributes.Bold
        });

        if (scores.Count == 0)
        {
            profileContent.Children.Add(new Label
            {
                Text = "No preference data yet.",
                TextColor = Color.FromArgb("#ADB5BD"),
                FontSize = 14
            });

            return;
        }

        int highestScore = scores.Values.Max();

        foreach (var item in scores
                     .OrderByDescending(item => item.Value)
                     .ThenBy(item => item.Key))
        {
            Label name = new()
            {
                Text = item.Key,
                TextColor = Colors.White,
                FontSize = 15
            };

            Label score = new()
            {
                Text = $"{item.Value} points",
                TextColor = gold,
                FontSize = 13
            };

            Grid scoreHeading = new()
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },

                ColumnSpacing = 8
            };

            scoreHeading.Add(name, 0, 0);

            scoreHeading.Add(score, 1, 0);

            ProgressBar progress = new()
            {
                Progress = highestScore > 0
                    ? (double)item.Value / highestScore
                    : 0,

                ProgressColor = gold,

                BackgroundColor = Color.FromArgb("#303540"),

                HeightRequest = 8
            };

            VerticalStackLayout scoreRow = new()
            {
                Spacing = 6,

                Children =
                {
                    scoreHeading,
                    progress
                }
            };

            profileContent.Children.Add(scoreRow);
        }
    }
}
