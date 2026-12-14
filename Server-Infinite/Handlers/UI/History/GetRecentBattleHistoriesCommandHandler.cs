using MediatR;
using ServerInfinite.Mapper.Card.History;
using ServerInfinite.Models.Cards;
using ServerInfinite.Models.Cards.Battle.History;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.History;
using WebUIInfinite.Shared.Exception;

namespace ServerInfinite.Handlers.UI.History;

public record GetRecentBattleHistoriesCommand(string AccessCode, string ChipId, DateOnly? Date = null,
    uint? MobileSuitId = null, int? BattleHistoryId = null) : IRequest<List<BattleHistorySummary>>;

public class GetRecentBattleHistoriesCommandHandler : IRequestHandler<GetRecentBattleHistoriesCommand, List<BattleHistorySummary>>
{
    private readonly ServerDbContext _context;
    
    public GetRecentBattleHistoriesCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<List<BattleHistorySummary>> Handle(GetRecentBattleHistoriesCommand request,
        CancellationToken cancellationToken)
    {
        var cardProfile = _context.CardProfiles
            .FirstOrDefault(x => x.AccessCode == request.AccessCode && x.ChipId == request.ChipId);

        if (cardProfile is null)
        {
            throw new InvalidCardDataException("Card Profile is invalid");
        }

        var query = _context.BattleHistoryDbSet
            .Where(x => x.CardId == cardProfile.Id);

        (long Start, long End)? dateRange = request.Date is null
            ? null
            : GetUnixDateRange(request.Date.Value);

        // SQLite 无法翻译 ulong 比较，先取出该卡的记录再在内存里按日期过滤。
        var cardBattleHistories = query.ToList();

        if (dateRange is not null)
        {
            cardBattleHistories = cardBattleHistories
                .Where(x => (long) x.PlayedAt >= dateRange.Value.Start && (long) x.PlayedAt < dateRange.Value.End)
                .ToList();
        }

        if (request.MobileSuitId is not null)
        {
            var historyIds = _context.BattleSelfDbSet
                .Where(self => self.CardId == cardProfile.Id && self.MobileSuitId == request.MobileSuitId.Value)
                .Select(self => self.BattleHistoryId)
                .ToList();

            cardBattleHistories = cardBattleHistories.Where(x => historyIds.Contains(x.Id)).ToList();
        }

        if (request.BattleHistoryId is not null)
        {
            cardBattleHistories = cardBattleHistories
                .Where(x => x.Id == request.BattleHistoryId.Value)
                .ToList();
        }

        var battleHistories = cardBattleHistories
            .OrderByDescending(x => (long) x.PlayedAt)
            .ToList();

        if (request.MobileSuitId is not null)
        {
            var matchingIds = _context.BattleSelfDbSet
                .Where(x => x.CardId == cardProfile.Id && x.MobileSuitId == request.MobileSuitId.Value)
                .Select(x => x.BattleHistoryId)
                .ToList()
                .ToHashSet();

            battleHistories = battleHistories.Where(x => matchingIds.Contains(x.Id)).ToList();
        }

        var battleHistorySummaries = battleHistories
            .Select(battleHistory =>
            {
                var actionItems = _context.BattleActionLogsDbSet
                    .Where(x => x.BattleHistoryId == battleHistory.Id)
                    .OrderBy(x => x.FrameTime)
                    .Select(x => x.ToBattleHistoryActionItem())
                    .ToList();
                
                var battleHistorySummary = new BattleHistorySummary()
                {
                    BattleHistoryId = battleHistory.Id,
                    PlayedAt = battleHistory.PlayedAt,
                    IsWin = battleHistory.IsWin,
                    ElapsedSeconds = battleHistory.ElapsedSeconds,
                    StageId = battleHistory.StageId,
                    Score = battleHistory.Score,
                    BurstType = battleHistory.BurstType,
                    SelfPlayer = CreateSelfPlayer(battleHistory, cardProfile),
                    Teammate = CreateTeammate(battleHistory),
                    Opponents = CreateOpponents(battleHistory),
                    ActionItems = actionItems,
                    MiscStats = battleHistory.ToMiscStats(),
                    DamageStats = battleHistory.ToDamageStats(),
                    BurstStats = battleHistory.ToBurstStats(),
                };

                return battleHistorySummary;
            })
            .ToList();
        
        return Task.FromResult(battleHistorySummaries);
    }

    private static (long Start, long End) GetUnixDateRange(DateOnly date)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayStartOffset = new DateTimeOffset(dayStart, TimeZoneInfo.Local.GetUtcOffset(dayStart));

        return (dayStartOffset.ToUnixTimeSeconds(), dayStartOffset.AddDays(1).ToUnixTimeSeconds());
    }

    private BattleHistoryPlayer CreateSelfPlayer(BattleHistory battleHistory, CardProfile cardProfile)
    {
        var selfPlayerRecord = _context.BattleSelfDbSet
            .FirstOrDefault(x => x.BattleHistoryId == battleHistory.Id && x.CardId == cardProfile.Id);

        if (selfPlayerRecord is null)
        {
            // 老数据可能缺少 self 记录，返回占位玩家而不是让整个请求 500。
            return new BattleHistoryPlayer
            {
                CardId = (uint) cardProfile.Id,
                PlayerName = cardProfile.UserName,
                ClassId = 0,
                PrestigeId = 0,
                LevelId = 1,
                MobileSuitId = 0,
                SkinId = 0,
                Mastery = 0,
                BurstType = battleHistory.BurstType,
                ConsecutiveWinCount = battleHistory.ConsecutiveWinCount,
                HasCard = true
            };
        }

        var selfPlayer = selfPlayerRecord.ToBattleHistoryPlayer();
        selfPlayer.ConsecutiveWinCount = battleHistory.ConsecutiveWinCount;
        selfPlayer.BurstType = battleHistory.BurstType;
        selfPlayer.HasCard = true;
        
        var mobileSuit = _context.MobileSuitUsageDbSet
            .FirstOrDefault(x => x.MstMobileSuitId == selfPlayer.MobileSuitId);

        if (mobileSuit is not null)
        {
            selfPlayer.CostumeId = mobileSuit.CostumeId;
        }
        
        return selfPlayer;
    }

    private BattleHistoryPlayer? CreateTeammate(BattleHistory battleHistory)
    {
        var teammate = _context.BattleAllyDbSet
            .FirstOrDefault(x => x.BattleHistoryId == battleHistory.Id);

        if (teammate is null)
        {
            return null;
        }
        
        var teammatePlayer = teammate.ToBattleHistoryPlayer();
        teammatePlayer.HasCard = teammatePlayer.CardId > 0;

        if (teammatePlayer.CardId == 0)
        {
            teammatePlayer.HasCard = false;
            teammatePlayer.ConsecutiveWinCount = 0;
            return teammatePlayer;
        }

        teammatePlayer.HasCard = true;
        var teammateBattleHistory = _context.BattleHistoryDbSet
            .FirstOrDefault(x => x.CardId == teammate.CardId && (long) x.PlayedAt == (long) battleHistory.PlayedAt);
        
        if (teammateBattleHistory is not null)
        {
            teammatePlayer.ConsecutiveWinCount = teammateBattleHistory.ConsecutiveWinCount;
            teammatePlayer.BurstType = teammateBattleHistory.BurstType;
        }
        else
        {
            teammatePlayer.ConsecutiveWinCount = 0;
        }
        
        var mobileSuit = _context.MobileSuitUsageDbSet
            .FirstOrDefault(x => x.MstMobileSuitId == teammatePlayer.MobileSuitId);

        if (mobileSuit is not null)
        {
            teammatePlayer.CostumeId = mobileSuit.CostumeId;
        }
        
        return teammatePlayer;
    }
    
    private List<BattleHistoryPlayer> CreateOpponents(BattleHistory battleHistory)
    {
        var opponents = _context.BattleTargetDbSet
            .Where(x => x.BattleHistoryId == battleHistory.Id)
            .OrderBy(x => x.Id)
            .ToList();

        return opponents.Select(opponent =>
            {
                var opponentPlayer = opponent.ToBattleHistoryPlayer();
                opponentPlayer.HasCard = opponentPlayer.CardId > 0;

                if (opponentPlayer.CardId == 0)
                {
                    opponentPlayer.HasCard = false;
                    opponentPlayer.ConsecutiveWinCount = 0;
                    return opponentPlayer;
                }

                opponentPlayer.HasCard = true;

                var opponentBattleHistory = _context.BattleHistoryDbSet
                    .FirstOrDefault(x => x.CardId == opponent.CardId && (long) x.PlayedAt == (long) battleHistory.PlayedAt);

                if (opponentBattleHistory is not null)
                {
                    opponentPlayer.ConsecutiveWinCount = opponentBattleHistory.ConsecutiveWinCount;
                    opponentPlayer.BurstType = opponentBattleHistory.BurstType;
                }
                else
                {
                    opponentPlayer.ConsecutiveWinCount = 0;
                }
                
                var mobileSuit = _context.MobileSuitUsageDbSet
                    .FirstOrDefault(x => x.MstMobileSuitId == opponentPlayer.MobileSuitId);

                if (mobileSuit is not null)
                {
                    opponentPlayer.CostumeId = mobileSuit.CostumeId;
                }

                return opponentPlayer;
            })
            .ToList();
    }
}