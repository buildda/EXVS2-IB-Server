namespace WebUIInfinite.Shared.Dto.History;

/// <summary>
/// 对战记录按日汇总（对战记录页第一层列表）。
/// </summary>
public class BattleHistoryDailySummaryDto
{
    /// <summary>本地日期，格式 yyyy-MM-dd。</summary>
    public string Date { get; set; } = string.Empty;

    public uint BattleCount { get; set; } = 0;
    public uint WinCount { get; set; } = 0;
    public uint LoseCount { get; set; } = 0;
    public double WinRate { get; set; } = 0;
}
