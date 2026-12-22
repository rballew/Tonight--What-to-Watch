using System.Text.Json;
using Microsoft.Maui.Storage;

namespace Tonight.Services;

public class CategoryService
{
    private const string StorageKey = "custom_categories";

    private readonly List<string> defaultCategories = new()
    {
        "Any theme",
        "Christmas",
        "Halloween",
        "Valentine's Day",
        "Thanksgiving",
        "Star Wars",
        "Star Trek",
        "Harry Potter",
        "Marvel",
        "DC",
        "Adam Sandler",
        "Happy Madison Productions",
        "Time Travel",
        "Space Exploration",
        "Cult Classics",
        "Based on True Stories",
        "Christian Faith",
        "Biblical Stories",
        "Family Movie Night",
        "Medieval",
        "Renaissance",
        "Tudor Era",
        "Georgian Era",
        "Regency Era",
        "Victorian Era",
        "Gilded Age",
        "Edwardian Era",
        "Belle Époque",
        "Roaring Twenties",
        "Great Depression",
        "Period Drama",
        "1920s",
        "1930s",
        "1940s",
        "1950s",
        "1960s",
        "1970s",
        "1980s",
        "1990s",
        "2000s",
        "2010s",
        "2020s"
    };

    private List<string> LoadCustomCategories()
    {
        string json = Preferences.Default.Get(
            StorageKey, "[]");

        return JsonSerializer.Deserialize<List<string>>(json)
            ?? new List<string>();
    }

    private void SaveCustomCategories(List<string> categories)
    {
        string json = JsonSerializer.Serialize(categories);

        Preferences.Default.Set(StorageKey, json);
    }

    // Alphabetize all themes, keeping Any theme first
    public List<string> GetCategories()
    {
        List<string> categories = defaultCategories
            .Concat(LoadCustomCategories())
            .Where(category => !string.IsNullOrWhiteSpace(category))
            .Where(category => !string.Equals(
                category, "Any theme",
                StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(category => category,
                StringComparer.OrdinalIgnoreCase)
            .ToList();

        categories.Insert(0, "Any theme");

        return categories;
    }

    public List<string> GetCustomCategories()
    {
        return LoadCustomCategories()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(category => category,
                StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public bool IsCustomCategory(string category)
    {
        return !defaultCategories.Contains(
                   category, StringComparer.OrdinalIgnoreCase)
            && LoadCustomCategories().Contains(
                   category, StringComparer.OrdinalIgnoreCase);
    }

    public bool AddCategory(string? category)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return false;
        }

        category = category.Trim();

        if (category.Length > 60 ||
            GetCategories().Contains(
                category, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        List<string> customCategories =
            LoadCustomCategories();

        customCategories.Add(category);

        SaveCustomCategories(customCategories);

        return true;
    }

    public bool RemoveCategory(string? category)
    {
        if (string.IsNullOrWhiteSpace(category) ||
            !IsCustomCategory(category))
        {
            return false;
        }

        List<string> customCategories =
            LoadCustomCategories();

        customCategories.RemoveAll(
            item => string.Equals(
                item, category,
                StringComparison.OrdinalIgnoreCase));

        SaveCustomCategories(customCategories);

        return true;
    }
}
