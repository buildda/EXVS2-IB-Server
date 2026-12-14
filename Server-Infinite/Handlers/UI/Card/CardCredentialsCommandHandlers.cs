using MediatR;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Card;
using WebUIInfinite.Shared.Dto.Response;
using WebUIInfinite.Shared.Exception;

namespace ServerInfinite.Handlers.UI.Card;

public record GetCardCredentialsCommand(string AccessCode, string ChipId) : IRequest<CardCredentialsDto>;

public class GetCardCredentialsCommandHandler : IRequestHandler<GetCardCredentialsCommand, CardCredentialsDto>
{
    private readonly ServerDbContext _context;

    public GetCardCredentialsCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<CardCredentialsDto> Handle(GetCardCredentialsCommand request, CancellationToken cancellationToken)
    {
        var cardProfile = _context.CardProfiles
            .FirstOrDefault(x => x.AccessCode == request.AccessCode && x.ChipId == request.ChipId);

        if (cardProfile is null)
        {
            throw new InvalidCardDataException("Card Profile is invalid");
        }

        return Task.FromResult(new CardCredentialsDto
        {
            AccessCode = cardProfile.AccessCode,
            ChipId = cardProfile.ChipId,
            CreatedAt = cardProfile.CreateTime
        });
    }
}

public record UpdateCardCredentialsCommand(UpdateCardCredentialsRequest Request) : IRequest<BasicResponse>;

/// <summary>
/// 修改卡片的访问码 / 卡ID。访问码变更时同步刷新 SessionId（游戏侧会话）。
/// </summary>
public class UpdateCardCredentialsCommandHandler : IRequestHandler<UpdateCardCredentialsCommand, BasicResponse>
{
    private readonly ServerDbContext _context;

    public UpdateCardCredentialsCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<BasicResponse> Handle(UpdateCardCredentialsCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;

        if (string.IsNullOrWhiteSpace(request.NewAccessCode) || string.IsNullOrWhiteSpace(request.NewChipId))
        {
            return Task.FromResult(new BasicResponse { Success = false });
        }

        var cardProfile = _context.CardProfiles
            .FirstOrDefault(x => x.AccessCode == request.AccessCode && x.ChipId == request.ChipId);

        if (cardProfile is null)
        {
            throw new InvalidCardDataException("Card Profile is invalid");
        }

        var newAccessCode = request.NewAccessCode.Trim();
        var newChipId = request.NewChipId.Trim();

        // 访问码 + 卡ID 组合必须唯一。
        var duplicateExists = _context.CardProfiles
            .Any(x => x.Id != cardProfile.Id && x.AccessCode == newAccessCode && x.ChipId == newChipId);

        if (duplicateExists)
        {
            return Task.FromResult(new BasicResponse { Success = false, Message = "card_already_exists" });
        }

        var accessCodeChanged = cardProfile.AccessCode != newAccessCode;

        cardProfile.AccessCode = newAccessCode;
        cardProfile.ChipId = newChipId;
        cardProfile.UpdateTime = DateTime.Now;

        if (accessCodeChanged)
        {
            // 访问码变了，旧的游戏会话必须失效。
            cardProfile.SessionId = Guid.NewGuid().ToString("N");
        }

        _context.SaveChanges();

        return Task.FromResult(new BasicResponse { Success = true });
    }
}
