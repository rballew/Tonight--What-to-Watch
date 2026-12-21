using Tonight.Data;
using Tonight.Models;
using Tonight.Services;

namespace Tonight;

public partial class MainPage : ContentPage
{
    private readonly CategoryService categoryService = new();

    private readonly RecommendationService recommendationService = new();

    private readonly List<WatchTitle> titles =
        SampleCatalog.GetTitles();

    public MainPage()
    {
        InitializeComponent();

        LoadCategories();
    }

    // Load default and custom categories
    private void LoadCategories(
        string selectedCategory = "Any theme")
    {
        List<string> categories =
            categoryService.GetCategories();

        ThemePicker.ItemsSource = categories;

        int index = categories.FindIndex(
            category => string.Equals(
                category,
                selectedCategory,
                StringComparison.OrdinalIgnoreCase));

        ThemePicker.SelectedIndex = index >= 0 ? index : 0;
    }

    // Allow users to create their own categories
    private async void OnAddCategoryClicked(
        object sender, EventArgs e)
    {
        string? category = await DisplayPromptAsync(
            "Add Category",
            "Enter a theme, actor, franchise or subject.",
            accept: "Add",
            cancel: "Cancel",
            placeholder: "Example: British Mysteries",
            maxLength: 60);

        if (string.IsNullOrWhiteSpace(category))
        {
            return;
        }

        if (categoryService.AddCategory(category))
        {
            LoadCategories(category.Trim());

            CategoryStatusLabel.Text = "Category saved.";
        }
        else
        {
            CategoryStatusLabel.Text =
                "Category already exists or is invalid.";
        }

        CategoryStatusLabel.IsVisible = true;
    }

    // Generate a recommendation
    private void OnPickClicked(object sender, EventArgs e)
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

        WatchTitle? recommendation =
            recommendationService.GetRecommendation(
                titles,
                contentType,
                genre,
                theme);

        // Handle an empty result
        if (recommendation == null)
        {
            RecommendationTitle.Text =
                "No matching titles";

            RecommendationDetails.Text = string.Empty;

            RecommendationLabel.Text =
                "No eligible titles remain for these " +
                "preferences. Try another genre or category.";

            return;
        }

        // Display the recommended title
        RecommendationTitle.Text = recommendation.Title;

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
}