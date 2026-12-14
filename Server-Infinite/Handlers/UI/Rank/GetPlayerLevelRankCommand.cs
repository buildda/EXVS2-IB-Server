using MediatR;
using ServerInfinite.Constants;
using ServerInfinite.Mapper.Rank;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Player;
using WebUIInfinite.Shared.Dto.Rank;

namespace ServerInfinite.Handlers.UI.Rank;

public record GetPlayerLevelRankCommand : IRequest<PlayerLevelRankData>;

public class GetPlayerLevelRankCommandHandler
    : IRequestHandler<GetPlayerLevelRankCommand, PlayerLevelRankData>
{
    private readonly ServerDbContext _context;

    public GetPlayerLevelRankCommandHandler(ServerDbContext context)
    {
        _context = context;
    }
    
    public Task<PlayerLevelRankData> Handle(GetPlayerLevelRankCommand request, CancellationToken cancellationToken)
    {
        var playerLevelRankDtos = _context.PlayerLevelRankViews
            .Where(view => view.Rank <= 100)
            .OrderBy(view => view.Rank)
            .Select(view => view.ToPlayerLevelRankDto())
            .ToList();

        // The rank view still exposes the legacy PrestigeId column; reuse it to carry the
        // route-battle badge id so the leaderboard can draw the badge on top of the level frame.
        var badgeByPlayerName = _context.CardProfiles
            .Select(cardProfile => new
            {
                cardProfile.UserName,
                BadgeId = cardProfile.PlayerLevel.BadgeId
            })
            .ToList()
            .GroupBy(entry => entry.UserName)
            .ToDictionary(group => group.Key, group => group.First().BadgeId);

        foreach (var rankDto in playerLevelRankDtos)
        {
            if (badgeByPlayerName.TryGetValue(rankDto.UserName, out var badgeId))
            {
                rankDto.PrestigeId = badgeId;
            }
        }

        var expRequirement = new ExpRequirement()
        {
            Round1Exp = PlayerLevelExp.Round1Exp,
            Round2Exp = PlayerLevelExp.Round2Exp,
            Round3Exp = PlayerLevelExp.Round3Exp,
            RoundExExp = PlayerLevelExp.RoundExExp
        };
        
        return Task.FromResult(new PlayerLevelRankData
        {
            PlayerLevelRanks = playerLevelRankDtos,
            ExpRequirement = expRequirement
        });
    }
}