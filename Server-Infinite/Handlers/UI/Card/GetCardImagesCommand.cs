using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Exception;

namespace ServerInfinite.Handlers.UI.Card;

public record GetCardImagesCommand(string AccessCode, string ChipId) : IRequest<List<string>>;

/// <summary>
/// 玩家上传的对战截图（wwwroot/uploadimage 下的文件名），按上传时间倒序返回。
/// </summary>
public class GetCardImagesCommandHandler : IRequestHandler<GetCardImagesCommand, List<string>>
{
    private readonly ServerDbContext _context;

    public GetCardImagesCommandHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<List<string>> Handle(GetCardImagesCommand request, CancellationToken cancellationToken)
    {
        var cardProfile = _context.CardProfiles
            .Include(x => x.UploadImages)
            .FirstOrDefault(x => x.AccessCode == request.AccessCode && x.ChipId == request.ChipId);

        if (cardProfile is null)
        {
            throw new InvalidCardDataException("Card Profile is invalid");
        }

        var images = cardProfile.UploadImages
            .OrderByDescending(x => x.CreateTime)
            .Select(x => x.Filename)
            .ToList();

        return Task.FromResult(images);
    }
}
