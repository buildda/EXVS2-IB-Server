using MediatR;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Rank;

namespace ServerInfinite.Handlers.UI.Rank;

public record GetWeeklyScoreRankCommand : IRequest<List<WeeklyScoreRankDto>>;

/// <summary>
/// 每周店内得分排行榜：统计本周（周一 0 点起）该玩家所有机体战斗记录的 Score 之和。
/// </summary>
public class GetWeeklyScoreRankCommandHandler
    : IRequestHandler<GetWeeklyScoreRankCommand, List<WeeklyScoreRankDto>>
{
    private const int MaxRankCount = 100;

    private readonly ServerDbContext _context;

    public GetWeeklyScoreRankCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<List<WeeklyScoreRankDto>> Handle(GetWeeklyScoreRankCommand request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.Now;
        var localToday = now.Date;
        var daysFromMonday = ((int) localToday.DayOfWeek + 6) % 7;
        var weekStart = localToday.AddDays(-daysFromMonday);
        var weekStartOffset = new DateTimeOffset(weekStart, TimeZoneInfo.Local.GetUtcOffset(weekStart));
        var startUnix = (ulong) weekStartOffset.ToUnixTimeSeconds();

        var battles = _context.BattleHistoryDbSet
            .Select(x => new { x.CardId, x.Score, x.IsWin, x.PlayedAt })
            .ToList()
            .Where(x => (long) x.PlayedAt >= (long) startUnix)
            .ToList();

        if (battles.Count == 0)
        {
            return Task.FromResult(new List<WeeklyScoreRankDto>());
        }

        var grouped = battles
            .GroupBy(battle => battle.CardId)
            .Select(group => new
            {
                CardId = group.Key,
                Score = (uint) group.Sum(battle => (long) battle.Score),
                BattleCount = (uint) group.Count(),
                WinCount = (uint) group.Count(battle => battle.IsWin)
            })
            .OrderByDescending(entry => entry.Score)
            .ThenByDescending(entry => entry.WinCount)
            .Take(MaxRankCount)
            .ToList();

        var cardIds = grouped.Select(entry => entry.CardId).ToList();

        var cards = _context.CardProfiles
            .Where(cardProfile => cardIds.Contains(cardProfile.Id))
            .Select(cardProfile => new
            {
                cardProfile.Id,
                cardProfile.UserName,
                PlayerLevelId = cardProfile.PlayerLevel == null ? 0u : cardProfile.PlayerLevel.PlayerLevelId,
                BadgeId = cardProfile.PlayerLevel == null ? 0u : cardProfile.PlayerLevel.BadgeId
            })
            .ToList()
            .ToDictionary(entry => entry.Id);

        var ranking = new List<WeeklyScoreRankDto>();

        for (var index = 0; index < grouped.Count; index++)
        {
            var entry = grouped[index];
            cards.TryGetValue(entry.CardId, out var card);

            ranking.Add(new WeeklyScoreRankDto
            {
                Rank = (uint) (index + 1),
                UserName = card?.UserName ?? string.Empty,
                PlayerLevelId = card?.PlayerLevelId ?? 0,
                BadgeId = card?.BadgeId ?? 0,
                WeeklyScore = entry.Score,
                TotalBattleCount = entry.BattleCount,
                TotalWinCount = entry.WinCount,
                TotalLoseCount = entry.BattleCount - entry.WinCount,
                WinRate = entry.BattleCount == 0
                    ? 0
                    : Math.Round(100.0 * entry.WinCount / entry.BattleCount, 2)
            });
        }

        return Task.FromResult(ranking);
    }
}
