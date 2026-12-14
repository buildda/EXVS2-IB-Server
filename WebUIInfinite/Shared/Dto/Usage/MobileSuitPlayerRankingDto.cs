namespace WebUIInfinite.Shared.Dto.Usage;

/// <summary>
/// 某台机体的玩家排名（场数 / 使用率），用于「机体使用率」页面的下钻。
/// </summary>
public class MobileSuitPlayerRankingDto
{
    public uint Rank { get; set; } = 0;
    public string UserName { get; set; } = string.Empty;
    public uint PlayerLevelId { get; set; } = 0;
    public uint BadgeId { get; set; } = 0;
    public uint TotalBattleCount { get; set; } = 0;
    public uint TotalWinCount { get; set; } = 0;
    public uint TotalLoseCount { get; set; } = 0;
    public double WinRate { get; set; } = 0;

    /// <summary>该玩家在这台机体上的场数 / 该玩家总场数。</summary>
    public double UsageRate { get; set; } = 0;
}
