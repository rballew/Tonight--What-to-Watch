using Tonight.Services;

namespace Tonight;

public class ContentSettingsPage : ContentPage
{
    private readonly ContentPreferencesService service = new();

    private readonly Color gold = Color.FromArgb("#E4B45C");

    private readonly Color dark = Color.FromArgb("#101218");

    private readonly Color surface = Color.FromArgb("#20242E");

    private readonly List<(string Name, string Code)> languages = new()
    {
        ("Any language", "Any"),
        ("English", "en"),
        ("Spanish", "es"),
        ("French", "fr"),
        ("German", "de"),
        ("Italian", "it"),
        ("Portuguese", "pt"),
        ("Japanese", "ja"),
        ("Korean", "ko"),
        ("Chinese", "zh"),
        ("Hindi", "hi"),
        ("Arabic", "ar"),
        ("Russian", "ru"),
        ("Swedish", "sv"),
        ("Danish", "da"),
        ("Norwegian", "no")
    };

    public ContentSettingsPage()
    {
        ContentPreferences preferences =
            service.GetPreferences();

        BackgroundColor = dark;

        Title = "Content Preferences";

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

        Label heading = CreateHeading("Content Preferences");

        CheckBox profanity = CreateCheckBox(
            preferences.AvoidProfanity);

        CheckBox sexualContent = CreateCheckBox(
            preferences.AvoidSexualContent);

        CheckBox violence = CreateCheckBox(
            preferences.AvoidViolence);

        CheckBox unverified = CreateCheckBox(
            preferences.IncludeUnverifiedContent);

        Picker movieRating = CreatePicker(
            new[]
            {
                "Any", "G", "PG", "PG-13", "R", "NC-17"
            },
            preferences.MaximumMovieRating);

        Picker tvRating = CreatePicker(
            new[]
            {
                "Any", "TV-Y", "TV-G", "TV-Y7",
                "TV-PG", "TV-14", "TV-MA"
            },
            preferences.MaximumTvRating);

        Picker languagePicker = CreatePicker(
            languages.Select(language => language.Name),
            "Any language");

        int languageIndex = languages.FindIndex(
            language => string.Equals(
                language.Code,
                preferences.OriginalLanguage,
                StringComparison.OrdinalIgnoreCase));

        languagePicker.SelectedIndex =
            languageIndex >= 0 ? languageIndex : 0;

        Label warning = new()
        {
            Text =
                "Strict filtering currently excludes all titles " +
                "when a content restriction is enabled because " +
                "absence of that content cannot be verified.",
            TextColor = Color.FromArgb("#E4B45C"),
            FontSize = 12,
            IsVisible = false
        };

        void UpdateWarning()
        {
            warning.IsVisible =
                !unverified.IsChecked &&
                (profanity.IsChecked ||
                 sexualContent.IsChecked ||
                 violence.IsChecked);
        }

        profanity.CheckedChanged += (_, _) => UpdateWarning();

        sexualContent.CheckedChanged += (_, _) => UpdateWarning();

        violence.CheckedChanged += (_, _) => UpdateWarning();

        unverified.CheckedChanged += (_, _) => UpdateWarning();

        UpdateWarning();

        Button saveButton = new()
        {
            Text = "Save Content Preferences",
            BackgroundColor = gold,
            TextColor = dark,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 12,
            HeightRequest = 50
        };

        saveButton.Clicked += async (_, _) =>
        {
            preferences.AvoidProfanity = profanity.IsChecked;

            preferences.AvoidSexualContent =
                sexualContent.IsChecked;

            preferences.AvoidViolence = violence.IsChecked;

            preferences.IncludeUnverifiedContent =
                unverified.IsChecked;

            preferences.MaximumMovieRating =
                movieRating.SelectedItem?.ToString() ?? "Any";

            preferences.MaximumTvRating =
                tvRating.SelectedItem?.ToString() ?? "Any";

            preferences.OriginalLanguage =
                languagePicker.SelectedIndex >= 0
                    ? languages[languagePicker.SelectedIndex].Code
                    : "Any";

            service.SavePreferences(preferences);

            await Shell.Current.GoToAsync("..");
        };

        VerticalStackLayout settings = new()
        {
            Spacing = 12,

            Children =
            {
                CreateHeading("Content restrictions"),

                CreateRow(
                    profanity,
                    "Avoid reported profanity"),

                CreateRow(
                    sexualContent,
                    "Avoid reported sexual content and nudity"),

                CreateRow(
                    violence,
                    "Avoid reported violence"),

                CreateHeading("Age ratings"),

                CreateLabel("Maximum movie rating"),

                movieRating,

                CreateLabel("Maximum television rating"),

                tvRating,

                CreateHeading("Language"),

                CreateLabel("Original language"),

                languagePicker,

                CreateHeading("Unverified content"),

                CreateRow(
                    unverified,
                    "Allow titles with incomplete content information"),

                warning,

                new Label
                {
                    Text =
                        "Missing content warnings do not guarantee " +
                        "that a production is free of that content.",

                    FontSize = 12,

                    TextColor = Color.FromArgb("#ADB5BD")
                }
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
            Content = settings
        }, 0, 2);

        layout.Add(saveButton, 0, 3);

        Content = layout;
    }

    private Label CreateHeading(string text)
    {
        return new Label
        {
            Text = text,
            TextColor = gold,
            FontSize = 20,
            FontAttributes = FontAttributes.Bold
        };
    }

    private Label CreateLabel(string text)
    {
        return new Label
        {
            Text = text,
            TextColor = Colors.White,
            FontSize = 15
        };
    }

    private CheckBox CreateCheckBox(bool selected)
    {
        return new CheckBox
        {
            IsChecked = selected,
            Color = gold
        };
    }

    private Picker CreatePicker(
        IEnumerable<string> items,
        string selected)
    {
        List<string> options = items.ToList();

        Picker picker = new()
        {
            ItemsSource = options,
            BackgroundColor = surface,
            TextColor = Colors.White
        };

        int index = options.FindIndex(
            item => string.Equals(
                item,
                selected,
                StringComparison.OrdinalIgnoreCase));

        picker.SelectedIndex = index >= 0 ? index : 0;

        return picker;
    }

    private Grid CreateRow(CheckBox checkBox, string text)
    {
        Grid row = new()
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 8
        };

        Label label = CreateLabel(text);

        label.VerticalOptions = LayoutOptions.Center;

        row.Add(checkBox, 0, 0);

        row.Add(label, 1, 0);

        return row;
    }
}