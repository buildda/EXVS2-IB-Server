namespace WebUIInfinite.Shared.Dto.Statistics;

/// <summary>
/// 单个对战模式的战绩（场内/排位、单人/组队）。
/// </summary>
public class BattleStatisticsDto
{
    public uint BattleCount { get; set; } = 0;
    public uint WinCount { get; set; } = 0;
    public uint LoseCount { get; set; } = 0;
    public double WinRate { get; set; } = 0;
}

/// <summary>
/// 单台机体的战绩与熟练度。
/// </summary>
public class MobileSuitStatisticsDto
{
    public uint MstMobileSuitId { get; set; } = 0;
    public uint BattleCount { get; set; } = 0;
    public uint WinCount { get; set; } = 0;
    public uint LoseCount { get; set; } = 0;
    public double WinRate { get; set; } = 0;

    /// <summary>机体使用次数，对应游戏内的熟练度点数。</summary>
    public uint MasteryPoint { get; set; } = 0;

    /// <summary>总伤害（exvs2ob_ms_pvp_stat.TotalGivenDamage）。</summary>
    public uint TotalGivenDamage { get; set; } = 0;

    /// <summary>总受伤（该机体战斗记录 TakenDamage 之和）。</summary>
    public uint TotalTakenDamage { get; set; } = 0;

    /// <summary>场均伤害 = 总伤害 / 场数。</summary>
    public double AverageDamage { get; set; } = 0;

    /// <summary>击破数（TotalEnemyDefeatedCount）。</summary>
    public uint KillCount { get; set; } = 0;

    /// <summary>场均击破 = 击破数 / 场数。</summary>
    public double KillsPerBattle { get; set; } = 0;

    /// <summary>无伤场次（TotalNoDamageBattleCount）。</summary>
    public uint NoDamageBattleCount { get; set; } = 0;

    /// <summary>总觉醒次数（战斗记录 BurstCount 之和）。</summary>
    public uint BurstCount { get; set; } = 0;

    /// <summary>EX 觉醒伤害（TotalExBurstDamage）。</summary>
    public uint ExBurstDamage { get; set; } = 0;

    /// <summary>过热次数（战斗记录 OverheatCount 之和）。</summary>
    public uint OverheatCount { get; set; } = 0;

    /// <summary>最后游玩时间（unix 秒，0 = 无记录）。</summary>
    public ulong LastPlayedAt { get; set; } = 0;

    /// <summary>该机体对战场数在所有玩家中的排名（1 = 第一）。0 = 未知。</summary>
    public uint BattleCountRank { get; set; } = 0;

    /// <summary>机体使用率（自己的该机体场数 / 自己的总场数，百分比）。</summary>
    public double UsageRate { get; set; } = 0;

    /// <summary>场均受伤 = 总受伤 / 场数。</summary>
    public double AverageDamageTaken { get; set; } = 0;

    /// <summary>被击坠数。</summary>
    public uint DefeatedCount { get; set; } = 0;

    /// <summary>总得分（战斗记录 Score 之和）。</summary>
    public uint TotalScore { get; set; } = 0;

    // Burst counts per burst type.
    public uint FightingBurstCount { get; set; } = 0;
    public uint ShootingBurstCount { get; set; } = 0;
    public uint ExtendBurstCount { get; set; } = 0;

    // Rank among all players for this mobile suit.
    public uint UsageRateRank { get; set; } = 0;
    public uint WinCountRank { get; set; } = 0;
    public uint WinRateRank { get; set; } = 0;
}

/// <summary>
/// 玩家整体数据统计（exvs2ob_player_battle_statistic + 战斗记录汇总）。
/// </summary>
public class OverallStatisticsDto
{
    public uint BattleCount { get; set; } = 0;
    public uint TotalGivenDamage { get; set; } = 0;
    public uint TotalTakenDamage { get; set; } = 0;
    public double AverageDamage { get; set; } = 0;
    public uint KillCount { get; set; } = 0;
    public uint NoDamageBattleCount { get; set; } = 0;
    public uint BurstCount { get; set; } = 0;
    public uint ExBurstDamage { get; set; } = 0;
    public uint OverheatCount { get; set; } = 0;
    public uint ClassTenConsecutiveWinCount { get; set; } = 0;

    /// <summary>场均受伤。</summary>
    public double AverageDamageTaken { get; set; } = 0;

    /// <summary>被击坠数。</summary>
    public uint DefeatedCount { get; set; } = 0;

    /// <summary>总得分（战斗记录 Score 之和）。</summary>
    public uint TotalScore { get; set; } = 0;
}

/// <summary>
/// 按觉醒种类统计的对战场次与胜率（exvs2ob_player_burst_statistic）。
/// </summary>
public class BurstStatisticsDto
{
    public uint BurstType { get; set; } = 0;
    public uint Cost { get; set; } = 0;
    public uint BattleCount { get; set; } = 0;
    public uint WinCount { get; set; } = 0;
    public double WinRate { get; set; } = 0;
}

/// <summary>
/// 单场战斗的简要记录（用于觉醒种类×Cost 汇总）。
/// </summary>
public class BattleRecordDto
{
    public uint BurstType { get; set; } = 0;
    public uint MstMobileSuitId { get; set; } = 0;
    public bool IsWin { get; set; } = false;
}

/// <summary>
/// 最近对战的一行。
/// </summary>
public class RecentBattleDto
{
    public int BattleHistoryId { get; set; } = 0;
    public ulong PlayedAt { get; set; } = 0;
    public string BattleMode { get; set; } = string.Empty;
    public uint MstMobileSuitId { get; set; } = 0;
    public bool IsWin { get; set; } = false;
    public uint GivenDamage { get; set; } = 0;
    public uint Score { get; set; } = 0;
    public uint TakenDamage { get; set; } = 0;
    public uint ElapsedSeconds { get; set; } = 0;
}

/// <summary>
/// 卡片管理页（修改卡信息 / 显示玩家资料）底部展示的玩家战绩汇总。
/// </summary>
public class PlayerStatisticsDto
{
    /// <summary>店内单人对战</summary>
    public BattleStatisticsDto OfflineSolo { get; set; } = new();

    /// <summary>店内组队对战</summary>
    public BattleStatisticsDto OfflineTeam { get; set; } = new();

    /// <summary>排位单人对战</summary>
    public BattleStatisticsDto ClassSolo { get; set; } = new();

    /// <summary>排位组队对战</summary>
    public BattleStatisticsDto ClassTeam { get; set; } = new();

    /// <summary>今日单人（按战斗记录当天的场次/胜场/胜率）</summary>
    public BattleStatisticsDto TodaySolo { get; set; } = new();

    /// <summary>今日组队</summary>
    public BattleStatisticsDto TodayTeam { get; set; } = new();

    /// <summary>今日总计</summary>
    public BattleStatisticsDto TodayTotal { get; set; } = new();

    public BattleStatisticsDto TodayRankSolo { get; set; } = new();
    public BattleStatisticsDto TodayRankTeam { get; set; } = new();
    public BattleStatisticsDto TodayRankTotal { get; set; } = new();

    /// <summary>整体数据统计</summary>
    public OverallStatisticsDto Overall { get; set; } = new();

    /// <summary>觉醒种类统计</summary>
    public List<BurstStatisticsDto> Bursts { get; set; } = new();

    /// <summary>战斗记录（按觉醒种类 × Cost 汇总）</summary>
    public List<BattleRecordDto> BattleRecords { get; set; } = new();

    /// <summary>最近对战（最新 10 场）</summary>
    public List<RecentBattleDto> RecentBattles { get; set; } = new();

    /// <summary>使用过的机体（按对战场数降序）。</summary>
    public List<MobileSuitStatisticsDto> MobileSuits { get; set; } = new();
}
