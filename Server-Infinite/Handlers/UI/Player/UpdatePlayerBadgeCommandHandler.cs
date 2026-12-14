using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Request;
using WebUIInfinite.Shared.Dto.Response;
using WebUIInfinite.Shared.Exception;

namespace ServerInfinite.Handlers.UI.Player;

public record UpdatePlayerBadgeCommand(UpdateBadgeRequest Request) : IRequest<BasicResponse>;

/// <summary>
/// Overwrites exvs2ob_battle_player_level.BadgeId for the card (route battle badge).
/// The badge exp is left untouched.
/// </summary>
public class UpdatePlayerBadgeCommandHandler : IRequestHandler<UpdatePlayerBadgeCommand, BasicResponse>
{
    private readonly ServerDbContext _context;

    public UpdatePlayerBadgeCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<BasicResponse> Handle(UpdatePlayerBadgeCommand request, CancellationToken cancellationToken)
    {
        var cardProfile = _context.CardProfiles
            .FirstOrDefault(x => x.AccessCode == request.Request.AccessCode && x.ChipId == request.Request.ChipId);

        if (cardProfile == null)
        {
            throw new InvalidCardDataException("Card Profile is invalid");
        }

        var playerLevel = _context.PlayerLevelDbSet
            .FirstOrDefault(x => x.CardProfile == cardProfile);

        if (playerLevel == null)
        {
            return Task.FromResult(new BasicResponse { Success = false });
        }

        playerLevel.BadgeId = request.Request.BadgeId;
        _context.SaveChanges();

        return Task.FromResult(new BasicResponse { Success = true });
    }
}
