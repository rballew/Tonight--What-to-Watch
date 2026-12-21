using Tonight.Models;

namespace Tonight.Data;

public static class SampleCatalog
{
    public static List<WatchTitle> GetTitles()
    {
        return new List<WatchTitle>
        {
            new WatchTitle
            {
                Id = -1,
                Title = "Christmas at Pinewood",
                Type = MediaType.Movie,
                ReleaseDate = DateTime.Today.AddDays(-10),
                Rating = 7.5,
                Runtime = 105,
                Genres = new() { "Comedy", "Romance" },
                Themes = new() { "Christmas" },
                Overview = "An unexpected journey home for Christmas."
            },

            new WatchTitle
            {
                Id = -2,
                Title = "Beyond the Stars",
                Type = MediaType.Movie,
                ReleaseDate = DateTime.Today.AddDays(-20),
                Rating = 8.2,
                Runtime = 125,
                Genres = new() { "Science Fiction", "Adventure" },
                Themes = new() { "Space Exploration" },
                Overview = "Explorers discover an unknown civilization."
            },

            new WatchTitle
            {
                Id = -3,
                Title = "The Hollow House",
                Type = MediaType.Movie,
                ReleaseDate = DateTime.Today.AddDays(-60),
                Rating = 7.1,
                Runtime = 98,
                Genres = new() { "Horror", "Mystery" },
                Themes = new() { "Halloween" },
                Overview = "A mysterious house hides a forgotten secret."
            },

            new WatchTitle
            {
                Id = -4,
                Title = "Midnight in London",
                Type = MediaType.TvShow,
                ReleaseDate = DateTime.Today.AddDays(-15),
                Rating = 8.5,
                Runtime = 45,
                Genres = new() { "Crime", "Mystery", "Drama" },
                Themes = new() { "British Mysteries" },
                Overview = "A detective investigates unusual crimes."
            },

            new WatchTitle
            {
                Id = -5,
                Title = "Tomorrow Yesterday",
                Type = MediaType.TvShow,
                ReleaseDate = DateTime.Today.AddDays(-120),
                Rating = 7.8,
                Runtime = 50,
                Genres = new() { "Science Fiction", "Mystery" },
                Themes = new() { "Time Travel" },
                Overview = "A scientist discovers a way to alter time."
            },

            new WatchTitle
            {
                Id = -6,
                Title = "The Winter Train",
                Type = MediaType.Movie,
                ReleaseDate = DateTime.Today.AddYears(-5),
                Rating = 8.0,
                Runtime = 110,
                Genres = new() { "Adventure", "Family" },
                Themes = new() { "Christmas" },
                Overview = "A magical train travels through a snowy world."
            },

            new WatchTitle
            {
                Id = -7,
                Title = "Letters to February",
                Type = MediaType.Movie,
                ReleaseDate = DateTime.Today.AddDays(-80),
                Rating = 7.2,
                Runtime = 100,
                Genres = new() { "Romance", "Drama" },
                Themes = new() { "Valentine's Day" },
                Overview = "Two strangers connect through handwritten letters."
            },

            new WatchTitle
            {
                Id = -8,
                Title = "The Forgotten Galaxy",
                Type = MediaType.Movie,
                ReleaseDate = DateTime.Today.AddDays(30),
                Rating = 0,
                Runtime = 120,
                Genres = new() { "Science Fiction", "Adventure" },
                Themes = new() { "Space Exploration" },
                Overview = "An upcoming journey into deep space."
            }
        };
    }
}