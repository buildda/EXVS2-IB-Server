using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Models.Cards;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Enum;
using WebUIInfinite.Shared.Dto.Statistics;
using WebUIInfinite.Shared.Exception;

namespace ServerInfinite.Handlers.UI.Card;

public record GetPlayerStatisticsCommand(string AccessCode, string ChipId) : IRequest<PlayerStatisticsDto>;

/// <summary>
/// 汇总卡片在“修改卡信息 / 显示玩家资料”页底部展示的战绩：
/// 四种对战模式 + 今日战绩、整体数据统计、觉醒种类与 Cost 统计、各机体战绩、最近对战。
/// 任何一张表缺失都按 0 处理，不会让页面 500。
/// </summary>
public class GetPlayerStatisticsCommandHandler : IRequestHandler<GetPlayerStatisticsCommand, PlayerStatisticsDto>
{
    private const int RecentBattleCount = 30;
    private const int MaxBattleRecordCount = 2000;

    private readonly ServerDbContext _context;

    public GetPlayerStatisticsCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<PlayerStatisticsDto> Handle(GetPlayerStatisticsCommand request, CancellationToken cancellationToken)
    {
        var cardProfile = _context.CardProfiles
            .Include(x => x.MobileSuits)
            .Include(x => x.MobileSuitPvPStatistics)
            .FirstOrDefault(x => x.AccessCode == request.AccessCode && x.ChipId == request.ChipId);

        if (cardProfile is null)
        {
            throw new InvalidCardDataException("Card Profile is invalid");
        }

        // 老卡片可能没有对应的战绩行，缺失时按全 0 处理，避免整页 500。
        var winLossRecord = _context.WinLossRecordDbSet
            .FirstOrDefault(x => x.CardProfile == cardProfile);

        var playerBattleStatistic = _context.PlayerBattleStatisticDbSet
            .FirstOrDefault(x => x.CardProfile == cardProfile);

        var burstStatistics = _context.PlayerBurstStatisticsDbSet
            .Where(x => x.CardProfile == cardProfile)
            .OrderByDescending(x => x.TotalBattle)
            .ToList();

        var battleHistories = _context.BattleHistoryDbSet
            .Include(x => x.BattleSelf)
            .Where(x => x.CardId == cardProfile.Id)
            .Select(x => new BattleHistoryRow
            {
                Id = x.Id,
                PlayedAt = x.PlayedAt,
                BattleMode = x.BattleMode,
                IsWin = x.IsWin,
                GivenDamage = x.GivenDamage,
                Score = x.Score,
                TakenDamage = x.TakenDamage,
                ElapsedSeconds = x.ElapsedSeconds,
                OverheatCount = x.OverheatCount,
                BurstCount = x.BurstCount,
                BurstType = x.BurstType,
                MobileSuitId = x.BattleSelf.MobileSuitId
            })
            .ToList();

        var lastPlayedByMobileSuit = battleHistories
            .GroupBy(x => x.MobileSuitId)
            .ToDictionary(group => group.Key, group => group.Max(x => x.PlayedAt));

        var takenDamageByMobileSuit = battleHistories
            .GroupBy(x => x.MobileSuitId)
            .ToDictionary(group => group.Key, group => (uint) group.Sum(x => (long) x.TakenDamage));

        var overheatByMobileSuit = battleHistories
            .GroupBy(x => x.MobileSuitId)
            .ToDictionary(group => group.Key, group => (uint) group.Sum(x => (long) x.OverheatCount));

        var fightingBurstByMobileSuit = battleHistories
            .Where(x => x.BurstType == 1)
            .GroupBy(x => x.MobileSuitId)
            .ToDictionary(group => group.Key, group => (uint) group.Count());

        var shootingBurstByMobileSuit = battleHistories
            .Where(x => x.BurstType == 2)
            .GroupBy(x => x.MobileSuitId)
            .ToDictionary(group => group.Key, group => (uint) group.Count());

        var extendBurstByMobileSuit = battleHistories
            .Where(x => x.BurstType != 1 && x.BurstType != 2)
            .GroupBy(x => x.MobileSuitId)
            .ToDictionary(group => group.Key, group => (uint) group.Count());

        var scoreByMobileSuit = battleHistories
            .GroupBy(x => x.MobileSuitId)
            .ToDictionary(group => group.Key, group => (uint) group.Sum(x => (long) x.Score));

        var burstCountByMobileSuit = battleHistories
            .GroupBy(x => x.MobileSuitId)
            .ToDictionary(group => group.Key, group => (uint) group.Sum(x => (long) x.BurstCount));

        var totalBattleCount = (winLossRecord?.TotalWin ?? 0) + (winLossRecord?.TotalLose ?? 0);

        // 今日战绩：按服务器本地时间的当天 0 点起算。
        var todayStart = new DateTimeOffset(DateTimeOffset.Now.Date, DateTimeOffset.Now.Offset).ToUnixTimeSeconds();
        var todayBattles = battleHistories
            .Where(x => (long) x.PlayedAt >= todayStart)
            .ToList();

        // 机体场数排名：统计所有玩家（卡片）在该机体上的对战场数。
        var battleCountsByMobileSuit = _context.MobileSuitPvPStatisticDbSet
            .Select(x => new { x.MstMobileSuitId, x.TotalBattleCount })
            .ToList()
            .GroupBy(x => x.MstMobileSuitId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(x => x.TotalBattleCount).OrderByDescending(count => count).ToList());

        var allPlayerPvpStatistics = _context.MobileSuitPvPStatisticDbSet
            .Select(statistic => new
            {
                statistic.CardId,
                statistic.MstMobileSuitId,
                statistic.TotalBattleCount,
                statistic.TotalWinCount
            })
            .ToList();

        var allPlayerTotalBattles = _context.WinLossRecordDbSet
            .Select(record => new { record.CardId, Total = record.TotalWin + record.TotalLose })
            .ToList()
            .ToDictionary(entry => entry.CardId, entry => entry.Total);

        var allPlayerUsageRatesByMobileSuit = allPlayerPvpStatistics
            .GroupBy(statistic => statistic.MstMobileSuitId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(statistic =>
                {
                    var total = allPlayerTotalBattles.GetValueOrDefault(statistic.CardId);
                    return total == 0 ? 0 : 100.0 * statistic.TotalBattleCount / total;
                }).ToList());

        var allPlayerWinCountsByMobileSuit = allPlayerPvpStatistics
            .GroupBy(statistic => statistic.MstMobileSuitId)
            .ToDictionary(group => group.Key, group => group.Select(statistic => statistic.TotalWinCount).ToList());

        var allPlayerWinRatesByMobileSuit = allPlayerPvpStatistics
            .GroupBy(statistic => statistic.MstMobileSuitId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(statistic => statistic.TotalBattleCount == 0
                        ? 0
                        : 100.0 * statistic.TotalWinCount / statistic.TotalBattleCount)
                    .ToList());

        var playerStatistics = new PlayerStatisticsDto
        {
            OfflineSolo = winLossRecord is null ? new BattleStatisticsDto() : ToStatistics(winLossRecord.ShuffleWin, winLossRecord.ShuffleLose),
            OfflineTeam = winLossRecord is null ? new BattleStatisticsDto() : ToStatistics(winLossRecord.TeamWin, winLossRecord.TeamLose),
            ClassSolo = winLossRecord is null ? new BattleStatisticsDto() : ToStatistics(winLossRecord.ClassSoloWin, winLossRecord.ClassSoloLose),
            ClassTeam = winLossRecord is null ? new BattleStatisticsDto() : ToStatistics(winLossRecord.ClassTeamWin, winLossRecord.ClassTeamLose),
            TodaySolo = FromBattleHistories(todayBattles
                .Where(x => x.BattleMode == BattleModeConstant.OfflineSolo).ToList()),
            TodayTeam = FromBattleHistories(todayBattles
                .Where(x => x.BattleMode == BattleModeConstant.OfflineTeam).ToList()),
            TodayTotal = FromBattleHistories(todayBattles
                .Where(x => x.BattleMode == BattleModeConstant.OfflineSolo
                            || x.BattleMode == BattleModeConstant.OfflineTeam).ToList()),
            TodayRankSolo = FromBattleHistories(todayBattles
                .Where(x => x.BattleMode == BattleModeConstant.ClassMatchSolo).ToList()),
            TodayRankTeam = FromBattleHistories(todayBattles
                .Where(x => x.BattleMode == BattleModeConstant.ClassMatchTeam).ToList()),
            TodayRankTotal = FromBattleHistories(todayBattles
                .Where(x => x.BattleMode == BattleModeConstant.ClassMatchSolo
                            || x.BattleMode == BattleModeConstant.ClassMatchTeam).ToList()),
            Overall = BuildOverallStatistics(playerBattleStatistic, totalBattleCount, battleHistories, winLossRecord?.TotalLose ?? 0),
            Bursts = BuildBurstStatistics(burstStatistics),
            BattleRecords = battleHistories
                .OrderByDescending(x => x.PlayedAt)
                .Take(MaxBattleRecordCount)
                .Select(x => new BattleRecordDto
                {
                    BurstType = x.BurstType,
                    MstMobileSuitId = x.MobileSuitId,
                    IsWin = x.IsWin
                })
                .ToList(),
            RecentBattles = battleHistories
                .OrderByDescending(x => x.PlayedAt)
                .Take(RecentBattleCount)
                .Select(x => new RecentBattleDto
                {
                    PlayedAt = x.PlayedAt,
                    BattleHistoryId = x.Id,
                    MstMobileSuitId = x.MobileSuitId,
                    BattleMode = x.BattleMode,
                    IsWin = x.IsWin,
                    GivenDamage = x.GivenDamage,
                Score = x.Score,
                    TakenDamage = x.TakenDamage,
                    ElapsedSeconds = x.ElapsedSeconds
                })
                .ToList(),
            MobileSuits = BuildMobileSuitStatistics(
                cardProfile, totalBattleCount, lastPlayedByMobileSuit, takenDamageByMobileSuit,
                overheatByMobileSuit, burstCountByMobileSuit, scoreByMobileSuit, battleCountsByMobileSuit,
                fightingBurstByMobileSuit, shootingBurstByMobileSuit, extendBurstByMobileSuit,
                allPlayerUsageRatesByMobileSuit, allPlayerWinCountsByMobileSuit, allPlayerWinRatesByMobileSuit)
        };

        return Task.FromResult(playerStatistics);
    }

    private static BattleStatisticsDto FromBattleHistories(List<BattleHistoryRow> battles)
    {
        var battleCount = (uint) battles.Count;
        var winCount = (uint) battles.Count(x => x.IsWin);

        return new BattleStatisticsDto
        {
            BattleCount = battleCount,
            WinCount = winCount,
            LoseCount = battleCount - winCount,
            WinRate = CalculateWinRate(battleCount, winCount)
        };
    }

    private static OverallStatisticsDto BuildOverallStatistics(
        Models.Cards.Battle.PlayerBattleStatistic? playerBattleStatistic,
        uint totalBattleCount,
        List<BattleHistoryRow> battleHistories,
        uint totalLoseCount)
    {
        var totalGivenDamage = playerBattleStatistic?.TotalGivenDamage ?? 0;
        var totalTakenDamage = (uint) battleHistories.Sum(x => (long) x.TakenDamage);

        return new OverallStatisticsDto
        {
            BattleCount = totalBattleCount,
            TotalGivenDamage = totalGivenDamage,
            TotalTakenDamage = totalTakenDamage,
            AverageDamage = totalBattleCount == 0
                ? 0
                : Math.Round((double) totalGivenDamage / totalBattleCount, 0),
            AverageDamageTaken = totalBattleCount == 0
                ? 0
                : Math.Round((double) totalTakenDamage / totalBattleCount, 0),
            KillCount = playerBattleStatistic?.TotalEnemyDefeatedCount ?? 0,
            TotalScore = (uint) battleHistories.Sum(x => (long) x.Score),
            DefeatedCount = totalLoseCount,
            NoDamageBattleCount = playerBattleStatistic?.TotalNoDamageBattleCount ?? 0,
            BurstCount = (uint) battleHistories.Sum(x => (long) x.BurstCount),
            ExBurstDamage = playerBattleStatistic?.TotalExBurstDamage ?? 0,
            OverheatCount = (uint) battleHistories.Sum(x => (long) x.OverheatCount),
            ClassTenConsecutiveWinCount = playerBattleStatistic?.TotalClassMatchTenConsecutiveWinCount ?? 0
        };
    }

    private static List<BurstStatisticsDto> BuildBurstStatistics(
        List<Models.Cards.Battle.PlayerBurstStatistics> burstStatistics)
    {
        return burstStatistics
            .Select(statistic => new BurstStatisticsDto
            {
                BurstType = statistic.BurstType,
                BattleCount = statistic.TotalBattle,
                WinCount = statistic.TotalWin,
                WinRate = CalculateWinRate(statistic.TotalBattle, statistic.TotalWin)
            })
            .ToList();
    }

    private static List<MobileSuitStatisticsDto> BuildMobileSuitStatistics(
        CardProfile cardProfile,
        uint totalBattleCount,
        Dictionary<uint, ulong> lastPlayedByMobileSuit,
        Dictionary<uint, uint> takenDamageByMobileSuit,
        Dictionary<uint, uint> overheatByMobileSuit,
        Dictionary<uint, uint> burstCountByMobileSuit,
        Dictionary<uint, uint> scoreByMobileSuit,
        Dictionary<uint, List<uint>> battleCountsByMobileSuit,
        Dictionary<uint, uint> fightingBurstByMobileSuit,
        Dictionary<uint, uint> shootingBurstByMobileSuit,
        Dictionary<uint, uint> extendBurstByMobileSuit,
        Dictionary<uint, List<double>> allPlayerUsageRatesByMobileSuit,
        Dictionary<uint, List<uint>> allPlayerWinCountsByMobileSuit,
        Dictionary<uint, List<double>> allPlayerWinRatesByMobileSuit)
    {
        var pvpStatistics = cardProfile.MobileSuitPvPStatistics
            .ToDictionary(x => x.MstMobileSuitId);

        var usages = cardProfile.MobileSuits
            .ToDictionary(x => x.MstMobileSuitId);

        // 机体可能只在其中一张表里出现（例如只打过练习/训练），取并集后再过滤。
        var mobileSuitIds = pvpStatistics.Keys
            .Union(usages.Keys);

        var mobileSuitStatistics = new List<MobileSuitStatisticsDto>();

        foreach (var mobileSuitId in mobileSuitIds)
        {
            pvpStatistics.TryGetValue(mobileSuitId, out var pvpStatistic);
            usages.TryGetValue(mobileSuitId, out var usage);

            var battleCount = pvpStatistic?.TotalBattleCount ?? 0;
            var winCount = pvpStatistic?.TotalWinCount ?? 0;
            var masteryPoint = usage?.MsUsedNum ?? 0;

            if (battleCount == 0 && masteryPoint == 0)
            {
                continue;
            }

            if (winCount > battleCount)
            {
                winCount = battleCount;
            }

            var totalGivenDamage = pvpStatistic?.TotalGivenDamage ?? 0;
            var killCount = pvpStatistic?.TotalEnemyDefeatedCount ?? 0;
            var totalTakenDamage = takenDamageByMobileSuit.GetValueOrDefault(mobileSuitId);
            var totalScore = scoreByMobileSuit.GetValueOrDefault(mobileSuitId);

            var battleCountRank = 0u;
            if (battleCountsByMobileSuit.TryGetValue(mobileSuitId, out var allPlayerBattleCounts))
            {
                battleCountRank = (uint) (1 + allPlayerBattleCounts.Count(count => count > battleCount));
            }

            mobileSuitStatistics.Add(new MobileSuitStatisticsDto
            {
                MstMobileSuitId = mobileSuitId,
                BattleCount = battleCount,
                WinCount = winCount,
                LoseCount = battleCount - winCount,
                WinRate = CalculateWinRate(battleCount, winCount),
                MasteryPoint = masteryPoint,
                TotalGivenDamage = totalGivenDamage,
                TotalTakenDamage = totalTakenDamage,
                AverageDamage = battleCount == 0
                    ? 0
                    : Math.Round((double) totalGivenDamage / battleCount, 0),
                AverageDamageTaken = battleCount == 0
                    ? 0
                    : Math.Round((double) totalTakenDamage / battleCount, 0),
                KillCount = killCount,
                DefeatedCount = battleCount > winCount ? battleCount - winCount : 0,
                KillsPerBattle = battleCount == 0
                    ? 0
                    : Math.Round((double) killCount / battleCount, 2),
                NoDamageBattleCount = pvpStatistic?.TotalNoDamageBattleCount ?? 0,
                BurstCount = burstCountByMobileSuit.GetValueOrDefault(mobileSuitId),
                ExBurstDamage = pvpStatistic?.TotalExBurstDamage ?? 0,
                OverheatCount = overheatByMobileSuit.GetValueOrDefault(mobileSuitId),
                TotalScore = totalScore,
                FightingBurstCount = fightingBurstByMobileSuit.GetValueOrDefault(mobileSuitId),
                ShootingBurstCount = shootingBurstByMobileSuit.GetValueOrDefault(mobileSuitId),
                ExtendBurstCount = extendBurstByMobileSuit.GetValueOrDefault(mobileSuitId),
                UsageRateRank = allPlayerUsageRatesByMobileSuit.TryGetValue(mobileSuitId, out var usageRates)
                    ? (uint) (1 + usageRates.Count(rate => rate > (totalBattleCount == 0 ? 0 : 100.0 * battleCount / totalBattleCount)))
                    : 0,
                WinCountRank = allPlayerWinCountsByMobileSuit.TryGetValue(mobileSuitId, out var winCounts)
                    ? (uint) (1 + winCounts.Count(wins => wins > (pvpStatistic?.TotalWinCount ?? 0)))
                    : 0,
                WinRateRank = allPlayerWinRatesByMobileSuit.TryGetValue(mobileSuitId, out var winRates)
                    ? (uint) (1 + winRates.Count(rate => rate > (battleCount == 0 ? 0 : 100.0 * (pvpStatistic?.TotalWinCount ?? 0) / battleCount)))
                    : 0,
                LastPlayedAt = lastPlayedByMobileSuit.GetValueOrDefault(mobileSuitId),
                BattleCountRank = battleCountRank,
                UsageRate = totalBattleCount == 0
                    ? 0
                    : Math.Round(100.0 * battleCount / totalBattleCount, 2)
            });
        }

        return mobileSuitStatistics
            .OrderByDescending(x => x.BattleCount)
            .ThenByDescending(x => x.WinCount)
            .ThenBy(x => x.MstMobileSuitId)
            .ToList();
    }

    private static BattleStatisticsDto ToStatistics(uint winCount, uint loseCount)
    {
        var battleCount = winCount + loseCount;

        return new BattleStatisticsDto
        {
            BattleCount = battleCount,
            WinCount = winCount,
            LoseCount = loseCount,
            WinRate = CalculateWinRate(battleCount, winCount)
        };
    }

    private static double CalculateWinRate(uint battleCount, uint winCount)
    {
        if (battleCount == 0)
        {
            return 0;
        }

        return Math.Round(100.0 * winCount / battleCount, 2);
    }

    private sealed class BattleHistoryRow
    {
        public int Id { get; init; }
        public ulong PlayedAt { get; init; }
        public string BattleMode { get; init; } = string.Empty;
        public bool IsWin { get; init; }
        public uint GivenDamage { get; init; }
        public uint Score { get; init; }
        public uint TakenDamage { get; init; }
        public uint ElapsedSeconds { get; init; }
        public uint OverheatCount { get; init; }
        public uint BurstCount { get; init; }
        public uint BurstType { get; init; }
        public uint MobileSuitId { get; init; }
    }
}
