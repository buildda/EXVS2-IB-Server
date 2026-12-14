using MediatR;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.History;
using WebUIInfinite.Shared.Exception;

namespace ServerInfinite.Handlers.UI.History;

public record GetBattleHistoryDailySummariesCommand(string AccessCode, String ChipId, uint? MobileSuitId = null)
    : IRequest<List<BattleHistoryDailySummaryDto>>;

/// <summary>
/// Battle history first layer: read only PlayedAt / IsWin and group by local date,
/// so the page does not have to pull every detail row at once.
/// </summary>
public class GetBattleHistoryDailySummariesCommandHandler
    : IRequestHandler<GetBattleHistoryDailySummariesCommand, List<BattleHistoryDailySummaryDto>>
{
    private readonly ServerDbContext _context;

    public GetBattleHistoryDailySummariesCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<List<BattleHistoryDailySummaryDto>> Handle(
        GetBattleHistoryDailySummariesCommand request, CancellationToken cancellationToken)
    {
        var cardProfile = _context.CardProfiles
            .FirstOrDefault(x => x.AccessCode == request.AccessCode && x.ChipId == request.ChipId);

        if (cardProfile is null)
        {
            throw new InvalidCardDataException("Card Profile is invalid");
        }

        var query = _context.BattleHistoryDbSet
            .Where(x => x.CardId == cardProfile.Id);

        var cardBattleHistories = query.ToList();

        if (request.MobileSuitId is not null)
        {
            var historyIds = _context.BattleSelfDbSet
                .Where(self => self.CardId == cardProfile.Id && self.MobileSuitId == request.MobileSuitId.Value)
                .Select(self => self.BattleHistoryId)
                .ToList();

            cardBattleHistories = cardBattleHistories.Where(x => historyIds.Contains(x.Id)).ToList();
        }

        var rows = cardBattleHistories
            .Select(x => new { x.PlayedAt, x.IsWin })
            .ToList();

        var summaries = rows
            .GroupBy(row => ToLocalDate(row.PlayedAt))
            .Select(group =>
            {
                var battleCount = (uint) group.Count();
                var winCount = (uint) group.Count(row => row.IsWin);

                return new BattleHistoryDailySummaryDto
                {
                    Date = group.Key.ToString("yyyy-MM-dd"),
                    BattleCount = battleCount,
                    WinCount = winCount,
                    LoseCount = battleCount - winCount,
                    WinRate = battleCount == 0 ? 0 : Math.Round(100.0 * winCount / battleCount, 2)
                };
            })
            .OrderByDescending(summary => summary.Date)
            .ToList();

        return Task.FromResult(summaries);
    }

    private static DateTime ToLocalDate(ulong playedAt)
    {
        try
        {
            return DateTimeOffset.FromUnixTimeSeconds((long) playedAt).ToLocalTime().Date;
        }
        catch (ArgumentOutOfRangeException)
        {
            // 异常时间戳归到最小日期，避免整页 500。
            return DateTime.MinValue;
        }
    }
}
