namespace WebUIInfinite.Shared.Dto.Rank;

/// <summary>
/// 每周店内得分排行榜（每周一刷新，统计当周所有机体得分之和）。
/// </summary>
public class WeeklyScoreRankDto
{
    public uint Rank { get; set; } = 0;
    public string UserName { get; set; } = string.Empty;
    public uint PlayerLevelId { get; set; } = 0;
    public uint BadgeId { get; set; } = 0;
    public uint WeeklyScore { get; set; } = 0;
    public uint TotalBattleCount { get; set; } = 0;
    public uint TotalWinCount { get; set; } = 0;
    public uint TotalLoseCount { get; set; } = 0;
    public double WinRate { get; set; } = 0;
}
