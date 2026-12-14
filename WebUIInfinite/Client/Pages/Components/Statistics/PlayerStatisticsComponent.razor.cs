using MudBlazor;
using System.Globalization;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using WebUIInfinite.Client.Services.Mastery;
using WebUIInfinite.Client.Services.MS;
using WebUIInfinite.Client.Services.Name;
using WebUIInfinite.Shared.Dto.Common;
using WebUIInfinite.Shared.Dto.Enum;
using WebUIInfinite.Shared.Dto.Statistics;
using WebUIInfinite.Shared.Resources;

namespace WebUIInfinite.Client.Pages.Components.Statistics;

/// <summary>
/// 卡片页底部的玩家战绩面板：四种对战模式、整体数据统计、觉醒种类（按 Cost）统计、
/// 各机体战绩，以及最近对战。
/// </summary>
public partial class PlayerStatisticsComponent
{
    private static readonly uint[] BurstCosts = { 3000, 2500, 2000, 1500 };

    private static readonly BurstType[] BurstOrder =
        { BurstType.Fighting, BurstType.Extend, BurstType.Shooting };

    [Parameter]
    public string AccessCode { get; set; } = string.Empty;

    [Parameter]
    public string ChipId { get; set; } = string.Empty;

    [Inject]
    private HttpClient Http { get; set; } = null!;

    [Inject]
    private IMobileSuitDataService MobileSuitDataService { get; set; } = null!;

    [Inject]
    private IFamiliarityDataService FamiliarityDataService { get; set; } = null!;

    [Inject]
    private IDialogService DialogService { get; set; } = null!;

    [Inject]
    private INameService NameService { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = null!;

    private void OnMobileSuitRowClick(TableRowClickEventArgs<MobileSuitStatisticsRow> args)
    {
        if (args.Item is null || args.Item.MstMobileSuitId == 0)
        {
            return;
        }

        NavigationManager.NavigateTo($"/Cards/ViewDetail/{ChipId}?msId={args.Item.MstMobileSuitId}");
    }

    private void OnRecentBattleRowClick(TableRowClickEventArgs<RecentBattleRow> args)
    {
        if (args.Item is null || args.Item.BattleHistoryId == 0)
        {
            return;
        }

        NavigationManager.NavigateTo($"/Cards/ViewDetail/{ChipId}?battleId={args.Item.BattleHistoryId}");
    }

    private bool _loading;
    private string? _errorMessage;
    private PlayerStatisticsDto? _statistics;

    private readonly List<ModeStatisticsRow> _modeRows = new();
    private readonly List<BurstStatisticsRow> _burstRows = new();
    private readonly List<CostStatisticsRow> _costRows = new();
    private readonly List<MobileSuitStatisticsRow> _mobileSuitRows = new();

    private readonly List<RecentBattleRow> _recentBattleRows = new();

    private readonly int[] _pageSizeOptions = { 10, 25, 50, 100 };
    private readonly int[] _mobileSuitPageSizeOptions = { 5, 10, 25, 50, 100 };
    private readonly int[] _recentBattlePageSizeOptions = { 5, 10, 25, 50, 100 };

    private string _loadedKey = string.Empty;

    protected override async Task OnParametersSetAsync()
    {
        if (string.IsNullOrWhiteSpace(AccessCode) || string.IsNullOrWhiteSpace(ChipId))
        {
            return;
        }

        var key = $"{AccessCode}|{ChipId}";
        if (key == _loadedKey)
        {
            return;
        }

        _loadedKey = key;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        _errorMessage = null;
        _statistics = null;
        _modeRows.Clear();
        _burstRows.Clear();
        _costRows.Clear();
        _mobileSuitRows.Clear();
        _recentBattleRows.Clear();

        try
        {
            var statistics = await Http.GetFromJsonAsync<PlayerStatisticsDto>(
                $"/ui/card/statistics/{AccessCode}/{ChipId}");

            if (statistics is null)
            {
                _errorMessage = Localizer["player_stats_load_failed"];
                return;
            }

            _statistics = statistics;

            _modeRows.Add(new ModeStatisticsRow("player_stats_offline_solo", statistics.OfflineSolo));
            _modeRows.Add(new ModeStatisticsRow("player_stats_offline_team", statistics.OfflineTeam));
            _modeRows.Add(new ModeStatisticsRow("player_stats_class_solo", statistics.ClassSolo));
            _modeRows.Add(new ModeStatisticsRow("player_stats_class_team", statistics.ClassTeam));
            _modeRows.Add(new ModeStatisticsRow("stats_today_solo", statistics.TodaySolo));
            _modeRows.Add(new ModeStatisticsRow("stats_today_team", statistics.TodayTeam));
            _modeRows.Add(new ModeStatisticsRow("stats_today_total", statistics.TodayTotal));
            _modeRows.Add(new ModeStatisticsRow("stats_today_rank_solo", statistics.TodayRankSolo));
            _modeRows.Add(new ModeStatisticsRow("stats_today_rank_team", statistics.TodayRankTeam));
            _modeRows.Add(new ModeStatisticsRow("stats_today_rank_total", statistics.TodayRankTotal));

            BuildBurstRows(statistics);
            BuildMobileSuitRows(statistics);
            ApplyOwnRanks();
            BuildRecentBattleRows(statistics);
        }
        catch (Exception)
        {
            _errorMessage = Localizer["player_stats_load_failed"];
        }
        finally
        {
            _loading = false;
        }
    }

    private void BuildBurstRows(PlayerStatisticsDto statistics)
    {
        // 觉醒种类：优先用 exvs2ob_player_burst_statistic，缺数据时退回战斗记录聚合。
        foreach (var burst in statistics.Bursts)
        {
            _burstRows.Add(new BurstStatisticsRow(
                GetBurstTypeName(burst.BurstType), burst.BattleCount, burst.WinRate));
        }

        if (_burstRows.Count == 0 && statistics.BattleRecords.Count > 0)
        {
            foreach (var group in statistics.BattleRecords.GroupBy(record => record.BurstType).OrderBy(group => group.Key))
            {
                var battleCount = (uint) group.Count();
                var winCount = (uint) group.Count(record => record.IsWin);
                _burstRows.Add(new BurstStatisticsRow(
                    GetBurstTypeName(group.Key), battleCount, CalculateWinRate(battleCount, winCount)));
            }
        }

        BuildCostRows(statistics);
    }

    private void BuildCostRows(PlayerStatisticsDto statistics)
    {
        if (statistics.BattleRecords.Count == 0)
        {
            return;
        }

        var costByMobileSuit = statistics.BattleRecords
            .Select(record => record.MstMobileSuitId)
            .Distinct()
            .ToDictionary(id => id, id => MobileSuitDataService.GetMobileSuitById(id)?.Cost ?? 0u);

        foreach (var cost in BurstCosts)
        {
            var records = statistics.BattleRecords
                .Where(record => costByMobileSuit.GetValueOrDefault(record.MstMobileSuitId) == cost)
                .ToList();

            if (records.Count == 0)
            {
                continue;
            }

            var battleCount = (uint) records.Count;
            var winCount = (uint) records.Count(record => record.IsWin);

            _costRows.Add(new CostStatisticsRow(cost, battleCount, CalculateWinRate(battleCount, winCount)));
        }
    }

    private static string GetBurstTypeName(uint burstType)
    {
        return Enum.IsDefined(typeof(BurstType), burstType)
            ? ((BurstType) burstType).ToString()
            : burstType.ToString(CultureInfo.InvariantCulture);
    }

    private void BuildMobileSuitRows(PlayerStatisticsDto statistics)
    {
        foreach (var mobileSuitStatistics in statistics.MobileSuits)
        {
            var mobileSuit = MobileSuitDataService.GetMobileSuitById(mobileSuitStatistics.MstMobileSuitId);
            if (mobileSuit is null)
            {
                continue;
            }

            _mobileSuitRows.Add(new MobileSuitStatisticsRow
            {
                MstMobileSuitId = mobileSuitStatistics.MstMobileSuitId,
                Name = NameService.GetLocalizedName(mobileSuit) ?? mobileSuitStatistics.MstMobileSuitId.ToString(),
                Cost = mobileSuit.Cost,
                BattleCount = mobileSuitStatistics.BattleCount,
                WinCount = mobileSuitStatistics.WinCount,
                LoseCount = mobileSuitStatistics.LoseCount,
                WinRate = mobileSuitStatistics.WinRate,
                Mastery = FamiliarityDataService.ResolveMsFamiliarity(mobileSuitStatistics.MasteryPoint),
                TotalGivenDamage = mobileSuitStatistics.TotalGivenDamage,
                TotalTakenDamage = mobileSuitStatistics.TotalTakenDamage,
                AverageDamage = mobileSuitStatistics.AverageDamage,
                AverageDamageTaken = mobileSuitStatistics.AverageDamageTaken,
                KillCount = mobileSuitStatistics.KillCount,
                DefeatedCount = mobileSuitStatistics.DefeatedCount,
                KillsPerBattle = mobileSuitStatistics.KillsPerBattle,
                NoDamageBattleCount = mobileSuitStatistics.NoDamageBattleCount,
                BurstCount = mobileSuitStatistics.BurstCount,
                ExBurstDamage = mobileSuitStatistics.ExBurstDamage,
                OverheatCount = mobileSuitStatistics.OverheatCount,
                TotalScore = mobileSuitStatistics.TotalScore,
                FightingBurstCount = mobileSuitStatistics.FightingBurstCount,
                ShootingBurstCount = mobileSuitStatistics.ShootingBurstCount,
                ExtendBurstCount = mobileSuitStatistics.ExtendBurstCount,
                UsageRateRank = mobileSuitStatistics.UsageRateRank,
                WinCountRank = mobileSuitStatistics.WinCountRank,
                WinRateRank = mobileSuitStatistics.WinRateRank,
                UsageRate = mobileSuitStatistics.UsageRate,
                Exp = mobileSuitStatistics.MasteryPoint,
                LastPlayed = FormatLastPlayed(mobileSuitStatistics.LastPlayedAt),
                BattleCountRank = mobileSuitStatistics.BattleCountRank
            });
        }
    }

    private void ApplyOwnRanks()
    {
        var rank = 0;
        foreach (var row in _mobileSuitRows.OrderByDescending(x => x.UsageRate).ThenByDescending(x => x.BattleCount))
        {
            row.OwnUsageRateRank = (uint) (++rank);
        }

        rank = 0;
        foreach (var row in _mobileSuitRows.OrderByDescending(x => x.BattleCount).ThenByDescending(x => x.WinCount))
        {
            row.OwnBattleCountRank = (uint) (++rank);
        }

        rank = 0;
        foreach (var row in _mobileSuitRows.OrderByDescending(x => x.WinCount).ThenByDescending(x => x.BattleCount))
        {
            row.OwnWinCountRank = (uint) (++rank);
        }

        rank = 0;
        foreach (var row in _mobileSuitRows.OrderByDescending(x => x.WinRate).ThenByDescending(x => x.BattleCount))
        {
            row.OwnWinRateRank = (uint) (++rank);
        }
    }

    private void BuildRecentBattleRows(PlayerStatisticsDto statistics)
    {
        foreach (var battle in statistics.RecentBattles)
        {
            var mobileSuit = MobileSuitDataService.GetMobileSuitById(battle.MstMobileSuitId);

            _recentBattleRows.Add(new RecentBattleRow(
                battle.BattleHistoryId,
                FormatLastPlayed(battle.PlayedAt),
                FormatBattleMode(battle.BattleMode),
                mobileSuit is null
                    ? battle.MstMobileSuitId.ToString(CultureInfo.InvariantCulture)
                    : NameService.GetLocalizedName(mobileSuit) ?? battle.MstMobileSuitId.ToString(CultureInfo.InvariantCulture),
                battle.IsWin ? "WIN" : "LOSE",
                battle.IsWin,
                battle.GivenDamage,
                battle.TakenDamage,
                FormatDuration(battle.ElapsedSeconds)));
        }
    }

    private static double CalculateWinRate(uint battleCount, uint winCount)
    {
        return battleCount == 0 ? 0 : Math.Round(100.0 * winCount / battleCount, 2);
    }

    private string FormatBattleMode(string battleMode)
    {
        return battleMode switch
        {
            "OfflineSolo" => Localizer["player_stats_offline_solo"],
            "OfflineTeam" => Localizer["player_stats_offline_team"],
            "ClassMatchSolo" => Localizer["player_stats_class_solo"],
            "ClassMatchTeam" => Localizer["player_stats_class_team"],
            "FreeSolo" => "Free (solo)",
            "FreeTeam" => "Free (team)",
            "FesSolo" => "Festival (solo)",
            "FesTeam" => "Festival (team)",
            "Triad" => "Triad",
            _ => battleMode
        };
    }

    private static string FormatBurstCount(uint count, MobileSuitStatisticsRow row)
    {
        var total = row.FightingBurstCount + row.ShootingBurstCount + row.ExtendBurstCount;

        if (total == 0)
        {
            return "0";
        }

        var percentage = Math.Round(100.0 * count / total, 0);
        return $"{count}/{percentage:0.00}%";
    }

    private static string FormatRate(double winRate)
    {
        return winRate.ToString("0.00", CultureInfo.InvariantCulture) + "%";
    }

    /// <summary>与「修改机体」列表一致的 Cost 配色。</summary>
    private static string GetCostStyle(uint cost)
    {
        return cost switch
        {
            1500 => "font-style: italic; font-weight: bold; color: rgb(153, 255, 0);",
            2000 => "font-style: italic; font-weight: bold; color: rgb(255, 241, 29);",
            2500 => "font-style: italic; font-weight: bold; color: rgb(255, 137, 0);",
            3000 => "font-style: italic; font-weight: bold; color: rgb(247, 0, 58);",
            0 => "font-style: italic;",
            _ => string.Empty
        };
    }

    private double AvgOverall(Func<OverallStatisticsDto, uint> selector)
    {
        var overall = _statistics?.Overall;

        if (overall is null || overall.BattleCount == 0)
        {
            return 0;
        }

        return Math.Round((double) selector(overall) / overall.BattleCount, 2);
    }

    private static string FormatNumber(double value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private static string FormatDuration(uint elapsedSeconds)
    {
        var span = TimeSpan.FromSeconds(elapsedSeconds);
        return $"{(int) span.TotalMinutes}:{span.Seconds:00}";
    }

    private static string FormatLastPlayed(ulong unixSeconds)
    {
        if (unixSeconds == 0)
        {
            return "-";
        }

        try
        {
            return DateTimeOffset.FromUnixTimeSeconds((long) unixSeconds)
                .ToLocalTime()
                .ToString("yyyy/MM/dd HH:mm", CultureInfo.InvariantCulture);
        }
        catch (ArgumentOutOfRangeException)
        {
            return "-";
        }
    }

    private sealed record ModeStatisticsRow(string LabelKey, BattleStatisticsDto Statistics);

    private sealed record BurstStatisticsRow(string Name, uint BattleCount, double WinRate);

    private sealed record CostStatisticsRow(uint Cost, uint BattleCount, double WinRate);

    private sealed record RecentBattleRow(
        int BattleHistoryId, string Date, string Mode, string MobileSuitName, string Result, bool IsWin,
        uint GivenDamage, uint TakenDamage, string Time);

    public sealed class MobileSuitStatisticsRow
    {
        public uint MstMobileSuitId { get; init; }
        public string Name { get; init; } = string.Empty;
        public uint Cost { get; init; }
        public uint BattleCount { get; init; }
        public uint WinCount { get; init; }
        public uint LoseCount { get; init; }
        public double WinRate { get; init; }
        public Familiarity Mastery { get; init; } = new();
        public uint TotalGivenDamage { get; init; }
        public uint TotalTakenDamage { get; init; }
        public double AverageDamage { get; init; }
        public double AverageDamageTaken { get; init; }
        public uint KillCount { get; init; }
        public uint DefeatedCount { get; init; }
        public double KillsPerBattle { get; init; }
        public uint NoDamageBattleCount { get; init; }
        public uint BurstCount { get; init; }
        public uint ExBurstDamage { get; init; }
        public uint OverheatCount { get; init; }
        public uint TotalScore { get; init; }
        public uint FightingBurstCount { get; init; }
        public uint ShootingBurstCount { get; init; }
        public uint ExtendBurstCount { get; init; }
        public uint UsageRateRank { get; set; }
        public uint OwnUsageRateRank { get; set; }
        public uint OwnBattleCountRank { get; set; }
        public uint OwnWinCountRank { get; set; }
        public uint OwnWinRateRank { get; set; }
        public uint WinCountRank { get; set; }
        public uint WinRateRank { get; set; }
        public double UsageRate { get; init; }
        public uint Exp { get; init; }

        public double AvgScore => BattleCount == 0 ? 0 : Math.Round((double) TotalScore / BattleCount, 0);
        public double AvgOverheat => BattleCount == 0 ? 0 : Math.Round((double) OverheatCount / BattleCount, 2);
        public double AvgBurst => BattleCount == 0 ? 0 : Math.Round((double) BurstCount / BattleCount, 2);
        public double AvgExBurst => BattleCount == 0 ? 0 : Math.Round((double) ExBurstDamage / BattleCount, 0);
        public uint BattleCountRank { get; set; }
        public string LastPlayed { get; init; } = "-";
    }
}
