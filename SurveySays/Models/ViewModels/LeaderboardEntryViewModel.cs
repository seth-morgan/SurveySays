namespace SurveySays.Models.ViewModels;

public class LeaderboardEntryViewModel
{
    public int Rank { get; set; }
    public string PlayerId { get; set; } = string.Empty;
    public string PlayerName { get; set; } = string.Empty;
    public int TotalScore { get; set; }
    public int GamesPlayed { get; set; }
    public DateTime LastPlayedUtc { get; set; }
}