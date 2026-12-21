using System.Text.Json;
using Microsoft.Maui.Storage;

namespace Tonight.Services;

public class CategoryService
{
    private const string StorageKey = "custom_categories";

    // Categories included with Tonight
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
        "Time Travel",
        "Space Exploration",
        "Cult Classics",
        "Based on True Stories",
        "1980s",
        "1990s",
        "2000s"
    };

    // Load custom categories from the device
    private List<string> LoadCustomCategories()
    {
        string json = Preferences.Default.Get(StorageKey, "[]");

        return JsonSerializer.Deserialize<List<string>>(json)
            ?? new List<string>();
    }

    // Save custom categories to the device
    private void SaveCustomCategories(List<string> categories)
    {
        string json = JsonSerializer.Serialize(categories);

        Preferences.Default.Set(StorageKey, json);
    }

    // Retrieve all available categories
    public List<string> GetCategories()
    {
        return defaultCategories
            .Concat(LoadCustomCategories())
            .ToList();
    }

    // Create a custom category
    public bool AddCategory(string? category)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return false;
        }

        category = category.Trim();

        if (category.Length > 60)
        {
            return false;
        }

        // Prevent duplicates
        if (GetCategories().Contains(
            category, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        List<string> customCategories = LoadCustomCategories();

        customCategories.Add(category);

        SaveCustomCategories(customCategories);

        return true;
    }
}