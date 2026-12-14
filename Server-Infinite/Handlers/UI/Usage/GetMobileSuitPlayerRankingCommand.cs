using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Usage;

namespace ServerInfinite.Handlers.UI.Usage;

public record GetMobileSuitPlayerRankingCommand(uint MstMobileSuitId) : IRequest<List<MobileSuitPlayerRankingDto>>;

/// <summary>
/// 指定机体的玩家排名：按该机体对战场数降序，附带玩家等级 / 徽章 / 胜率 / 使用率。
/// 这里显式 join 卡片与玩家等级，避免导航属性（PlayerLevel 必填）在部分库状态下导致 500。
/// </summary>
public class GetMobileSuitPlayerRankingCommandHandler
    : IRequestHandler<GetMobileSuitPlayerRankingCommand, List<MobileSuitPlayerRankingDto>>
{
    private readonly ServerDbContext _context;

    public GetMobileSuitPlayerRankingCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<List<MobileSuitPlayerRankingDto>> Handle(
        GetMobileSuitPlayerRankingCommand request, CancellationToken cancellationToken)
    {
        var statistics = _context.MobileSuitPvPStatisticDbSet
            .Where(x => x.MstMobileSuitId == request.MstMobileSuitId)
            .Select(x => new
            {
                x.CardId,
                x.TotalBattleCount,
                x.TotalWinCount
            })
            .ToList();

        if (statistics.Count == 0)
        {
            return Task.FromResult(new List<MobileSuitPlayerRankingDto>());
        }

        var cardIds = statistics.Select(entry => entry.CardId).Distinct().ToList();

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

        var totalBattlesByCard = _context.WinLossRecordDbSet
            .Where(record => cardIds.Contains(record.CardId))
            .Select(record => new { record.CardId, Total = record.TotalWin + record.TotalLose })
            .ToList()
            .ToDictionary(entry => entry.CardId, entry => entry.Total);

        var ranking = statistics
            .Select(statistic =>
            {
                cards.TryGetValue(statistic.CardId, out var card);
                var totalBattleCount = totalBattlesByCard.GetValueOrDefault(statistic.CardId);

                var winCount = statistic.TotalWinCount;
                if (winCount > statistic.TotalBattleCount)
                {
                    winCount = statistic.TotalBattleCount;
                }

                return new MobileSuitPlayerRankingDto
                {
                    UserName = card?.UserName ?? string.Empty,
                    PlayerLevelId = card?.PlayerLevelId ?? 0,
                    BadgeId = card?.BadgeId ?? 0,
                    TotalBattleCount = statistic.TotalBattleCount,
                    TotalWinCount = winCount,
                    TotalLoseCount = statistic.TotalBattleCount - winCount,
                    WinRate = statistic.TotalBattleCount == 0
                        ? 0
                        : Math.Round(100.0 * winCount / statistic.TotalBattleCount, 2),
                    UsageRate = totalBattleCount == 0
                        ? 0
                        : Math.Round(100.0 * statistic.TotalBattleCount / totalBattleCount, 2)
                };
            })
            .OrderByDescending(entry => entry.TotalBattleCount)
            .ThenByDescending(entry => entry.TotalWinCount)
            .ThenBy(entry => entry.UserName)
            .ToList();

        for (var index = 0; index < ranking.Count; index++)
        {
            ranking[index].Rank = (uint) (index + 1);
        }

        return Task.FromResult(ranking);
    }
}
