namespace JF91.Stupify.App.Core.DTOs.Track;

public class TrackDto
{
    public int Id { get; set; }

    public string FilePath { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string Hash { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string Artist { get; set; } = string.Empty;
    public string Album { get; set; } = string.Empty;

    public int TrackNumber { get; set; }
    public int DiscNumber { get; set; }

    public int DurationSeconds { get; set; }
    public int BitrateKbps { get; set; }
    public int SampleRateHz { get; set; }
    public int Channels { get; set; }

    public int Year { get; set; }
    public string Genre { get; set; } = string.Empty;

    public DateTime DateAdded { get; set; }
}