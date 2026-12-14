using MediatR;
using Microsoft.AspNetCore.Mvc;
using ServerInfinite.Handlers.UI.History;
using WebUIInfinite.Shared.Dto.History;

namespace ServerInfinite.Controllers.UI;

[ApiController]
[Route("ui/battle-history")]
public class BattleHistoryController(IMediator mediator) : BaseController<BattleHistoryController>
{
    [HttpGet("get-recent-battle-histories/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<List<BattleHistorySummary>>> GetRecentBattleHistories(String accessCode, String chipId)
    {
        var response = await mediator.Send(new GetRecentBattleHistoriesCommand(accessCode, chipId));
        return response;
    }

    /// <summary>
    /// Battle records page first layer: group by local date.
    /// </summary>
    [HttpGet("get-daily-summaries/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<List<BattleHistoryDailySummaryDto>>> GetDailySummaries(String accessCode, String chipId,
        [FromQuery] uint? mobileSuitId = null)
    {
        var response = await mediator.Send(new GetBattleHistoryDailySummariesCommand(accessCode, chipId, mobileSuitId));
        return response;
    }

    /// <summary>
    /// Battle records page second layer: details of one local date (yyyy-MM-dd).
    /// </summary>
    [HttpGet("get-by-date/{accessCode}/{chipId}/{date}")]
    [Produces("application/json")]
    public async Task<ActionResult<List<BattleHistorySummary>>> GetByDate(String accessCode, String chipId, String date,
        [FromQuery] uint? mobileSuitId = null)
    {
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var parsedDate))
        {
            return BadRequest("Invalid date");
        }

        var response = await mediator.Send(new GetRecentBattleHistoriesCommand(accessCode, chipId, parsedDate, mobileSuitId));
        return response;
    }

    /// <summary>
    /// All battle records of one mobile suit (jump from the per-mobile-suit stats table).
    /// </summary>
    [HttpGet("get-by-mobile-suit/{accessCode}/{chipId}/{mstMobileSuitId}")]
    [Produces("application/json")]
    public async Task<ActionResult<List<BattleHistorySummary>>> GetByMobileSuit(String accessCode, String chipId, uint mstMobileSuitId)
    {
        var response = await mediator.Send(new GetRecentBattleHistoriesCommand(accessCode, chipId, null, mstMobileSuitId));
        return response;
    }

    /// <summary>
    /// Single battle record (jump from the recent battles table).
    /// </summary>
    [HttpGet("get-by-battle-id/{accessCode}/{chipId}/{battleHistoryId}")]
    [Produces("application/json")]
    public async Task<ActionResult<List<BattleHistorySummary>>> GetByBattleId(String accessCode, String chipId, int battleHistoryId)
    {
        var response = await mediator.Send(new GetRecentBattleHistoriesCommand(accessCode, chipId, null, null, battleHistoryId));
        return response;
    }
}