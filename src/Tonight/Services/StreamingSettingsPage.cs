using Tonight.Services;

namespace Tonight;

public class StreamingSettingsPage : ContentPage
{
    private readonly StreamingProviderService providerService = new();

    private readonly StreamingPreferencesService preferencesService = new();

    private readonly StreamingPreferences preferences;

    private readonly List<ProviderChoice> providerChoices = new();

    private readonly CollectionView providerList = new();

    private readonly Label statusLabel = new();

    private readonly SearchBar searchBar = new();

    private readonly Button saveButton;

    private bool isLoaded;

    private readonly Color gold = Color.FromArgb("#E4B45C");

    private readonly Color dark = Color.FromArgb("#101218");

    private readonly Color surface = Color.FromArgb("#20242E");

    public StreamingSettingsPage()
    {
        preferences = preferencesService.GetPreferences();

        Title = "My Streaming Services";

        BackgroundColor = dark;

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
            Text = "My Streaming Services",
            FontSize = 25,
            FontAttributes = FontAttributes.Bold,
            TextColor = gold
        };

        searchBar.Placeholder =
            "Search streaming services...";

        searchBar.TextColor = Colors.White;

        searchBar.PlaceholderColor =
            Color.FromArgb("#ADB5BD");

        searchBar.BackgroundColor = surface;

        searchBar.TextChanged += (_, _) =>
        {
            ApplySearch();
        };

        statusLabel.Text = "Loading streaming services...";

        statusLabel.FontSize = 12;

        statusLabel.TextColor =
            Color.FromArgb("#ADB5BD");

        providerList.SelectionMode = SelectionMode.None;

        providerList.ItemTemplate = new DataTemplate(
            CreateProviderRow);

        CheckBox freeCheckBox = new()
        {
            IsChecked = preferences.IncludeFreeServices,
            Color = gold
        };

        freeCheckBox.CheckedChanged += (_, e) =>
        {
            preferences.IncludeFreeServices = e.Value;
        };

        CheckBox rentCheckBox = new()
        {
            IsChecked =
                preferences.IncludeRentalsAndPurchases,
            Color = gold
        };

        rentCheckBox.CheckedChanged += (_, e) =>
        {
            preferences.IncludeRentalsAndPurchases = e.Value;
        };

        saveButton = new Button
        {
            Text = "Save Streaming Services",
            BackgroundColor = gold,
            TextColor = dark,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 12,
            HeightRequest = 50,
            IsEnabled = false
        };

        saveButton.Clicked += async (_, _) =>
        {
            preferencesService.SavePreferences(preferences);

            await Shell.Current.GoToAsync("..");
        };

        VerticalStackLayout settings = new()
        {
            Spacing = 4,
            Children =
            {
                CreatePreferenceRow(
                    freeCheckBox,
                    "Include free streaming"),

                CreatePreferenceRow(
                    rentCheckBox,
                    "Include rentals and purchases"),

                saveButton
            }
        };

        Grid layout = new()
        {
            Padding = new Thickness(18, 35, 18, 16),
            RowSpacing = 10,

            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            }
        };

        layout.Add(backButton, 0, 0);
        layout.Add(heading, 0, 1);
        layout.Add(searchBar, 0, 2);
        layout.Add(statusLabel, 0, 3);
        layout.Add(providerList, 0, 4);
        layout.Add(settings, 0, 5);

        Content = layout;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (isLoaded)
        {
            return;
        }

        try
        {
            List<StreamingProvider> providers =
                await providerService.GetProvidersAsync(
                    preferences.Country);

            providerChoices.Clear();

            foreach (StreamingProvider provider in providers)
            {
                providerChoices.Add(
                    new ProviderChoice(provider, preferences));
            }

            isLoaded = true;

            saveButton.IsEnabled = true;

            ApplySearch();
        }
        catch (Exception)
        {
            statusLabel.Text =
                "Unable to load streaming services. Check your API connection.";
        }
    }

    private void ApplySearch()
    {
        string search = searchBar.Text?.Trim() ?? "";

        List<ProviderChoice> results = providerChoices
            .Where(provider =>
                provider.Name.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase))
            .ToList();

        providerList.ItemsSource = results;

        statusLabel.Text =
            $"{results.Count} streaming services";
    }

    private View CreateProviderRow()
    {
        Image logo = new()
        {
            WidthRequest = 40,
            HeightRequest = 40,
            Aspect = Aspect.AspectFit
        };

        logo.SetBinding(
            Image.SourceProperty,
            nameof(ProviderChoice.Logo));

        Label name = new()
        {
            FontSize = 15,
            TextColor = Colors.White,
            VerticalOptions = LayoutOptions.Center
        };

        name.SetBinding(
            Label.TextProperty,
            nameof(ProviderChoice.Name));

        CheckBox checkBox = new()
        {
            Color = gold,
            VerticalOptions = LayoutOptions.Center
        };

        checkBox.SetBinding(
            CheckBox.IsCheckedProperty,
            nameof(ProviderChoice.IsSelected),
            mode: BindingMode.TwoWay);

        Grid row = new()
        {
            Padding = new Thickness(8),
            BackgroundColor = surface,
            ColumnSpacing = 12,

            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };

        row.Add(logo, 0, 0);
        row.Add(name, 1, 0);
        row.Add(checkBox, 2, 0);

        return row;
    }

    private Grid CreatePreferenceRow(
        CheckBox checkBox,
        string text)
    {
        Grid row = new()
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            }
        };

        Label label = new()
        {
            Text = text,
            TextColor = Colors.White,
            FontSize = 14,
            VerticalOptions = LayoutOptions.Center
        };

        row.Add(checkBox, 0, 0);
        row.Add(label, 1, 0);

        return row;
    }

    public class ProviderChoice
    {
        private readonly StreamingPreferences preferences;

        public int Id { get; }

        public string Name { get; }

        public ImageSource? Logo { get; }

        public ProviderChoice(
            StreamingProvider provider,
            StreamingPreferences preferences)
        {
            this.preferences = preferences;

            Id = provider.Id;

            Name = provider.Name;

            if (!string.IsNullOrWhiteSpace(provider.LogoPath))
            {
                Logo = ImageSource.FromUri(new Uri(
                    "https://image.tmdb.org/t/p/w92/" +
                    provider.LogoPath.TrimStart('/')));
            }
        }

        public bool IsSelected
        {
            get => preferences.SelectedProviderIds.Contains(Id);

            set
            {
                if (value)
                {
                    preferences.SelectedProviderIds.Add(Id);
                }
                else
                {
                    preferences.SelectedProviderIds.Remove(Id);
                }
            }
        }
    }
}