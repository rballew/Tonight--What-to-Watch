using Tonight.Models;
using Tonight.Services;

namespace Tonight;

public partial class MainPage : ContentPage
{
    private readonly CategoryService categoryService = new();
    private readonly RecommendationService recommendationService = new();
    private readonly TmdbService tmdbService = new();
    private readonly TmdbDiscoveryService discoveryService = new();

    private List<WatchTitle>? movieTitles;
    private List<WatchTitle>? tvTitles;

    public MainPage()
    {
        InitializeComponent();

        TapGestureRecognizer posterTap = new();
        posterTap.Tapped += OnRecommendationDetailsTapped;
        RecommendationPoster.GestureRecognizers.Add(posterTap);

        TapGestureRecognizer titleTap = new();
        titleTap.Tapped += OnRecommendationDetailsTapped;
        RecommendationTitle.GestureRecognizers.Add(titleTap);
        RestoreFilterPreferences();

        ContentTypePicker.SelectedIndexChanged += OnFilterSelectionChanged;
        ContentTypePicker.SelectedIndexChanged += (_, _) => RefreshThemeSelector();
        GenrePicker.SelectedIndexChanged += OnFilterSelectionChanged;
        GenrePicker.SelectedIndexChanged += (_, _) => RefreshThemeSelector();
        ThemePicker.SelectedIndexChanged += OnFilterSelectionChanged;

        ThemePicker.SelectedIndexChanged +=
            (_, _) => RefreshThemeSelector();

        RefreshThemeSelector();

#if DEBUG
        ApiTestPanel.IsVisible = false;
#endif
    }

    private void LoadCategories(string selectedCategory = "Any theme")
    {
        List<string> categories = categoryService.GetCategories();

        ThemePicker.ItemsSource = categories;

        int index = categories.FindIndex(
            category => string.Equals(
                category,
                selectedCategory,
                StringComparison.OrdinalIgnoreCase));

        ThemePicker.SelectedIndex = index >= 0 ? index : 0;
    }

    private async void OnAddCategoryClicked(
        object sender, EventArgs e)
    {
        string? categoryType = await DisplayActionSheetAsync(
            "Choose a Category Type",
            "Cancel",
            null,
            "General theme",
            "Actor or actress",
            "Director",
            "Production company",
            "Keyword",
            "Multiple keywords");

        if (string.IsNullOrWhiteSpace(categoryType) ||
            categoryType == "Cancel")
        {
            return;
        }

        (string prefix, string message, string example) =
            categoryType switch
            {
                "Actor or actress" =>
                    ("Actor: ",
                     "Enter the actor or actress name.",
                     "Tom Hanks"),

                "Director" =>
                    ("Director: ",
                     "Enter the director's name.",
                     "Steven Spielberg"),

                "Production company" =>
                    ("Company: ",
                     "Enter the production company name.",
                     "Happy Madison Productions"),

                "Keyword" =>
                    ("Keyword: ",
                     "Enter a keyword describing the content.",
                     "Time Travel"),

                "Multiple keywords" =>
                    ("Keyword: ",
                     "Separate alternative keywords using |",
                     "Christmas | Romance"),

                _ =>
                    ("",
                     "Enter a theme or subject.",
                     "Gilded Age")
            };

        string? name = await DisplayPromptAsync(
            "Add " + categoryType,
            message,
            accept: "Add",
            cancel: "Cancel",
            placeholder: example,
            maxLength: 60 - prefix.Length);

        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        string category = prefix + name.Trim();

        if (categoryService.AddCategory(category))
        {
            LoadCategories(category);

            CategoryStatusLabel.Text = "Category saved.";
        }
        else
        {
            CategoryStatusLabel.Text =
                "Category already exists or is invalid.";
        }

        CategoryStatusLabel.IsVisible = true;
    }

    private async void OnTestApiClicked(object sender, EventArgs e)
    {
        TestApiButton.IsEnabled = false;
        ApiStatusLabel.Text = "Connecting to TMDB...";

        try
        {
            string? apiKey = ApiKeyEntry.Text?.Trim();

            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                await tmdbService.SaveApiKeyAsync(apiKey);

                ApiKeyEntry.Text = string.Empty;
                movieTitles = null;
                tvTitles = null;
            }

            WatchTitle movie = await tmdbService.GetMovieAsync(11);

            ApiStatusLabel.Text = "TMDB connection successful!";

            currentRecommendation = null;
            FeedbackPanel.IsVisible = false;
            FeedbackStatusLabel.IsVisible = false;
            DisplayRecommendation(movie);
        }
        catch (HttpRequestException ex)
        {
            ApiStatusLabel.Text =
                $"Connection failed. HTTP status: {ex.StatusCode}";
        }
        catch (InvalidOperationException)
        {
            ApiStatusLabel.Text = "Enter your TMDB API Key first.";
        }
        catch (Exception)
        {
            ApiStatusLabel.Text = "Unable to retrieve movie information.";
        }
        finally
        {
            TestApiButton.IsEnabled = true;
        }
    }

    private void OnResetFiltersClicked(object sender, EventArgs e)
    {
        ContentTypePicker.SelectedIndex = 0;
        GenrePicker.SelectedIndex = 0;
        ThemePicker.SelectedIndex = 0;
        CategoryStatusLabel.IsVisible = false;
    }

    private async void OnPickClicked(object sender, EventArgs e)
    {
        Button? button = sender as Button;

        if (button != null)
        {
            button.IsEnabled = false;
        }

        RecommendationTitle.Text = "Searching...";

        string? temporarilySkippedTitle = skipNextTitleKey;

        skipNextTitleKey = null;
        ContentAdvisoryLabel.IsVisible = false;
        currentRecommendation = null;
        FeedbackPanel.IsVisible = false;
        FeedbackStatusLabel.IsVisible = false;
        RecommendationPoster.Source = null;
        RecommendationPoster.IsVisible = false;
        RecommendationDetails.Text = string.Empty;
        RecommendationLabel.Text =
            "Retrieving movies and television shows.";

        try
        {
            string contentType =
                ContentTypePicker.SelectedItem?.ToString()
                ?? "Surprise me";

            string genre =
                GenrePicker.SelectedItem?.ToString()
                ?? "Any genre";

            string theme =
                ThemePicker.SelectedItem?.ToString()
                ?? "Any theme";

            List<WatchTitle> availableTitles = new();

            if (theme == "Any theme")
            {
                if (contentType != "TV shows")
                {
                    movieTitles ??=
                        await discoveryService.GetTitlesAsync(
                            MediaType.Movie);

                    availableTitles.AddRange(movieTitles);
                }

                if (contentType != "Movies")
                {
                    tvTitles ??=
                        await discoveryService.GetTitlesAsync(
                            MediaType.TvShow);

                    availableTitles.AddRange(tvTitles);
                }
            }
            else
            {
                if (contentType != "TV shows")
                {
                    availableTitles.AddRange(
                        await discoveryService.GetThemeTitlesAsync(
                            MediaType.Movie, theme));
                }

                if (contentType != "Movies")
                {
                    availableTitles.AddRange(
                        await discoveryService.GetThemeTitlesAsync(
                            MediaType.TvShow, theme));
                }
            }

            // Avoid immediately repeating a skipped production
            if (temporarilySkippedTitle != null)
            {
                availableTitles = availableTitles.Where(
                    title => TitleFeedbackService.GetTitleKey(title)
                             != temporarilySkippedTitle)
                    .ToList();
            }

            WatchTitle? recommendation =
                await recommendationService.GetRecommendationAsync(
                    availableTitles,
                    contentType,
                    genre,
                    theme);

            if (recommendation == null)
            {
                RecommendationTitle.Text = "No matching titles";

                RecommendationLabel.Text = recommendationService.GetLastSearchSummary();

                return;
            }

            DisplayRecommendation(recommendation);
            await ShowContentAdvisoryAsync(recommendation);
            currentRecommendation = recommendation;
            RefreshFeedbackButtons();
            FeedbackPanel.IsEnabled = false;
            FeedbackPanel.IsVisible = true;

            RecommendationLabel.Text =
                recommendation.Overview +
                "\n\nWhere to watch\nChecking availability...";

            try
            {
                StreamingProviderService streamingService = new();

                string availability =
                    await streamingService.GetAvailabilityAsync(
                        recommendation);

                RecommendationLabel.Text =
                    recommendation.Overview +
                    "\n\nWhere to watch (US)\n\n" +
                    availability;
            }
            catch (Exception)
            {
                RecommendationLabel.Text =
                    recommendation.Overview +
                    "\n\nUnable to retrieve streaming availability.";
            }
        }
        catch (HttpRequestException ex)
        {
            RecommendationTitle.Text = "Connection error";

            RecommendationLabel.Text =
                $"TMDB request failed. HTTP status: {ex.StatusCode}";
        }
        catch (InvalidOperationException)
        {
            RecommendationTitle.Text = "API configuration required";

            RecommendationLabel.Text =
                "Configure your TMDB API Key first.";
        }
        catch (Exception)
        {
            RecommendationTitle.Text = "Something went wrong";

            RecommendationLabel.Text =
                "Unable to retrieve recommendations.";
        }
        finally
        {
            if (button != null)
            {
                button.IsEnabled = true;
                FeedbackPanel.IsEnabled = true;
            }
        }
    }

    // Open or close the compact filter menu
    private void OnToggleFiltersClicked(
        object sender, EventArgs e)
    {
        FilterPanel.IsVisible = !FilterPanel.IsVisible;

        if (sender is Button button)
        {
            button.Text = FilterPanel.IsVisible
                ? "Close"
                : "Filters";
        }
    }

    private bool hasLoadedInitialRecommendation;

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (hasLoadedInitialRecommendation)
        {
            return;
        }

        hasLoadedInitialRecommendation = true;

        OnPickClicked(
            FindRecommendationButton,
            EventArgs.Empty);
    }

    private readonly TitleFeedbackService titleFeedbackService = new();

    private readonly HistoryService feedbackHistoryService = new();

    private WatchTitle? currentRecommendation;

    private string? skipNextTitleKey;

    // Display the saved state of each feedback button
    private void RefreshFeedbackButtons()
    {
        if (currentRecommendation == null)
        {
            return;
        }

        TitleFeedback feedback =
            titleFeedbackService.GetFeedback(currentRecommendation);

        Color normal = Color.FromArgb("#303540");

        LikeButton.BackgroundColor = feedback.Liked
            ? Color.FromArgb("#345340")
            : normal;

        DislikeButton.BackgroundColor = feedback.Disliked
            ? Color.FromArgb("#63353A")
            : normal;

        FavoriteButton.BackgroundColor = feedback.Favorite
            ? Color.FromArgb("#63394F")
            : normal;

        DateTime today = DateTime.Today;

        bool watched = feedback.WatchedDates.Any(
            date => date.Year == today.Year &&
                    date.Month == today.Month);

        WatchlistButton.BackgroundColor = feedback.Watchlisted
            ? Color.FromArgb("#665632")
            : normal;

        WatchedButton.BackgroundColor = watched
            ? Color.FromArgb("#345340")
            : normal;
    }

    private void ShowFeedbackStatus(string message)
    {
        FeedbackStatusLabel.Text = message;
        FeedbackStatusLabel.IsVisible = true;
    }

    private void OnLikeClicked(object sender, EventArgs e)
    {
        if (currentRecommendation == null) return;

        TitleFeedback feedback =
            titleFeedbackService.ToggleLike(currentRecommendation);

        ShowFeedbackStatus(feedback.Liked
            ? "Liked."
            : "Like removed.");

        RefreshFeedbackButtons();
    }

    private void OnDislikeClicked(object sender, EventArgs e)
    {
        if (currentRecommendation == null) return;

        TitleFeedback feedback =
            titleFeedbackService.ToggleDislike(currentRecommendation);

        ShowFeedbackStatus(feedback.Disliked
            ? "This production will not be recommended again."
            : "Restored. Normal monthly rules apply.");

        RefreshFeedbackButtons();
    }

    private void OnFavoriteClicked(object sender, EventArgs e)
    {
        if (currentRecommendation == null) return;

        TitleFeedback feedback =
            titleFeedbackService.ToggleFavorite(currentRecommendation);

        ShowFeedbackStatus(feedback.Favorite
            ? "Added to favorites."
            : "Removed from favorites.");

        RefreshFeedbackButtons();
    }

    private void OnWatchlistClicked(
        object sender, EventArgs e)
    {
        if (currentRecommendation == null)
        {
            return;
        }

        TitleFeedback feedback =
            titleFeedbackService.ToggleWatchlist(
                currentRecommendation);

        ShowFeedbackStatus(feedback.Watchlisted
            ? "Added to Watchlist."
            : "Removed from Watchlist.");

        RefreshFeedbackButtons();
    }

    private void OnWatchedClicked(object sender, EventArgs e)
    {
        if (currentRecommendation == null) return;

        titleFeedbackService.MarkWatched(currentRecommendation);

        ShowFeedbackStatus("Marked as watched this month.");

        RefreshFeedbackButtons();
    }

    private void OnNotNowClicked(object sender, EventArgs e)
    {
        if (currentRecommendation == null ||
            !FindRecommendationButton.IsEnabled)
        {
            return;
        }

        WatchTitle skippedTitle = currentRecommendation;

        // Return unwatched, non-disliked titles to the pool
        feedbackHistoryService.ReturnToRecommendationPool(
            skippedTitle);

        // Temporarily prevent the same title being picked again
        skipNextTitleKey =
            TitleFeedbackService.GetTitleKey(skippedTitle);

        currentRecommendation = null;

        FeedbackPanel.IsVisible = false;

        // Immediately find another recommendation
        OnPickClicked(
            FindRecommendationButton,
            EventArgs.Empty);
    }

    private async void OnLibraryClicked(
        object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(
            nameof(SavedTitlesPage));
    }

    private async void OnSettingsClicked(
        object sender, EventArgs e)
    {
        List<string> options = new()
        {
            "My Streaming Services",
            "Content Preferences",
            "My Taste Profile"
        };

#if DEBUG
        options.Add("Developer API");
#endif

        string? selected = await DisplayActionSheetAsync(
            "Settings",
            "Cancel",
            null,
            options.ToArray());

        switch (selected)
        {
            case "My Streaming Services":

                await Shell.Current.GoToAsync(
                    nameof(StreamingSettingsPage));

                break;

            case "Content Preferences":

                await Shell.Current.GoToAsync(
                    nameof(ContentSettingsPage));

                break;

            case "My Taste Profile":

                await Shell.Current.GoToAsync(
                    nameof(TasteProfilePage));

                break;

            case "Developer API":

                ApiTestPanel.IsVisible =
                    !ApiTestPanel.IsVisible;

                break;
        }
    }

    private async void OnRemoveCategoryClicked(
        object sender, EventArgs e)
    {
        string? category =
            ThemePicker.SelectedItem?.ToString();

        if (string.IsNullOrWhiteSpace(category) ||
            !categoryService.IsCustomCategory(category))
        {
            CategoryStatusLabel.Text =
                "Only custom categories can be removed.";

            CategoryStatusLabel.IsVisible = true;

            return;
        }

        bool confirmed = await DisplayAlertAsync(
            "Remove Category",
            $"Remove '{category}'?",
            "Remove",
            "Cancel");

        if (!confirmed)
        {
            return;
        }

        if (categoryService.RemoveCategory(category))
        {
            LoadCategories();

            CategoryStatusLabel.Text =
                "Category removed.";
        }
        else
        {
            CategoryStatusLabel.Text =
                "Unable to remove category.";
        }

        CategoryStatusLabel.IsVisible = true;
    }

    private async Task ShowContentAdvisoryAsync(
        WatchTitle title)
    {
        ContentAdvisoryLabel.IsVisible = true;

        ContentAdvisoryLabel.Text =
            "Checking content information...";

        try
        {
            ContentRatingsService ratingsService = new();

            StreamingPreferences streamingPreferences =
                new StreamingPreferencesService()
                    .GetPreferences();

            ContentPreferences contentPreferences =
                new ContentPreferencesService()
                    .GetPreferences();

            TitleContentInfo info =
                await ratingsService.GetContentInfoAsync(
                    title, streamingPreferences.Country);

            string rating = info.Ratings.Count > 0
                ? string.Join(", ", info.Ratings)
                : "Unknown";

            string language = "Unknown";

            if (!string.IsNullOrWhiteSpace(info.OriginalLanguage))
            {
                try
                {
                    language = System.Globalization.CultureInfo
                        .GetCultureInfo(info.OriginalLanguage)
                        .EnglishName;
                }
                catch (System.Globalization.CultureNotFoundException)
                {
                    language = info.OriginalLanguage;
                }
            }

            List<string> warnings = new();

            if (info.ReportedProfanity)
            {
                warnings.Add("Profanity");
            }

            if (info.ReportedSexualContent)
            {
                warnings.Add("Sexual content or nudity");
            }

            if (info.ReportedViolence)
            {
                warnings.Add("Violence");
            }

            string warningText = warnings.Count > 0
                ? string.Join(", ", warnings)
                : "No warnings reported";

            ContentFilterService filter = new();

            string filterStatus = "Content filters not enabled.";

            if (filter.RequiresCheck(
                contentPreferences, title.Type))
            {
                filterStatus = filter.IsAllowed(
                    title, info, contentPreferences)
                    ? "Matches current content filters."
                    : "Does not match current content filters.";
            }

            ContentAdvisoryLabel.Text =
                $"Age rating: {rating}\n" +
                $"Original language: {language}\n" +
                $"Advisory: {warningText}\n" +
                $"{filterStatus}\n" +
                "Content information may be incomplete.";
        }
        catch (Exception)
        {
            ContentAdvisoryLabel.Text =
                "Content information unavailable.";
        }
    }

    

    private void OnRecommendationScrolled(
        object sender, ScrolledEventArgs e)
    {
        UpdateScrollbar();
    }

    private void OnScrollbarSizeChanged(
        object sender, EventArgs e)
    {
        UpdateScrollbar();
    }

    private void UpdateScrollbar()
    {
        if (RecommendationScrollView == null ||
            ScrollTrack == null ||
            ScrollThumb == null)
        {
            return;
        }

        double viewport = RecommendationScrollView.Height;

        double content =
            RecommendationScrollView.ContentSize.Height;

        double trackHeight = ScrollTrack.Height;

        double maximumScroll = content - viewport;

        if (viewport <= 0 ||
            trackHeight <= 0 ||
            maximumScroll <= 0)
        {
            ScrollTrack.Opacity = 0;

            ScrollTrack.InputTransparent = true;

            return;
        }

        ScrollTrack.Opacity = 1;

        ScrollTrack.InputTransparent = false;

        double thumbHeight = Math.Min(
            trackHeight,
            Math.Max(28, trackHeight * viewport / content));

        ScrollThumb.HeightRequest = thumbHeight;

        double travel = trackHeight - thumbHeight;

        double progress = Math.Clamp(
            RecommendationScrollView.ScrollY / maximumScroll,
            0, 1);

        ScrollThumb.TranslationY = progress * travel;
    }

    private void OnScrollTrackHandlerChanged(
        object sender, EventArgs e)
    {
#if ANDROID
        if (ScrollTrack.Handler?.PlatformView
            is Android.Views.View nativeView)
        {
            nativeView.Clickable = true;

            nativeView.Touch -= OnNativeScrollbarTouch;

            nativeView.Touch += OnNativeScrollbarTouch;
        }
#endif
    }

    private void OnScrollTrackHandlerChanging(
        object sender, HandlerChangingEventArgs e)
    {
#if ANDROID
        if (e.OldHandler?.PlatformView
            is Android.Views.View nativeView)
        {
            nativeView.Touch -= OnNativeScrollbarTouch;
        }
#endif
    }

#if ANDROID
    private void OnNativeScrollbarTouch(
        object? sender,
        Android.Views.View.TouchEventArgs e)
    {
        if (sender is not Android.Views.View nativeView ||
            e.Event is not Android.Views.MotionEvent motion)
        {
            return;
        }

        e.Handled = true;

        if (motion.ActionMasked ==
            Android.Views.MotionEventActions.Down)
        {
            nativeView.Parent?
                .RequestDisallowInterceptTouchEvent(true);
        }

        if (motion.ActionMasked ==
                Android.Views.MotionEventActions.Up ||
            motion.ActionMasked ==
                Android.Views.MotionEventActions.Cancel)
        {
            nativeView.Parent?
                .RequestDisallowInterceptTouchEvent(false);

            return;
        }

        if (motion.ActionMasked !=
                Android.Views.MotionEventActions.Down &&
            motion.ActionMasked !=
                Android.Views.MotionEventActions.Move)
        {
            return;
        }

        double maximumScroll =
            RecommendationScrollView.ContentSize.Height -
            RecommendationScrollView.Height;

        double thumbHeight = ScrollThumb.HeightRequest;

        double travel = ScrollTrack.Height - thumbHeight;

        if (maximumScroll <= 0 || travel <= 0)
        {
            return;
        }

        float density = nativeView.Resources?
            .DisplayMetrics?.Density ?? 1f;

        double fingerPosition = motion.GetY() / density;

        double progress = Math.Clamp(
            (fingerPosition - thumbHeight / 2) / travel,
            0, 1);

        double target = progress * maximumScroll;

        if (RecommendationScrollView.Handler?.PlatformView
            is Android.Views.View nativeScroll)
        {
            nativeScroll.ScrollTo(
                0, (int)Math.Round(target * density));
        }
    }
#endif

    private void DisplayRecommendation(WatchTitle recommendation)
    {
        RecommendationTitle.Text = recommendation.Title;
        ContentAdvisoryLabel.IsVisible = false;

        RecommendationPoster.Source = null;
        RecommendationPoster.IsVisible = false;

        if (!string.IsNullOrWhiteSpace(recommendation.PosterPath))
        {
            string posterUrl =
                "https://image.tmdb.org/t/p/w500/" +
                recommendation.PosterPath.TrimStart('/');

            RecommendationPoster.Source =
                ImageSource.FromUri(new Uri(posterUrl));

            RecommendationPoster.IsVisible = true;
        }

        string mediaType =
            recommendation.Type == MediaType.Movie
            ? "Movie"
            : "TV show";

        string year =
            recommendation.ReleaseDate?.Year.ToString()
            ?? "Unknown";

        RecommendationDetails.Text =
            $"{mediaType} | {year} | " +
            $"Rating: {recommendation.Rating:F1}/10";

        RecommendationLabel.Text =
            recommendation.Overview;
    }

    // Open the details page for the current recommendation
    private async void OnRecommendationDetailsTapped(
        object? sender, TappedEventArgs e)
    {
        if (currentRecommendation == null)
        {
            return;
        }

        await Navigation.PushAsync(
            new TitleDetailsPage(currentRecommendation));

        RefreshFeedbackButtons();
    }

    // Restore previously selected filters
    private void RestoreFilterPreferences()
    {
        var preferences = Microsoft.Maui.Storage.Preferences.Default;

        string contentType = preferences.Get(
            "last_content_type", "Surprise me");

        string genre = preferences.Get(
            "last_genre", "Any genre");

        string theme = preferences.Get(
            "last_theme", "Any theme");

        int contentIndex = ContentTypePicker.Items.IndexOf(contentType);

        ContentTypePicker.SelectedIndex =
            contentIndex >= 0 ? contentIndex : 0;

        int genreIndex = GenrePicker.Items.IndexOf(genre);

        GenrePicker.SelectedIndex =
            genreIndex >= 0 ? genreIndex : 0;

        LoadCategories(theme);
    }

    // Save filters whenever a selection changes
    private void OnFilterSelectionChanged(
        object? sender, EventArgs e)
    {
        var preferences = Microsoft.Maui.Storage.Preferences.Default;

        if (ContentTypePicker.SelectedItem is string contentType)
        {
            preferences.Set("last_content_type", contentType);
        }

        if (GenrePicker.SelectedItem is string genre)
        {
            preferences.Set("last_genre", genre);
        }

        if (ThemePicker.SelectedItem is string theme)
        {
            preferences.Set("last_theme", theme);
        }
    }

    // Keep the visible theme button synchronized
    private void RefreshThemeSelector()
    {
        ContentTypeSelectButton.Text =
            ContentTypePicker.SelectedItem?.ToString()
            ?? "Surprise me";

        GenreSelectButton.Text =
            GenrePicker.SelectedItem?.ToString()
            ?? "Any genre";

        ThemeSelectButton.Text =
            ThemePicker.SelectedItem?.ToString()
            ?? "Any theme";
    }

    // Open a searchable Android theme list
    private void OnContentTypeSelectionClicked(
        object? sender, EventArgs e)
    {
        ShowFilterSelector(
            ContentTypePicker, "Choose content type");
    }

    private void OnGenreSelectionClicked(
        object? sender, EventArgs e)
    {
        ShowFilterSelector(
            GenrePicker, "Choose a genre");
    }

    private void OnThemeSelectionClicked(
        object? sender, EventArgs e)
    {
        ShowFilterSelector(
            ThemePicker, "Choose a theme");
    }

    private void ShowFilterSelector(
        Picker picker, string heading)
    {
#if ANDROID
        var activity =
            Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;

        if (activity == null)
        {
            return;
        }

        List<string> allThemes =
            picker.Items.ToList();

        List<string> matchingThemes =
            allThemes.ToList();

        var layout = new Android.Widget.LinearLayout(activity)
        {
            Orientation = Android.Widget.Orientation.Vertical
        };

        float density =
            activity.Resources?.DisplayMetrics?.Density ?? 1f;

        int padding = (int)(16 * density);

        layout.SetPadding(padding, padding, padding, padding);

        layout.FocusableInTouchMode = true;

        var search = new Android.Widget.EditText(activity)
        {
            Hint = "Search..."
        };

        search.SetSingleLine(true);

        layout.AddView(search);

        var list = new Android.Widget.ListView(activity)
        {
            FastScrollEnabled = true,
            FastScrollAlwaysVisible = true
        };

        int screenHeight =
            activity.Resources?.DisplayMetrics?.HeightPixels
            ?? 1000;

        int listHeight = Math.Min((int)(screenHeight * 0.5), (int)(Math.Max(1, allThemes.Count) * 56 * density));

        layout.AddView(
            list,
            new Android.Widget.LinearLayout.LayoutParams(
                -1, listHeight));

        void ReloadThemes()
        {
            string query =
                search.Text?.Trim() ?? "";

            matchingThemes = allThemes
                .Where(theme => theme.Contains(
                    query,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();

            list.Adapter =
                new Android.Widget.ArrayAdapter<string>(
                    activity,
                    Android.Resource.Layout.SimpleListItem1,
                    matchingThemes.ToArray());

            list.SetSelection(0);
        }

        ReloadThemes();

        search.TextChanged += (_, _) => ReloadThemes();

        var builder =
            new Android.App.AlertDialog.Builder(activity);

        builder.SetTitle(heading);

        builder.SetView(layout);

        builder.SetNegativeButton(
            "Cancel", (_, _) => { });

        var dialog = builder.Create();

        list.ItemClick += (_, args) =>
        {
            if (args.Position < 0 ||
                args.Position >= matchingThemes.Count)
            {
                return;
            }

            string theme =
                matchingThemes[args.Position];

            int index =
                picker.Items.IndexOf(theme);

            if (index >= 0)
            {
                picker.SelectedIndex = index;
            }

            dialog.Dismiss();
        };

        layout.RequestFocus();

        dialog.Show();
#endif
    }
}























