using MediatR;
using Microsoft.AspNetCore.Mvc;
using ServerInfinite.Handlers.UI.Player;
using WebUIInfinite.Shared.Dto.Player;
using WebUIInfinite.Shared.Dto.Request;
using WebUIInfinite.Shared.Dto.Response;

namespace ServerInfinite.Controllers.UI;

[ApiController]
[Route("ui/player-level")]
public class PlayerLevelController : BaseController<PlayerLevelController>
{
    private readonly IMediator _mediator;

    public PlayerLevelController(IMediator mediator)
    {
        _mediator = mediator;
    }
    
    [HttpGet("getPlayerLevelProfile/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PlayerLevelProfile>> GetPlayerLevelProfile(String accessCode, String chipId)
    {
        var response = await _mediator.Send(new GetPlayerLevelCommand(accessCode, chipId));
        return response;
    }
    
    [HttpPost("updatePlayerLevelRound")]
    [Produces("application/json")]
    public async Task<ActionResult<BasicResponse>> UpdatePlayerLevelRound([FromBody] BasicCardRequest request)
    {
        var response = await _mediator.Send(new UpdatePlayerLevelRoundCommand(request));
        return response;
    }

    /// <summary>Overwrite exvs2ob_battle_player_level.BadgeId (route battle badge).</summary>
    [HttpPost("updatePlayerBadge")]
    [Produces("application/json")]
    public async Task<ActionResult<BasicResponse>> UpdatePlayerBadge([FromBody] UpdateBadgeRequest request)
    {
        var response = await _mediator.Send(new UpdatePlayerBadgeCommand(request));
        return response;
    }
}
