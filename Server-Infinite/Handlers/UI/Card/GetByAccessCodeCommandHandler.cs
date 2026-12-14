using MediatR;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Response;

namespace ServerInfinite.Handlers.UI.Card;

public record GetByAccessCodeCommand(String AccessCode) : IRequest<BareboneCardProfile>;

/// <summary>
/// 登录查询：既可以用访问码，也可以用卡ID（ChipId）登录，
/// 返回真实的 AccessCode 供后续授权与 localStorage 使用。
/// </summary>
public class GetByAccessCodeCommandHandler : IRequestHandler<GetByAccessCodeCommand, BareboneCardProfile>
{
    private readonly ILogger<GetByAccessCodeCommandHandler> _logger;
    private readonly ServerDbContext _context;

    public GetByAccessCodeCommandHandler(ILogger<GetByAccessCodeCommandHandler> logger, ServerDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    public Task<BareboneCardProfile> Handle(GetByAccessCodeCommand request, CancellationToken cancellationToken)
    {
        var key = request.AccessCode;

        var cardProfile = _context.CardProfiles
            .FirstOrDefault(x => !x.IsNewCard && (x.AccessCode == key || x.ChipId == key));

        if (cardProfile == null)
        {
            var stubCardProfile = new BareboneCardProfile
            {
                CardId = 0,
                ChipId = "",
                UserName = "",
                AccessCode = ""
            };
            
            return Task.FromResult(stubCardProfile);
        }
        
        var bareboneCardProfile = new BareboneCardProfile
        {
            CardId = cardProfile.Id,
            ChipId = cardProfile.ChipId,
            UserName = cardProfile.UserName,
            AccessCode = cardProfile.AccessCode
        };
        
        return Task.FromResult(bareboneCardProfile);
    }
}
