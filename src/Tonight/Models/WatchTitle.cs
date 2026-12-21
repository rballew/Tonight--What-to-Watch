namespace Tonight.Models;

public enum MediaType
{
    Movie,
    TvShow
}

public class WatchTitle
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Overview { get; set; } = string.Empty;

    public MediaType Type { get; set; }

    public DateTime? ReleaseDate { get; set; }

    public double Rating { get; set; }

    public int? Runtime { get; set; }

    public string? PosterPath { get; set; }

    public List<string> Genres { get; set; } = new();

    public List<string> Themes { get; set; } = new();

    public List<string> StreamingServices { get; set; } = new();
}