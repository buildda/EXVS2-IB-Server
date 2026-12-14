using MediatR;
using Microsoft.AspNetCore.Mvc;
using ServerInfinite.Dtos.Request;
using ServerInfinite.Handlers.UI.Card;
using WebUIInfinite.Shared.Dto.Card;
using WebUIInfinite.Shared.Dto.Request;
using WebUIInfinite.Shared.Dto.Response;
using WebUIInfinite.Shared.Dto.Statistics;

namespace ServerInfinite.Controllers.UI;

[ApiController]
[Route("ui/card")]
public class CardController : BaseController<CardController>
{
    private readonly IMediator _mediator;

    public CardController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("getAll")]
    [Produces("application/json")]
    public async Task<ActionResult<List<BareboneCardProfile>>> GetAll([FromQuery] GetAllBareboneCardRequest request)
    {
        var response = await _mediator.Send(new GetAllBareboneCardCommand(request));
        return response.Data.ToList();
    }
    
    [HttpGet("getBy/{accessCode}")]
    [Produces("application/json")]
    public async Task<ActionResult<BareboneCardProfile>> GetByAccessCode(String accessCode)
    {
        var response = await _mediator.Send(new GetByAccessCodeCommand(accessCode));
        return response;
    }

    [HttpPost("authorize")]
    [Produces("application/json")]
    public async Task<ActionResult<BasicResponse>> Authorize([FromBody] CardAuthorizationRequest request)
    {
        var response = await _mediator.Send(new PostCardAuthorizationCommand(request));
        return response;
    }
    
    [HttpGet("getBasicDisplayProfile/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<BasicDisplayProfile>> GetBasicDisplayProfile(String accessCode, String chipId)
    {
        var response = await _mediator.Send(new GetBasicDisplayProfileCommand(accessCode, chipId));
        return response;
    }
    
    [HttpPost("updateBasicProfile")]
    [Produces("application/json")]
    public async Task<ActionResult<BasicResponse>> UpdateBasicProfile([FromBody] UpdateBasicProfileRequest request)
    {
        var response = await _mediator.Send(new UpdateBasicProfileCommand(request));
        return response;
    }

    /// <summary>Card statistics (win rate per mode + per mobile suit) shown on the view-card page.</summary>
    [HttpGet("statistics/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PlayerStatisticsDto>> GetStatistics(String accessCode, String chipId)
    {
        var response = await _mediator.Send(new GetPlayerStatisticsCommand(accessCode, chipId));
        return response;
    }

    /// <summary>Card credentials (access code / chip id / created time) for the "Card information" tab.</summary>
    [HttpGet("getCredentials/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<CardCredentialsDto>> GetCredentials(String accessCode, String chipId)
    {
        var response = await _mediator.Send(new GetCardCredentialsCommand(accessCode, chipId));
        return response;
    }

    [HttpPost("updateCredentials")]
    [Produces("application/json")]
    public async Task<ActionResult<BasicResponse>> UpdateCredentials([FromBody] UpdateCardCredentialsRequest request)
    {
        var response = await _mediator.Send(new UpdateCardCredentialsCommand(request));
        return response;
    }

    /// <summary>Screenshots uploaded by the player (files under wwwroot/uploadimage).</summary>
    [HttpGet("images/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<List<string>>> GetCardImages(String accessCode, String chipId)
    {
        var response = await _mediator.Send(new GetCardImagesCommand(accessCode, chipId));
        return response;
    }
}