using MediatR;
using Microsoft.AspNetCore.Mvc;
using ServerInfinite.Handlers.UI.Rank;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Rank;

namespace ServerInfinite.Controllers.UI.Rank;

[ApiController]
[Route("ui/rank/weekly-score-rank")]
public class WeeklyScoreRankController(IMediator mediator, ServerDbContext context)
    : BaseController<WeeklyScoreRankController>
{
    [HttpGet("getWeeklyScoreRanks")]
    [Produces("application/json")]
    public async Task<List<WeeklyScoreRankDto>> GetWeeklyScoreRanks()
    {
        var response = await mediator.Send(new GetWeeklyScoreRankCommand());
        return response;
    }
}
